using System.Collections;
using Flyboyz.Core;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest, Timeout(30000)]
        public IEnumerator RescueRestoresWithoutReplayingTheSeal()
        {
            string key = "Flyboyz.test." + System.Guid.NewGuid().ToString("N");
            var lab = new GameObject("Test lab");
            creatures.Add(lab);
            Transform Mark(string id, float x)
            {
                var t = new GameObject(id).transform;
                t.SetParent(lab.transform);
                t.position = Spawn + new Vector3(x, 500, 0);
                return t;
            }
            try
            {
                var team = new Transform[4];
                for (int i = 0; i < 4; i++)
                {
                    team[i] = Mark("Veteran" + i, -30 - i * 3);
                    Mark("anchor.shiter.pod_0" + (i + 1), -30 - i * 3);
                    Mark("socket.hold." + (i + 1), -5 - i * 3);
                }
                var pod = Mark(RescueMission.KidPod, -20);
                var staging = Mark("socket.staging", -2);
                Mark("socket.crossing", 0);
                var fork = Mark("socket.far_fork", 4);
                Mark("socket.reunion", 10);
                foreach (string side in new[] { "upper", "lower", "north", "south" }) Mark("leaf." + side, 0);
                var level = lab.AddComponent<RescueLevel>();
                level.Bind(lab.transform, flight, team, key);
                Assert.That(level.Seal(RescueMission.Dad, RescueMission.KidPod), Is.True);
                yield return new WaitForFixedUpdate();
                Assert.That(flight.transform.position, Is.EqualTo(pod.position));
                Object.DestroyImmediate(level);
                level = lab.AddComponent<RescueLevel>();
                level.Bind(lab.transform, flight, team, key);
                yield return new WaitForFixedUpdate();
                Assert.That(level.Mission.Checkpoint, Is.EqualTo(RescueCheckpoint.Protected));
                Assert.That(level.Seal(RescueMission.Dad, RescueMission.KidPod), Is.False);
                Assert.That(level.Rescue(RescueMission.KidPod), Is.True);
                yield return new WaitForFixedUpdate();
                Assert.That(flight.transform.position, Is.EqualTo(staging.position));
                flight.RequestSpawn(fork.position);
                yield return new WaitForFixedUpdate();
                Assert.That(level.UseFork(), Is.False, "teleport must not count as crossing");
                level.Retry();
                yield return new WaitForFixedUpdate();
                Assert.That(flight.transform.position, Is.EqualTo(staging.position));
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator BlockedVeteransCannotHoldUpTheLift()
        {
            var lab = new GameObject("Test lab");
            creatures.Add(lab);
            Transform Mark(string id, float x)
            {
                var t = new GameObject(id).transform;
                t.SetParent(lab.transform);
                t.position = Spawn + new Vector3(x, 500, 0);
                return t;
            }
            var team = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                team[i] = Mark("Veteran" + i, -30 - i * 3);
                Mark("anchor.shiter.pod_0" + (i + 1), -30 - i * 3);
                Mark("socket.hold." + (i + 1), -5 - i * 3);
            }
            Mark(RescueMission.KidPod, -20);
            Mark("socket.staging", -2);
            Mark("socket.crossing", 0);
            Mark("socket.far_fork", 4);
            var lift = Mark("socket.reunion", 20);
            foreach (string side in new[] { "upper", "lower", "north", "south" }) Mark("leaf." + side, 0);
            var level = lab.AddComponent<RescueLevel>();
            level.ExtraClearance = (actor, from, to) => false;
            level.Bind(lab.transform, flight, team, null, new RescueMission(RescueCheckpoint.Released));
            level.RestorePlacement();
            yield return new WaitForFixedUpdate();
            flight.RequestSpawn(lift.position);
            yield return Hold(1);
            Assert.That(level.Mission.Checkpoint, Is.EqualTo(RescueCheckpoint.Released), "no time to gather");
            yield return Hold(RescuePassage.GatherSeconds);
            Assert.That(level.Mission.Checkpoint, Is.EqualTo(RescueCheckpoint.Regrouped));
        }
    }
}
