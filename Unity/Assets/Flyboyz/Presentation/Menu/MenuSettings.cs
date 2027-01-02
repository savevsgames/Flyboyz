using Flyboyz.Core;
using Flyboyz.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Flyboyz.Presentation.Menu
{
    public sealed partial class GameMenu
    {
        private static readonly string[] Names = { "Mouse speed", "Invert camera Y", "Effects volume", "Pilot health" };
        private PilotOptions options;
        private SparringDefense defense;
        private int selected;
        private bool settings, dirty;

        public Vector2 Look(Vector2 degrees) =>
            new Vector2(degrees.x * options.MouseSpeed, degrees.y * options.PitchSpeed);

        private void Awake() => ReadSettings();

        private void ReadSettings()
        {
            defense = GetComponent<SparringDefense>();
            options = PilotPreferences.Read(defense ? defense.HealthEnabled : PilotPreferences.HealthOr(true));
            selected = 0;
            settings = false;
        }

        private void Update()
        {
            if (!IsOpen) return;
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.tabKey.wasPressedThisFrame) settings = !settings;
            if (!settings) return;
            if (keys.upArrowKey.wasPressedThisFrame) selected = (selected + Names.Length - 1) % Names.Length;
            if (keys.downArrowKey.wasPressedThisFrame) selected = (selected + 1) % Names.Length;
            int change = (keys.rightArrowKey.wasPressedThisFrame ? 1 : 0) -
                (keys.leftArrowKey.wasPressedThisFrame ? 1 : 0);
            if (change == 0) return;
            var row = (OptionRow)selected;
            options.Adjust(row, change);
            PilotPreferences.Write(row, options);
            if (row == OptionRow.Health && defense) defense.SetHealthEnabled(options.Health);
            dirty = true;
        }

        private void DrawSettings(float y)
        {
            Line(ref y, title, "Settings");
            Line(ref y, faint, "Up / Down    Select       Left / Right    Change");
            y += 45;
            for (int i = 0; i < Names.Length; i++)
            {
                var style = selected == i ? title : text;
                string value = (OptionRow)i switch
                {
                    OptionRow.MouseSpeed => options.MouseSpeed.ToString("0.00") + "x",
                    OptionRow.InvertPitch => options.InvertPitch ? "On" : "Off",
                    OptionRow.Volume => options.VolumePercent + "%",
                    _ => options.Health ? "On" : "Off"
                };
                GUI.Label(new Rect(95, y, 470, 55), (selected == i ? ">   " : "     ") + Names[i], style);
                GUI.Label(new Rect(600, y, 280, 55), selected == i ? "<  " + value + "  >" : value, style);
                y += 78;
            }
            Line(ref y, faint, "Camera settings leave high and low strikes unchanged.");
            Line(ref y, faint, "Health off gives unlimited hits in regular combat.");
            Line(ref y, faint, "Changes save on this device when the menu closes.");
            y += 42;
            Line(ref y, text, "Tab    Gear and keys           M    Return to game");
        }
    }
}
