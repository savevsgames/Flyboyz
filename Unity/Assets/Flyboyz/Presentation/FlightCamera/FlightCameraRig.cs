using UnityEngine;
using NVector3 = System.Numerics.Vector3;

namespace Flyboyz.Presentation.FlightCamera
{
    /// <summary>
    /// Drives a Unity camera from the CameraTarget pivot after movement. It reads no input device:
    /// whoever owns input calls <see cref="AddLook"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1000)]
    [RequireComponent(typeof(Camera))]
    public sealed class FlightCameraRig : MonoBehaviour, ICameraObstruction
    {
        private const float SlimProbe = 0.4f;

        // Turning the mouse this many degrees takes the view back from a target. Slower drift than the second number,
        // in degrees per second, never adds up to it.
        private const float TakeBackAngle = 12f;
        private const float DriftRate = 15f;

        [SerializeField, Tooltip("Pivot under PresentationRoot, which Runtime interpolates every frame. Keep it clear of animation.")]
        private Transform cameraTarget;

        [SerializeField, Tooltip("Colliders under this transform never block the camera, and its renderers hide when the camera is inside them.")]
        private Transform playerRoot;

        [SerializeField, Tooltip("Level geometry only. Leave enemies and allies out.")]
        private LayerMask obstructionMask = 1 << 6; // World

        [SerializeField] private FlightCameraTuning tuning = new FlightCameraTuning();

        private readonly RaycastHit[] hits = new RaycastHit[32];
        private Renderer[] body = System.Array.Empty<Renderer>();
        private bool hidden;
        private FlightCameraSolver solver;
        private Camera view;
        private Vector2 look;
        private Transform trackTarget;
        private int trackTargetId;
        private float pull;

        /// <summary>
        /// Optional target to keep in frame. Set null to release, or another target to switch. Becomes null by itself
        /// when the player turns the view on purpose.
        /// </summary>
        public Transform TrackTarget
        {
            get => trackTarget;
            set
            {
                if (trackTarget != value)
                {
                    trackTarget = value;
                    trackTargetId++;
                    pull = 0f;
                }
            }
        }

        /// <summary>Flat heading, always valid. Runtime can read the same yaw from the camera transform.</summary>
        public Vector3 PlanarForward => ToUnity(Solver.PlanarForward);

        /// <summary>
        /// Degrees above the horizon for flying "forward". Matches the view in free look and points along the line
        /// to the target while tracking, so holding forward reaches it.
        /// </summary>
        public float AimPitch => Solver.Pose.AimPitch;

        /// <summary>While true, looking up and down does nothing. Slow time uses that movement to aim.</summary>
        public bool HoldPitch { get; set; }

        /// <summary>1 when the character should be drawn, 0 when the camera is inside it.</summary>
        public float SubjectVisibility => Solver.Pose.SubjectVisibility;

        private FlightCameraSolver Solver => solver ??= new FlightCameraSolver(tuning);

        /// <summary>Follow another character and place the camera at once.</summary>
        public void Follow(Transform root, Transform target, float yaw, float pitch = 0f)
        {
            Hide(false);
            playerRoot = root;
            cameraTarget = target;
            FindBody();
            Snap(yaw, pitch);
        }

        /// <summary>Place the camera at once after a spawn, retry or character switch.</summary>
        public void Snap(float yaw, float pitch = 0f)
        {
            look = Vector2.zero;
            if (cameraTarget != null)
            {
                Apply(Solver.Snap(ToNumerics(cameraTarget.position), yaw, pitch, this));
            }
        }

        /// <summary>Degrees to turn: x right, y up. Scale mouse or stick input before calling.</summary>
        public void AddLook(Vector2 degrees)
        {
            look += degrees;
        }

        /// <summary>Wheel notches, positive to come closer, down to first person.</summary>
        public void AddZoom(float notches)
        {
            Solver.AddZoom(notches);
        }

