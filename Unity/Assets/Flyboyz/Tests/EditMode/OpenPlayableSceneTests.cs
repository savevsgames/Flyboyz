using Flyboyz.Editor.Build;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Flyboyz.Tests.EditMode
{
    public sealed class OpenPlayableSceneTests
    {
        [TearDown]
        public void LeaveAnEmptyScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [Test]
        public void OnlyAnUntouchedUntitledSceneIsReplaced()
        {
            var changed = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.MarkSceneDirty(changed);
            Assert.That(OpenPlayableScene.OpenIfUntitled(), Is.False, "someone's unsaved scene was replaced");

            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Assert.That(OpenPlayableScene.OpenIfUntitled(), Is.True);
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(TrainingScene.Path));

            Assert.That(OpenPlayableScene.OpenIfUntitled(), Is.False, "a saved scene was replaced");
        }
    }
}
