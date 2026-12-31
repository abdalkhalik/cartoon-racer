using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Command-line Android build, used from batch mode:
    /// Unity.exe -batchmode -quit -projectPath ... -buildTarget Android
    ///           -executeMethod CartoonRacerEditor.AndroidBuilder.BuildAndroid
    /// Applies every player setting itself so the build never depends on editor session state.
    /// </summary>
    public static class AndroidBuilder
    {
        public static void BuildAndroid()
        {
            BuildAndroidApk("Builds/CartoonRacer.apk", BuildOptions.None);
        }

        /// <summary>
        /// Development APK with the same settings and scenes as BuildAndroid(), built with
        /// BuildOptions.Development so testers see the tyre debug overlay.
        /// </summary>
        public static void BuildAndroidDev()
        {
            BuildAndroidApk("Builds/CartoonRacer-dev.apk", BuildOptions.Development);
        }

        /// <summary>
        /// 64-bit test APK (IL2CPP, arm64-v8a) signed with Unity's debug key, for devices and
        /// emulators that cannot run the 32-bit Mono dev build. Never for upload.
        /// </summary>
        public static void BuildAndroidArm64Test()
        {
            BuildAndroidApk("Builds/CartoonRacer-arm64-test.apk", BuildOptions.None, true);
        }

        private static void BuildAndroidApk(string output, BuildOptions options, bool arm64Il2cpp = false)
        {
            // Template materials must exist before the build so their shader variants ship.
            MaterialTemplates.PrepareForBuild();

            // Apply the same launcher artwork as the Play bundle.
            IconBuilder.EnsureIcons();

            // GLES3 only: safer than Vulkan on older Mali drivers (Redmi Note 8 Pro, Mali-G76).
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });

            PlayerSettings.productName = "Cartoon Racer";
            PlayerSettings.companyName = "CartoonRacer";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.cartoonracer.game");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            // Fullscreen immersive; the world may paint behind the notch, the UI stays in the
            // safe area via SafeAreaFitter.
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;

            // Mono + ARMv7: fast iteration build, runs fine on the Redmi Note 8 Pro (Helio G90T).
            if (arm64Il2cpp)
            {
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            }
            else
            {
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.Mono2x);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
            }
            // 26 is Unity's floor now — asking for 23 is a hard error, not a warning.
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

            // BuildPlayBundle turns the custom keystore on and that setting persists in the
            // project, so this fast path must turn it back off or it fails with "no keystore
            // passwords were found" — this build is only ever for the test phone.
            PlayerSettings.Android.useCustomKeystore = false;

            var scenes = new[] { "Assets/Scenes/SampleScene.unity" };

            System.IO.Directory.CreateDirectory("Builds");

            var report = BuildPipeline.BuildPlayer(scenes, output, BuildTarget.Android, options);
            var summary = report.summary;

            Debug.Log("[AndroidBuilder] result=" + summary.result
                    + " size=" + (summary.totalSize / (1024 * 1024)) + "MB"
                    + " errors=" + summary.totalErrors
                    + " time=" + summary.totalTime.TotalMinutes.ToString("F1") + "min");

            if (summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        /// <summary>
        /// Release build for the Play Store: an Android App Bundle, IL2CPP, 64-bit included.
        /// Play rejects everything the fast iteration build produces — it is an APK, 32-bit only
        /// and debug-signed — so this is a separate path rather than a tweak of BuildAndroid.
        ///
        /// Signing: set these environment variables before running and the bundle is signed with
        /// your own upload key. Leave them unset and it falls back to Unity's debug key, which
        /// builds fine for local testing but CANNOT be uploaded to Play.
        ///   CR_KEYSTORE       full path to the .keystore file
        ///   CR_KEYSTORE_PASS  keystore password
        ///   CR_KEYALIAS       key alias
        ///   CR_KEYALIAS_PASS  key password
        /// </summary>
        public static void BuildPlayBundle()
        {
            MaterialTemplates.PrepareForBuild();
            IconBuilder.EnsureIcons();

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });

            PlayerSettings.productName = "Cartoon Racer";
            PlayerSettings.companyName = "CartoonRacer";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.cartoonracer.game");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.Android.renderOutsideSafeArea = true;

            // Play requires 64-bit and a current target API; IL2CPP is what makes arm64 possible.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android,
                Il2CppCompilerConfiguration.Release);
            // Trim unreachable managed code in Play builds. Leave IL2CPP optimized for speed.
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.stripEngineCode = true;

            // Every upload needs a higher versionCode than the last one Play has seen.
            int code = 1;
            string envCode = System.Environment.GetEnvironmentVariable("CR_VERSION_CODE");
            if (!string.IsNullOrEmpty(envCode)) int.TryParse(envCode, out code);
            PlayerSettings.Android.bundleVersionCode = code;
            PlayerSettings.bundleVersion = System.Environment.GetEnvironmentVariable("CR_VERSION_NAME") ?? "1.0";

            string keystore = System.Environment.GetEnvironmentVariable("CR_KEYSTORE");
            bool signed = !string.IsNullOrEmpty(keystore) && System.IO.File.Exists(keystore);
            if (signed)
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = System.Environment.GetEnvironmentVariable("CR_KEYSTORE_PASS");
                PlayerSettings.Android.keyaliasName = System.Environment.GetEnvironmentVariable("CR_KEYALIAS");
                PlayerSettings.Android.keyaliasPass = System.Environment.GetEnvironmentVariable("CR_KEYALIAS_PASS");
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
                Debug.LogWarning("[AndroidBuilder] NO UPLOAD KEY: signing with Unity's debug key. "
                               + "This bundle is for local testing only and Play will reject it. "
                               + "Set CR_KEYSTORE / CR_KEYSTORE_PASS / CR_KEYALIAS / CR_KEYALIAS_PASS to sign it.");
            }

            EditorUserBuildSettings.buildAppBundle = true;

            var scenes = new[] { "Assets/Scenes/SampleScene.unity" };
            const string output = "Builds/CartoonRacer.aab";
            System.IO.Directory.CreateDirectory("Builds");

            var report = BuildPipeline.BuildPlayer(scenes, output, BuildTarget.Android, BuildOptions.None);
            var summary = report.summary;

            Debug.Log("[AndroidBuilder] BUNDLE result=" + summary.result
                    + " signed=" + signed
                    + " versionCode=" + code
                    + " size=" + (summary.totalSize / (1024 * 1024)) + "MB"
                    + " errors=" + summary.totalErrors
                    + " time=" + summary.totalTime.TotalMinutes.ToString("F1") + "min");

            EditorUserBuildSettings.buildAppBundle = false;

            if (summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        /// <summary>
        /// Windows 64-bit standalone build used to take real in-game screenshots with -autoshot.
        /// Uses Mono for fast iteration and temporarily includes the "Mobile" quality level on
        /// Standalone so the player can switch to Mobile and match Android rendering, restoring
        /// both the previous Standalone backend and QualitySettings afterwards.
        /// </summary>
        public static void BuildWindowsShots()
        {
            MaterialTemplates.PrepareForBuild();

            ScriptingImplementation prevBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
            bool removedMobileExclusion = false;
            var result = UnityEditor.Build.Reporting.BuildResult.Failed;

            try
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
                removedMobileExclusion = SetMobileExcludedOnStandalone(false);

                var scenes = new[] { "Assets/Scenes/SampleScene.unity" };
                const string output = "Builds/Win/CartoonRacer.exe";
                System.IO.Directory.CreateDirectory("Builds/Win");

                var report = BuildPipeline.BuildPlayer(scenes, output, BuildTarget.StandaloneWindows64, BuildOptions.None);
                var summary = report.summary;
                result = summary.result;

                Debug.Log("[AndroidBuilder] WIN result=" + summary.result
                        + " size=" + (summary.totalSize / (1024 * 1024)) + "MB"
                        + " errors=" + summary.totalErrors
                        + " time=" + summary.totalTime.TotalMinutes.ToString("F1") + "min");
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, prevBackend);
                if (removedMobileExclusion)
                    SetMobileExcludedOnStandalone(true);
                AssetDatabase.SaveAssets();
            }

            if (result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        static bool SetMobileExcludedOnStandalone(bool excluded)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
            if (assets == null || assets.Length == 0 || assets[0] == null) return false;

            var qualityAsset = assets[0];
            var so = new SerializedObject(qualityAsset);
            var levelsProp = so.FindProperty("m_QualitySettings");
            if (levelsProp == null || !levelsProp.isArray) return false;

            for (int i = 0; i < levelsProp.arraySize; i++)
            {
                var elem = levelsProp.GetArrayElementAtIndex(i);
                var nameProp = elem.FindPropertyRelative("name");
                if (nameProp == null || nameProp.stringValue != "Mobile") continue;

                var exclProp = elem.FindPropertyRelative("excludedTargetPlatforms");
                if (exclProp == null || !exclProp.isArray) return false;

                int standaloneIdx = -1;
                for (int j = 0; j < exclProp.arraySize; j++)
                {
                    if (exclProp.GetArrayElementAtIndex(j).stringValue == "Standalone")
                    {
                        standaloneIdx = j;
                        break;
                    }
                }

                if (!excluded && standaloneIdx >= 0)
                {
                    exclProp.DeleteArrayElementAtIndex(standaloneIdx);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(qualityAsset);
                    AssetDatabase.SaveAssets();
                    return true;
                }

                if (excluded && standaloneIdx < 0)
                {
                    int idx = exclProp.arraySize;
                    exclProp.InsertArrayElementAtIndex(idx);
                    exclProp.GetArrayElementAtIndex(idx).stringValue = "Standalone";
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(qualityAsset);
                    AssetDatabase.SaveAssets();
                    return true;
                }

                return false;
            }

            return false;
        }
    }
}
