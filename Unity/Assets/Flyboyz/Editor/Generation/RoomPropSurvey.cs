using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Flyboyz.Editor.Generation
{
    // A new wrapper prefab references the verified Joined room without editing it.
    public static class RoomPropSurvey
    {
        private const string Folder = "Assets/Flyboyz/Generated/Survey";
        private const string Source = "Assets/Flyboyz/Editor/Generation/RoomProps.json";
#pragma warning disable 0649
        [Serializable] private class Layout { public Level[] sets; }
        [Serializable] private class Level { public string state; public Room[] rooms; }
        [Serializable] private class Room { public string key, code; public Group[] groups; }
        [Serializable] private class Group { public string host; public float[] centre, size; public Piece[] pieces; }
        [Serializable] private class Piece { public string key, tint, axis; public float[] centre, size; }
#pragma warning restore 0649

        private static Vector3 V(float[] point)
        {
            if (point == null || point.Length != 3) throw new InvalidDataException(Source);
            return new Vector3(point[0], point[1], point[2]);
        }

        [MenuItem("Flyboyz/P3/Generate first room props")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || LayerMask.NameToLayer("World") != 6)
                throw new InvalidOperationException("Run outside Play with World on layer 6.");
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(Source);
            if (!asset) throw new FileNotFoundException(Source);
            var data = JsonUtility.FromJson<Layout>(asset.text);
            if (data.sets.Length != 2) throw new InvalidDataException(Source);
            foreach (var set in data.sets)
            {
                if ((set.state != "Opening" && set.state != "Settled") || set.rooms.Length != 7)
                    throw new InvalidDataException(set.state);
                foreach (var room in set.rooms) Build(set.state, room);
            }
            Debug.Log("P3 ROOM PROPS PASS: verified 14 wrappers");
        }

        private static void Build(string state, Room room)
        {
            if (!room.key.StartsWith("room.shiter.", StringComparison.Ordinal))
                throw new InvalidDataException(room.key);
            string suffix = state + "_" + room.key.Substring("room.shiter.".Length);
            string path = Folder + "/Joined" + suffix + "/GeneratedBlockout.prefab";
            var basis = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!basis) throw new FileNotFoundException("Generate both PanelSurvey sets first", path);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("Dressed" + suffix);
                SceneManager.MoveGameObjectToScene(root, scene);
                var joined = (GameObject)PrefabUtility.InstantiatePrefab(basis, scene);
                joined.transform.SetParent(root.transform, false);
                var shell = joined.transform.Find(room.key);
                if (!shell) throw new InvalidDataException(room.key);
                foreach (var group in room.groups)
                {
                    var host = shell.Find(group.host);
                    if (!host || host.position != V(group.centre) || host.localScale != V(group.size))
                        throw new InvalidDataException("Stale Joined geometry at " + group.host);
                    var proxy = host.GetComponent<MeshRenderer>();
                    if (!proxy) throw new InvalidDataException(group.host);
                    var detail = new GameObject(room.code + "." + group.host);
                    SceneManager.MoveGameObjectToScene(detail, scene);
                    detail.transform.SetParent(root.transform, false);
                    detail.transform.position = host.position;
                    var near = new Renderer[group.pieces.Length];
                    for (int i = 0; i < near.Length; ++i)
                        near[i] = Shape(group.pieces[i], detail.transform, scene);
                    var lod = detail.AddComponent<LODGroup>();
                    lod.SetLODs(new[] { new LOD(.09f, near), new LOD(0f, new Renderer[] { proxy }) });
                    lod.RecalculateBounds();
                }
                string output = "Dressed" + suffix;
                if (!AssetDatabase.IsValidFolder(Folder + "/" + output) &&
                    string.IsNullOrEmpty(AssetDatabase.CreateFolder(Folder, output)))
                    throw new IOException(output);
                var saved = PrefabUtility.SaveAsPrefabAsset(root,
                    Folder + "/" + output + "/GeneratedBlockout.prefab", out bool ok);
                if (!ok || !saved) throw new IOException(output);
                Verify(saved, basis, room);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static MeshRenderer Shape(Piece p, Transform parent, Scene scene)
        {
            var size = V(p.size);
            var shape = GameObject.CreatePrimitive(p.axis == "box" ? PrimitiveType.Cube : PrimitiveType.Cylinder);
            SceneManager.MoveGameObjectToScene(shape, scene);
            UnityEngine.Object.DestroyImmediate(shape.GetComponent<Collider>());
            shape.name = p.key;
            var t = shape.transform;
            t.SetParent(parent, false);
            t.localPosition = V(p.centre);
            // Unity's cylinder has unit diameter and height two along local Y.
            switch (p.axis)
            {
                case "box": t.localScale = size; break;
                case "x":
                    t.localRotation = Quaternion.Euler(0, 0, 90);
                    t.localScale = new Vector3(size.y, size.x / 2, size.z);
                    break;
                case "y": t.localScale = new Vector3(size.x, size.y / 2, size.z); break;
                case "z":
                    t.localRotation = Quaternion.Euler(90, 0, 0);
                    t.localScale = new Vector3(size.x, size.z / 2, size.y);
                    break;
                default: throw new InvalidDataException(p.axis);
            }
            var renderer = shape.GetComponent<MeshRenderer>();
            var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/" + p.tint + ".mat");
            if (!material) throw new InvalidDataException(p.tint);
            renderer.sharedMaterial = material;
            return renderer;
        }

        [MenuItem("Flyboyz/P3/Generate second room props")]
        public static void GenerateTrim()
        {
            const string source = "Assets/Flyboyz/Editor/Generation/RoomTrim.json";
            if (EditorApplication.isPlayingOrWillChangePlaymode || LayerMask.NameToLayer("World") != 6)
                throw new InvalidOperationException("Run outside Play with World on layer 6.");
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(source);
            if (!asset) throw new FileNotFoundException(source);
            var data = JsonUtility.FromJson<Layout>(asset.text);
            if (data.sets.Length != 2 || data.sets[0].state == data.sets[1].state)
                throw new InvalidDataException(source);
            foreach (var set in data.sets)
            {
                if ((set.state != "Opening" && set.state != "Settled") || set.rooms.Length != 7)
                    throw new InvalidDataException(set.state);
                foreach (var room in set.rooms) BuildTrim(set.state, room);
            }
            Debug.Log("P3 ROOM TRIM PASS: verified 14 visual overlays");
        }

        private static void BuildTrim(string state, Room room)
        {
            if (!room.key.StartsWith("room.shiter.", StringComparison.Ordinal))
                throw new InvalidDataException(room.key);
            string suffix = state + "_" + room.key.Substring("room.shiter.".Length);
            string path = Folder + "/Dressed" + suffix + "/GeneratedBlockout.prefab";
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(path))
                throw new FileNotFoundException("Generate first room props first", path);
            string output = "Trim" + suffix;
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(output);
                SceneManager.MoveGameObjectToScene(root, scene);
                foreach (var group in room.groups)
                {
                    var detail = new GameObject(room.code + "." + group.host);
                    SceneManager.MoveGameObjectToScene(detail, scene);
                    detail.transform.SetParent(root.transform, false);
                    detail.transform.localPosition = V(group.centre);
                    var near = new Renderer[group.pieces.Length];
                    for (int i = 0; i < near.Length; ++i)
                        near[i] = Shape(group.pieces[i], detail.transform, scene);
                    var lod = detail.AddComponent<LODGroup>();
                    lod.SetLODs(new[] { new LOD(.04f, near) });
                    lod.RecalculateBounds();
                }
                if (!AssetDatabase.IsValidFolder(Folder + "/" + output) &&
                    string.IsNullOrEmpty(AssetDatabase.CreateFolder(Folder, output)))
                    throw new IOException(output);
                var saved = PrefabUtility.SaveAsPrefabAsset(root,
                    Folder + "/" + output + "/GeneratedBlockout.prefab", out bool ok);
                if (!ok || !saved) throw new IOException(output);
                if (saved.GetComponentsInChildren<Collider>(true).Length != 0 ||
                    saved.transform.childCount != room.groups.Length)
                    throw new InvalidDataException(output);
                foreach (var group in room.groups)
                {
                    var t = saved.transform.Find(room.code + "." + group.host);
                    if (!t || t.localPosition != V(group.centre) || t.childCount != group.pieces.Length)
                        throw new InvalidDataException(group.host);
                    var levels = t.GetComponent<LODGroup>().GetLODs();
                    if (levels.Length != 1 || levels[0].renderers.Length != group.pieces.Length)
                        throw new InvalidDataException(group.host);
                    foreach (var renderer in levels[0].renderers)
                        if (!renderer || !renderer.sharedMaterial || renderer.transform.parent != t)
                            throw new InvalidDataException(group.host);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static void Verify(GameObject saved, GameObject basis, Room room)
        {
            var joined = saved.transform.Find(basis.name);
            if (!joined || joined.localPosition != Vector3.zero || joined.localScale != Vector3.one ||
                joined.localRotation != Quaternion.identity ||
                PrefabUtility.GetCorrespondingObjectFromSource(joined.gameObject) != basis ||
                saved.GetComponentsInChildren<Collider>(true).Length != basis.GetComponentsInChildren<Collider>(true).Length)
                throw new InvalidDataException(room.key);
            foreach (var group in room.groups)
            {
                var t = saved.transform.Find(room.code + "." + group.host);
                if (!t || t.GetComponentsInChildren<Collider>(true).Length != 0)
                    throw new InvalidDataException(group.host);
                var levels = t.GetComponent<LODGroup>().GetLODs();
                var proxy = joined.Find(room.key + "/" + group.host).GetComponent<MeshRenderer>();
                if (levels.Length != 2 || levels[0].renderers.Length != group.pieces.Length ||
                    levels[1].renderers.Length != 1 || levels[1].renderers[0] != proxy)
                    throw new InvalidDataException(group.host);
                foreach (var renderer in levels[0].renderers)
                    if (!renderer || !renderer.sharedMaterial || !renderer.transform.IsChildOf(t))
                        throw new InvalidDataException(group.host);
            }
        }
    }
}
