using System.Collections.Generic;
using Flyboyz.Runtime;
using UnityEngine;
using UnityEngine.Rendering;

namespace Flyboyz.Presentation.Stamina
{
    /// <summary>
    /// Draws the fast-flight stamina as a curved bar beside the kid, inside the area the speed effect keeps sharp.
    /// It appears when he spends stamina and fades once the bar is full. While he is too tired to boost the fill is
    /// thin and red, on a dark red track.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1100)] // After FlightCameraRig has placed the camera.
    [RequireComponent(typeof(Camera))]
    public sealed class StaminaMeter : MonoBehaviour
    {
        private const float WorldRadius = 1f; // The speed effect is clear to 1.1 units from him.
        private const float ArcDegrees = 70f;
        private const int Segments = 24;
        private const float FadeInTime = 0.08f;
        private const float FadeOutTime = 0.3f;

        // These are in half screen heights, so the bar reads the same at any resolution or field of view.
        private const float MinRadius = 0.16f;
        private const float MaxRadius = 0.45f;
        private const float Thickness = 0.011f;
        private const float TiredThickness = 0.005f;
        private const float Border = 0.006f;
        private const float Edge = 0.05f;

        private const float Depth = 1f; // Past the near plane. The shader ignores depth, so nothing covers the bar.

        [SerializeField] private FlightController flight;
        [SerializeField, Tooltip("Centre of the curve. Normally CameraTarget.")] private Transform subject;
        [SerializeField] private Color readyColor = new Color(1f, 0.78f, 0.2f);
        [SerializeField] private Color tiredColor = new Color(0.95f, 0.25f, 0.15f);
        [SerializeField] private Color trackColor = new Color(0.05f, 0.04f, 0.03f, 0.75f);
        [SerializeField] private Color tiredTrackColor = new Color(0.38f, 0.05f, 0.04f, 0.85f);
        [SerializeField, Tooltip("Seconds the full bar stays before it fades.")] private float fullDelay = 0.4f;

        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> triangles = new List<int>();
        private Camera view;
        private GameObject drawing;
        private Mesh mesh;
        private Material material;
        private float sinceSpent;

        /// <summary>How solid the bar is now, from 0 (hidden) to 1.</summary>
        public float Opacity { get; private set; }

        private void OnEnable()
        {
            if (flight == null || subject == null)
            {
                Debug.LogError("StaminaMeter needs a flight controller and a subject.", this);
                enabled = false;
                return;
            }

            view = GetComponent<Camera>();
            mesh = new Mesh { name = "StaminaMeter", hideFlags = HideFlags.HideAndDontSave };
            mesh.MarkDynamic();

            // The target marker's shader: plain vertex colour over everything.
            material = new Material(Resources.Load<Shader>("TargetMarker")) { hideFlags = HideFlags.HideAndDontSave };

            drawing = new GameObject("StaminaMeterDrawing") { layer = gameObject.layer, hideFlags = HideFlags.DontSave };
            drawing.transform.SetParent(transform, false);
            drawing.AddComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = drawing.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            flight.PoseReset += Hide;
            Hide();
        }

        private void OnDisable()
        {
            if (drawing == null)
            {
                return;
            }

            flight.PoseReset -= Hide;
            Destroy(drawing);
            Destroy(mesh);
            Destroy(material);
        }

        private void LateUpdate()
        {
            // Unscaled, so the bar fades at the same pace when Fly Time slows the world.
            sinceSpent = flight.Stamina < 1f ? 0f : sinceSpent + Time.unscaledDeltaTime;
            bool show = sinceSpent < fullDelay;
            Opacity = Mathf.MoveTowards(
                Opacity, show ? 1f : 0f, Time.unscaledDeltaTime / (show ? FadeInTime : FadeOutTime));

            // Not InverseTransformPoint, which a scaled parent would distort.
            Vector3 local = Quaternion.Inverse(transform.rotation) * (subject.position - transform.position);
            if (local.sqrMagnitude < 0.36f)
            {
                local = Vector3.forward * 2f; // In first person he has no place on screen, so curve round the middle.
            }

            bool visible = Opacity > 0f && local.z > 0.3f;
            drawing.SetActive(visible);
            if (visible)
            {
                Draw(local);
            }
        }

        private void Hide()
        {
            sinceSpent = fullDelay; // A new start has a full bar, so there is nothing to show.
            Opacity = 0f;
            drawing.SetActive(false);
        }

        private void Draw(Vector3 local)
        {
            vertices.Clear();
            colors.Clear();
            triangles.Clear();

            float halfHeight = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * 0.5f);
            float radius = Mathf.Clamp(WorldRadius / (local.z * halfHeight), MinRadius, MaxRadius);
            Vector2 center = new Vector2(local.x, local.y) / (local.z * halfHeight);

            // Keep the whole bar on screen when the camera cuts him off.
            float right = view.aspect - Edge - radius;
            float tall = 1f - Edge - radius * Mathf.Sin(ArcDegrees * 0.5f * Mathf.Deg2Rad);
            center.x = Mathf.Min(center.x, right);
            center.y = Mathf.Clamp(center.y, -tall, tall);

            bool ready = flight.CanBoost;
            float border = Border / radius * Mathf.Rad2Deg;
            Arc(center, radius, Thickness + Border, -border, ArcDegrees + border,
                ready ? trackColor : tiredTrackColor);
            Arc(center, radius, ready ? Thickness : TiredThickness, 0f, ArcDegrees * flight.Stamina,
                ready ? readyColor : tiredColor);

            for (int i = 0; i < vertices.Count; i++)
            {
                vertices[i] = new Vector3(vertices[i].x * halfHeight, vertices[i].y * halfHeight, 1f) * Depth;
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
        }

        /// <summary>Part of the curve on his right. Degrees run from the bottom of the bar to the top.</summary>
        private void Arc(Vector2 center, float radius, float halfWidth, float from, float to, Color color)
        {
            Color linear = color.linear;
            linear.a *= Opacity;
            for (int i = 0; i <= Segments; i++)
            {
                float angle = (Mathf.Lerp(from, to, i / (float)Segments) - ArcDegrees * 0.5f) * Mathf.Deg2Rad;
                var outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                int first = vertices.Count;
                vertices.Add(center + outward * (radius - halfWidth));
                vertices.Add(center + outward * (radius + halfWidth));
                colors.Add(linear);
                colors.Add(linear);
                if (i == 0)
                {
                    continue;
                }

                triangles.Add(first - 2);
                triangles.Add(first - 1);
                triangles.Add(first + 1);
                triangles.Add(first - 2);
                triangles.Add(first + 1);
                triangles.Add(first);
            }
        }
    }
}
