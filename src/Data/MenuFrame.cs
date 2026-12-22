using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The fullscreen menu's frame (T-0622; the okayed mock rev 10,
    // docs/mocks/T-0622.html). Everything is in the game's menu units: the
    // screen is 800 units high at every resolution (the pause menu's
    // UIRoot, docs/game-notes.md *How the pause menu is built*), so one
    // unit is Screen.height / 800 pixels and the width is 800 x the aspect.
    // Pure: the draw code asks, this answers.
    // ------------------------------------------------------------------
    public static class MenuFrame
    {
        public const float Height = 800f;
        /// The game's left edge: its Options rows and the pause list sit 72-76 units in.
        public const float Margin = 72f;
        // The rows' heights are the T-0712 mocks' (1920x1080 stage, 1.35 px a unit), measured on the
        // drawn glyphs against the PC tester's shots (T-0880): the title's capitals centred 41 units
        // down, the tab row's 84, BACK's 757, the body to 970 px. Were 24 / 80.5 / 730 / 712 (the
        // T-0622 mock rev 10), 8, 4 and 14 units higher than the mocks.
        /// The title row's top (OVERLAY and EDIT HUD share it): an 18-unit line.
        public const float TitleTop = 32.5f;
        /// The tab row is centred on this line, so a smaller tab size keeps the space above and below even.
        public const float TabCentre = 84.5f;
        public const float ContentTop = 126f;
        /// Where the tab names begin, in screen pixels: the largest tab size's line (a notice stays above it).
        public static float TabsTextTop(int screenH) { return (TabCentre - MenuTabs.Sizes[0] * 0.5f) * Scale(screenH); }
        /// A mock's pixels (the T-0712 stage, 1920x1080) in units.
        public const float PxPerUnit = 1.35f;
        public static float Units(float mockPx) { return mockPx / PxPerUnit; }
        // Where a tab's body starts, from the T-0712 mocks (T-0881): the sub-page row is at mock 176 on every
        // tab (ContentTop's own place); the body under it differs per tab. Offsets are from ContentTop.
        /// A tab with no sub-page row (Updates, Practice): the body at mock 200 px.
        public static readonly float BodyPlain = Units(200f) - ContentTop;
        /// The 100% tab's list under its ALL / MISSING row: mock 226 px.
        public static readonly float BodyList = Units(226f) - ContentTop;
        /// A sub-page tab's (Settings, Views) first row or band: mock 250 px.
        public static readonly float BodyPaged = Units(250f) - ContentTop;
        /// Between the words of a sub-page row, and between a page's groups: the mocks' 26 px.
        public const float SubGap = 19.3f;
        /// The sub-page row's type (Settings, Views, Deaths, 100%): the mocks' 22 px, 16 units.
        public const int SubSize = 16;
        /// The 100% tab's FOUND / MISSING word beside the total: the mock's 13 px, 10 units, and
        /// the 12 px (9 units) between it and the number.
        public const int TotalWordSize = 10;
        public static readonly float TotalWordGap = Units(12f);
        // A page's column in the T-0712 mocks (Settings, Views, Practice settings; T-0882): the rows are 640 px
        // wide and the band over them hangs 10 px past both sides (660 px, its text on the rows' left edge); two
        // columns sit 724 px apart. Views' rows are 500 px (band 520), its PREVIEW band 492 over a 472 px frame.
        /// How far a band hangs past its rows on each side, and the inset of the band's own text: 10 px.
        public const float BandHang = 7.4f;
        /// A page column's band: the rows' 640 px and a hang each side (660 px).
        public const float ColW = 488.9f;
        /// Between two page columns' bands: 64 px (the pitch stays 724 px).
        public const float ColGap = 47.4f;
        /// A slider's track ends this far before its number (the Views mock: 52 px from the rows' edge, the number 44 units).
        public const float SliderNumGap = 8f;
        /// A slider's track where a page draws the mocks' 120 px (Views, Paint, first open).
        public const float SliderMockW = 89f;
        public const float ContentBottom = 718.5f;
        /// BACK's 26-unit line (ESC's cap and the tab's footer share it).
        public const float BackTop = 744f;

        /// Pixels per unit.
        public static float Scale(int screenH) { return screenH < 1 ? 1f : screenH / Height; }

        /// The screen's width in units.
        public static float Width(int screenW, int screenH) { return screenH < 1 ? screenW : screenW * Height / screenH; }

        /// A tab's width (what the 72-unit edges leave).
        public static float ContentWidth(float screenUnitsW) { return Math.Max(200f, screenUnitsW - Margin * 2f); }

        public static float ContentHeight { get { return ContentBottom - ContentTop; } }

        /// The Runs tab packs tighter below this content width (4:3 is ~923 units, 16:9 ~1278).
        public const float NarrowBelow = 1100f;

        public static bool Narrow(float contentWidth) { return contentWidth < NarrowBelow; }
    }

    /// The hairline above a menu row (T-0900; mocks T-0712-deaths / -views, ui-pass 5.3: "no rule
    /// above the first row"): a rule over every row but a frame's first and the one right under a band.
    public static class RowRule
    {
        /// True when the row at (`x`, `y`) draws no rule: `y` is the frame's top (`pageTop`, NaN when
        /// none draws), or the row sits right under the band that ended at (`bandEndX`, `bandEndY`).
        public static bool None(float y, float x, float pageTop, float bandEndX, float bandEndY)
        {
            if (Math.Abs(y - pageTop) < 0.5f) return true;
            return Math.Abs(y - bandEndY) < 0.5f && Math.Abs(x - bandEndX) < 0.5f;
        }
    }

    /// A slider row's track: at its place before the number, but never under the row's label -
    /// a long label pushes the track's left edge right and the track gets shorter (T-0880: Views'
    /// "Skip bigger than (m)" ran into its track).
    public static class SliderFit
    {
        /// The track's left edge and width, for a track that ends at `trackRight` and is `width`
        /// long when it fits, a label that ends at `labelRight`, `gap` between them, and a track
        /// never shorter than `minWidth` (then it may meet the label: a too-narrow row).
        public static float Left(float trackRight, float width, float labelRight, float gap, float minWidth, out float fitted)
        {
            float left = trackRight - width;
            if (left < labelRight + gap) left = Math.Min(labelRight + gap, trackRight - minWidth);
            fitted = trackRight - left;
            return left;
        }
    }

    /// The tab row's size steps: the game's own tab size when the row fits,
    /// else the largest step down that does (the practice file's longer row).
    public static class MenuTabs
    {
        // 17 and 15: the Dev build's 11 tabs at 4:3 (1024x768) did not fit at 19 (T-0755).
        public static readonly int[] Sizes = { 30, 26, 22, 19, 17, 15 };
        public static readonly float[] Gaps = { 44f, 34f, 26f, 20f, 16f, 13f };

        /// The row's width at a step: the tabs' widths and the gaps between.
        public static float RowWidth(float[] tabWidths, int count, float gap)
        {
            float w = 0f;
            for (int i = 0; i < count; i++) w += tabWidths[i];
            return count > 1 ? w + gap * (count - 1) : w;
        }

        /// The first step whose row fits `avail`; the last step when none does.
        /// `widths[step][tab]` are the tabs' measured widths at that step's size.
        public static int Pick(float[][] widths, int count, float avail)
        {
            int last = Sizes.Length - 1;
            for (int s = 0; s < Sizes.Length && s < widths.Length; s++)
            {
                if (RowWidth(widths[s], count, Gaps[s]) <= avail) return s;
                last = s;
            }
            return last;
        }
    }

    /// Whole-row scrolling for the menu's lists: the wheel moves one row, so
    /// a row is never cut by the frame and no two table lines meet.
    public static class RowScroll
    {
        public static int MaxFirst(int total, int visible) { return Math.Max(0, total - Math.Max(1, visible)); }

        public static int Clamp(int first, int total, int visible)
        {
            int max = MaxFirst(total, visible);
            return first < 0 ? 0 : first > max ? max : first;
        }

        /// The row Enter takes from a list that scrolls: the first on screen, -1 when it is empty (T-1050).
        public static int EnterRow(int first, int total, int visible) { return total <= 0 ? -1 : Clamp(first, total, visible); }

        /// The wheel's rows: IMGUI reports about 3 per notch and sums notches
        /// in one frame; down (positive) is further down the list. One notch = one row.
        public static int WheelRows(float deltaY)
        {
            if (deltaY == 0f) return 0;
            int n = (int)Math.Round(Math.Abs(deltaY) / 3f);
            if (n < 1) n = 1;
            return deltaY > 0f ? n : -n;
        }

        public static int Wheel(int first, float deltaY, int total, int visible)
        {
            return Clamp(first + WheelRows(deltaY), total, visible);
        }

        /// The scroll bar's block inside a track of `track` units.
        public static void Thumb(float track, int total, int visible, int first, float minLen, out float offset, out float length)
        {
            if (total <= visible || total <= 0 || track <= 0f) { offset = 0f; length = track; return; }
            length = Math.Max(minLen, track * visible / total);
            if (length > track) length = track;
            int max = MaxFirst(total, visible);
            offset = max == 0 ? 0f : (track - length) * Clamp(first, total, visible) / max;
        }

        /// The first row for a block dragged to `offset` (the inverse of Thumb).
        public static int FirstAt(float track, float length, float offset, int total, int visible)
        {
            int max = MaxFirst(total, visible);
            float room = track - length;
            if (max == 0 || room <= 0f) return 0;
            return Clamp((int)Math.Round(offset / room * max), total, visible);
        }

        /// Where YOUR row is drawn: sticky to the bottom edge while it is below
        /// the view, in place at its rank, sticky to the top once scrolled past
        /// (one row, not a pinned copy). Returns the slot (0 = the top row of
        /// the view) and the place; -1 when there is no such row.
        public static int StickySlot(int yourIndex, int first, int visible, out StickyPlace place)
        {
            place = StickyPlace.None;
            if (yourIndex < 0 || visible < 1) return -1;
            if (yourIndex < first) { place = StickyPlace.Top; return 0; }
            if (yourIndex >= first + visible) { place = StickyPlace.Bottom; return visible - 1; }
            place = StickyPlace.InPlace;
            return yourIndex - first;
        }
    }

    public enum StickyPlace { None, Top, InPlace, Bottom }

    /// Which element draws which table line (the okayed mock: no line ever
    /// doubles, at any scroll position): every row draws only its TOP line,
    /// a heading none, a list's frame one bottom line, TOTAL only its bottom line.
    public static class TableLines
    {
        public enum Kind { Heading, Row, ListFrame, Total }

        public static bool Top(Kind k) { return k == Kind.Row; }
        public static bool Bottom(Kind k) { return k == Kind.ListFrame || k == Kind.Total; }

        /// A list of `rows` whole rows: the rows, then the frame's one line.
        public static float ListHeight(int rows, float rowH, float line) { return rows * rowH + line; }

        /// The y of every line a list draws with its first row at `first`, rows
        /// `visible` high, written into `ys` (rows' tops, then the frame's bottom
        /// line); returns the count. They are all different: a line is drawn once.
        public static int Ys(int visible, float rowH, float line, float[] ys)
        {
            int n = 0;
            for (int i = 0; i < visible && n < ys.Length; i++) ys[n++] = i * rowH;
            if (n < ys.Length) ys[n++] = visible * rowH;
            return n;
        }
    }

    /// A text that is too long ends in "..." (T-0624), leaving a gap before the next column.
    public static class TextCut
    {
        /// Whether a one-line note fits the free space at the right of a row
        /// (its measured width plus a gap); when it does not, it goes under the row.
        public static bool FitsBeside(float textWidth, float free, float gap)
        {
            return free > 0f && textWidth + gap <= free;
        }

        /// The " 12" a name ends in ("Checkpoint 12"), or "": kept after the "..." of a cut name so
        /// numbered names still differ.
        public static string NumberTail(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            int i = text.Length;
            while (i > 0 && text[i - 1] >= '0' && text[i - 1] <= '9') i--;
            if (i == text.Length || i < 2 || text[i - 1] != ' ') return "";
            return text.Substring(i - 1);
        }

        /// A name cut to `room`: the number it ends in stays after the dots ("Check... 12") while that
        /// fits, else the plain cut, else nothing; what comes back is never wider than the room.
        public static string NumberedEllipsis(string text, float room, Func<string, float> width)
        {
            if (string.IsNullOrEmpty(text) || width(text) <= room) return text ?? "";
            string tail = NumberTail(text);
            if (tail.Length > 0)
            {
                string head = text.Substring(0, text.Length - tail.Length);
                for (int len = head.Length - 1; len >= 1; len--)
                {
                    string cut = head.Substring(0, len).TrimEnd() + "..." + tail;
                    if (width(cut) <= room) return cut;
                }
                // Too narrow for a letter: the number still wins the last pixels, so two
                // checkpoints never read the same ("... 2", then "2"; PC check 2026-12-22, T-1136).
                string dots = "..." + tail;
                if (width(dots) <= room) return dots;
                string bare = tail.Trim();
                if (width(bare) <= room) return bare;
            }
            return EllipsisOr(text, room, width, "");
        }

        public static string Ellipsis(string text, float room, Func<string, float> width)
        {
            if (string.IsNullOrEmpty(text) || width(text) <= room) return text;
            int len = text.Length;
            while (len > 1 && width(text.Substring(0, len).TrimEnd() + "...") > room) len--;
            return text.Substring(0, len).TrimEnd() + "...";
        }

        /// Ellipsis, or `fallback` when even the cut does not fit (the room is smaller than a
        /// letter and its "...": the Runs board's runner-name filter falls back to OWN RUNS).
        public static string EllipsisOr(string text, float room, Func<string, float> width, string fallback)
        {
            string cut = Ellipsis(text, room, width);
            if (string.IsNullOrEmpty(cut) || width(cut) <= room) return cut;
            return fallback;
        }
    }

    /// The Runs tab's table columns and the sign every delta reads in.
    public static class MenuColumns
    {
        /// Fixed column widths (the flexible first column takes the rest), wide / narrow:
        /// your run: TIME, SEGMENT, [BEST SEGMENT], VS.
        public static float[] Own(bool narrow)
        {
            return narrow ? new[] { 84f, 84f, 140f } : new[] { 104f, 104f, 126f, 160f };
        }

        /// A board run against your pick: THEM, the pick, SEGMENT.
        public static float[] Them(bool narrow)
        {
            return narrow ? new[] { 90f, 140f, 90f } : new[] { 120f, 170f, 120f };
        }

        /// 4:3 drops the BEST SEGMENT column.
        public static bool ShowBestSegment(bool narrow) { return !narrow; }

        /// A delta from the runner's side: + (red) = you lose time. `them` and
        /// `you` are the two times, seconds; NaN stays NaN.
        public static double YourSide(double them, double you) { return you - them; }

        /// The own-run table's last column head: "VS BEST", "VS AVERAGE", "VS BEST SEGMENTS",
        /// "VS <RUNNER>" for a board run.
        public static string VsHead(string compareName)
        {
            string n = (compareName ?? "").ToUpperInvariant();
            if (n.StartsWith("MY ")) n = n.Substring(3);
            return "VS " + n;
        }
    }
}

