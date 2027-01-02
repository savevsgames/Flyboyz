using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using NVector3 = System.Numerics.Vector3;

namespace Flyboyz.Presentation.Targeting
{
    /// <summary>
    /// Draws corner brackets on the locked target, a small pointer above the next choice, and an arrow at the screen
    /// edge when either is out of view. The reticle at the centre opens when a creature can be locked.
    /// Marks are full on what a strike would reach from here, and small and faint on what is too far.
    /// Arrowheads close in on a creature about to attack, or point to it from the screen edge.
    /// Add it to the camera. It only draws: Combat decides what is targeted.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1100)] // After FlightCameraRig has placed the camera.
    [RequireComponent(typeof(Camera))]
    public sealed class TargetMarker : MonoBehaviour
    {
        // Lengths are in half screen heights, so the marker looks the same at any resolution or field of view.
        private const float Line = 0.006f;
        private const float Outline = 0.005f;
        private const float PointerSize = 0.034f;
        private const float ArrowSize = 0.05f;
        private const float PulseTime = 0.15f;
        private const float PulseScale = 1.6f;
        private const float ReticleDot = 0.005f;
        private const float ReticleGap = 0.018f;
        private const float ReticleOpenGap = 0.032f;
        private const float ReticleTick = 0.016f;
        private const float ReticleTime = 0.08f;
        private const float FarAlpha = 0.6f;
        private const float FarArm = 0.35f;
        private const float ThreatSize = 0.05f;
        private const float ThreatReach = 0.3f;
        private const float ParryScale = 1.4f;

        // Just past the near plane. The shader ignores depth, so nothing can cover it.
        private const float Depth = 1f;

        [SerializeField] private Color lockColor = new Color(0.1f, 0.95f, 1f);
        [SerializeField] private Color candidateColor = new Color(0.95f, 0.95f, 0.9f);
        [SerializeField] private Color reticleColor = new Color(0.95f, 0.95f, 0.9f, 0.55f);
        [SerializeField] private Color threatColor = new Color(0.92f, 0f, 0.22f);
        [SerializeField] private Color parryColor = Color.white;
        [SerializeField] private Color outlineColor = new Color(0.05f, 0.04f, 0.03f, 0.85f);

        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> triangles = new List<int>();
        private Transform locked;
        private Transform candidate;
        private float lockedRadius;
        private float candidateRadius;
        private float sinceLock;
        private bool reticleShown;
        private bool reticleReady;
        private bool reticleReach;
        private float reticleLit;
        private bool lockedReach;
        private bool candidateReach;
        private float reticleOpen;
        private float threatRadius;
        private float threatLeft;
        private float halfHeight;
        private Camera view;
        private GameObject drawing;
        private Mesh mesh;
        private Material material;

        /// <summary>Mark the current target, or null for none. Radius is the creature's rough size in units.</summary>
        public void SetLocked(Transform target, float radius = 0.5f, bool inReach = true)
        {
            if (target != locked)
            {
                sinceLock = 0f;
            }

            locked = target;
            lockedRadius = radius;
            lockedReach = inReach;
        }

        /// <summary>Mark what a lock or switch would choose next, or null for none.</summary>
        public void SetCandidate(Transform target, float radius = 0.5f, bool inReach = true)
        {
            candidate = target;
            candidateRadius = radius;
            candidateReach = inReach;
        }

        /// <summary>Show where the view aims. Ready opens it: a creature can be locked. InReach lights it: a strike would reach.</summary>
        public void SetReticle(bool shown, bool ready, bool inReach = true)
        {
            reticleShown = shown;
            reticleReady = ready;
            reticleReach = ready && inReach;
        }

        /// <summary>The creature shown as about to attack, or null.</summary>
        public Transform Threat { get; private set; }

        /// <summary>True while the warning says that a parry would work now.</summary>
        public bool ParryNow { get; private set; }

