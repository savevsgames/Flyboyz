#if UNITY_EDITOR
using System.Collections;
using Flyboyz.Core;
using Flyboyz.Presentation.Combat;
using Flyboyz.Presentation.FlightCamera;
using Flyboyz.Presentation.Menu;
using Flyboyz.Presentation.Targeting;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>Slow time through the real keys and mouse. Same fixture and devices as the rest of the class.</summary>
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator SlowTimeAimsWithTheMouseAndLightsTheZones()
        {
            yield return StartAt(12f, 0f);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 1.3f));
            try
            {
                var marker = Camera.main.GetComponent<TargetMarker>();
                var view = Camera.main.GetComponent<FlightCameraRig>();
                TargetLock targeting = flight.GetComponent<TargetLock>();

                yield return Hold(0.3f, Key.LeftCtrl);
                Assert.That(flight.Clock.Active, Is.False, "slow time needs a lock");
                Assert.That(marker.ZonesShown, Is.False);
                yield return Hold(0.1f);

                yield return Click(MouseButton.Right);
                Assert.That(targeting.Current, Is.EqualTo(partner.GetComponent<Targetable>()));
                yield return Hold(0.5f);
                float full = flight.Stamina;

                yield return Hold(0.2f, Key.LeftCtrl);
                Assert.That(flight.Clock.Active, Is.True);
                Assert.That(Time.timeScale, Is.EqualTo(1f), "fighting must not change the time scale");
                Assert.That(marker.ZonesShown, Is.True);
                Assert.That(marker.Aimed, Is.EqualTo(StrikeZone.Middle));
                float pitch = view.transform.eulerAngles.x;

                yield return MoveMouse(new Vector2(0f, 100f));
                yield return null;
                Assert.That(marker.Aimed, Is.EqualTo(StrikeZone.High));
                Assert.That(view.TrackTarget, Is.Not.Null, "aiming must not take the view back");
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(pitch, view.transform.eulerAngles.x)), Is.LessThan(2f),
                    "the camera must hold still while the mouse aims");
                Capture("SlowTimeHigh");

                yield return MoveMouse(new Vector2(0f, -250f));
                yield return null;
                Assert.That(marker.Aimed, Is.EqualTo(StrikeZone.Low));
                Assert.That(targeting.AimZone, Is.EqualTo(StrikeZone.Low));
                Capture("SlowTimeLow");
                Assert.That(flight.Stamina, Is.LessThan(full));

                yield return Hold(0.1f);
                Assert.That(flight.Clock.Active, Is.False);
                Assert.That(marker.ZonesShown, Is.False);
                yield return Hold(0.1f, Key.LeftCtrl);
                Assert.That(marker.Aimed, Is.EqualTo(StrikeZone.Middle), "each time starts at the middle");
            }
            finally
            {
                Press();
                Object.DestroyImmediate(partner.gameObject);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AFlickAndAClickInOneFrameHitTheNewZone()
        {
            yield return StartAt(12f, 0f);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 1.3f));
            TargetLock targeting = flight.GetComponent<TargetLock>();
            string clip = null;
            void Note(Targetable target, StrikeKind kind, int count) => clip ??= targeting.StrikeClip;
            targeting.StrikeRequested += Note;
            try
            {
                yield return Click(MouseButton.Right);
                yield return Hold(0.5f);
                yield return Hold(0.1f, Key.LeftCtrl);
                Assert.That(targeting.AimZone, Is.EqualTo(StrikeZone.Middle));
                float pitch = ViewPitch();

                // 10 degrees, past the edge of the middle, in the same event as the press.
                InputSystem.QueueStateEvent(
                    mouse, new MouseState { delta = new Vector2(0f, 100f) }.WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return WaitFor(() => clip != null, 0.5f);
                Assert.That(clip, Is.EqualTo("StrikeHighPunch"));
                Assert.That(targeting.AimZone, Is.EqualTo(StrikeZone.High));
                Assert.That(ViewPitch(), Is.EqualTo(pitch).Within(2f), "the flick must not also tilt the camera");
            }
            finally
            {
                targeting.StrikeRequested -= Note;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                Press();
                Object.DestroyImmediate(partner.gameObject);
            }
        }

        /// <summary>A swing can be interrupted like a block, so only a parry shows as having no way through.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator TheMarksFollowWhatThePartnerDoes()
        {
            yield return StartAt(12f, 0f);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 1.3f));
            var enemy = partner.GetComponent<PracticeEnemy>();
            var marker = Camera.main.GetComponent<TargetMarker>();
            const StrikeZone upper = StrikeZone.High | StrikeZone.Middle;
            yield return Click(MouseButton.Right);
            Assert.That(flight.GetComponent<TargetLock>().Current, Is.Not.Null);
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            try
            {
                foreach (var (state, guarded, closed) in new[]
                {
                    (EnemyState.Attacking, upper, StrikeZone.None),
                    (EnemyState.Blocking, upper, StrikeZone.None),
                    (EnemyState.Parrying, StrikeZone.None, StrikeZone.All)
                })
                {
                    yield return WaitFor(() => enemy.State == state, 5f);
                    Press(Key.LeftCtrl);
                    yield return null;
                    yield return null;
                    Assert.That(enemy.State, Is.EqualTo(state));
                    Assert.That(marker.ZonesShown, Is.True);
                    Assert.That(marker.Guarded, Is.EqualTo(guarded), state + " guard");
                    Assert.That(marker.Closed, Is.EqualTo(closed), state + " closed");
                    Capture("SlowTime" + state);
                    Press();
                    yield return null;
                }
            }
            finally
            {
                Press();
                Object.DestroyImmediate(partner.gameObject);
                Object.DestroyImmediate(defense);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TheMenuSlowsTheGameToACrawl()
        {
            yield return StartAt(12f, 0f);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 1.3f));
            try
            {
                yield return Click(MouseButton.Right);
                TargetLock targeting = flight.GetComponent<TargetLock>();
                Assert.That(targeting.Current, Is.Not.Null);
                float stamina = flight.Stamina;

                yield return Tap(Key.M);
                Assert.That(Time.timeScale, Is.EqualTo(GameMenu.Crawl));
                Press(Key.S); // must not fly him
                double game = Time.timeAsDouble;
                yield return new WaitForSecondsRealtime(0.5f);
                Assert.That(Time.timeAsDouble, Is.GreaterThan(game), "time crawls but never stops");
                Assert.That(Time.timeAsDouble - game, Is.LessThan(0.1));
                Assert.That(flight.Velocity.magnitude, Is.LessThan(0.5f));
                Assert.That(flight.Stamina, Is.EqualTo(stamina).Within(0.001f));
                Assert.That(targeting.Current, Is.Not.Null, "the lock must survive the menu");

                yield return Tap(Key.M);
                Assert.That(Time.timeScale, Is.EqualTo(1f));
                yield return Tap(Key.M);
                yield return Tap(Key.Escape);
                Assert.That(Time.timeScale, Is.EqualTo(1f), "Escape must close it");
                Assert.That(targeting.Current, Is.Not.Null, "and do nothing else");
            }
            finally
            {
                Press();
                Time.timeScale = 1f;
                Object.DestroyImmediate(partner.gameObject);
            }
        }

        private IEnumerator Tap(Key key)
        {
            Press(key);
            yield return null;
            Press();
            yield return null;
        }

        private IEnumerator MoveMouse(Vector2 counts)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = counts });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
        }
    }
}
#endif
