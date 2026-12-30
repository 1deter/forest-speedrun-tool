using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Notes what a piece of the overlay draws, mark by mark, for the replay
    // of a run (T-2256; Data/DrawTrack): the overlay's rows on the game's options
    // pages. Texts and boxes come from WinPx, icons from Icons, while the
    // piece draws between Begin and End; nothing else is noted, and nothing
    // at all unless a recording asked in the last frame (Wanted).
    // A picture (the tint list's cubes) is not noted.
    // ------------------------------------------------------------------
    public static class DrawTape
    {
        private static readonly List<DrawMark> Now = new List<DrawMark>();
        private static int _wanted = -10, _drawn = -10;
        private static float _left;

        /// Between Begin and End of a piece that is noted.
        public static bool On { get; private set; }

        /// The recording asks for the next frame's marks.
        public static void Wanted() { _wanted = Time.frameCount; }

        /// What was drawn in this frame; null = nothing.
        public static List<DrawMark> Marks { get { return _drawn == Time.frameCount && Now.Count > 0 ? Now : null; } }

        /// Before a piece draws, on Repaint, with WinPx.K set.
        public static void Begin()
        {
            On = Time.frameCount - _wanted <= 1;
            if (!On) return;
            _drawn = Time.frameCount;
            _left = Screen.width * 0.5f / WinPx.K;
            Now.Clear();
        }

        public static void End() { On = false; }

        public static void Label(Rect r, string text, GUIStyle s)
        {
            if (string.IsNullOrEmpty(text)) return;
            DrawMark m = Mark(DrawMark.Words, r, GUI.color * s.normal.textColor);
            m.Size = s.fontSize;
            m.Anchor = (int)s.alignment;
            m.Bold = s.fontStyle == FontStyle.Bold;
            m.Rich = s.richText;
            m.Text = text;
            Now.Add(m);
        }

        public static void Fill(Rect r, Texture t)
        {
            if (ReferenceEquals(t, Texture2D.whiteTexture) || FlatBar.Owns(t)) Now.Add(Mark(DrawMark.Box, r, GUI.color));
        }

        public static void Icon(IconKind kind, float cx, float cy, float side, Color c)
        {
            DrawMark m = Mark(DrawMark.Icon, new Rect(cx, cy, side, side), c);
            m.Size = (int)kind;
            Now.Add(m);
        }

        private static DrawMark Mark(char what, Rect r, Color c)
        {
            DrawMark m = new DrawMark();
            m.What = what;
            m.X = DrawMark.Unit(r.x - _left);
            m.Y = DrawMark.Unit(r.y);
            m.W = DrawMark.Unit(r.width);
            m.H = DrawMark.Unit(r.height);
            Color32 b = c;
            m.Color = (uint)(b.r << 24 | b.g << 16 | b.b << 8 | b.a);
            m.Text = "";
            return m;
        }

        /// Draws marks of a run as they were, on a screen of any size. On Repaint, with WinPx.K set.
        public static void Draw(DrawTrack set, int[] of)
        {
            float left = Screen.width * 0.5f / WinPx.K;
            for (int i = 0; i < of.Length; i++)
            {
                DrawMark m = set.Marks[of[i]];
                Color c = new Color32((byte)(m.Color >> 24), (byte)(m.Color >> 16), (byte)(m.Color >> 8), (byte)m.Color);
                Rect r = new Rect(m.X + left, m.Y, m.W, m.H);
                if (m.What == DrawMark.Box) MenuRows.Fill(r, c);
                else if (m.What == DrawMark.Icon) { if (m.Size >= 0 && m.Size <= (int)IconKind.Dot) Icons.Draw((IconKind)m.Size, r.x, r.y, m.W, c); }
                else if (m.What == DrawMark.Words)
                {
                    GUIStyle s = MenuRows.St(m.Size, (TextAnchor)m.Anchor, m.Bold);
                    bool rich = s.richText;
                    s.richText = m.Rich;
                    try { MenuRows.Text(r, m.Text, m.Size, (TextAnchor)m.Anchor, c, m.Bold); }
                    finally { s.richText = rich; }
                }
            }
        }
    }
}
