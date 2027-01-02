using System;
using Flyboyz.Core;
using Flyboyz.Runtime;
using UnityEngine;

namespace Flyboyz.Presentation.Menu
{
    /// <summary>
    /// The in-game menu: fighting style, gear and the keys, over a game that slows to a crawl but never stops.
    /// The input driver opens it. This is the only code that changes Time.timeScale.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class GameMenu : MonoBehaviour
    {
        /// <summary>Game speed while the menu is open.</summary>
        public const float Crawl = 0.05f;

        private const float DesignHeight = 1080f;

        private static readonly Weapon[] Slots = (Weapon[])Enum.GetValues(typeof(Weapon));

        private static readonly (string Key, string Action)[] Keys =
        {
            ("Left click", "Light attack"),
            ("Hold left click", "Heavy attack, breaks a guard"),
            ("Right click", "Lock on. Then tap to parry, hold to block"),
            ("Hold Ctrl", "Slow time. Mouse up or down to aim"),
            ("Space", "Dodge"),
            ("Tab", "Switch target"),
            ("1 to " + Slots.Length, "Change gear, with this menu closed"),
            ("Shift", "Fly faster"),
            ("C", "Hover near the ground, on or off"),
            ("Mouse wheel", "Zoom"),
            ("R", "Try again from the last checkpoint"),
            ("Tab in menu", "Settings / gear and keys"),
            ("M", "Close this menu")
        };

        // By slot, past the gear that Weapon lists so far. A slot stays empty until he has learned to use its gear.
        private static readonly string[] Gear = { "Fists", "Toothpick staff", "Pebble on floss", "Fly paper reel", "Needle", "Nunchucks" };

        private GUIStyle title, text, faint;
        private PilotWeaponry weapons;

        public bool IsOpen { get; private set; }

        public void Open()
        {
            if (IsOpen || !isActiveAndEnabled)
            {
                return;
            }

            ReadSettings();
            IsOpen = true;
            weapons = GetComponent<PilotWeaponry>();
            Time.timeScale = Crawl;
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            if (dirty)
            {
                PlayerPrefs.Save();
                dirty = false;
            }
            IsOpen = false;
            Time.timeScale = 1f;
        }

        private void OnDisable() => Close();

        // Only draws. The project uses the Input System, which sends no input here.
        private void OnGUI()
        {
            if (!IsOpen || Event.current.type != EventType.Repaint)
            {
                return;
            }

            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, wordWrap = false };
                title.normal.textColor = new Color(1f, 0.85f, 0.15f);
                text = new GUIStyle(title) { fontSize = 26, fontStyle = FontStyle.Normal };
                text.normal.textColor = new Color(0.95f, 0.95f, 0.9f);
                faint = new GUIStyle(text);
                faint.normal.textColor = new Color(0.95f, 0.95f, 0.9f, 0.6f);
            }

            float scale = Screen.height / DesignHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            // To the left, so that he stays in view.
            var panel = new Rect(60f, 45f, 880f, 990f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                new Color(0.05f, 0.04f, 0.03f, 0.85f), 0f, 0f);

            float y = panel.y + 30f;
            if (settings)
            {
                DrawSettings(y);
                return;
            }
            Line(ref y, title, "Fighting style");
            Line(ref y, text, "Fly-Kwan-Do");
            y += 24f;
            Line(ref y, title, "Gear");
            foreach (Weapon item in Slots)
            {
                int slot = (int)item;
                bool has = weapons != null ? weapons.Has(item) : item == Weapon.Unarmed;
                bool held = item == (weapons != null ? weapons.Selected : Weapon.Unarmed);
                Line(ref y, held ? text : faint, slot + "   " + (has ? Gear[slot - 1] : "Empty") + (held ? ", in use" : ""));
            }

            y += 24f;
            Line(ref y, title, "Keys");
            foreach ((string key, string action) in Keys)
            {
                GUI.Label(new Rect(330f, y, 590f, 50f), action, text);
                Line(ref y, faint, key);
            }
        }

        private static void Line(ref float y, GUIStyle style, string words)
        {
            GUI.Label(new Rect(95f, y, 700f, 50f), words, style);
            y += style.fontSize * 1.35f;
        }
    }
}
