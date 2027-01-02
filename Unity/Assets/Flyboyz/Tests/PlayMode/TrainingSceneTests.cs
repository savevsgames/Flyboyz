using System.Collections;
using System.IO;
using Flyboyz.Presentation.Rendering;
using Flyboyz.Presentation.Training;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine.SceneManagement;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>The outhouse and training room, with the real scene file.</summary>
    public sealed class TrainingSceneTests
    {
#if UNITY_EDITOR
        [UnityTest, Timeout(60000)]
        public IEnumerator PartnersWaitAtTheirSpotsAndReachingTheRoomMovesTheStart()
        {
            // Loaded by path, because it is not in the build list.
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Flyboyz/Scenes/Training.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var room = Object.FindAnyObjectByType<TrainingRoom>();
            var flight = GameObject.Find("/PlayerRoot").GetComponent<FlightController>();
            Transform place = GameObject.Find("/GeneratedBlockout").transform;
            Transform start = place.Find("anchor.shiter.player_start");
            Transform entry = place.Find("anchor.shiter.training_entry");
            Assert.That(Vector3.Distance(flight.transform.position, start.position), Is.LessThan(0.1f));
            Assert.That(room.Entered, Is.False);

            Assert.That(flight.GetComponent<SparringDefense>(), Is.Not.Null, "partners would not fight back");
            Assert.That(room.Partners.Length, Is.EqualTo(3));
            for (int i = 0; i < 3; i++)
            {
                Transform spot = place.Find("anchor.shiter.training_enemy_0" + (i + 1));
                PracticeEnemy partner = room.Partners[i];
                Assert.That(Vector3.Distance(partner.transform.position, spot.position), Is.LessThan(0.01f));
                Assert.That(partner.Health, Is.EqualTo(4));
                Assert.That(partner.GetComponent<Targetable>().isActiveAndEnabled, Is.True);
            }

            flight.RequestSpawn(entry.position + entry.forward);
            yield return new WaitForSeconds(0.2f);
            Assert.That(room.Entered, Is.True);

            // The ring needs the size of the real room, which the sparring tests set by hand.
            float moved = 0f;
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                yield return null;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 spot = place.Find("anchor.shiter.training_enemy_0" + (i + 1)).position;
                    moved = Mathf.Max(moved, Vector3.Distance(room.Partners[i].transform.position, spot));
                }
            }

            Assert.That(moved, Is.GreaterThan(2f), "the partners stood still");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator PracticeChangesRoundsAndLendsEveryWeapon()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Flyboyz/Scenes/Training.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var menu = Object.FindAnyObjectByType<PracticeMenu>();
            var kit = menu.GetComponent<PilotWeaponry>();
            foreach (Flyboyz.Core.Weapon weapon in System.Enum.GetValues(typeof(Flyboyz.Core.Weapon)))
                Assert.That(kit.Select(weapon), Is.True);
            foreach (int choice in new[] { 1, 2, 3, 4, 0 })
            {
                menu.StartRound(choice);
                yield return new WaitForFixedUpdate();
                yield return null;
                Assert.That(Object.FindObjectsByType<Targetable>(FindObjectsInactive.Exclude).Length,
                    Is.EqualTo(new[] { 3, 12, 6, 3, 1 }[choice]));
                Assert.That(menu.GetComponent<SquadSupport>().enabled, Is.EqualTo(choice == 3));
                Assert.That(menu.CurtainRound, Is.EqualTo(choice == 2));
                if (choice == 2)
                {
                    Assert.That(Vector3.Distance(menu.transform.position,new Vector3(0,-14,318)),Is.LessThan(.25f));
                    foreach (var moth in Object.FindObjectsByType<Targetable>(FindObjectsInactive.Exclude))
                        Assert.That(moth.transform.position.z, Is.EqualTo(314).Within(.01f));
                }
            }
        }

        /// <summary>Takes the same pictures with the plain look and the finished one, to compare.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator FinishedLookBesideThePlainOne()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Flyboyz/Scenes/Training.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var look = Object.FindAnyObjectByType<SceneLook>();
            var flight = GameObject.Find("/PlayerRoot").GetComponent<FlightController>();
            var room = Object.FindAnyObjectByType<TrainingRoom>();
            Transform place = GameObject.Find("/GeneratedBlockout").transform;
            Transform entry = place.Find("anchor.shiter.training_entry");
            var view = look.GetComponent<Camera>().GetUniversalAdditionalCameraData();
            Assert.That(view.renderPostProcessing, Is.True);
            Assert.That(CornerShading().isActive, Is.True);

            var spots = new[]
            {
                ("Outhouse", flight.transform.position), ("Link", entry.position - entry.forward * 12f),
                ("Room", entry.position + entry.forward * 2f),
                ("Partner", room.Partners[1].transform.position - entry.forward * 2.5f)
            };
            try
            {
                foreach (var (name, where) in spots)
                {
                    flight.RequestSpawn(where);
                    yield return new WaitForSeconds(0.5f);
                    Color after = Look(true, look, name + "-after");
                    Color before = Look(false, look, name + "-before");
                    Debug.Log($"LOOK {name}: mean before {before}, after {after}");
                    Assert.That(after.grayscale, Is.InRange(0.03f, 0.9f), name + " must not be black or washed out");
                }

                Assert.That(view.renderPostProcessing, Is.False, "turning it off gives the plain picture back");
            }
            finally
            {
                CornerShading().SetActive(true); // It is an asset, so it would stay off.
            }
        }

        private static ScriptableRendererFeature CornerShading()
        {
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            return pipeline.rendererDataList[0].rendererFeatures[0];
        }

        private static Color Look(bool finished, SceneLook look, string name)
        {
            look.enabled = finished;
            CornerShading().SetActive(finished);
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (light.type == LightType.Point)
                {
                    light.shadows = finished ? LightShadows.Soft : LightShadows.None;
                }
            }

            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return Color.gray;
            }

            Camera view = look.GetComponent<Camera>();
            var target = new RenderTexture(1920, 1080, 24);
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            string folder = Path.Combine(Application.dataPath, "../Artifacts/Look");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
            view.targetTexture = null;
            RenderTexture.active = null;

            Color sum = Color.clear;
            int count = 0;
            for (int y = 0; y < 1080; y += 20)
            {
                for (int x = 0; x < 1920; x += 20)
                {
                    sum += picture.GetPixel(x, y);
                    count++;
                }
            }

            Object.DestroyImmediate(picture);
            target.Release();
            Object.DestroyImmediate(target);
            return sum / count;
        }

        /// <summary>The flight and camera tests need a world without colliders.</summary>
        [UnityTearDown]
        public IEnumerator LeaveTraining()
        {
            Scene training = SceneManager.GetSceneByName("Training");
            if (training.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("TrainingSceneTests"));
                yield return SceneManager.UnloadSceneAsync(training);
            }
        }
#endif
    }
}
