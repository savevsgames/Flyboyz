using System.Collections;
using System.Reflection;
using Flyboyz.Core;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest, Timeout(30000)]
        public IEnumerator JackpotUnlocksStaffAndSweepHitsBothSides()
        {
            Vector3 at = Spawn + Vector3.up * 500;
            flight.RequestSpawn(at);
            yield return new WaitForFixedUpdate();
            yield return null;
            var gear = flight.gameObject.AddComponent<PilotWeaponry>();
            var map = (InputActionMap)driver.GetType().GetField("map",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(driver);
            int saves = 0;
            gear.Bind(new CampaignProgress(), () => saves++);
            Assert.That(gear.Select(Weapon.Staff), Is.False);
            Assert.That(gear.Teach(Weapon.Staff), Is.True);
            Assert.That(gear.Teach(Weapon.Staff), Is.False);
            Assert.That(saves, Is.EqualTo(1));
            Press(Key.Digit2);
            double deadline = Time.realtimeSinceStartupAsDouble + .5;
            do
            {
                yield return null;
                gear.Read(map);
            } while (gear.Selected != Weapon.Staff && Time.realtimeSinceStartupAsDouble < deadline);
            Press();
            Assert.That(gear.Selected, Is.EqualTo(Weapon.Staff));
            var front = RingPartner(at + Vector3.forward * 3);
            var behind = RingPartner(at - Vector3.forward * 3);
            yield return null;
            yield return Click();
            Assert.That(driver.Targeting.StrikeClip, Is.EqualTo(WeaponRow.For(Weapon.Staff).LightClip));
            yield return Hold(.35f);
            Assert.That(front.Health, Is.EqualTo(3));
            Assert.That(behind.Health, Is.EqualTo(3));
            Assert.That(gear.Select(Weapon.Unarmed), Is.True);
        }
    }
}
