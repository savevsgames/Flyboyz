#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Flyboyz.Core;
using Flyboyz.Presentation.Flight;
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
            progress.MarkOnce(StoryTable.Title);
            var background = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            string previous = StoryPlayer.TestSavePath;
            Keyboard keyboard = null;
            Mouse mouse = null;
            float capture = Time.captureDeltaTime;
            try
            {
                ProgressFile.Save(slot, progress);
                StoryPlayer.TestSavePath = slot;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                keyboard = InputSystem.AddDevice<Keyboard>();
                mouse = InputSystem.AddDevice<Mouse>();
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(StoryPlayer.Menu,
                    new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                Assert.That(StoryPlayer.Active.Chapter, Is.EqualTo(StoryChapter.Safehouse));
                yield return Go(keyboard, Key.Enter, StoryPlayer.Folder + "StaffLesson.unity");
                StoryPlayer.Active.Ledger.MarkOnce("event.jackpot.staff");
                StoryPlayer.Active.Ledger.MarkOnce(StaffLesson.Complete);
                StoryPlayer.Active.Save();
                yield return Go(keyboard, Key.F10, StoryPlayer.Menu);
                yield return Go(keyboard, Key.Enter, StoryPlayer.Rail);
                yield return Go(keyboard, Key.F10, StoryPlayer.Menu);
                yield return Go(keyboard, Key.Enter, StoryPlayer.Rail);
                var spy = Object.FindAnyObjectByType<CurtainRailSpy>();
                Assert.That(spy, Is.Not.Null);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
                for (int fold = 1; fold <= 2; fold++)
                {
                    // Drive at the fixed simulation cadence during each crossing.
                    Time.captureDeltaTime = Time.fixedDeltaTime;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                    for (int i = 0; i < 60 && spy.transform.position.x < RailSpy.Perch(fold).X - 1; i++)
                        yield return null;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return null;
                    Time.captureDeltaTime = capture;
                    float until = Time.realtimeSinceStartup + 10;
                    while (spy.Heard < fold * 2 && Time.realtimeSinceStartup < until) yield return null;
                    Assert.That(spy.Heard, Is.EqualTo(fold * 2));
                }
                Assert.That(ProgressFile.Load(slot).HasSeen(StoryRoute.Leak), Is.True);
                yield return Go(keyboard, Key.Enter, StoryPlayer.Lab);
                yield return Go(keyboard, Key.Enter, StoryPlayer.Lab);
                Assert.That(ProgressFile.Load(slot).HasSeen("event.lab.breakout"), Is.True);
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
                Time.captureDeltaTime = capture;
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
                File.Delete(slot);
                File.Delete(slot + ".bak");
                File.Delete(Path.ChangeExtension(slot, ".stats"));
                File.Delete(Path.ChangeExtension(slot, ".stats") + ".bak");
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
