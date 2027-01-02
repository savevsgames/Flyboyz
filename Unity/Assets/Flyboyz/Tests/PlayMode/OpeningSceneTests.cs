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
                Assert.That(Vector3.Distance(pilot.transform.position, new Vector3(-410, 17, -126)), Is.LessThan(0.2f));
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

        [UnityTest, Timeout(60000)]
        public IEnumerator DrillThenEntranceWithoutRetry()
        {
            const string path = "Assets/Flyboyz/Scenes/Opening.unity";
            if (!File.Exists(path)) Assert.Ignore("Generate Opening.unity first.");
            string slot = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N") + ".sav");
            string previous = OpeningDirector.TestSavePath;
            float oldScale = Time.timeScale;
            try
            {
                var ledger = new CampaignProgress();
                Assert.That(ledger.Advance((int)OpeningStep.Training, RescueCheckpoint.BeforeSeal), Is.True);
                ledger.MarkOnce(OpeningMission.Briefing);
                ProgressFile.Save(slot, ledger);
                OpeningDirector.TestSavePath = slot;
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                var owner = Object.FindAnyObjectByType<OpeningDirector>();
                // Drive only the two fight entry points. Skip traversal, retain the same
                // mission, pilot, fight component, KO callbacks and wave transitions.
                owner.enabled = false;
                Time.timeScale = 1;
                var pilot = owner.GetComponent<FlightController>();
                var fight = owner.GetComponent<BanditoEncounter>();
                var mission = owner.Mission;
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic;
                var centre = new Vector3(6, -78, 53);
                pilot.RequestSpawn(centre);
                yield return new WaitForFixedUpdate();
                typeof(OpeningDirector).GetMethod("Drill", flags).Invoke(owner, new object[] { centre });
                yield return null;
                var objective = typeof(OpeningDirector).GetMethod("Objective", flags);
                Assert.That(objective.Invoke(owner, null), Is.EqualTo("Fly into the training ring"));
                var awareness = GameObject.Find("Mosquito Bandito 1-1").GetComponent<PracticeEnemy>().Awareness;
                awareness.Reset();
                awareness.Step(DetectionCue.Sight, .01);
                var drill = typeof(OpeningDirector).GetMethod("Drill", flags);
                drill.Invoke(owner, new object[] { centre });
                Assert.That(objective.Invoke(owner, null), Is.EqualTo("Fly into the training ring"));
                awareness.Step(DetectionCue.Sight, 1);
                drill.Invoke(owner, new object[] { centre });
                awareness.Reset();
                drill.Invoke(owner, new object[] { centre });
                Assert.That((string)objective.Invoke(owner, null), Does.Contain("Wave 1"));
                var receive = typeof(Targetable).GetMethod("Receive", flags);
                void Defeat(string id)
                {
                    var target = GameObject.Find("Mosquito Bandito " + id).GetComponent<Targetable>();
                    var hit = new object[] { StrikeKind.Kick, centre, StrikeZone.None, StrikeWeight.Light };
                    receive.Invoke(target, hit);
                    receive.Invoke(target, hit);
                }
                Defeat("1-1");
                yield return null;
                Defeat("2-1");
                Defeat("2-2");
                yield return null;
                Assert.That(fight.Wave, Is.Zero, "drill must release the encounter");
                Assert.That(mission.Complete(OpeningMission.Training, RescueMission.Dad), Is.True);
                Assert.That(mission.Complete(OpeningMission.Ceremony, RescueMission.Dad), Is.True);
                Assert.That(mission.Passage.Seal(RescueMission.Dad, RescueMission.KidPod), Is.True);
                Assert.That(mission.Passage.Rescue(RescueMission.KidPod), Is.True);
                Assert.That(mission.Passage.Cross(RescueMission.Kid, true), Is.True);
                Assert.That(mission.Passage.UseFarFork(RescueMission.Kid), Is.True);
                Assert.That(RescuePassage.Occupancy(mission.Passage, 31), Is.True);
                // Move directly without RequestSpawn or a reset between the encounters.
                owner.GetComponent<CharacterController>().enabled = false;
                pilot.transform.position = new Vector3(-137, -14, 14);
                owner.GetComponent<CharacterController>().enabled = true;
                typeof(OpeningDirector).GetMethod("Stage", flags).Invoke(owner,
                    new object[] { RescueCheckpoint.Regrouped, false });
                var encounter = typeof(OpeningDirector).GetMethod("EntranceFight", flags);
                var session = (MissionSession)typeof(OpeningDirector).GetField("run", flags).GetValue(owner);
                session.Dialogue.Skip();
                encounter.Invoke(owner,null);
                yield return new WaitForFixedUpdate();
                yield return null;
                encounter.Invoke(owner,null);
                Assert.That(fight.Wave, Is.EqualTo(1));
                Assert.That(fight.Remaining, Is.EqualTo(6));
                yield return null;
                var stray = GameObject.Find("Fruit Fly 6").GetComponent<PracticeEnemy>();
                var health = stray.Health;
                stray.transform.position = Vector3.up * 500;
                var recover = typeof(BanditoEncounter).GetMethod("Recover", flags);
                recover.Invoke(fight, new object[] { 1f });
                Assert.That(stray.transform.position.y, Is.EqualTo(500));
                recover.Invoke(fight, new object[] { 1.1f });
                Assert.That(stray.transform.position.y, Is.LessThan(0));
                Assert.That(stray.Health, Is.EqualTo(health));
                Assert.That(fight.Remaining, Is.EqualTo(6));
                stray.gameObject.SetActive(false);
                recover.Invoke(fight, new object[] { 1f });
                recover.Invoke(fight, new object[] { 1f });
                Assert.That(fight.Remaining, Is.EqualTo(5), "lost slot counted exactly once");
                var permission = pilot.GetComponent<SquadFollow>().Permission;
                var near = new System.Numerics.Vector3(-105,-14,0);
                var far = new System.Numerics.Vector3(-101,-14,0);
                Assert.That(permission(SquadFormation.Actor(2), near, far), Is.False, "dry entrance holds catch-up");
                var shots = owner.GetComponent<OpeningShots>();
                var set = (Transform)typeof(OpeningDirector).GetField("cutaway", flags).GetValue(owner);
                float lens = Camera.main.fieldOfView;
                shots.BeginEnding(set);
                Assert.That(shots.Ending, Is.True);
                typeof(OpeningShots).GetField("clock", flags).SetValue(shots, 3f);
                typeof(OpeningShots).GetMethod("FrameEnding", flags).Invoke(shots, null);
                Transform portrait = GameObject.Find("Title flight").transform;
                Assert.That(portrait.childCount, Is.EqualTo(5));
                foreach (Transform actor in portrait)
                {
                    var uv = Camera.main.WorldToViewportPoint(actor.position);
                    Assert.That(uv.z, Is.Positive);
                    Assert.That(uv.x, Is.InRange(.05f,.95f));
                    Assert.That(uv.y, Is.InRange(.1f,.75f));
                }
                typeof(OpeningShots).GetField("clock", flags).SetValue(shots, 9f);
                typeof(OpeningShots).GetMethod("FrameEnding", flags).Invoke(shots, null);
                Assert.That(set.gameObject.activeSelf, Is.True);
                Assert.That(Camera.main.fieldOfView, Is.EqualTo(51f).Within(.01f));
                Assert.That(shots.AdvanceEnding(true), Is.True);
                Assert.That(set.gameObject.activeSelf, Is.False);
                Assert.That(Camera.main.fieldOfView, Is.EqualTo(lens).Within(.01f));
            }
            finally
            {
                Time.timeScale = oldScale;
                OpeningDirector.TestSavePath = previous;
                File.Delete(slot);
                File.Delete(slot + ".bak");
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TheKidWakesInPodFiveThenThePlayerTakesOver()
        {
            const string path = "Assets/Flyboyz/Scenes/Opening.unity";
            if (!File.Exists(path)) Assert.Ignore("Generate Opening.unity first.");
            string slot = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N") + ".sav");
            string previous = OpeningDirector.TestSavePath;
            float oldScale = Time.timeScale;
            try
            {
                var ledger = new CampaignProgress();
                Assert.That(ledger.Advance((int)OpeningStep.Sealed, RescueCheckpoint.Protected), Is.True);
                ProgressFile.Save(slot, ledger);
                OpeningDirector.TestSavePath = slot;
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
                yield return new WaitForSecondsRealtime(.5f);
                var owner = Object.FindAnyObjectByType<OpeningDirector>();
                var shots = owner.GetComponent<OpeningShots>();
                var face = new Vector3(12.5f, -117, -60);
                Assert.That(shots.Waking, Is.False);
                Assert.That(owner.GetComponent<RescueLevel>().Rescue(RescueMission.KidPod), Is.True);
                yield return new WaitForSecondsRealtime(.3f);
                Assert.That(shots.Waking, Is.True);
                var view = Camera.main.transform;
                Assert.That(Vector3.Distance(view.position, face + Vector3.forward * 5), Is.LessThan(.01f));
                Assert.That(Vector3.Angle(view.forward, Vector3.back), Is.LessThan(.1f));
                Assert.That(Physics.Linecast(view.position, face, 1 << 6), Is.False, "a wall hides him");

                var run = (MissionSession)typeof(OpeningDirector).GetField("run",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(owner);
                run.Dialogue.Advance();
                yield return new WaitForSecondsRealtime(.3f);
                Assert.That(shots.Waking, Is.False);
                Assert.That(Vector3.Distance(view.position, owner.transform.position), Is.LessThan(12));
            }
            finally
            {
                Time.timeScale = oldScale;
                OpeningDirector.TestSavePath = previous;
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
