using System;
using System.Numerics;

namespace Flyboyz.Core
{
    // A self-contained memory. X follows the curtain rod. Two folds hide the
    // kid while he catches each half of the conversation.
    public sealed class RailSpy
    {
        public const float Look = 2, Period = 5, ListenRadius = 1.3f, Quiet = 2;
        public const double LineSeconds = 3;
        public static readonly Vector3 Start = new Vector3(-10, 0, 0);
        public static readonly Vector3 FoldSize = new Vector3(6, 5, .5f);
        public static Vector3 Perch(int index) => Start + Vector3.UnitX * (10 * index);
        public static Vector3 Fold(int index) => Perch(index) + new Vector3(0, -1, 2);
        public static Vector3 Eyes(int observer) => new Vector3(observer == 0 ? -13 : 13, -13, 32);
        private readonly EnemyAwareness[] people = { new EnemyAwareness(), new EnemyAwareness() };
        private double time, listening;
        public int Heard { get; private set; }
        public int Retries { get; private set; }
        public bool Done => Heard == 4;
        public bool Looking => time % Period < Look;
        public Vector3 Goal => Perch(Heard < 2 ? 1 : 2);
        public float Progress => Done ? 1 : (float)(listening / LineSeconds);
        public float Warning => Math.Max(people[0].WarningFraction, people[1].WarningFraction);
        public bool Listening { get; private set; }
        public bool InCover { get; private set; }
        public string Line => Heard switch
        {
            0 => "DRAFT | REPORTER   You left your lab coat on the porch again.",
            1 => "DRAFT | LAB WORKER   I couldn't bring it inside. Not after today.",
            2 => "DRAFT | REPORTER   What happened? I can keep it out of the paper.",
            3 => "DRAFT | LAB WORKER   Chemicals leaked at the lab. They cleared the whole floor.",
            _ => "DRAFT | KID   The leak! Dad and I heard them. We should search the lab."
        };

        public Vector3 Facing(int observer) => Vector3.Normalize(Looking ? -Eyes(observer) :
            new Vector3(observer == 0 ? 1 : -1, -.75f, 0));

        public void Reset()
        {
            foreach (var person in people) person.Reset();
            Heard = 0;
            time = listening = 0;
            Listening = InCover = false;
        }

        // Return true once per miss so the controller can restore its known clear spawn.
        public bool Tick(Vector3 kid, float speed, bool leftCover, bool rightCover, double dt)
        {
            if (!(dt >= 0 && dt < double.PositiveInfinity)) throw new ArgumentOutOfRangeException(nameof(dt));
            if (dt == 0 || Done) return false;
            InCover = leftCover && rightCover;
            bool lost = Math.Abs(kid.X) > 19 || Math.Abs(kid.Y) > 7 || Math.Abs(kid.Z) > 7;
            for (int i = 0; i < people.Length; ++i)
            {
                // Twice the insect hearing range for human ears, normal lookout sight.
                var offset = (kid - Eyes(i)) * .5f;
                people[i].Step(EnemyAwareness.Sense(offset, Facing(i), speed, i == 0 ? leftCover : rightCover,
                    1, EnemyAwareness.LookoutSight * .5f), dt);
                lost |= people[i].Alert;
            }
            if (lost)
            {
                Retries++;
                Reset();
                return true;
            }

            time += dt;
            Listening = InCover && speed <= Quiet && Vector3.DistanceSquared(kid, Goal) <= ListenRadius * ListenRadius;
            if (!Listening) { listening = 0; return false; }
            listening += dt;
            if (listening >= LineSeconds)
            {
                Heard++;
                listening = 0;
                Listening = Heard == 1 || Heard == 3;
            }
            return false;
        }
    }
}
