using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Flyboyz.Editor.Generation
{
    public static class CheckpointSurvey
    {
        private const string Folder = "Assets/Flyboyz/Generated";
#pragma warning disable 0649
        [Serializable] private class Layout { public Row[] rows; }
        [Serializable] private class Row
        {
            public string key, source, room;
            public float[] centre, forward;
        }
#pragma warning restore 0649

        private static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);

        [MenuItem("Flyboyz/P3/Generate checkpoint sockets")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Leave Play before generating sockets.");
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(
                "Assets/Flyboyz/Editor/Generation/CheckpointSurvey.json");
            if (!json) throw new FileNotFoundException("CheckpointSurvey.json");
            var data = JsonUtility.FromJson<Layout>(json.text);
            if (!AssetDatabase.IsValidFolder(Folder) &&
                string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/Flyboyz", "Generated")))
                throw new IOException(Folder);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("CheckpointSockets");
                SceneManager.MoveGameObjectToScene(root, scene);
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var row in data.rows)
                {
                    if (!seen.Add(row.key) || !row.key.StartsWith("checkpoint.", StringComparison.Ordinal)
                        || V(row.forward).sqrMagnitude != 1f) throw new InvalidDataException(row.key);
                    var group = row.source + "." + row.room;
                    var parent = root.transform.Find(group);
                    if (!parent) parent = Child(scene, root.transform, group);
                    var t = Child(scene, parent, row.key);
                    t.localPosition = V(row.centre);
                    t.localRotation = Quaternion.LookRotation(V(row.forward));
                }
                var saved = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/CheckpointSockets.prefab", out bool ok);
                if (!ok || !saved) throw new IOException("CheckpointSockets");
                foreach (var row in data.rows)
                {
                    var t = saved.transform.Find(row.source + "." + row.room + "/" + row.key);
                    if (!t || t.localPosition != V(row.centre) || t.forward != V(row.forward))
                        throw new InvalidDataException(row.key);
                }
                Debug.Log($"P3 verified {seen.Count} checkpoint sockets");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static Transform Child(Scene scene, Transform parent, string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.SetParent(parent, false);
            return go.transform;
        }
    }
}
