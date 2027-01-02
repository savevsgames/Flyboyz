using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Flyboyz.Presentation.Rendering
{
    /// <summary>
    /// The finished look of a scene: glow on bright things, film-like contrast, smooth edges, and light from above
    /// that leaves undersides darker. Add it to the camera. Turning it off gives the plain picture back.
    /// Lamp shadows and corner shading are in the lights and the URP assets.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class SceneLook : MonoBehaviour
    {
        [Header("Light that reaches everywhere")]
        [SerializeField, ColorUsage(false)] private Color above = new Color(0.5f, 0.54f, 0.6f);
        [SerializeField, ColorUsage(false)] private Color around = new Color(0.33f, 0.34f, 0.37f);
        [SerializeField, ColorUsage(false)] private Color below = new Color(0.2f, 0.18f, 0.16f);

        [Header("Finishing")]
        [SerializeField, Min(0f)] private float glow = 0.35f;
        [SerializeField, Min(0f), Tooltip("Only things brighter than this glow.")] private float glowFrom = 1f;
        [SerializeField, Range(-2f, 2f), Tooltip("In stops.")] private float exposure = 0.2f;
        [SerializeField, Range(-100f, 100f)] private float contrast = 14f;
        [SerializeField, Range(-100f, 100f)] private float saturation = 6f;
        [SerializeField, Range(0f, 1f)] private float vignette = 0.2f;

        private UniversalAdditionalCameraData view;
        private GameObject holder;
        private VolumeProfile profile;
        private AmbientMode oldMode;
        private Color oldSky, oldEquator, oldGround;
        private bool oldPost;
        private AntialiasingMode oldSmoothing;
        private AntialiasingQuality oldQuality;

        private void OnEnable()
        {
            view = GetComponent<Camera>().GetUniversalAdditionalCameraData();
            oldPost = view.renderPostProcessing;
            oldSmoothing = view.antialiasing;
            oldQuality = view.antialiasingQuality;
            view.renderPostProcessing = true;
            view.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            view.antialiasingQuality = AntialiasingQuality.High;

            oldMode = RenderSettings.ambientMode;
            oldSky = RenderSettings.ambientSkyColor;
            oldEquator = RenderSettings.ambientEquatorColor;
            oldGround = RenderSettings.ambientGroundColor;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = above;
            RenderSettings.ambientEquatorColor = around;
            RenderSettings.ambientGroundColor = below;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.hideFlags = HideFlags.HideAndDontSave;
            // Neutral keeps the uniform and insignia colours, where a stronger film curve would shift them.
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(glowFrom);
            bloom.intensity.Override(glow);
            bloom.scatter.Override(0.6f);
            bloom.highQualityFiltering.Override(true);
            var grade = profile.Add<ColorAdjustments>();
            grade.postExposure.Override(exposure);
            grade.contrast.Override(contrast);
            grade.saturation.Override(saturation);
            profile.Add<Vignette>().intensity.Override(vignette);

            holder = new GameObject("SceneLookVolume") { layer = gameObject.layer, hideFlags = HideFlags.DontSave };
            holder.transform.SetParent(transform, false);
            var volume = holder.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private void OnDisable()
        {
            if (view != null)
            {
                view.renderPostProcessing = oldPost;
                view.antialiasing = oldSmoothing;
                view.antialiasingQuality = oldQuality;
            }

            RenderSettings.ambientMode = oldMode;
            RenderSettings.ambientSkyColor = oldSky;
            RenderSettings.ambientEquatorColor = oldEquator;
            RenderSettings.ambientGroundColor = oldGround;
            Destroy(holder);
            foreach (VolumeComponent part in profile.components)
            {
                Destroy(part);
            }

            Destroy(profile);
        }
    }
}
