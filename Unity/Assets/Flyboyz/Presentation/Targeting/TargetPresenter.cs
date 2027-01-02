using Flyboyz.Core;
using Flyboyz.Presentation.Flight;
using Flyboyz.Presentation.FlightCamera;
using Flyboyz.Runtime;
using UnityEngine;

namespace Flyboyz.Presentation.Targeting
{
    /// <summary>
    /// Shows what TargetLock chose: the marker follows it every frame, and the camera turns to it on each lock and
    /// each attack on it. When the player turns the mouse, the rig lets go and the lock stays until its target leaves the frame.
    /// An attack without a lock leaves the camera alone. The reticle shows while the player aims the view.
    /// Where sparring partners fight back, it also warns of the next blow. In slow time it shows where the locked target is open.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(900)] // Before the rig and the marker.
    [RequireComponent(typeof(FlightCameraRig), typeof(TargetMarker))]
    public sealed class TargetPresenter : MonoBehaviour
    {
        [SerializeField] private FlightInputDriver driver;

        private FlightCameraRig rig;
        private TargetMarker marker;
        private TargetLock targeting;
        private SparringDefense defense;
        private Camera view;
        private NearWings wings;
        private bool slow;

        private void Awake()
        {
            rig = GetComponent<FlightCameraRig>();
            marker = GetComponent<TargetMarker>();
            view = GetComponent<Camera>();
            if (!TryGetComponent(out wings))
            {
                wings = gameObject.AddComponent<NearWings>();
            }
        }

        private void OnDisable()
        {
            Listen(null);
            rig.TrackTarget = null;
            HideMarks();
        }

        private void HideMarks()
        {
            marker.SetLocked(null);
            marker.SetCandidate(null);
            marker.SetReticle(false, false);
            marker.SetThreat(null);
            marker.HideZones();
            wings.Watch(null, null, null);
            marker.SetHover(false, false);
            slow = false;
        }

        private void LateUpdate()
        {
            // The driver finds its TargetLock when it is enabled, which can be after this component.
            TargetLock source = driver != null ? driver.Targeting : null;
            if (source != targeting)
            {
                Listen(source);
                if (source != null)
                {
                    Track(source.Current);
                }
            }

            if (OpeningShots.HidesHud)
            {
                HideMarks();
                return;
            }

            // Slow time starts by facing the target, because the camera must hold still while the mouse aims.
            bool wasSlow = slow;
            slow = targeting != null && targeting.Current != null && driver.IsSlowTime;
            if (slow && !wasSlow)
            {
                Track(targeting.Current);
            }

            // Looking away on purpose gives up the lock. While the camera tracks, a target may pass out of view.
            if (targeting != null && targeting.Current != null && rig.TrackTarget == null && !InFrame(targeting.Current.Aim.position))
            {
                targeting.Clear();
            }

            Targetable current = targeting != null ? targeting.Current : null;
            Targetable candidate = targeting != null ? targeting.Candidate : null;
            marker.SetLocked(current != null ? current.Aim : null, current != null ? current.Radius : 0f,
                current == null || targeting.CanReach(current));
            marker.SetCandidate(candidate != null ? candidate.Aim : null, candidate != null ? candidate.Radius : 0f,
                candidate == null || targeting.CanReach(candidate));
            marker.SetReticle(targeting != null && !driver.Paused && rig.TrackTarget == null,
                targeting != null && targeting.Lockable != null,
                targeting != null && targeting.Lockable != null && targeting.CanReach(targeting.Lockable));
            Warn(current);
            ShowZones(current);
            wings.Watch(driver, current, candidate);
            marker.SetHover(driver != null && driver.IsHoverOn, driver != null && driver.IsHoverHeld);
        }

        private void ShowZones(Targetable current)
        {
            PracticeEnemy enemy = null;
            if (!slow || current == null || (current.TryGetComponent(out enemy) && enemy.IsKnockedOut))
            {
                marker.HideZones();
                return;
            }

            StrikeZone guarded = enemy != null ? enemy.GuardedZones : StrikeZone.None;
            // A heavy attack breaks the guard of a block or a swing, but not a parry.
            bool breakable = enemy != null && enemy.State != EnemyState.Parrying;
            marker.SetZones(breakable ? guarded | enemy.CoveredZone : StrikeZone.None, breakable ? StrikeZone.None : guarded,
                targeting.AimZone, driver.AimHeight);
        }

        private void Warn(Targetable current)
        {
            // Only some scenes add it, and it may come after this component.
            if (defense == null && driver != null)
            {
                driver.TryGetComponent(out defense);
            }

            Targetable attacker = defense != null && defense.isActiveAndEnabled ? defense.Attacker : null;
            if (attacker == null)
            {
                marker.SetThreat(null);
                return;
            }

            // Slow time stretches the wait, but a parry keeps its length for the player.
            double left = defense.SecondsToContact;
            // Only the locked attacker can be parried. Any other has to be dodged, so its warning stays red.
            marker.SetThreat(attacker.Aim, attacker.Radius, (float)(left * defense.EnemyRate / AttackWindow.Windup),
                attacker == current && left <= AttackWindow.CounterTime);
        }

        private bool InFrame(Vector3 point)
        {
            Vector3 at = view.WorldToViewportPoint(point);
            return at.z > 0f && at.x > 0f && at.x < 1f && at.y > 0f && at.y < 1f;
        }

        private void Listen(TargetLock source)
        {
            if (!ReferenceEquals(targeting, null))
            {
                targeting.TargetChanged -= Track;
                targeting.StrikeRequested -= TrackStrike;
            }

            targeting = source;
            if (source != null)
            {
                source.TargetChanged += Track;
                source.StrikeRequested += TrackStrike;
            }
        }

        private void Track(Targetable target)
        {
            rig.TrackTarget = target != null ? target.Aim : null;
        }

        private void TrackStrike(Targetable target, StrikeKind kind, int count)
        {
            if (targeting.Current == target)
            {
                Track(target);
            }
        }
    }
}
