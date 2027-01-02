using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Flyboyz.Presentation.Characters.Editor
{
    /// <summary>
    /// Turns the generated Kid.fbx into Kid.prefab, then puts the prefab under Visual in the Bootstrap scene. Safe to
    /// run again after a new export.
    /// </summary>
    public static class KidImport
    {
        private static readonly CharacterImport Import = new CharacterImport("Kid");

        private const string ScenePath = "Assets/Flyboyz/Scenes/Bootstrap.unity";

        public static string PrefabPath => Import.PrefabPath;

        public static AnimationClip[] LoadClips() => Import.LoadClips();

        [MenuItem("Flyboyz/Import Kid")]
        public static void Run()
        {
            // Placing him opens Bootstrap in place of the open scenes, so offer to save them before changing anything.
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("Kid import cancelled. Nothing was changed.");
                return;
            }

            // Throwing makes -batchmode -executeMethod exit with a non-zero code.
            GameObject kid = Import.ImportInstance();
            try
            {
                PrefabUtility.SaveAsPrefabAsset(kid, PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(kid);
            }

            PlaceInBootstrap();
            AssetDatabase.SaveAssets();
            Debug.Log("Kid import finished.");
        }

        private static void PlaceInBootstrap()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject player = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "PlayerRoot");
            Transform visual = player != null ? player.transform.Find("PresentationRoot/Visual") : null;
            if (visual == null)
            {
                throw new InvalidOperationException("PlayerRoot/PresentationRoot/Visual is missing from Bootstrap.");
            }

            Transform placeholder = visual.Find("PlaceholderBody");
            if (placeholder == null && visual.Find("Kid") != null)
            {
                return; // already placed: the prefab brings the changes, so leave the scene file alone
            }

            if (placeholder != null)
            {
                UnityEngine.Object.DestroyImmediate(placeholder.gameObject);
            }

            if (visual.Find("Kid") == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                PrefabUtility.InstantiatePrefab(prefab, visual);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new IOException("Could not save Bootstrap.");
            }
        }
    }
}
