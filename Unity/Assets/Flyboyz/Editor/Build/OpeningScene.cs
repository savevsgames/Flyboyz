using System;
using System.IO;
using Flyboyz.Editor.Generation;
using Flyboyz.Presentation.Combat;
using Flyboyz.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Flyboyz.Editor.Build
{
    public static class OpeningScene
    {
        public const string Path = "Assets/Flyboyz/Scenes/Opening.unity";
        private const string Survey = "Assets/Flyboyz/Generated/Survey/";
        private const string Kid = "Assets/Flyboyz/Presentation/Characters/Kid/Kid.prefab";
        private static readonly string[] Rooms =
            { "hangar", "atrium", "barracks", "training", "engineering", "i8_command", "serum_lab" };
        private static readonly string[] OriginalReturn =
            { "SettledHangar", "SettledAtrium", "SettledBarracks", "SettledTraining",
              "SettledEngineering", "SettledI8", "SettledLab" };

        [MenuItem("Flyboyz/Make opening scene")]
        public static void Generate() => Build(true);

        // Alternate bake for comparing collision seams in a separate run.
        public static void GenerateOriginal() => Build(false);

        // #113 wrappers are an optional inspection pass. Each already owns a Joined room.
        public static void GenerateDressed() => Build(true, true);

        private static Transform Room(Transform instance, string suffix)
        {
            string id = "room.shiter." + suffix;
            Transform match = null;
            foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
            {
                if (child.name != id) continue;
                if (match != null) throw new InvalidDataException("Duplicate shell " + id);
                match = child;
            }
            return match ?? throw new InvalidDataException("Missing shell " + id);
        }

        private static void Build(bool joined, bool dressed = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play before generating Opening.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (dressed)
            {
                foreach (string state in new[] { "DressedOpening_", "DressedSettled_" })
                foreach (string suffix in Rooms)
                    if (!File.Exists(Survey + state + suffix + "/GeneratedBlockout.prefab"))
                        throw new InvalidDataException("Generate both PanelSurvey sets and RoomPropSurvey first.");
            }
            else if (joined)
            {
                PanelSurvey.Generate();
                PanelSurvey.GenerateReturn();
            }
            else
            {
                SurveyRoomGenerator.GenerateOpening();
                SurveyRoomGenerator.GenerateSettled();
            }
            SurveyRoomGenerator.GenerateRescue();
            ParkSurvey.Generate();
            VeteranSurvey.Generate();
            CutawaySurvey.Generate();
            AtriumSigns.Generate();
            var opening = CopySurvey(joined ? "JoinedOpeningRooms" : "OpeningRooms");
            var flood = CopySurvey("FloodSurvey");

            Scene scene = EditorSceneManager.OpenScene("Assets/Flyboyz/Scenes/Bootstrap.unity", OpenSceneMode.Single);
            var course = GameObject.Find("/Course");
            var player = GameObject.Find("/PlayerRoot");
            if (!course || !player || !player.TryGetComponent(out FlightController pilot))
                throw new InvalidOperationException("Bootstrap requires Course and PlayerRoot with FlightController.");
            UnityEngine.Object.DestroyImmediate(course);

            var intact = new GameObject("Intact").transform;
            var closed = new GameObject("Closed").transform;
            var damaged = new GameObject("Damaged").transform;
            Transform lab = null;
            for (int i = 0; i < Rooms.Length; i++)
            {
                string suffix = Rooms[i];
                string before = dressed ? "DressedOpening_" : joined ? "JoinedOpening_" : "Opening_";
                string after = dressed ? "DressedSettled_" + suffix :
                    joined ? "JoinedSettled_" + suffix : OriginalReturn[i];
                var shell = Room(Place(before + suffix, intact), suffix);
                if (suffix == "hangar" || suffix == "serum_lab") after = "Veteran_" + suffix;
                Room(Place(after, damaged), suffix);
                if (suffix == "serum_lab") lab = shell;
            }
            Place("Engineering", closed);
            var rescueLab = Room(Place("SerumLab", closed), "serum_lab");
            var exitLab = damaged.Find("Veteran_serum_lab/room.shiter.serum_lab");
            // Keep the original leaf and the staging sockets until release.
            foreach (Transform part in exitLab)
                if (part.name.StartsWith("coil.") || part.name.StartsWith("band."))
                    UnityEngine.Object.Instantiate(part, rescueLab, true);
            var cutaway = Place("Cutaway_study_ranks", null);
            cutaway.gameObject.SetActive(false);
            Place("Surface_park_lids", intact);
            Place("Beacons_atrium_signs", null);
            var park = Place("Surface_park", null);
            var start = park.Find("room.shiter.park/socket.start");
            if (!start) throw new InvalidDataException("Missing park start.");
            closed.gameObject.SetActive(false);
            damaged.gameObject.SetActive(false);

            player.transform.SetPositionAndRotation(start.position, start.rotation);
            player.AddComponent<SparringDefense>();
            player.AddComponent<DefenseAnimator>();
            var kid = Instance(Kid, scene, "Kid");
            kid.SetPositionAndRotation(start.position - start.forward * 2f, start.rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(kid);
            var veterans = new Transform[4];
            for (int i = 0; i < veterans.Length; i++)
            {
                var veteran = Instance(Kid, scene, "Veteran" + (i + 1));
                veteran.localScale *= 1f / 0.72f;
                veteran.position = lab.Find("anchor.shiter.pod_0" + (i + 1)).position;
                PrefabUtility.RecordPrefabInstancePropertyModifications(veteran);
                veterans[i] = veteran;
            }
            player.AddComponent<OpeningDirector>().Configure(
                pilot, kid, veterans, intact, damaged, opening, flood, closed, CopySurvey("AttackSurvey"), cutaway);

            if (!EditorSceneManager.SaveScene(scene, Path)) throw new IOException("Could not save " + Path);
            Debug.Log("Opening saved using " + opening.name + " at " + Path);
        }

        private static TextAsset CopySurvey(string name)
        {
            string file = name + ".json";
            string output = Survey + file;
            File.Copy("Assets/Flyboyz/Editor/Generation/" + file, output, true);
            AssetDatabase.ImportAsset(output, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<TextAsset>(output) ?? throw new IOException(output);
        }

        private static Transform Instance(string path, Scene scene, string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!asset) throw new FileNotFoundException(path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
            instance.name = name;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            return instance.transform;
        }

        private static Transform Place(string folder, Transform parent)
        {
            var room = Instance(Survey + folder + "/GeneratedBlockout.prefab", SceneManager.GetActiveScene(), folder);
            room.SetParent(parent, false);
            foreach (var mark in room.GetComponentsInChildren<Transform>())
            {
                if (!mark.name.StartsWith("socket.light", StringComparison.Ordinal)) continue;
                var light = new GameObject("RoomLight").AddComponent<Light>();
                light.transform.SetParent(mark, false);
                light.type = LightType.Point;
                light.shadows = LightShadows.None;
                // The lab's side bay is small. Its walls stand four units from the lamp and would turn white.
                light.intensity = mark.name == "socket.light.bay" ? 40f : 260f;
                light.range = 54f;
            }
            return room;
        }
    }
}
