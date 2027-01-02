using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace Flyboyz.Presentation.Characters.Editor
{
    /// <summary>
    /// Turns one generated character's FBX into URP materials and an animator controller, and gives its importer a
    /// model to build a prefab from. Safe to run again after a new export: existing assets keep their GUIDs.
    /// </summary>
    public sealed class CharacterImport
    {
        private const string StartClip = "Hover";

        private readonly string character;

        public CharacterImport(string character)
        {
            this.character = character;
            Folder = "Assets/Flyboyz/Presentation/Characters/" + character;
        }

        public string Folder { get; }
        public string ModelPath => $"{Folder}/{character}.fbx";
        public string PrefabPath => $"{Folder}/{character}.prefab";
        private string ControllerPath => $"{Folder}/{character}.controller";
        private string MaterialFolder => Folder + "/Materials";

        /// <summary>Imports the model, then returns a scene instance that plays its clips. The caller destroys it.</summary>
        /// <param name="hasWingBlur">The flies carry a blur for boost flight, which FlightAnimator needs.</param>
        public GameObject ImportInstance(bool hasWingBlur = true)
        {
            CharacterManifest manifest = CharacterManifest.Load(character);
            ImportModel(manifest, MakeMaterials(manifest));
            RuntimeAnimatorController controller = MakeController();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
            instance.name = character;
            var animator = instance.GetComponent<Animator>();
            Transform blur = instance.transform.Find("WingBlur");
            if (animator == null || (hasWingBlur && blur == null))
            {
                UnityEngine.Object.DestroyImmediate(instance);
                throw new InvalidOperationException($"{ModelPath} needs an Animator" + (hasWingBlur ? " and a WingBlur child." : "."));
            }

            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            if (blur != null)
            {
                blur.gameObject.SetActive(false); // shown only for boost
            }

            foreach (Transform part in instance.GetComponentsInChildren<Transform>(true))
            {
                if (part.name.StartsWith("Prop_", StringComparison.Ordinal))
                {
                    part.gameObject.SetActive(false); // weapons and the like, shown by the component that uses them
                }
            }

            return instance;
        }

        private Dictionary<string, Material> MakeMaterials(CharacterManifest manifest)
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

        private void ImportModel(CharacterManifest manifest, Dictionary<string, Material> materials)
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

        public AnimationClip[] LoadClips()
        {
            return AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                .OrderBy(clip => clip.name, StringComparer.Ordinal).ToArray();
        }

        /// <summary>One state per clip and no transitions. Code picks a state by clip name with CrossFade.</summary>
        private AnimatorController MakeController()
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
    }
}
