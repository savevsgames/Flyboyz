using System;
using System.Numerics;

namespace Flyboyz.Core
{
    public enum BasketStep { Spot, Chase, Drop, Caught, Questions, Complete }

    public sealed class BasketMission
    {
        public const string Caught = "event.basket.caught", Questions = "event.basket.questions",
            Clue = "event.basket.clue";
        public const float Speed = 12, AlertRange = 7, Reach = 6, Window = 2.5f;
        private readonly MissionSession session;
        private readonly Action<string> record;
        private readonly Vector3[] route;
        private int next;
        private float remaining;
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
            Retry();
        }

        internal void Retry()
        {
            Step = session.Progress.HasSeen(Clue) ? BasketStep.Complete :
                session.Progress.HasSeen(Caught) ? BasketStep.Caught : BasketStep.Spot;
            Target = Captured ? Basket : route[0];
            next = 1;
            remaining = 0;
        }

        // An interaction is an edge. A miss sends the fruit fly back around, never locks the player out.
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
                case BasketStep.Chase:
                    float travel = dt * Speed;
                    while (travel > 0)
                    {
                        Vector3 delta = route[next] - Target;
                        float length = delta.Length();
                        if (travel < length) { Target += delta * (travel / length); break; }
                        travel -= length;
                        Target = route[next];
                        if (++next < route.Length) continue;
                        remaining = Window;
                        Step = BasketStep.Drop;
                        break;
                    }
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
