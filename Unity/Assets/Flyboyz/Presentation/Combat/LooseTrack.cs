using UnityEngine;

namespace Flyboyz.Presentation.Combat
{
    /// <summary>
    /// How the loose part of a weapon moves during one clip: the free nunchuck stick, the pebble or the fly paper head.
    /// Directions are in the character's space. LooseTracks.cs holds the numbers.
    /// </summary>
    public sealed partial class LooseTrack
    {
        private readonly Key[] keys;
        private readonly float turns, elevation, side, length;
        private readonly bool level;
        private readonly float reachFrom = float.PositiveInfinity;
        private readonly float longest;

        private LooseTrack(float reachFrom, Key[] keys)
        {
            this.reachFrom = reachFrom;
            this.keys = keys;
            foreach (Key key in keys)
            {
                longest = Mathf.Max(longest, key.Length);
            }
        }

        private LooseTrack(float turns, float elevation, float side, float length, bool level)
        {
            this.turns = turns;
            this.elevation = elevation;
            this.side = side;
            this.length = length;
            this.level = level;
        }

        private static LooseTrack Keys(float reachFrom, params Key[] keys) => new LooseTrack(reachFrom, keys);

        private static LooseTrack Spin(float turns, float elevation, float side, float length, bool level) =>
            new LooseTrack(turns, elevation, side, length, level);

        /// <summary>The track of a clip, or null when nothing on the weapon moves by itself.</summary>
        public static LooseTrack For(string clip) =>
            clip != null && Tracks.TryGetValue(clip, out LooseTrack track) ? track : null;

        /// <summary>Returns false while the part has not left the weapon yet.</summary>
        /// <param name="lineLength">Length of line between the hand and the part. 0 when it has none.</param>
        /// <param name="reach">How far a throw has gone toward its real target, from 0 to 1 at the hit.</param>
        public bool Sample(float seconds, out Vector3 direction, out float lineLength, out float reach)
        {
            reach = 0f;
            if (keys == null)
            {
                float angle = 2f * Mathf.PI * turns * seconds;
                direction = (level
                    ? new Vector3(Mathf.Sin(angle), elevation, Mathf.Cos(angle))
                    : new Vector3(side, Mathf.Cos(angle), Mathf.Sin(angle))).normalized;
                lineLength = length;
                return true;
            }

            direction = keys[0].Direction;
            lineLength = keys[0].Length;
            if (seconds < keys[0].Time)
            {
                return false;
            }

            int next = 1;
            while (next < keys.Length && keys[next].Time <= seconds)
            {
                next++;
            }

            Key a = keys[next - 1];
            Key b = keys[Mathf.Min(next, keys.Length - 1)];
            float share = b.Time > a.Time ? (seconds - a.Time) / (b.Time - a.Time) : 0f;
            direction = Vector3.Slerp(a.Direction, b.Direction, share);
            lineLength = Mathf.Lerp(a.Length, b.Length, share);
            reach = longest > reachFrom ? Mathf.Clamp01((lineLength - reachFrom) / (longest - reachFrom)) : 0f;
            return true;
        }

        private readonly struct Key
        {
            public readonly float Time, Length;
            public readonly Vector3 Direction;

            public Key(float time, float x, float y, float z, float length)
            {
                Time = time;
                Direction = new Vector3(x, y, z);
                Length = length;
            }
        }
    }
}
