using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Flyboyz.Presentation.Flight;
using Flyboyz.Presentation.SpeedEffect;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>Flies Bootstrap at cruise and boost and checks when the speed effect shows.</summary>
    public sealed class SpeedEffectTests
    {
        private FlightController flight;
        private SpeedEffectDriver effect;

        [UnitySetUp]
        public IEnumerator LoadBootstrap()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
            flight = GameObject.Find("/PlayerRoot").GetComponent<FlightController>();
            flight.GetComponent<FlightInputDriver>().enabled = false; // the test steers
            effect = Camera.main.GetComponent<SpeedEffectDriver>();
            Assert.That(effect, Is.Not.Null, "The Main Camera needs a SpeedEffectDriver");
            flight.RequestSpawn(new Vector3(-25f, 12f, 60f));
            yield return Fly(0.3f, 0f, false);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ShowsAtBoostAndClearsAfterBraking()
        {
            yield return Fly(0.8f, 1f, false);
            Assert.That(effect.Amount, Is.Zero, "cruise");
            yield return Fly(0.8f, 1f, true);
            Assert.That(effect.Amount, Is.GreaterThan(0.95f), "boost");
            yield return Fly(1f, 0f, false);
            Assert.That(effect.Amount, Is.Zero, "after braking");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator RespawnClearsItAtOnce()
        {
            yield return Fly(0.8f, 1f, true);
            float atReset = -1f;
            flight.PoseReset += () => atReset = effect.Amount;
            flight.RequestSpawn(new Vector3(0f, 2f, 0f));
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(atReset, Is.Zero);
            Assert.That(effect.Amount, Is.Zero);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator StrengthZeroTurnsItOff()
        {
            effect.Strength = 0f;
            yield return Fly(0.8f, 1f, true);
            Assert.That(effect.Amount, Is.Zero);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator DetailDropsOnlyWhileThisCameraDraws()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("Needs a graphics device");
            }

            float normal = QualitySettings.lodBias;
            float lowest = normal;
            void Watch(ScriptableRenderContext context, Camera rendering) =>
                lowest = Mathf.Min(lowest, QualitySettings.lodBias);

            // Added after the effect's own handler, so it sees the value culling will use.
            RenderPipelineManager.beginCameraRendering += Watch;
            yield return Fly(0.8f, 1f, true);
            Camera.main.Render();
            RenderPipelineManager.beginCameraRendering -= Watch;
            Assert.That(lowest, Is.LessThan(normal));
            Assert.That(QualitySettings.lodBias, Is.EqualTo(normal));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator LowerDetailReachesTheLodGroups()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("Needs a graphics device");
            }

            yield return Fly(0.8f, 1f, true);
            Assert.That(effect.Amount, Is.GreaterThan(0.95f));
            Camera view = Camera.main;

            // Detailed is red and simple is green, in the middle of the view where nothing is blurred.
            var root = new GameObject("DetailProbe");
            root.transform.SetParent(view.transform, false);
            root.transform.localPosition = new Vector3(0f, 0f, 3f);
            LODGroup group = Group(root, Ball(root, 1f, Color.red), Ball(root, 1f, Color.green), view);

            var target = new RenderTexture(320, 180, 24);
            view.targetTexture = target;
            Color boosted = Middle(view, target);
            effect.Strength = 0f;
            Color plain = Middle(view, target);
            view.targetTexture = null;
            Object.Destroy(group.gameObject);
            Object.Destroy(target);

            Assert.That(plain.r, Is.GreaterThan(plain.g), "full detail without the effect");
            Assert.That(boosted.g, Is.GreaterThan(boosted.r), "lower detail behind the blur");
        }

        // A camera that draws to a texture uses the texture's sample count, not the pipeline's, so this asks for it.
        [UnityTest, Timeout(60000)]
        public IEnumerator KeepsHimSharpWithTheGamesMsaa()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("Needs a graphics device");
            }

            Assert.That(GameSamples(), Is.GreaterThan(1), "the game uses MSAA");
            yield return Fly(0.8f, 1f, true);
            Assert.That(effect.Amount, Is.GreaterThan(0.95f));

            Camera view = Camera.main;
            var target = new RenderTexture(960, 540, 24) { antiAliasing = GameSamples() };
            view.targetTexture = target;
            Vector3 middle = view.WorldToScreenPoint(GameObject.Find("/PlayerRoot/PresentationRoot/CameraTarget").transform.position);
            Texture2D on = Picture(view, target);
            effect.Strength = 0f;
            Texture2D off = Picture(view, target);
            view.targetTexture = null;

            string folder = Path.Combine(Application.dataPath, "../Artifacts/BootstrapFlight");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "SpeedMsaa.png"), on.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(folder, "SpeedMsaaOff.png"), off.EncodeToPNG());

            float near = 0f, all = 0f;
            for (int y = 0; y < on.height; y++)
            {
                for (int x = 0; x < on.width; x++)
                {
                    Color a = on.GetPixel(x, y), b = off.GetPixel(x, y);
                    float change = Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b));
                    all = Mathf.Max(all, change);
                    if (Mathf.Abs(x - middle.x) < 25f && Mathf.Abs(y - middle.y) < 25f)
                    {
                        near = Mathf.Max(near, change);
                    }
                }
            }

            Object.Destroy(on);
            Object.Destroy(off);
            Object.Destroy(target);
            Debug.Log($"SPEED MSAA {GameSamples()}x: largest change near him {near:0.000}, anywhere {all:0.000}");
            Assert.That(all, Is.GreaterThan(0.2f), "the effect shows");
            // The effect averages the samples before his wings draw over them, so wing edges differ by up to 0.055.
            Assert.That(near, Is.LessThan(0.1f), "he looks the same with and without it");
        }

        // Times whole frames drawn back to back at 1080p, waiting for the graphics card each time.
        [UnityTest, Explicit, Timeout(300000)]
        public IEnumerator MeasureCost()
        {
            yield return Fly(0.8f, 1f, true);
            Camera view = Camera.main;
            var target = new RenderTexture(1920, 1080, 24) { antiAliasing = GameSamples() };
            view.targetTexture = target;
            var course = Compare(view, target);
            Debug.Log($"SPEED COST course 1080p ms: off {course[0]:0.000}, effect {course[1]:0.000}, effect with lower detail {course[2]:0.000}");

            // A made-up heavy room: 300 balls of 40,000 triangles, each with a 576 triangle version.
            var room = new GameObject("HeavyRoom");
            room.transform.SetParent(view.transform, false);
            Mesh fine = Sphere(200, 100), rough = Sphere(24, 12);
            for (int i = 0; i < 300; i++)
            {
                var item = new GameObject("Item");
                item.transform.SetParent(room.transform, false);
                item.transform.localPosition = new Vector3(i % 20 * 1.6f - 15.2f, i / 20 * 1.2f - 8.4f, 18f);
                GameObject near = Ball(item, 0.9f, Color.red), far = Ball(item, 0.9f, Color.green);
                near.GetComponent<MeshFilter>().sharedMesh = fine;
                far.GetComponent<MeshFilter>().sharedMesh = rough;
                Group(item, near, far, view);
            }

            yield return null;
            var heavy = Compare(view, target);
            Debug.Log($"SPEED COST heavy room 1080p ms: off {heavy[0]:0.000}, effect {heavy[1]:0.000}, effect with lower detail {heavy[2]:0.000}");
            view.targetTexture = null;
            Object.Destroy(room);
            Object.Destroy(target);
        }

        /// <summary>Median milliseconds with the effect off, on at full detail, and on at lower detail.</summary>
        private double[] Compare(Camera view, RenderTexture target)
        {
            var scale = typeof(SpeedEffectDriver).GetField("detailScale", BindingFlags.NonPublic | BindingFlags.Instance);
            object lower = scale.GetValue(effect);
            var times = new[] { new List<double>(), new List<double>(), new List<double>() };
            for (int i = 0; i < 330; i++)
            {
                int mode = i % 3;
                effect.Strength = mode == 0 ? 0f : 1f;
                scale.SetValue(effect, mode == 2 ? lower : 1f);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                view.Render();
                AsyncGPUReadback.Request(target, 0, 0, 1, 0, 1, 0, 1).WaitForCompletion();
                if (i >= 30)
                {
                    times[mode].Add(watch.Elapsed.TotalMilliseconds);
                }
            }

            scale.SetValue(effect, lower);
            effect.Strength = 1f;
            return times.Select(list => list.OrderBy(t => t).ElementAt(list.Count / 2)).ToArray();
        }

        // The pipeline copies its own setting here.
        private static int GameSamples() => Mathf.Max(QualitySettings.antiAliasing, 1);

        private static Texture2D Picture(Camera view, RenderTexture target)
        {
            view.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            picture.Apply();
            RenderTexture.active = null;
            return picture;
        }

        private static Color Middle(Camera view, RenderTexture target)
        {
            view.Render();
            RenderTexture.active = target;
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            pixel.ReadPixels(new Rect(target.width / 2, target.height / 2, 1, 1), 0, 0);
            RenderTexture.active = null;
            Color color = pixel.GetPixel(0, 0);
            Object.DestroyImmediate(pixel);
            return color;
        }

        private static GameObject Ball(GameObject parent, float size, Color color)
        {
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.transform.SetParent(parent.transform, false);
            ball.transform.localScale = Vector3.one * size;
            ball.GetComponent<Renderer>().sharedMaterial =
                new Material(GraphicsSettings.currentRenderPipeline.defaultMaterial) { color = color };
            return ball;
        }

        /// <summary>Changes to the simple version at 0.65 of the size it has now, so only the effect's scale of 0.4 does it.</summary>
        private static LODGroup Group(GameObject root, GameObject near, GameObject far, Camera view)
        {
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(new[]
            {
                new LOD(0.5f, near.GetComponents<Renderer>()), new LOD(0.001f, far.GetComponents<Renderer>())
            });
            group.RecalculateBounds();
            float distance = Vector3.Distance(view.transform.position, root.transform.position);
            float height = group.size / (2f * distance * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad));
            LOD[] levels = group.GetLODs();
            levels[0].screenRelativeTransitionHeight = Mathf.Min(height * QualitySettings.lodBias * 0.65f, 0.99f);
            group.SetLODs(levels);
            return group;
        }

        private static Mesh Sphere(int around, int down)
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            for (int y = 0; y <= down; y++)
            {
                for (int x = 0; x <= around; x++)
                {
                    float a = x * 2f * Mathf.PI / around, b = y * Mathf.PI / down;
                    points.Add(new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)) * 0.5f);
                    if (x == around || y == down)
                    {
                        continue;
                    }

                    int i = y * (around + 1) + x;
                    triangles.AddRange(new[] { i, i + 1, i + around + 1, i + 1, i + around + 2, i + around + 1 });
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.normals = points.Select(p => p.normalized).ToArray();
            return mesh;
        }

        private IEnumerator Fly(float seconds, float ahead, bool boost)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                flight.SetIntent(new Vector2(0f, ahead), 0f, boost);
                yield return null;
            }
        }
    }
}
