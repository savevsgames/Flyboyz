using UnityEngine;

namespace Flyboyz.Runtime
{
    // All dimensions are GUI pixels. Reserve the bottom row for health.
    internal static class HudPanel
    {
        private const int Margin = 14;
        private static GUIStyle label;
        private static int Size => Mathf.Clamp(Mathf.RoundToInt(Screen.height / 49f), 17, 36);

        internal static void Practice(string text)
        {
            int font = Size;
            float width = Mathf.Min(Screen.width - 2*Margin, font*28);
            bool stack = width + HealthWidth + 3*Margin > Screen.width;
            Draw(text, Margin, width, stack ? HealthHeight : 0, font, TextAnchor.MiddleLeft);
        }

        private static float HealthWidth => Mathf.Min(Screen.width - 2*Margin, Size*14);
        private static float HealthHeight => (Size+4)*2 + 2*Margin;

        internal static void Health(string text) =>
            Draw(text, Screen.width-Margin-HealthWidth, HealthWidth, 0, Size+3, TextAnchor.MiddleCenter);

        internal static void Dialogue(string text)
        {
            float width = Mathf.Min(Screen.width-2*Margin, Size*56);
            Draw(text, (Screen.width-width)*.5f, width, HealthHeight, Size+6, TextAnchor.MiddleCenter);
        }

        private static void Draw(string text, float left, float width, float bottom, int font, TextAnchor align)
        {
            if (Event.current.type != EventType.Repaint || width <= 2*Margin) return;
            label ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontStyle = FontStyle.Bold };
            label.alignment = align;
            label.normal.textColor = Color.white;
            var content = new GUIContent(text);
            float inner = width-2*Margin;
            float height;
            do
            {
                label.fontSize = font--;
                height = Mathf.Ceil(label.CalcHeight(content,inner));
            } while (font >= 13 && height+4*Margin+bottom > Screen.height);
            float y = Screen.height-bottom-Margin-height-2*Margin;
            Color previous = GUI.color, ink = GUI.contentColor;
            GUI.color = new Color(.015f,.028f,.055f,.95f);
            GUI.DrawTexture(new Rect(left,y,width,height+2*Margin),Texture2D.whiteTexture);
            GUI.color = GUI.contentColor = Color.white;
            GUI.Label(new Rect(left+Margin,y+Margin,inner,height),content,label);
            GUI.contentColor = ink;
            GUI.color = previous;
        }
    }
}
