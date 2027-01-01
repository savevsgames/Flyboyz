using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Flyboyz.Editor.Build
{
    /// <summary>Single Windows build path shared by the menu and the command line.</summary>
    public static class WindowsBuild
    {
        private const string OutputPath = "Builds/Windows/Flyboyz.exe";

        [MenuItem("Flyboyz/Build Windows")]
        public static void Build()
        {
            // Throwing makes -batchmode -executeMethod exit with a non-zero code.
            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("No enabled scenes in Build Settings.");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.StrictMode
            });

            var summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Windows build {summary.result} with {summary.totalErrors} error(s).");
            }

            Debug.Log($"Windows build succeeded: {summary.outputPath} ({summary.totalSize} bytes)");
        }
    }
}
