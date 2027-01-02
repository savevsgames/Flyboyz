using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Flyboyz.Presentation.Rendering
{
    /// <summary>
    /// The finished look of a scene: glow on bright things, film-like contrast, and light from above
    /// that leaves undersides darker. Add it to the camera. Turning it off gives the plain picture back.
    /// Lamp shadows and corner shading are in the lights and the URP assets.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class SceneLook : MonoBehaviour
    {
        [Header("Light that reaches everywhere")]
        [SerializeField, ColorUsage(false)] private Color above = new Color(0.5f, 0.54f, 0.6f);
        [SerializeField, ColorUsage(false)] private Color around = new Color(0.42f, 0.43f, 0.46f);
        [SerializeField, ColorUsage(false)] private Color below = new Color(0.28f, 0.26f, 0.24f);

        [Header("Finishing")]
        [SerializeField, Min(0f)] private float glow = 0.35f;
        [SerializeField, Min(0f), Tooltip("Only things brighter than this glow.")] private float glowFrom = 1f;
        [SerializeField, Range(-2f, 2f), Tooltip("In stops.")] private float exposure = 0.3f;
        [SerializeField, Range(-100f, 100f)] private float contrast = 10f;
        [SerializeField, Range(-100f, 100f)] private float saturation = 6f;
        [SerializeField, Range(0f, 1f)] private float vignette = 0.2f;

        private UniversalAdditionalCameraData view;
        private GameObject holder;
        private VolumeProfile profile;
        private AmbientMode oldMode;
        private Color oldSky, oldEquator, oldGround;
        private bool oldPost;

        private void OnEnable()
        {
            view = GetComponent<Camera>().GetUniversalAdditionalCameraData();
            oldPost = view.renderPostProcessing;
            view.renderPostProcessing = true;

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
            var grade = profile.Add<ColorAdjustments>();
            grade.postExposure.Override(exposure);
            grade.contrast.Override(contrast);
            grade.saturation.Override(saturation);
            profile.Add<Vignette>().intensity.Override(vignette);

            // Corner shading takes its settings from volumes. The ones on the renderer feature do nothing in URP 17.7.
            // All overridden, so the rest stays at URP's defaults, with fewer samples.
            profile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true).quality = ScreenSpaceAmbientOcclusionQuality.Low;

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
