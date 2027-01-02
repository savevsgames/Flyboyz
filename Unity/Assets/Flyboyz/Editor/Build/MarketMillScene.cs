using System;
using System.IO;
using Flyboyz.Editor.Generation;
using Flyboyz.Presentation.Combat;
using Flyboyz.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Flyboyz.Editor.Build
{
    public static class MarketMillScene
    {
        public const string Path = "Assets/Flyboyz/Scenes/MarketMill.unity";
        private const string Shell = "Assets/Flyboyz/Generated/Survey/Mill_study_mill/GeneratedBlockout.prefab";

        [MenuItem("Flyboyz/Make market mill scene")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            MillSurvey.Generate();
            var scene = EditorSceneManager.OpenScene("Assets/Flyboyz/Scenes/Bootstrap.unity", OpenSceneMode.Single);
            var pilot = GameObject.Find("/PlayerRoot");
            var course = GameObject.Find("/Course");
            if (!pilot || !course) throw new InvalidDataException("Bootstrap requires Course and PlayerRoot.");
            UnityEngine.Object.DestroyImmediate(course);
            var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Shell), scene);
            var room = root.transform.Find("room.shiter.study_mill");
            var start = room.Find("socket.flight.0");
            if (!start) throw new InvalidDataException("Market mill needs the flight entry.");
            pilot.transform.SetPositionAndRotation(start.position, start.rotation);
            pilot.AddComponent<SparringDefense>();
            pilot.AddComponent<DefenseAnimator>();
            pilot.AddComponent<MarketMill>().Configure(room);
            if (!EditorSceneManager.SaveScene(scene, Path)) throw new IOException(Path);
        }
    }
}
