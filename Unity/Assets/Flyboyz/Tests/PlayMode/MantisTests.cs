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
    public sealed class MantisTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator EarlyClickIsCounteredAndRetryRestoresTheLookout()
        {
            const string path = "Assets/Flyboyz/Scenes/Mantis.unity";
            if (!File.Exists(path)) Assert.Ignore("Run Flyboyz/Make Mantis scene first.");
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
                var encounter = Object.FindAnyObjectByType<MantisEncounter>();
                var pilot = encounter.GetComponent<FlightController>();
                var boss = GameObject.Find("Evil Mantis").GetComponent<Targetable>();
                var fight = encounter.Fight;
                Vector3 entry = pilot.transform.position;
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
                pilot.RequestSpawn(boss.transform.position - Vector3.right * 1.7f);
                yield return new WaitForFixedUpdate();
                yield return null;
                Assert.That(fight.Beat, Is.EqualTo(MantisBeat.Windup));
                bool struck = false;
                boss.Hit += _ => struck = true;
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                for (float t = 0; t < .8f && !struck; t += Time.deltaTime) yield return null;
                Assert.That(struck, Is.True, "an early left click should connect");
                Assert.That(fight.Lives, Is.EqualTo(MantisDuel.Chances - 1));
                Assert.That(fight.Beat, Is.EqualTo(MantisBeat.Counter));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForFixedUpdate();
                Assert.That(fight.Lives, Is.EqualTo(MantisDuel.Chances));
                Assert.That(fight.Beat, Is.EqualTo(MantisBeat.Waiting));
                Assert.That(Vector3.Distance(entry, pilot.transform.position), Is.LessThan(.2f));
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
