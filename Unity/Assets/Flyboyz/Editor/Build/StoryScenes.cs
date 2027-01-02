using System;
using System.IO;
using System.Linq;
using Flyboyz.Core;
using Flyboyz.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Flyboyz.Editor.Build
{
    public static class StoryScenes
    {
        internal static readonly string[] Paths = new[] { StoryPlayer.Menu }.Concat(StoryTable.Rows
            .SelectMany(row => new[] { row.Scene, row.Memory }).Where(scene => scene != null)
            .Select(scene => StoryPlayer.Folder + scene)).Distinct().ToArray();

        [MenuItem("Flyboyz/Make story scenes")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(OpeningScene.Path)) OpeningScene.Generate();
            if (!File.Exists(CurtainRailScene.Path)) CurtainRailScene.Generate();
            if (!File.Exists(AtticScene.Path)) AtticScene.Generate();
            if (!File.Exists(MarketMillScene.Path)) MarketMillScene.Generate();
            Card(StoryPlayer.Safehouse);
            Card(StoryPlayer.Lab);
            Card(StoryPlayer.Menu);
        }

        private static void Card(string path)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Story camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.05f,.09f,.12f);
            if (path == StoryPlayer.Menu) new GameObject("Story").AddComponent<StoryPlayer>();
            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException(path);
        }
    }
}
