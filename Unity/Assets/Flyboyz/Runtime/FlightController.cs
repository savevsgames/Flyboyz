using Flyboyz.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using NVec = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class FlightController : MonoBehaviour
    {
        public enum Profile { Precise, Swift }

        [SerializeField] private Transform presentationRoot;
        [SerializeField] private Transform view;
        [SerializeField] private Profile profile = Profile.Precise;
        [SerializeField] private bool usePreviewKeyboard = true;

        [SerializeField] private BoostTuning boostTuning = BoostTuning.Default;
        private readonly FlightStamina stamina = new FlightStamina();
        private FlightTuning Tuning => profile == Profile.Swift ? FlightTuning.Swift : FlightTuning.Precise;
        public float CruiseSpeed => Tuning.Cruise;
        public float Stamina => stamina.Value;
        public bool IsBoosting => stamina.IsBoosting;
        public bool CanBoost => stamina.Available;

        private CharacterController body;
        private NVec heading = NVec.UnitZ;
        private NVec wish;
        private bool boost, lowHover;
        private readonly FlightGround ground = new FlightGround();
        private Vector3 floorNormal = Vector3.up;

        public bool IsGrounded => ground.IsGrounded;
        public bool IsLowHover => ground.IsLowHover;
        public float GroundDistance { get; private set; } = FlightGround.Range;

        // A held combat request. The camera and animator only read the resulting state.
        public void SetLowHover(bool requested) => lowHover = requested;
        private Vector3 previous, current;
        private Vector3? pendingSpawn;

        public Vector3 Velocity { get; private set; }
        public event System.Action PoseReset;

        private void Reset()
        {
            presentationRoot = transform.Find("PresentationRoot");
            var capsule = GetComponent<CharacterController>();
            capsule.radius = 0.35f;
            capsule.height = 0.9f;
            capsule.skinWidth = 0.04f;
            capsule.center = Vector3.up * FlightGround.CenterY(capsule.height, capsule.skinWidth);
            capsule.stepOffset = 0;
            capsule.slopeLimit = 90;
            capsule.minMoveDistance = 0;
        }

        private void OnEnable()
        {
            CancelApproach();
            body = GetComponent<CharacterController>();
            if (!boostTuning.Valid) boostTuning = BoostTuning.Default;
            if (presentationRoot == null || presentationRoot.parent != transform || view == null)
            {
                Debug.LogError("Flight needs a direct PresentationRoot child and a view transform.", this);
                enabled = false;
                return;
            }
            // Also migrate capsules serialized by the flight-only preview before walking.
            var center = body.center;
            center.y = FlightGround.CenterY(body.height, body.skinWidth);
            if (body.center != center) body.center = center;
            previous = current = transform.position;
            presentationRoot.localPosition = Vector3.zero;
            heading = FlightMotor.Heading(ToCore(view.forward), NVec.UnitZ);
            ClearInput();
            Velocity = Vector3.zero;
            ground.Reset(SampleFloor());
        }

        // Probe the World layer under the soles. Keep the actual vertical gap public.
        // On a slope the rounded bottom rests above the plane directly under the root.
        private float SampleFloor()
        {
            floorNormal = Vector3.up;
            GroundDistance = FlightGround.Range;
            if (!Physics.Raycast(current, Vector3.down, out var hit,
                FlightGround.Range + FlightGround.Sole, 1 << 6, QueryTriggerInteraction.Ignore))
                return FlightGround.Range;

            GroundDistance = Mathf.Max(0, hit.distance - FlightGround.Sole);
            if (hit.normal.y < .707107f) return FlightGround.Range;
            floorNormal = hit.normal;
            return FlightGround.Clearance(GroundDistance, floorNormal.y, body.radius, body.skinWidth);
        }

        public void SetIntent(Vector2 planar, float climb, bool boosting)
        {
            heading = FlightMotor.Heading(ToCore(view.forward), heading);
            wish = FlightMotor.Wish(new NVec(planar.x, climb, planar.y), heading);
            boost = boosting;
        }

        private void ClearInput()
        {
            wish = NVec.Zero;
            boost = lowHover = false;
        }

        // A checkpoint or handoff supplies a known clear spawn, in world space.
        public void RequestSpawn(Vector3 position) => pendingSpawn = position;

        private Vector3 evadeDirection;
        private float evadeLeft;
        public bool IsEvading => evadeLeft > 0;

        internal void BeginEvade(Vector3 direction)
        {
            CancelApproach();
            evadeDirection = direction.normalized;
            evadeLeft = .20f;
        }

        internal void EndEvade() => evadeLeft = 0;

        private void StepEvade()
        {
            float duration = Mathf.Min(Time.fixedDeltaTime, evadeLeft);
            evadeLeft = Mathf.Max(0, evadeLeft - duration);
            if (evadeLeft < .00001f) EndEvade();
            Vector3 delta = evadeDirection * (10f * duration);
            body.Move(delta);
            current = transform.position;
            if ((current - previous - delta).sqrMagnitude > .0004f) EndEvade();
            Velocity = Vector3.zero;
            ground.Observe(SampleFloor(), NVec.Zero, lowHover);
            stamina.Step(false, boostTuning, Time.fixedDeltaTime);
        }

        private StrikeApproach approach;
        private Targetable destination;
        private Vector3 approachOrigin;

        internal void CancelApproach() => destination = null;

        internal void Approach(Targetable target, string clip, double now, double contact)
        {
            CancelApproach();
            if (!isActiveAndEnabled || !target.TryGetComponent<PracticeEnemy>(out var partner) ||
                !partner.isActiveAndEnabled || partner.IsKnockedOut) return;
            if (!StrikeApproach.TryPlan(ToCore(target.Aim.position - current), target.Radius, clip,
                now, contact, Time.fixedDeltaTime, out approach)) return;
            destination = target;
            approachOrigin = current;
        }

        private bool StepApproach()
        {
            if (destination == null) return false;
            if (!destination.isActiveAndEnabled ||
                Physics.Linecast(current, destination.Aim.position, 1 << 6, QueryTriggerInteraction.Ignore))
            {
                CancelApproach();
                return false;
            }
            Vector3 goal = approachOrigin + ToUnity(approach.Offset(Time.fixedTimeAsDouble));
            Vector3 travel = goal - current;
            // Stop if a partner moves away. A blocked sweep never retries through or around cover.
            if (Vector3.Distance(goal, destination.Aim.position) > Vector3.Distance(current, destination.Aim.position) + .001f)
            {
                CancelApproach();
                return false;
            }
            if (travel.sqrMagnitude > 1e-10f) body.Move(travel);
            current = transform.position;
            Velocity = Vector3.zero;
            ground.Observe(SampleFloor(), NVec.Zero, lowHover);
            stamina.Step(false, boostTuning, Time.fixedDeltaTime);
            if ((current - goal).sqrMagnitude > .0004f || Time.fixedTimeAsDouble >= approach.Contact)
                CancelApproach();
            return true;
        }

        private void FixedUpdate()
        {
            if (pendingSpawn.HasValue)
            {
                EndEvade();
                CancelApproach();
                body.enabled = false;
                transform.position = pendingSpawn.Value;
                body.enabled = true;
                pendingSpawn = null;
                previous = current = transform.position;
                presentationRoot.localPosition = Vector3.zero;
                Velocity = Vector3.zero;
                ClearInput();
                ground.Reset(SampleFloor());
                stamina.Reset();
                PoseReset?.Invoke();
                return;
            }

            previous = current;
            if (IsEvading)
            {
                StepEvade();
                return;
            }
            if (StepApproach()) return;
            bool fast = boost && CanBoost;
            float gap = SampleFloor();
            ground.Observe(gap, ToCore(Velocity), lowHover);
            var step = ground.Step(ToCore(Velocity), wish, fast, lowHover, Tuning, Time.fixedDeltaTime);
            Vector3 travel = ToUnity(step.Displacement);
            bool walking = IsGrounded && !fast && wish.Y <= 0;
            if (walking)
            {
                // Follow the tangent at the requested planar speed. Never aim through
                // the skin, which would force a competing downhill correction.
                travel.y = -(travel.x * floorNormal.x + travel.z * floorNormal.z) / floorNormal.y - gap;
            }
            var flags = body.Move(travel);
            if ((flags & CollisionFlags.Above) != 0) ground.CancelLift();
            // A side sweep across a triangle seam can move the capsule vertically
            // even on a level pass. Sweep back safely, never teleport through geometry.
            if ((flags & CollisionFlags.Sides) != 0 && travel.y == 0f)
            {
                float drift = transform.position.y - previous.y;
                if (Mathf.Abs(drift) > 1e-6f) body.Move(Vector3.down * drift);
            }
            current = transform.position;
            var actual = ToCore(current - previous);
            if (walking)
                Velocity = ToUnity(FlightGround.WalkVelocity(step, actual));
            else
                Velocity = ToUnity(flags == CollisionFlags.None ? step.Velocity :
                    FlightMotor.AfterContact(step, actual, Time.fixedDeltaTime));
            ground.Observe(SampleFloor(), ToCore(Velocity), lowHover);
            stamina.Step(fast && !IsGrounded && wish.LengthSquared() > 1e-6f &&
                actual.LengthSquared() > 1e-8f, boostTuning, Time.fixedDeltaTime);
            if (IsGrounded) Velocity = new Vector3(Velocity.x, 0, Velocity.z);
        }

        private void Update()
        {
            if (usePreviewKeyboard)
            {
                var k = Keyboard.current;
                if (k == null || !Application.isFocused) ClearInput();
                else SetIntent(new Vector2(k.dKey.ReadValue() - k.aKey.ReadValue(),
                                           k.wKey.ReadValue() - k.sKey.ReadValue()),
                    k.spaceKey.ReadValue() - k.leftCtrlKey.ReadValue(), k.leftShiftKey.isPressed);
                SetLowHover(k != null && Application.isFocused && k.leftAltKey.isPressed);
            }

            float alpha = (float)((Time.timeAsDouble - Time.fixedTimeAsDouble) / Time.fixedDeltaTime);
            presentationRoot.position = Vector3.Lerp(previous, current, alpha);
        }

        private static NVec ToCore(Vector3 v) => new NVec(v.x, v.y, v.z);
        private static Vector3 ToUnity(NVec v) => new Vector3(v.X, v.Y, v.Z);
    }
}
