using Flyboyz.Core;
using Flyboyz.Presentation.FlightCamera;
using Flyboyz.Presentation.Menu;
using Flyboyz.Presentation.Targeting;
using Flyboyz.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Flyboyz.Presentation.Flight
{
    /// <summary>Connects mouse and keyboard to the flight controller and camera, and owns the cursor.</summary>
    [DisallowMultipleComponent]
    public sealed class FlightInputDriver : MonoBehaviour
    {
        [SerializeField] private InputActionAsset controls;
        [SerializeField] private FlightController flight;
        [SerializeField] private FlightCameraRig rig;
        [SerializeField, Tooltip("Degrees per mouse count.")] private float mouseSensitivity = 0.1f;

        private InputAction slowTime, openMenu;
        private GameMenu menu;
        private AtticDirector attic;
        private OpeningDirector opening;
        private readonly LowHoverToggle hover = new LowHoverToggle();
        private readonly ZoneAim aim = new ZoneAim();
        private Targetable aimed;

        /// <summary>True while slow time runs.</summary>
        public bool IsSlowTime => flight.Clock.Active;

        /// <summary>True while the near-ground hover key is on, at any height.</summary>
        public bool IsHoverOn => hover.On;

        /// <summary>True once the near-ground hover holds him at the floor.</summary>
        public bool IsHoverHeld => hover.On && flight.IsLowHover;

        /// <summary>Where slow time aims, from -1 (low) to 1 (high).</summary>
        public float AimHeight => aim.Height;

        // Share of cruise speed for sinking to the floor after C. FlightGround slows the last stretch.
        private const float SinkInput = 0.4f;

        // Units per second off an edge he catches on while sinking.
        private const float EdgeSpeed = 1.5f;

        private CharacterController body;
        private FlightAnimator pose;
        private InputActionMap map;
        private InputAction move, look, climb, boost, lowHover, strike, pause;
        private InputAction switchTarget, counter, evade, block;
        private SparringDefense defense;
        public TargetLock Targeting { get; private set; }
        private Vector3 startPosition;
        private float startYaw;
        private InputAction lockTarget, zoom;

        /// <summary>True while the cursor is free and the player's input is ignored. The world keeps running.</summary>
        public bool Paused { get; private set; }

        private void OnEnable()
        {
            attic = flight.GetComponent<AtticDirector>();
            opening = flight.GetComponent<OpeningDirector>();
            map = controls.FindActionMap("Gameplay", true);
            move = map.FindAction("Move", true);
            look = map.FindAction("Look", true);
            climb = map.FindAction("Climb", true);
            boost = map.FindAction("Boost", true);
            lowHover = map.FindAction("LowHover", true);
            slowTime = map.FindAction("SlowTime", true);
            openMenu = map.FindAction("Menu", true);
            if (menu == null) menu = gameObject.AddComponent<GameMenu>();
            strike = map.FindAction("Strike", true);
            switchTarget = map.FindAction("SwitchTarget", true);
            block = map.FindAction("Block", true);
            counter = map.FindAction("Counter", true);
            evade = map.FindAction("Evade", true);
            pose = flight.GetComponent<FlightAnimator>();
            body = flight.GetComponent<CharacterController>();
            Targeting = flight.GetComponent<TargetLock>();
            if (Targeting == null) Targeting = flight.gameObject.AddComponent<TargetLock>();
            if (!flight.TryGetComponent<FlightSounds>(out _)) flight.gameObject.AddComponent<FlightSounds>();
            RegisterCourseTargets();
            pause = map.FindAction("Pause", true);
            lockTarget = map.FindAction("LockTarget", true);
            zoom = map.FindAction("Zoom", true);
            map.Enable();

            startPosition = flight.transform.position;
            startYaw = flight.transform.eulerAngles.y;
            flight.PoseReset += SnapCamera;
            SetPaused(false);
        }

        // Temporary Bootstrap adapters for the original three marker spheres.
        // Production creatures opt in with their own Targetable components.
        private void RegisterCourseTargets()
        {
            if (gameObject.scene.name != "Bootstrap") return;
            var course = GameObject.Find("/Course");
            if (course == null) return;
            for (int i = 1; i <= 3; ++i)
            {
                var marker = course.transform.Find("Marker" + i);
                if (marker != null && marker.GetComponent<Targetable>() == null)
                    marker.gameObject.AddComponent<Targetable>();
            }
        }

        /// <summary>Gap under the soles, further than FlightController.GroundDistance sees.</summary>
        private float FloorGap() =>
            Physics.Raycast(flight.transform.position, Vector3.down, out RaycastHit floor,
                LowHoverToggle.Reach + FlightGround.Sole, 1 << 6, QueryTriggerInteraction.Ignore)
                ? floor.distance - FlightGround.Sole
                : LowHoverToggle.Reach;

        /// <summary>
        /// Level input that takes him off an edge he has caught on while sinking, or zero. His rounded underside can
        /// rest on a ledge beside the line straight down that finds the floor.
        /// </summary>
        private Vector2 OffTheEdge()
        {
            const float lift = 0.2f;
            Vector3 foot = flight.transform.position + body.center + Vector3.down * (body.height * 0.5f - body.radius);
            if (!Physics.SphereCast(foot + Vector3.up * lift, body.radius, Vector3.down, out RaycastHit edge,
                    lift + 2f * body.skinWidth, 1 << 6, QueryTriggerInteraction.Ignore))
            {
                return Vector2.zero;
            }

            Vector3 away = Vector3.ProjectOnPlane(foot - edge.point, Vector3.up).normalized;
            Vector3 ahead = Vector3.ProjectOnPlane(rig.transform.forward, Vector3.up).normalized;
            return new Vector2(Vector3.Dot(away, Vector3.Cross(Vector3.up, ahead)), Vector3.Dot(away, ahead)) *
                (EdgeSpeed / flight.CruiseSpeed);
        }

        private void StopHover()
        {
            hover.Clear();
            flight.SetLowHover(false);
        }

        /// <summary>Moves the place R returns to, such as a checkpoint. His first heading stays.</summary>
        public void SetStart(Vector3 position) => startPosition = position;
        public void SetStart(Vector3 position, float yaw) { startPosition = position; startYaw = yaw; }

        private void OnDisable()
        {
            flight.PoseReset -= SnapCamera;
            StopHover();
            if (Targeting != null) Targeting.SetCombatInput(false, false, StrikeZone.None);
            if (rig != null)
            {
                // The controller reads the camera's heading here, and a closing scene may destroy the camera first.
                flight.SetIntent(Vector2.zero, 0f, false);
            }

            map.Disable();
            SetPaused(true);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && isActiveAndEnabled)
            {
                SetPaused(true);
            }
        }

        private void Update()
        {
            bool resume = Paused && strike.WasPressedThisFrame();
            if (menu.IsOpen && (pause.WasPressedThisFrame() || openMenu.WasPressedThisFrame()))
            {
                menu.Close();
            }
            else if (pause.WasPressedThisFrame())
            {
                // The lock button defends while locked, so Escape lets go first and pauses on the next press.
                if (!Paused && Targeting.Current != null)
                {
                    Targeting.Clear();
                }
                else
                {
                    SetPaused(true);
                }
            }
            else if (resume)
            {
                SetPaused(false);
            }
            else if (!Paused && openMenu.WasPressedThisFrame())
            {
                menu.Open();
            }

            if (attic != null && attic.isActiveAndEnabled &&
                attic.Controls(Paused || menu.IsOpen, evade.WasPressedThisFrame(), map))
            {
                flight.SetIntent(Vector2.zero, 0f, false);
                return;
            }

            if (opening != null)
            {
                opening.Controls(map, menu.IsOpen, Paused);
                if (opening.BlockInput)
                {
                    flight.SetIntent(Vector2.zero, 0f, false);
                    return;
                }
            }

            if (Paused)
            {
                // Zero has to be sent too, or he keeps the last command.
                flight.SetIntent(Vector2.zero, 0f, false);
                StopHover();
                Targeting.SetCombatInput(false, false, StrikeZone.None);
                return;
            }

            if (menu.IsOpen)
            {
                // The world still moves, so a strike or blow already on its way must still land. The lock stays.
                flight.SetIntent(Vector2.zero, 0f, false);
                Targeting.SetCombatInput(false, false, StrikeZone.None);
                if (defense != null && defense.isActiveAndEnabled)
                {
                    defense.ReadInput(Targeting, Vector3.back, false, false, false);
                }

                Targeting.ReadInput(rig.transform, Vector2.zero, false, false, rig.TrackTarget == null);
                return;
            }

            if (flight.TryGetComponent(out ClubFinale finale) && finale.isActiveAndEnabled)
            {
                if (finale.OnRadio)
                {
                    flight.SetIntent(Vector2.zero, 0f, false);
                    Targeting.SetCombatInput(false, false, StrikeZone.None);
                    finale.Answer();
                    return;
                }
                finale.Read(map);
            }
            StoryPlayer.Active?.Stats.Control(flight);
            if (opening == null && flight.TryGetComponent(out ClubWorks club) && club.isActiveAndEnabled)
                SetStart(club.Read(map));
            if (opening == null && flight.TryGetComponent(out MountainLift lift) && lift.isActiveAndEnabled) lift.Read(map);
            if (opening == null && flight.TryGetComponent(out MarketMill mill)) { mill.Read(map); SetStart(mill.RetryPosition); }
            if (opening == null && flight.TryGetComponent(out PracticeMenu practice)) practice.Read(map);
            else if (opening == null && flight.TryGetComponent(out JackpotLesson lesson) && lesson.isActiveAndEnabled)
                lesson.Read(map);

            // Temporary test key, so it is not in the action map. Remove with real checkpoints.
            if (opening == null && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                StoryPlayer.Active?.Stats.Retry();
                flight.RequestSpawn(flight.TryGetComponent(out PracticeMenu round) && round.CurtainRound
                    ? round.CurtainStart : startPosition);
            }

            if (Targeting.Current != aimed)
            {
                aimed = Targeting.Current;
                aim.Centre();
            }

            // First, because defence and attacks both read the clock it sets.
            Targeting.SetCombatInput(slowTime.IsPressed(), !resume && strike.IsPressed(), aim.Zone);

            rig.HoldPitch = IsSlowTime && rig.TrackTarget != null;
            if (!IsSlowTime)
            {
                aim.Centre();
            }
            else if (rig.HoldPitch)
            {
                // The camera holds the target in frame, so up and down choose where to hit it. Sent again before the
                // strike is read, so a flick and a click in one frame hit the zone the flick reached.
                aim.Add(look.ReadValue<Vector2>().y * mouseSensitivity);
                Targeting.SetCombatInput(slowTime.IsPressed(), !resume && strike.IsPressed(), aim.Zone);
            }

            if (defense == null) flight.TryGetComponent(out defense);
            if (defense != null && defense.isActiveAndEnabled)
            {
                Vector2 held = move.ReadValue<Vector2>();
                if (held.sqrMagnitude < .04f) held = Vector2.down;
                Vector3 dodge = Quaternion.Euler(0, rig.transform.eulerAngles.y, 0) * new Vector3(held.x, 0, held.y);
                defense.ReadInput(Targeting, dodge, !resume && counter.WasPressedThisFrame(),
                    !resume && block.IsPressed(), !resume && evade.WasPressedThisFrame());
            }

            if (flight.TryGetComponent(out MantisEncounter mantis) && mantis.isActiveAndEnabled)
                mantis.Read(Targeting);

            // The click that recaptures the cursor must never also attack.
            Targeting.ReadInput(rig.transform, move.ReadValue<Vector2>(),
                !resume && !flight.IsEvading && strike.WasPressedThisFrame(), !resume && switchTarget.WasPressedThisFrame(),
                freeAim: rig.TrackTarget == null, groundStance: flight.IsGrounded ||
                    (flight.IsLowHover && pose != null && pose.InStance),
                lockOn: lockTarget.WasPressedThisFrame());

            // Mouse movement is already per frame, so frame time does not belong here.
            rig.AddLook(menu.Look(look.ReadValue<Vector2>() * mouseSensitivity));

            // A notch is 1 or 120 depending on the Input System's scroll setting.
            float scroll = zoom.ReadValue<float>();
            rig.AddZoom(Mathf.Abs(scroll) >= 20f ? scroll / 120f : scroll);

            // He flies where the picture points, or at the target while the camera tracks one.
            float pitch = rig.AimPitch;
            Vector2 planar = move.ReadValue<Vector2>();
            bool stance = hover.Step(lowHover.WasPressedThisFrame(), (boost.IsPressed() && flight.CanBoost) ||
                climb.ReadValue<float>() > 0f || (planar.y > 0f && LookFlight.Angle(pitch) > LookFlight.TakeOffAbove),
                FloorGap());

            // FlightGround holds him at the floor from half a unit up. From higher, sink to there.
            float rise = climb.ReadValue<float>() - (stance && flight.GroundDistance > 0.5f ? SinkInput : 0f);
            LookFlight.Command command = LookFlight.Steer(
                planar.x, planar.y, rise, pitch, boost.IsPressed() && flight.CanBoost,
                flight.IsGrounded || stance, flight.GroundDistance, flight.CruiseSpeed,
                flight.LiveResponse.boost);
            var level = new Vector2(command.Strafe, command.Forward);
            if (stance && flight.GroundDistance > 0.5f && planar == Vector2.zero)
            {
                level = OffTheEdge();
            }

            flight.SetIntent(level, command.Climb, boost.IsPressed());
            flight.SetLowHover(stance);
        }

        private void SnapCamera()
        {
            Targeting.Clear();
            StopHover();
            bool curtain = flight.TryGetComponent(out PracticeMenu round) && round.CurtainRound;
            rig.Snap(opening != null ? opening.SpawnYaw : curtain ? 180f : startYaw);
        }

        private void SetPaused(bool paused)
        {
            if (paused && defense != null && defense.isActiveAndEnabled) defense.Suspend();
            if (paused && Targeting != null) Targeting.Clear();
            if (paused && menu != null) menu.Close();
            Paused = paused;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }
    }
}
