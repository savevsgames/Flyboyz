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
    public static class MountainLiftScene
    {
        public const string Path = "Assets/Flyboyz/Scenes/MountainLift.unity";
        private const string Shell = "Assets/Flyboyz/Generated/Survey/Lift_study_lift/GeneratedBlockout.prefab";

        [MenuItem("Flyboyz/Make mountain lift scene")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            LiftSurvey.Generate();
            var scene = EditorSceneManager.OpenScene("Assets/Flyboyz/Scenes/Bootstrap.unity", OpenSceneMode.Single);
            var pilot = GameObject.Find("/PlayerRoot");
            var course = GameObject.Find("/Course");
            if (!pilot || !course) throw new InvalidDataException("Bootstrap requires Course and PlayerRoot.");
            UnityEngine.Object.DestroyImmediate(course);
            var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Shell), scene);
            var room = root.transform.Find("room.shiter.study_lift");
            var start = room.Find("socket.approach");
            if (!start) throw new InvalidDataException("Missing lift approach.");
            pilot.transform.SetPositionAndRotation(start.position, start.rotation);
            pilot.AddComponent<SparringDefense>();
            pilot.AddComponent<DefenseAnimator>();
            pilot.AddComponent<MountainLift>().Configure(room);
            if (!EditorSceneManager.SaveScene(scene, Path)) throw new IOException(Path);
        }
    }
}
