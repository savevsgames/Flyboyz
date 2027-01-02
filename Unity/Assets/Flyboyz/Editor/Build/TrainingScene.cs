using System;
using Flyboyz.Presentation.Combat;
using Flyboyz.Presentation.Flight;
using Flyboyz.Presentation.Training;
using Flyboyz.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Flyboyz.Editor.Build
{
    /// <summary>
    /// Makes Training.unity from Bootstrap: the same player, camera and input, with the outhouse, pipe and training
    /// room in place of the practice course. Run it again after either of them changes, so edit those, not the scene.
    /// </summary>
    public static class TrainingScene
    {
        public const string Path = "Assets/Flyboyz/Scenes/Training.unity";

        private const string Bootstrap = "Assets/Flyboyz/Scenes/Bootstrap.unity";
        private const string Blockout = "Assets/Flyboyz/Generated/GeneratedBlockout.prefab";
        private const string Partner = "Assets/Flyboyz/Presentation/Characters/SparringPartner/SparringPartner.prefab";
        private const string Anchor = "anchor.shiter.";

        [MenuItem("Flyboyz/Make training scene")]
        public static void Generate()
        {
            Scene scene = EditorSceneManager.OpenScene(Bootstrap, OpenSceneMode.Single);
            UnityEngine.Object.DestroyImmediate(Find("/Course"));

            var place = (GameObject)PrefabUtility.InstantiatePrefab(Load(Blockout), scene);
            Transform start = Child(place, Anchor + "player_start");
            var player = Find("/PlayerRoot");
            player.transform.SetPositionAndRotation(start.position, start.rotation);
            player.AddComponent<SparringDefense>(); // the partners fight back only when he has this
            player.AddComponent<DefenseAnimator>();

            Light(place, "light.hut", 4000f, 260f);
            Light(place, "light.shaft", 100f, 90f);
            Light(place, "light.link", 40f, 40f);
            Light(place, "light.arena.0", 240f, 60f);
            Light(place, "light.arena.1", 240f, 60f).shadows = LightShadows.Soft; // One only: a lamp draws six shadow maps.

            var spots = new Transform[3];
            for (int i = 0; i < spots.Length; i++)
            {
                spots[i] = Child(place, Anchor + "training_enemy_0" + (i + 1));
            }

            new GameObject("TrainingRoom").AddComponent<TrainingRoom>().Connect(
                player.GetComponent<FlightController>(), player.GetComponent<FlightInputDriver>(),
                Child(place, Anchor + "training_entry"), spots, Load(Partner));

            if (!EditorSceneManager.SaveScene(scene, Path))
            {
                throw new InvalidOperationException("Could not save " + Path);
            }

            Debug.Log("Training scene saved: " + Path);
        }

        private static Light Light(GameObject place, string socket, float intensity, float range)
        {
            var light = new GameObject(socket).AddComponent<Light>();
            light.transform.position = Child(place, socket).position;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.9f, 0.75f);
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        private static GameObject Load(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return asset != null ? asset : throw new InvalidOperationException("Missing " + path);
        }

        private static GameObject Find(string path)
        {
            GameObject found = GameObject.Find(path);
            return found != null ? found : throw new InvalidOperationException("Bootstrap has no " + path);
        }

        private static Transform Child(GameObject place, string name)
        {
            Transform found = place.transform.Find(name);
            return found != null ? found : throw new InvalidOperationException("The blockout has no " + name);
        }
    }
}