        private void OnDisable()
        {
            Hide(false);
        }

        private void OnEnable()
        {
            FindBody();
            if (cameraTarget != null)
            {
                Snap(cameraTarget.eulerAngles.y);
            }
        }

        private void LateUpdate()
        {
            if (cameraTarget == null)
            {
                look = Vector2.zero;
                return;
            }

            if (HoldPitch)
            {
                look.y = 0f;
            }

            if (trackTarget != null)
            {
                pull = Mathf.Max(pull + look.magnitude - DriftRate * Time.unscaledDeltaTime, 0f);
                if (pull > TakeBackAngle)
                {
                    TrackTarget = null;
                }
            }

            var input = new FlightCameraInput
            {
                Pivot = ToNumerics(cameraTarget.position),
                LookYaw = look.x,
                LookPitch = look.y,
                TrackTarget = trackTarget != null ? ToNumerics(trackTarget.position) : (NVector3?)null,
                TrackTargetId = trackTargetId
            };
            look = Vector2.zero;

            // Unscaled so Fly Time slows the world without making the camera sluggish.
            Apply(Solver.Step(input, this, Time.unscaledDeltaTime));
        }

        private void Apply(FlightCameraPose pose)
        {
            if (view == null)
            {
                view = GetComponent<Camera>();
            }

            transform.SetPositionAndRotation(ToUnity(pose.Position), Quaternion.Euler(-pose.Pitch, pose.Yaw, 0f));
            view.fieldOfView = pose.FieldOfView;

            // The gap between the two limits stops flicker at the edge.
            if (hidden ? pose.SubjectVisibility > 0.6f : pose.SubjectVisibility < 0.2f)
            {
                Hide(!hidden);
            }
        }

        private void FindBody()
        {
            body = playerRoot != null ? playerRoot.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();
        }

        private void Hide(bool hide)
        {
            hidden = hide;
            foreach (Renderer part in body)
            {
                // Leaves enabled and active states alone, which animation may be using.
                if (part != null)
                {
                    part.forceRenderingOff = hide;
                }
            }
        }

        float ICameraObstruction.ClearDistance(NVector3 origin, NVector3 direction, float radius, float maxDistance)
        {
            Vector3 from = ToUnity(origin);
            Vector3 along = ToUnity(direction);

            // With the pivot closer to a surface than the probe radius, such as pressed against a ceiling, the
            // sweep starts overlapping and reports no useful distance. Retry with a slimmer probe.
            float probe = radius;
            for (int attempt = 0; attempt < 2; attempt++, probe *= SlimProbe)
            {
                int count = Physics.SphereCastNonAlloc(
                    from, probe, along, hits, maxDistance, obstructionMask, QueryTriggerInteraction.Ignore);
                float clear = Nearest(count, maxDistance, out bool overlapping);
                if (!overlapping)
                {
                    return clear;
                }
            }

            // Nearly touching. A ray still stops the camera before it crosses the surface.
            int rayCount = Physics.RaycastNonAlloc(
                from, along, hits, maxDistance, obstructionMask, QueryTriggerInteraction.Ignore);
            return Mathf.Max(Nearest(rayCount, maxDistance, out _) - radius, 0f);
        }

        private float Nearest(int count, float maxDistance, out bool overlapping)
        {
            overlapping = false;
            float nearest = maxDistance;
            for (int i = 0; i < count; i++)
            {
                if (playerRoot != null && hits[i].transform.IsChildOf(playerRoot))
                {
                    continue;
                }

                // Unity reports a collider that already overlaps the sphere as distance zero.
                if (hits[i].distance <= 0f)
                {
                    overlapping = true;
                    continue;
                }

                nearest = Mathf.Min(nearest, hits[i].distance);
            }

            return nearest;
        }

        private static NVector3 ToNumerics(Vector3 v) => new NVector3(v.x, v.y, v.z);

        private static Vector3 ToUnity(NVector3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
