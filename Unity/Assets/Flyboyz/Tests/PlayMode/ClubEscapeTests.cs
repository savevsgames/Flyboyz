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
    public sealed class ClubEscapeTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator PebbleHitsSealAndRetryRestoresBurningLine()
        {
            const string path = "Assets/Flyboyz/Scenes/ClubEscape.unity";
            if (!File.Exists(path)) Assert.Ignore("Run Flyboyz/Make club escape scene first.");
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
                var club = Object.FindAnyObjectByType<ClubWorks>();
                var pilot = club.GetComponent<FlightController>();
                var mission = club.Mission;
                var west = GameObject.Find("Tank seal 0").GetComponent<Targetable>();
                var east = GameObject.Find("Tank seal 1").GetComponent<Targetable>();
                var tank = west.transform.parent.Find("tank.0");
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
                pilot.RequestSpawn(west.transform.position - 8 * Vector3.forward);
                yield return new WaitForFixedUpdate();
                yield return null;
                Assert.That(club.GetComponent<PilotWeaponry>().Selected, Is.EqualTo(Weapon.Pebble));
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                for (float t = 0; t < 1 && mission.Integrity(0) == 2; t += Time.deltaTime) yield return null;
                Assert.That(mission.Integrity(0), Is.EqualTo(1), "real click against the west seal");

                // Finish both seals without moving away from the first blast.
                var receive = typeof(Targetable).GetMethod("Receive",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                foreach (var target in new[] { west, east })
                    receive.Invoke(target, new object[] { StrikeKind.Punch, pilot.transform.position,
                        StrikeZone.None, StrikeWeight.Heavy });
                Assert.That(mission.Step, Is.EqualTo(ClubStep.Escape));
                for (float t = 0; t < 2 && !mission.Failed; t += Time.deltaTime) yield return null;
                Assert.That(mission.Step, Is.EqualTo(ClubStep.Caught));
                Assert.That(tank.gameObject.activeSelf, Is.False);
                var retry = mission.RetryPosition;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForFixedUpdate();
                Assert.That(mission.Step, Is.EqualTo(ClubStep.Escape));
                Assert.That(mission.Time, Is.LessThan(1));
                Assert.That(tank.gameObject.activeSelf, Is.True);
                Assert.That(west.gameObject.activeSelf || east.gameObject.activeSelf, Is.False);
                Assert.That(Vector3.Distance(pilot.transform.position, new Vector3(retry.X, retry.Y, retry.Z)),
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
