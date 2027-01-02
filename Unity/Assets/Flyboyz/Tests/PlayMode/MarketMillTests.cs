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
    public sealed class MarketMillTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator SwitchRaisesAlarmAndRetryReturnsToEntry()
        {
            const string path = "Assets/Flyboyz/Scenes/MarketMill.unity";
            if (!File.Exists(path)) Assert.Ignore("Run Flyboyz/Make market mill scene first.");
            var background = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                var mill = Object.FindAnyObjectByType<MarketMill>();
                var pilot = mill.GetComponent<FlightController>();
                Assert.That(mill.GetComponent<SparringDefense>().DetectionEnabled, Is.True);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
                var guard = GameObject.Find("Mill guard").GetComponent<PracticeEnemy>();
                var yard = GameObject.Find("Yard guard").GetComponent<PracticeEnemy>();
                foreach (var thief in new[] { guard, yard })
                {
                    Assert.That(thief.transform.Find("Eyes"), Is.Not.Null);
                    Assert.That(thief.transform.Find("Wing"), Is.Not.Null);
                }
                Assert.That(guard.ReelWeight, Is.EqualTo(ReelWeight.Weak));
                Assert.That(yard.ReelWeight, Is.EqualTo(ReelWeight.Heavy));
                pilot.RequestSpawn(guard.transform.position - 8 * Vector3.forward);
                yield return new WaitForFixedUpdate();
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit4));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                for (float t = 0; t < 1 && !guard.IsSnared; t += Time.deltaTime) yield return null;
                Assert.That(guard.IsSnared, Is.True, "slot 4 fires on the first guard");
                pilot.RequestSpawn(GameObject.Find("socket.divert").transform.position);
                yield return new WaitForFixedUpdate();
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit4, Key.E));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Assert.That(mill.GetComponent<PilotWeaponry>().Selected, Is.EqualTo(Weapon.Reel));
                Assert.That(mill.Mission.Step, Is.EqualTo(MillStep.Hold));
                for (float t = 0; t < 2 && !guard.Awareness.Alert; t += Time.deltaTime) yield return null;
                Assert.That(guard.Awareness.Alert, Is.True);
                Assert.That(mill.Mission.Diverted, Is.GreaterThan(0));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForFixedUpdate();
                Assert.That(mill.Mission.Step, Is.EqualTo(MillStep.Divert));
                Assert.That(mill.Mission.Diverted, Is.Zero);
                Assert.That(Vector3.Distance(pilot.transform.position, GameObject.Find("socket.flight.0").transform.position),
                    Is.LessThan(.2f));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            }
        }
    }
}
#endif
