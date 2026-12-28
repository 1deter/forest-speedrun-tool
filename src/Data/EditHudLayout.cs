using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Edit HUD as a list beside the live element (T-0743; mock
    // docs/mocks/T-0712-edithud.html rev 1b; decisions.md *Edit HUD is a
    // list beside the live element*). Pure: which options a timer layout
    // uses, the one ordered list under the timer's clock (its summary
    // lines and the HUD values placed in it), and which side of the
    // screen the list sits on.
    // ------------------------------------------------------------------

    /// The timer page's option groups a layout may not use.
    public enum TimerOption { SplitsShown, Columns, Headings, UnderTheClock, Colours }

    /// What one Esc does in Edit HUD (T-0773, T-0877).
    public enum EditEsc { None, LeaveLevel, Done }

    public static class EditHudLayout
    {
        /// One Esc in Edit HUD steps out one level: a typed value, an open list or a
        /// nested page first (ESC BACK), and at the list itself it is DONE - back to
        /// the menu, as a click on DONE (ESC DONE, T-0877). None while not editing.
        public static EditEsc Esc(bool editing, bool levelOpen)
        {
            if (!editing) return EditEsc.None;
            return levelOpen ? EditEsc.LeaveLevel : EditEsc.Done;
        }

        /// The title's own menu is hidden while the Edit HUD look shows at the title
        /// (in a game the pause list is slid out already; T-0877).
        public static bool HidesTitleMenu(bool editLook, bool atTitle) { return editLook && atTitle; }

        /// Whether layout `look` uses `option`: a layout hides what it does
        /// not draw and never rewrites it (the setting keeps its value). The
        /// clock alone has no splits, columns or lines under it; the backdrop
        /// is every layout's (T-1073).
        public static bool Uses(TimerLook look, TimerOption option)
        {
            switch (option)
            {
                case TimerOption.SplitsShown:
                case TimerOption.Columns:
                case TimerOption.Headings:
                case TimerOption.UnderTheClock:
                    return look != TimerLook.ClockOnly;
                default:
                    return true;
            }
        }

        // --- under the clock: one list, the runner's order ------------------

        /// A summary line's entry ("L:SumOfBest") and a placed value's
        /// ("V:ShowSpeed", its HUD config key).
        public const string LinePrefix = "L:", ValuePrefix = "V:";

        public static string LineEntry(string lineKey) { return LinePrefix + lineKey; }
        public static string ValueEntry(string valueKey) { return ValuePrefix + valueKey; }

        public static bool IsLine(string entry) { return entry != null && entry.StartsWith(LinePrefix, StringComparison.Ordinal); }
        public static bool IsValue(string entry) { return entry != null && entry.StartsWith(ValuePrefix, StringComparison.Ordinal); }
        public static string KeyOf(string entry) { return entry == null || entry.Length < 2 ? "" : entry.Substring(2); }

        /// The saved order ("L:Previous,V:ShowSpeed,...") made whole: every
        /// summary line once (`lineKeys`, in their own order where the saved
        /// text does not place them) and every value placed in the timer
        /// (`valueKeys`, in the order they were placed), a value no longer
        /// placed there dropped, an unknown or repeated entry dropped. An
        /// empty text is today's order: the lines, then the values.
        public static List<string> ClockOrder(string saved, IList<string> lineKeys, IList<string> valueKeys)
        {
            List<string> order = new List<string>();
            if (!string.IsNullOrEmpty(saved))
            {
                string[] parts = saved.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    string e = parts[i].Trim();
                    if (order.Contains(e)) continue;
                    if (IsLine(e) && Contains(lineKeys, KeyOf(e))) order.Add(e);
                    else if (IsValue(e) && Contains(valueKeys, KeyOf(e))) order.Add(e);
                }
            }
            // A line missing from the text goes after the line before it in
            // the default order, so a new line lands near its neighbours.
            for (int i = 0; i < lineKeys.Count; i++)
            {
                string e = LineEntry(lineKeys[i]);
                if (order.Contains(e)) continue;
                int at = 0;
                for (int j = i - 1; j >= 0; j--)
                {
                    int k = order.IndexOf(LineEntry(lineKeys[j]));
                    if (k >= 0) { at = k + 1; break; }
                }
                order.Insert(at, e);
            }
            for (int i = 0; i < valueKeys.Count; i++)
            {
                string e = ValueEntry(valueKeys[i]);
                if (!order.Contains(e)) order.Add(e);
            }
            return order;
        }

        private static bool Contains(IList<string> list, string key)
        {
            for (int i = 0; i < list.Count; i++) if (string.Equals(list[i], key, StringComparison.Ordinal)) return true;
            return false;
        }

        public static string Format(IList<string> order)
        {
            return string.Join(",", ToArray(order));
        }

        private static string[] ToArray(IList<string> list)
        {
            string[] a = new string[list.Count];
            for (int i = 0; i < a.Length; i++) a[i] = list[i];
            return a;
        }

        /// The entry at `from` moved to slot `to` (the drop slot between
        /// rows, 0..Count: the slot after the last row is Count). True when
        /// the order changed.
        public static bool Move(List<string> order, int from, int to)
        {
            if (from < 0 || from >= order.Count) return false;
            if (to < 0) to = 0;
            if (to > order.Count) to = order.Count;
            if (to == from || to == from + 1) return false;
            string e = order[from];
            order.RemoveAt(from);
            if (to > from) to--;
            order.Insert(to, e);
            return true;
        }

        /// The drop slot for a row dragged to `y`, rows `rowH` tall from `top`.
        public static int SlotAt(float y, float top, float rowH, int count)
        {
            if (rowH <= 0f) return 0;
            int slot = (int)Math.Floor((y - top) / rowH + 0.5f);
            return slot < 0 ? 0 : slot > count ? count : slot;
        }

        // --- the values the Values tick turned off ([HUD] ValuesTurnedOff) ---

        /// The turned-off values' keys as the profile keeps them.
        public static string FormatKept(IList<string> keys)
        {
            return string.Join(",", ToArray(keys));
        }

        /// Whether `key` is in the kept text.
        public static bool KeptHas(string kept, string key)
        {
            if (string.IsNullOrEmpty(kept) || string.IsNullOrEmpty(key)) return false;
            string[] parts = kept.Split(',');
            for (int i = 0; i < parts.Length; i++) if (string.Equals(parts[i].Trim(), key, StringComparison.Ordinal)) return true;
            return false;
        }

        // --- the list's side ------------------------------------------------

        // --- the list's geometry in window units (T-0890; mock docs/mocks/T-0712-edithud.html at 1080p) ---
        /// Screen pixels per window unit at 1080p (WindowFactor: 1080 / the 768 reference).
        public const float Unit1080 = 1080f / 768f;
        /// The mock's list row (40 px), Values / option row (34), page title step (h1 29 px + 14), list width (400),
        /// its x (40) and y (70), side padding (22), top (20), bottom (18), the foot's gap above (20) and height (20).
        public const float ListRowH = 28.44f, ValueRowH = 24.18f, TitleH = 30.6f, ListW = 284.4f, MarginX = 28.4f, TopY = 49.8f,
                           PadX = 15.6f, PadTop = 14.2f, PadBottom = 12.8f, FootGap = 14.2f, FootH = 14.2f;
        /// The foot's ESC cap (T-0969): the mock's `.foot i`, 20 px tall (the foot's own height, so it is
        /// drawn whole inside the list), 11 px text (8 units: 11 px at 1080p), 6 px of room and the 1 px edge each side,
        /// 10 px to its word, which is 16 px (T-1653).
        public const float FootCapH = FootH, FootCapPad = 10f, FootWordGap = 7.1f;
        /// The profile's actions (NEW ... DELETE): bare capitals 11 units, a line 22 high, 18 between words, 4 under the lines.
        public const float ActH = 22f, ActGap = 18f, ActsBelow = 4f;
        public const int ActSize = 11;
        public const int FootCapSize = 8, FootSize = 12;
        /// The title's text box: the h1's line, 29 px (centre 104.5 px at 1080p; a taller box centres it lower).
        public const float TitleBoxH = 20.6f;
        /// Font sizes in window units: a list row 13 (18 px, the mock's 18), a Values / option row 12 (16 px, the mock's 16).
        public const int ListLabelUnits = 13, ValueLabelUnits = 12;

        /// The list's height (T-0813): its content, at least 120, and never down
        /// into the key row along the bottom (`keysH` px tall, `gap` above it).
        public static float ListHeight(float contentH, float screenH, float topY, float keysH, float gap)
        {
            float room = screenH - topY - keysH - gap;
            if (room < 120f) room = 120f;
            return contentH < 120f ? 120f : contentH > room ? room : contentH;
        }

        /// How far above the screen's bottom edge Edit HUD's key row sits
        /// (T-0862): at `bottom` unless the picked element (`ex`..`ex + ew`,
        /// `ey`..`ey + eh`; width 0 = none) reaches into the row's band
        /// (`left`..`right`, `rowH` tall); then just above the element, `gap`
        /// clear. An element so tall the row would leave the screen keeps the
        /// row at the bottom. Screen pixels.
        public static float KeyRowBottom(float bottom, float rowH, float left, float right, float screenH,
                                         float ex, float ey, float ew, float eh, float gap)
        {
            if (ew <= 0f || eh <= 0f || right <= left) return bottom;
            float top = screenH - bottom - rowH;
            bool under = ex < right && ex + ew > left && ey < screenH - bottom && ey + eh > top;
            if (!under) return bottom;
            float lifted = screenH - ey + gap;
            if (lifted + rowH > screenH) return bottom;
            return lifted > bottom ? lifted : bottom;
        }

        /// Whether the list moves to the right of the screen: the picked
        /// element (`ex`..`ex + ew`, `ey`..`ey + eh`) is under it where it
        /// sits at the left (`lx`, `lw`, `ly`, `lh`), and the right has room.
        /// Width 0 = nothing picked.
        public static bool ListOnRight(float lx, float ly, float lw, float lh, float ex, float ey, float ew, float eh, float screenW)
        {
            if (ew <= 0f || eh <= 0f) return false;
            bool under = ex < lx + lw && ex + ew > lx && ey < ly + lh && ey + eh > ly;
            if (!under) return false;
            // On the right it must not cover the element too (a very wide one).
            float rx = screenW - lw - lx;
            bool underRight = ex < rx + lw && ex + ew > rx;
            return !underRight || ex + ew * 0.5f < screenW * 0.5f;
        }
    }
}
