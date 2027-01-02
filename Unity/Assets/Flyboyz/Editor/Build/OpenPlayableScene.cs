using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Flyboyz.Editor.Build
{
    /// <summary>
    /// A fresh clone has no last scene, so Unity opens an empty Untitled one. This opens the training room instead,
    /// at startup and when Play is pressed there. Any other scene, or an Untitled one with changes, is left alone.
    /// </summary>
    [InitializeOnLoad]
    public static class OpenPlayableScene
    {
        private const string Opened = "Flyboyz.OpenedPlayableScene";

        static OpenPlayableScene()
        {
            // Batch runs and tests choose their own scenes.
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            if (!SessionState.GetBool(Opened, false))
            {
                EditorApplication.delayCall += OpenAtStartup;
            }
        }

        /// <summary>True when the only open scene is Unity's Untitled one and nobody has changed it.</summary>
        public static bool IsUntouchedUntitled()
        {
            var scene = SceneManager.GetActiveScene();
            return SceneManager.sceneCount == 1 && string.IsNullOrEmpty(scene.path) && !scene.isDirty;
        }

        /// <summary>Opens the training room in place of an untouched Untitled scene. False when it left things alone.</summary>
        public static bool OpenIfUntitled()
        {
            if (!IsUntouchedUntitled() || AssetDatabase.LoadAssetAtPath<SceneAsset>(TrainingScene.Path) == null)
            {
                return false;
            }

            EditorSceneManager.OpenScene(TrainingScene.Path);
            return true;
        }

        private static void OpenAtStartup()
        {
            SessionState.SetBool(Opened, true);
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                OpenIfUntitled();
            }
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingEditMode || !IsUntouchedUntitled())
            {
                return;
            }

            // Scenes can't be swapped while Play is starting, so stop, open the room and start again.
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () =>
            {
                if (OpenIfUntitled())
                {
                    EditorApplication.isPlaying = true;
                }
            };
        }
    }
}
