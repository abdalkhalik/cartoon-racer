# Builds the signed Google Play bundle for Cartoon Racer with the upload key.
# Asks for the upload-key password (hidden), checks it against the key first, and passes it to
# Unity only through this process's environment, which is cleared again at the end.
# Afterwards it blanks the passwords Unity writes into its generated Gradle project and deletes
# Gradle's input history, so nothing secret stays on disk.
# Usage: & 'E:\Projects\CartoonRacer\Tools\Build-PlayBundle.ps1' -VersionName 1.2 -VersionCode 3
param(
    [Parameter(Mandatory = $true)][string]$VersionName,
    [Parameter(Mandatory = $true)][int]$VersionCode,
    [string]$KeyAlias = 'cartoonracer'
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$keystore = Join-Path $project 'Keystore\cartoonracer-upload.keystore'
$log = Join-Path $project 'Builds\play-bundle.log'
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.5.2f1\Editor\Unity.exe'
$keytool = Join-Path (Split-Path $unity) 'Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe'

if ($VersionName -notmatch '^\d+\.\d+(\.\d+)?$') { throw 'VersionName must look like 1.2' }
if ($VersionCode -lt 1) { throw 'VersionCode must be a positive number' }
if (-not (Test-Path $keystore)) { throw "No upload key at $keystore" }

$secure = Read-Host -AsSecureString 'Cartoon Racer upload key password'
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
$probe = Join-Path $env:TEMP ("cr-keycheck-" + [Guid]::NewGuid().ToString('N') + '.csr')
try {
    $plain = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
    $env:CR_KEYSTORE_PASS = $plain
    $env:CR_KEYALIAS_PASS = $plain   # usually one password for the store and the key
    # Check the passwords (seconds) before a long build. keytool reads them from the environment,
    # so they never appear on a command line. -certreq only writes a signing request to a temp file
    # (deleted below) to prove the private key opens; the keystore is not changed.
    $ErrorActionPreference = 'Continue'   # keytool warnings on stderr must not stop the script
    & $keytool -list -keystore $keystore -storepass:env CR_KEYSTORE_PASS *> $null
    $storeOk = $LASTEXITCODE -eq 0
    $ErrorActionPreference = 'Stop'
    if (-not $storeOk) { throw 'That is not the keystore password for Keystore\cartoonracer-upload.keystore. Nothing was built; run the script again.' }
    Write-Host 'Keystore password OK.'
    $ErrorActionPreference = 'Continue'
    & $keytool -list -keystore $keystore -alias $KeyAlias -storepass:env CR_KEYSTORE_PASS *> $null
    $aliasOk = $LASTEXITCODE -eq 0
    $ErrorActionPreference = 'Stop'
    if (-not $aliasOk) { throw "The keystore has no key named '$KeyAlias'. Nothing was built." }
    $keyOk = $false
    for ($try = 0; $try -lt 2 -and -not $keyOk; $try++) {
        if ($try -eq 1) {
            $secureKey = Read-Host -AsSecureString "The key '$KeyAlias' has its own password. Enter the key password"
            $kb = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureKey)
            try { $env:CR_KEYALIAS_PASS = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($kb) }
            finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($kb) }
        }
        $ErrorActionPreference = 'Continue'
        & $keytool -certreq -alias $KeyAlias -keystore $keystore -storepass:env CR_KEYSTORE_PASS -keypass:env CR_KEYALIAS_PASS -file $probe *> $null
        $keyOk = $LASTEXITCODE -eq 0
        $ErrorActionPreference = 'Stop'
        Remove-Item -LiteralPath $probe -ErrorAction SilentlyContinue
    }
    if (-not $keyOk) { throw 'The key password is wrong. Nothing was built; run the script again.' }
    Write-Host 'Key password OK.'

    $env:CR_VERSION_NAME = $VersionName
    $env:CR_VERSION_CODE = "$VersionCode"
    $env:CR_KEYSTORE = $keystore
    $env:CR_KEYALIAS = $KeyAlias
    Write-Host "Building Cartoon Racer $VersionName ($VersionCode). This takes several minutes..."
    $p = Start-Process -FilePath $unity -PassThru -ArgumentList @(
        '-batchmode', '-nographics', '-quit', '-projectPath', "`"$project`"",
        '-executeMethod', 'CartoonRacerEditor.AndroidBuilder.BuildPlayBundle',
        '-logFile', "`"$log`"")
    $p.WaitForExit()
} finally {
    # Runs even if the script is interrupted (Ctrl+C): wait for Unity, then remove secrets from disk.
    if ($p -and -not $p.HasExited) { $p.WaitForExit() }
    $gradleRoot = Join-Path $project 'Library\Bee\Android'
    Get-ChildItem -Path $gradleRoot -Recurse -File -Include *.gradle, gradle.properties -ErrorAction SilentlyContinue |
        ForEach-Object {
            $text = [IO.File]::ReadAllText($_.FullName)
            $clean = [Regex]::Replace($text, "(?m)^(\s*(?:storePassword|keyPassword)\s+)'[^']*'", "`$1''")
            if ($clean -ne $text) { [IO.File]::WriteAllText($_.FullName, $clean) }
        }
    Get-ChildItem -Path $gradleRoot -Recurse -Directory -Filter '.gradle' -Force -ErrorAction SilentlyContinue |
        ForEach-Object { Remove-Item -LiteralPath $_.FullName -Recurse -Force -ErrorAction SilentlyContinue }
    foreach ($n in 'CR_VERSION_NAME', 'CR_VERSION_CODE', 'CR_KEYSTORE', 'CR_KEYSTORE_PASS', 'CR_KEYALIAS', 'CR_KEYALIAS_PASS') {
        Remove-Item "Env:$n" -ErrorAction SilentlyContinue
    }
    Remove-Item -LiteralPath $probe -ErrorAction SilentlyContinue
    $plain = $null
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
}


Select-String -Path $log -Pattern '\[AndroidBuilder\]' | ForEach-Object { $_.Line }
if ($p.ExitCode -ne 0) { throw "Unity exited with code $($p.ExitCode). See $log" }
$named = Join-Path $project "Builds\CartoonRacer-$VersionName-$VersionCode.aab"
Copy-Item (Join-Path $project 'Builds\CartoonRacer.aab') $named -Force
Write-Host "Done: $named"
