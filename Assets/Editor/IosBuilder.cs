using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Writes the Xcode project of Cartoon Racer for iPhone and iPad to Builds/iOS. Unity does this part on Windows too; a Mac
    /// with Xcode then compiles, signs and installs the app.
    ///
    /// Batch mode: Unity -batchmode -quit -buildTarget iOS -executeMethod CartoonRacerEditor.IosBuilder.BuildXcodeProject
    /// The version comes from CR_VERSION_NAME, as for Android.
    ///
    /// The app id ends in ".test": an id once used by a free Apple account may stay blocked for a store release.
    /// No Apple account is kept in the project. The team is given to xcodebuild on the Mac (DEVELOPMENT_TEAM=...).
    /// </summary>
    public static class IosBuilder
    {
        public const string ApplicationId = "com.cartoonracer.game.test";
        public const string OutputFolder = "Builds/iOS";
        public const string LowestVersion = "15.0";

        const string IconPath = "Assets/Icons/AppIcon.png";
        const string ScenePath = "Assets/Scenes/SampleScene.unity";

        public static void BuildXcodeProject()
        {
            try
            {
                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS, BuildTarget.iOS))
                    throw new InvalidOperationException("iOS Build Support is not installed in this Unity Editor.");

                // Template materials must exist before the build so their shader variants ship.
                MaterialTemplates.EnsureTemplates();
                LookSetup.EnsureAssets();
                IconBuilder.EnsureIcons();

                string version = Environment.GetEnvironmentVariable("CR_VERSION_NAME");
                ApplySettings(string.IsNullOrWhiteSpace(version) ? PlayerSettings.bundleVersion : version.Trim());
                AssetDatabase.SaveAssets();

                Directory.CreateDirectory(Path.GetFullPath(OutputFolder));
                BuildReport report = BuildPipeline.BuildPlayer(new[] { ScenePath }, OutputFolder, BuildTarget.iOS, BuildOptions.None);
                Debug.Log("[IosBuilder] result=" + report.summary.result + " appId=" + ApplicationId
                        + " version=" + PlayerSettings.bundleVersion + " errors=" + report.summary.totalErrors
                        + " folder=" + Path.GetFullPath(OutputFolder));
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("The Xcode project could not be written: " + report.summary.result + ".");
            }
            catch (Exception ex)
            {
                Debug.LogError("[IosBuilder] failed: " + ex);
                if (!Application.isBatchMode) throw;
                EditorApplication.Exit(1);
            }
        }

        static void ApplySettings(string version)
        {
            PlayerSettings.productName = "Cartoon Racer";
            PlayerSettings.companyName = "CartoonRacer";
            PlayerSettings.bundleVersion = version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, ApplicationId);
            PlayerSettings.iOS.buildNumber = "1";
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.iOS.appleDeveloperTeamID = string.Empty;

            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.targetOSVersionString = LowestVersion;
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, true);

            // Both thumbs rest at the edges while driving: the first swipe there belongs to the game, only a second one to
            // the phone. That works only while the bar at the bottom is not hidden by itself.
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.All;
            PlayerSettings.iOS.hideHomeButton = false;

            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.iOS, Il2CppCompilerConfiguration.Release);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.iOS,
                PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.Android));

            // Always sideways, whichever way the phone is turned.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            SetPlainLaunchScreen(PlayerSettings.SplashScreen.backgroundColor);

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) throw new InvalidOperationException("App icon missing at " + IconPath + ".");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        /// <summary>One plain colour while the app starts. Unity has no public property for the colour.</summary>
        static void SetPlainLaunchScreen(Color color)
        {
            PlayerSettings.iOS.SetiPhoneLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            var settings = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            settings.FindProperty("iOSLaunchScreenBackgroundColor").colorValue = color;
            settings.FindProperty("iOSLaunchScreeniPadBackgroundColor").colorValue = color;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
