using System;
using System.IO;
using Flyboyz.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Flyboyz.Runtime
{
    // Created only by the Story menu. Trials opened directly never acquire a story ledger.
    public sealed class StoryPlayer : MonoBehaviour
    {
        public const string Folder = "Assets/Flyboyz/Scenes/";
        public const string Menu = Folder + "Story.unity", Safehouse = Folder + "StorySafehouse.unity",
            Lab = Folder + "StoryLabArchive.unity", Rail = Folder + "CurtainRail.unity";
        private static readonly string[] Titles =
            { "Opening", "Safehouse", "Lab archive", "Family attic", "Household crossing", "Back at the safehouse", "Market mill" };
        public static StoryPlayer Active { get; private set; }
        public static string TestSavePath { get; set; }
        private StoryRoute route;
        private string slot, error, pending;
        private bool loading, loadingFailed, menu = true;
        private int choice, entered;
        public CampaignProgress Ledger => route.Playing;
        public StoryChapter Chapter => route.Chapter;

        private void Awake()
        {
            if (Active != null) { Destroy(gameObject); return; }
            Active = this;
            DontDestroyOnLoad(gameObject);
            slot = TestSavePath ?? Path.Combine(Application.persistentDataPath, "story-v1.save");
            Read();
        }

        private void OnDestroy()
        {
            if (Active == this) Active = null;
        }

        private static bool Storage(Exception e) => e is IOException || e is UnauthorizedAccessException ||
            e is NotSupportedException || e is InvalidDataException;

        private void Read()
        {
            route = null;
            try
            {
                route = new StoryRoute(ProgressFile.Load(slot));
                error = null;
                choice = Math.Min((int)route.Frontier, Titles.Length - 1);
            }
            catch (Exception e) when (Storage(e)) { error = e.Message; }
        }

        public void Save()
        {
            if (route.Replaying) return;
            try { ProgressFile.Save(slot, route.Save); error = null; }
            catch (Exception e) when (Storage(e)) { error = e.Message; }
        }

        private string Destination() => Chapter switch
        {
            StoryChapter.Opening or StoryChapter.Crossing => Folder + "Opening.unity",
            StoryChapter.Safehouse when route.InMemory => Rail,
            StoryChapter.Safehouse or StoryChapter.Return => Safehouse,
            StoryChapter.Lab => Lab,
            StoryChapter.Attic => Folder + "Attic.unity",
            StoryChapter.Mill => Folder + "MarketMill.unity",
            _ => Menu
        };

        public void Remember(RailSpy memory)
        {
            if (!menu && route.Remember(memory)) Save();
        }

        public void Finish(StoryChapter chapter)
        {
            if (menu || loading || pending != null || !route.Complete(chapter)) return;
            Travel();
        }

        private void Travel()
        {
            pending = Destination();
            Save();
            if (error == null) Load(pending);
        }

        private void Load(string path)
        {
            pending = path;
            loading = true;
            loadingFailed = false;
            error = null;
            menu = path == Menu;
            try
            {
#if UNITY_EDITOR
                var task = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path,
                    new LoadSceneParameters(LoadSceneMode.Single));
#else
                var task = SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
#endif
                if (task == null) throw new InvalidOperationException("Generate the story scenes first.");
                task.completed += _ =>
                {
                    entered = Time.frameCount;
                    pending = null;
                    loading = false;
                    if (menu) Read();
                };
            }
            catch (Exception e) { loading = false; loadingFailed = true; error = e.Message; }
        }

        private bool Card => (Chapter == StoryChapter.Safehouse && !route.InMemory) ||
            Chapter == StoryChapter.Return || Chapter == StoryChapter.Lab;

        private void Update()
        {
            var keys = Keyboard.current;
            if (loading || Time.frameCount <= entered || keys == null) return;
            if (error != null)
            {
                if (!keys.f9Key.wasPressedThisFrame) return;
                if (loadingFailed) Load(pending);
                else if (route == null) Read();
                else
                {
                    Save();
                    if (error == null && pending != null) Load(pending);
                }
                return;
            }
            if (menu)
            {
                int count = Math.Min(Titles.Length, (int)route.Frontier + 1);
                if (keys.upArrowKey.wasPressedThisFrame) choice = (choice + count - 1) % count;
                if (keys.downArrowKey.wasPressedThisFrame) choice = (choice + 1) % count;
                if (keys.enterKey.wasPressedThisFrame && route.Select((StoryChapter)choice))
                    Load(Destination());
                return;
            }
            if (keys.f10Key.wasPressedThisFrame)
            {
                Save();
                if (error == null) Load(Menu);
            }
            else if (Card && keys.enterKey.wasPressedThisFrame)
            {
                if (route.BeginMemory()) Travel();
                else Finish(Chapter);
            }
        }

        private void OnGUI()
        {
            if (loading || Event.current.type != EventType.Repaint) return;
            string message;
            if (error != null) message = "Story unavailable   " + error + "\nF9   Retry";
            else if (menu)
            {
                message = route.Frontier == StoryChapter.Finished ? "FLYBOYZ     Mill cleared" : "FLYBOYZ     Story";
                for (int i = 0; i < Titles.Length; i++)
                {
                    var chapter = (StoryChapter)i;
                    if (!route.Reached(chapter)) break;
                    message += "\n" + (i == choice ? ">   " : "     ") + Titles[i] +
                        (chapter == route.Frontier ? "   (continue)" : "   (replay)");
                }
                message += "\n\nUp / Down   Select      Enter   Play";
            }
            else if (Card)
            {
                message = Titles[(int)Chapter] + "     DRAFT\n\n" + (Chapter switch
                {
                    StoryChapter.Safehouse => "Jackpot hands you a toothpick staff. Commander Conquer asks where to look for Mantis. You remember a night on the curtain rail with Dad.\n\nEnter   Take the staff and remember",
                    StoryChapter.Lab => "The archive shows Mantis breaking out of his cage. The staff keep mentioning a shuttered club at the edge of town. You slip away to tell Mom what happened to Dad.\n\nEnter   Fly home",
                    _ => "The captive confirmed the old club. Follow the grain deliveries. Jackpot hands you the pebble and fly paper reel for the mill.\n\nEnter   Take the gear and head to the mill"
                });
            }
            else
            {
                GUI.Box(new Rect(Screen.width - 205, route.InMemory ? 82 : 12, 189, 28), "F10   Story menu");
                return;
            }
            var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(20,20,12,12), wordWrap = true, fontSize = Mathf.Clamp(Screen.height / 26, 13, 26) };
            GUI.Box(new Rect(Screen.width * .1f, Screen.height * .1f, Screen.width * .8f, Screen.height * .8f), message, style);
        }
    }
}
