using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Block scrolling for a frame drawn as it goes (T-0775; decisions.md
    // *Scroll bars*): the frame in place of an IMGUI scroll view. Every
    // control the frame draws (WinPx's Label / Button / Toggle / text
    // fields / slider, CrispText) notes its rect here; at the end of the
    // draw the rects that overlap are one block and each block's top is a
    // row of Data/BlockScroll - so the wheel moves one row, the view's top
    // and bottom edges are a row's, whatever the page draws, without the
    // page listing its rows. A group heading (EditRows.Heading, Settings'
    // headings) is a band: it sticks at the top while its group is in view.
    // A group or scroll view inside the frame is one block; an open
    // dropdown's list is not noted (Mute). Rows are taken from the Repaint
    // event's draw only (a control drawn only on Repaint still counts).
    //
    //     float cw = _frame.Begin(BarId, area, bg);   // content units from y 0
    //     ... draw at (x, y) in 0..cw ...
    //     _frame.End(y);
    //
    // An open list asks to be seen whole (Show): the view moves at the commit.
    // A frame that lays itself out at -offset (Settings) calls Watch(offset)
    // / Unwatch instead. Nothing allocates per draw.
    // ------------------------------------------------------------------
    public sealed class BlockFrame
    {
        public const float BarGap = 16f;
        private const int MaxDepth = 6;

        public readonly BlockScroll S = new BlockScroll();

        // the bands, by tag (the band's index in this draw): its words, the ground above it, its tick
        private GUIContent[] _bandContent = new GUIContent[4];
        private float[] _bandGap = new float[4];
        private int[] _bandTick = new int[4];
        private int _bands, _open = -1;
        private float _add;
        private Color _bg;
        private float _view, _bandW;
        private Rect _area;

        // the frames recording now, innermost last
        private static readonly BlockFrame[] _stack = new BlockFrame[MaxDepth];
        private static readonly int[] _nest = new int[MaxDepth];
        private static int _depth, _stackFrame = -1;
        private static EventType _stackEvent;

        /// The view's top and bottom in content units (a dropdown's DrawMenu takes them).
        public float ViewTop { get { return S.Offset; } }
        public float ViewBottom { get { return S.Offset + (S.Scrolls ? S.ClipH : _view); } }

        // ---- the frame -----------------------------------------------------

        /// Draws the bar (while it scrolls), opens the frame: content units from y 0 at the
        /// area's top. Returns the content's width (the bar's gap taken off while it scrolls).
        public float Begin(int id, Rect area, Color bg)
        {
            bool scrolls = S.Scrolls;
            float cw = area.width - (scrolls ? BarGap : 0f);
            // the wheel is read at End, so a list inside the frame that scrolls itself takes it first;
            // the track is the frame's height, so the bar keeps its size while it scrolls
            if (scrolls)
                FlatBar.DrawBlocks(id, new Rect(area.xMax - FlatBar.Width, area.y, FlatBar.Width, area.height), new Rect(0f, 0f, 0f, 0f), S);
            float clipH = S.Scrolls ? S.ClipH : area.height;
            _view = area.height;
            _area = area;
            _bg = bg;
            _bandW = cw;
            TakeHiddenClicks(new Rect(area.x, area.y, cw, area.height), clipH);
            float off = S.Offset;
            WinPx.BeginGroup(new Rect(area.x, area.y, cw, clipH));
            WinPx.BeginGroup(new Rect(0f, -off, cw, 100000f));
            Push(0f);
            return cw;
        }

        /// Ends the frame begun by Begin; `contentH` is the content's height (its last y).
        public void End(float contentH)
        {
            Pop();
            WinPx.EndGroup();
            DrawStuck();
            WinPx.EndGroup();
            Event e = Event.current;
            // an open in-place list took the wheel over itself (Dropdown.BeginFrame); elsewhere it is the page's (I-0194)
            if (e != null && e.type == EventType.ScrollWheel && S.Scrolls && GUI.enabled && _area.Contains(WinPx.Mouse))
            {
                S.Wheel(e.delta.y);
                e.Use();
            }
            Commit(contentH);
        }

        /// Records a frame that draws itself at -offset in its own clipped group (Settings):
        /// `offset` is S.Offset as laid out; `view` the frame's height; `bandW` a stuck band's width.
        public void Watch(float offset, float view, float bandW, Color bg)
        {
            _view = view;
            _bg = bg;
            _bandW = bandW;
            TakeHiddenClicks(new Rect(0f, 0f, bandW, view), S.Scrolls ? S.ClipH : view);
            Push(offset);
        }

        /// Ends Watch: draws a stuck band (in the frame's group), takes the rows.
        public void Unwatch(float contentH)
        {
            Pop();
            DrawStuck();
            Commit(contentH);
        }

        private void Commit(float contentH)
        {
            if (_open >= 0) { S.EndBand(_open, contentH); _open = -1; }
            Event e = Event.current;
            if (e != null && e.type == EventType.Repaint)
            {
                S.Commit(contentH, _view, 20f);
                if (_show) { _show = false; S.ShowWhole(_showTop, _showH); }
            }
        }

        // a span to bring wholly into view at the next commit (Show)
        private bool _show;
        private float _showTop, _showH;

        /// Brings `r` (the frame's units) wholly into view once this draw is committed, moving
        /// the view the least (an open list low on the page, T-0774 / I-0194): its rows are the
        /// frame's rows by then. Nothing outside a frame.
        public static void Show(Rect r)
        {
            if (_depth == 0 || _nest[_depth - 1] > 0) return;
            BlockFrame f = _stack[_depth - 1];
            f._show = true;
            f._showTop = r.y + f._add;
            f._showH = r.height;
        }

        // the press this frame swallowed: its release is swallowed too (any other release goes
        // through, so a drag that ends over a stuck band or the strip below lets go); dropped when
        // the frame was not drawn last frame or another press comes (Data/ReleaseSwallow, T-0774)
        private readonly ReleaseSwallow _swallow = new ReleaseSwallow();

        // A click on a stuck band or below the last whole row hits nothing under it.
        private void TakeHiddenClicks(Rect view, float clipH)
        {
            Event e = Event.current;
            _swallow.Drawn(Time.frameCount);
            if (e == null) return;
            if (e.type == EventType.MouseUp)
            {
                if (_swallow.Release()) e.Use();
                return;
            }
            if (e.type != EventType.MouseDown) return;
            _swallow.Press(false);
            if (!S.Scrolls) return;
            Vector2 m = WinPx.Mouse;
            if (!view.Contains(m)) return;
            float y = m.y - view.y;
            bool hidden = y > clipH;
            for (int c = 0; c < S.ColumnCount && !hidden; c++)
            {
                int st = S.ColumnStuck(c);
                if (st < 0) continue;
                float by = S.StuckY(st), bx = S.BandX(st);
                if (y >= by && y < by + S.Cover(st) && m.x - view.x >= bx && m.x - view.x < bx + S.BandW(st)) hidden = true;
            }
            if (hidden) { _swallow.Press(true); e.Use(); }
        }

        // The stuck bands over the rows, in the view's units.
        private void DrawStuck()
        {
            if (!S.Scrolls) return;
            DrawStuckBands();
            MenuRows.ForgetBand();   // a stuck band is in the frame's units, not those of what draws next (T-1049)
        }

        private void DrawStuckBands()
        {
            for (int c = 0; c < S.ColumnCount; c++)
            {
                int st = S.ColumnStuck(c);
                if (st < 0) continue;
                int tag = S.BandTag(st);
                if (tag < 0 || tag >= _bands || _bandContent[tag] == null) continue;
                float by = S.StuckY(st), bx = S.BandX(st), bw = S.BandW(st), g = S.StuckGap(st);
                // the ground above it opaque, so the row under it never shows through (a frame's bg
                // can be see-through); the band itself is the kit's (T-0773)
                if (g > 0f) MenuRows.Fill(new Rect(bx, by, bw, g), new Color(_bg.r, _bg.g, _bg.b, 1f));
                float pure = S.BandH(st) - _bandGap[tag];
                MenuRows.PaintBand(new Rect(bx, by + g, bw, pure), _bandContent[tag], _bandTick[tag], false);
                // the ground under it down to the next row, so the row it stands over is not shown cut (T-0887)
                float below = S.Cover(st) - g - pure;
                if (below > 0f) MenuRows.Fill(new Rect(bx, by + g + pure, bw, below), new Color(_bg.r, _bg.g, _bg.b, 1f));
            }
        }

        // ---- the record ----------------------------------------------------

        private void Push(float add)
        {
            Event e = Event.current;
            EventType t = e != null ? e.type : EventType.Ignore;
            // a frame left open by a module that threw: a new event starts a new stack
            if (_depth > 0 && (_stackFrame != Time.frameCount || _stackEvent != t)) _depth = 0;
            if (_depth == 0) { _stackFrame = Time.frameCount; _stackEvent = t; }
            if (_depth >= MaxDepth) return;
            _add = add;
            MenuRows.PageTop(-add);   // the frame's first row draws no rule (T-0900)
            _bands = 0;
            _open = -1;
            S.BeginRecord();
            _stack[_depth] = this;
            _nest[_depth] = 0;
            _depth++;
        }

        private void Pop()
        {
            if (_depth > 0 && ReferenceEquals(_stack[_depth - 1], this)) { _depth--; _stack[_depth] = null; MenuRows.PageTop(_depth > 0 ? -_stack[_depth - 1]._add : float.NaN); }   // an outer frame's top comes back (a list in a page)
        }

        /// A control drawn at `r` (the frame's units): WinPx and CrispText call it. True when
        /// the control lies wholly under a stuck band on a Repaint: a label or text skips its
        /// draw (a button or field still draws under the opaque band, so its control id stays).
        public static bool Note(Rect r)
        {
            if (_depth == 0) return false;
            int d = _depth - 1;
            if (_nest[d] > 0) return false;
            BlockFrame f = _stack[d];
            float top = r.y + f._add;
            f.S.Span(top, top + r.height);
            Event e = Event.current;
            return e != null && e.type == EventType.Repaint && f.S.ColumnCount > 0 && f.S.Hidden(r.x, r.width, top - f.S.Offset, r.height);
        }

        /// A group or scroll view opens inside the frame: one block, its insides not noted.
        public static void NestIn(Rect r)
        {
            if (_depth == 0) return;
            Note(r);
            _nest[_depth - 1]++;
        }

        public static void NestOut()
        {
            if (_depth == 0) return;
            if (_nest[_depth - 1] > 0) _nest[_depth - 1]--;
        }

        /// What follows is not part of the frame's rows (an open dropdown's list over them).
        public static void Mute() { if (_depth > 0) _nest[_depth - 1]++; }

        /// A column of groups ends at `bottom` (the frame's units) and the next column starts at
        /// the top again: the open group ends here, not at the next column's first band (T-0960).
        public static void ColumnEnd(float bottom)
        {
            if (_depth == 0 || _nest[_depth - 1] > 0) return;
            BlockFrame f = _stack[_depth - 1];
            if (f._open >= 0) { f.S.EndBand(f._open, bottom + f._add); f._open = -1; }
        }

        /// A group's heading row (`row`, the frame's units: `gap` of ground, then the band; a
        /// `tick` -1 none, 0 off, 1 on - MenuRows.Band records it): the row sticks at the top of
        /// the frame while its group (to the next band in its column, or the frame's end) is in view.
        public static void Band(Rect row, float gap, GUIContent content, int tick)
        {
            if (_depth == 0 || _nest[_depth - 1] > 0) return;
            BlockFrame f = _stack[_depth - 1];
            float top = row.y + f._add;
            if (f._open >= 0) f.S.EndBand(f._open, top);
            int tag = f._bands;
            if (tag == f._bandContent.Length)
            {
                int n = tag * 2;
                System.Array.Resize(ref f._bandContent, n);
                System.Array.Resize(ref f._bandGap, n);
                System.Array.Resize(ref f._bandTick, n);
            }
            f._bandContent[tag] = content;
            f._bandGap[tag] = gap;
            f._bandTick[tag] = tick;
            f._bands++;
            f.S.Span(top, top + row.height);
            f._open = f.S.MarkBand(row.x, Mathf.Min(row.width, f._bandW - row.x), top, row.height, tag, gap);
        }
    }
}
