using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RubiksCubeTrainer.Editor
{
    /// <summary>
    /// Mobile build entry points for Android (APK/AAB) and iOS (Xcode project).
    /// Fails loudly with actionable instructions when the corresponding Unity Hub
    /// PlaybackEngine module is not installed.
    /// </summary>
    public static class MobileBuildScript
    {
        public static void BuildAndroidApk()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                throw new InvalidOperationException(
                    "Android Build Support module is not installed for Unity 6000.6.7f1. " +
                    "Install via Unity Hub -> Installs -> 6000.6.7f1 -> Add modules -> Android Build Support.");
            }

            SceneBuilder.BuildAll();
            EditorUserBuildSettings.buildAppBundle = false;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.MainScenePath },
                locationPathName = "Builds/Android/RubiksCubeTrainer.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Android build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }
            Debug.Log($"[MobileBuildScript] Android APK succeeded: {report.summary.totalSize} bytes");
        }

        public static void BuildIosXcode()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS, BuildTarget.iOS))
            {
                throw new InvalidOperationException(
                    "iOS Build Support module is not installed for Unity 6000.6.7f1. " +
                    "Install via Unity Hub -> Installs -> 6000.6.7f1 -> Add modules -> iOS Build Support.");
            }

            SceneBuilder.BuildAll();
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.MainScenePath },
                locationPathName = "Builds/iOS",
                target = BuildTarget.iOS,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"iOS Xcode export failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }
            Debug.Log($"[MobileBuildScript] iOS Xcode export succeeded: {report.summary.totalSize} bytes");
        }
    }
}
