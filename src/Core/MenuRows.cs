using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The menu look's rows (T-0748: Settings' pages and the first-start
    // box, mock docs/mocks/T-0712-settings.html rev 5a): flat text tinted
    // by GUI.color, one-pixel row lines, square ticks (yellow filled on,
    // a grey frame off), a key cap (a framed key name). Units are the
    // window's (WinPx); nothing is allocated per draw.
    // ------------------------------------------------------------------
    public static class MenuRows
    {
        public static readonly Color White = Color.white;
        /// The menu's own ground (a sticky band is drawn on it over the rows, T-0775).
        public static readonly Color Black = new Color(0f, 0f, 0f, 1f);
        public static readonly Color Dim = new Color(1f, 1f, 1f, 0.78f);
        public static readonly Color Grey = new Color(1f, 1f, 1f, 0.45f);
        public static readonly Color Faint = new Color(1f, 1f, 1f, 0.22f);
        public static readonly Color Yellow = new Color(0.89f, 0.765f, 0f, 1f);
        public static readonly Color Hover = new Color(0.89f, 0.765f, 0f, 0.86f);
        public static readonly Color Red = new Color(0.92f, 0.31f, 0.24f, 1f);
        public static readonly Color Line = new Color(0.149f, 0.149f, 0.149f, 1f);
        public static readonly Color BoxBg = new Color(0.067f, 0.067f, 0.067f, 1f);
        public static readonly Color BoxEdge = new Color(0.2f, 0.2f, 0.2f, 1f);

        private static readonly Dictionary<int, GUIStyle> _styles = new Dictionary<int, GUIStyle>();
        private static object _stylesFor;
        private static GUIStyle _flat;

        /// A white label style at `size` (tinted by GUI.color), one line, no padding.
        public static GUIStyle St(int size, TextAnchor a, bool bold)
        {
            if (!ReferenceEquals(_stylesFor, UiKit.Palette) || _flat == null)
            {
                _stylesFor = UiKit.Palette;
                _styles.Clear();
                _flat = new GUIStyle();
            }
            int key = (size * 16 + (int)a) * 2 + (bold ? 1 : 0);
            GUIStyle s;
            if (_styles.TryGetValue(key, out s)) return s;
            s = UiKit.Style(GUI.skin.label);
            s.fontSize = size;
            s.alignment = a;
            s.wordWrap = false;
            s.clipping = TextClipping.Overflow;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            s.normal.background = null; s.hover.background = null; s.active.background = null;
            s.normal.textColor = Color.white; s.hover.textColor = Color.white; s.active.textColor = Color.white;
            _styles[key] = s;
            return s;
        }

        /// A wrapping variant of St (a box's sentence).
        public static GUIStyle Wrap(int size)
        {
            int key = -1 - size;
            GUIStyle s;
            if (_styles.TryGetValue(key, out s) && ReferenceEquals(_stylesFor, UiKit.Palette)) return s;
            s = new GUIStyle(St(size, TextAnchor.UpperLeft, false));
            s.wordWrap = true;
            _styles[key] = s;
            return s;
        }

        /// A style that draws nothing: the click target over drawn rows.
        public static GUIStyle Flat { get { St(12, TextAnchor.MiddleLeft, false); return _flat; } }

        public static void Text(Rect r, GUIContent c, int size, TextAnchor a, Color tint, bool bold)
        {
            Color was = GUI.color;
            GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * was.a);
            WinPx.Label(r, c, St(size, a, bold));
            GUI.color = was;
        }

        public static void Text(Rect r, string c, int size, TextAnchor a, Color tint, bool bold)
        {
            Color was = GUI.color;
            GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * was.a);
            WinPx.Label(r, c, St(size, a, bold));
            GUI.color = was;
        }

        public static float Width(GUIContent c, int size, bool bold)
        {
            return WinPx.CalcSize(St(size, TextAnchor.MiddleLeft, bold), c).x;
        }

        public static bool Repaint { get { return Event.current != null && Event.current.type == EventType.Repaint; } }

        public static void Fill(Rect r, Color c)
        {
            if (!Repaint) return;
            Color was = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * was.a);
            WinPx.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = was;
        }

        /// One device pixel in window units.
        public static float Px { get { return WinPx.K > 0f ? 1f / WinPx.K : 1f; } }

        /// A row's top line, one pixel.
        public static void RowLine(float x, float y, float w) { Fill(new Rect(x, y, w, Px), Line); }

        public static void Frame(Rect r, Color c)
        {
            float p = Px;
            Fill(new Rect(r.x, r.y, r.width, p), c);
            Fill(new Rect(r.x, r.yMax - p, r.width, p), c);
            Fill(new Rect(r.x, r.y, p, r.height), c);
            Fill(new Rect(r.xMax - p, r.y, p, r.height), c);
        }

        /// A square tick at the right end of a row ending at `right`, centred on `cy`.
        public static void Tick(float right, float cy, bool on, bool hot)
        {
            Rect b = new Rect(right - 14f, cy - 7f, 14f, 14f);
            if (on) Fill(b, hot ? Hover : Yellow);
            else Frame(b, hot ? Hover : Grey);
        }

        /// A key cap: the key's name in a thin frame. Returns its width.
        public static float KeyCap(float x, float cy, GUIContent key, Color tint, int size = 10)
        {
            float w = Width(key, size, false) + 12f;
            Rect r = new Rect(x, cy - 9f, w, 18f);
            Frame(r, new Color(tint.r, tint.g, tint.b, tint.a * 0.4f));
            Text(r, key, size, TextAnchor.MiddleCenter, tint, false);
            return w;
        }

        /// The mouse is over `r` (no dropdown list open over it).
        public static bool Hot(Rect r) { return GUI.enabled && r.Contains(WinPx.Mouse) && !Dropdown.AnyOpen; }

        public static bool Click(Rect r) { return WinPx.Button(r, GUIContent.none, Flat); }

        /// A settings row with its answers at the right (T-0759): the picked
        /// one white with a yellow underline, the others grey; `off`: the row
        /// does not apply, all of it grey and dead. Returns the clicked
        /// answer, -1 when none.
        public static int AnswerRow(float x, float y, float w, float h, GUIContent label, GUIContent[] answers, int picked, bool off, int labelSize, int answerSize)
        {
            RowLine(x, y, w);
            Text(new Rect(x, y, w * 0.4f, h), label, labelSize, TextAnchor.MiddleLeft, off ? Faint : White, false);
            const float Gap = 16f;
            float right = x + w;
            int clicked = -1;
            for (int i = answers.Length - 1; i >= 0; i--)
            {
                float aw = Width(answers[i], answerSize, true);
                Rect r = new Rect(right - aw, y, aw, h);
                bool on = i == picked && !off;
                bool hot = !off && !on && Hot(r);
                Text(r, answers[i], answerSize, TextAnchor.MiddleCenter, off ? Faint : on ? White : hot ? Hover : Grey, true);
                if (on) Fill(new Rect(r.x, y + h * 0.5f + answerSize * 0.75f, aw, 2f), Yellow);
                if (!off && Click(r)) clicked = i;
                right -= aw + Gap;
            }
            return clicked;
        }

        /// A settings row whose answer is a list (T-0774, one list form): its row line, the
        /// label (the menu's yellow while the list is open, grey when `off`), the value with
        /// its chevron at the right and, open, the choices under it. Adds the row (and the
        /// open list) to `y`; returns the chosen item on its frame, else -1.
        public static int ListRow(float x, ref float y, float w, float h, GUIContent label, Dropdown dd, int picked, bool off, int labelSize, int answerSize)
        {
            RowLine(x, y, w);
            Text(new Rect(x, y, w * 0.4f, h), label, labelSize, TextAnchor.MiddleLeft, off ? Faint : dd.LabelTint(White), false);
            dd.Look(answerSize, Mathf.Round(h * 36f / 44f));
            bool was = GUI.enabled;
            GUI.enabled = was && !off;
            if (off) dd.Close();
            int p = dd.Draw(new Rect(x, y, w, h), picked, "");
            GUI.enabled = was;
            y += dd.Height;
            return p;
        }
    }
}
