using System;
using Flyboyz.Core;
using UnityEngine;

namespace Flyboyz.Runtime
{
    // Opt in after the rescue. SquadFollow remains the only movement writer.
    [DisallowMultipleComponent, RequireComponent(typeof(SquadFollow), typeof(FlightController))]
    public sealed class SquadSupport : MonoBehaviour
    {
        private readonly SquadRoles roles = new SquadRoles();
        private readonly Targetable[] orders = new Targetable[SquadFormation.Count];
        private Transform[] roots;
        private FlightController pilot;
        private SquadFollow follow;
        private double heldUntil, trappedUntil;
        private Targetable held, trapped;
        public event Action<SupportMove, Targetable> Acted;
        public Duty State(Veteran who) => roles.State(who);
        public int Interceptions => roles.Interceptions;
        public bool ScoutConcealed => isActiveAndEnabled && roles.Concealed(Time.timeAsDouble);
        public Targetable Marked { get; private set; }

        public void Begin(Transform[] team)
        {
            if (!isActiveAndEnabled) throw new InvalidOperationException("Enable squad support first.");
            var movement = GetComponent<SquadFollow>();
            movement.Configure(team);
            Stop();
            roots = (Transform[])team.Clone();
            follow = movement;
            follow.Support = this;
            pilot = GetComponent<FlightController>();
            pilot.PoseReset += Retry;
            for (int i = 0; i < roots.Length; i++)
            {
                var story = StoryPlayer.Active;
                if (story != null && story.Current != null && !StoryTable.WithPilot(story.Ledger, story.Current, i))
                    Leave((Veteran)i);
                else Rally((Veteran)i);
            }
            Retry();
        }

        private void Retry()
        {
            roles.Retry();
            held = trapped = Marked = null;
            Array.Clear(orders, 0, orders.Length);
        }

        private void OnDisable() => Stop();
        private void Stop()
        {
            if (pilot != null) pilot.PoseReset -= Retry;
            if (follow != null) follow.Support = null;
            if (roots != null)
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i] != null && roles.State((Veteran)i) == Duty.Away) roots[i].gameObject.SetActive(true);
                    roles.Leave((Veteran)i);
                }
            roots = null;
            Retry();
        }

        public void Leave(Veteran who)
        {
            Rally(who);
            roles.Leave(who);
            roots[(int)who].gameObject.SetActive(false);
        }

        public void Rally(Veteran who)
        {
            if (roots == null) throw new InvalidOperationException("Call Begin with the four roots first.");
            roles.Rally(who);
            orders[(int)who] = null;
            roots[(int)who].gameObject.SetActive(true);
            if (who == Veteran.Second) Marked = null;
            if (who == Veteran.Tiny) held = null;
            if (who == Veteran.Jackpot) trapped = null;
        }

        public bool Fight(Veteran who, Targetable target)
        {
            if (roots == null || target == null || !target.isActiveAndEnabled ||
                target.gameObject.scene != gameObject.scene || !roles.Engage(who)) return false;
            orders[(int)who] = target;
            return true;
        }

        internal Vector3 Goal(int slot, Vector3 normal)
        {
            var enemy = orders[slot];
            if (!enemy || !enemy.isActiveAndEnabled) return normal;
            var point = enemy.Aim.position;
            return (Veteran)slot switch
            {
                Veteran.Scout => point - enemy.transform.forward * 1.6f,
                Veteran.Tiny => point + enemy.transform.right * 1.6f,
                Veteran.Jackpot => point - enemy.transform.right * 5f,
                _ => Vector3.MoveTowards(point, normal, 10f)
            };
        }

        private static bool Clear(Vector3 a, Vector3 b) =>
            !Physics.Linecast(a, b, 1 << 6, QueryTriggerInteraction.Ignore);

        internal bool Absorb(Targetable attacker)
        {
            if (!isActiveAndEnabled || roots == null || attacker == null) return false;
            Vector3 tiny = roots[(int)Veteran.Tiny].position;
            return roles.Intercept(Time.timeAsDouble, Vector3.Distance(transform.position, tiny),
                Clear(tiny, transform.position) && Clear(tiny, attacker.Aim.position));
        }

        internal bool Restrained(Targetable target) => isActiveAndEnabled && target != null &&
            ((target == held && Time.timeAsDouble < heldUntil) || (target == trapped && Time.timeAsDouble < trappedUntil));

        private void Update()
        {
            if (roots == null) return;
            for (int i = 0; i < roots.Length; i++)
            {
                var who = (Veteran)i;
                if (roles.State(who) != Duty.Fighting) continue;
                var target = orders[i];
                if (!target || !target.isActiveAndEnabled) { Rally(who); continue; }
                var from = roots[i].position;
                var offset = from - target.Aim.position;
                double now = Time.timeAsDouble;
                var move = roles.Act(who, now, offset.magnitude, Clear(from, target.Aim.position),
                    Vector3.Dot(target.transform.forward, offset.normalized));
                switch (move)
                {
                    case SupportMove.Call:
                        Marked = target;
                        for (int j = 1; j < roots.Length; j++) Fight((Veteran)j, target);
                        break;
                    case SupportMove.Hold: held = target; heldUntil = now + SquadRoles.HoldSeconds; break;
                    case SupportMove.Trap: trapped = target; trappedUntil = now + SquadRoles.TrapSeconds; break;
                    case SupportMove.Ambush:
                        target.Receive(StrikeKind.Kick, from, StrikeZone.None, StrikeWeight.Heavy);
                        break;
                    default: continue;
                }
                Acted?.Invoke(move, target);
                if (roots == null) return;
            }
        }
    }
}
