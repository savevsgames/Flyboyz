using System.Collections;
using Flyboyz.Presentation.Training;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine.SceneManagement;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>The outhouse and training room, with the real scene file.</summary>
    public sealed class TrainingSceneTests
    {
#if UNITY_EDITOR
        [UnityTest, Timeout(60000)]
        public IEnumerator PartnersWaitAtTheirSpotsAndReachingTheRoomMovesTheStart()
        {
            // Loaded by path, because it is not in the build list.
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Flyboyz/Scenes/Training.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var room = Object.FindAnyObjectByType<TrainingRoom>();
            var flight = GameObject.Find("/PlayerRoot").GetComponent<FlightController>();
            Transform place = GameObject.Find("/GeneratedBlockout").transform;
            Transform start = place.Find("anchor.shiter.player_start");
            Transform entry = place.Find("anchor.shiter.training_entry");
            Assert.That(Vector3.Distance(flight.transform.position, start.position), Is.LessThan(0.1f));
            Assert.That(room.Entered, Is.False);

            Assert.That(flight.GetComponent<SparringDefense>(), Is.Not.Null, "partners would not fight back");
            Assert.That(room.Partners.Length, Is.EqualTo(3));
            for (int i = 0; i < 3; i++)
            {
                Transform spot = place.Find("anchor.shiter.training_enemy_0" + (i + 1));
                PracticeEnemy partner = room.Partners[i];
                Assert.That(Vector3.Distance(partner.transform.position, spot.position), Is.LessThan(0.01f));
                Assert.That(partner.Health, Is.EqualTo(4));
                Assert.That(partner.GetComponent<Targetable>().isActiveAndEnabled, Is.True);
            }

            flight.RequestSpawn(entry.position + entry.forward);
            yield return new WaitForSeconds(0.2f);
            Assert.That(room.Entered, Is.True);

            // The ring needs the size of the real room, which the sparring tests set by hand.
            float moved = 0f;
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                yield return null;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 spot = place.Find("anchor.shiter.training_enemy_0" + (i + 1)).position;
                    moved = Mathf.Max(moved, Vector3.Distance(room.Partners[i].transform.position, spot));
                }
            }

            Assert.That(moved, Is.GreaterThan(2f), "the partners stood still");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator PracticeChangesRoundsAndLendsEveryWeapon()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Flyboyz/Scenes/Training.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var menu = Object.FindAnyObjectByType<PracticeMenu>();
            var kit = menu.GetComponent<PilotWeaponry>();
            foreach (Flyboyz.Core.Weapon weapon in System.Enum.GetValues(typeof(Flyboyz.Core.Weapon)))
                Assert.That(kit.Select(weapon), Is.True);
            foreach (int choice in new[] { 1, 2, 3, 4, 0 })
            {
                menu.StartRound(choice);
                yield return new WaitForFixedUpdate();
                yield return null;
                Assert.That(Object.FindObjectsByType<Targetable>(FindObjectsInactive.Exclude).Length,
                    Is.EqualTo(new[] { 3, 12, 6, 3, 1 }[choice]));
                Assert.That(menu.GetComponent<SquadSupport>().enabled, Is.EqualTo(choice == 3));
                Assert.That(menu.CurtainRound, Is.EqualTo(choice == 2));
                if (choice == 2)
                {
                    Assert.That(Vector3.Distance(menu.transform.position,new Vector3(0,-14,318)),Is.LessThan(.25f));
                    foreach (var moth in Object.FindObjectsByType<Targetable>(FindObjectsInactive.Exclude))
                        Assert.That(moth.transform.position.z, Is.EqualTo(314).Within(.01f));
                }
            }
        }

        /// <summary>The flight and camera tests need a world without colliders.</summary>
        [UnityTearDown]
        public IEnumerator LeaveTraining()
        {
            Scene training = SceneManager.GetSceneByName("Training");
            if (training.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("TrainingSceneTests"));
                yield return SceneManager.UnloadSceneAsync(training);
            }
        }
#endif
    }
}
