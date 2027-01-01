using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The fullscreen menu's scroll bar (T-0622, the okayed mock): a flat
    // square block on a faint track, no arrows, no rounding. IMGUI's own
    // bars are replaced the same way for every scroll view in the menu
    // (UiKit's skin); this one is for the lists that move a whole row at a
    // time (the board, the splits, an open dropdown): the first row is the
    // list's own int, the math is Data/RowScroll.
    // ------------------------------------------------------------------
    public static class FlatBar
    {
        public const float Width = 8f;
        public const float MinThumb = 24f;

        private static readonly Color TrackColour = new Color(1f, 1f, 1f, 0.06f);
        private static readonly Color ThumbColour = new Color(1f, 1f, 1f, 0.40f);
        private static readonly Color ThumbHot = MenuRows.Hover;
        private static Texture2D _white;
        private static int _dragId;
        private static float _grab;

        private static Texture2D White()
        {
            if (_white == null)
            {
                _white = new Texture2D(1, 1);
                _white.SetPixel(0, 0, Color.white);
                _white.Apply();
            }
            return _white;
        }

        /// The bar's own white, for DrawTape.
        internal static bool Owns(Texture t) { return _white != null && ReferenceEquals(t, _white); }

        private static void Fill(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            WinPx.DrawTexture(r, White());
            GUI.color = was;
        }

        /// Draws the bar only: the open list's, which reads its own press and drag (Core/Dropdown). `hot`: dragged or under the pointer.
        public static void Paint(Rect track, int total, int visible, int first, bool hot)
        {
            if (total <= visible || Event.current == null || Event.current.type != EventType.Repaint) return;
            float off, len;
            RowScroll.Thumb(track.height, total, visible, first, MinThumb, out off, out len);
            Fill(track, TrackColour);
            Fill(new Rect(track.x, track.y + off, track.width, len), hot ? ThumbHot : ThumbColour);
        }

        /// The bar with its wheel, drag and track click; returns the list's first row.
        /// `list` is the area the wheel counts over (the track included).
        public static int Draw(int id, Rect track, Rect list, int total, int visible, int first)
        {
            first = RowScroll.Clamp(first, total, visible);
            Event e = Event.current;
            if (e == null || total <= visible) return first;
            Vector2 m = WinPx.Mouse;
            float off, len;
            RowScroll.Thumb(track.height, total, visible, first, MinThumb, out off, out len);
            Rect thumb = new Rect(track.x, track.y + off, track.width, len);
            bool hot = _dragId == id || (!Dropdown.AnyOpen && thumb.Contains(m));

            if (e.type == EventType.ScrollWheel && GUI.enabled && list.Contains(m) && !Dropdown.AnyOpen)
            {
                first = RowScroll.Wheel(first, e.delta.y, total, visible);
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && GUI.enabled && track.Contains(m))
            {
                _dragId = id;
                _grab = thumb.Contains(m) ? m.y - thumb.y : len * 0.5f;
                first = RowScroll.FirstAt(track.height, len, m.y - track.y - _grab, total, visible);
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && _dragId == id)
            {
                first = RowScroll.FirstAt(track.height, len, m.y - track.y - _grab, total, visible);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && _dragId == id)
            {
                _dragId = 0;
                e.Use();
            }
            else if (e.type == EventType.Repaint)
            {
                Fill(track, TrackColour);
                Fill(thumb, hot ? ThumbHot : ThumbColour);
            }
            return first;
        }

        /// The bar of a block-scrolled frame (Data/BlockScroll, T-0775) with its wheel,
        /// drag and track click; true when the view moved. `list` is the area the
        /// wheel counts over (the track included). Nothing is drawn while it fits.
        public static bool DrawBlocks(int id, Rect track, Rect list, BlockScroll s)
        {
            Event e = Event.current;
            if (e == null || s == null || !s.Scrolls) return false;
            Vector2 m = WinPx.Mouse;
            float off, len;
            s.Thumb(track.height, MinThumb, out off, out len);
            Rect thumb = new Rect(track.x, track.y + off, track.width, len);
            bool hot = _dragId == id || (!Dropdown.AnyOpen && thumb.Contains(m));
            int was = s.Clamp(s.First);

            if (e.type == EventType.ScrollWheel && GUI.enabled && list.Contains(m) && !Dropdown.AnyOpen)
            {
                s.Wheel(e.delta.y);
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && GUI.enabled && track.Contains(m))
            {
                _dragId = id;
                _grab = thumb.Contains(m) ? m.y - thumb.y : len * 0.5f;
                s.DragTo(track.height, len, m.y - track.y - _grab);
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && _dragId == id)
            {
                s.DragTo(track.height, len, m.y - track.y - _grab);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && _dragId == id)
            {
                _dragId = 0;
                e.Use();
            }
            else if (e.type == EventType.Repaint)
            {
                Fill(track, TrackColour);
                Fill(thumb, hot ? ThumbHot : ThumbColour);
            }
            return s.First != was;
        }

        /// The bar's look alone for a list moved by keys (no cursor): `off` / `len` from RowScroll.Thumb.
        public static void PaintAt(Rect track, float off, float len)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            Fill(track, TrackColour);
            Fill(new Rect(track.x, track.y + off, track.width, len), ThumbColour);
        }
    }
}
