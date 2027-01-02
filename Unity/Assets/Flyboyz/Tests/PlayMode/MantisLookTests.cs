#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Flyboyz.Core;
using Flyboyz.Presentation.Combat;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>Evil Mantis as the player sees him: the right clip for each beat, and a blade that arrives.</summary>
    public sealed class MantisLookTests
    {
        private const string Scene = "Assets/Flyboyz/Scenes/Mantis.unity";

        [UnityTest, Timeout(60000)]
        public IEnumerator HisClipsFollowTheFight()
        {
            if (!File.Exists(Scene)) Assert.Ignore("Run Flyboyz/Make Mantis scene first.");
            float step = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f; // the blade crosses the gap in a few frames, which a slow one would skip
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                var encounter = Object.FindAnyObjectByType<MantisEncounter>();
                var pilot = encounter.GetComponent<FlightController>();
                var look = Object.FindAnyObjectByType<MantisAnimator>();
                Assert.That(look, Is.Not.Null, "Run Flyboyz/Import Evil Mantis first.");
                MantisDuel fight = encounter.Fight;
                Transform boss = look.transform.parent;
                Transform blade = look.GetComponentsInChildren<Transform>().First(part => part.name == "Tibia_L");
                Assert.That(boss.GetComponentsInChildren<Transform>().Any(part => part.name == "Scythe"), Is.False, "the plain shapes");

                // Close enough for his first swing to land.
                pilot.RequestSpawn(boss.position - Vector3.right * 3.8f);
                yield return Until(() => fight.Beat == MantisBeat.Windup, 3f);
                yield return Until(() => look.Clip == "Swing", .2f);
                yield return Until(() => fight.Progress > .6f, 2f);
                Capture("MantisWindup");
                float nearest = float.PositiveInfinity;
                for (float t = 0f; t < 1f && fight.Beat == MantisBeat.Windup; t += Time.deltaTime)
                {
                    nearest = Mathf.Min(nearest, Vector3.Distance(blade.position, pilot.transform.position));
                    yield return null;
                }

                nearest = Mathf.Min(nearest, Vector3.Distance(blade.position, pilot.transform.position));
                Capture("MantisSwing");
                Assert.That(nearest, Is.LessThan(1.2f), "the blade reaches the player");
                Assert.That(fight.Beat, Is.EqualTo(MantisBeat.Counter));
                yield return Until(() => look.Clip == "Counter", .2f);
                yield return Until(() => fight.Progress > .2f, .5f);
                Capture("MantisCounter");

                // Out of reach, so he leaves himself open and is back where the rules have him.
                pilot.RequestSpawn(boss.position - Vector3.right * 6f);
                yield return Until(() => fight.Beat == MantisBeat.Opening, 4f);
                yield return Until(() => fight.Progress > .5f, 1f);
                Assert.That(look.Clip, Is.EqualTo("Exposed"));
                Assert.That(look.transform.GetChild(0).localPosition.magnitude, Is.LessThan(.1f));
                Capture("MantisExposed");
            }
            finally
            {
                Time.captureDeltaTime = step;
            }
        }

        private static IEnumerator Until(Func<bool> done, float seconds)
        {
            for (float t = 0f; t < seconds && !done(); t += Time.deltaTime) yield return null;
            Assert.That(done(), Is.True, "timed out");
        }

        private static void Capture(string name)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            string folder = Path.Combine(Application.dataPath, "../Artifacts/Mantis");
            Directory.CreateDirectory(folder);
            Camera view = Camera.main;
            var target = new RenderTexture(1280, 720, 24);
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
            view.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(picture);
            target.Release();
            Object.DestroyImmediate(target);
        }
    }
}
#endif
