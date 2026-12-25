using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The menu look's primitives (T-0748): flat text tinted by GUI.color,
    // fills, frames, a key cap (a framed key name). The kit's rows built on
    // them - bands, ticks, words, values, numbers, actions - are in
    // MenuRows.Kit (T-0773). Units are the window's (WinPx); nothing is
    // allocated per draw.
    // ------------------------------------------------------------------
    public static partial class MenuRows
    {
        public static readonly Color White = Color.white;
        /// The menu's own ground (a sticky band is drawn on it over the rows, T-0775).
        public static readonly Color Black = new Color(0f, 0f, 0f, 1f);
        public static readonly Color Dim = new Color(1f, 1f, 1f, 0.78f);
        public static readonly Color Grey = new Color(1f, 1f, 1f, 0.45f);
        public static readonly Color Faint = new Color(1f, 1f, 1f, 0.22f);
        /// The overlay's one yellow, rgb(227, 195, 0) (T-0773): picked, changed, typing, the
        /// active tab. Every other copy reads this one (UiKit.MenuYellow, the palette's Accent).
        public static readonly Color Yellow = new Color(227f / 255f, 195f / 255f, 0f, 1f);
        public static readonly Color Hover = new Color(227f / 255f, 195f / 255f, 0f, 0.86f);
        /// A key hint's or an action's colour, its cap and its word alike: white, yellow only under the mouse,
        /// faint while it cannot act (docs/ux.md check 49; author, 2026-12-23).
        public static Color Hint(bool can, bool hot) { return !can ? Faint : hot ? Hover : White; }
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

        /// Wrapped text in the kit's font (Wrap), tinted: a box's sentence, a hint (T-0814).
        public static void TextWrapped(Rect r, GUIContent c, int size, Color tint)
        {
            Color was = GUI.color;
            GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * was.a);
            WinPx.Label(r, c, Wrap(size));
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

        /// A one-pixel frame inside `r`. The sides stop short of the top and bottom lines, so no
        /// corner pixel is drawn twice: a see-through colour (a key cap's edge) would show the
        /// corners as brighter dots (author, 2026-12-19, T-0962).
        public static void Frame(Rect r, Color c)
        {
            if (!Repaint) return;
            Color was = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * was.a);
            WinPx.Frame(r, Px, Texture2D.whiteTexture);
            GUI.color = was;
        }

        /// The hairline between the two columns of a split frame (author, 2026-12-19, T-0963: on
        /// every frame with a split): one device pixel, midway in the `gap` after the left
        /// column of `leftW`, from `top` to `bottom`. It is not a control: it takes no click and
        /// is not a scroll row.
        public static void ColumnRule(float leftW, float gap, float top, float bottom)
        {
            if (!ForestOverlay.Data.BoxLines.RuleShows(top, bottom)) return;
            Fill(new Rect(ForestOverlay.Data.BoxLines.RuleX(leftW, gap), top, Px, bottom - top), Line);
        }

        /// A key cap's text is never under this on the screen (docs/ux.md check 50; at 1024x768 a size 10
        /// cap drew 9 px, test plan 2026-12-25): every cap goes through CapPx.
        public const int CapMinPx = 11;

        /// `size` raised where the window's scale would draw it under CapMinPx.
        public static int CapPx(int size) { return ForestOverlay.Data.UiScale.AtLeastPx(size, WinPx.K, CapMinPx); }

        /// A cap's width as KeyCap draws it: its text at CapPx and `padX` of room.
        public static float CapWidth(GUIContent key, int size = 10, float padX = 12f) { return Width(key, CapPx(size), false) + padX; }

        /// A key cap: the key's name in a thin frame. Returns its width.
        public static float KeyCap(float x, float cy, GUIContent key, Color tint, int size = 10)
        {
            return KeyCap(x, cy, key, tint, size, 18f, 12f);
        }

        /// A key cap `h` high with `padX` of room beside its text in all (Edit HUD's foot is
        /// the mock's smaller cap, T-0969).
        public static float KeyCap(float x, float cy, GUIContent key, Color tint, int size, float h, float padX)
        {
            size = CapPx(size);
            float w = Width(key, size, false) + padX;
            Rect r = new Rect(x, cy - h * 0.5f, w, h);
            Frame(r, new Color(tint.r, tint.g, tint.b, tint.a * 0.4f));
            Text(r, key, size, TextAnchor.MiddleCenter, tint, false);
            return w;
        }

        /// The mouse is over `r` (no dropdown list open over it).
        public static bool Hot(Rect r) { return GUI.enabled && r.Contains(WinPx.Mouse) && !Dropdown.AnyOpen; }

        public static bool Click(Rect r) { return WinPx.Button(r, GUIContent.none, Flat); }

        /// A settings row whose answer is a list (T-0774, one list form): its row line, the
        /// label (the menu's yellow while the list is open, grey when `off`), the value with
        /// its chevron at the right and, open, the choices under it. Adds the row (and the
        /// open list) to `y`; returns the chosen item on its frame, else -1. `x`, `w` are the page's
        /// column (its band's extent): the row sits BandPad inside it.
        public static int ListRow(float x, ref float y, float w, float h, GUIContent label, Dropdown dd, int picked, bool off, int labelSize, int answerSize)
        {
            x += BandPad; w -= BandPad * 2f;   // a page's row: inside its band's extent (T-0882)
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
