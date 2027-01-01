# Offline checks against a known, signed upload bundle. No access to the signing key is needed.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Bundle,
    [Parameter(Mandatory)][string]$PreviousBundle,
    [Parameter(Mandatory)][string]$VersionName,
    [Parameter(Mandatory)][ValidateRange(1, 2100000000)][int]$VersionCode,
    [string]$AndroidPlayer
)

$ErrorActionPreference = 'Stop'
if (!$AndroidPlayer) {
    $info = Get-Content "$PSScriptRoot/../ProjectSettings/ProjectVersion.txt"
    $editor = ($info | Select-String '^m_EditorVersion: (\S+)$').Matches[0].Groups[1].Value
    $AndroidPlayer = "$env:ProgramFiles\Unity\Hub\Editor\$editor\Editor\Data\PlaybackEngines\AndroidPlayer"
}
$bin = Join-Path $AndroidPlayer 'OpenJDK\bin'
$tools = @(Get-ChildItem "$AndroidPlayer\Tools" -Filter 'bundletool-all-*.jar' -File)
if ($tools.Count -ne 1) { throw 'Expected one bundletool JAR from the selected Unity editor.' }
$jar = $tools[0].FullName
$Bundle = (Get-Item -LiteralPath $Bundle).FullName
$PreviousBundle = (Get-Item -LiteralPath $PreviousBundle).FullName
$package = 'com.cartoonracer.game'
$android = 'http://schemas.android.com/apk/res/android'

function Invoke-BundleTool([string[]]$Options) {
    $output = & "$bin\java.exe" '-XX:ActiveProcessorCount=2' -jar $jar @Options
    if ($LASTEXITCODE -ne 0) { throw "Bundletool failed during $($Options[0])." }
    return $output
}

function Get-UploadCertificate([string]$Path) {
    $locale = @('-J-Duser.language=en', '-J-Duser.country=US', '-J-XX:ActiveProcessorCount=2')
    $result = & "$bin\jarsigner.exe" @locale -verify $Path
    if ($LASTEXITCODE -ne 0 -or !($result -match '^jar verified\.') -or ($result -match 'unsigned entries')) {
        throw "Signature check failed for $([IO.Path]::GetFileName($Path))."
    }
    $details = & "$bin\keytool.exe" @locale -printcert -jarfile $Path
    $fingerprints = @($details | Select-String '^\s*SHA256:\s*([A-Fa-f0-9:]+)\s*$')
    if ($LASTEXITCODE -ne 0 -or $fingerprints.Count -ne 1) { throw 'Expected a single upload certificate.' }
    return $fingerprints[0].Matches[0].Groups[1].Value
}

function Get-ReleaseManifest([string]$Path) {
    [xml]$xml = (Invoke-BundleTool @('dump', 'manifest', "--bundle=$Path", '--module=base')) -join [Environment]::NewLine
    $root = $xml.DocumentElement
    if ($root.GetAttribute('package') -ne $package) { throw 'Unexpected application identifier.' }
    return $root
}

Invoke-BundleTool @('validate', "--bundle=$Bundle") | Out-Null
$manifest = Get-ReleaseManifest $Bundle
$previous = Get-ReleaseManifest $PreviousBundle
if ($manifest.GetAttribute('versionName', $android) -cne $VersionName -or
    $manifest.GetAttribute('versionCode', $android) -ne "$VersionCode" -or
    $VersionCode -le [int]$previous.GetAttribute('versionCode', $android)) {
    throw 'Unexpected version or non-increasing version code.'
}
$app = $manifest.SelectSingleNode('application')
foreach ($flag in 'debuggable', 'testOnly') {
    if ($app.GetAttribute($flag, $android) -notin @('', 'false')) { throw "Release has $flag set." }
}
if ((Get-UploadCertificate $Bundle) -ne (Get-UploadCertificate $PreviousBundle)) {
    throw 'The upload certificate differs from the previous signed release.'
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($Bundle)
try {
    foreach ($abi in 'arm64-v8a', 'armeabi-v7a') {
        foreach ($lib in 'libil2cpp.so', 'libunity.so') {
            $entry = $zip.GetEntry("base/lib/$abi/$lib")
            if (!$entry -or $entry.Length -eq 0) { throw "Missing $lib for $abi." }
        }
    }
    if ($zip.Entries.FullName -match '\.(keystore|jks|pfx|p12)$') { throw 'Unexpected key file in bundle.' }
} finally {
    $zip.Dispose()
}

$sdk = $manifest.SelectSingleNode('uses-sdk')
[pscustomobject]@{
    Package = $package
    Version = $VersionName
    Code = $VersionCode
    MinimumSDK = $sdk.GetAttribute('minSdkVersion', $android)
    TargetSDK = $sdk.GetAttribute('targetSdkVersion', $android)
    Architectures = 'arm64-v8a, armeabi-v7a'
    UploadCertificateMatches = $true
    Bytes = (Get-Item -LiteralPath $Bundle).Length
    SHA256 = (Get-FileHash -LiteralPath $Bundle -Algorithm SHA256).Hash
}
