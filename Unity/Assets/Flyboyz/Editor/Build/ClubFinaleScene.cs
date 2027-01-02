using System;
using System.IO;
using Flyboyz.Editor.Generation;
using Flyboyz.Presentation.Combat;
using Flyboyz.Presentation.Flight;
using Flyboyz.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Flyboyz.Editor.Build
{
    public static class ClubFinaleScene
    {
        public const string Path = "Assets/Flyboyz/Scenes/ClubFinale.unity";

        [MenuItem("Flyboyz/Make club finale")]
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
            var floor = Place("floor");
            var start = ClubFinale.Spawn(floor);
            player.transform.SetPositionAndRotation(start, Quaternion.identity);
            player.AddComponent<SparringDefense>();
            player.AddComponent<DefenseAnimator>();
            player.AddComponent<SquadSupport>();
            player.AddComponent<RecruitmentLine>();
            player.AddComponent<ClubFinale>().Configure(floor, Place("ranks"), Place("duel"));
            if (!EditorSceneManager.SaveScene(scene, Path)) throw new IOException(Path);
        }
    }
}
