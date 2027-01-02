using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Flyboyz.Editor.Generation
{
    // Temporary Play Mode geometry only. Bootstrap retains input, camera and reset.
    public static class ScaleFlight
    {
        private const string Menu = "Flyboyz/P3-A/Start scale flight";
        private const string FileName = "Flyboyz/Editor/Generation/ScaleFlight.csv";
        private const string RootName = "P3-A Scale Flight";
        private static readonly Dictionary<string, string> Palette = new Dictionary<string, string>
        {
            {"slate", "#435568"}, {"coal", "#222933"}, {"chalk", "#F9ECD3"},
            {"brass", "#C38546"}, {"gold", "#FFBF3E"}, {"ice", "#7FFAFF"},
            {"blue", "#105BF2"}, {"red", "#D03838"}, {"leaf", "#84B950"},
            {"olive", "#496733"}, {"wood", "#AC7246"}, {"timber", "#644638"}
        };
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        [MenuItem(Menu, true)]
        private static bool CanStart()
        {
            return EditorApplication.isPlaying && SceneManager.GetActiveScene().name == "Bootstrap"
                && GameObject.Find("/" + RootName) == null;
        }

        [MenuItem(Menu)]
        private static void StartFlight()
        {
            if (!CanStart()) return;
            var course = GameObject.Find("/Course");
            var pilot = GameObject.Find("/PlayerRoot");
            if (!course || !pilot || Vector3.Distance(pilot.transform.position, new Vector3(0, 2, 0)) > 0.25f)
            {
                Debug.LogWarning("Start in Bootstrap at spawn. Press R in Game view, wait for reset and retry.");
                return;
            }
            if (LayerMask.NameToLayer("World") != 6)
                throw new InvalidOperationException("P3-A expects World on layer 6.");

            var root = new GameObject(RootName);
            root.SetActive(false);
            try
            {
                Populate(root);
                EditorApplication.playModeStateChanged += Release;
                course.SetActive(false);
                root.SetActive(true);
                Physics.SyncTransforms();
                Debug.Log("P3-A ready. Look left for adults, right for props, ahead for pods. R resets. Stop Play to restore Course.");
            }
            catch
            {
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
                course.SetActive(true);
                Release(PlayModeStateChange.ExitingPlayMode);
                throw;
            }
        }

        private static void Populate(GameObject root)
        {
            var lines = File.ReadAllLines(Path.Combine(Application.dataPath, FileName));
            if (lines.Length < 2) throw new InvalidDataException("Empty scale collection.");
            for (int i = 1; i < lines.Length; ++i)
                Add(root.transform, lines[i].Split(','));
        }

        // Invoke only in a fresh batch process. The additive scene is never saved.
        public static void CheckBatch()
        {
            if (!Application.isBatchMode || EditorApplication.isPlaying)
                throw new InvalidOperationException("Use -batchmode outside Play.");
            EditorSceneManager.OpenScene("Assets/Flyboyz/Scenes/Bootstrap.unity");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                var root = new GameObject(RootName);
                SceneManager.MoveGameObjectToScene(root, scene);
                Populate(root);
                Physics.SyncTransforms();
                var world = scene.GetPhysicsScene();
                var hits = new Collider[64];
                bool Occupied(Vector3 centre, float height)
                {
                    var offset = Vector3.up * (height / 2 - .39f);
                    int count = world.OverlapCapsule(centre - offset, centre + offset, .39f,
                        hits, 1 << 6, QueryTriggerInteraction.Ignore);
                    if (count == hits.Length) throw new InvalidDataException("Query overflow.");
                    for (int i = 0; i < count; ++i)
                        if (hits[i].gameObject.scene == scene) return true;
                    return false;
                }
                foreach (float height in new[] { .98f, 1.60f })
                {
                    for (int z = 184; z <= 305; ++z)
                        if (Occupied(new Vector3(0, -14, z), height))
                            throw new InvalidDataException("Blocked pipe at " + z);
                    if (!Occupied(new Vector3(1.9f, -14, 210), height))
                        throw new InvalidDataException("Pipe side missing.");
                }
                if (Occupied(new Vector3(26, 2, 30), .98f) ||
                    !Occupied(new Vector3(26.6f, 2, 30), .98f) ||
                    !Occupied(new Vector3(0, -28, 176), .98f) ||
                    Occupied(new Vector3(0, 2, 0), .98f))
                    throw new InvalidDataException("Check slot, water or spawn.");
                Debug.Log("P3-A PASS: spawn, slot, water and pipe at both heights. Parts " +
                    root.transform.childCount);
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
                Release(PlayModeStateChange.ExitingPlayMode);
            }
        }

        private static float Number(string value) => float.Parse(value, CultureInfo.InvariantCulture);

        private static void Add(Transform parent, string[] row)
        {
            if (row.Length != 10) throw new InvalidDataException("Invalid scale flight row.");
            var shape = (PrimitiveType)Enum.Parse(typeof(PrimitiveType), row[1]);
            var part = GameObject.CreatePrimitive(shape);
            part.transform.SetParent(parent, false);
            part.name = row[0];
            part.transform.localPosition = new Vector3(Number(row[3]), Number(row[4]), Number(row[5]));
            var size = new Vector3(Number(row[6]), Number(row[7]), Number(row[8]));
            if (shape == PrimitiveType.Cylinder) size.y *= 0.5f;
            part.transform.localScale = size;
            var collider = part.GetComponent<Collider>();
            collider.enabled = row[9] == "1";
            if (collider.enabled)
            {
                part.layer = 6;
                // Unity's default cylinder collider has rounded ends. Keep landing faces flat.
                if (shape == PrimitiveType.Cylinder || shape == PrimitiveType.Sphere)
                {
                    collider.enabled = false;
                    part.AddComponent<MeshCollider>().sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
                }
            }
            part.GetComponent<Renderer>().sharedMaterial = Tint(row[2]);
        }

        private static Material Tint(string key)
        {
            if (Materials.TryGetValue(key, out var material)) return material;
            bool luminous = key == "ice" || key == "blue" || key == "gold";
            var shader = Shader.Find("Universal Render Pipeline/" + (luminous ? "Unlit" : "Lit"));
            if (!shader || !ColorUtility.TryParseHtmlString(Palette[key], out Color colour))
                throw new InvalidOperationException("Missing scale flight shader or tint " + key);
            material = new Material(shader) { name = "Scale " + key, hideFlags = HideFlags.DontSave };
            material.SetColor("_BaseColor", colour);
            Materials.Add(key, material);
            return material;
        }

        private static void Release(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.ExitingPlayMode) return;
            EditorApplication.playModeStateChanged -= Release;
            foreach (var material in Materials.Values)
                if (material)
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(material);
                    else UnityEngine.Object.DestroyImmediate(material);
                }
            Materials.Clear();
        }
    }
}
