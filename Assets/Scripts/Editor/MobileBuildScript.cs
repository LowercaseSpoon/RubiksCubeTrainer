using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace RubiksCubeTrainer.Editor
{
    /// <summary>
    /// Mobile build entry points for Android (APK/AAB) and iOS (Xcode project).
    /// Explicitly switches active build target before SceneBuilder &amp; BuildPlayer
    /// so URP shader prefiltering/stripping never drops ForwardLit/Unlit passes.
    /// Fails loudly when the corresponding Unity Hub PlaybackEngine module is missing.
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

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.Log("[MobileBuildScript] Switching active build target to Android...");
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            EnsureMobilePipelineActive();
            SceneBuilder.BuildAll();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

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

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
            {
                Debug.Log("[MobileBuildScript] Switching active build target to iOS...");
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
            }

            EnsureMobilePipelineActive();
            SceneBuilder.BuildAll();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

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

        private static void EnsureMobilePipelineActive()
        {
            RenderPipelineAsset mobileRp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (mobileRp == null)
            {
                throw new InvalidOperationException("Missing Assets/Settings/Mobile_RPAsset.asset");
            }
            if (GraphicsSettings.defaultRenderPipeline == null)
            {
                GraphicsSettings.defaultRenderPipeline = mobileRp;
                Debug.Log("[MobileBuildScript] Assigned GraphicsSettings.defaultRenderPipeline = Mobile_RPAsset.");
            }
            QualitySettings.SetQualityLevel(0, true);
            Debug.Log($"[MobileBuildScript] Active quality={QualitySettings.names[QualitySettings.GetQualityLevel()]}, RP={GraphicsSettings.currentRenderPipeline?.name}");
        }
    }
}
