using System;
using Flyboyz.Presentation.Combat;
using Flyboyz.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Flyboyz.Editor.Build
{
    // Standalone room until the Atlas study lands. Do not replace Training or Opening.
    public static class AtticScene
    {
        public const string Path = "Assets/Flyboyz/Scenes/Attic.unity";

        [MenuItem("Flyboyz/Make attic scene")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene("Assets/Flyboyz/Scenes/Bootstrap.unity", OpenSceneMode.Single);
            UnityEngine.Object.DestroyImmediate(GameObject.Find("/Course"));
            var pilot = GameObject.Find("/PlayerRoot");
            if (!pilot || LayerMask.NameToLayer("World") != 6) throw new InvalidOperationException("Check pilot and World.");
            var socket = new GameObject("AtticStudy").transform;
            Transform Mark(string label, Vector3 at)
            {
                var child = new GameObject(label).transform;
                child.SetParent(socket, false);
                child.position = at;
                return child;
            }
            void Board(string label, Vector3 at, Vector3 size)
            {
                var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                board.transform.SetParent(socket, false);
                board.name = label;
                board.layer = 6;
                board.transform.position = at;
                board.transform.localScale = size;
            }
            var room = new Bounds(new Vector3(0,7,0), new Vector3(32,14,32));
            Board("Floor", Vector3.down * .5f, new Vector3(34,1,34));
            Board("Ceiling", Vector3.up * 14.5f, new Vector3(34,1,34));
            foreach (int sign in new[] { -1, 1 })
            {
                Board("End " + sign, new Vector3(0,7,sign * 16.5f), new Vector3(32,14,1));
                Board("Side " + sign, new Vector3(sign * 16.5f,7,0), new Vector3(1,14,34));
                Board("Training step " + sign, new Vector3(sign * 11,sign > 0 ? 4 : 7,4), new Vector3(4,.4f,6));
            }
            Board("Bedding", new Vector3(0,.35f,-4), new Vector3(4,.7f,3));
            var bed = Mark("Bed", new Vector3(0,1.5f,-4));
            var entry = Mark("AssassinEntry", new Vector3(0,5,5));
            var exit = Mark("MomExit", new Vector3(-14,10,10));
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Flyboyz/Presentation/Characters/Kid/Kid.prefab");
            var mom = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
            mom.name = "Mom";
            mom.transform.SetPositionAndRotation(new Vector3(1.1f,1.7f,-2.3f), Quaternion.Euler(0,210,0));
            mom.transform.localScale *= 1 / .72f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(mom);
            PrefabUtility.RecordPrefabInstancePropertyModifications(mom.transform);
            var light = Mark("Lamp", new Vector3(0,11,-2)).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.intensity = 350;
            light.range = 38;
            light.color = new Color(1,.82f,.6f);
            pilot.transform.SetPositionAndRotation(bed.position, bed.rotation);
            pilot.AddComponent<SparringDefense>();
            pilot.AddComponent<DefenseAnimator>();
            pilot.AddComponent<AtticDirector>().Configure(bed, mom.transform, exit, entry, room);
            if (!EditorSceneManager.SaveScene(scene, Path)) throw new InvalidOperationException("Could not save " + Path);
        }
    }
}
