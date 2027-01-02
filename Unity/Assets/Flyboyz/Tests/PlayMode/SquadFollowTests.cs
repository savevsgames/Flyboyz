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
    }
}
