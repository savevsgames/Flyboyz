using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Flyboyz.Editor.Generation
{
    // Only ordinary Transforms, cube meshes, materials and BoxColliders enter the build.
    public static class TrainingBlockout
    {
        private const string Source = "Assets/Flyboyz/Editor/Generation/TrainingLayout.json";
        private const string Output = "Assets/Flyboyz/Generated";
        private const string Prefab = Output + "/GeneratedBlockout.prefab";
        private static readonly Dictionary<string, string> Palette = new Dictionary<string, string>
        {
            {"wood","#AD7246"}, {"timber","#614334"}, {"stone","#48566A"},
            {"coal","#172536"}, {"ice","#61E5FF"}, {"gold","#FFBD46"}, {"brass","#C48340"}
        };

#pragma warning disable 0649 // JsonUtility fills fields in the editor.
        [Serializable] private class Layout
        {
            public string room;
            public Part[] parts;
            public Marker[] anchors;
        }

        [Serializable] private class Marker
        {
            public string key;
            public float[] centre;
            public float yaw;
        }

        [Serializable] private class Part
        {
            public string key;
            public float[] centre;
            public float[] size;
            public string tint;
            public bool solid;
        }
#pragma warning restore 0649

        [MenuItem("Flyboyz/P3/Generate training approach")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || LayerMask.NameToLayer("World") != 6)
                throw new InvalidOperationException("Generate outside Play with World on layer 6.");
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(Source);
            if (!source) throw new FileNotFoundException(Source);
            var layout = JsonUtility.FromJson<Layout>(source.text);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (layout.room != "room.shiter.training" || layout.parts.Length == 0)
                throw new InvalidDataException("Expected training geometry.");
            foreach (var p in layout.parts)
            {
                var size = Point(p.size);
                if (!names.Add(p.key) || !Palette.ContainsKey(p.tint) ||
                    size.x <= 0 || size.y <= 0 || size.z <= 0)
                    throw new InvalidDataException(p.key);
                Point(p.centre);
            }
            foreach (var a in layout.anchors)
            {
                if (!names.Add(a.key)) throw new InvalidDataException(a.key);
                Point(a.centre);
            }
            if (!AssetDatabase.IsValidFolder(Output) &&
                string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/Flyboyz", "Generated")))
                throw new IOException(Output);

            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("GeneratedBlockout");
                SceneManager.MoveGameObjectToScene(root, preview);
                var room = Child(root.transform, layout.room);
                var approach = Child(root.transform, "Approach");
                var materials = new Dictionary<string,Material>();
                foreach (var p in layout.parts)
                {
                    if (!materials.TryGetValue(p.tint, out var material))
                    {
                        material = Surface(p.tint);
                        materials.Add(p.tint, material);
                    }
                    bool inRoom = p.key.StartsWith("arena.") || p.key.StartsWith("screen") ||
                        p.key.StartsWith("fixture.") || p.key.StartsWith("entry.");
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    SceneManager.MoveGameObjectToScene(go, preview);
                    go.transform.SetParent(inRoom ? room : approach, false);
                    go.name = p.key;
                    go.transform.localPosition = Point(p.centre);
                    go.transform.localScale = Point(p.size);
                    go.GetComponent<MeshRenderer>().sharedMaterial = material;
                    if (p.solid) go.layer = 6;
                    else UnityEngine.Object.DestroyImmediate(go.GetComponent<BoxCollider>());
                }
                foreach (var a in layout.anchors)
                {
                    var marker = Child(root.transform, a.key);
                    marker.localPosition = Point(a.centre);
                    marker.localRotation = Quaternion.Euler(0, a.yaw, 0);
                }
                var saved = PrefabUtility.SaveAsPrefabAsset(root, Prefab, out bool success);
                if (!success || !saved) throw new IOException("Could not save " + Prefab);
                foreach (var a in layout.anchors)
                {
                    var t = saved.transform.Find(a.key);
                    if (!t || t.localPosition != Point(a.centre) || t.GetComponents<Component>().Length != 1)
                        throw new InvalidDataException("Missing or nonempty marker " + a.key);
                }
                int solids = 0;
                foreach (var p in layout.parts) if (p.solid) solids++;
                var colliders = saved.GetComponentsInChildren<Collider>();
                if (colliders.Length != solids) throw new InvalidDataException("Collider count");
                foreach (var c in colliders)
                    if (!(c is BoxCollider) || c.gameObject.layer != 6 || c.isTrigger)
                        throw new InvalidDataException(c.name);
                Debug.Log($"P3 TRAINING PASS {layout.parts.Length} parts, {solids} solids, {layout.anchors.Length} markers. {Prefab}");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static Transform Child(Transform parent, string key)
        {
            var child = new GameObject(key).transform;
            SceneManager.MoveGameObjectToScene(child.gameObject, parent.gameObject.scene);
            child.SetParent(parent, false);
            return child;
        }

        private static Vector3 Point(float[] values)
        {
            if (values == null || values.Length != 3) throw new InvalidDataException("Expected XYZ");
            foreach (float v in values)
                if (float.IsNaN(v) || float.IsInfinity(v)) throw new InvalidDataException("Invalid coordinate");
            return new Vector3(values[0], values[1], values[2]);
        }

        private static Material Surface(string key)
        {
            string path = Output + "/Training-" + key + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            string kind = key == "ice" || key == "gold" ? "Unlit" : "Lit";
            var shader = Shader.Find("Universal Render Pipeline/" + kind);
            if (!shader || !ColorUtility.TryParseHtmlString(Palette[key], out var color))
                throw new InvalidDataException(key);
            if (!mat)
            {
                mat = new Material(shader);
                mat.SetColor("_BaseColor", color);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader || !mat.GetColor("_BaseColor").Equals(color))
            {
                mat.shader = shader;
                mat.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
            }
            return mat;
        }
    }
}
