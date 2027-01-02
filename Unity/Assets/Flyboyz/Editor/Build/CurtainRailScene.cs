using System;
using Flyboyz.Presentation.Flight;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Flyboyz.Editor.Build
{
    public static class CurtainRailScene
    {
        public const string Path = "Assets/Flyboyz/Scenes/CurtainRail.unity";

        [MenuItem("Flyboyz/Make curtain rail flashback")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene("Assets/Flyboyz/Scenes/Bootstrap.unity", OpenSceneMode.Single);
            var pilot = GameObject.Find("/PlayerRoot");
            var course = GameObject.Find("/Course");
            if (!pilot || !course || LayerMask.NameToLayer("World") != 6)
                throw new InvalidOperationException("Check Bootstrap pilot, Course and World.");
            UnityEngine.Object.DestroyImmediate(course);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Flyboyz/Presentation/Characters/Kid/Kid.prefab");
            var dad = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
            dad.name = "Dad";
            dad.transform.position = CurtainRailSpy.Spawn + Vector3.left * 1.5f;
            dad.transform.localScale *= 1 / .72f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(dad);
            PrefabUtility.RecordPrefabInstancePropertyModifications(dad.transform);
            pilot.transform.SetPositionAndRotation(CurtainRailSpy.Spawn, Quaternion.identity);
            pilot.AddComponent<CurtainRailSpy>().Configure(dad.transform);
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.position = new Vector3(0, 12, 15);
            lamp.type = LightType.Point;
            lamp.color = new Color(1, .85f, .68f);
            lamp.intensity = 1400;
            lamp.range = 70;
            if (!EditorSceneManager.SaveScene(scene, Path)) throw new InvalidOperationException("Could not save " + Path);
        }
    }
}