namespace ForestOverlay.Data
{
    /// The Runs tab's category row beside START RUN (T-0622, I-0041; the side mock
    /// docs/mocks/T-0622-categories.html rev 3, option D). The categories step down
    /// 18 -> 16 -> 14 (the gap with them) to stay on one line; if 14 does not fit
    /// they go back to 18 and wrap, START RUN staying on the first line's centre.
    /// Nothing reaches past `Avail`, so no click area touches START RUN; a name
    /// wider than `Avail` is cut ("..." via TextCut). Pure and cached by the caller.
    public sealed class CategoryRowLayout
    {
        public static readonly int[] Sizes = { 18, 16, 14 };
        public static readonly float[] Gaps = { 34f, 30f, 26f };
        /// START RUN's height: its line's band (the first line's centre is its centre).
        public const float BandH = 40f;
        /// A category's click rect: top inside the band and height.
        public const float TextTop = 8f, TextH = 26f;
        /// Pitch of wrapped lines: the underline (band top + 36) to the next text top is TextTop, as above the first line.
        public const float LinePitch = 36f;
        /// Cap height of the menu's font (Montserrat) as a share of its size: the visible edge of a line of
        /// upper-case text (the tab row's ink at 19 is 13.3 = 0.7 x 19 units, centred on TabCentre, T-0622 shots).
        public const float CapRatio = 0.7f;
        /// Between the last category and START RUN.
        public const float StartGap = 24f;

