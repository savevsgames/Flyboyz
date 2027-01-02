#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Flyboyz.Core;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    public sealed class OpeningSceneTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator ArrivalThenInteractAtScanGate()
        {
            const string path = "Assets/Flyboyz/Scenes/Opening.unity";
            if (!File.Exists(path)) Assert.Ignore("Run Flyboyz/Make opening scene before this integration test.");
            string slot = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N") + ".sav");
            var background = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard = null;
            Mouse mouse = null;
            string previous = OpeningDirector.TestSavePath;
            try
            {
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                // Load the scene's input configuration before registering test devices.
                OpeningDirector.TestSavePath = slot;
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                keyboard = InputSystem.AddDevice<Keyboard>();
                mouse = InputSystem.AddDevice<Mouse>();
                yield return null;
                var owner = Object.FindAnyObjectByType<OpeningDirector>();
                var pilot = GameObject.Find("/PlayerRoot").GetComponent<FlightController>();
                Assert.That(owner, Is.SameAs(pilot.GetComponent<OpeningDirector>()));
                Assert.That(pilot.GetComponent<SparringDefense>().PressureEnabled, Is.True);
                Assert.That(owner.Mission.Step, Is.EqualTo(OpeningStep.Arrival));
                Assert.That(Vector3.Distance(pilot.transform.position, new Vector3(-205, 22, -40)), Is.LessThan(0.2f));
                Assert.That(Camera.main, Is.Not.Null);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
                yield return Press(keyboard, Key.Backspace);

                // Use the real pilot and trigger volumes. This skips the long surface flight.
                yield return Reach(pilot, "anchor.shiter.arrival");
                Assert.That(owner.Mission.Step, Is.EqualTo(OpeningStep.Clearance));
                yield return Press(keyboard, Key.Backspace);
                yield return Reach(pilot, "anchor.shiter.scan");
                Assert.That(owner.Mission.Step, Is.EqualTo(OpeningStep.Clearance), "the scanner requires an edge");
                yield return Press(keyboard, Key.E);
                Assert.That(owner.Mission.Step, Is.EqualTo(OpeningStep.Training));
            }
            finally
            {
                OpeningDirector.TestSavePath = previous;
                if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
                if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
                File.Delete(slot);
                File.Delete(slot + ".bak");
            }
        }

        private static IEnumerator Press(Keyboard keyboard, Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private static IEnumerator Reach(FlightController pilot, string id)
        {
            Vector3 position = GameObject.Find(id).transform.position;
            pilot.RequestSpawn(position);
            for (int i = 0; i < 120 && Vector3.Distance(position, pilot.transform.position) > .1f; i++)
                yield return null;
            yield return null;
            Assert.That(Vector3.Distance(position, pilot.transform.position), Is.LessThan(.2f), id);
        }
    }
}
#endif
