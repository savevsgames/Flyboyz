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
    public static class MantisScene
    {
        public const string Path = "Assets/Flyboyz/Scenes/Mantis.unity";

        [MenuItem("Flyboyz/Make Mantis scene")]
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
            var pilot = GameObject.Find("/PlayerRoot");
            var course = GameObject.Find("/Course");
            if (!pilot || !course) throw new InvalidDataException("Bootstrap requires Course and PlayerRoot.");
            UnityEngine.Object.DestroyImmediate(course);
            Place("floor");
            Place("ranks");
            var duel = Place("duel");
            var start = duel.Find("socket.club.view");
            pilot.transform.SetPositionAndRotation(start.position,
                Quaternion.LookRotation(duel.Find("socket.flight.3").position - start.position));
            pilot.AddComponent<SparringDefense>();
            pilot.AddComponent<DefenseAnimator>();
            pilot.AddComponent<MantisEncounter>().Configure(duel);
            if (!EditorSceneManager.SaveScene(scene, Path)) throw new IOException(Path);
        }
    }
}
