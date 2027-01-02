using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Flyboyz.Editor.Generation
{
    // Editor-only inspection. No runtime scripts or game cameras.
    public static class AtlasTour
    {
#pragma warning disable 0649
        [Serializable] private class Tour { public Stop[] stops; }
        [Serializable] private class Stop
        {
            public string key, label;
            public float[] eye, target, offset;
        }
#pragma warning restore 0649
        private static Scene tour;
        private static Transform[] marks;
        private static SceneView viewer;
        private static int index;

        private static Vector3 Point(float[] p) => new Vector3(p[0], p[1], p[2]);

        [MenuItem("Flyboyz/P3/Tour all studies")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Leave Play first.");
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(
                "Assets/Flyboyz/Editor/Generation/AtlasTour.json");
            if (!asset) throw new FileNotFoundException("AtlasTour.json");
            var stops = JsonUtility.FromJson<Tour>(asset.text).stops;
            var keys = Array.ConvertAll(stops, s => s.key);
            SurveyRoomGenerator.GenerateInspection("AtlasTour", "Tour", keys);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SceneView.duringSceneGui -= Draw;
            tour = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            marks = new Transform[stops.Length];
            for (int i = 0; i < stops.Length; ++i)
            {
                var s = stops[i];
                string path = "Assets/Flyboyz/Generated/Survey/Tour_" + s.key + "/GeneratedBlockout.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab) throw new FileNotFoundException(path);
                var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, tour);
                root.transform.position = Point(s.offset);
                root.name = s.label;
                var mark = new GameObject((i + 1).ToString("00") + "   " + s.label).transform;
                mark.SetPositionAndRotation(Point(s.offset) + Point(s.eye),
                    Quaternion.LookRotation(Point(s.target) - Point(s.eye)));
                marks[i] = mark;
            }
            var light = new GameObject("Inspection sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(48, -38, 0);
            viewer = SceneView.lastActiveSceneView;
            if (!viewer) viewer = EditorWindow.GetWindow<SceneView>();
            viewer.Focus();
            SceneView.duringSceneGui += Draw;
            Visit(0);
        }

        private static void Visit(int next)
        {
            index = (next + marks.Length) % marks.Length;
            Transform m = marks[index];
            viewer.orthographic = false;
            viewer.in2DMode = false;
            viewer.size = 6;
            viewer.LookAtDirect(m.position + m.forward * viewer.cameraDistance, m.rotation);
            viewer.Repaint();
        }

        private static void Draw(SceneView view)
        {
            if (!tour.IsValid() || !tour.isLoaded || !viewer || !marks[index])
            {
                SceneView.duringSceneGui -= Draw;
                return;
            }
            if (view != viewer) return;
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.modifiers == EventModifiers.None &&
                (e.keyCode == KeyCode.PageDown || e.keyCode == KeyCode.PageUp))
            {
                Visit(index + (e.keyCode == KeyCode.PageDown ? 1 : -1));
                e.Use();
            }
            foreach (var mark in marks)
                if (mark && Vector3.Distance(view.camera.transform.position, mark.position) < 450)
                    Handles.Label(mark.position + Vector3.up * 8, mark.name, EditorStyles.helpBox);
            Handles.BeginGUI();
            GUILayout.BeginArea(new Rect(14, 14, 335, 72), EditorStyles.helpBox);
            GUILayout.Label(marks[index].name + "   /   " + marks.Length, EditorStyles.boldLabel);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Page Up   Previous")) Visit(index - 1);
            if (GUILayout.Button("Page Down   Next")) Visit(index + 1);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            Handles.EndGUI();
        }
    }
}
