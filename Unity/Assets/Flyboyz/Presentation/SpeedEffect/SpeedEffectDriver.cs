using System.Collections.Generic;
using Flyboyz.Presentation.Combat;
using Flyboyz.Presentation.FlightCamera;
using Flyboyz.Runtime;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Flyboyz.Presentation.SpeedEffect
{
    /// <summary>
    /// Blurs the scene along the direction of travel and draws comic speed lines while the actor flies fast.
    /// The same lines build up while he charges a heavy attack in place, and turn gold when it is ready.
    /// The areas around the actor, the locked and next targets and every <see cref="Focus"/> entry stay sharp.
    /// While the blur is strong, this camera also draws objects at lower detail. Objects need an LOD Group or
    /// Mesh LOD for that to change anything.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1100)] // after FlightCameraRig, so the view is final
    [RequireComponent(typeof(Camera))]
    public sealed class SpeedEffectDriver : MonoBehaviour
    {
        private const int SharpAreas = 4; // SHARP_AREAS in SpeedEffect.hlsl

        private static readonly int TravelId = Shader.PropertyToID("_SpeedTravel");
        private static readonly int ViewSizeId = Shader.PropertyToID("_SpeedViewSize");
        private static readonly int SharpId = Shader.PropertyToID("_SpeedSharp");
        private static readonly int LookId = Shader.PropertyToID("_SpeedLook");
        private static readonly int LineColorId = Shader.PropertyToID("_SpeedLineColor");
        private static readonly int InkColorId = Shader.PropertyToID("_SpeedInkColor");

        [SerializeField] private FlightController flight;
        [SerializeField, Tooltip("Centre of the sharp area. Normally CameraTarget.")] private Transform subject;
        [SerializeField, Tooltip("SpeedEffect.shader. Referenced here so builds include it.")] private Shader shader;

        [SerializeField, Range(0f, 1f), Tooltip("Player comfort setting. 0 turns blur, lines and lower detail off.")]
        private float strength = 1f;

        [Header("Look")]
        [SerializeField, Range(0f, 0.4f)] private float blurLength = 0.16f;
        [SerializeField, Range(0f, 1f)] private float lineOpacity = 0.75f;
        [SerializeField, Range(0f, 1f), Tooltip("Share of line slots in use at full speed.")] private float lineDensity = 0.4f;
        [SerializeField] private Color lineColor = new Color(1f, 0.98f, 0.92f);
        [SerializeField] private Color inkColor = new Color(0.03f, 0.03f, 0.05f);
        [SerializeField, Tooltip("World units around the subject that stay fully sharp.")] private float sharpRadius = 1.1f;
        [SerializeField, Tooltip("World units from the subject where the effect is at full strength.")] private float blurRadius = 2.6f;

        [Header("Charging a heavy attack")]
        [SerializeField] private Color readyColor = new Color(1f, 0.78f, 0.2f);
        [SerializeField, Range(0f, 1f), Tooltip("Share of the blur at full charge. Low, so the fight stays readable.")]
        private float chargeBlur = 0.25f;
        [SerializeField, Range(0f, 1f), Tooltip("Share of line slots in use at full charge.")]
        private float chargeDensity = 0.55f;

        [Header("Lower detail behind the blur")]
        [SerializeField, Range(0f, 1f), Tooltip("Effect amount at which detail drops, high enough to hide the change.")]
        private float detailDropAt = 0.6f;
        [SerializeField, Range(0.1f, 1f), Tooltip("Scales the LOD bias. 1 leaves detail alone.")] private float detailScale = 0.4f;

        private readonly SpeedEffectAmount amount = new SpeedEffectAmount();
        private readonly Vector4[] sharp = new Vector4[SharpAreas];
        private Camera view;
        private FlightCameraRig rig;
        private TargetLock targeting;
        private ChargeEffect charge;
        private Material material;
        private SpeedEffectPass pass;
        private Vector3 travel;
        private bool detailLowered;
        private float savedBias, savedThreshold;

        /// <summary>Extra things to keep sharp, nearest concern first. Only the first few fit.</summary>
        public List<Transform> Focus { get; } = new List<Transform>();

        /// <summary>What is on screen now, from 0 to 1, with the comfort setting applied.</summary>
        public float Amount => amount.Value * strength;

        /// <summary>The same for the build-up of a heavy attack.</summary>
        public float ChargeAmount => charge != null ? charge.Progress * strength : 0f;

        private bool ShowsCharge => ChargeAmount > Amount;

        /// <summary>Player comfort setting from 0 to 1.</summary>
        public float Strength
        {
            get => strength;
            set => strength = Mathf.Clamp01(value);
        }

        private void OnEnable()
        {
            if (flight == null || subject == null || shader == null)
            {
                Debug.LogError("SpeedEffectDriver needs a flight controller, a subject and its shader.", this);
                enabled = false;
                return;
            }

            view = GetComponent<Camera>();
            rig = GetComponent<FlightCameraRig>();
            material = CoreUtils.CreateEngineMaterial(shader);
            pass = new SpeedEffectPass(material);
            flight.PoseReset += Clear;
            RenderPipelineManager.beginCameraRendering += BeginCamera;
            RenderPipelineManager.endCameraRendering += EndCamera;
            Clear();
        }

        private void OnDisable()
        {
            if (pass == null)
            {
                return;
            }

            flight.PoseReset -= Clear;
            RenderPipelineManager.beginCameraRendering -= BeginCamera;
            RenderPipelineManager.endCameraRendering -= EndCamera;
            RestoreDetail();
            CoreUtils.Destroy(material);
            pass = null;
        }

        private void LateUpdate()
        {
            // Unscaled, so the effect keeps pace with the player when Fly Time slows the world.
            float deltaTime = Time.unscaledDeltaTime;
            Vector3 velocity = flight.Velocity;
            amount.Step(velocity.magnitude, flight.IsBoosting, deltaTime);

            // Blending the velocity keeps the streaks steady through a turn and lets a reversal swing round.
            travel = Vector3.Lerp(travel, velocity, 1f - Mathf.Exp(-deltaTime / 0.06f));

            // StrikeAnimator adds it, which can be after this component is enabled.
            if (charge == null)
            {
                charge = flight.GetComponent<ChargeEffect>();
            }
        }

        private void Clear()
        {
            amount.Reset();
            travel = Vector3.zero;
        }

        private void BeginCamera(ScriptableRenderContext context, Camera rendering)
        {
            if (rendering != view || (!ShowsCharge && (Amount <= 0.001f || travel.sqrMagnitude < 0.01f)))
            {
                return;
            }

            UpdateMaterial();
            view.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
            if (Amount >= detailDropAt && !detailLowered)
            {
                // Culling for this camera comes next and picks the detail levels. EndCamera puts both back.
                detailLowered = true;
                savedBias = QualitySettings.lodBias;
                savedThreshold = QualitySettings.meshLodThreshold;
                QualitySettings.lodBias = savedBias * detailScale;
                QualitySettings.meshLodThreshold = savedThreshold / detailScale;
            }
        }

        private void EndCamera(ScriptableRenderContext context, Camera rendering)
        {
            if (rendering == view)
            {
                RestoreDetail();
            }
        }

        private void RestoreDetail()
        {
            if (detailLowered)
            {
                detailLowered = false;
                QualitySettings.lodBias = savedBias;
                QualitySettings.meshLodThreshold = savedThreshold;
            }
        }

        private void UpdateMaterial()
        {
            float tall = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            bool charging = ShowsCharge;
            float flash = charging ? charge.Flash : 0f;
            Vector3 direction = transform.InverseTransformDirection(charging ? charge.Direction : travel).normalized;
            material.SetVector(TravelId, new Vector4(
                direction.x, direction.y, direction.z, charging ? ChargeAmount : Amount));
            material.SetVector(ViewSizeId, new Vector4(
                tall * view.aspect, tall, 2f * tall / Mathf.Max(view.pixelHeight, 1), Time.unscaledTime % 600f));
            material.SetVector(LookId, new Vector4(
                charging ? blurLength * chargeBlur : blurLength,
                Mathf.Lerp(lineOpacity, 1f, flash),
                Mathf.Lerp(charging ? chargeDensity : lineDensity, 1f, flash), 0f));
            material.SetColor(LineColorId, charging && charge.Progress >= 1f ? readyColor : lineColor);
            material.SetColor(InkColorId, inkColor);

            int count = 0;
            AddSharp(ref count, subject, tall);
            AddSharp(ref count, rig != null ? rig.TrackTarget : null, tall);

            // FlightInputDriver can add the lock after this component is enabled.
            if (targeting == null)
            {
                targeting = flight.GetComponent<TargetLock>();
            }

            if (targeting != null)
            {
                Targetable current = targeting.Current;
                Transform aim = current != null ? current.Aim : null;
                AddSharp(ref count, rig != null && rig.TrackTarget == aim ? null : aim, tall);
                AddSharp(ref count, targeting.Candidate != null ? targeting.Candidate.Aim : null, tall);
            }

            foreach (Transform target in Focus)
            {
                AddSharp(ref count, target, tall);
            }

            for (; count < SharpAreas; count++)
            {
                sharp[count] = Vector4.zero;
            }

            material.SetVectorArray(SharpId, sharp);
        }

        private void AddSharp(ref int count, Transform target, float tall)
        {
            if (target == null || count >= SharpAreas)
            {
                return;
            }

            Vector3 at = transform.InverseTransformPoint(target.position);
            if (at.z < 0.3f)
            {
                return;
            }

            // Grows as the camera closes in, such as in a tube, but always leaves the edges to the effect.
            float inner = Mathf.Min(sharpRadius / at.z, tall * 0.75f);
            float outer = Mathf.Min(blurRadius / at.z, tall * 1.5f);
            sharp[count++] = new Vector4(at.x / at.z, at.y / at.z, inner, Mathf.Max(outer, inner + 0.05f));
        }
    }
}
