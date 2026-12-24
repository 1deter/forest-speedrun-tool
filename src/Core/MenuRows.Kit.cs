using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    /// A row's height and type sizes: the kit's rows take one (T-0773).
    public struct RowLook
    {
        public readonly float H;
        public readonly int Label, Value;
        /// A slider row's track length in units; 0 = the kit's SliderW (the Settings mock's 200 px).
        public readonly float Slider;
        /// How far the row's text sits inside the (x, w) it is given, both sides: a page's rows sit
        /// BandHang inside the band's extent, as the mocks draw them (T-0882); 0 = flush (Edit HUD's list).
        public readonly float Pad;
        /// How far a value, a tick or an action sits off the row's right edge: 8 px in the lists, 0 on a page's rows (the mocks').
        public readonly float Edge;

        public RowLook(float h, int label, int value) { H = h; Label = label; Value = value; Slider = 0f; Pad = 0f; Edge = MenuRows.Inset; }
        public RowLook(float h, int label, int value, float slider) { H = h; Label = label; Value = value; Slider = slider; Pad = 0f; Edge = MenuRows.Inset; }
        public RowLook(float h, int label, int value, float slider, float pad, float edge) { H = h; Label = label; Value = value; Slider = slider; Pad = pad; Edge = edge; }

        /// The same look with a slider track of `w` units: a page takes the width its mock draws (T-0880).
        public RowLook WithSlider(float w) { return new RowLook(H, Label, Value, w, Pad, Edge); }

        /// The same look drawn inside a band's extent: rows `pad` in from both sides (T-0882).
        public RowLook WithPad(float pad) { return new RowLook(H, Label, Value, Slider, pad, Edge); }

        /// The same look for a page that lays its rows out inside the band already (x and w are the rows'): no pad.
        public RowLook Inside() { return new RowLook(H, Label, Value, Slider, 0f, Edge); }

        /// The same look with its values `edge` off the row's right.
        public RowLook WithEdge(float edge) { return new RowLook(H, Label, Value, Slider, Pad, edge); }
    }

    // ------------------------------------------------------------------
    // The kit every overlay frame draws from (T-0773; docs/ui-pass.md *The
    // closing review* rounds 1-12; mocks docs/mocks/T-0712-settings.html,
    // T-0712-edithud.html, T-0712-compare.html; docs/ux.md):
    //
    // - a heading is a band: #262626, white capitals, full width, no rule
    //   between it and its first row (Band); a heading with a tick carries
    //   the tick in the band (BandTick) and, off, its rows grey in place
    //   (the caller passes `off` to them: the layout does not move);
    // - a plain tick row: the label flush left, the tick at the right
    //   (TickRow); a row that opens its own page or has a reorder handle
    //   keeps the tick at the left, the arrow / handle at the right
    //   (LeadRow, GripRow);
    // - a choose-one of up to four: underlined words (Choice);
    // - a typed value has no box: clicked, a yellow caret follows it, ESC
    //   puts it back, Enter keeps it (Value, Data/CaretEdit, TypeKeys);
    // - a number: a hairline slider and its typed boxless number, no unit
    //   (Number, Data/SliderNumber);
    // - an action: bare capitals (Action, ActionRow);
    // - a key cap holds only the key (KeyCap); ESC + its word at the
    //   bottom left (EscWord);
    // - ONE yellow (Yellow, 227,195,0); the best-time gold stays its own.
    //
    // Sizes are the mocks' pixels at 1080 high in the menu's units (800
    // high: x 0.74). Labels arrive in sentence case, values and actions in
    // capitals (the kit draws the text it is given: nothing allocates).
    // ------------------------------------------------------------------
    public static partial class MenuRows
    {
        // 44 px rows, 36 px in lists and KEYS; a band 28 px (8 px of ground over it in a list).
        public const float RowH = 32.5f, DenseH = 27f, BandH = 21f, BandGap = MenuFrame.SubGap, DenseGap = 6f;
        /// A band's text starts this far in, and its rows' text: the mocks' 10 px (T-0882).
        public const float BandPad = MenuFrame.BandHang;
        /// A row outside a page's band (Edit HUD's list, the Practice tab) keeps its value this far off its right edge (8 px);
        /// a padded row's (RowLook.Pad) sits on its edge, as the mocks' do.
        public const float Inset = 6f;
        /// A page's column, its band's extent: 660 px, the rows 640 inside it; two sit 724 px apart (T-0882).
        public const float ColW = MenuFrame.ColW, ColGap = MenuFrame.ColGap;
        /// The rows inside a column: 640 px, its band less the hang each side.
        public const float RowsW = ColW - BandPad * 2f;
        /// The colour square before a swatch row's label and its gap: the mock's 12 px square and 12 px gap at 1.35 px a unit (T-0901).
        public const float SwatchSq = 8.9f, SwatchGap = 8.9f;
        public const float TickSide = 13f, SliderW = 148f, NumW = 44f;
        /// A slider's track ends this far before its number (the Views mock's: 52 px from the row's edge less the number).
        public const float SliderMockGap = MenuFrame.SliderNumGap;
        /// The Views / Paint / first-open mocks draw a 120 px track (T-0712 .sl i{width:120px}): 89 units.
        public const float SliderMockW = MenuFrame.SliderMockW;
        public const int LabelSize = 15, DenseLabelSize = 14, ValueSize = 13, BandSize = 10, CapSize = 9, EscSize = 18;

        /// A page's rows (Settings), a list's (KEYS, the spot list) and Edit HUD's narrow side list.
        public static readonly RowLook PageRow = new RowLook(RowH, LabelSize, ValueSize, 0f, BandPad, 0f);
        public static readonly RowLook DenseRow = new RowLook(DenseH, DenseLabelSize, ValueSize);
        /// The dense row of a Settings / Views page (KEYS, the hold numbers, the run lines): inside its band's extent.
        public static readonly RowLook PageDense = new RowLook(DenseH, DenseLabelSize, ValueSize, 0f, BandPad, 0f);
        /// Edit HUD's option row: the mock's 34 px at 1080p (the F2 window's unit is 1.40625 px there, 768 p reference), T-0890.
        public const float SideH = EditHudLayout.ValueRowH, ListH = EditHudLayout.ListRowH;
        public static readonly RowLook SideRow = new RowLook(SideH, 12, 10);

        /// A heading band's fill (#262626) and the slider's hairline (#777).
        public static readonly Color BandFill = new Color(0.149f, 0.149f, 0.149f, 1f);
        public static readonly Color Hairline = new Color(0.467f, 0.467f, 0.467f, 1f);

        private static readonly GUIContent EscCap = new GUIContent("ESC");
        private static readonly GUIContent DashText = new GUIContent("—");

        // the last band's bottom: the row right under it draws no rule
        private static float _bandEndX = float.NaN, _bandEndY = float.NaN;
        // the top of the frame being drawn (BlockFrame): its first row draws no rule either (T-0900)
        private static float _pageTop = float.NaN;

        /// A frame starts drawing with its first row at `y` (NaN: none is drawing). The last
        /// band is forgotten with it: it was another frame's, in that frame's units (T-1049: a
        /// page lost a row's rule where another page's band had ended).
        public static void PageTop(float y) { _pageTop = y; ForgetBand(); }

        /// The next row is under no band.
        public static void ForgetBand() { _bandEndX = _bandEndY = float.NaN; }

        /// A tab starts drawing, in its own units: no frame's top and no band end is left from
        /// what drew before it, a tab with no BlockFrame included (Runs, Updates; T-1049).
        public static void NewPage() { PageTop(float.NaN); }

        private static float Right(RowLook k) { return k.Edge; }

        // --- the band -----------------------------------------------------------------

        /// Paints a band in `band` (no ground above it): the fill, the white capitals, a tick at
        /// the right when `tick` is 0 (off) or 1 (on). BlockFrame's stuck bands and Settings' KEYS
        /// paint through here, so every heading is the same band.
        public static void PaintBand(Rect band, GUIContent text, int tick, bool hot)
        {
            Fill(band, BandFill);
            float right = tick >= 0 ? TickSide + BandPad * 2f : BandPad;
            Text(new Rect(band.x + BandPad, band.y, Mathf.Max(0f, band.width - BandPad - right), band.height), text, BandSize, TextAnchor.MiddleLeft, White, true);
            if (tick >= 0) Tick(band.xMax - BandPad, band.y + band.height * 0.5f, tick == 1, hot);
            _bandEndX = band.x;
            _bandEndY = band.yMax;
        }

        /// A heading band at y, `gap` of ground above it (0 for a page's first heading, BandGap
        /// between groups, DenseGap in KEYS): it sticks at the top of a frame that scrolls while
        /// its group is in view (BlockFrame). Returns the y under it.
        public static float Band(float x, float y, float w, GUIContent text, float gap)
        {
            Record(x, y, w, text, gap, -1);
            PaintBand(new Rect(x, y + gap, w, BandH), text, -1, false);
            return y + gap + BandH;
        }

        /// A heading band with its tick at the right; the band is the click. Off, the caller
        /// greys the rows it governs in place. Returns true on a click.
        public static bool BandTick(float x, ref float y, float w, GUIContent text, bool on, float gap)
        {
            Record(x, y, w, text, gap, on ? 1 : 0);
            Rect band = new Rect(x, y + gap, w, BandH);
            bool hot = Hot(band);
            PaintBand(band, text, on ? 1 : 0, hot);
            y += gap + BandH;
            return Click(band);
        }

        // Stuck, a band keeps at most a list's ground above it (the mocks: 8 px + the band).
        private static void Record(float x, float y, float w, GUIContent text, float gap, int tick)
        {
            float g = Mathf.Min(gap, DenseGap);
            BlockFrame.Band(new Rect(x, y + gap - g, w, g + BandH), g, text, tick);
        }

        /// A row's top rule, one pixel; none right under a band.
        public static void RowLine(float x, float y, float w)
        {
            if (RowRule.None(y, x, _pageTop, _bandEndX, _bandEndY)) return;
            Fill(new Rect(x, y, w, Px), Line);
        }

        // --- ticks ----------------------------------------------------------------------

        /// A square tick ending at `right`, centred on `cy`: yellow filled on, a grey frame off.
        public static void Tick(float right, float cy, bool on, bool hot) { Tick(right, cy, on, hot, false); }

        /// `dead`: its heading's tick is off - drawn grey in place.
        public static void Tick(float right, float cy, bool on, bool hot, bool dead)
        {
            float s = TickSide;
            Rect b = new Rect(right - s, cy - s * 0.5f, s, s);
            if (dead) { if (on) Fill(b, Faint); else Frame(b, Faint); return; }
            if (on) Fill(b, hot ? Hover : Yellow);
            else Frame(b, hot ? Hover : Grey);
        }

        /// A plain tick row: the label flush left, the tick at the right; the row is the click.
        /// `off`: grey and dead (its heading's tick is off); `waiting`: yellow, a second click is
        /// wanted. Returns true on a click.
        public static bool TickRow(float x, ref float y, float w, RowLook k, GUIContent label, bool on, bool off, bool waiting)
        {
            x += k.Pad; w -= k.Pad * 2f;
            Rect r = new Rect(x, y, w, k.H);
            RowLine(x, y, w);
            bool hot = !off && Hot(r);
            float lw = Mathf.Max(0f, w - TickSide - Inset * 3f);
            Text(new Rect(x, y, lw, k.H), label, FitSize(label, k.Label, lw), TextAnchor.MiddleLeft,
                 off ? Faint : waiting ? Yellow : hot ? Hover : White, false);
            Tick(x + w - Right(k), y + k.H * 0.5f, on, hot, off);
            y += k.H;
            return !off && Click(r);
        }

        /// The size a one-line label is drawn at to fit `w`: `size`, a step or three smaller for a
        /// long one (never cut; a label longer still runs to its end).
        public static int FitSize(GUIContent label, int size, float w)
        {
            int s = size;
            while (s > size - 3 && Width(label, s, false) > w) s--;
            return s;
        }

        public static bool TickRow(float x, ref float y, float w, RowLook k, GUIContent label, bool on)
        {
            return TickRow(x, ref y, w, k, label, on, false, false);
        }

        /// A row that opens its own page: the tick at the left (`tick` -1 none, 0 off, 1 on), the
        /// label, a grey summary and the arrow at the right. `ticked` is the tick's value after a
        /// click on it; returns true when the rest of the row was clicked. `picked` lights it.
        public static bool LeadRow(float x, ref float y, float w, RowLook k, int tick, GUIContent label, GUIContent summary, bool picked, out bool ticked)
        {
            return LeadRow(x, ref y, w, k, tick, label, summary, picked, false, out ticked);
        }

        /// Where a LeadRow's words start after its tick, from the row's left end.
        public const float LeadText = TickSide + 10f;

        /// `off`: grey and dead, as TickRow's; no arrow, as it opens nothing.
        public static bool LeadRow(float x, ref float y, float w, RowLook k, int tick, GUIContent label, GUIContent summary, bool picked, bool off, out bool ticked)
        {
            ticked = tick == 1;
            x += k.Pad; w -= k.Pad * 2f;
            Rect row = new Rect(x, y, w, k.H);
            RowLine(x, y, w);
            if (picked)
            {
                Fill(row, new Color(Yellow.r, Yellow.g, Yellow.b, 0.14f));
                Fill(new Rect(x, y, 2f, k.H), Yellow);
            }
            float cy = y + k.H * 0.5f, lx = x;
            if (tick >= 0)
            {
                Rect tr = new Rect(x, y, LeadText, k.H);
                bool th = !off && Hot(tr);
                Tick(x + TickSide, cy, tick == 1, th, off);
                if (!off && Click(tr)) ticked = tick != 1;
                lx = x + LeadText;
            }
            const float ArrowW = 12f;
            float sw = summary != null && summary.text.Length > 0 ? Width(summary, k.Value, true) + 8f : 0f;
            Rect rest = new Rect(lx, y, x + w - lx, k.H);
            bool hot = !off && Hot(rest);
            Text(new Rect(lx, y, Mathf.Max(0f, x + w - lx - sw - ArrowW), k.H), label, k.Label, TextAnchor.MiddleLeft, off ? Faint : hot ? Hover : White, false);
            if (sw > 0f) Text(new Rect(x + w - ArrowW - sw, y, sw - 6f, k.H), summary, k.Value, TextAnchor.MiddleRight, Grey, true);
            if (Repaint && !off) Chevron.Draw(x + w - ArrowW * 0.5f, cy, 8f, hot ? Hover : Grey, ChevronDir.Right);
            y += k.H;
            return !off && Click(rest);
        }

        /// A row of a list the runner orders: the tick at the left, the label, the handle at the
        /// right. Returns the tick's value; `grip` is the handle's rect (the caller starts a drag there).
        public static bool GripRow(float x, float y, float w, RowLook k, bool on, GUIContent label, out Rect grip)
        {
            x += k.Pad; w -= k.Pad * 2f;
            grip = new Rect(x + w - 22f, y, 22f, k.H);
            RowLine(x, y, w);
            Rect tickR = new Rect(x, y, w - 24f, k.H);
            bool hot = Hot(tickR);
            float cy = y + k.H * 0.5f;
            Tick(x + TickSide, cy, on, hot);
            Text(new Rect(x + TickSide + 10f, y, Mathf.Max(0f, w - TickSide - 36f), k.H), label, k.Label, TextAnchor.MiddleLeft, hot ? Hover : White, false);
            // the handle: three hairlines (no glyph to miss from the font)
            Color g = Hot(grip) ? Hover : Grey;
            for (int i = -1; i <= 1; i++) Fill(new Rect(grip.x + 5f, cy + i * 4f, 12f, Mathf.Max(Px, 1f)), g);
            return Click(tickR) ? !on : on;
        }

        // --- underlined words ------------------------------------------------------------

        /// A choose-one of up to four: the words at the right, the picked one white and
        /// underlined in yellow, the others grey; too wide beside the label, they take the line
        /// under it (still flush right). `off`: grey and dead. Returns the clicked word, else -1.
        public static int Choice(float x, ref float y, float w, RowLook k, GUIContent label, GUIContent[] words, int picked, bool off)
        {
            x += k.Pad; w -= k.Pad * 2f;
            float inset = Right(k);
            float gap = Mathf.Round(k.Value * 1.2f);
            float ww = -gap;
            for (int i = 0; i < words.Length; i++) ww += Width(words[i], k.Value, true) + gap;
            bool hasLabel = label != null && label.text.Length > 0;
            float lw = hasLabel ? Width(label, k.Label, false) + 16f : 0f;
            RowLine(x, y, w);
            if (hasLabel) Text(new Rect(x, y, Mathf.Max(0f, w - (lw + ww <= w - inset ? ww : 0f)), k.H), label, k.Label, TextAnchor.MiddleLeft, off ? Faint : White, false);
            if (hasLabel && lw + ww > w - inset) y += k.H;   // the words take the next line
            int clicked = Words(x + w - inset, y, k, words, picked, off, gap);
            y += k.H;
            return clicked;
        }

        /// Where Choice's words start in a row at `x`, width `w` (something small, the colour bar, can sit left of them).
        public static float WordsLeft(float x, float w, RowLook k, GUIContent[] words)
        {
            float gap = Mathf.Round(k.Value * 1.2f);
            float ww = -gap;
            for (int i = 0; i < words.Length; i++) ww += Width(words[i], k.Value, true) + gap;
            return x + k.Pad + w - k.Pad * 2f - Right(k) - ww;
        }

        // The words right-aligned to `right`; returns the clicked one.
        private static int Words(float right, float y, RowLook k, GUIContent[] words, int picked, bool off, float gap)
        {
            int clicked = -1;
            for (int i = words.Length - 1; i >= 0; i--)
            {
                float aw = Width(words[i], k.Value, true);
                Rect r = new Rect(right - aw, y, aw, k.H);
                bool on = i == picked && !off;
                bool hot = !off && !on && Hot(r);
                Text(r, words[i], k.Value, TextAnchor.MiddleCenter, off ? Faint : on ? White : hot ? Hover : Grey, true);
                if (on) Fill(new Rect(r.x, y + k.H * 0.5f + k.Value * 0.75f, aw, 2f), Yellow);
                if (!off && Click(r)) clicked = i;
                right -= aw + gap;
            }
            return clicked;
        }

        /// A settings row with its answers at the right (T-0759): Choice at a given height and size.
        public static int AnswerRow(float x, float y, float w, float h, GUIContent label, GUIContent[] answers, int picked, bool off, int labelSize, int answerSize)
        {
            return Choice(x, ref y, w, new RowLook(h, labelSize, answerSize, 0f, BandPad, 0f), label, answers, picked, off);
        }

        /// A choose-one inside a band (the Runs board's filter): the words at the band's right in
        /// its capitals, the picked one white and underlined in yellow, the others grey. Returns the
        /// clicked word, else -1.
        public static int BandWords(Rect band, GUIContent[] words, int picked)
        {
            RowLook k = new RowLook(band.height, BandSize, BandSize);
            return Words(band.xMax - BandPad, band.y, k, words, picked, false, Mathf.Round(BandSize * 1.8f));
        }

        /// The room BandWords leaves word `index` in `band` under heading `head`: the band less its
        /// pads, the heading, and the other words with their gaps (a word that may be long, the
        /// runner's name, is cut to it; checker, T-0773). Measures: call it when the band moves.
        public static float BandWordRoom(Rect band, GUIContent head, GUIContent[] words, int index)
        {
            float gap = Mathf.Round(BandSize * 1.8f);
            float room = band.width - BandPad * 2f - Width(head, BandSize, true) - gap;
            for (int i = 0; i < words.Length; i++)
                if (i != index) room -= Width(words[i], BandSize, true) + gap;
            return Mathf.Max(0f, room);
        }

        // --- a typed value -----------------------------------------------------------------

        /// A value with no box at the right of `r`: a grey dash when empty; typing, the yellow
        /// caret follows it. Returns true when it was clicked (the caller begins typing).
        public static bool Value(Rect r, GUIContent shown, int size, bool typing, bool off)
        {
            return Value(r, shown, size, typing, off, false);
        }

        /// As Value; `bad`: the typed text cannot be kept - it shows red (T-0781).
        public static bool Value(Rect r, GUIContent shown, int size, bool typing, bool off, bool bad)
        {
            return Value(r, shown, size, typing, off, bad, false);
        }

        /// As Value; `quiet`: the text rests dim and not bold (the mock's Text before / after values, T-0912).
        public static bool Value(Rect r, GUIContent shown, int size, bool typing, bool off, bool bad, bool quiet)
        {
            if (typing) _typingFrame = Time.frameCount;
            bool hot = !off && !typing && Hot(r);
            bool empty = shown == null || shown.text.Length == 0;
            float caret = typing ? 5f : 0f;
            Rect tr = new Rect(r.x, r.y, r.width - caret, r.height);
            if (typing && !empty && AllSelectedNow)
            {
                float sw = Width(shown, size, true);
                Fill(new Rect(tr.xMax - sw - 1f, r.y + r.height * 0.5f - size * 0.7f, sw + 2f, size * 1.4f), SelectionTint);
            }
            if (empty && !typing) Text(tr, DashText, size, TextAnchor.MiddleRight, off ? Faint : hot ? Hover : Grey, true);
            else if (!empty && quiet && !typing) Text(tr, shown, size, TextAnchor.MiddleRight, off ? Faint : hot ? Hover : Dim, false);
            else if (!empty) Text(tr, shown, size, TextAnchor.MiddleRight, off ? Faint : bad ? Red : hot ? Hover : White, true);
            if (typing && CaretOn) Fill(new Rect(r.xMax - 2f, r.y + r.height * 0.5f - size * 0.6f, 2f, size * 1.2f), Yellow);
            return !off && !typing && Click(r);
        }

        /// A row with a typed value at its right: the label, the value. Returns true on a click on the value.
        public static bool ValueRow(float x, ref float y, float w, RowLook k, GUIContent label, GUIContent shown, bool typing, bool off, bool capitals)
        {
            return ValueRow(x, ref y, w, k, label, shown, typing, off, capitals, false);
        }

        /// As ValueRow; `quiet`: the value rests dim and not bold (see Value).
        public static bool ValueRow(float x, ref float y, float w, RowLook k, GUIContent label, GUIContent shown, bool typing, bool off, bool capitals, bool quiet)
        {
            x += k.Pad; w -= k.Pad * 2f;
            RowLine(x, y, w);
            Text(new Rect(x, y, w * 0.45f, k.H), label, k.Label, TextAnchor.MiddleLeft, off ? Faint : typing ? Yellow : White, false);
            Rect v = new Rect(x + w * 0.45f, y, w * 0.55f - Right(k), k.H);
            bool hit = Value(v, shown, capitals ? k.Value : k.Label, typing, off, false, quiet);
            y += k.H;
            return hit;
        }

        /// A row whose value comes from elsewhere, not typed (T-0750: Settings > General's name when speedrun.com
        /// is linked): the label, then at the right the value as a typed one rests, with its source in grey
        /// capitals before it (the Settings mock's GENERAL). Not clickable.
        public static void SourcedRow(float x, ref float y, float w, RowLook k, GUIContent label, GUIContent source, GUIContent shown)
        {
            x += k.Pad; w -= k.Pad * 2f;
            RowLine(x, y, w);
            Text(new Rect(x, y, w * 0.45f, k.H), label, k.Label, TextAnchor.MiddleLeft, White, false);
            float right = x + w - Right(k);
            float vw = Width(shown, k.Value, true);
            Text(new Rect(right - vw, y, vw, k.H), shown, k.Value, TextAnchor.MiddleRight, White, true);
            float sw = Width(source, BandSize, false);
            Text(new Rect(right - vw - SourceGap - sw, y, sw, k.H), source, BandSize, TextAnchor.MiddleRight, Grey, false);
            y += k.H;
        }

        /// The mock's 16 px between a sourced value and its source, at 0.74 menu units a pixel.
        private const float SourceGap = 11.8f;

        private static int _typingFrame = -10;

        /// A value is typed on screen now (drawn with its caret this frame or the last): no
        /// hotkey fires on a typed letter (ModuleHost).
        public static bool TypingNow { get { return Time.frameCount - _typingFrame <= 1; } }

        private static float _caretKeyAt;
        private static CaretEdit _lastEdit;

        /// A key reached a typed field (or typing began): the caret shows solid, then blinks (Data/CaretBlink, T-1013).
        public static void CaretKey() { _caretKeyAt = Time.unscaledTime; }

        /// The typing caret is drawn this frame (it blinks like a text field's).
        public static bool CaretOn { get { return CaretBlink.On(Time.unscaledTime, _caretKeyAt); } }

        /// Behind text that Ctrl+A selected (T-1005).
        public static Color SelectionTint { get { return new Color(Yellow.r, Yellow.g, Yellow.b, 0.35f); } }

        /// The typed value's whole text is selected (Ctrl+A) in the edit that took the last key.
        private static bool AllSelectedNow { get { return _lastEdit != null && _lastEdit.Active && _lastEdit.AllSelected; } }

        // The press of Esc that ended a typed value: IMGUI hands it out a frame before the game's own
        // read sees it, which then found nothing typing and closed the whole overlay (T-0451, PC check).
        private static int _escEndedAt = -100;

        /// This Esc has ended a typed value already: nothing else may act on it.
        public static bool EscEndedTyping { get { return OptionRows.Fresh(_escEndedAt, Time.frameCount, 2); } }

        /// Esc has left a level of the window some other way (a typed value, a page): the same press ends there.
        public static void NoteEscUsed() { _escEndedAt = Time.frameCount; }

        /// The typing keys of `edit` from this event: Enter, ESC, Backspace and letters, each used;
        /// Ctrl+A selects the whole text (T-1005, author QA 2026-12-19 #17).
        public static CaretEdit.Result TypeKeys(CaretEdit edit)
        {
            Event e = Event.current;
            if (edit == null || !edit.Active || e == null || e.type != EventType.KeyDown) return CaretEdit.Result.None;
            _lastEdit = edit;
            CaretKey();
            if ((e.control || e.command) && e.keyCode == KeyCode.A) { edit.SelectAll(); e.Use(); return CaretEdit.Result.None; }
            if ((e.control || e.command) && !e.alt && e.character != '\0') { e.Use(); return CaretEdit.Result.None; }   // Ctrl+A's letter event (AltGr = Ctrl+Alt still types)
            bool enter = e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter;
            CaretEdit.Result r = edit.Key(enter, e.keyCode == KeyCode.Escape, e.keyCode == KeyCode.Backspace, e.character);
            if (r != CaretEdit.Result.None || e.keyCode != KeyCode.None) e.Use();   // a typed value takes the keyboard
            if (r == CaretEdit.Result.Cancel) _escEndedAt = Time.frameCount;
            return r;
        }

        // --- a number ------------------------------------------------------------------------

        public const int NumNone = 0, NumClick = 1, NumDrag = 2, NumDrop = 3;
        private static int _dragId;
        private static float _dragAt;

        /// The slider `id` is being dragged (its thumb follows DragFraction).
        public static bool Dragging(int id) { return id != 0 && _dragId == id; }
        public static float DragFraction { get { return _dragAt; } }

        /// A number row: the label, a hairline slider, the number with no box and no unit at the
        /// right (typed in place: `typing` draws the caret). `fraction`: the thumb (0..1).
        /// Returns NumClick (the number was clicked: begin typing), NumDrag (moving; `at` is the
        /// slider's point 0..1), NumDrop (let go: write `at` once), else NumNone.
        public static int Number(float x, ref float y, float w, RowLook k, int id, GUIContent label, float fraction, GUIContent number, bool typing, bool off, out float at)
        {
            return Number(x, ref y, w, k, id, label, fraction, number, typing, off, false, out at);
        }

        /// As Number; `bad`: the typed number cannot be kept - it shows red (I-0205).
        public static int Number(float x, ref float y, float w, RowLook k, int id, GUIContent label, float fraction, GUIContent number, bool typing, bool off, bool bad, out float at)
        {
            at = fraction;
            x += k.Pad; w -= k.Pad * 2f;
            RowLine(x, y, w);
            Rect num = new Rect(x + w - Right(k) - NumW, y, NumW, k.H);
            float tw;
            float sw = k.Slider > 0f ? k.Slider : SliderW;
            float tx = SliderFit.Left(num.x - (k.Slider > 0f ? SliderMockGap : 14f), sw, x + Width(label, k.Label, false), 16f, sw * 0.4f, out tw);   // the mock's width; only a too-narrow row squeezes it (T-0880)
            Rect track = new Rect(tx, y, tw, k.H);
            Text(new Rect(x, y, Mathf.Max(0f, track.x - x - 12f), k.H), label, k.Label, TextAnchor.MiddleLeft, off ? Faint : White, false);
            bool dragging = Dragging(id);
            float f = dragging ? _dragAt : fraction;
            float cy = y + k.H * 0.5f;
            bool th = !off && (dragging || Hot(track));
            Fill(new Rect(track.x, cy, track.width, Mathf.Max(Px, 1f)), off ? Faint : Hairline);
            Fill(new Rect(track.x + track.width * f - 1f, cy - 5.5f, 2f, 11f), off ? Faint : th ? Hover : White);
            int result = NumNone;
            if (Value(num, number, k.Value, typing, off, typing && bad)) result = NumClick;
            Event e = Event.current;
            if (!off && e != null && GUI.enabled)
            {
                Vector2 m = WinPx.Mouse;
                if (e.type == EventType.MouseDown && e.button == 0 && track.Contains(m))
                {
                    _dragId = id;
                    _dragAt = Mathf.Clamp01((m.x - track.x) / track.width);   // a click with no drag sets the value where it lands
                    at = _dragAt;
                    result = NumDrag;
                    e.Use();
                }
                else if (dragging && e.type == EventType.MouseDrag)
                {
                    _dragAt = Mathf.Clamp01((m.x - track.x) / track.width);
                    at = _dragAt;
                    result = NumDrag;
                    e.Use();
                }
                else if (dragging && e.rawType == EventType.MouseUp)
                {
                    _dragId = 0;
                    at = _dragAt;
                    result = NumDrop;   // one write per drag (gotcha 60)
                }
            }
            y += k.H;
            return result;
        }

        // --- the menu's one typed value (a tab's number or name) ------------------------------
        //
        // Settings and Edit HUD keep their own CaretEdit; every other frame types through this
        // one (one value types at a time). MainWindowModule asks KitTyping before ESC leaves
        // the tab and cancels it (CancelTyping); a click anywhere else keeps what was typed.

        private static readonly CaretEdit _kitEdit = new CaretEdit();
        private static object _kitOwner;
        private static int _kitSeen = -10;

        private sealed class Memo { public readonly GUIContent Shown = new GUIContent(""); public float For = float.NaN; public string Text; public readonly ForestOverlay.Data.CutMemo Cut = new ForestOverlay.Data.CutMemo(); }

        // The resting value's cut (T-0942): measured bold at the row's label size, as Value draws it.
        private static readonly GUIContent _cutProbe = new GUIContent("");
        private static int _cutSize;
        private static System.Func<string, float> _cutMeasure;
        private static float CutWidth(string t) { _cutProbe.text = t; return Width(_cutProbe, _cutSize, true); }
        private static readonly System.Collections.Generic.Dictionary<object, Memo> _memos = new System.Collections.Generic.Dictionary<object, Memo>();

        private static Memo MemoOf(object owner)
        {
            Memo m;
            if (!_memos.TryGetValue(owner, out m)) { m = new Memo(); _memos[owner] = m; }
            return m;
        }

        /// A value of a tab types now (its row was drawn this frame or the last).
        public static bool KitTyping
        {
            get
            {
                if (_kitEdit.Active && Time.frameCount - _kitSeen > 2) { _kitEdit.Cancel(); _kitOwner = null; }
                return _kitEdit.Active;
            }
        }

        /// ESC: the typed value goes back to what it was.
        public static void CancelTyping() { if (_kitEdit.Active) _kitEdit.Cancel(); _kitOwner = null; }

        /// A click elsewhere: `owner`'s typing ends keeping what was typed; an edit another row
        /// began is left alone. Returns the kept text, null when `owner` was not typing.
        public static string KeepTyping(object owner)
        {
            if (!_kitEdit.Active || !ReferenceEquals(_kitOwner, owner)) return null;
            _kitOwner = null;
            return _kitEdit.Commit();
        }

        /// This event is a mouse press, even one a control drawn earlier has used.
        public static bool Pressed { get { Event e = Event.current; return e != null && e.rawType == EventType.MouseDown; } }

        // This row's typing this event: true while it types; `kept` is the text on Enter or a click
        // elsewhere (null otherwise).
        private static bool KitKeys(object owner, out string kept)
        {
            kept = null;
            if (!_kitEdit.Active || !ReferenceEquals(_kitOwner, owner)) return false;
            _kitSeen = Time.frameCount;
            bool away = Pressed;
            CaretEdit.Result r = TypeKeys(_kitEdit);
            if (r == CaretEdit.Result.Cancel) { _kitEdit.Cancel(); _kitOwner = null; return false; }
            if (r == CaretEdit.Result.Commit || away) { kept = _kitEdit.Commit(); _kitOwner = null; return false; }
            return true;
        }

        private static void KitBegin(object owner, string from, bool replace, int max)
        {
            _kitEdit.Max = max;
            _kitEdit.Begin(1, from, replace);
            _kitOwner = owner;
            CaretKey();
            _kitSeen = Time.frameCount;
        }

        /// A number row of a tab: the label, a hairline slider from `min` to `reach`, the number
        /// typed in place (up to `max`; `decimals` shown, no unit). Returns true when `set` is to
        /// be written: once when the slider is let go, or a typed number kept. `label` is the
        /// row's identity (one GUIContent per row).
        public static bool SliderRow(float x, ref float y, float w, RowLook k, GUIContent label, float value, float min, float reach, float max, float step, int decimals, bool off, out float set)
        {
            return SliderRow(x, ref y, w, k, label, value, min, reach, max, step, decimals, null, off, out set);
        }

        /// The same with a unit after the number when it is shown, not typed ("60 m", the mock's value; T-0930).
        public static bool SliderRow(float x, ref float y, float w, RowLook k, GUIContent label, float value, float min, float reach, float max, float step, int decimals, string unit, bool off, out float set)
        {
            set = value;
            string kept;
            bool typing = KitKeys(label, out kept);
            bool hit = false;
            if (kept != null && SliderNumber.TryParse(kept, min, max, out set)) { set = SliderNumber.Snap(set, min, max, step); hit = set != value; }
            int id = 0x6b00 + (label.GetHashCode() & 0xffff);
            bool dragging = Dragging(id);
            float shownV = dragging ? SliderNumber.At(DragFraction, min, reach, step) : value;
            Memo m = MemoOf(label);
            if (typing) { if (!ReferenceEquals(m.Text, _kitEdit.Text)) { m.Text = _kitEdit.Text; m.Shown.text = m.Text; m.For = float.NaN; } }
            else if (m.For != shownV || m.Text != null) { m.For = shownV; m.Text = null; m.Shown.text = SliderNumber.Format(shownV, decimals) + (unit ?? ""); }
            float at;
            bool bad = typing && SliderNumber.Bad(_kitEdit.Text, min, max);   // red, as GAME's numbers (I-0205)
            int r = Number(x, ref y, w, k, id, label, SliderNumber.Fraction(shownV, min, reach), m.Shown, typing, off, bad, out at);
            if (r == NumClick) KitBegin(label, SliderNumber.Format(value, decimals), true, 8);
            else if (r == NumDrag && typing) CancelTyping();
            else if (r == NumDrop) { set = SliderNumber.At(at, min, reach, step); hit = set != value; }
            return hit;
        }

        /// While the slider of the row `label` is being dragged: the value under the handle
        /// (same min / reach / step as its SliderRow), so a preview can follow the drag before the
        /// release writes it (T-1001). False when it is not dragged. Call after the row.
        public static bool DragValue(GUIContent label, float min, float reach, float step, out float v)
        {
            v = 0f;
            if (!Dragging(0x6b00 + (label.GetHashCode() & 0xffff))) return false;
            v = SliderNumber.At(DragFraction, min, reach, step);
            return true;
        }

        /// A row with a typed text value at its right (no box; a dash when empty). Returns true
        /// when `set` is to be written (Enter or a click elsewhere). `label` is the row's identity.
        public static bool TextRow(float x, ref float y, float w, RowLook k, GUIContent label, string value, int max, bool off, out string set)
        {
            set = value ?? "";
            string kept;
            bool typing = KitKeys(label, out kept);
            bool hit = false;
            if (kept != null) { set = kept.Trim(); hit = set != (value ?? ""); }
            Memo m = MemoOf(label);
            string want = typing ? _kitEdit.Text : (value ?? "");
            if (!typing)
            {
                // at rest a long value ends in '...' inside its half of the row, clear of the label (T-0942)
                if (_cutMeasure == null) _cutMeasure = CutWidth;
                _cutSize = k.Label;
                m.Cut.Update(want, Mathf.Max(0f, (w - k.Pad * 2f) * 0.55f - Right(k)), k.Label, _cutMeasure);
                want = m.Cut.Text;
            }
            if (!ReferenceEquals(m.Text, want)) { m.Text = want; m.Shown.text = want; }
            if (ValueRow(x, ref y, w, k, label, m.Shown, typing, off, false)) KitBegin(label, value ?? "", false, max);
            return hit;
        }

        /// The text `owner` types now, null while it does not type.
        public static string TypingText(object owner)
        {
            return _kitEdit.Active && ReferenceEquals(_kitOwner, owner) ? _kitEdit.Text : null;
        }

        /// A value with no box at the right of `r`, typed in place (a number in a list row, T-0781):
        /// a click, or `open`, begins typing with the value picked (what is typed replaces it);
        /// `bad` draws the typed text red. `owner` is its identity (one object per row). Returns
        /// true when `kept` holds the text to keep (Enter or a click elsewhere; ESC gives back).
        public static bool TypedValue(Rect r, object owner, string value, int size, bool off, bool open, bool bad, out string kept)
        {
            if (open && !off && !(_kitEdit.Active && ReferenceEquals(_kitOwner, owner))) KitBegin(owner, value ?? "", true, 6);
            bool typing = KitKeys(owner, out kept);
            Memo m = MemoOf(owner);
            string want = typing ? _kitEdit.Text : (value ?? "");
            if (!ReferenceEquals(m.Text, want)) { m.Text = want; m.Shown.text = want; }
            if (Value(r, m.Shown, size, typing, off, typing && bad)) KitBegin(owner, value ?? "", true, 6);
            return kept != null;
        }

        /// A typed line with no label (an add field, a search): the text flush left, a grey hint
        /// when empty, the yellow caret while it types. `owner` is its identity; `open` starts the
        /// typing from `start` (shown while it does not type). Returns the CaretEdit result of
        /// this event (Typed / Commit / Cancel; ESC gives back `start`); `text` is the text now.
        public static CaretEdit.Result FieldRow(float x, ref float y, float w, RowLook k, object owner, GUIContent hint, bool open, out string text)
        {
            return FieldRow(x, ref y, w, k, owner, hint, open, "", out text);
        }

        public static CaretEdit.Result FieldRow(float x, ref float y, float w, RowLook k, object owner, GUIContent hint, bool open, string start, out string text)
        {
            return FieldRow(x, ref y, w, k, owner, hint, open, start, true, out text);
        }

        /// `rule`: false leaves the row's top rule out (a field that draws its own edge, T-0989).
        public static CaretEdit.Result FieldRow(float x, ref float y, float w, RowLook k, object owner, GUIContent hint, bool open, string start, bool rule, out string text)
        {
            text = start ?? "";
            x += k.Pad; w -= k.Pad * 2f;
            CaretEdit.Result res = CaretEdit.Result.None;
            if (open && !(_kitEdit.Active && ReferenceEquals(_kitOwner, owner))) KitBegin(owner, start ?? "", false, 40);
            if (_kitEdit.Active && ReferenceEquals(_kitOwner, owner))
            {
                _kitSeen = Time.frameCount;
                _typingFrame = Time.frameCount;
                res = TypeKeys(_kitEdit);
                if (res == CaretEdit.Result.Cancel) { text = _kitEdit.Cancel(); _kitOwner = null; }
                else if (res == CaretEdit.Result.Commit) text = _kitEdit.Commit();
                else text = _kitEdit.Text;
                if (!_kitEdit.Active) _kitOwner = null;
            }
            bool typing = _kitEdit.Active && ReferenceEquals(_kitOwner, owner);
            Memo m = MemoOf(owner);
            string want = typing ? _kitEdit.Text : (start ?? "");
            if (!ReferenceEquals(m.Text, want)) { m.Text = want; m.Shown.text = want; }
            if (rule) RowLine(x, y, w);
            bool empty = m.Shown.text.Length == 0;
            float tw = empty ? 0f : Width(m.Shown, k.Label, false);
            if (typing && !empty && _kitEdit.AllSelected) Fill(new Rect(x - 1f, y + k.H * 0.5f - k.Label * 0.7f, tw + 2f, k.Label * 1.4f), SelectionTint);
            if (empty) Text(new Rect(x, y, w, k.H), hint, k.Label, TextAnchor.MiddleLeft, Grey, false);
            else Text(new Rect(x, y, w, k.H), m.Shown, k.Label, TextAnchor.MiddleLeft, White, false);
            if (typing && CaretOn) Fill(new Rect(x + tw + 2f, y + k.H * 0.5f - k.Label * 0.6f, 2f, k.Label * 1.2f), Yellow);
            y += k.H;
            return res;
        }

        /// How a CoordsRow's typing went this event.
        public enum LineEnd { None, Enter, Away }

        /// Views > WORLD's Go to (T-0451): the label, `hint` in grey at the right until the row is
        /// clicked, then typed or pasted (Ctrl+V) coordinates (Data/GoToText); only a number's
        /// letters are taken. `text` is the kept text, written on a click elsewhere (ESC leaves it; while
        /// it types the text now is TypingText(label)).
        /// Enter leaves it typing: the caller ends it (KeepTyping) once the text could be used.
        /// `bad` draws it red. `label` is the row's identity.
        public static LineEnd CoordsRow(float x, ref float y, float w, RowLook k, GUIContent label, GUIContent hint, ref string text, bool bad, bool off, out bool typing)
        {
            LineEnd end = LineEnd.None;
            typing = _kitEdit.Active && ReferenceEquals(_kitOwner, label);
            if (typing)
            {
                _kitSeen = Time.frameCount;
                Event e = Event.current;
                if (Pressed || off) { text = KeepTyping(label); typing = false; end = LineEnd.Away; }
                else if (e != null && e.type == EventType.KeyDown)
                {
                    bool ctrl = (e.control || e.command) && !e.alt;   // AltGr = Ctrl+Alt types
                    if (ctrl && e.keyCode == KeyCode.V)
                    {
                        _kitEdit.Put(GoToText.Paste(_kitEdit.AllSelected ? "" : _kitEdit.Text, GUIUtility.systemCopyBuffer));
                        CaretKey();
                        e.Use();
                    }
                    else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { end = LineEnd.Enter; e.Use(); }
                    else if (!ctrl && e.character >= ' ' && !GoToText.Takes(e.character)) e.Use();
                    else if (TypeKeys(_kitEdit) == CaretEdit.Result.Cancel) { CancelTyping(); typing = false; }
                }
            }
            string now = typing ? _kitEdit.Text : text;
            x += k.Pad; w -= k.Pad * 2f;
            Rect row = new Rect(x, y, w, k.H);
            RowLine(x, y, w);
            Memo m = MemoOf(label);
            if (!ReferenceEquals(m.Text, now)) { m.Text = now; m.Shown.text = now; }
            bool empty = now.Length == 0, hot = !off && !typing && Hot(row);
            float lw = Width(label, k.Label, false);
            Text(new Rect(x, y, lw, k.H), label, k.Label, TextAnchor.MiddleLeft, off ? Faint : typing ? Yellow : White, false);
            Rect v = new Rect(x + lw + 16f, y, Mathf.Max(0f, w - lw - 16f - Right(k)), k.H);
            if (empty) Text(new Rect(v.x, v.y, v.width - (typing ? 7f : 0f), v.height), hint, k.Value, TextAnchor.MiddleRight, off ? Faint : hot ? Hover : Grey, false);
            bool hit = (typing || !empty) && Value(v, m.Shown, k.Value, typing, off, bad);
            if (!typing && !off && Click(row)) hit = true;
            if (hit) KitBegin(label, text, false, GoToText.Max);
            y += k.H;
            return end;
        }

        // --- actions and keys ------------------------------------------------------------------

        public static float ActionWidth(GUIContent text, int size) { return Width(text, size, true) + 4f; }

        /// An action as bare capitals in `r` (no button box): grey and dead while it cannot act.
        public static bool Action(Rect r, GUIContent text, int size, bool can, TextAnchor a)
        {
            return Action(r, text, size, can, a, White, Hover, true);
        }

        /// An action drawn in `rest` and `lit` when hovered, bold or not: the Values list's quiet "+  Item" (T-0912).
        public static bool Action(Rect r, GUIContent text, int size, bool can, TextAnchor a, Color rest, Color lit, bool bold)
        {
            bool hot = can && Hot(r);
            Text(r, text, size, a, !can ? Faint : hot ? lit : rest, bold);
            return can && Click(r);
        }

        /// A row whose action sits at its right as bare capitals. Returns true on a click on it.
        public static bool ActionRow(float x, ref float y, float w, RowLook k, GUIContent label, GUIContent action, bool can)
        {
            x += k.Pad; w -= k.Pad * 2f;
            RowLine(x, y, w);
            float aw = ActionWidth(action, k.Value);
            Text(new Rect(x, y, Mathf.Max(0f, w - aw - 16f), k.H), label, k.Label, TextAnchor.MiddleLeft, White, false);
            bool hit = Action(new Rect(x + w - Right(k) - aw, y, aw, k.H), action, k.Value, can, TextAnchor.MiddleRight);
            y += k.H;
            return hit;
        }

        /// ESC and its word (DONE, BACK, CANCEL) on one centre line at the bottom left. Returns true on a click.
        public static bool EscWord(float x, float cy, GUIContent word, int size)
        {
            return EscWord(x, cy, word, size, CapSize, 18f, 12f, 10f);
        }

        /// The same with its own cap: `capSize` text in a cap `capH` high, `capPad` of room beside the
        /// text (Edit HUD's foot: the mock's 20 px cap, which fits the foot, T-0969).
        public static bool EscWord(float x, float cy, GUIContent word, int size, int capSize, float capH, float capPad, float gap)
        {
            float kw = Width(EscCap, capSize, false) + capPad, ww = Width(word, size, false) + 2f;
            Rect r = new Rect(x, cy - Mathf.Max(capH * 0.5f, size * 0.7f), kw + gap + ww, Mathf.Max(capH, size * 1.4f));
            bool hot = Hot(r);
            Color t = hot ? Hover : White;
            KeyCap(x, cy, EscCap, t, capSize, capH, capPad);
            Text(new Rect(x + kw + gap, r.y, ww, r.height), word, size, TextAnchor.MiddleLeft, t, false);
            return Click(r);
        }
    }
}
