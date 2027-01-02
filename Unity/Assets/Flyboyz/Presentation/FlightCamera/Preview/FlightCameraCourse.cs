using System;
using System.Collections.Generic;
using System.Numerics;

namespace Flyboyz.Presentation.FlightCamera.Preview
{
    public readonly struct CourseBox
    {
        public readonly Vector3 Center;
        public readonly Vector3 Size;

        /// <summary>Degrees about +Y, used to turn flat slabs into an octagonal bore.</summary>
        public readonly float Yaw;

        public CourseBox(Vector3 center, Vector3 size, float yaw = 0f)
        {
            Center = center;
            Size = size;
            Yaw = yaw;
        }
    }

    public struct CourseSample
    {
        public Vector3 Pivot;

        /// <summary>Scripted look in degrees per second: X right, Y up.</summary>
        public Vector2 LookRate;

        /// <summary>Where the creatures are, or null for none.</summary>
        public Vector3[] Creatures;

        /// <summary>Index of the tracked creature, or -1 for free look.</summary>
        public int Locked;

        /// <summary>Index of the creature marked as the next choice, or -1.</summary>
        public int Candidate;

        public Vector3? Target => Creatures != null && Locked >= 0 ? Creatures[Locked] : (Vector3?)null;
    }

    public sealed class CourseStation
    {
        public readonly string Name;
        public readonly float Duration;
        public readonly IReadOnlyList<CourseBox> Boxes;
        public readonly Func<float, CourseSample> Sample;

        public CourseStation(string name, float duration, IReadOnlyList<CourseBox> boxes, Func<float, CourseSample> sample)
        {
            Name = name;
            Duration = duration;
            Boxes = boxes;
            Sample = sample;
        }
    }

    /// <summary>
    /// Original scripted paths for the F2 checks. No random input, so every run matches.
    /// The cloud checks and the Unity preview share this file.
    /// </summary>
    public static class FlightCameraCourse
    {
        public static readonly IReadOnlyList<CourseStation> Stations = new[]
        {
            VerticalFlight(), RapidReversals(), NarrowPassage(), Obstruction(),
            Hover(), HighSpeed(), TargetTracking(), StableHorizon(), GroundAndTakeOff(),
            LockAndSwitch()
        };

        private static CourseStation VerticalFlight()
        {
            // Eight slabs around a 4-unit clear bore.
            var boxes = new List<CourseBox>();
            for (int i = 0; i < 8; i++)
            {
                Vector3 outward = FlightCameraSolver.Direction(i * 45f, 0f);
                boxes.Add(new CourseBox(outward * 2.25f + new Vector3(0f, 14f, 0f), new Vector3(2.1f, 40f, 0.5f), i * 45f));
            }

            var path = new Path(
                (0f, new Vector3(0f, 0f, 0f)), (0.5f, new Vector3(0f, 0f, 0f)), (3.5f, new Vector3(0f, 24f, 0f)),
                (4.5f, new Vector3(0f, 24f, 0f)), (6.5f, new Vector3(0f, 0f, 0f)), (7.5f, new Vector3(0f, 0f, 0f)));
            return new CourseStation("Vertical flight", path.Duration, boxes, t => new CourseSample { Pivot = path.At(t) });
        }

        private static CourseStation RapidReversals()
        {
            var path = new Path(
                (0f, Vector3.Zero), (0.5f, new Vector3(7f, 0f, 0f)), (1f, Vector3.Zero), (1.5f, new Vector3(-7f, 0f, 0f)),
                (2f, Vector3.Zero), (2.5f, new Vector3(0f, 0f, 7f)), (3f, Vector3.Zero), (3.5f, new Vector3(0f, 0f, -7f)),
                (4f, Vector3.Zero), (4.5f, new Vector3(0f, 7f, 0f)), (5f, Vector3.Zero), (6f, Vector3.Zero));
            return new CourseStation("Rapid reversals", path.Duration, Floor(-4f), t => new CourseSample { Pivot = path.At(t) });
        }

