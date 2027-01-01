using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RubiksCubeTrainer.Editor
{
    public static class BuildScript
    {
        public static void BuildMacStandalone()
        {
            SceneBuilder.BuildAll();

            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.MainScenePath },
                locationPathName = "Builds/Mac/RubiksCubeTrainer.app",
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Mac build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }
            Debug.Log($"[BuildScript] Mac build succeeded: {report.summary.totalSize} bytes");
        }

        public static void BuildWebGL()
        {
            SceneBuilder.BuildAll();

            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.MainScenePath },
                locationPathName = "Builds/WebGL",
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"WebGL build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }
            Debug.Log($"[BuildScript] WebGL build succeeded: {report.summary.totalSize} bytes");
        }
    }
}
