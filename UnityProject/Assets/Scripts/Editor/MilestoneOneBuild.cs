using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TileExplorer.Editor
{
    /// <summary>
    /// Builds the Milestone 1 Android verification APK cleanly from Editor menu or CLI batchmode.
    /// </summary>
    public static class MilestoneOneBuild
    {
        public const string DefaultAndroidApkPath = "Builds/Android/TileExplorer.apk";

        [MenuItem("TileExplorer/Milestone 1/Build Android APK")]
        public static void BuildAndroidApkFromMenu()
        {
            BuildAndroidApk(interactive: true);
        }

        public static void BuildAndroidApkCli()
        {
            bool succeeded = BuildAndroidApk(interactive: false);
            if (!succeeded)
            {
                throw new InvalidOperationException("Milestone 1 Android APK build failed.");
            }
        }

        public static bool BuildAndroidApk(bool interactive)
        {
            string[] enabledScenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled && File.Exists(scene.path))
                .Select(scene => scene.path)
                .ToArray();

            if (enabledScenes.Length == 0)
            {
                Debug.LogError("[MilestoneOneBuild] No enabled scenes found in EditorBuildSettings.");
                return false;
            }

            string fullOutputPath = Path.GetFullPath(DefaultAndroidApkPath);
            string outputDirectory = Path.GetDirectoryName(fullOutputPath);
            if (!string.IsNullOrEmpty(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = enabledScenes,
                locationPathName = fullOutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };

            string previousIl2CppArgs = PlayerSettings.GetAdditionalIl2CppArgs();
            bool throttledJobs = false;
            if (SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 12000 &&
                (string.IsNullOrWhiteSpace(previousIl2CppArgs) ||
                 previousIl2CppArgs.IndexOf("--jobs", StringComparison.OrdinalIgnoreCase) < 0))
            {
                string combined = string.IsNullOrWhiteSpace(previousIl2CppArgs)
                    ? "--jobs=2 --bee-jobs=2"
                    : previousIl2CppArgs.Trim() + " --jobs=2 --bee-jobs=2";
                PlayerSettings.SetAdditionalIl2CppArgs(combined);
                throttledJobs = true;
            }

            Debug.Log($"[MilestoneOneBuild] Starting Android APK build -> {fullOutputPath} (throttledJobs={throttledJobs})");
            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                if (throttledJobs)
                {
                    PlayerSettings.SetAdditionalIl2CppArgs(previousIl2CppArgs ?? string.Empty);
                }
            }

            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                double sizeMb = summary.totalSize / (1024.0 * 1024.0);
                Debug.Log($"[MilestoneOneBuild] Android APK build SUCCEEDED in {summary.totalTime.TotalSeconds:F1}s ({sizeMb:F2} MB) at {fullOutputPath}");
                return true;
            }

            Debug.LogError($"[MilestoneOneBuild] Android APK build FAILED with result: {summary.result} (errors: {summary.totalErrors}, warnings: {summary.totalWarnings})");
            return false;
        }
    }
}
