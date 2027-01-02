#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Flyboyz.Core;
using Flyboyz.Presentation.Flight;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    public sealed class ClubFinaleTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator CallOpensTheSlitAndBothHandoffsStayInOneScene()
        {
            const string path = "Assets/Flyboyz/Scenes/ClubFinale.unity";
            if (!File.Exists(path)) Assert.Ignore("Run Flyboyz/Make club finale first.");
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var finale = Object.FindAnyObjectByType<ClubFinale>();
            var pilot = finale.GetComponent<FlightController>();
            var gate = finale.Approach;
            Assert.That(gate.Step, Is.EqualTo(ApproachStep.Curtain));
            Assert.That(finale.GetComponent<ClubWorks>(), Is.Null);
            Assert.That(GameObject.Find("Smitty"), Is.Not.Null);
            Assert.That(GameObject.Find("Stiltz"), Is.Not.Null);
            Assert.That(GameObject.Find("Moth Assassin 2"), Is.Null);
            var recruit = GameObject.Find("Recruit 2").GetComponent<Targetable>();
            Assert.That(finale.GetComponent<SquadSupport>().Fight(Veteran.Second,recruit), Is.True);
            for (float t=0; t<3 && gate.Step == ApproachStep.Curtain; t+=Time.deltaTime)
                yield return null;
            Assert.That(gate.Step, Is.EqualTo(ApproachStep.Gap));
            // Inject a long flight segment. The real adapter must retire the group,
            // configure the existing mission and restart the pilot at its entry.
            gate.Move(gate.Handoff);
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return null;
            var works = finale.GetComponent<ClubWorks>();
            var run = works.Mission;
            Assert.That(run.Step, Is.EqualTo(ClubStep.Tanks));
            Assert.That(finale.GetComponent<SquadSupport>().enabled, Is.False);
            Assert.That(GameObject.Find("Recruit 2"), Is.Null);
            Assert.That(finale.GetComponent<PilotWeaponry>().Selected, Is.EqualTo(Weapon.Pebble));

            // Exercise the live seal listeners so that the escape has real visual bursts.
            var hit = typeof(Targetable).GetMethod("Receive",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            for (int i=0; i<2; i++)
                hit.Invoke(GameObject.Find("Tank seal " + i).GetComponent<Targetable>(), new object[]
                    { StrikeKind.Punch, pilot.transform.position, StrikeZone.None, StrikeWeight.Heavy });
            run.Tick(1, run.Vent, run.Vent, default, false);
            run.Tick(1, run.Exit, run.Exit, default, false);
            Assert.That(run.Step, Is.EqualTo(ClubStep.Lookout));
            run.Tick(4, run.Lookout, run.Lookout, default, false);
            var at = new Vector3(run.Lookout.X, run.Lookout.Y, run.Lookout.Z);
            var fire = new Vector3(run.Fire.X, run.Fire.Y, run.Fire.Z);
            var view = Camera.main.transform;
            view.SetPositionAndRotation(at, Quaternion.LookRotation(fire - at));
            pilot.GetComponent<CharacterController>().enabled = false;
            pilot.transform.position = at;
            pilot.GetComponent<CharacterController>().enabled = true;
            works.Read(null);
            Assert.That(run.Step, Is.EqualTo(ClubStep.Complete));
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return null;
            var duel = finale.GetComponent<MantisEncounter>();
            Assert.That(duel.Fight.Entry, Is.EqualTo(run.Lookout));
            Assert.That(duel.Fight.Phase, Is.EqualTo(MantisPhase.Patience));
            Assert.That(finale.GetComponent<PilotWeaponry>().enabled, Is.False);
            Assert.That(finale.gameObject.scene.path, Is.EqualTo(path));
        }
    }
}
#endif