        public int Step;          // index into Sizes / Gaps; wrapped rows are at step 0
        public bool Wrapped;
        public int Lines;
        public int[] Line;        // per category
        public float[] X, W;      // per category: left edge and click / text width (cut to Avail)
        public bool[] Cut;
        public float Avail;

        public int Size { get { return Sizes[Step]; } }

        /// Added to every y below the row (the dropdown row, the board, the divider).
        public float Extra { get { return (Lines - 1) * LinePitch; } }

        /// The text's centre inside its band (the labels are middle-anchored).
        public const float TextCentre = TextTop + TextH / 2f;

        /// The visible gap above the first line: the tab text's bottom (centred on TabCentre, `tabSize` high)
        /// to the first line's text top (`size` high), in units; the area starts at ContentTop.
        public static float GapAbove(int tabSize, int size)
        {
            float tabBottom = MenuFrame.TabCentre + CapRatio * tabSize / 2f - MenuFrame.ContentTop;
            return TextCentre - CapRatio * size / 2f - tabBottom;
        }

        /// The dropdown row's top for `lines` lines of `size` text under `tabSize` tabs: the visible gap from
        /// the last line's text bottom to the boxes' top equals the gap above the first line.
        public static float DropdownTop(int lines, int tabSize, int size)
        {
            return (lines - 1) * LinePitch + TextCentre + CapRatio * size / 2f + GapAbove(tabSize, size);
        }

