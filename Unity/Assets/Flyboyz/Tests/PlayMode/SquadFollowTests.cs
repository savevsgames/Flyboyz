using System.Collections;
using Flyboyz.Core;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    public sealed class SquadFollowTests
    {
        [UnityTest, Timeout(30000)]
        public IEnumerator VeteransLiftFromTheirSoles()
        {
            var group = new GameObject("Grounded squad");
            try
            {
                const float floorY = 500;
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.transform.SetParent(group.transform);
                floor.layer = 6;
                floor.transform.position = Vector3.up * (floorY - .5f);
                floor.transform.localScale = new Vector3(30, 1, 30);
                var leader = new GameObject("Pilot").transform;
                leader.SetParent(group.transform);
                leader.position = Vector3.up * (floorY + .762f);
                var squad = leader.gameObject.AddComponent<SquadFollow>();
                var roots = new Transform[4];
                for (int i = 0; i < roots.Length; i++)
                {
                    roots[i] = new GameObject(SquadFormation.Actor(i)).transform;
                    roots[i].SetParent(group.transform);
                    var slot = SquadFormation.Slot(i, default, System.Numerics.Vector3.UnitZ, false);
                    float sole = i == 3 ? .705f : .762f;
                    roots[i].position = new Vector3(slot.X, floorY + sole, slot.Z);
                }
                Physics.SyncTransforms();
                squad.Configure(roots);
                leader.position += Vector3.up * 3;
                yield return new WaitForFixedUpdate();
                foreach (var root in roots) Assert.That(root.position.y, Is.GreaterThan(floorY + .8f));
                for (int i = 0; i < 18; i++) yield return new WaitForFixedUpdate();
                foreach (var root in roots)
                    Assert.That(root.position.y, Is.EqualTo(leader.position.y).Within(SquadFormation.Arrival));
            }
            finally { Object.DestroyImmediate(group); }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator FourVeteransRespectGateAndRegroup()
        {
            var group = new GameObject("Squad test");
            try
            {
                var leader = new GameObject("Pilot").transform;
                leader.SetParent(group.transform);
                leader.position = Vector3.up * 500;
                var squad = leader.gameObject.AddComponent<SquadFollow>();
                var roots = new Transform[4];
                for (int i = 0; i < roots.Length; i++)
                {
                    roots[i] = new GameObject(SquadFormation.Actor(i)).transform;
                    roots[i].SetParent(group.transform);
                    var slot = SquadFormation.Slot(i, default, System.Numerics.Vector3.UnitZ, false);
                    roots[i].position = leader.position + new Vector3(slot.X, slot.Y, slot.Z);
                }
                squad.Configure(roots);
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.SetParent(group.transform);
                wall.transform.position = leader.position;
                wall.transform.localScale = new Vector3(50, 50, .1f);
                wall.layer = 6;
                Physics.SyncTransforms();
                leader.position += Vector3.forward * 10;
                for (int i = 0; i < 60; i++) yield return new WaitForFixedUpdate();
                foreach (var root in roots) Assert.That(root.position.z, Is.LessThan(-.5f));
                squad.Permission = (_, from, to) => to.Z < 0;
                wall.SetActive(false);
                for (int i = 0; i < 40; i++) yield return new WaitForFixedUpdate();
                foreach (var root in roots) Assert.That(root.position.z, Is.LessThan(0));
                squad.Permission = null;
                squad.Follow(true);
                for (int i = 0; i < 150 && !squad.Regrouped; i++) yield return new WaitForFixedUpdate();
                Assert.That(squad.Regrouped, Is.True);
            }
            finally { Object.DestroyImmediate(group); }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator AVeteranLeftBehindAWallCatchesUp()
        {
            var group = new GameObject("Squad test");
            try
            {
                var leader = new GameObject("Pilot").transform;
                leader.SetParent(group.transform);
                leader.position = Vector3.up * 500;
                var squad = leader.gameObject.AddComponent<SquadFollow>();
                var roots = new Transform[4];
                for (int i = 0; i < roots.Length; i++)
                {
                    roots[i] = new GameObject(SquadFormation.Actor(i)).transform;
                    roots[i].SetParent(group.transform);
                    var slot = SquadFormation.Slot(i, default, System.Numerics.Vector3.UnitZ, false);
                    roots[i].position = leader.position + new Vector3(slot.X, slot.Y, slot.Z);
                }
                squad.Configure(roots);
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.SetParent(group.transform);
                wall.transform.position = leader.position;
                wall.transform.localScale = new Vector3(50, 50, .1f);
                wall.layer = 6;
                Physics.SyncTransforms();
                leader.position += Vector3.forward * 20;
                squad.Permission = (_, from, to) => to.Z < 0;
                for (int i = 0; i < 250; i++) yield return new WaitForFixedUpdate();
                foreach (var root in roots) Assert.That(root.position.z, Is.LessThan(0), "a mission gate still holds");
                squad.Permission = null;
                for (int i = 0; i < 200; i++) yield return new WaitForFixedUpdate();
                foreach (var root in roots)
                    Assert.That(Vector3.Distance(root.position, leader.position), Is.LessThan(8));
            }
            finally { Object.DestroyImmediate(group); }
        }
    }
}
