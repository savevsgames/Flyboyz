using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Flyboyz.Presentation.Characters.Editor
{
    /// <summary>
    /// Turns the generated Kid.fbx into URP materials, an animator controller and Kid.prefab, then puts the prefab
    /// under Visual in the Bootstrap scene. Safe to run again after a new export: existing assets keep their GUIDs.
    /// </summary>
    public static class KidImport
    {
        public const string Folder = "Assets/Flyboyz/Presentation/Characters/Kid";
        public const string ModelPath = Folder + "/Kid.fbx";
        public const string PrefabPath = Folder + "/Kid.prefab";
        public const string ControllerPath = Folder + "/Kid.controller";
        private const string MaterialFolder = Folder + "/Materials";
        private const string ScenePath = "Assets/Flyboyz/Scenes/Bootstrap.unity";
        private const string StartClip = "Hover";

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
            CharacterManifest manifest = CharacterManifest.Load("Kid");
            ImportModel(manifest, MakeMaterials(manifest));
            MakePrefab(MakeController());
            PlaceInBootstrap();
            AssetDatabase.SaveAssets();
            Debug.Log("Kid import finished.");
        }

        private static Dictionary<string, Material> MakeMaterials(CharacterManifest manifest)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP Lit shader not found.");
            }

            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                AssetDatabase.CreateFolder(Folder, "Materials");
            }

            var made = new Dictionary<string, Material>();
            foreach (CharacterManifest.MaterialEntry entry in manifest.materials)
            {
                string path = $"{MaterialFolder}/{entry.name}.mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, path);
                }

                // The generator works in linear colour. Material colours are entered as sRGB.
                var linear = new Color(entry.rgba[0], entry.rgba[1], entry.rgba[2], 1f);
                Color color = linear.gamma;
                color.a = entry.rgba[3];
                material.shader = shader;
                material.SetColor("_BaseColor", color);
                if (material.GetColor("_Color") != color)
                {
                    // URP keeps its own copy of the base colour here, rounded in the last digit. Color comparison
                    // allows for that, so a rerun leaves the files alone.
                    material.SetColor("_Color", color);
                }

                material.SetFloat("_Smoothness", 1f - entry.roughness);
                material.SetFloat("_Metallic", 0f);
                if (entry.rgba[3] < 1f)
                {
                    MakeTransparent(material);
                }

                EditorUtility.SetDirty(material);
                made.Add(entry.name, material);
            }

            return made;
        }

        private static void MakeTransparent(Material material)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_BlendModePreserveSpecular", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.doubleSidedGI = true;
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetShaderPassEnabled("DepthOnly", false);
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        private static void ImportModel(CharacterManifest manifest, Dictionary<string, Material> materials)
        {
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"No model at {ModelPath}");
            }

            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.addCollider = false;
            importer.isReadable = false;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.optimizeGameObjects = false; // sockets and bones stay as objects to attach to

            foreach (KeyValuePair<string, Material> pair in materials)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            }

            importer.SaveAndReimport();

            // Blender names every take "rig|clip". The registered clip name is the last part.
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.name = clip.takeName.Substring(clip.takeName.LastIndexOf('|') + 1);
                clip.loopTime = manifest.loops.Contains(clip.name);
                clip.loopPose = false;
            }

            importer.clipAnimations = clips.OrderBy(clip => clip.name, StringComparer.Ordinal).ToArray();
            importer.SaveAndReimport();
        }

        public static AnimationClip[] LoadClips()
        {
            return AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                .OrderBy(clip => clip.name, StringComparer.Ordinal).ToArray();
        }

        /// <summary>One state per clip and no transitions. Code picks a state by clip name with CrossFade.</summary>
        private static AnimatorController MakeController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimationClip[] clips = LoadClips();
            foreach (ChildAnimatorState child in machine.states)
            {
                if (clips.All(clip => clip.name != child.state.name))
                {
                    machine.RemoveState(child.state);
                }
            }

            for (int i = 0; i < clips.Length; i++)
            {
                AnimationClip clip = clips[i];
                AnimatorState state = machine.states.Select(child => child.state).FirstOrDefault(s => s.name == clip.name);
                if (state == null)
                {
                    state = machine.AddState(clip.name, new Vector3(260f + 240f * (i / 13), 60f * (i % 13), 0f));
                }

                state.motion = clip;
                state.writeDefaultValues = true;
                if (clip.name == StartClip)
                {
                    machine.defaultState = state;
                }
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void MakePrefab(RuntimeAnimatorController controller)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var kid = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                kid.name = "Kid";
                var animator = kid.GetComponent<Animator>();
                if (animator == null)
                {
                    throw new InvalidOperationException("Kid.fbx imported without an Animator.");
                }

                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                Transform blur = kid.transform.Find("WingBlur");
                if (blur == null)
                {
                    throw new InvalidOperationException("WingBlur is missing from Kid.fbx.");
                }

                blur.gameObject.SetActive(false); // shown only for boost
                PrefabUtility.SaveAsPrefabAsset(kid, PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(kid);
            }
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