        /// <summary>
        /// Warn of an attack, or null for none. Left falls from 1 to 0 at the moment of contact. ParryNow makes the
        /// warning larger and white.
        /// </summary>
        public void SetThreat(Transform attacker, float radius = 0.5f, float left = 0f, bool parryNow = false)
        {
            Threat = attacker;
            threatRadius = radius;
            threatLeft = Mathf.Clamp01(left);
            ParryNow = attacker != null && parryNow;
        }

        private void OnEnable()
        {
            view = GetComponent<Camera>();
            mesh = new Mesh { name = "TargetMarker", hideFlags = HideFlags.HideAndDontSave };
            mesh.MarkDynamic();
            material = new Material(Resources.Load<Shader>("TargetMarker")) { hideFlags = HideFlags.HideAndDontSave };

            drawing = new GameObject("TargetMarkerDrawing") { layer = gameObject.layer, hideFlags = HideFlags.DontSave };
            drawing.transform.SetParent(transform, false);
            drawing.AddComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = drawing.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private void OnDisable()
        {
            Destroy(drawing);
            Destroy(mesh);
            Destroy(material);
        }

        private void LateUpdate()
        {
            vertices.Clear();
            colors.Clear();
            triangles.Clear();
            halfHeight = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * 0.5f) * Depth;
            sinceLock += Time.unscaledDeltaTime;

            if (candidate != null && candidate != locked && candidate != Threat)
            {
                MarkerPlacement place = Place(candidate, candidateRadius);
                Vector2 at = ToUnity(place.Position);
                Color color = Faded(candidateColor, candidateReach);
                if (place.Visible)
                {
                    Triangle(at + Vector2.up * (place.Size + PointerSize * 2f), Vector2.down, PointerSize, color);
                }
                else
                {
                    Triangle(at, ToUnity(place.Direction), PointerSize, color);
                }
            }

            if (locked != null)
            {
                MarkerPlacement place = Place(locked, lockedRadius);
                Vector2 at = ToUnity(place.Position);
                float pulse = Mathf.Lerp(PulseScale, 1f, sinceLock / PulseTime);
                if (place.Visible)
                {
                    Brackets(at, place.Size * pulse);
                }
                else if (locked != Threat)
                {
                    Triangle(at, ToUnity(place.Direction), ArrowSize * pulse, Faded(lockColor, lockedReach));
                }
            }

            if (Threat != null)
            {
                Warn(Place(Threat, threatRadius));
            }

            reticleOpen = Mathf.MoveTowards(reticleOpen, reticleReady ? 1f : 0f, Time.unscaledDeltaTime / ReticleTime);
            reticleLit = Mathf.MoveTowards(reticleLit, reticleReach ? 1f : 0f, Time.unscaledDeltaTime / ReticleTime);
            if (reticleShown)
            {
                Reticle();
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
        }

        private MarkerPlacement Place(Transform target, float radius)
        {
            // Not InverseTransformPoint, which a scaled parent would distort.
            Vector3 local = Quaternion.Inverse(transform.rotation) * (target.position - transform.position);
            return TargetMarkerLayout.Place(new NVector3(local.x, local.y, local.z), radius, view.fieldOfView, view.aspect);
        }

        private void Warn(MarkerPlacement place)
        {
            Vector2 at = ToUnity(place.Position);
            Color color = ParryNow ? parryColor : threatColor;
            float size = ThreatSize * (ParryNow ? ParryScale : 1f);
            float gap = ThreatReach * threatLeft;
            if (!place.Visible)
            {
                // Two arrowheads at the edge, the inner one catching up with the outer one at contact.
                Vector2 way = ToUnity(place.Direction);
                Triangle(at, way, ArrowSize * 1.3f, color);
                Triangle(at - way * (ArrowSize * 1.3f + gap), way, ArrowSize, color);
                return;
            }

            for (int i = 0; i < 4; i++)
            {
                // Above, below and beside it, clear of the lock's corners. The tips reach its edge at contact.
                Vector2 away = i < 2 ? new Vector2(i * 2 - 1, 0f) : new Vector2(0f, i * 2 - 5);
                Triangle(at + away * (place.Size + gap + size * 1.4f), -away, size, color);
            }
        }

        private void Reticle()
        {
            Color fill = Color.Lerp(reticleColor, lockColor, reticleLit);
            float gap = Mathf.Lerp(ReticleGap, ReticleOpenGap, reticleOpen);
            for (int pass = 0; pass < 2; pass++)
            {
                float grow = pass == 0 ? Outline * 0.7f : 0f;
                Color color = pass == 0 ? outlineColor : fill;
                color.a = pass == 0 ? outlineColor.a * fill.a : fill.a;
                Bar(Vector2.one * -(ReticleDot + grow), Vector2.one * (ReticleDot + grow), color);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 along = i < 2 ? new Vector2(i * 2 - 1, 0f) : new Vector2(0f, i * 2 - 5);
                    Vector2 across = new Vector2(along.y, along.x) * (Line * 0.6f + grow);
                    Bar(along * (gap - grow) - across, along * (gap + ReticleTick + grow) + across, color);
                }
            }
        }

