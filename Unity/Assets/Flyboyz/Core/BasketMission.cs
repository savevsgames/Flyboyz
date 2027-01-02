using System;
using System.Numerics;

namespace Flyboyz.Core
{
    public enum BasketStep { Spot, Chase, Hidden, Drop, Caught, Questions, Complete }

    public sealed class BasketMission
    {
        public const string Caught = "event.basket.caught", Questions = "event.basket.questions",
            Clue = "event.basket.clue";
        public const float Speed = 12, AlertRange = 7, Reach = 6, Window = 2.5f;
        public const float FollowRange = 10, CutoffRange = 5, LoseSeconds = 1.25f;
        private readonly MissionSession session;
        private readonly Action<string> record;
        private readonly Vector3[] route;
        private int next;
        private float remaining, lost;
        private bool sprint;
        public Vector3 Target { get; private set; }
        public Vector3 Basket => route[route.Length - 1];
        public BasketStep Step { get; private set; }
        public bool Captured => Step >= BasketStep.Caught;

        // Temporary surface shortcut. The household scene supplies its own clear loop.
        private static readonly Vector3[] Park =
        {
            new Vector3(-154,13,74), new Vector3(-147,7,65), new Vector3(-132,15,75),
            new Vector3(-145,22,88), new Vector3(-166,19,84), new Vector3(-180,8,73),
            new Vector3(-185,.75f,68)
        };

        internal BasketMission(MissionSession session, Vector3[] points, Action<string> record)
        {
            this.session = session;
            this.record = record;
            route = (Vector3[])(points ?? Park).Clone();
            if (route.Length < 2) throw new ArgumentException("Need a start and a basket.");
            for (int i = 0; i < route.Length; i++)
            {
                float length = Vector3.Distance(route[i], route[(i + 1) % route.Length]);
                if (!(length >= 1 && length < float.PositiveInfinity))
                    throw new ArgumentException("Use distinct finite waypoints at least one unit apart.");
            }
            if (Vector3.Distance(route[route.Length - 2], Basket) <= Reach)
                throw new ArgumentException("Place the last turn outside basket reach.");
            Retry();
        }

        internal void Retry()
        {
            Step = session.Progress.HasSeen(Clue) ? BasketStep.Complete :
                session.Progress.HasSeen(Caught) ? BasketStep.Caught : BasketStep.Spot;
            Target = Captured ? Basket : route[0];
            next = 1;
            remaining = lost = 0;
            sprint = false;
        }

        // Follow the tail or get close across its flight line. Being in catch range
        // of the basket never counts as driving the fruit fly toward it.
        private bool Pressured(Vector3 pilot, bool clear)
        {
            if (!clear || Vector3.Distance(pilot, Basket) <= Reach) return false;
            Vector3 offset = pilot - Target;
            bool behind = Vector3.Dot(offset, route[next] - Target) <= 0;
            return offset.Length() <= (behind ? FollowRange : CutoffRange);
        }

        private void Flee(float dt, Vector3 pilot, bool clear)
        {
            if (!sprint)
            {
                bool pressure = Pressured(pilot, clear);
                lost = pressure ? 0 : lost + dt;
                // Give the kid time to cut corners, but require fresh pressure at the
                // last turn. Once committed, the fly dives even if the kid overtakes it.
                bool lastTurn = next == route.Length - 1;
                if (lost >= LoseSeconds || (lastTurn && !pressure))
                {
                    Step = BasketStep.Hidden;
                    return;
                }
                sprint = lastTurn;
            }

            float travel = dt * Speed;
            while (travel > 0)
            {
                Vector3 delta = route[next] - Target;
                float length = delta.Length();
                if (travel < length) { Target += delta * (travel / length); break; }
                travel -= length;
                Target = route[next];
                next++;
                if (next == route.Length - 1) break; // Sample the kid at the bend, even on a slow frame.
                if (next < route.Length) continue;
                remaining = Window;
                Step = BasketStep.Drop;
                break;
            }
        }

        // An interaction is an edge. Missing a drop requires another pursuit.
        public void Tick(float dt, Vector3 pilot, bool clear, bool interact)
        {
            if (session.Paused || Step == BasketStep.Complete) return;
            if (!(dt >= 0 && dt < float.PositiveInfinity)) throw new ArgumentOutOfRangeException(nameof(dt));
            float gap = Vector3.Distance(pilot, Target);
            bool near = clear && gap <= Reach;
            switch (Step)
            {
                case BasketStep.Spot:
                    if (clear && gap <= AlertRange) Step = BasketStep.Chase;
                    break;
                case BasketStep.Hidden:
                    if (!Pressured(pilot, clear) || gap > AlertRange) break;
                    lost = 0;
                    Step = BasketStep.Chase;
                    break;
                case BasketStep.Chase:
                    Flee(dt, pilot, clear);
                    break;
                case BasketStep.Drop:
                    if (near && interact)
                    {
                        Step = BasketStep.Caught;
                        record(Caught);
                    }
                    else if ((remaining -= dt) <= 0)
                    {
                        next = 0;
                        sprint = false;
                        lost = 0;
                        Step = BasketStep.Chase;
                    }
                    break;
                case BasketStep.Caught:
                    if (!near || !interact) return;
                    Step = BasketStep.Questions;
                    session.Dialogue.Begin(Questions);
                    break;
                case BasketStep.Questions:
                    if (session.Dialogue.Current.HasValue) return;
                    Step = BasketStep.Complete;
                    record(Clue);
                    break;
            }
        }
    }
}