        private static CourseStation NarrowPassage()
        {
            // A 4-unit square duct that runs forward, then turns right.
            var boxes = new List<CourseBox>
            {
                Box(-3f, 20f, 2f, 2.5f, -12f, 22f), Box(-3f, 20f, -2.5f, -2f, -12f, 22f),
                Box(-2.5f, -2f, -2f, 2f, -12f, 22f), Box(2f, 2.5f, -2f, 2f, -12f, 18f),
                Box(-2f, 20f, -2f, 2f, 22f, 22.5f), Box(2.5f, 20f, -2f, 2f, 17.5f, 18f)
            };
            var path = new Path(
                (0f, Vector3.Zero), (2f, new Vector3(0f, 0f, 16f)), (2.25f, new Vector3(0.4f, 0f, 18.4f)),
                (2.5f, new Vector3(2f, 0f, 20f)), (4.3f, new Vector3(16f, 0f, 20f)), (5f, new Vector3(16f, 0f, 20f)));
            return new CourseStation("Narrow passage", path.Duration, boxes, t => new CourseSample
            {
                Pivot = path.At(t),
                LookRate = t >= 1.9f && t < 2.5f ? new Vector2(150f, 0f) : Vector2.Zero
            });
        }

        private static CourseStation Obstruction()
        {
            // Orbit beside two pillars, then slide under a low ledge.
            var boxes = new List<CourseBox>(Floor(-2f))
            {
                Box(-0.5f, 0.5f, -2f, 6f, -3.5f, -2.5f), Box(3f, 4f, -2f, 6f, -0.5f, 0.5f),
                Box(-6f, 6f, 1f, 1.5f, 8f, 16f)
            };
            var path = new Path((0f, Vector3.Zero), (4f, Vector3.Zero), (6.5f, new Vector3(0f, -0.5f, 12f)),
                (8f, new Vector3(0f, -0.5f, 12f)));
            return new CourseStation("Camera obstruction", path.Duration, boxes, t => new CourseSample
            {
                Pivot = path.At(t),
                LookRate = t < 4f ? new Vector2(90f, 0f) : t > 6.5f && t < 7.5f ? new Vector2(0f, -40f) : Vector2.Zero
            });
        }

        private static CourseStation Hover()
        {
            var path = new Path((0f, new Vector3(0f, 2f, -14f)), (1.2f, Vector3.Zero), (5f, Vector3.Zero));
            return new CourseStation("Hovering", path.Duration, Floor(-1f), t => new CourseSample
            {
                Pivot = path.At(t) + new Vector3(0f, t > 1.2f ? 0.05f * MathF.Sin((t - 1.2f) * 9f) : 0f, 0f),
                LookRate = t > 3f && t < 4f ? new Vector2(0f, 50f) : Vector2.Zero
            });
        }

        private static CourseStation HighSpeed()
        {
            // 24 units per second with a steered bend and a hard stop.
            const float speed = 24f;
            Vector3 entry = new Vector3(0f, 0f, speed * 1.5f);
            const float radius = speed / (60f * MathF.PI / 180f);
            Vector3 At(float t)
            {
                if (t < 1.5f) return new Vector3(0f, 0f, speed * t);
                float turn = MathF.Min(t - 1.5f, 1.5f) * 60f * MathF.PI / 180f;
                Vector3 p = entry + new Vector3(radius * (1f - MathF.Cos(turn)), 0f, radius * MathF.Sin(turn));
                return t > 3f ? p + new Vector3(speed * MathF.Min(t - 3f, 1f), 0f, 0f) : p;
            }

            return new CourseStation("High speed", 5.5f, Floor(-4f, 200f), t => new CourseSample
            {
                Pivot = At(t),
                LookRate = t >= 1.5f && t < 3f ? new Vector2(60f, 0f) : Vector2.Zero
            });
        }

        private static CourseStation TargetTracking()
        {
            // Three staggered targets including one overhead, then one passing over and behind.
            var path = new Path((0f, Vector3.Zero), (1.5f, Vector3.Zero), (2f, new Vector3(0f, 1f, 5f)),
                (3.5f, new Vector3(0f, 1f, 5f)), (4f, new Vector3(0f, 6f, 6f)), (8f, new Vector3(0f, 6f, 6f)));
            var pass = new Path((0f, new Vector3(3f, 7f, 14f)), (0.5f, new Vector3(3f, 7f, 14f)),
                (2.5f, new Vector3(0f, 11f, 0f)), (3f, new Vector3(0f, 7f, -2f)));
            return new CourseStation("Target tracking", path.Duration, Floor(-4f), t => new CourseSample
            {
                Pivot = path.At(t),
                Creatures = new[] { new Vector3(0f, 1f, 8f), new Vector3(0f, 9f, 6f), pass.At(t - 4f) },
                Locked = t < 2f ? 0 : t < 4f ? 1 : t < 7.2f ? 2 : -1,
                Candidate = -1
            });
        }

