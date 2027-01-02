using UnityEngine;

namespace Flyboyz.Runtime
{
    // Explicit Resources dependency keeps the URP shader and material in player builds.
    public static class FlightPrimitive
    {
        private static Material shared;
        private static MaterialPropertyBlock paint;

        public static GameObject Make(PrimitiveType type, Color? tint = null)
        {
            if (!shared)
            {
                shared = Resources.Load<Material>("FlyboyzPrimitive");
                if (!shared) throw new System.InvalidOperationException("Missing Resources/FlyboyzPrimitive.mat");
            }
            var part = GameObject.CreatePrimitive(type);
            var surface = part.GetComponent<Renderer>();
            surface.sharedMaterial = shared;
            if (tint.HasValue)
            {
                paint ??= new MaterialPropertyBlock();
                paint.SetColor("_BaseColor", tint.Value);
                paint.SetColor("_Color", tint.Value);
                surface.SetPropertyBlock(paint);
            }
            return part;
        }
    }
}
