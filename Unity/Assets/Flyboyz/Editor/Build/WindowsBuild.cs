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
        private const string TrainingPath = "Builds/Training/Flyboyz.exe";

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

            Build(scenes, OutputPath);
        }

        /// <summary>A build that starts at the outhouse. Make the training scene first.</summary>
        [MenuItem("Flyboyz/Build Windows training")]
        public static void BuildTraining() => Build(new[] { TrainingScene.Path }, TrainingPath);

        /// <summary>A build of the whole opening. Make the opening scene first.</summary>
        [MenuItem("Flyboyz/Build Windows opening")]
        public static void BuildOpening() =>
            Build(new[] { "Assets/Flyboyz/Scenes/Opening.unity" }, "Builds/Opening/Flyboyz.exe");

        [MenuItem("Flyboyz/Build Windows story")]
        public static void BuildStory() => Build(StoryScenes.Paths, "Builds/Story/Flyboyz.exe");

        [MenuItem("Flyboyz/Build Windows club finale")]
        public static void BuildFinale() => Build(new[] { ClubFinaleScene.Path }, "Builds/ClubFinale/Flyboyz.exe");

        private static void Build(string[] scenes, string output)
        {
            string missing = scenes.FirstOrDefault(scene => !File.Exists(scene));
            if (missing != null)
            {
                throw new FileNotFoundException("Make this scene before building it: " + missing);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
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
