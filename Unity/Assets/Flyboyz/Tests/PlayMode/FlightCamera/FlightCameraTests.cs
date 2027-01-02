using System.Collections;
using System.Collections.Generic;
using System.IO;
using Flyboyz.Presentation.FlightCamera;
using Flyboyz.Presentation.FlightCamera.Preview;
using Flyboyz.Presentation.Targeting;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>
    /// Runs the real camera component against Unity physics. Pictures go to Unity/Artifacts/FlightCamera when
    /// a graphics device is available.
    /// </summary>
    public sealed class FlightCameraTests
    {
        private const int World = 1 << 6;
        private readonly List<GameObject> spawned = new List<GameObject>();

        [UnitySetUp]
        public IEnumerator LeaveBootstrap()
        {
            // Bootstrap stays loaded after the tests that use it, and its floor would block these courses.
            Scene bootstrap = SceneManager.GetSceneByName("Bootstrap");
            if (bootstrap.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("FlightCameraTests"));
                yield return SceneManager.UnloadSceneAsync(bootstrap);
            }

            Assert.That(Object.FindObjectsByType<Collider>(FindObjectsInactive.Include), Is.Empty);
        }

        [TearDown]
        public void Clean()
        {
            foreach (GameObject item in spawned)
            {
                Object.DestroyImmediate(item);
            }

            spawned.Clear();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator PreviewCourseKeepsActorVisibleAndCameraOutOfWalls()
        {
            FlightCameraPreview preview = Spawn("Preview").AddComponent<FlightCameraPreview>();
            CourseProbe probe = Spawn("Probe").AddComponent<CourseProbe>();
            probe.Preview = preview;
            preview.Rig.GetComponent<Camera>().aspect = 16f / 9f; // Matches the pictures.

            while (!probe.Finished)
            {
                yield return null;
            }

            Debug.Log(probe.Summary());
            Assert.That(probe.Failures, Is.Empty);
            Assert.That(probe.Frames, Has.All.GreaterThan(30), "Every station must really have played");
        }

        [Test]
        public void GeneratedBoreMeshStopsTheCamera()
        {
            // An inward-facing, non-convex mesh is how the real pipe will be built.
            const int sides = 24;
            const float radius = 2f;
            var vertices = new Vector3[sides * 2];
            var triangles = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                vertices[i * 2] = new Vector3(Mathf.Sin(angle) * radius, -20f, Mathf.Cos(angle) * radius);
                vertices[i * 2 + 1] = vertices[i * 2] + Vector3.up * 40f;
                int a = i * 2, b = a + 1, c = (a + 2) % (sides * 2), d = c + 1;
                triangles.AddRange(new[] { a, b, c, b, d, c });
            }

            GameObject bore = Spawn("Bore");
            bore.layer = 6;
            var collider = bore.AddComponent<MeshCollider>();
            collider.sharedMesh = new Mesh { vertices = vertices, triangles = triangles.ToArray() };
            Physics.SyncTransforms();
            Vector3 probeFrom = Vector3.zero;
            Assert.That(Physics.Raycast(probeFrom, Vector3.forward, 5f, World), "Triangles must face inward");

            FlightCameraRig rig = Rig(out Transform root);
            float widest = 0f;
            foreach (Vector3 offset in new[] { Vector3.zero, new Vector3(1.2f, 0f, 0.4f), new Vector3(-0.9f, 3f, -1.2f) })
            {
                root.position = offset;
                for (int yaw = 0; yaw < 360; yaw += 15)
                {
                    for (int pitch = -80; pitch <= 80; pitch += 20)
                    {
                        rig.Snap(yaw, pitch);
                        Vector3 p = rig.transform.position;
                        widest = Mathf.Max(widest, new Vector2(p.x, p.z).magnitude);
                    }
                }
            }

            Debug.Log($"Bore: widest camera radius {widest:0.000} of {radius}");
            Assert.That(widest, Is.LessThan(radius - 0.2f));
            Assert.That(widest, Is.GreaterThan(1f), "Camera should still use the bore");
        }

        [TestCase(0.3f, 0.2f)]
        [TestCase(0.2f, 0.09f)]
        [TestCase(0.12f, 0.09f)]
        [TestCase(0.03f, 0f)]
        public void PivotPressedAgainstWallNeverPutsCameraThrough(float gap, float required)
        {
            Box(new Vector3(0f, 0f, -1f), new Vector3(40f, 40f, 2f));
            FlightCameraRig rig = Rig(out Transform root);
            root.position = new Vector3(0f, 0f, gap);

            float closest = float.MaxValue;
            for (int yaw = 0; yaw < 360; yaw += 5)
            {
                for (int pitch = -80; pitch <= 80; pitch += 10)
                {
                    rig.Snap(yaw, pitch);
                    closest = Mathf.Min(closest, rig.transform.position.z);
                }
            }

            Debug.Log($"Pivot {gap} from wall: camera gap {closest:0.000}");
            Assert.That(closest, Is.GreaterThan(required));
        }

        [Test]
        public void OnlyWorldGeometryBlocksTheCamera()
        {
            FlightCameraRig rig = Rig(out Transform root);
            rig.Snap(0f);
            float open = Vector3.Distance(rig.transform.position, root.position);

            GameObject wall = Box(new Vector3(0f, 0f, -3f), new Vector3(10f, 10f, 0.5f));
            for (int layer = 7; layer <= 10; layer++)
            {
                wall.layer = layer;
                rig.Snap(0f);
                Assert.That(Vector3.Distance(rig.transform.position, root.position), Is.EqualTo(open).Within(1e-3f),
                    LayerMask.LayerToName(layer) + " must not block");
            }

            wall.layer = 6;
            rig.Snap(0f);
            Assert.That(Vector3.Distance(rig.transform.position, root.position), Is.LessThan(3f));

            wall.GetComponent<Collider>().isTrigger = true;
            rig.Snap(0f);
            Assert.That(Vector3.Distance(rig.transform.position, root.position), Is.EqualTo(open).Within(1e-3f));
        }

        [UnityTest]
        public IEnumerator BootstrapCameraFollowsLooksAndHandsOff()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
            FlightCameraRig rig = Camera.main.GetComponent<FlightCameraRig>();
            Assert.That(rig, Is.Not.Null, "Bootstrap must use the flight camera");
            Transform root = GameObject.Find("/PlayerRoot").transform;
            Transform pivot = root.Find("PresentationRoot/CameraTarget");
            yield return null;
            yield return null;
            Capture(Camera.main, "Bootstrap");
            AssertInView(pivot.position);

            root.position += new Vector3(3f, 1f, 4f);
            for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime)
            {
                yield return null;
            }

            Assert.That(Vector3.Distance(rig.transform.position, pivot.position), Is.EqualTo(5.08f).Within(0.1f));
            AssertInView(pivot.position);

            rig.AddLook(new Vector2(90f, 0f));
            yield return null;
            yield return null;
            Assert.That(Vector3.Dot(rig.PlanarForward, Vector3.right), Is.GreaterThan(0.999f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(rig.transform.eulerAngles.z, 0f)), Is.LessThan(0.01f));

            // The kid is a second root, as agreed in the shared vocabulary.
            Transform kid = Spawn("KidRoot").transform;
            kid.position = new Vector3(-8f, 3f, 2f);
            rig.Follow(kid, kid, 180f);
            Assert.That(Vector3.Distance(rig.transform.position, kid.position), Is.LessThan(5.2f));
            yield return null;
            yield return null;
            AssertInView(kid.position);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator BootstrapFramesTheKidOnTheGround()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
            FlightCameraRig rig = Camera.main.GetComponent<FlightCameraRig>();
            FlightController flight = GameObject.Find("/PlayerRoot").GetComponent<FlightController>();
            Transform pivot = flight.transform.Find("PresentationRoot/CameraTarget");
            yield return null;
            flight.RequestSpawn(new Vector3(0f, 0.5f, 0f));
            yield return Wait(1f);
            Capture(Camera.main, "Ground-stand");
            float standing = Vector3.Distance(rig.transform.position, pivot.position);
            Assert.That(standing, Is.EqualTo(4.1f).Within(0.15f), "Ground tuning must reach the saved scene camera");

            foreach (int pitch in new[] { 25, 50 })
            {
                rig.AddLook(new Vector2(0f, 25f));
                yield return Wait(0.5f);
                Capture(Camera.main, "Ground-up-" + pitch);
                Debug.Log($"Standing, looking up {pitch}: camera {Vector3.Distance(rig.transform.position, pivot.position):0.00} back");
                AssertInView(pivot.position);
                Assert.That(rig.transform.position.y, Is.GreaterThan(0.2f));
            }
        }

        [UnityTest]
        public IEnumerator ActorHidesOnlyWhileTheCameraIsInsideIt()
        {
            FlightCameraRig rig = Rig(out Transform root);
            Renderer shape = GameObject.CreatePrimitive(PrimitiveType.Cube).GetComponent<Renderer>();
            Object.DestroyImmediate(shape.GetComponent<Collider>());
            shape.transform.SetParent(root, false);
            rig.Follow(root, root, 0f);
            Assert.That(shape.forceRenderingOff, Is.False);

            GameObject wall = Box(new Vector3(0f, 0f, -1f), new Vector3(10f, 10f, 1f));
            rig.Snap(0f);
            Assert.That(shape.forceRenderingOff, Is.True, "Backed against a wall");

            Object.DestroyImmediate(wall);
            yield return Wait(1.5f);
            Assert.That(shape.forceRenderingOff, Is.False, "Back in the open");

            Box(new Vector3(0f, 0f, -1f), new Vector3(10f, 10f, 1f));
            rig.Snap(0f);
            rig.enabled = false;
            Assert.That(shape.forceRenderingOff, Is.False, "A disabled camera must not leave him hidden");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator PressedAgainstCeilingKeepsTheActorInView()
        {
            FlightCameraRig rig = Rig(out Transform root);
            Renderer shape = GameObject.CreatePrimitive(PrimitiveType.Cube).GetComponent<Renderer>();
            Object.DestroyImmediate(shape.GetComponent<Collider>());
            shape.transform.SetParent(root, false);
            shape.transform.localScale = Vector3.one * 0.3f;
            Box(new Vector3(0f, 10.5f, 0f), new Vector3(60f, 1f, 60f));

            foreach (int pitch in new[] { -60, -20, 0, 20 })
            {
                // Fly up from open air at cruise speed, stay pressed, then drop away.
                root.position = new Vector3(0f, 4f, 0f);
                rig.Follow(root, root, 0f, pitch);
                float closest = float.MaxValue;
                for (float t = 0f; t < 1.6f; t += Time.unscaledDeltaTime)
                {
                    float y = t < 1f ? Mathf.Min(4f + 10f * t, 9.8f) : 9.8f - 10f * (t - 1f);
                    root.position = new Vector3(0f, y, 0f);
                    yield return null;
                    closest = Mathf.Min(closest, Vector3.Distance(rig.transform.position, root.position));
                    Assert.That(shape.forceRenderingOff, Is.False, $"Hidden at pitch {pitch}, {t:0.00} s");
                    Assert.That(rig.transform.position.y, Is.LessThan(9.8f), "Camera stays clear of the ceiling");
                }

                Debug.Log($"Ceiling, view {pitch}: closest {closest:0.00}");
                Assert.That(closest, Is.GreaterThan(3.5f));
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator BootstrapTubeKeepsTheKidInView()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
            FlightCameraRig rig = Camera.main.GetComponent<FlightCameraRig>();
            FlightController flight = GameObject.Find("/PlayerRoot").GetComponent<FlightController>();
            Transform pivot = flight.transform.Find("PresentationRoot/CameraTarget");
            yield return null;

            // The tube's floor is at 1 and its roof at 5. Start just clear of the roof.
            var capsule = flight.GetComponent<CharacterController>();
            float underRoof = 5f - capsule.center.y - capsule.height * .5f - capsule.skinWidth - .005f;
            foreach (var (name, height, look) in new[] { ("Tube-ceiling-level", underRoof, 0f), ("Tube-down", 2f, -80f) })
            {
                flight.RequestSpawn(new Vector3(0f, height, 30f));
                yield return Wait(0.3f);
                rig.AddLook(new Vector2(0f, look));
                yield return Wait(0.7f);
                Capture(Camera.main, name);
                float back = Vector3.Distance(rig.transform.position, pivot.position);
                float pitch = -Mathf.DeltaAngle(0f, rig.transform.eulerAngles.x);
                Debug.Log($"{name}: kid at {flight.transform.position}, camera {back:0.00} back, view {pitch:0}");
                AssertInView(pivot.position);
                Assert.That(back, Is.GreaterThan(3f));
                Assert.That(rig.SubjectVisibility, Is.EqualTo(1f));
            }
        }

        [UnityTest]
        public IEnumerator MarkerFollowsTheLockedTargetAndPointsToItOffScreen()
        {
            FlightCameraRig rig = Rig(out Transform root);
            Camera view = rig.GetComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Color.red;
            view.aspect = 16f / 9f;
            TargetMarker marker = rig.gameObject.AddComponent<TargetMarker>();
            Transform near = Spawn("Near").transform;
            Transform behind = Spawn("Behind").transform;
            near.position = new Vector3(3f, 2f, 10f);
            behind.position = new Vector3(-12f, 0f, -14f);
            Mesh drawn = rig.GetComponentInChildren<MeshFilter>().sharedMesh;

            yield return Wait(0.1f);
            Assert.That(drawn.vertexCount, Is.Zero, "Nothing targeted");

            marker.SetLocked(near);
            yield return Wait(0.3f);
            drawn.RecalculateBounds();
            Vector3 middle = view.WorldToViewportPoint(rig.transform.TransformPoint(drawn.bounds.center));
            Vector3 expected = view.WorldToViewportPoint(near.position);
            Assert.That(Vector2.Distance(middle, expected), Is.LessThan(0.01f));
            AssertMarked(view, expected, "Marker-locked");

            float FillAlpha()
            {
                float strongest = 0f;
                foreach (Color color in drawn.colors)
                {
                    strongest = Mathf.Max(strongest, color.g > 0.5f ? color.a : 0f);
                }

                return strongest;
            }

            Assert.That(FillAlpha(), Is.EqualTo(1f).Within(0.02f));
            marker.SetLocked(near, 0.5f, inReach: false);
            yield return null;
            Assert.That(FillAlpha(), Is.InRange(0.3f, 0.8f), "fainter when a strike cannot reach");
            Capture(view, "Marker-far");

            marker.SetLocked(behind);
            marker.SetCandidate(near);
            yield return Wait(0.3f);
            AssertMarked(view, new Vector2(0.07f, 0.47f), "Marker-arrow");

            marker.SetCandidate(null);
            rig.TrackTarget = behind;
            yield return Wait(1.5f);
            Assert.That(view.WorldToViewportPoint(behind.position).z, Is.GreaterThan(0f));
            Vector3 line = behind.position - root.position;
            Assert.That(Vector3.Angle(rig.PlanarForward, new Vector3(line.x, 0f, line.z)), Is.LessThan(1f));
            Assert.That(rig.AimPitch, Is.EqualTo(0f).Within(0.5f), "Forward must fly along the line to the target");

            Object.DestroyImmediate(behind.gameObject);
            yield return null;
            yield return null;
            Assert.That(drawn.vertexCount, Is.Zero, "A destroyed target leaves no marker");

            // Four arrowheads close in on an attacker in view, and two point to one out of view. Each is an
            // outline and a fill of four corners.
            near.position = rig.transform.TransformPoint(0f, 0f, 6f);
            marker.SetThreat(near, 0.5f, 1f);
            yield return null;
            Assert.That(drawn.vertexCount, Is.EqualTo(32));
            drawn.RecalculateBounds();
            float wide = drawn.bounds.size.x;
            Capture(view, "Marker-threat-far");
            marker.SetThreat(near, 0.5f, 0f, parryNow: true);
            yield return null;
            drawn.RecalculateBounds();
            Assert.That(drawn.bounds.size.x, Is.LessThan(wide), "the warning closes in");
            Capture(view, "Marker-threat-parry");
            near.position = rig.transform.TransformPoint(-3f, 1f, -2f);
            marker.SetThreat(near, 0.5f, 0.5f);
            yield return null;
            Assert.That(drawn.vertexCount, Is.EqualTo(16));
            Capture(view, "Marker-threat-away");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator LockedAgainstAWallKeepsBothInView([Values(8f, 12f)] float high)
        {
            // A plain fighting room, 12 units across.
            Box(new Vector3(0f, -0.5f, 0f), new Vector3(14f, 1f, 14f));
            Box(new Vector3(0f, high + 0.5f, 0f), new Vector3(14f, 1f, 14f));
            foreach (float side in new[] { -6.5f, 6.5f })
            {
                Box(new Vector3(side, high * 0.5f, 0f), new Vector3(1f, high, 14f));
                Box(new Vector3(0f, high * 0.5f, side), new Vector3(14f, high, 1f));
            }

            var light = Spawn("Light").AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 30f;
            light.intensity = 30f;
            light.transform.position = new Vector3(0f, high - 1f, 0f);
            FlightCameraRig rig = Rig(out Transform root);
            Camera view = rig.GetComponent<Camera>();
            view.nearClipPlane = 0.1f;
            view.aspect = 16f / 9f;
            TargetMarker marker = rig.gameObject.AddComponent<TargetMarker>();
            Transform body = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.SetParent(root, false);
            body.localScale = new Vector3(0.5f, 0.5f, 1f);
            Transform target = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            spawned.Add(target.gameObject);
            Object.DestroyImmediate(target.GetComponent<Collider>());
            marker.SetLocked(target);
            body.GetComponent<Renderer>().material.color = new Color(0.2f, 0.45f, 0.9f);
            target.GetComponent<Renderer>().material.color = new Color(0.8f, 0.2f, 0.15f);

            int place = 0;
            foreach (var (from, to, creature) in new[]
            {
                (new Vector3(0f, 2f, 0f), new Vector3(0f, 2f, -5.5f), new Vector3(0f, 2f, 1f)), // Back to the wall
                (new Vector3(3f, 2f, -2f), new Vector3(5.5f, 2f, -2f), new Vector3(5f, 2.5f, 4f)), // Wall beside him
                (new Vector3(3f, 3f, -3f), new Vector3(5.5f, 3f, -5.5f), new Vector3(1f, 2f, 0f)) // Corner
            })
            {
                root.position = from;
                target.position = creature;
                Vector3 line = creature - from;
                rig.Follow(root, root, Mathf.Atan2(line.x, line.z) * Mathf.Rad2Deg);
                rig.TrackTarget = target;
                yield return Wait(0.5f);
                for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime)
                {
                    root.position = Vector3.MoveTowards(root.position, to, 10f * Time.unscaledDeltaTime);
                    yield return null;
                    Assert.That(Physics.CheckSphere(rig.transform.position, 0.2f, World), Is.False, "camera in a wall");
                }

                Capture(view, $"Wall-{high}-{place++}");
                float back = Vector3.Distance(rig.transform.position, root.position);
                Vector3 him = view.WorldToViewportPoint(root.position), it = view.WorldToViewportPoint(target.position);
                Debug.Log($"Room {high} high, place {place}: camera {back:0.00} back, him {him}, creature {it}");
                Assert.That(back, Is.GreaterThan(2.5f));
                Assert.That(rig.SubjectVisibility, Is.EqualTo(1f));
                foreach (Vector3 at in new[] { him, it })
                {
                    Assert.That(at.z, Is.GreaterThan(0f));
                    Assert.That(at.x, Is.InRange(0.03f, 0.97f));
                    Assert.That(at.y, Is.InRange(0.03f, 0.97f));
                }
            }
        }

        private static void AssertMarked(Camera view, Vector2 expected, string name)
        {
            Texture2D picture = Capture(view, name, keep: true);
            if (picture == null)
            {
                return;
            }

            // The background is red, so cyan can only be the marker, and its middle must sit on the target.
            var sum = Vector2.zero;
            int count = 0;
            for (int y = 0; y < picture.height; y++)
            {
                for (int x = 0; x < picture.width; x++)
                {
                    Color c = picture.GetPixel(x, y);
                    if (c.r < 0.5f && c.g > 0.6f && c.b > 0.6f)
                    {
                        sum += new Vector2(x, y);
                        count++;
                    }
                }
            }

            Object.DestroyImmediate(picture);
            Assert.That(count, Is.GreaterThan(20), name + " must be drawn");
            Vector2 center = sum / count / new Vector2(960f, 540f);
            Assert.That(Vector2.Distance(center, expected), Is.LessThan(0.06f), $"{name} is at {center}");
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                yield return null;
            }
        }

        private static void AssertInView(Vector3 point)
        {
            Vector3 view = Camera.main.WorldToViewportPoint(point);
            Assert.That(view.z, Is.GreaterThan(0f));
            Assert.That(view.x, Is.InRange(0.1f, 0.9f));
            Assert.That(view.y, Is.InRange(0.1f, 0.9f));
        }

        private FlightCameraRig Rig(out Transform root)
        {
            root = Spawn("PlayerRoot").transform;
            FlightCameraRig rig = Spawn("Camera").AddComponent<FlightCameraRig>();
            rig.Follow(root, root, 0f);
            return rig;
        }

        private GameObject Box(Vector3 center, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spawned.Add(box);
            box.layer = 6;
            box.transform.position = center;
            box.transform.localScale = size;
            Physics.SyncTransforms();
            return box;
        }

        private GameObject Spawn(string name)
        {
            var item = new GameObject(name);
            spawned.Add(item);
            return item;
        }

        private static Texture2D Capture(Camera view, string name, bool keep = false)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return null;
            }

            string folder = Path.Combine(Application.dataPath, "../Artifacts/FlightCamera");
            Directory.CreateDirectory(folder);
            var target = new RenderTexture(960, 540, 24);
            RenderTexture previousTarget = view.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(960, 540, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
            view.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            target.Release();
            Object.DestroyImmediate(target);
            if (keep)
            {
                return picture;
            }

            Object.DestroyImmediate(picture);
            return null;
        }

        /// <summary>Checks after the camera's LateUpdate, when the frame is final.</summary>
        [DefaultExecutionOrder(2000)]
        private sealed class CourseProbe : MonoBehaviour
        {
            private static readonly int Count = FlightCameraCourse.Stations.Count;

            // Two moments per station: where it is hardest and where it settles.
            private static readonly float[,] Moments =
            {
                { 2.5f, 5.4f }, { 1.6f, 4.3f }, { 2.25f, 3.5f }, { 0.75f, 6.2f },
                { 2.5f, 4.8f }, { 1.4f, 2.9f }, { 3.3f, 5.5f }, { 1.7f, 4.5f },
                { 1.8f, 3.3f }, { 2.6f, 4.4f }
            };

            public readonly List<string> Failures = new List<string>();
            public readonly int[] Frames = new int[Count];
            private readonly float[] closest = new float[Count];
            private readonly float[] edge = new float[Count];
            private readonly int[] taken = new int[Count];
            private readonly HashSet<string> seen = new HashSet<string>();
            private int last = -1;

            public FlightCameraPreview Preview { get; set; }

            public bool Finished { get; private set; }

            public string Summary()
            {
                var lines = new System.Text.StringBuilder("Flight camera course in Unity:");
                for (int i = 0; i < Count; i++)
                {
                    lines.Append($"\n{FlightCameraCourse.Stations[i].Name}: {Frames[i]} frames, closest {closest[i]:0.00}, screen edge {edge[i]:0.00}");
                }

                return lines.ToString();
            }

            private void LateUpdate()
            {
                int station = Preview.Station;
                if (Finished || station < last)
                {
                    Finished = true;
                    return;
                }

                if (station != last)
                {
                    last = station;
                    closest[station] = float.MaxValue;
                    float pitch = Mathf.DeltaAngle(0f, Preview.Rig.transform.eulerAngles.x);
                    Expect(Mathf.Abs(pitch) < 2f, $"starts tilted by {pitch:0}");
                }

                Frames[station]++;
                Transform eye = Preview.Rig.transform;
                Vector3 pivot = Preview.Pivot.position;
                Expect(!Physics.CheckSphere(eye.position, 0.22f, World), "camera touches a wall");
                Expect(!Physics.Linecast(pivot, eye.position, World), "wall between camera and actor");
                Expect(Mathf.Abs(eye.right.y) < 1e-3f && eye.up.y > 0f, "horizon tilted");

                // Measured at 16:9 whatever size the test window has.
                Vector3 local = eye.InverseTransformPoint(pivot);
                closest[station] = Mathf.Min(closest[station], local.magnitude);
                Expect(local.z > 0.5f, "camera inside the actor");
                if (local.z > 0.5f)
                {
                    float half = Mathf.Tan(eye.GetComponent<Camera>().fieldOfView * Mathf.Deg2Rad * 0.5f) * local.z;
                    float offset = Mathf.Max(Mathf.Abs(local.x) / (half * 16f / 9f), Mathf.Abs(local.y) / half);
                    Expect(offset < 0.8f, "actor leaves the frame");
                    edge[station] = Mathf.Max(edge[station], offset);
                }

                if (taken[station] < 2 && Preview.StationTime >= Moments[station, taken[station]])
                {
                    taken[station]++;
                    Capture(eye.GetComponent<Camera>(), $"{station}-{taken[station]}");
                }
            }

            private void Expect(bool passed, string failure)
            {
                // Keep the first of each kind per station, so one station cannot hide another.
                if (!passed && seen.Add(last + failure))
                {
                    Failures.Add($"{FlightCameraCourse.Stations[last].Name} at {Preview.StationTime:0.00}: {failure}");
                }
            }
        }
    }
}
