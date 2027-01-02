using System;
using System.IO;
using System.Linq;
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
        public static StoryPlayer Active { get; private set; }
        public static string TestSavePath { get; set; }
        private StoryRoute route;
        private string slot, error, pending;
        private bool loading, loadingFailed, menu = true;
        private int choice, entered;
        public CampaignProgress Ledger => route.Playing;
        public string Chapter => route.Chapter;
        public bool Replaying => route.Replaying;
        public StoryRow Current => route.Current;
        public PlayRecordListener Stats { get; private set; }
        private bool confirmNew;
        public void NewGame()
        {
            try { ProgressFile.NewGame(slot); Read(); }
            catch (Exception e) when (Storage(e)) { error = e.Message; }
        }

        private void Awake()
        {
            if (Active != null) { Destroy(gameObject); return; }
            Active = this;
            Stats = gameObject.AddComponent<PlayRecordListener>();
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
                Stats.Open(slot);
                error = null;
                choice = Math.Max(0, route.Rows.TakeWhile(row => row.Done(route.Save)).Count() - (route.Current == null ? 1 : 0));
            }
            catch (Exception e) when (Storage(e)) { error = e.Message; }
        }

        public void Save()
        {
            if (route.Replaying) return;
            try { ProgressFile.Save(slot, route.Save); Stats.Checkpoint(); error = null; }
            catch (Exception e) when (Storage(e)) { error = e.Message; }
        }

        private string Destination() => Current == null ? Menu :
            Folder + (route.InMemory ? Current.Memory : Current.Scene);

        public void Remember(RailSpy memory)
        {
            if (!menu && route.Remember(memory)) Save();
        }

        public void Finish(string chapter)
        {
            if (menu || loading || pending != null || !route.Complete(chapter)) return;
            Stats.Finish();
            if (Current != null) Stats.Begin(Chapter, Replaying, Ledger);
            Travel();
        }

        public void EnterMemory()
        {
            if (!menu && !loading && pending == null && route.InMemory) Travel();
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

        // The scene loader can leave the departing pilot alive until the end of the frame.
        public bool AcceptingInput => !loading && pending == null && !menu;
        private bool Card => Current?.Card != null && !route.InMemory;

        private void Update()
        {
            var keys = Keyboard.current;
            if (loading || Time.frameCount <= entered || keys == null) return;
            if (menu && confirmNew)
            {
                if (keys.escapeKey.wasPressedThisFrame) confirmNew = false;
                else if (keys.enterKey.wasPressedThisFrame) { confirmNew = false; NewGame(); }
                return;
            }
            if (menu && keys.nKey.wasPressedThisFrame) { confirmNew = true; return; }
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
                int count = route.Rows.Count(row => route.Reached(row.Id));
                if (count == 0) return;
                if (keys.upArrowKey.wasPressedThisFrame) choice = (choice + count - 1) % count;
                if (keys.downArrowKey.wasPressedThisFrame) choice = (choice + 1) % count;
                if (keys.enterKey.wasPressedThisFrame && route.Select(route.Rows[choice].Id))
                {
                    Stats.Begin(Chapter, Replaying, Ledger);
                    Load(Destination());
                }
                return;
            }
            if (keys.f10Key.wasPressedThisFrame)
            {
                Stats.Quit();
                pending = Menu;
                Save();
                if (error == null) Load(Menu);
            }
            else if (Card && keys.enterKey.wasPressedThisFrame)
            {
                if (route.ReadIntro()) Save();
                else if (route.BeginMemory()) Travel();
                else Finish(Chapter);
            }
        }

        private void OnGUI()
        {
            if (loading || Event.current.type != EventType.Repaint) return;
            string message;
            if (confirmNew) message = "Archive this story and its stats and start again?     Enter   New Game     Esc   Cancel";
            else if (error != null) message = "Story unavailable   " + error + "\nF9   Retry";
            else if (menu)
            {
                message = route.Frontier == StoryChapter.Finished ? "FLYBOYZ     Story complete" : "FLYBOYZ     Story";
                for (int i = 0; i < route.Rows.Count; i++)
                {
                    var chapter = route.Rows[i].Id;
                    if (!route.Reached(chapter)) break;
                    message += "\n" + (i == choice ? ">   " : "     ") + route.Rows[i].Title +
                        (chapter == route.Frontier ? "   (continue)" : "   (replay)");
                }
                message += "\n\nUp / Down   Select      Enter   Play     N   New Game";
            }
            else if (Card)
            {
                message = Current.Title + "     DRAFT\n\n" + (route.InIntro ? Current.Intro : Current.Card);
            }
            else
            {
                GUI.Box(new Rect(Screen.width - 205, route.InMemory ? 82 : 12, 189, 28), "F10   Story menu");
                return;
            }
            var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(20,20,12,12), wordWrap = true, fontSize = Mathf.Clamp(Screen.height / 32, 12, 24) };
            GUI.Box(new Rect(Screen.width * .1f, Screen.height * .1f, Screen.width * .8f, Screen.height * .8f), message, style);
        }
    }
}
