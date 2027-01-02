using System;
using System.Numerics;

namespace Flyboyz.Presentation.Targeting
{
    public struct MarkerPlacement
    {
        /// <summary>False when the creature is outside the frame, so an edge arrow should point to it.</summary>
        public bool Visible;

        /// <summary>Distance from the screen centre, right and up, in half screen heights.</summary>
        public Vector2 Position;

        /// <summary>Half width of the marker in half screen heights.</summary>
        public float Size;

        /// <summary>Unit direction from the screen centre toward the creature.</summary>
        public Vector2 Direction;
    }

    /// <summary>Places a target marker on screen without engine references.</summary>
    public static class TargetMarkerLayout
    {
        private const float MinSize = 0.045f;
        private const float MaxSize = 0.5f;
        private const float Padding = 1.25f;
        private const float VisibleEdge = 0.95f;
        private const float ArrowEdge = 0.86f;

        /// <param name="local">The creature relative to the camera: right, up, forward.</param>
        public static MarkerPlacement Place(Vector3 local, float radius, float verticalFieldOfView, float aspect)
        {
            float half = MathF.Tan(verticalFieldOfView * MathF.PI / 360f);
            var placement = new MarkerPlacement { Size = MinSize };
            var flat = new Vector2(local.X, local.Y);
            if (local.Z > 0.05f)
            {
                Vector2 position = flat / (local.Z * half);
                placement.Size = Math.Clamp(radius * Padding / (local.Z * half), MinSize, MaxSize);
                if (MathF.Abs(position.X) <= VisibleEdge * aspect && MathF.Abs(position.Y) <= VisibleEdge)
                {
                    placement.Visible = true;
                    placement.Position = position;
                    placement.Direction = Vector2.UnitY;
                    return placement;
                }
            }

            // Sideways offset keeps its sign behind the camera, unlike the projected position. Straight behind has
            // no side, so point down, toward the camera.
            float length = flat.Length();
            Vector2 direction = length > 1e-3f ? flat / length : -Vector2.UnitY;
            float reach = MathF.Min(
                ArrowEdge * aspect / MathF.Max(MathF.Abs(direction.X), 1e-4f),
                ArrowEdge / MathF.Max(MathF.Abs(direction.Y), 1e-4f));
            placement.Position = direction * reach;
            placement.Direction = direction;
            return placement;
        }
    }
}
