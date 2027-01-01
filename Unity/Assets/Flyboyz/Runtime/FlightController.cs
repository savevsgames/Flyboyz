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

        private CharacterController body;
        private NVec heading = NVec.UnitZ;
        private NVec wish;
        private bool boost;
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
            capsule.center = Vector3.zero;
            capsule.skinWidth = 0.04f;
            capsule.stepOffset = 0;
            capsule.slopeLimit = 90;
            capsule.minMoveDistance = 0;
        }

        private void OnEnable()
        {
            body = GetComponent<CharacterController>();
            if (presentationRoot == null || presentationRoot.parent != transform || view == null)
            {
                Debug.LogError("Flight needs a direct PresentationRoot child and a view transform.", this);
                enabled = false;
                return;
            }
            previous = current = transform.position;
            presentationRoot.localPosition = Vector3.zero;
            heading = FlightMotor.Heading(ToCore(view.forward), NVec.UnitZ);
            ClearInput();
            Velocity = Vector3.zero;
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
            boost = false;
        }

        // A checkpoint or handoff supplies a known clear spawn, in world space.
        public void RequestSpawn(Vector3 position) => pendingSpawn = position;

        private void FixedUpdate()
        {
            if (pendingSpawn.HasValue)
            {
                body.enabled = false;
                transform.position = pendingSpawn.Value;
                body.enabled = true;
                pendingSpawn = null;
                previous = current = transform.position;
                presentationRoot.localPosition = Vector3.zero;
                Velocity = Vector3.zero;
                ClearInput();
                PoseReset?.Invoke();
                return;
            }

            previous = current;
            var tuning = profile == Profile.Swift ? FlightTuning.Swift : FlightTuning.Precise;
            var step = FlightMotor.Step(ToCore(Velocity), wish, boost, tuning, Time.fixedDeltaTime);
            Vector3 travel = ToUnity(step.Displacement);
            var flags = body.Move(travel);
            // A side sweep across a triangle seam can move the capsule vertically
            // even on a level pass. Sweep back safely, never teleport through geometry.
            if ((flags & CollisionFlags.Sides) != 0 && travel.y == 0f)
            {
                float drift = transform.position.y - previous.y;
                if (Mathf.Abs(drift) > 1e-6f) body.Move(Vector3.down * drift);
            }
            current = transform.position;
            Velocity = ToUnity(flags == CollisionFlags.None ? step.Velocity :
                FlightMotor.AfterContact(step, ToCore(current - previous), Time.fixedDeltaTime));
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
            }

            float alpha = (float)((Time.timeAsDouble - Time.fixedTimeAsDouble) / Time.fixedDeltaTime);
            presentationRoot.position = Vector3.Lerp(previous, current, alpha);
        }

        private static NVec ToCore(Vector3 v) => new NVec(v.x, v.y, v.z);
        private static Vector3 ToUnity(NVec v) => new Vector3(v.X, v.Y, v.Z);
    }
}