        /// The last line's text bottom, in units from the area's top.
        public float LastTextBottom { get { return (Lines - 1) * LinePitch + TextCentre + CapRatio * Size / 2f; } }

        public float LineTop(int line) { return line * LinePitch; }

        /// widths[step][i]: each category's measured width at that step's size.
        public static CategoryRowLayout Compute(float[][] widths, int count, float avail)
        {
            CategoryRowLayout l = new CategoryRowLayout();
            l.Avail = avail; l.Lines = 1;
            l.Line = new int[count]; l.X = new float[count]; l.W = new float[count]; l.Cut = new bool[count];
            int step = -1;
            for (int s = 0; s < Sizes.Length && s < widths.Length; s++)
                if (MenuTabs.RowWidth(widths[s], count, Gaps[s]) <= avail) { step = s; break; }
            l.Wrapped = step < 0;
            l.Step = step < 0 ? 0 : step;
            float[] w = widths[l.Step];
            float gap = Gaps[l.Step], x = 0f;
            int line = 0;
            for (int i = 0; i < count; i++)
            {
                float tw = Math.Min(w[i], avail);
                if (x > 0f && x + tw > avail) { x = 0f; line++; }
                l.Line[i] = line; l.X[i] = x; l.W[i] = tw; l.Cut[i] = w[i] > avail;
                x += tw + gap;
            }
            l.Lines = line + 1;
            return l;
        }
    }
}
