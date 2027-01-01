using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    public sealed class BootstrapSceneTests
    {
        private static readonly Vector3 Spawn = new Vector3(0f, 2f, 0f);

        [UnitySetUp]
        public IEnumerator LoadBootstrap()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
        }

        [UnityTest]
        public IEnumerator PlayerHierarchyMatchesContractAtSpawn()
        {
            yield return null;

            var player = GameObject.Find("/PlayerRoot");
            Assert.That(player, Is.Not.Null, "PlayerRoot must be a scene root");
            Assert.That(Vector3.Distance(player.transform.position, Spawn), Is.LessThan(1e-4f));

            var presentation = player.transform.Find("PresentationRoot");
            Assert.That(presentation, Is.Not.Null);
            Assert.That(presentation.Find("CameraTarget"), Is.Not.Null);

            var visual = presentation.Find("Visual");
            Assert.That(visual, Is.Not.Null);
            Assert.That(visual.GetComponentsInChildren<Renderer>(), Is.Not.Empty);
            Assert.That(visual.GetComponentsInChildren<Collider>(true), Is.Empty);
        }

        [UnityTest]
        public IEnumerator SceneHasExactlyOneCamera()
        {
            yield return null;
            Assert.That(Object.FindObjectsByType<Camera>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(Camera.main, Is.Not.Null);
        }
    }
}