        private void Brackets(Vector2 center, float size)
        {
            float arm = Mathf.Max(size * 0.45f, 0.02f) * (lockedReach ? 1f : FarArm);
            for (int pass = 0; pass < 2; pass++)
            {
                float grow = pass == 0 ? Outline : 0f;
                Color color = Faded(pass == 0 ? outlineColor : lockColor, lockedReach);
                for (int i = 0; i < 4; i++)
                {
                    // Two bars per corner that meet without overlapping, so a see-through outline stays even.
                    var side = new Vector2(i % 2 == 0 ? -1f : 1f, i < 2 ? -1f : 1f);
                    Vector2 corner = center + side * size;
                    Bar(corner + side * (Line + grow), corner - side * Line + new Vector2(-side.x * (arm + grow), -side.y * grow), color);
                    Bar(corner + new Vector2(side.x * (Line + grow), -side.y * (Line + grow)),
                        corner + new Vector2(-side.x * (Line + grow), -side.y * (Line + arm + grow)), color);
                }
            }
        }

        private static Color Faded(Color color, bool inReach)
        {
            color.a *= inReach ? 1f : FarAlpha;
            return color;
        }

        private void Bar(Vector2 a, Vector2 b, Color color)
        {
            Quad(a, new Vector2(a.x, b.y), b, new Vector2(b.x, a.y), color);
        }

        private void Triangle(Vector2 center, Vector2 direction, float size, Color color)
        {
            var across = new Vector2(-direction.y, direction.x);
            for (int pass = 0; pass < 2; pass++)
            {
                // Long and narrow, so the point cannot be mistaken for a corner. The outline keeps an even width.
                float grow = pass == 0 ? Outline : 0f;
                Vector2 tip = center + direction * (size * 1.4f + grow * 3.5f);
                Vector2 back = center - direction * (size * 0.7f + grow);
                Vector2 left = back + across * (size * 0.6f + grow * 1.5f);
                Vector2 right = back - across * (size * 0.6f + grow * 1.5f);
                Color edge = outlineColor;
                edge.a *= color.a;
                Quad(tip, left, right, right, pass == 0 ? edge : color);
            }
        }

        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int first = vertices.Count;
            vertices.Add(Point(a));
            vertices.Add(Point(b));
            vertices.Add(Point(c));
            vertices.Add(Point(d));
            Color linear = color.linear;
            for (int i = 0; i < 4; i++)
            {
                colors.Add(linear);
            }

            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
            triangles.Add(first);
            triangles.Add(first + 2);
            triangles.Add(first + 3);
        }

        private Vector3 Point(Vector2 p) => new Vector3(p.x * halfHeight, p.y * halfHeight, Depth);

        private static Vector2 ToUnity(System.Numerics.Vector2 v) => new Vector2(v.X, v.Y);
    }
}
