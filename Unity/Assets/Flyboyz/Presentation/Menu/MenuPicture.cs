using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Flyboyz.Presentation.Menu
{
    /// <summary>
    /// For tests only. Started with -menuPicture and a file path, a build opens the game menu, saves a picture of the
    /// window there and closes. Tests cannot picture the menu, because it draws to the screen and not to the camera.
    /// </summary>
    public sealed class MenuPicture : MonoBehaviour
    {
        private string path;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Prepare()
        {
            string[] words = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(words, "-menuPicture");
            if (Application.isEditor || flag < 0 || flag + 1 >= words.Length)
            {
                return;
            }

            var picture = new GameObject("MenuPicture").AddComponent<MenuPicture>();
            picture.path = words[flag + 1];
            DontDestroyOnLoad(picture.gameObject);
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true; // a window without focus would stop here
            yield return new WaitForSecondsRealtime(3f);
            GameMenu menu = FindAnyObjectByType<GameMenu>();
            if (menu == null)
            {
                Debug.LogError("MenuPicture found no GameMenu.");
                Application.Quit(1);
                yield break;
            }

            menu.Open();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return new WaitForEndOfFrame();
            var picture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0f, 0f, Screen.width, Screen.height), 0, 0);
            picture.Apply();
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Application.Quit();
        }
    }
}
