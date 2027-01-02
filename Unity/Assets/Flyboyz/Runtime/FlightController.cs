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
        [SerializeField] private FlightBuild actorBuild;
        private FlightBuild? pendingBuild;
        private FlightCapsule capsule;
        public FlightBuild Build => actorBuild;
        [System.Serializable]
        public sealed class Response
        {
            [Range(1, 80)] public float cruise, boost;
            [Range(1, 800)] public float start, turn, brake;

            public Response(FlightTuning preset)
            {
                cruise = preset.Cruise;
                boost = preset.Boost;
                start = preset.Acceleration;
                turn = preset.Turn;
                brake = preset.Brake;
            }

            public FlightTuning Read()
            {
                float normal = Mathf.Clamp(cruise, 1, 80);
                return new FlightTuning(normal, Mathf.Clamp(boost, normal, 80),
                    Mathf.Clamp(start, 1, 800), Mathf.Clamp(brake, 1, 800), Mathf.Clamp(turn, 1, 800));
            }
        }

        [SerializeField] private Profile profile = Profile.Precise;
        [SerializeField] private Response precise = new Response(FlightTuning.Precise);
        [SerializeField] private Response swift = new Response(FlightTuning.Swift);
        public Response LiveResponse => profile == Profile.Swift ? swift : precise;
        [SerializeField] private bool usePreviewKeyboard = true;

        [SerializeField] private BoostTuning boostTuning = BoostTuning.Default;
        private readonly FlightStamina stamina = new FlightStamina();
        private FlightTuning Tuning => LiveResponse.Read();
        public float CruiseSpeed => Tuning.Cruise;
        public FlyTime Clock { get; } = new FlyTime();
        public double EnemyTime => Clock.EnemyTime(Time.timeAsDouble);
        internal bool HoldForCharge { get; set; }
        internal bool TrySpendStamina(float cost)
        {
            if (!stamina.TrySpend(cost, boostTuning, HeavyStrike.RefillDelay)) return false;
            if (!stamina.Available && Clock.Active) Clock.Set(Time.timeAsDouble, true, true, false);
            return true;
        }

        private void Spend(bool movingBoost)
        {
            stamina.Step(movingBoost, boostTuning, Time.fixedDeltaTime, Clock.Active);
            if (Clock.Active && !stamina.Available) Clock.Set(Time.timeAsDouble, true, true, false);
        }
        public float Stamina => stamina.Value;
        public bool IsBoosting => stamina.IsBoosting;
        public bool CanBoost => stamina.Available;

        private CharacterController body;
        private NVec heading = NVec.UnitZ;
        internal NVec Heading => heading;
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
            ConfigureBody(GetComponent<CharacterController>());
        }

        private void ConfigureBody(CharacterController controller)
        {
            capsule = new FlightCapsule(actorBuild);
            controller.stepOffset = 0;
            controller.height = capsule.Height;
            controller.radius = capsule.Radius;
            controller.skinWidth = FlightCapsule.Skin;
            controller.center = Vector3.up * capsule.CenterY;
            controller.slopeLimit = 90;
            controller.minMoveDistance = 0;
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
            ConfigureBody(body);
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
                FlightGround.Range + capsule.Sole, 1 << 6, QueryTriggerInteraction.Ignore))
                return FlightGround.Range;

            GroundDistance = Mathf.Max(0, hit.distance - capsule.Sole);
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
        public void RequestSpawn(Vector3 position) => RequestSpawn(position, actorBuild);

        public void RequestSpawn(Vector3 position, FlightBuild build)
        {
            pendingSpawn = position;
            pendingBuild = build;
        }

        private Vector3 evadeVelocity, resumeVelocity;
        private float evadeLeft;
        public bool IsEvading => evadeLeft > 0;

        internal void BeginEvade(Vector3 direction)
        {
            CancelApproach();
            resumeVelocity = Velocity;
            evadeLeft = SparringRing.EvadeDuration;
            evadeVelocity = direction.normalized * SparringRing.EvadeSpeed(Velocity.magnitude, false);
            PartnerFraction(transform.position, evadeVelocity * evadeLeft, true, out _, out bool breakthrough);
            if (breakthrough)
                evadeVelocity = direction.normalized * SparringRing.EvadeSpeed(Velocity.magnitude, true);
            Velocity = evadeVelocity;
        }

        internal void EndEvade()
        {
            if (IsEvading) Velocity = resumeVelocity;
            evadeLeft = 0;
        }

        private float PartnerFraction(Vector3 from, Vector3 travel, bool push,
            out Vector3 nearest, out bool breakthrough)
        {
            nearest = default;
            float yielding = 1;
            float fraction = 1;
            foreach (var target in Targetable.Active)
            {
                if (target.gameObject.scene != gameObject.scene ||
                    !target.TryGetComponent<PracticeEnemy>(out var partner) ||
                    !partner.isActiveAndEnabled || partner.IsKnockedOut || target.transform.IsChildOf(transform)) continue;
                Vector3 at = partner.transform.position;
                float entry = SparringRing.PilotFraction(ToCore(from), ToCore(travel), ToCore(at));
                if (entry >= fraction) continue;
                if (push && SparringRing.Yields(partner.IsLightweight, partner.IsStaggered, partner.IsThrown))
                {
                    yielding = Mathf.Min(yielding, entry);
                    continue;
                }
                fraction = entry;
                nearest = at;
            }
            breakthrough = yielding < fraction;
            return fraction;
        }

        // Partners have no physics colliders. Keep the world sweep and restrict
        // its requested segment against every partner, including non-targets.
        private CollisionFlags MovePilot(Vector3 travel, bool push = false, bool slide = false)
        {
            Vector3 from = transform.position;
            float fraction = PartnerFraction(from, travel, push, out var partner, out _);
            var flags = body.Move(travel * fraction);
            if (flags != CollisionFlags.None)
            {
                // A wall can redirect the controller off the requested segment.
                Vector3 actual = transform.position - from;
                float safe = PartnerFraction(from, actual, push, out _, out _);
                if (safe < 1) flags |= body.Move(actual * (safe - 1));
            }
            if (fraction >= 1) return flags;
            if (slide)
            {
                // Sweep the remaining tangent once against the world and *all*
                // partners. Another blocker ends this move, as does a strike dash.
                Vector3 tangent = ToUnity(SparringRing.Slide(ToCore(transform.position),
                    ToCore(travel * (1 - fraction)), ToCore(partner)));
                if (tangent.sqrMagnitude > 1e-10f) flags |= MovePilot(tangent, push);
            }
            return flags | CollisionFlags.Sides;
        }

        private void StepEvade()
        {
            float duration = Mathf.Min(Time.fixedDeltaTime, evadeLeft);
            Vector3 delta = evadeVelocity * duration;
            MovePilot(delta, push: true, slide: true);
            current = transform.position;
            if (Vector3.Dot(current - previous, delta) < delta.sqrMagnitude * .5f || evadeLeft - duration < .00001f)
                EndEvade();
            else evadeLeft -= duration;
            ground.Observe(SampleFloor(), ToCore(Velocity), lowHover);
            Spend(false);
        }

        private StrikeApproach approach;
        private Targetable destination;
        private Vector3 approachOrigin;

        internal void CancelApproach() => destination = null;
        internal Vector3 ReelDrift { get; set; }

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
            var goalPoint = destination.Aim.position;
            if (!destination.isActiveAndEnabled ||
                Physics.Linecast(current, goalPoint, 1 << 6, QueryTriggerInteraction.Ignore))
            {
                CancelApproach();
                return false;
            }
            Vector3 goal = approachOrigin + ToUnity(approach.Offset(Time.fixedTimeAsDouble));
            Vector3 travel = goal - current;
            // Stop if a partner moves away. A blocked sweep never retries through or around cover.
            if (Vector3.Distance(goal, goalPoint) > Vector3.Distance(current, goalPoint) + .001f)
            {
                CancelApproach();
                return false;
            }
            if (travel.sqrMagnitude > 1e-10f) MovePilot(travel);
            current = transform.position;
            Velocity = Vector3.zero;
            ground.Observe(SampleFloor(), NVec.Zero, lowHover);
            Spend(false);
            if ((current - goal).sqrMagnitude > .0004f || Time.fixedTimeAsDouble >= approach.Contact)
                CancelApproach();
            return true;
        }

        public Vector3 CurrentDrift { get; set; }
        private void FixedUpdate()
        {
            if (pendingSpawn.HasValue)
            {
                EndEvade();
                CancelApproach();
                body.enabled = false;
                if (pendingBuild.HasValue && pendingBuild.Value != actorBuild)
                {
                    actorBuild = pendingBuild.Value;
                    ConfigureBody(body);
                }
                pendingBuild = null;
                transform.position = pendingSpawn.Value;
                body.enabled = true;
                pendingSpawn = null;
                ReelDrift = Vector3.zero;
                previous = current = transform.position;
                presentationRoot.localPosition = Vector3.zero;
                Velocity = Vector3.zero;
                ClearInput();
                ground.Reset(SampleFloor());
                stamina.Reset();
                Clock.Set(Time.timeAsDouble, false, false, true);
                PoseReset?.Invoke();
                return;
            }

            previous = current;
            if (HoldForCharge)
            {
                Velocity = ReelDrift = CurrentDrift = Vector3.zero;
                ground.Observe(SampleFloor(), NVec.Zero, lowHover);
                Spend(false);
                return;
            }
            if (ReelDrift.sqrMagnitude > 0)
            {
                MovePilot(ReelDrift, slide: true);
                previous = current = transform.position;
                ReelDrift = Vector3.zero;
            }
            if (CurrentDrift.sqrMagnitude > 0)
            {
                MovePilot(CurrentDrift);
                previous = current = transform.position;
                CurrentDrift = Vector3.zero;
            }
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
            WallNormal = SecondWallNormal = Vector3.zero;
            if (!walking) travel = SweepWalls(travel);
            var flags = MovePilot(travel, push: fast, slide: true);
            if (WallNormal != Vector3.zero) flags |= CollisionFlags.Sides;
            if ((flags & CollisionFlags.Above) != 0) ground.CancelLift();
            // A side sweep across a triangle seam can move the capsule vertically
            // even on a level pass. Sweep back safely, never teleport through geometry.
            if ((flags & CollisionFlags.Sides) != 0 && travel.y == 0f)
            {
                float drift = transform.position.y - previous.y;
                if (Mathf.Abs(drift) > 1e-6f) MovePilot(Vector3.down * drift);
            }
            current = transform.position;
            var actual = ToCore(current - previous);
            if (walking)
                Velocity = ToUnity(FlightGround.WalkVelocity(step, actual));
            else
                Velocity = ToUnity(flags == CollisionFlags.None ? step.Velocity :
                    FlightMotor.AfterContact(step, actual, Time.fixedDeltaTime,
                        ToCore(WallNormal), ToCore(SecondWallNormal)));
            ground.Observe(SampleFloor(), ToCore(Velocity), lowHover);
            Spend(fast && !IsGrounded && wish.LengthSquared() > 1e-6f &&
                actual.LengthSquared() > 1e-8f);
            if (IsGrounded) Velocity = new Vector3(Velocity.x, 0, Velocity.z);
        }

        private readonly RaycastHit[] wallHits = new RaycastHit[12];
        public Vector3 WallNormal { get; private set; }
        public Vector3 SecondWallNormal { get; private set; }

        // Project against at most two upright faces. Leave slopes, the curved
        // bore, floor and ceiling to the existing CharacterController sweep.
        private Vector3 SweepWalls(Vector3 travel)
        {
            Vector3 centre = current + body.center;
            Vector3 half = Vector3.up * Mathf.Max(0, body.height * .5f - body.radius);
            float radius = body.radius + body.skinWidth - FlightMotor.WallInset;
            for (int pass = 0; pass < 2; pass++)
            {
                float length = travel.magnitude;
                if (length < .00001f) break;
                // Look beyond the tick so a shallow approach sees the wall before
                // the skin touches it. ClipWall only trims this tick's movement.
                int count = Physics.CapsuleCastNonAlloc(centre - half, centre + half, radius,
                    travel / length, wallHits, length * 3 + .02f, 1 << 6, QueryTriggerInteraction.Ignore);
                float nearest = float.PositiveInfinity;
                Vector3 clipped = travel, normal = Vector3.zero;
                for (int i = 0; i < count; i++)
                {
                    RaycastHit hit = wallHits[i];
                    // Initial overlaps can report the opposite of travel as a synthetic normal.
                    if (hit.distance <= 0 || hit.distance >= nearest) continue;
                    Vector3 candidate = ToUnity(FlightMotor.ClipWall(ToCore(travel), ToCore(hit.normal), hit.distance));
                    if ((travel - candidate).sqrMagnitude < 1e-12f) continue;
                    nearest = hit.distance;
                    clipped = candidate;
                    normal = hit.normal;
                }
                if (normal == Vector3.zero) break;
                if (pass == 0) WallNormal = normal;
                else SecondWallNormal = normal;
                travel = clipped;
            }
            return travel;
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
