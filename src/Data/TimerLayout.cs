using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The timer's and the finish screen's layout maths (T-0742; mock
    // docs/mocks/T-0712-timer.html rev 3c; decisions.md *The timer is lean
    // by default*). Pure: the modules (RunTimerModule.Splits,
    // RunResultsModule) ask it which rows show, where the results scroll
    // is, how a held arrow repeats, and what a new profile starts with.
    // ------------------------------------------------------------------

    /// The timer's look: the panel (default; its backdrop is a slider, 0 for
    /// none), the compact right-aligned list, or the clock alone.
    public enum TimerLook { Panel = 0, Compact = 1, ClockOnly = 2 }

    public static class TimerLayout
    {
        public static readonly string[] LookNames = { "Panel", "Compact", "ClockOnly" };

        /// A stored look's name; the panel for anything else.
        public static TimerLook ParseLook(string text)
        {
            for (int i = 0; i < LookNames.Length; i++)
                if (string.Equals(text, LookNames[i], StringComparison.OrdinalIgnoreCase)) return (TimerLook)i;
            return TimerLook.Panel;
        }

        /// The look before T-1073 that was the panel with no backdrop: the Backdrop slider at 0 does the same.
        public const string TransparentLook = "Transparent";
        public static bool WasTransparent(string look)
        {
            return look != null && string.Equals(look.Trim(), TransparentLook, StringComparison.OrdinalIgnoreCase);
        }

        /// A profile saved with the Transparent look becomes the panel with its backdrop at 0; true when it changed.
        public static bool MoveTransparentLook(HudProfile p)
        {
            if (p == null || !WasTransparent(p.Get("Splits.Look"))) return false;
            p.Set("Splits.Look", LookNames[(int)TimerLook.Panel]);
            p.Set("Splits.PanelOpacity", "0");
            return true;
        }

        /// The attempts count (the timer's Attempts line and the HUD value,
        /// T-0779): started runs as LiveSplit counts them (failed ones too),
        /// the finished ones in brackets when they differ.
        public static string AttemptsText(int started, int finished)
        {
            if (started < finished) started = finished;
            string done = finished.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return started > finished
                ? started.ToString(System.Globalization.CultureInfo.InvariantCulture) + " (" + done + " finished)"
                : done;
        }

        /// The finish screen's headline and load-removed time: at least 2 decimals whatever
        /// Decimals says (a whole-second final time reads as a tie); the sample follows (T-0859).
        public static int HeadlineDecimals(int decimals) { return Math.Max(2, Math.Min(3, decimals)); }

        /// A sample number written with 3 decimals ("10:52.310", "1.200") cut to the
        /// Decimals choice (0-3): "10:52.31", "1". Edit HUD's finish-screen sample (T-0836).
        public static string SampleDecimals(string text, int decimals)
        {
            if (string.IsNullOrEmpty(text)) return text;
            int dot = text.IndexOf('.');
            if (dot < 0) return text;
            int end = dot + 1;
            while (end < text.Length && char.IsDigit(text[end])) end++;
            int have = end - dot - 1;
            if (decimals < 0) decimals = 0;
            if (decimals >= have) return text;
            int keep = decimals == 0 ? dot : dot + 1 + decimals;
            return text.Substring(0, keep) + text.Substring(end);
        }

        /// The clock is the stopped one of an aborted run (drawn grey): not while a run goes, nor
        /// in a replay, whose clock is the watched run's (WATCH aborts the run that was on, T-2660).
        public static bool ClockStopped(bool aborted, bool running, bool watching) { return aborted && !running && !watching; }

        /// The line under the category that names the comparison (the mock's
        /// VS YOUR PB): your own comparisons say "your", a board run or a
        /// runner's splits by name. After a finish the PB compared against
        /// is the previous one (this run may be the new PB).
        public static string VsLine(string comparisonName, bool afterFinish)
        {
            switch (comparisonName ?? "")
            {
                case "":
                case "Personal best": return afterFinish ? "VS PREVIOUS PB" : "VS PB";   // no your / my (T-0773; mock T-0712-timer.html)
                case "Last run": return "VS LAST RUN";
                case "Average": return "VS AVERAGE";
                case "Best segments": return "VS BEST SEGMENTS";
                default: return "VS " + comparisonName.ToUpperInvariant();
            }
        }

        // --- what a new profile starts with (a saved one keeps its own) ----

        /// The timer's columns in RunTimerModule's order (delta, split time,
        /// segment time, segment delta, best segment, possible time save,
        /// LRT): the delta and the split time.
        public static readonly bool[] ColumnDefaults = { true, true, false, false, false, false, false };

        /// The possible time save column (index 5): gone (author, 2026-12-16, T-0782 keep or cut) -
        /// it repeated the line of the same name. Its stored switch is kept and never drawn.
        public const int TimeSaveColumn = 5;

        /// A column Edit HUD offers and the timer draws: the mock's Delta, Split time and Segment
        /// time (T-0849, author 2026-12-17: "match the mock for now"; Segment delta, Best segment
        /// and the load-removed split time are cut, their switches kept for the review after 1.0).
        public static bool ColumnOffered(int column) { return column <= SegmentColumn; }
        public const int SegmentColumn = 2;

        // --- cut to match the mock (T-0849, author 2026-12-17) ---------------------------
        // Built features the accepted mock (docs/mocks/T-0712-edithud.html) has no row for. Each is
        // one switch here: off, Edit HUD offers no row and nothing draws it, while its code and
        // stored setting stay, so the review after 1.0 can bring it back where it fits (the
        // author: modular, "review everything that was previously cut out").
        /// The Timer page's Clock row (ON ITS OWN: the clock as the HUD's Run timer value); off, the clock stays in the timer.
        public static readonly bool ClockOnItsOwnOffered = false;
        /// The Timer page's "Clock coloured ahead / behind"; off, the clock is white.
        public static readonly bool ClockColouredOffered = false;
        /// A Delta decimals row of its own; off, one Decimals row and the deltas take the times' places.
        public static readonly bool DeltaDecimalsOffered = false;
        /// The finish screen's Golds line (index 4 of its lines); off, neither offered nor drawn.
        public static readonly bool ResultGoldsOffered = false;
        public const int ResultGoldsLine = 4;
        public static bool ResultLineOffered(int line) { return line != ResultGoldsLine || ResultGoldsOffered; }

        /// The timer's summary lines in RunTimerModule's order (previous
        /// segment, sum of best, best possible time, current pace, possible
        /// time save, personal best, attempts, PB chance, total playtime):
        /// none (the author, 2026-12-13: "no summary lines").
        public static readonly bool[] LineDefaults = { false, false, false, false, false, false, false, false, false };

        /// Splits shown at a time (the mock's 8); the backdrop's opacity (86%: the author's round decision of
        /// 2026-12-16, ui-pass.md; it was 62% until T-0893).
        public const int DefaultShown = 8;
        public const float DefaultOpacity = 0.86f;
        /// The compact look's own backdrop: none until the runner sets it (T-1073).
        public const float DefaultCompactOpacity = 0f;
        /// The default before T-0893.
        public const float OldDefaultOpacity = 0.62f;

        /// The saved backdrop, the old default moved to the new one once (the way T-0400 moved the checkpoint
        /// labels): a value still at 62% was never picked by hand (the config file holds the default it wrote),
        /// any other value stays. `moved`: the once-flag, set by the caller after the first look.
        public static float MoveOldOpacity(float saved, bool moved)
        {
            if (moved) return saved;
            return Math.Abs(saved - OldDefaultOpacity) < 0.0005f ? DefaultOpacity : saved;
        }

        /// A profile file's stored backdrop ("0.62"), the same rule: exactly the old default moves to the new one, any other text stays.
        public static string MoveOldOpacityText(string stored)
        {
            float v;
            if (!float.TryParse(stored, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) return stored;
            float next = MoveOldOpacity(v, false);
            return next == v ? stored : next.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// The finish screen's columns in RunResultsModule's order (split
        /// time, delta, segment time, best segment, saved / lost): split
        /// time and delta.
        public static readonly bool[] ResultColumnDefaults = { true, true, false, false, false };

        /// The finish screen's lines in RunResultsModule's order (best
        /// possible time, attempts, PB chance for the next run, total
        /// playtime, golds): best possible time and attempts. (The
        /// load-removed time is its own line, shown after a run with loads.)
        public static readonly bool[] ResultLineDefaults = { true, true, false, false, false };

        /// The finish screen's backdrop (T-0743: its own; the mock's 86%).
        public const float DefaultResultOpacity = 0.86f;

        /// Rows the finish screen shows before it scrolls.
        public const int DefaultResultRows = 10;

        /// The room a split name keeps on the finish screen before the panel
        /// widens (T-0861, mock T-0712-timer cust: 860 wide, its names about 180).
        public const float ResultNameRoom = 180f;

        /// The finish screen's width: the saved `width`, widened to hold the
        /// ticked columns (`columnsW`), the scroll bar (`barW`), a name's room
        /// and the side padding (`padX` each side); never wider than `maxW`
        /// (the screen), where the columns then share as before.
        public static float ResultWidth(float width, float columnsW, float barW, float padX, float maxW)
        {
            float need = columnsW > 0f ? columnsW + barW + ResultNameRoom + 2f * padX : 0f;
            float w = width > need ? width : need;
            return w > maxW ? maxW : w;
        }

        /// The width saved after a side of the finish screen was dragged to
        /// `live`: as dragged, unless it is no wider than the ticked columns
        /// need (`columnsMin`, the widened panel): then the saved width stays
        /// (or narrows to `live`), so unticking columns brings it back (T-0861).
        public static float ResultWidthSaved(float saved, float live, float columnsMin)
        {
            if (live > columnsMin) return live;
            return live < saved ? live : saved;
        }

        // --- the timer's row window ---------------------------------------

        /// How many rows show: all when they fit, else `setting` (at least 2:
        /// one row and the pinned last split).
        public static int Shown(int setting, int total)
        {
            if (total <= 0) return 0;
            int s = Math.Max(2, setting);
            return total <= s ? total : s;
        }

        /// The first row of the window, `shown` rows of `total` (the last of
        /// them the pinned last split): the rows follow `focus` (the current
        /// split, else the last one reached) with one split to come under it.
        public static int WindowStart(int focus, int shown, int total)
        {
            if (shown >= total) return 0;
            int free = shown - 1;                  // the rows above the pinned one
            int lead = free >= 2 ? 1 : 0;          // one split to come, when there is room
            int start = focus - (free - 1 - lead);
            int max = total - 1 - free;            // the window's last free row is total - 2
            if (start > max) start = max;
            if (start < 0) start = 0;
            return start;
        }

        /// The split in slot `k` of the window: the last slot is the last split.
        public static int RowAt(int k, int start, int shown, int total)
        {
            if (shown < total && k == shown - 1) return total - 1;
            return start + k;
        }

        // --- the finish screen's scroll -----------------------------------

        /// Rows shown at once: all, or `cap` (at least 3).
        public static int ResultRowsShown(int rows, int cap)
        {
            int c = Math.Max(3, cap);
            return rows <= c ? rows : c;
        }

        /// The furthest the list scrolls (0 when it fits).
        public static int MaxScroll(int rows, int cap)
        {
            return Math.Max(0, rows - ResultRowsShown(rows, cap));
        }

        public static int ClampScroll(int offset, int rows, int cap)
        {
            int max = MaxScroll(rows, cap);
            return offset < 0 ? 0 : offset > max ? max : offset;
        }

        /// The position bar's thumb in a track `trackH` tall: its top (from
        /// the track's top) and height; height 0 when the list fits.
        public static void ScrollBar(float trackH, int rows, int cap, int offset, out float top, out float height)
        {
            int shown = ResultRowsShown(rows, cap);
            if (rows <= shown || rows <= 0) { top = 0f; height = 0f; return; }
            height = Math.Max(8f, trackH * shown / rows);
            int max = rows - shown;
            int o = offset < 0 ? 0 : offset > max ? max : offset;
            top = (trackH - height) * o / max;
        }
    }

    /// A held key's repeats (the finish screen's arrows: "hold to keep
    /// scrolling"): the press itself is the hotkey's; held past Delay, one
    /// more step every Every seconds.
    public sealed class HoldRepeat
    {
        public float Delay = 0.35f;
        public float Every = 0.06f;
        private float _held;
        private float _next;

        /// The steps to take this frame for a key held (`held`) `dt` seconds
        /// on; 0 on the first frame (the press already stepped once).
        public int Step(bool held, float dt)
        {
            if (!held) { _held = 0f; _next = 0f; return 0; }
            _held += dt;
            if (_next <= 0f) _next = Delay;
            int steps = 0;
            while (_held >= _next && steps < 20)
            {
                steps++;
                _next += Every;
            }
            return steps;
        }
    }

    /// The three colours a runner sets (ahead, behind, a best segment) and
    /// the shades SplitTable's colours draw in: losing ground ahead and
    /// gaining it back behind are the colour half way to white, as the
    /// palette always drew them.
    public static class SplitColours
    {
        public const uint DefaultAhead = 0x40D959FF;
        // Lighter than the first E64040: that red on its black outline
        // measured 1.7-2.1:1 over a lit panel (tester run 30).
        public const uint DefaultBehind = 0xFF5C5CFF;
        public const uint DefaultGold = 0xFFCC33FF;

        /// The palette by SplitColour (None, AheadGaining, AheadLosing,
        /// BehindGaining, BehindLosing, Gold), 0xRRGGBBAA; None is white.
        public static uint[] Palette(uint ahead, uint behind, uint gold)
        {
            return new[] { 0xFFFFFFFFu, ahead, Lighter(ahead), Lighter(behind), behind, gold };
        }

        /// Half way to white, opaque.
        public static uint Lighter(uint c)
        {
            uint r = (c >> 24) & 0xFF, g = (c >> 16) & 0xFF, b = (c >> 8) & 0xFF;
            r = (r + 255 + 1) / 2;
            g = (g + 255 + 1) / 2;
            b = (b + 255 + 1) / 2;
            return (r << 24) | (g << 16) | (b << 8) | 0xFFu;
        }
    }
}
