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
    public sealed class StorySceneTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator ContinueFromSurfaceAndReturnToStoryMenu()
        {
            if (!File.Exists(StoryPlayer.Menu)) Assert.Ignore("Run Flyboyz/Make story scenes first.");
            string slot = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N") + ".sav");
            var progress = new CampaignProgress();
            progress.Advance(5, RescueCheckpoint.Regrouped);
            progress.MarkOnce(MissionSession.Ambush);
            progress.MarkOnce(MissionSession.Surface);
            var background = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            string previous = StoryPlayer.TestSavePath;
            Keyboard keyboard = null;
            try
            {
                ProgressFile.Save(slot, progress);
                StoryPlayer.TestSavePath = slot;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                keyboard = InputSystem.AddDevice<Keyboard>();
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(StoryPlayer.Menu,
                    new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                Assert.That(StoryPlayer.Active.Chapter, Is.EqualTo(StoryChapter.Safehouse));
                yield return Go(keyboard, Key.Enter, StoryPlayer.Safehouse);
                yield return Go(keyboard, Key.Enter, StoryPlayer.Lab);
                yield return Go(keyboard, Key.Enter, StoryPlayer.Folder + "Attic.unity");
                Assert.That(Object.FindAnyObjectByType<AtticDirector>(), Is.Not.Null);
                Assert.That(new WeaponKit(StoryPlayer.Active.Ledger).Learned(Weapon.Staff), Is.True);
                yield return Go(keyboard, Key.F10, StoryPlayer.Menu);
                Assert.That(new StoryRoute(ProgressFile.Load(slot)).Frontier, Is.EqualTo(StoryChapter.Attic));
                Assert.That(Object.FindObjectsByType<StoryPlayer>(FindObjectsInactive.Exclude).Length, Is.EqualTo(1));
            }
            finally
            {
                if (StoryPlayer.Active) Object.DestroyImmediate(StoryPlayer.Active.gameObject);
                StoryPlayer.TestSavePath = previous;
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
                File.Delete(slot);
                File.Delete(slot + ".bak");
            }
        }

        private static IEnumerator Go(Keyboard keyboard, Key key, string path)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            float until = Time.realtimeSinceStartup + 10;
            while (SceneManager.GetActiveScene().path != path && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(path));
            yield return null;
            yield return null;
        }
    }
}
#endif
