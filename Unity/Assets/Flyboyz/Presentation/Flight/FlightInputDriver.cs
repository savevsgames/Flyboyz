using Flyboyz.Presentation.FlightCamera;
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

        private InputActionMap map;
        private InputAction move, look, climb, boost, lowHover, strike, pause;
        private Vector3 startPosition;
        private float startYaw;

        /// <summary>True while the cursor is free and the player's input is ignored. The world keeps running.</summary>
        public bool Paused { get; private set; }

        private void OnEnable()
        {
            map = controls.FindActionMap("Gameplay", true);
            move = map.FindAction("Move", true);
            look = map.FindAction("Look", true);
            climb = map.FindAction("Climb", true);
            boost = map.FindAction("Boost", true);
            lowHover = map.FindAction("LowHover", true);
            strike = map.FindAction("Strike", true);
            pause = map.FindAction("Pause", true);
            map.Enable();

            startPosition = flight.transform.position;
            startYaw = flight.transform.eulerAngles.y;
            flight.PoseReset += SnapCamera;
            SetPaused(false);
        }

        private void OnDisable()
        {
            flight.PoseReset -= SnapCamera;
            flight.SetLowHover(false);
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
            if (pause.WasPressedThisFrame())
            {
                SetPaused(true);
            }
            else if (Paused && strike.WasPressedThisFrame())
            {
                SetPaused(false);
            }

            if (Paused)
            {
                // Zero has to be sent too, or he keeps the last command.
                flight.SetIntent(Vector2.zero, 0f, false);
                flight.SetLowHover(false);
                return;
            }

            // Temporary test key, so it is not in the action map. Remove with real checkpoints.
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                flight.RequestSpawn(startPosition);
            }

            // Mouse movement is already per frame, so frame time does not belong here.
            rig.AddLook(look.ReadValue<Vector2>() * mouseSensitivity);

            // He flies where the picture points, so this reads the camera's real pitch.
            float pitch = Mathf.Asin(Mathf.Clamp(rig.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            Vector2 planar = move.ReadValue<Vector2>();
            bool stance = lowHover.IsPressed();
            LookFlight.Command command = LookFlight.Steer(
                planar.x, planar.y, climb.ReadValue<float>(), pitch, boost.IsPressed() && flight.CanBoost,
                flight.IsGrounded || stance, flight.GroundDistance, flight.CruiseSpeed);
            flight.SetIntent(new Vector2(command.Strafe, command.Forward), command.Climb, boost.IsPressed());
            flight.SetLowHover(stance);
        }

        private void SnapCamera()
        {
            rig.Snap(startYaw);
        }

        private void SetPaused(bool paused)
        {
            Paused = paused;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }
    }
}
