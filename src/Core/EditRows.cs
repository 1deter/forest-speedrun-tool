using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The rows of Edit HUD's pages (T-0743; mock
    // docs/mocks/T-0712-edithud.html): one option a row, drawn from the
    // kit (Core/MenuRows.Kit, T-0773) at the side list's size - a band
    // heading, a plain tick at the right, underlined words, - n + as bare
    // marks, a hairline slider with its number typed in place (no box, no
    // unit). Drawn in the F2 window's body (window units, WinPx); each
    // takes `ref y` and moves it past itself. Nothing allocates: labels
    // arrive as GUIContent.
    // ------------------------------------------------------------------
    public static class EditRows
    {
        // Edit HUD at the mock's pitch (T-0890): 40 px a list row, 34 px a Values / option row, in the window's units
        // (1 unit = 1.40625 px at 1080p, so a mock px is 0.711 unit).
        public const float RowH = MenuRows.SideH, LinkH = MenuRows.SideH, ListRowH = MenuRows.ListH, HeadH = 26f, Gap = 4f;
        /// The ground over a band between groups.
        public const float BandGap = 12f;

        private static readonly RowLook Row = MenuRows.SideRow;
        private static readonly RowLook Link_ = new RowLook(LinkH, EditHudLayout.ValueLabelUnits, 10), ListLink_ = new RowLook(ListRowH, EditHudLayout.ListLabelUnits, 10);

        private static GUIStyle _label, _page, _back;
        private static object _for;

        private static void Ensure()
        {
            if (_label != null && ReferenceEquals(_for, UiKit.Palette)) return;
            _for = UiKit.Palette;
            _label = UiKit.Style(GUI.skin.label);
            _label.alignment = TextAnchor.MiddleLeft;
            _label.wordWrap = false;
            _label.clipping = TextClipping.Clip;
            _page = UiKit.Style(_label);
            _page.fontSize = 18;
            _page.clipping = TextClipping.Overflow;   // the box is the mock's line, lower than the letters with a foot (T-1618)
            _back = UiKit.Style(_page);
            _back.normal.textColor = Color.white;
            _back.hover.textColor = UiKit.Accent;
        }

        public static GUIStyle Label { get { Ensure(); return _label; } }

        /// The page's title; with `back`, a ‹ before it that goes back (true
        /// when it was clicked, the whole title is the button).
        public static bool Title(ref float y, float w, GUIContent title, bool back)
        {
            Ensure();
            bool clicked = false;
            float x = 0f;
            if (back)
            {
                Rect all = new Rect(0f, y, w, EditHudLayout.TitleBoxH);
                WinPx.Label(new Rect(0f, y, 18f, EditHudLayout.TitleBoxH), BackMark, _back);
                if (WinPx.Button(all, GUIContent.none, GUIStyle.none)) clicked = true;
                x = 22f;
            }
            WinPx.Label(new Rect(x, y, w - x, EditHudLayout.TitleBoxH), title, _page);
            y += TitleH;
            return clicked;
        }

        /// A page title step: the mock h1 line (29 px) and 14 px under it, 43 px.
        public const float TitleH = EditHudLayout.TitleH;

        private static readonly GUIContent BackMark = new GUIContent("\u2039");

        /// A band heading over a group of rows (the kit's band: #262626, white capitals; it
        /// sticks at the top of a page that scrolls while its group is in view, T-0775).
        public static void Heading(ref float y, float w, GUIContent text)
        {
            y = MenuRows.Band(0f, y, w, text, BandGap);
        }

        /// A bare action word on a page (ADD KEY, REMOVE: the mock's white capitals, no box, T-0835):
        /// its width, and the word drawn ending at `right`, lit under the pointer; true on a click.
        public const int WordSize = 13;
        /// A note under a row: a step below the rows' 12, over the values' 10 (T-1618).
        public const int NoteSize = 11;
        /// The kit's one bare action (MenuRows.Action), dead under an open list.
        public static float WordWidth(GUIContent text) { return MenuRows.ActionWidth(text, WordSize); }
        public static bool Word(float right, float y, GUIContent text, bool enabled)
        {
            float tw = WordWidth(text);
            return MenuRows.Action(new Rect(right - tw, y, tw, Row.H), text, WordSize, enabled && !Dropdown.AnyOpen, TextAnchor.MiddleRight);
        }

        /// A plain tick row: the words at the left, the tick at the right; returns the value
        /// after a click.
        public static bool Tick(ref float y, float w, bool on, GUIContent label)
        {
            return MenuRows.TickRow(0f, ref y, w, Row, label, on) ? !on : on;
        }

        /// A row that opens a page: optional tick at the left (`tick` -1 =
        /// none, 0 off, 1 on), the name, a grey word and the arrow at the right.
        /// `ticked` comes back with a tick's new value; true = the row was
        /// clicked (outside the tick). `picked` draws it marked.
        public static bool Link(ref float y, float w, int tick, GUIContent name, GUIContent summary, bool picked, out bool ticked)
        {
            return MenuRows.LeadRow(0f, ref y, w, Link_, tick, name, summary, picked, out ticked);
        }

        /// A Link row that cannot act now: grey, its tick as left, no arrow, no click. The caller
        /// draws why under it, from LinkTextX.
        public static void DeadLink(ref float y, float w, int tick, GUIContent name)
        {
            bool ticked;
            MenuRows.LeadRow(0f, ref y, w, Link_, tick, name, null, false, true, out ticked);
        }

        /// Where a Link row's words start, after its tick.
        public static float LinkTextX { get { return Link_.Pad + MenuRows.LeadText; } }

        /// A wrapped sentence of an Edit HUD page (why a row is grey, a problem, a state), in the rows'
        /// own font; returns the height used. Not UiText: that is the old skin's font (T-1612).
        public static float Note(float x, float y, float w, GUIContent text, bool bright)
        {
            if (text == null || string.IsNullOrEmpty(text.text) || w <= 0f) return 0f;
            float h = Mathf.Max(20f, WinPx.CalcHeight(MenuRows.Wrap(NoteSize), text, w));
            MenuRows.TextWrapped(new Rect(x, y, w, h), text, NoteSize, bright ? MenuRows.White : UiKit.DimColour);
            return h + 2f;
        }

        /// A row of Edit HUD's first list (the mock's 40 px rows, taller than a Values row's 34).
        public static bool ListLink(ref float y, float w, int tick, GUIContent name, GUIContent summary, bool picked, out bool ticked)
        {
            return MenuRows.LeadRow(0f, ref y, w, ListLink_, tick, name, summary, picked, out ticked);
        }

        /// Words at the left, a choose-one as underlined words at the right (on the line under
        /// the words when they do not fit beside them); returns the choice after a click.
        public static int Choice(ref float y, float w, GUIContent label, GUIContent[] choices, int picked)
        {
            int c = MenuRows.Choice(0f, ref y, w, Row, label, choices, picked, false);
            return c >= 0 ? c : picked;
        }

        /// As Choice, but returns the word clicked this frame, the lit one included; -1 with none.
        public static int ChoiceClick(ref float y, float w, GUIContent label, GUIContent[] choices, int picked)
        {
            return MenuRows.Choice(0f, ref y, w, Row, label, choices, picked, false);
        }

        private static readonly GUIContent Minus = new GUIContent("-"), Plus = new GUIContent("+");

        /// Words, then - n + at the right as bare marks; returns the step taken (-1, 0, 1).
        public static int Stepper(ref float y, float w, GUIContent label, GUIContent value, bool canDown, bool canUp)
        {
            return Stepper(0f, ref y, w, label, value, canDown, canUp);
        }

        /// The same in a column at `x` (the registry's Stepper).
        public static int Stepper(float left, ref float y, float w, GUIContent label, GUIContent value, bool canDown, bool canUp)
        {
            const float sw = 18f, vw = 30f;
            float x = left + w - MenuRows.Inset - sw * 2f - vw;
            MenuRows.RowLine(left, y, w);
            MenuRows.Text(new Rect(left, y, x - left - 4f, Row.H), label, Row.Label, TextAnchor.MiddleLeft, MenuRows.White, false);
            int step = 0;
            if (MenuRows.Action(new Rect(x, y, sw, Row.H), Minus, Row.Label, canDown, TextAnchor.MiddleCenter)) step = -1;
            MenuRows.Text(new Rect(x + sw, y, vw, Row.H), value, Row.Value, TextAnchor.MiddleCenter, MenuRows.White, true);
            if (MenuRows.Action(new Rect(x + sw + vw, y, sw, Row.H), Plus, Row.Label, canUp, TextAnchor.MiddleCenter)) step = 1;
            y += Row.H;
            return step;
        }

        // the slider number being typed (one at a time): its row's label is its id
        private static readonly CaretEdit _typed = new CaretEdit { Max = 6 };
        private static GUIContent _typedFor;
        private static readonly GUIContent _typedShown = new GUIContent("");
        private static float _typedValue = -1f;

        /// Words, a hairline slider and its number at the right; returns the slider's value
        /// (0..1). The number is typed in place when clicked (`shownMin`..`shownMax` is what the
        /// number reads at either end of the slider: 0..100 for a percentage).
        public static float Slider(ref float y, float w, GUIContent label, float value, GUIContent shown, float shownMin, float shownMax)
        {
            return Slider(0f, ref y, w, label, value, shown, shownMin, shownMax);
        }

        /// The same in a column at `left` (the registry's Fraction).
        public static float Slider(float left, ref float y, float w, GUIContent label, float value, GUIContent shown, float shownMin, float shownMax)
        {
            bool typing = _typed.Active && ReferenceEquals(_typedFor, label);
            float result = value;
            if (typing)
            {
                // a click anywhere else keeps what was typed
                Event e = Event.current;
                bool commit = e != null && e.type == EventType.MouseDown;
                CaretEdit.Result r = MenuRows.TypeKeys(_typed);
                if (r == CaretEdit.Result.Cancel) { _typed.Cancel(); typing = false; }
                else if (r == CaretEdit.Result.Commit || commit)
                {
                    float v;
                    if (SliderNumber.TryParse(_typed.Commit(), shownMin, shownMax, out v)) _typedValue = SliderNumber.Fraction(v, shownMin, shownMax);
                    typing = false;
                }
                if (typing && !ReferenceEquals(_typedShown.text, _typed.Text)) _typedShown.text = _typed.Text;
            }
            // a typed number lands once, on the next draw of its row
            if (!typing && _typedValue >= 0f && ReferenceEquals(_typedFor, label)) { result = _typedValue; _typedValue = -1f; _typedFor = null; }
            float at;
            int id = label != null ? label.GetHashCode() : 1;
            int hit = MenuRows.Number(left, ref y, w, Row, id, label, value, typing ? _typedShown : shown, typing, false, out at);
            if (hit == MenuRows.NumClick) { _typedFor = label; _typedValue = -1f; _typed.Begin(1, shown != null ? shown.text.TrimEnd((char)37) : "", true); _typedShown.text = ""; }
            else if (hit == MenuRows.NumDrag || hit == MenuRows.NumDrop) result = at;
            else if (MenuRows.Dragging(id)) result = MenuRows.DragFraction;
            return result;
        }

        /// A slider whose number reads 0..100.
        public static float Slider(ref float y, float w, GUIContent label, float value, GUIContent shown)
        {
            return Slider(ref y, w, label, value, shown, 0f, 100f);
        }

        /// A number is being typed on an Edit HUD page (Esc puts it back first).
        public static bool Typing { get { return _typed.Active; } }

        /// Ends the typing with nothing kept (Esc, or the page left).
        public static void CancelTyping() { if (_typed.Active) _typed.Cancel(); _typedFor = null; }

        /// A grip row of a list the runner orders: the tick at the left, the words, the handle at
        /// the right. Returns the tick's value; `grip` is the handle's rect (the caller starts a drag there).
        public static bool GripRow(float y, float w, bool on, GUIContent label, out Rect grip)
        {
            return MenuRows.GripRow(0f, y, w, Row, on, label, out grip);
        }

        // --- the picked element's frame on screen (mock rev 3b) -----------------------

        private const float Dash = 7f, DashGap = 5f, FrameOff = 3f, FrameW = 2f;

        /// The picked element's dashed accent frame, 3 px outside `r` (the
        /// mock's rev 3b: no resize square; any edge or corner sizes it).
        /// Elements not picked have no frame. Repaint only, no allocation.
        public static void DashedFrame(Rect r)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            Rect f = new Rect(r.x - FrameOff, r.y - FrameOff, r.width + 2f * FrameOff, r.height + 2f * FrameOff);
            Color keep = GUI.color;
            GUI.color = UiKit.Accent;
            for (float x = f.x; x < f.xMax; x += Dash + DashGap)
            {
                float len = Mathf.Min(Dash, f.xMax - x);
                WinPx.DrawTexture(new Rect(x, f.y, len, FrameW), Texture2D.whiteTexture);
                WinPx.DrawTexture(new Rect(x, f.yMax - FrameW, len, FrameW), Texture2D.whiteTexture);
            }
            for (float y = f.y; y < f.yMax; y += Dash + DashGap)
            {
                float len = Mathf.Min(Dash, f.yMax - y);
                WinPx.DrawTexture(new Rect(f.x, y, FrameW, len), Texture2D.whiteTexture);
                WinPx.DrawTexture(new Rect(f.xMax - FrameW, y, FrameW, len), Texture2D.whiteTexture);
            }
            GUI.color = keep;
        }

        /// Which edges of the frame around `r` the point `m` is on, `grab`
        /// either side of the dashed line: 1 right, 4 left, 2 bottom, 8 top
        /// (a corner is two); 0 = none.
        public static int FrameEdges(Rect r, Vector2 m, float grab)
        {
            Rect f = new Rect(r.x - FrameOff, r.y - FrameOff, r.width + 2f * FrameOff, r.height + 2f * FrameOff);
            if (m.x < f.x - grab || m.x > f.xMax + grab || m.y < f.y - grab || m.y > f.yMax + grab) return 0;
            int edges = 0;
            if (Mathf.Abs(m.x - f.xMax) <= grab) edges |= 1;
            else if (Mathf.Abs(m.x - f.x) <= grab) edges |= 4;
            if (Mathf.Abs(m.y - f.yMax) <= grab) edges |= 2;
            else if (Mathf.Abs(m.y - f.y) <= grab) edges |= 8;
            return edges;
        }

        /// A thin accent line where a dragged row will land.
        public static void DropLine(float y, float w)
        {
            Color keep = GUI.color;
            GUI.color = UiKit.Accent;
            WinPx.DrawTexture(new Rect(0f, y - 1f, w, 2f), Texture2D.whiteTexture);
            GUI.color = keep;
        }
    }
}
