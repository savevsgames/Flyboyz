using System.Linq;
using Flyboyz.Presentation.Combat;
using Flyboyz.Runtime;
using UnityEditor;
using UnityEngine;

namespace Flyboyz.Presentation.Characters.Editor
{
    /// <summary>
    /// Turns the generated SparringPartner.fbx into a prefab to place in any scene, with its target and its reactions.
    /// Safe to run again after a new export.
    /// </summary>
    public static class SparringPartnerImport
    {
        /// <summary>Around the chest. Fists and boots land on its surface.</summary>
        private const float TargetRadius = 0.3f;

        /// <summary>The middle of the chest in Hover, from the root.</summary>
        private static readonly Vector3 AimPoint = new Vector3(0f, 0.12f, 0f);

        private static readonly CharacterImport Import = new CharacterImport("SparringPartner");

        public static string PrefabPath => Import.PrefabPath;

        public static AnimationClip[] LoadClips() => Import.LoadClips();

        /// <summary>
        /// Where the aim point lies on the chest bone in Hover. Measured on a posed copy, because the model comes in
        /// with whatever pose its last clip left.
        /// </summary>
        private static Vector3 ChestPoint(GameObject model)
        {
            GameObject posed = Object.Instantiate(model, Vector3.zero, Quaternion.identity);
            try
            {
                Import.LoadClips().First(clip => clip.name == "Hover").SampleAnimation(posed, 0f);
                return posed.GetComponentsInChildren<Transform>(true).First(part => part.name == "Chest")
                    .InverseTransformPoint(AimPoint);
            }
            finally
            {
                Object.DestroyImmediate(posed);
            }
        }

        [MenuItem("Flyboyz/Import Sparring Partner")]
        public static void Run()
        {
            var root = new GameObject("SparringPartner");
            try
            {
                var visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
                GameObject model = Import.ImportInstance();
                model.transform.SetParent(visual, false);

                // On the chest bone, so the aim follows him when he is knocked about.
                Transform chest = model.GetComponentsInChildren<Transform>(true).First(part => part.name == "Chest");
                var aim = new GameObject("Aim").transform;
                aim.SetParent(chest, false);
                aim.localPosition = ChestPoint(model);

                var target = new SerializedObject(root.AddComponent<Targetable>());
                target.FindProperty("aim").objectReferenceValue = aim;
                target.FindProperty("radius").floatValue = TargetRadius;
                target.ApplyModifiedPropertiesWithoutUndo();

                root.AddComponent<PracticeEnemy>();
                var reactions = new SerializedObject(root.AddComponent<HitReactions>());
                reactions.FindProperty("visual").objectReferenceValue = visual;
                reactions.FindProperty("soles").floatValue = CharacterManifest.Load("SparringPartner").floor;
                reactions.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Sparring partner import finished.");
        }
    }
}
