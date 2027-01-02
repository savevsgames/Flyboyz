using System.Collections;
using System.Collections.Generic;
using System.IO;
using Flyboyz.Presentation.Flight;
using Flyboyz.Presentation.FlightCamera;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>
    /// Plays Bootstrap through a virtual keyboard and mouse, so the action map, driver, controller, camera and
    /// kid are all the real ones. Pictures go to Unity/Artifacts/BootstrapFlight when there is a graphics device.
    /// </summary>
    public sealed partial class BootstrapFlightTests
    {
        private static readonly Vector3 Spawn = new Vector3(0f, 2f, 0f);

        private Keyboard keyboard;
        private Mouse mouse;
        private InputSettings.BackgroundBehavior background;
        private InputSettings.EditorInputBehaviorInPlayMode editorInput;

        private FlightController flight;
        private FlightInputDriver driver;
        private FlightAnimator flightAnimator;
        private FlightCameraRig rig;
        private Transform visual;
        private Animator animator;
        private GameObject wingBlur;

        [UnitySetUp]
        public IEnumerator LoadBootstrap()
        {
            // Batch mode never has focus, and by default the Input System then ignores keyboards.
            background = InputSystem.settings.backgroundBehavior;
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();

            yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
            GameObject player = GameObject.Find("/PlayerRoot");
            flight = player.GetComponent<FlightController>();
            driver = player.GetComponent<FlightInputDriver>();
            flightAnimator = player.GetComponent<FlightAnimator>();
            visual = player.transform.Find("PresentationRoot/Visual");
            animator = visual.GetComponentInChildren<Animator>();
            wingBlur = animator.transform.Find("WingBlur").gameObject;
            rig = Camera.main.GetComponent<FlightCameraRig>();
            yield return null;
            yield return Click();
            Assert.That(driver.Paused, Is.False);
        }

        [TearDown]
        public void RemoveDevices()
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator FliesThroughTheTubeAndReturnsToHover()
        {
            yield return Hold(0.4f);
            AssertPlaying(FlightClipSelector.Hover);
            Capture("Spawn");

            yield return Hold(.51f, Key.W);
            AssertPlaying(FlightClipSelector.FlyForward);
            Assert.That(flight.Velocity.z, Is.EqualTo(20f).Within(0.1f));
            Assert.That(flight.transform.position.z, Is.InRange(8f, 11f));
            Capture("Cruise");

            yield return Hold(.55f, Key.W, Key.LeftShift);
            AssertPlaying(FlightClipSelector.Boost);
            Assert.That(flight.Velocity.z, Is.EqualTo(40f).Within(0.1f));
            Assert.That(flight.transform.position.z, Is.InRange(14f, 50f), "should be in the tube");
            Capture("TubeBoost");

            Press();
            yield return WaitForClip(FlightClipSelector.BrakeToHover, 0.6f);
            yield return Hold(0.25f);
            AssertPlaying(FlightClipSelector.BrakeToHover);
            Vector3 stopped = flight.transform.position;
            Capture("TubeBrake");

            yield return WaitForClip(FlightClipSelector.Hover, 0.8f);
            yield return Hold(0.5f);
            AssertPlaying(FlightClipSelector.Hover);
            Assert.That(flight.Velocity.magnitude, Is.LessThan(1e-3f));
            Assert.That(Vector3.Distance(flight.transform.position, stopped), Is.LessThan(1e-3f));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AShortHopSettlesWithoutTheFullStop([Values(0.1f, 0.5f, 1f)] float seconds)
        {
            yield return Hold(0.4f);
            yield return Hold(seconds, Key.W);
            Press();
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                Assert.That(flightAnimator.Clip, Is.Not.EqualTo(FlightClipSelector.BrakeToHover));
                yield return null;
            }

            AssertPlaying(FlightClipSelector.Hover);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator CruisesAndBoostsInTheOpen()
        {
            flight.RequestSpawn(new Vector3(-25f, 12f, 60f));
            yield return Hold(0.3f);
            yield return Hold(1.2f, Key.W);
            Capture("AtriumCruise");
            yield return Hold(0.8f, Key.W, Key.LeftShift);
            AssertPlaying(FlightClipSelector.Boost);
            Capture("AtriumBoost");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ClimbsDivesAndKeepsFacing()
        {
            yield return LookTo(0f, 90f);
            yield return Hold(0.6f, Key.W);
            AssertFacing(90f);
            yield return LookTo(80f);
            yield return Hold(1f, Key.W);
            AssertPlaying(FlightClipSelector.Climb);
            AssertFacing(90f);
            Capture("Climb");
            yield return LookTo(-80f);
            yield return Hold(0.6f, Key.W);
            AssertPlaying(FlightClipSelector.Dive);
            AssertFacing(90f);
            Capture("Dive");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator BanksIntoACameraTurnWithoutFlicker()
        {
            foreach (float side in new[] { 1f, -1f })
            {
                flight.RequestSpawn(Spawn + Vector3.up * 10f); // the turn is 13 units across and has to clear the tube
                yield return Hold(0.5f);
                yield return Hold(0.5f, Key.W);

                var clips = new List<string> { flightAnimator.Clip };
                for (float t = 0f; t < 1f; t += Time.deltaTime)
                {
                    // A steady turn from uneven mouse movement.
                    float jitter = 1f + 0.5f * Mathf.Sin(t * 70f);
                    rig.AddLook(new Vector2(side * 170f * jitter * Time.deltaTime, 0f));
                    yield return null;
                    if (flightAnimator.Clip != clips[clips.Count - 1])
                    {
                        clips.Add(flightAnimator.Clip);
                    }
                }

                string bank = side > 0f ? FlightClipSelector.BankRight : FlightClipSelector.BankLeft;
                Assert.That(clips, Is.EqualTo(new[] { FlightClipSelector.FlyForward, bank }));
                Capture(bank);
                yield return Hold(0.6f, Key.W);
                AssertPlaying(FlightClipSelector.FlyForward);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator StandsAndWalksWithoutSliding()
        {
            yield return StandOnTheFloor();
            Capture("Stand");

            yield return Hold(0.5f, Key.W);
            AssertPlaying(FlightClipSelector.Walk);
            Assert.That(flight.IsGrounded, Is.True);
            Assert.That(flight.Velocity.z, Is.EqualTo(FlightClipSelector.WalkSpeed).Within(0.02f));
            Assert.That(animator.speed, Is.EqualTo(1f).Within(0.02f));
            yield return Hold(0.12f, Key.W);
            Capture("Walk");

            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // nothing draws him between pictures
            var boots = visual.gameObject.AddComponent<BootProbe>();
            yield return Hold(2f, Key.W);
            float slide = boots.MeanSlide;
            Debug.Log($"Walking: planted boot moves {slide:0.000} units/s at {flight.Velocity.z:0.000}");
            Assert.That(slide, Is.LessThan(0.15f));

            yield return Hold(0.5f);
            AssertPlaying(FlightClipSelector.Stand);
            Assert.That(animator.speed, Is.EqualTo(1f));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TakesOffFromAWalkWithoutDelay()
        {
            yield return StandOnTheFloor();
            yield return Hold(0.5f, Key.W);
            float floor = flight.transform.position.y;

            yield return LookTo(45f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(flight.IsGrounded, Is.False);
            Assert.That(flight.transform.position.y, Is.GreaterThan(floor));
            yield return null;
            AssertPlaying(FlightClipSelector.WalkTakeOff);
            yield return Hold(0.06f, Key.W);
            Capture("WalkTakeOff");
            yield return Hold(0.5f, Key.W);
            Assert.That(flightAnimator.Clip, Is.EqualTo(FlightClipSelector.FlyForward).Or.EqualTo(FlightClipSelector.Climb));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator GlidesInEveryDirectionFacingTheView()
        {
            yield return StandOnTheFloor();
            yield return Hold(0.05f, Key.C);
            yield return Hold(0.4f);
            AssertPlaying(FlightClipSelector.GroundGuard);
            foreach (var (key, clip) in new[]
            {
                (Key.W, FlightClipSelector.GroundForward), (Key.S, FlightClipSelector.GroundBack),
                (Key.A, FlightClipSelector.GroundLeft), (Key.D, FlightClipSelector.GroundRight)
            })
            {
                yield return Hold(0.5f, key);
                AssertPlaying(clip);
                AssertFacing(0f);
                Assert.That(flight.IsLowHover, Is.True);
                Capture(clip);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator LandsFromTheAirAndStands()
        {
            yield return LookTo(-45f);
            yield return Hold(1f, Key.W);
            yield return Hold(0.5f);
            Assert.That(flight.IsGrounded, Is.True, "Did not land, gap " + flight.GroundDistance);
            AssertPlaying(FlightClipSelector.Stand);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ASignShowsThatLowHoverIsOn()
        {
            var marker = rig.GetComponent<Flyboyz.Presentation.Targeting.TargetMarker>();
            yield return StartAt(12f, 0f);
            Assert.That(marker.HoverShown, Is.False);
            yield return Hold(0.05f, Key.C);
            yield return Hold(0.1f);
            Assert.That(marker.HoverShown, Is.True, "on, while he is still sinking to the floor");
            Assert.That(driver.IsHoverHeld, Is.False);
            Capture("HoverSignHigh");
            yield return Hold(0.05f, Key.C);
            yield return Hold(0.1f);
            Assert.That(marker.HoverShown, Is.False);

            yield return StandOnTheFloor();
            yield return Hold(0.05f, Key.C);
            yield return Hold(0.4f);
            Assert.That(marker.HoverShown, Is.True);
            Assert.That(driver.IsHoverHeld, Is.True);
            Capture("HoverSignHeld");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TheHoverKeyBringsHimDownToTheFloor()
        {
            yield return StartAt(8f, 0f);
            yield return Hold(0.05f, Key.C);
            yield return Hold(3f);
            Assert.That(flight.IsLowHover, Is.True, "gap " + flight.GroundDistance);
            AssertPlaying(FlightClipSelector.GroundGuard);

            // The same key from the same place, called off on the way down.
            yield return StartAt(8f, 0f);
            yield return Hold(0.05f, Key.C);
            yield return Hold(0.3f);
            yield return Hold(0.05f, Key.C);
            yield return Hold(1f);
            Assert.That(flight.IsLowHover, Is.False);
            Assert.That(flight.Velocity.magnitude, Is.LessThan(0.1f));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator SinkingPastALedgeDoesNotCatchOnItsEdge(
            [Values(0.02f, 0.1f, 0.3f)] float past, [Values(0f, 130f)] float turn)
        {
            const float top = 4f;
            GameObject ledge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                ledge.layer = 6;
                ledge.transform.localScale = new Vector3(3f, 1f, 6f);
                ledge.transform.position = new Vector3(Lane.x - 1.5f, top - 0.5f, Lane.z);
                Physics.SyncTransforms();
                flight.RequestSpawn(Lane + new Vector3(past, top + 1f, 0f));
                yield return Hold(0.3f);
                yield return LookTo(0f, turn);
                yield return Hold(0.05f, Key.C);
                yield return Hold(3f);
                Assert.That(flight.IsLowHover, Is.True, "gap " + flight.GroundDistance);
                Assert.That(flight.transform.position.y, Is.LessThan(1f), "still on the ledge");
                Assert.That(flight.transform.position.x - Lane.x, Is.LessThan(1f), "pushed too far");
            }
            finally
            {
                Object.Destroy(ledge);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator EndingLowHoverRunsIntoAWalk()
        {
            yield return StandOnTheFloor();
            yield return Hold(0.05f, Key.C, Key.W);
            yield return Hold(0.6f, Key.W);
            AssertPlaying(FlightClipSelector.GroundForward);
            yield return Hold(0.05f, Key.C, Key.W);
            yield return Hold(0.3f, Key.W);
            Assert.That(flight.IsGrounded, Is.True, "Did not land, gap " + flight.GroundDistance);
            AssertPlaying(FlightClipSelector.WalkLanding);
            Capture("WalkLanding");
            yield return Hold(0.6f, Key.W);
            AssertPlaying(FlightClipSelector.Walk);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator RestartKeyReturnsToTheStart()
        {
            yield return Hold(0.5f, Key.D);
            rig.AddLook(new Vector2(120f, 20f));
            yield return Hold(0.5f, Key.D, Key.LeftShift);
            Assert.That(Vector3.Distance(flight.transform.position, Spawn), Is.GreaterThan(5f));

            bool reset = false;
            flight.PoseReset += () => reset = true;
            Press(Key.R);
            for (float t = 0f; !reset && t < 1f; t += Time.deltaTime)
            {
                yield return null;
            }

            Assert.That(reset, Is.True);
            yield return Hold(0.3f);
            Assert.That(Vector3.Distance(flight.transform.position, Spawn), Is.LessThan(1e-3f));
            Assert.That(Vector3.Dot(rig.PlanarForward, Vector3.forward), Is.GreaterThan(0.999f));
            AssertFacing(0f);
            AssertPlaying(FlightClipSelector.Hover);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator EscapeFreesTheCursorAndAClickResumes()
        {
            yield return Hold(0.1f, Key.Escape);
            Assert.That(driver.Paused, Is.True);
            yield return Hold(0.3f, Key.W);
            Assert.That(Vector3.Distance(flight.transform.position, Spawn), Is.LessThan(1e-3f));

            yield return Click();
            Assert.That(driver.Paused, Is.False);
            yield return Hold(0.3f, Key.W);
            Assert.That(flight.transform.position.z, Is.GreaterThan(1f));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator WheelZoomsFromFarBackToFirstPerson()
        {
            yield return StartAt(12f, 0f);
            Transform pivot = flight.transform.Find("PresentationRoot/CameraTarget");
            float Back() => Vector3.Distance(rig.transform.position, pivot.position);
            float normal = Back();
            yield return Scroll(-10);
            Capture("ZoomFar");
            Assert.That(Back(), Is.EqualTo(normal * 2f).Within(0.3f));
            yield return Scroll(13);
            Capture("ZoomNear");
            Assert.That(Back(), Is.InRange(1.1f, 1.6f));
            Assert.That(rig.SubjectVisibility, Is.GreaterThan(0.6f));
            yield return Scroll(1);
            Capture("ZoomFirstPerson");
            Assert.That(Back(), Is.LessThan(0.15f));
            Assert.That(visual.GetComponentInChildren<Renderer>().forceRenderingOff, Is.True);

            // He still flies and fights the same from there.
            Targetable creature = Creature(flight.transform.position + new Vector3(0.5f, 0f, 6f));
            yield return null;
            yield return PressLock();
            yield return Hold(0.5f);
            Assert.That(driver.Targeting.Current, Is.SameAs(creature));
            Capture("ZoomFirstPersonLock");
            yield return Scroll(-1);
            Assert.That(rig.SubjectVisibility, Is.GreaterThan(0.6f));
        }

        private IEnumerator Scroll(int notches)
        {
            for (int i = 0; i < Mathf.Abs(notches); i++)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { scroll = new Vector2(0f, notches > 0 ? 120f : -120f) });
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
            }

            yield return Hold(0.8f);
        }

        [UnityTest]
        public IEnumerator MouseTurnsTheCameraByCountsNotFrameTime()
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(300f, 0f) });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
            yield return null;
            Assert.That(Camera.main.transform.eulerAngles.y, Is.EqualTo(30f).Within(0.1f));
        }

        [Test]
        public void CourseIsWorldGeometryClearOfTheSpawn()
        {
            GameObject course = GameObject.Find("/Course");
            Assert.That(course, Is.Not.Null);
            foreach (Transform part in course.GetComponentsInChildren<Transform>())
            {
                Assert.That(part.gameObject.layer, Is.EqualTo(6), part.name);
            }

            Assert.That(Physics.CheckSphere(Spawn, 1.9f, 1 << 6), Is.False);
        }

        private void Press(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

        private IEnumerator Hold(float seconds, params Key[] keys)
        {
            Press(keys);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                yield return null;
            }
        }

        private IEnumerator StandOnTheFloor()
        {
            flight.RequestSpawn(new Vector3(0f, 0.504f, 0f));
            yield return Hold(0.5f);
            Assert.That(flight.IsGrounded, Is.True);
            AssertPlaying(FlightClipSelector.Stand);
        }

        /// <summary>Speed over the floor of whichever boot is planted, after animation.</summary>
        [DefaultExecutionOrder(2000)]
        private sealed class BootProbe : MonoBehaviour
        {
            private Transform left, right, planted;
            private Vector3 last;
            private float travel, time;

            public float MeanSlide => travel / time;

            private void Start()
            {
                foreach (Transform bone in GetComponentsInChildren<Transform>())
                {
                    left = bone.name == "Foot_L" ? bone : left;
                    right = bone.name == "Foot_R" ? bone : right;
                }
            }

            private void LateUpdate()
            {
                Transform lower = left.position.y < right.position.y ? left : right;
                if (lower == planted)
                {
                    Vector3 moved = lower.position - last;
                    travel += new Vector2(moved.x, moved.z).magnitude;
                    time += Time.deltaTime;
                }

                planted = lower;
                last = lower.position;
            }
        }

        /// <summary>Right click: locks, and defends while locked.</summary>
        private IEnumerator PressLock() => Click(MouseButton.Right);

        private IEnumerator Click(MouseButton button = MouseButton.Left)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(button));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
        }

        private IEnumerator WaitForClip(string clip, float limit)
        {
            for (float t = 0f; flightAnimator.Clip != clip && t < limit; t += Time.deltaTime)
            {
                yield return null;
            }

            Assert.That(flightAnimator.Clip, Is.EqualTo(clip));
        }

        /// <summary>The Animator itself must be in the state, not only the component's choice.</summary>
        private void AssertPlaying(string clip)
        {
            Assert.That(flightAnimator.Clip, Is.EqualTo(clip));
            AnimatorStateInfo state = animator.IsInTransition(0)
                ? animator.GetNextAnimatorStateInfo(0)
                : animator.GetCurrentAnimatorStateInfo(0);
            Assert.That(state.IsName(clip), Is.True, "Animator is not in " + clip);
            Assert.That(wingBlur.activeSelf, Is.EqualTo(clip == FlightClipSelector.Boost), "WingBlur");
        }

        private void AssertFacing(float yaw)
        {
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(visual.eulerAngles.y, yaw)), Is.LessThan(2f));
        }

        private static void Capture(string name)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return;
            }

            string folder = Path.Combine(Application.dataPath, "../Artifacts/BootstrapFlight");
            Directory.CreateDirectory(folder);
            Camera view = Camera.main;
            var target = new RenderTexture(960, 540, 24);
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(960, 540, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
            view.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(picture);
            target.Release();
            Object.DestroyImmediate(target);
        }
    }
}