        private static CourseStation StableHorizon()
        {
            // Push past both pitch limits while spinning, climbing and diving.
            var path = new Path((0f, Vector3.Zero), (2f, new Vector3(0f, 16f, 0f)), (4f, Vector3.Zero),
                (6f, new Vector3(8f, 8f, 8f)));
            return new CourseStation("Stable horizon", path.Duration, Floor(-4f), t => new CourseSample
            {
                Pivot = path.At(t),
                LookRate = new Vector2(180f, t < 1.5f ? 90f : t < 4f ? -90f : 30f)
            });
        }

        private static CourseStation GroundAndTakeOff()
        {
            // Walk, stop and look up, walk on, spring into flight, then dive back to a landing. The floor is at zero
            // and the pivot rides 0.7 above it while he is on his feet.
            var path = new Path(
                (0f, new Vector3(0f, 0.7f, 0f)), (0.5f, new Vector3(0f, 0.7f, 0f)), (2f, new Vector3(0f, 0.7f, 4f)),
                (4.5f, new Vector3(0f, 0.7f, 4f)), (5.5f, new Vector3(0f, 0.7f, 7f)), (6.1f, new Vector3(0f, 6f, 11f)),
                (7f, new Vector3(0f, 7f, 20f)), (8f, new Vector3(0f, 7f, 22f)), (8.6f, new Vector3(0f, 0.7f, 24f)),
                (10f, new Vector3(0f, 0.7f, 24f)));
            return new CourseStation("Ground and take-off", path.Duration, Floor(0f, 80f), t => new CourseSample
            {
                Pivot = path.At(t),
                LookRate = new Vector2(0f, t > 2.2f && t < 3.2f ? 45f : t > 3.5f && t < 4.5f ? -45f : 0f)
            });
        }

        private static CourseStation LockAndSwitch()
        {
            // Lock a creature, close in, circle it at striking range, switch to one behind and above, switch to one
            // that darts past, then let go.
            var first = new Vector3(-2f, 0f, 9f);
            const float range = 3f;
            const float speed = 10f;
            Vector3 Circle(float t) => first + FlightCameraSolver.Direction(180f - speed * t / range / MathF.PI * 180f, 0f) * range;
            Vector3 left = Circle(2f);
            var close = new Path((0f, Vector3.Zero), (1.2f, Vector3.Zero), (1.8f, Circle(0f)));
            var second = new Vector3(8f, 7f, -6f);
            var leave = new Path((0f, left), (0.6f, left), (1.6f, Vector3.Lerp(left, second, 0.75f)), (6f, Vector3.Lerp(left, second, 0.75f)));
            var dart = new Path((0f, new Vector3(-10f, 1f, -8f)), (5.8f, new Vector3(-10f, 1f, -8f)),
                (7f, new Vector3(2f, 3f, -14f)), (8f, new Vector3(14f, 5f, -10f)));
            return new CourseStation("Lock and switch", 8.5f, Floor(-4f), t => new CourseSample
            {
                Pivot = t < 1.8f ? close.At(t) : t < 3.8f ? Circle(t - 1.8f) : leave.At(t - 3.8f),
                Creatures = new[] { first, second, dart.At(t) },
                Locked = t < 0.8f ? -1 : t < 4.2f ? 0 : t < 5.8f ? 1 : t < 8f ? 2 : -1,
                Candidate = t < 0.8f ? 0 : t < 4.2f ? 1 : t < 5.8f ? 2 : -1
            });
        }

        private static CourseBox[] Floor(float top, float size = 60f)
        {
            return new[] { new CourseBox(new Vector3(0f, top - 0.5f, 0f), new Vector3(size, 1f, size)) };
        }

        private static CourseBox Box(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            return new CourseBox(
                new Vector3(x0 + x1, y0 + y1, z0 + z1) * 0.5f, new Vector3(x1 - x0, y1 - y0, z1 - z0));
        }

        /// <summary>Straight lines between timed points. Corners are deliberately abrupt.</summary>
        private sealed class Path
        {
            private readonly (float Time, Vector3 Point)[] keys;

            public Path(params (float, Vector3)[] keys) => this.keys = keys;

            public float Duration => keys[keys.Length - 1].Time;

            public Vector3 At(float time)
            {
                for (int i = 1; i < keys.Length; i++)
                {
                    if (time < keys[i].Time)
                    {
                        float t = (time - keys[i - 1].Time) / (keys[i].Time - keys[i - 1].Time);
                        return Vector3.Lerp(keys[i - 1].Point, keys[i].Point, MathF.Max(t, 0f));
                    }
                }

                return keys[keys.Length - 1].Point;
            }
        }
    }
}
