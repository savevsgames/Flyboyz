using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Flyboyz.Editor.Generation
{
    public static class SurveyRoomGenerator
    {
        private const string Source = "Assets/Flyboyz/Editor/Generation/SurveyRooms.json";
        private const string Output = "Assets/Flyboyz/Generated/Survey";
        private static readonly Dictionary<string,string> Palette = new Dictionary<string,string>
        {
            {"deck","#26384A"}, {"steel","#506982"}, {"brass","#CA864D"},
            {"ice","#A4F8FF"}, {"amber","#FFB33A"}, {"red","#FD6450"}
        };

#pragma warning disable 0649 // Deserialized from the checked-in survey bake.
        [Serializable] private class Layout { public Room[] rooms; }
        [Serializable] private class Room
        {
            public string key;
            public float[] origin;
            public Part[] parts;
            public Marker[] markers;
        }
        [Serializable] private class Part
        {
            public string key, tint;
            public float[] centre, size;
            public bool solid;
        }
        [Serializable] private class Marker
        {
            public string key;
            public float[] centre, forward;
        }
#pragma warning restore 0649

        [MenuItem("Flyboyz/P3/Generate intact headquarters")]
        public static void GenerateOpening()
        {
            GenerateInspection("OpeningRooms", "Opening",
                "hangar", "atrium", "barracks", "training", "engineering", "i8_command", "serum_lab");
        }

        internal static void GenerateInspection(string file, string prefix, params string[] suffixes)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || LayerMask.NameToLayer("World") != 6)
                throw new InvalidOperationException("Generate outside Play with World on layer 6.");
            var path = "Assets/Flyboyz/Editor/Generation/" + file + ".json";
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (!asset) throw new FileNotFoundException(path);
            var rooms = JsonUtility.FromJson<Layout>(asset.text).rooms;
            if (rooms.Length != suffixes.Length) throw new InvalidDataException(path);
            for (int i = 0; i < rooms.Length; ++i)
            {
                if (rooms[i].key != "room.shiter." + suffixes[i]) throw new InvalidDataException(path);
                Validate(rooms[i]);
            }
            EnsureFolder("Assets/Flyboyz", "Generated");
            EnsureFolder("Assets/Flyboyz/Generated", "Survey");
            var palette = new Dictionary<string,Material>();
            foreach (var entry in Palette) palette.Add(entry.Key, Surface(entry.Key,entry.Value));
            for (int i = 0; i < rooms.Length; ++i)
                GenerateRoom(rooms[i], prefix + "_" + suffixes[i], palette);
            Debug.Log($"P3 {prefix} PASS: {rooms.Length} inspection prefabs verified.");
        }

        [MenuItem("Flyboyz/P3/Generate hangar and atrium")]
        public static void Generate()
        {
            GeneratePair(Source, "room.shiter.hangar", "room.shiter.atrium", "Hangar", "Atrium", "SURVEY");
        }

        [MenuItem("Flyboyz/P3/Generate engineering and serum lab")]
        public static void GenerateRescue()
        {
            GeneratePair("Assets/Flyboyz/Editor/Generation/RescueRooms.json",
                "room.shiter.engineering", "room.shiter.serum_lab", "Engineering", "SerumLab", "RESCUE");
        }

        private static void GeneratePair(string path, string first, string second, string firstFolder,
            string secondFolder, string label)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || LayerMask.NameToLayer("World") != 6)
                throw new InvalidOperationException("Generate outside Play with World on layer 6.");
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (!source) throw new FileNotFoundException(path);
            var rooms = JsonUtility.FromJson<Layout>(source.text).rooms;
            if (rooms.Length != 2 || rooms[0].key != first || rooms[1].key != second)
                throw new InvalidDataException($"Expected {first} and {second}, in order.");
            foreach (var room in rooms) Validate(room);
            EnsureFolder("Assets/Flyboyz", "Generated");
            EnsureFolder("Assets/Flyboyz/Generated", "Survey");
            var palette = new Dictionary<string,Material>();
            foreach (var entry in Palette) palette.Add(entry.Key, Surface(entry.Key, entry.Value));
            GenerateRoom(rooms[0], firstFolder, palette);
            GenerateRoom(rooms[1], secondFolder, palette);
            Debug.Log($"P3 {label} PASS: both room prefabs verified.");
        }

        private static string Socket(string key) =>
            key.StartsWith("anchor.", StringComparison.Ordinal) ? key : "socket." + key;

        private static void Validate(Room room)
        {
            Point(room.origin);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (room.parts.Length == 0 || room.markers.Length == 0) throw new InvalidDataException(room.key);
            foreach (var p in room.parts)
            {
                var size = Point(p.size);
                Point(p.centre);
                if (!names.Add(p.key) || !Palette.ContainsKey(p.tint) || size.x <= 0 || size.y <= 0 || size.z <= 0)
                    throw new InvalidDataException(p.key);
            }
            foreach (var m in room.markers)
            {
                Point(m.centre);
                if (!names.Add(Socket(m.key)) || Point(m.forward).sqrMagnitude != 1f)
                    throw new InvalidDataException(m.key);
            }
        }

        private static void GenerateRoom(Room room, string folder, Dictionary<string,Material> palette)
        {
            EnsureFolder(Output, folder);
            string path = Output + "/" + folder + "/GeneratedBlockout.prefab";
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("GeneratedBlockout");
                SceneManager.MoveGameObjectToScene(root, preview);
                var origin = Point(room.origin);
                var group = Child(root.transform,room.key);
                group.localPosition = origin;
                foreach (var p in room.parts)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    SceneManager.MoveGameObjectToScene(go, preview);
                    go.name = p.key;
                    go.transform.SetParent(group,false);
                    go.transform.localPosition = Point(p.centre) - origin;
                    go.transform.localScale = Point(p.size);
                    go.GetComponent<MeshRenderer>().sharedMaterial = palette[p.tint];
                    if (p.solid) go.layer = 6;
                    else UnityEngine.Object.DestroyImmediate(go.GetComponent<BoxCollider>());
                }
                foreach (var m in room.markers)
                {
                    var t = Child(group,Socket(m.key));
                    t.localPosition = Point(m.centre) - origin;
                    var forward = Point(m.forward);
                    t.localRotation = Quaternion.LookRotation(forward, forward.y == 0 ? Vector3.up : Vector3.forward);
                }
                var saved = PrefabUtility.SaveAsPrefabAsset(root,path,out bool ok);
                if (!ok || !saved) throw new IOException(path);
                var shell = saved.transform.Find(room.key);
                if (!shell || shell.localPosition != origin || shell.childCount != room.parts.Length+room.markers.Length)
                    throw new InvalidDataException(room.key);
                foreach (var p in room.parts)
                {
                    var t = shell.Find(p.key);
                    if (!t || t.localPosition != Point(p.centre)-origin || t.localScale != Point(p.size)
                        || t.GetComponent<MeshRenderer>().sharedMaterial != palette[p.tint])
                        throw new InvalidDataException(p.key);
                    var c = t.GetComponent<Collider>();
                    if (p.solid ? !(c is BoxCollider) || !c.enabled || c.isTrigger || t.gameObject.layer != 6 : c != null)
                        throw new InvalidDataException(p.key);
                }
                foreach (var m in room.markers)
                {
                    var t = shell.Find(Socket(m.key));
                    if (!t || t.localPosition != Point(m.centre)-origin || t.forward != Point(m.forward)
                        || t.GetComponents<Component>().Length != 1)
                        throw new InvalidDataException(m.key);
                }
                Debug.Log($"{room.key} {room.parts.Length} parts, {room.markers.Length} sockets");
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name);
            SceneManager.MoveGameObjectToScene(child,parent.gameObject.scene);
            child.transform.SetParent(parent,false);
            return child.transform;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent+"/"+name) && string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent,name)))
                throw new IOException(parent+"/"+name);
        }

        private static Vector3 Point(float[] p)
        {
            if (p == null || p.Length != 3) throw new InvalidDataException("Expected XYZ.");
            foreach (float x in p)
                if (float.IsNaN(x) || float.IsInfinity(x)) throw new InvalidDataException("Invalid coordinate.");
            return new Vector3(p[0],p[1],p[2]);
        }

        [MenuItem("Flyboyz/P3/Generate barracks, I8 and training")]
        public static void GenerateBranches()
        {
            GenerateSet("Assets/Flyboyz/Editor/Generation/BranchRooms.json",
                new[] { "room.shiter.barracks", "room.shiter.i8_command", "room.shiter.training" },
                new[] { "Barracks", "I8Command", "Training" });
            Debug.Log("P3 BRANCHES PASS: barracks, command and training verified.");
        }

        [MenuItem("Flyboyz/P3/Generate settled escape")]
        public static void GenerateEscape()
        {
            GenerateSet("Assets/Flyboyz/Editor/Generation/EscapeRooms.json",
                new[] { "room.shiter.serum_lab", "room.shiter.engineering", "room.shiter.atrium",
                    "room.shiter.i8_command", "room.shiter.training", "room.shiter.barracks", "room.shiter.hangar" },
                new[] { "EscapeLab", "EscapeEngineering", "EscapeAtrium", "EscapeI8",
                    "EscapeTraining", "EscapeBarracks", "EscapeHangar" });
            Debug.Log("P3 ESCAPE PASS: seven settled room prefabs verified.");
        }

        [MenuItem("Flyboyz/P3/Generate joined escape")]
        public static void GenerateSettled()
        {
            GenerateSet("Assets/Flyboyz/Editor/Generation/SettledRooms.json",
                new[] { "room.shiter.serum_lab", "room.shiter.engineering", "room.shiter.atrium",
                    "room.shiter.i8_command", "room.shiter.training", "room.shiter.barracks", "room.shiter.hangar" },
                new[] { "SettledLab", "SettledEngineering", "SettledAtrium", "SettledI8",
                    "SettledTraining", "SettledBarracks", "SettledHangar" });
            Debug.Log("P3 SETTLED PASS");
        }

        private static void GenerateSet(string path, string[] ids, string[] folders)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || LayerMask.NameToLayer("World") != 6)
                throw new InvalidOperationException("Generate outside Play with World on layer 6.");
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (!source) throw new FileNotFoundException(path);
            var rooms = JsonUtility.FromJson<Layout>(source.text).rooms;
            if (rooms.Length != ids.Length) throw new InvalidDataException(path);
            for (int i = 0; i < rooms.Length; ++i)
            {
                if (rooms[i].key != ids[i]) throw new InvalidDataException(ids[i]);
                Validate(rooms[i]);
            }
            EnsureFolder("Assets/Flyboyz", "Generated");
            EnsureFolder("Assets/Flyboyz/Generated", "Survey");
            var palette = new Dictionary<string,Material>();
            foreach (var entry in Palette) palette.Add(entry.Key, Surface(entry.Key,entry.Value));
            for (int i = 0; i < rooms.Length; ++i)
                GenerateRoom(rooms[i],folders[i],palette);
        }

        private static Material Surface(string key, string html)
        {
            string path = Output + "/" + key + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool luminous = key == "ice" || key == "amber" || key == "red";
            var shader = Shader.Find("Universal Render Pipeline/" + (luminous ? "Unlit" : "Lit"));
            if (!shader || !ColorUtility.TryParseHtmlString(html,out var color))
                throw new InvalidDataException(key);
            if (!material)
            {
                material = new Material(shader);
                material.SetColor("_BaseColor",color);
                AssetDatabase.CreateAsset(material,path);
            }
            else if (material.shader != shader || !material.GetColor("_BaseColor").Equals(color))
            {
                material.shader = shader;
                material.SetColor("_BaseColor",color);
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }
            return material;
        }
    }
}
