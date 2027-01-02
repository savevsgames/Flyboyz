using System;
using System.IO;
using Flyboyz.Editor.Generation;
using Flyboyz.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Flyboyz.Editor.Build
{
    public static class ClubEscapeScene
    {
        public const string Path = "Assets/Flyboyz/Scenes/ClubEscape.unity";

        [MenuItem("Flyboyz/Make club escape scene")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            JanuarySurvey.Generate();
            var scene = EditorSceneManager.OpenScene("Assets/Flyboyz/Scenes/Bootstrap.unity", OpenSceneMode.Single);
            Transform Place(string suffix)
            {
                var path = "Assets/Flyboyz/Generated/Survey/January_study_" + suffix + "/GeneratedBlockout.prefab";
                var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), scene);
                return root.transform.Find("room.shiter.study_" + suffix);
            }

            var player = GameObject.Find("/PlayerRoot");
            var course = GameObject.Find("/Course");
            if (!player || !course) throw new InvalidDataException("Bootstrap requires Course and PlayerRoot.");
            UnityEngine.Object.DestroyImmediate(course);
            Place("floor");
            var ranks = Place("ranks");
            var duel = Place("duel");
            var entry = ranks.Find("socket.flight.5");
            player.transform.SetPositionAndRotation(entry.position, entry.rotation);
            player.AddComponent<ClubWorks>().Configure(ranks, duel);
            if (!EditorSceneManager.SaveScene(scene, Path)) throw new IOException(Path);
        }
    }
}
