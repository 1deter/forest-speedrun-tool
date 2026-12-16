using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The rows of Edit HUD's pages (T-0743; mock
    // docs/mocks/T-0712-edithud.html rev 1b): one option a row - a tick,
    // a small choice of words, a - n + stepper, a slider - under grey
    // capital headings, no describing paragraphs. Drawn in the F2
    // window's body (window units, WinPx); each takes `ref y` and moves
    // it past itself. Nothing allocates: labels arrive as GUIContent.
    // ------------------------------------------------------------------
    public static class EditRows
    {
        public const float RowH = 28f, LinkH = 34f, HeadH = 26f, Gap = 4f;

        private static GUIStyle _head, _label, _go, _page, _back, _centre;
        private static object _for;

        private static void Ensure()
        {
            if (_head != null && ReferenceEquals(_for, UiKit.Palette)) return;
            _for = UiKit.Palette;
            _head = UiKit.Style(GUI.skin.label);
            _head.fontSize = 11;
            _head.fontStyle = FontStyle.Bold;
            _head.alignment = TextAnchor.LowerLeft;
            _head.normal.textColor = UiKit.DimColour;
            _head.wordWrap = false;
            _label = UiKit.Style(GUI.skin.label);
            _label.alignment = TextAnchor.MiddleLeft;
            _label.wordWrap = false;
            _label.clipping = TextClipping.Clip;
            _go = UiKit.Style(_label);
            _go.alignment = TextAnchor.MiddleRight;
            _go.fontSize = 12;
            _go.normal.textColor = UiKit.DimColour;
            _page = UiKit.Style(_label);
            _page.fontSize = 18;
            _back = UiKit.Style(_page);
            _back.normal.textColor = UiKit.DimColour;
            _back.hover.textColor = UiKit.Accent;
            _centre = UiKit.Style(_label);
            _centre.alignment = TextAnchor.MiddleCenter;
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
                Rect all = new Rect(0f, y, w, 30f);
                WinPx.Label(new Rect(0f, y, 18f, 30f), BackMark, _back);
                if (WinPx.Button(all, GUIContent.none, GUIStyle.none)) clicked = true;
                x = 22f;
            }
            WinPx.Label(new Rect(x, y, w - x, 30f), title, _page);
            y += 38f;
            return clicked;
        }

        private static readonly GUIContent BackMark = new GUIContent("‹");
        private static readonly GUIContent GoMark = new GUIContent("›");

        /// A grey capital heading over a group of rows.
        public static void Heading(ref float y, float w, GUIContent text)
        {
            Ensure();
            Rect tr = new Rect(0f, y + 8f, w, HeadH - 6f);
            // a band: it sticks at the top of a page that scrolls while its group is in view (T-0775)
            BlockFrame.Band(new Rect(0f, y, w, 8f + HeadH - 2f), tr, text, _head, Color.white);
            y += 8f;
            WinPx.Label(tr, text, _head);
            y += HeadH - 2f;
        }

        /// A tick and its words; returns the value after a click.
        public static bool Tick(ref float y, float w, bool on, GUIContent label)
        {
            Rect r = new Rect(0f, y, w, RowH - 4f);
            bool now = UiKit.Toggle(r, on, label);
            y += RowH;
            return now;
        }

        /// A row that opens a page: optional tick at the left (`tick` -1 =
        /// none, 0 off, 1 on), the name, a grey word and › at the right.
        /// `ticked` comes back with a tick's new value; true = the row was
        /// clicked (outside the tick). `picked` draws it marked.
        public static bool Link(ref float y, float w, int tick, GUIContent name, GUIContent summary, bool picked, out bool ticked)
        {
            Ensure();
            ticked = tick == 1;
            Rect row = new Rect(0f, y, w, LinkH - 4f);
            if (picked)
            {
                Color keep = GUI.color;
                GUI.color = new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0.18f);
                WinPx.DrawTexture(row, Texture2D.whiteTexture);
                GUI.color = UiKit.Accent;
                WinPx.DrawTexture(new Rect(0f, y, 3f, row.height), Texture2D.whiteTexture);
                GUI.color = keep;
            }
            float x = 6f;
            if (tick >= 0)
            {
                Rect tr = new Rect(x, y + (row.height - 22f) * 0.5f, 22f, 22f);
                ticked = UiKit.Toggle(tr, tick == 1, GUIContent.none);
                x += 28f;
            }
            float goW = summary != null && summary.text.Length > 0 ? Mathf.Min(w * 0.4f, WinPx.CalcSize(_go, summary).x + 22f) : 22f;
            Rect rest = new Rect(x, y, w - x, row.height);
            WinPx.Label(new Rect(x, y, w - x - goW, row.height), name, _label);
            if (summary != null && summary.text.Length > 0) WinPx.Label(new Rect(w - goW, y, goW - 16f, row.height), summary, _go);
            WinPx.Label(new Rect(w - 14f, y, 12f, row.height), GoMark, _go);
            bool clicked = WinPx.Button(rest, GUIContent.none, GUIStyle.none);
            y += LinkH;
            return clicked;
        }

        /// Words at the left, a choice of a few words at the right (one
        /// pressed); returns the choice after a click. Too narrow for one
        /// line, the choices go on the line under the words; wider than the
        /// page, they wrap onto as many lines as they need, each line's
        /// buttons sharing its width (never a word cut, tester run 36).
        public static int Choice(ref float y, float w, GUIContent label, GUIContent[] choices, int picked)
        {
            Ensure();
            float bw = 0f;
            for (int i = 0; i < choices.Length; i++) bw += ButtonW(choices[i]) + (i > 0 ? 2f : 0f);
            float lw = label != null && label.text.Length > 0 ? WinPx.CalcSize(_label, label).x + 10f : 0f;
            bool oneLine = bw <= w - lw;
            if (lw > 0f) WinPx.Label(new Rect(0f, y, oneLine ? Mathf.Max(20f, w - bw - 4f) : w, RowH - 4f), label, _label);
            int now = picked;
            if (oneLine)
            {
                float x = w - bw;
                for (int i = 0; i < choices.Length; i++)
                {
                    float cw = ButtonW(choices[i]);
                    if (UiKit.Toggle(new Rect(x, y, cw, RowH - 4f), i == picked, choices[i], GUI.skin.button) && i != picked) now = i;
                    x += cw + 2f;
                }
                y += RowH;
                return now;
            }
            // Under the words (when there are any), in lines of what fits.
            if (lw > 0f) y += RowH;
            // As many to a line as lets every line hold its share (2 + 2, not 3 + 1).
            int perLine = choices.Length;
            while (perLine > 1 && !LinesFit(choices, perLine, w)) perLine--;
            int lines = (choices.Length + perLine - 1) / perLine;
            perLine = (choices.Length + lines - 1) / lines;   // the same lines, filled evenly
            for (int start = 0; start < choices.Length; start += perLine)
            {
                int end = Mathf.Min(choices.Length, start + perLine);
                float used = 0f;
                for (int i = start; i < end; i++) used += ButtonW(choices[i]) + (i > start ? 2f : 0f);
                // The line's buttons share its width, each at least its own.
                float spare = Mathf.Max(0f, w - used) / (end - start);
                float x = 0f;
                for (int i = start; i < end; i++)
                {
                    float cw = ButtonW(choices[i]) + spare;
                    if (UiKit.Toggle(new Rect(x, y, cw, RowH - 4f), i == picked, choices[i], GUI.skin.button) && i != picked) now = i;
                    x += cw + 2f;
                }
                y += RowH;
            }
            return now;
        }

        private static bool LinesFit(GUIContent[] choices, int perLine, float w)
        {
            for (int start = 0; start < choices.Length; start += perLine)
            {
                float used = 0f;
                int end = Mathf.Min(choices.Length, start + perLine);
                for (int i = start; i < end; i++) used += ButtonW(choices[i]) + (i > start ? 2f : 0f);
                if (used > w) return false;
            }
            return true;
        }

        private static float ButtonW(GUIContent c)
        {
            return Mathf.Max(26f, WinPx.CalcSize(GUI.skin.button, c).x + 12f);
        }

        private static readonly GUIContent Minus = new GUIContent("-"), Plus = new GUIContent("+");

        /// Words, then - n + at the right; returns the step taken (-1, 0, 1).
        public static int Stepper(ref float y, float w, GUIContent label, GUIContent value, bool canDown, bool canUp)
        {
            Ensure();
            const float sw = 26f, vw = 40f;
            float x = w - sw * 2f - vw;
            WinPx.Label(new Rect(0f, y, x - 4f, RowH - 4f), label, _label);
            int step = 0;
            bool was = GUI.enabled;
            GUI.enabled = was && canDown;
            if (WinPx.Button(new Rect(x, y, sw, RowH - 4f), Minus)) step = -1;
            GUI.enabled = was;
            WinPx.Label(new Rect(x + sw, y, vw, RowH - 4f), value, _centre);
            GUI.enabled = was && canUp;
            if (WinPx.Button(new Rect(x + sw + vw, y, sw, RowH - 4f), Plus)) step = 1;
            GUI.enabled = was;
            y += RowH;
            return step;
        }

        /// Words, then a slider and its value at the right; returns the slider's value.
        public static float Slider(ref float y, float w, GUIContent label, float value, GUIContent shown)
        {
            Ensure();
            float lw = Mathf.Min(110f, w * 0.38f);
            float sw = Mathf.Max(40f, w - lw - 48f);
            WinPx.Label(new Rect(0f, y, lw, RowH - 4f), label, _label);
            float v = WinPx.HorizontalSlider(new Rect(lw, y + 6f, sw, 16f), value, 0f, 1f);
            WinPx.Label(new Rect(lw + sw + 4f, y, 44f, RowH - 4f), shown, _go);
            y += RowH;
            return v;
        }

        /// A grip row of a list the runner orders: ≡ at the right, the tick
        /// and words at the left. Returns the tick's value; `grip` is the
        /// grip's rect (the caller starts a drag there).
        public static bool GripRow(float y, float w, bool on, GUIContent label, out Rect grip)
        {
            Ensure();
            grip = new Rect(w - 24f, y, 24f, RowH - 4f);
            bool now = UiKit.Toggle(new Rect(0f, y, w - 28f, RowH - 4f), on, label);
            WinPx.Label(grip, GripMark, _centre);
            return now;
        }

        private static readonly GUIContent GripMark = new GUIContent("≡");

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
