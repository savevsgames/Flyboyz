using System.Linq;
using Flyboyz.Presentation.Combat;
using UnityEditor;
using UnityEngine;

namespace Flyboyz.Presentation.Characters.Editor
{
    /// <summary>
    /// Turns the generated EvilMantis.fbx into the prefab that MantisEncounter shows. It is in a Resources folder because
    /// the club finale adds the encounter at run time, with no scene to hold a reference. Safe to run again.
    /// </summary>
    public static class EvilMantisImport
    {
        private static readonly CharacterImport Import = new CharacterImport("EvilMantis");

        private static string ResourceFolder => Import.Folder + "/Resources";
        public static string PrefabPath => ResourceFolder + "/EvilMantis.prefab";

        public static AnimationClip[] LoadClips() => Import.LoadClips();

        [MenuItem("Flyboyz/Import Evil Mantis")]
        public static void Run()
        {
            var root = new GameObject("EvilMantis");
            try
            {
                var visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
                GameObject model = Import.ImportInstance(hasWingBlur: false);
                model.transform.SetParent(visual, false);

                var look = new SerializedObject(root.AddComponent<MantisAnimator>());
                look.FindProperty("visual").objectReferenceValue = visual;
                look.FindProperty("rightEye").objectReferenceValue =
                    model.GetComponentsInChildren<Renderer>(true).First(part => part.name == "Eye_R");
                look.ApplyModifiedPropertiesWithoutUndo();

                if (!AssetDatabase.IsValidFolder(ResourceFolder))
                {
                    AssetDatabase.CreateFolder(Import.Folder, "Resources");
                }

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Evil Mantis import finished.");
        }
    }
}
