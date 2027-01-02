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
    public sealed class MountainLiftTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator ReelAttachesFromTheApproachAndRetryClearsTheLift()
        {
            const string path = "Assets/Flyboyz/Scenes/MountainLift.unity";
            if (!File.Exists(path)) Assert.Ignore("Run Flyboyz/Make mountain lift scene first.");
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
                var lift = Object.FindAnyObjectByType<MountainLift>();
                var pilot = lift.GetComponent<FlightController>();
                Assert.That(lift.GetComponent<PilotWeaponry>().Selected, Is.EqualTo(Weapon.Reel));
                Assert.That(lift.Mission.Feet.Length, Is.EqualTo(6));
                for (int team = 0; team < 2; ++team)
                {
                    var group = GameObject.Find("Flask team " + team).transform;
                    Assert.That(group.Find("Flask"), Is.Not.Null);
                    for (int i = 0; i < 4; ++i)
                        Assert.That(group.Find("Carrier " + i + "/Wing"), Is.Not.Null);
                }
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
                pilot.RequestSpawn(new Vector3(46,8,34));
                yield return new WaitForFixedUpdate();
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                for (float t = 0; t < 2 && !lift.Attached; t += Time.deltaTime) yield return null;
                Assert.That(lift.Attached, Is.True, "reel finds the front latch from the south orbit stud");
                Assert.That(lift.GetComponent<FlyPaperLine>().Passive, Is.True);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForFixedUpdate();
                yield return null;
                Assert.That(lift.Mission.Stage, Is.EqualTo(LiftStage.Orbit));
                Assert.That(lift.Mission.LapsLeft, Is.EqualTo(LegWrap.Laps));
                Assert.That(lift.Attached, Is.False);
                Assert.That(Vector3.Distance(pilot.transform.position, GameObject.Find("socket.approach").transform.position),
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
