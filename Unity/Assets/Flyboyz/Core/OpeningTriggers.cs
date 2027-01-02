using System;
using System.Collections.Generic;
using System.Numerics;
using static Flyboyz.Core.OpeningMission;

namespace Flyboyz.Core
{
    // Matches the trigger subset of Atlas's OpeningRooms.json.
    [Serializable]
    public sealed class OpeningRooms
    {
        [Serializable]
        public sealed class Volume
        {
            public string key;
            public float[] low, high;
        }
        public Volume[] triggers;
    }

    public sealed class OpeningTriggers
    {
        private readonly Dictionary<string, (Vector3 low, Vector3 high)> boxes =
            new Dictionary<string, (Vector3, Vector3)>();
        private readonly OpeningMission mission;
        public bool GateOpen => mission.Step >= OpeningStep.Training;
        public event Action<string> Fired;

        public OpeningTriggers(OpeningMission mission, OpeningRooms rooms)
        {
            this.mission = mission ?? throw new ArgumentNullException(nameof(mission));
            foreach (var box in rooms.triggers)
            {
                Vector3 lo = Point(box.low), hi = Point(box.high);
                if (!(lo.X < hi.X && lo.Y < hi.Y && lo.Z < hi.Z)) throw new ArgumentException(box.key);
                boxes.Add(box.key, (lo, hi));
            }
            foreach (var id in new[] { Arrival, Scan, Briefing, Training, Ceremony, Seal })
                if (!boxes.ContainsKey(id)) throw new ArgumentException(id);
        }

        private static Vector3 Point(float[] p) => p != null && p.Length == 3 ?
            new Vector3(p[0], p[1], p[2]) : throw new ArgumentException("Expected xyz");

        private static bool Clip(float p, float d, float lo, float hi, ref float enter, ref float exit)
        {
            if (d == 0) return p >= lo && p <= hi;
            float a = (lo - p) / d, b = (hi - p) / d;
            enter = Math.Max(enter, Math.Min(a, b));
            exit = Math.Min(exit, Math.Max(a, b));
            return enter <= exit;
        }

        private bool Touch(string id, Vector3 a, Vector3 b)
        {
            var (lo, hi) = boxes[id];
            float start = 0, end = 1;
            var d = b - a;
            return Clip(a.X, d.X, lo.X, hi.X, ref start, ref end) &&
                   Clip(a.Y, d.Y, lo.Y, hi.Y, ref start, ref end) &&
                   Clip(a.Z, d.Z, lo.Z, hi.Z, ref start, ref end);
        }

        // Only arrival is a fly-through. Interact is a press edge, never a held key.
        // Use the live level callbacks for physical doors and pod staging when bound.
        public bool Sample(string actor, Vector3 previous, Vector3 now, bool interact,
            bool standing, bool drillComplete, bool kidReady, Func<bool> useFork = null,
            Func<bool> sealPod = null)
        {
            if (actor == null || actor != mission.Pilot) return false;
            string id = mission.Objective;
            bool ready = id switch
            {
                Arrival => Touch(id, previous, now),
                Scan => interact && Touch(id, now, now),
                Briefing => interact && standing && Touch(id, now, now),
                Training => drillComplete && Touch(id, now, now),
                Ceremony => Touch(id, now, now),
                Seal => interact && kidReady && Touch(id, now, now),
                Release => interact && mission.Passage.Across && useFork != null,
                _ => false
            };
            if (!ready) return false;
            bool done = id == Release ? useFork() : id == Seal && sealPod != null ? sealPod() :
                mission.Complete(id, actor, RescueMission.KidPod);
            if (!done || mission.Objective == id) return false;
            Fired?.Invoke(id);
            return true;
        }
    }
}
