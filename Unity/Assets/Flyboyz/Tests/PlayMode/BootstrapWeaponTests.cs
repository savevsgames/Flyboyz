#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Flyboyz.Core;
using Flyboyz.Presentation.Combat;
using Flyboyz.Presentation.SpeedEffect;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>The weapons as they look: the right one in his hand, its loose parts, and the fly paper.</summary>
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest, Timeout(30000)]
        public IEnumerator HeHoldsTheSelectedWeapon(
            [Values(Weapon.Staff, Weapon.Pebble, Weapon.Reel, Weapon.Needle, Weapon.Nunchucks)] Weapon weapon)
        {
            yield return StartAt(12f, 0f);
            PilotWeaponry gear = Armed(weapon);
            yield return Hold(0.3f);
            Assert.That(flight.GetComponent<WeaponAnimator>().Shown, Is.EqualTo(Stem(weapon)));
            string held = weapon == Weapon.Staff ? "Prop_Staff"
                : weapon == Weapon.Pebble ? "Prop_PebbleGrip"
                : weapon == Weapon.Reel ? "Prop_FlyPaperReel" : "Prop_" + weapon;
            Assert.That(Prop(held).gameObject.activeInHierarchy, Is.True);
            Assert.That(Prop(weapon.ToString()).gameObject.activeSelf, Is.False, "the plain shape");
            Capture("Weapon" + weapon);

            gear.Select(Weapon.Unarmed);
            yield return Hold(0.1f);
            Assert.That(Prop(held).gameObject.activeInHierarchy, Is.False);
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator HeChargesAndStrikesWithTheWeapon(
            [Values(Weapon.Staff, Weapon.Pebble, Weapon.Needle, Weapon.Nunchucks)] Weapon weapon)
        {
            yield return StartAt(12f, 0f);
            Armed(weapon);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 2f));
            WeaponRow row = WeaponRow.For(weapon);
            var targeting = flight.GetComponent<TargetLock>();
            try
            {
                yield return Hold(0.1f);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                targeting.SetCombatInput(false, true, StrikeZone.None);
                yield return WaitFor(() => flightAnimator.Clip == Stem(weapon) + "Charge", 0.6f);
                yield return Hold(0.15f);
                AssertPlaying(Stem(weapon) + "Charge");
                Capture(weapon + "Charge");
                yield return WaitFor(() => flight.GetComponent<ChargeEffect>().Progress >= 1f, 2f);
                yield return Hold(0.1f);
                Assert.That(rig.GetComponent<SpeedEffectDriver>().ChargeAmount, Is.EqualTo(1f), "the lines are the meter");
                Assert.That(rig.GetComponent<SpeedEffectDriver>().Amount, Is.Zero, "he stays in place");
                Capture(weapon + "ChargeReady");
                InputSystem.QueueStateEvent(mouse, new MouseState());
                targeting.SetCombatInput(false, false, StrikeZone.None);
                yield return WaitFor(() => flightAnimator.Clip == row.HeavyClip, 0.5f);
                Assert.That(flightAnimator.Clip, Is.EqualTo(row.HeavyClip));
                yield return Hold((float)row.HeavyContact);
                Capture(row.HeavyClip + "Contact");
                Assert.That(flight.GetComponent<ChargeEffect>().Progress, Is.Zero);
            }
            finally
            {
                InputSystem.QueueStateEvent(mouse, new MouseState());
                Object.DestroyImmediate(partner.gameObject);
            }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator LettingGoTooEarlyMisses(
            [Values(Weapon.Staff, Weapon.Pebble, Weapon.Needle, Weapon.Nunchucks)] Weapon weapon)
        {
            yield return StartAt(12f, 0f);
            Armed(weapon);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 2f));
            var enemy = partner.GetComponent<PracticeEnemy>();
            int health = enemy.Health;
            string miss = WeaponRow.For(weapon).MissClip;
            try
            {
                yield return Hold(0.1f);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return WaitFor(() => flight.GetComponent<ChargeEffect>().Progress > 0.4f, 2f);
                Assert.That(flight.GetComponent<ChargeEffect>().Progress, Is.InRange(0.4f, 0.99f));
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return WaitFor(() => flightAnimator.Clip == miss, 0.3f);
                Assert.That(flightAnimator.Clip, Is.EqualTo(miss));
                yield return Hold(0.2f);
                Capture(miss);
                yield return Hold(0.5f);
                Assert.That(enemy.Health, Is.EqualTo(health));
                Assert.That(flight.GetComponent<ChargeEffect>().Progress, Is.Zero);
            }
            finally
            {
                InputSystem.QueueStateEvent(mouse, new MouseState());
                Object.DestroyImmediate(partner.gameObject);
            }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator TheNunchucksKeepSpinning()
        {
            yield return StartAt(12f, 0f);
            Armed(Weapon.Nunchucks);
            foreach (string clip in new[] { "NunchuckWhip", "NunchuckFlurry", "NunchuckSmash" })
            {
                Assert.That(flightAnimator.PlayMove(clip, Vector3.forward), Is.True);
                yield return WaitFor(() => flightAnimator.Clip != clip, 2f);
                Assert.That(flightAnimator.Clip, Is.EqualTo("NunchuckGuard"), "after " + clip);
                Quaternion before = Prop("Prop_NunchucksFree").rotation;
                float turned = 0f;
                for (float t = 0f; t < 0.3f; t += Time.deltaTime)
                {
                    yield return null;
                    turned += Quaternion.Angle(before, Prop("Prop_NunchucksFree").rotation);
                    before = Prop("Prop_NunchucksFree").rotation;
                }

                Assert.That(turned, Is.GreaterThan(120f), "degrees in 0.3 s after " + clip);
            }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator ThePebbleReachesItsTarget()
        {
            yield return StartAt(12f, 0f);
            Armed(Weapon.Pebble);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 6f));
            Targetable target = partner.GetComponent<Targetable>();
            try
            {
                yield return Hold(0.1f);
                yield return Click();
                float nearest = float.PositiveInfinity;
                for (float t = 0f; t < 0.45f; t += Time.deltaTime)
                {
                    yield return null; // sees where the last frame drew it. Waiting for the end of a frame never returns in batch mode
                    nearest = Mathf.Min(nearest, Vector3.Distance(Prop("Prop_PebbleFree").position, target.Aim.position));
                }

                Assert.That(nearest, Is.LessThan(target.Radius + 1f));
            }
            finally
            {
                Object.DestroyImmediate(partner.gameObject);
            }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator TheFlyPaperWrapsAndPulls()
        {
            yield return StartAt(12f, 0f);
            Armed(Weapon.Reel);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 7f));
            var enemy = partner.GetComponent<PracticeEnemy>();
            try
            {
                yield return Hold(0.1f);
                yield return Click();
                yield return WaitFor(() => enemy.IsSnared, 1f);
                Assert.That(enemy.IsSnared, Is.True);
                yield return WaitFor(() => flightAnimator.Clip == "ReelPull" && partner.Clip == "Snared", 0.4f);
                yield return Hold(0.1f);
                AssertPlaying("ReelPull");
                Assert.That(partner.Clip, Is.EqualTo("Snared"));
                Transform paper = flight.transform.Find("Prop_FlyPaperLine");
                Assert.That(paper != null && paper.gameObject.activeSelf, Is.True);
                Assert.That(flight.GetComponent<FlyPaperLine>().Strip.activeSelf, Is.False);
                Capture("FlyPaperPull");

                flight.GetComponent<FlyPaperLine>().Release();
                yield return Hold(0.3f);
                Assert.That(flight.transform.Find("Prop_FlyPaperLine"), Is.Null);
                Assert.That(partner.Clip, Is.Not.EqualTo("Snared"));
                Assert.That(flightAnimator.Clip, Is.Not.EqualTo("ReelPull"));
            }
            finally
            {
                Object.DestroyImmediate(partner.gameObject);
            }
        }

        /// <summary>The blow knocks him away or down, and the line must not chase him there.</summary>
        [UnityTest, Timeout(30000)]
        public IEnumerator TheHeavyPebbleLineStaysOnItsTarget([Values(1.1f, 2f, 6f)] float distance)
        {
            yield return StartAt(12f, 0f);
            Armed(Weapon.Pebble);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, distance));
            Vector3 aim = partner.GetComponent<Targetable>().Aim.position;
            try
            {
                yield return Hold(0.1f);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return WaitFor(() => flight.GetComponent<ChargeEffect>().Progress >= 1f, 2.5f);
                aim = partner.GetComponent<Targetable>().Aim.position;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return WaitFor(() => flightAnimator.Clip == "PebbleSlam", 0.5f);
                Assert.That(flightAnimator.Clip, Is.EqualTo("PebbleSlam"));
                yield return LogThrow(partner, 0.36f);
                for (float t = 0f; t < 0.1f; t += Time.deltaTime)
                {
                    Transform line = Prop("Prop_PebbleLine");
                    Vector3 middle = line.TransformPoint(line.GetComponent<MeshFilter>().sharedMesh.bounds.center);
                    Vector3 stone = Prop("Prop_PebbleFree").position;
                    Assert.That(Vector3.Distance(middle, (line.position + stone) * 0.5f), Is.LessThan(0.05f), "line and pebble");
                    Assert.That(Vector3.Dot((stone - line.position).normalized, Vector3.forward), Is.GreaterThan(0.6f), "ahead");
                    Assert.That(Vector3.Distance(stone, aim), Is.LessThan(1f), "where it hit");
                    yield return null;
                }

                Capture("PebbleSlamLine" + distance.ToString("0"));
            }
            finally
            {
                InputSystem.QueueStateEvent(mouse, new MouseState());
                Object.DestroyImmediate(partner.gameObject);
            }
        }

        /// <summary>Writes where everything is on every frame of a throw, to explain a line that points the wrong way.</summary>
        private IEnumerator LogThrow(HitReactions partner, float seconds)
        {
            Animator body = Prop("Prop_PebbleGrip").GetComponentInParent<Animator>();
            Transform line = Prop("Prop_PebbleLine");
            Transform stone = Prop("Prop_PebbleFree");
            Transform aim = partner.GetComponent<Targetable>().Aim;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                yield return null;
                AnimatorStateInfo state = body.IsInTransition(0)
                    ? body.GetNextAnimatorStateInfo(0) : body.GetCurrentAnimatorStateInfo(0);
                Debug.Log($"PebbleThrow t={t:0.000} frame={Time.deltaTime:0.000} clip={flightAnimator.Clip}"
                    + $" state={state.normalizedTime * state.length:0.000} body={body.transform.eulerAngles:0.0}"
                    + $" hand={line.position:0.00} stone={stone.position:0.00} line={line.lossyScale:0.00}"
                    + $" aim={aim.position:0.00} target={flight.GetComponent<StrikeAnimator>().Target}");
            }
        }

        private PilotWeaponry Armed(Weapon weapon)
        {
            if (!flight.TryGetComponent(out PilotWeaponry gear))
            {
                gear = flight.gameObject.AddComponent<PilotWeaponry>();
            }

            gear.Bind(new CampaignProgress(), null);
            gear.Teach(Weapon.Staff);
            gear.Teach(Weapon.Pebble);
            gear.Teach(Weapon.Reel);
            gear.Teach(Weapon.Needle);
            gear.Teach(Weapon.Nunchucks);
            Assert.That(gear.Select(weapon), Is.True);
            return gear;
        }

        private static string Stem(Weapon weapon) => weapon == Weapon.Nunchucks ? "Nunchuck" : weapon.ToString();

        private Transform Prop(string name) =>
            flight.GetComponentsInChildren<Transform>(true).First(part => part.name == name);
    }
}
#endif
