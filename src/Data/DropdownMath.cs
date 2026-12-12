using System;

namespace ForestOverlay.Data
{
    /// One row of a dropdown: an option (with an optional grey mark such as
    /// "SUGGESTED") or a group header ("FROM THE BOARD") that cannot be picked.
    public sealed class DropdownItem
    {
        public string Text = "";
        public string Mark = "";
        public bool Header;

        public static DropdownItem Option(string text) { return new DropdownItem { Text = text }; }
        public static DropdownItem Option(string text, string mark) { return new DropdownItem { Text = text, Mark = mark ?? "" }; }
        public static DropdownItem Group(string text) { return new DropdownItem { Text = text, Header = true }; }
    }

    // ------------------------------------------------------------------
    // The pure part of Core/Dropdown (T-0545 slice 2, the mock's boxed
    // dropdowns): how wide the box and the menu are, where the menu opens,
    // which row a click hit. Window units; the widths come in from the
    // caller's measuring (WinPx.CalcSize), so none of this needs Unity.
    // ------------------------------------------------------------------
    public static class DropdownMath
    {
        public const float RowH = 24f;       // an option row (the box is as high)
        public const float HeaderH = 22f;    // a group header row
        public const float PadX = 12f;       // inside the box and the rows
        public const float Gap = 10f;        // between an option's text and its mark
        public const float CaretW = 24f;     // the caret's room at the box's right

        public static float RowHeight(DropdownItem it) { return it.Header ? HeaderH : RowH; }

        /// An option's width: its text, then its mark (0 = none) after a gap.
        public static float ItemWidth(float textW, float markW)
        {
            return textW + (markW > 0f ? Gap + markW : 0f);
        }

        /// The box: as wide as its longest option (headers are not options),
        /// so it neither pads short values nor jumps when the pick changes.
        public static float BoxWidth(DropdownItem[] items, float[] textW, float[] markW)
        {
            float w = 0f;
            for (int i = 0; i < items.Length; i++)
                if (!items[i].Header) w = Math.Max(w, ItemWidth(textW[i], markW[i]));
            return w + PadX + CaretW;   // the left pad, the text, the caret's room
        }

        /// The menu: at least the box's width, wide enough for every row, headers too.
        public static float MenuWidth(DropdownItem[] items, float[] textW, float[] markW, float boxW)
        {
            float w = boxW;
            for (int i = 0; i < items.Length; i++)
                w = Math.Max(w, ItemWidth(textW[i], items[i].Header ? 0f : markW[i]) + PadX * 2f);
            return w;
        }

        public static float MenuHeight(DropdownItem[] items)
        {
            float h = 0f;
            for (int i = 0; i < items.Length; i++) h += RowHeight(items[i]);
            return h + 2f;   // the border
        }

        /// The menu's top: under the box, or over it when it does not fit
        /// below and does fit above; else as low as the view allows.
        public static float MenuTop(float boxTop, float boxH, float menuH, float viewTop, float viewBottom)
        {
            float below = boxTop + boxH - 1f;
            if (below + menuH <= viewBottom) return below;
            float above = boxTop - menuH + 1f;
            if (above >= viewTop) return above;
            return Math.Max(viewTop, viewBottom - menuH);
        }

        /// The option row under (x, y), -1 when the point is outside the
        /// menu or on a group header.
        public static int HitRow(DropdownItem[] items, float menuLeft, float menuTop, float menuW, float x, float y)
        {
            float top = menuTop + 1f;
            if (x < menuLeft || x >= menuLeft + menuW || y < top) return -1;
            for (int i = 0; i < items.Length; i++)
            {
                float h = RowHeight(items[i]);
                if (y < top + h) return items[i].Header ? -1 : i;
                top += h;
            }
            return -1;
        }

        /// The top of row `index` inside the menu (from the menu's own top).
        public static float RowTop(DropdownItem[] items, int index)
        {
            float top = 1f;
            for (int i = 0; i < index && i < items.Length; i++) top += RowHeight(items[i]);
            return top;
        }

        // --- the open list drawn OVER its box (T-0622, the okayed mock) ---------
        // One panel: the pick on top where the box was, the other choices under
        // it, the pick not repeated; a group heading with nothing left under it goes.

        public const float BoxH = 32f;       // the box in the fullscreen menu
        public const float OverRowH = 30f;   // the panel's rows

        /// The item indexes the open panel lists under the pick, in order.
        public static int OverRows(DropdownItem[] items, int selected, int[] rows)
        {
            int n = 0;
            for (int i = 0; i < items.Length && n < rows.Length; i++)
            {
                if (i == selected) continue;
                if (items[i].Header)
                {
                    int next = i + 1;
                    if (next == selected) next++;
                    if (next >= items.Length || items[next].Header) continue;
                }
                rows[n++] = i;
            }
            return n;
        }

        /// The panel's height: the pick's row, then the rows from `first` while they fit `maxH`.
        public static float OverHeight(DropdownItem[] items, int[] rows, int n, int first, int shown, float pickH, float rowH, float headerH)
        {
            float h = pickH + 2f;
            for (int k = first; k < first + shown && k < n; k++) h += items[rows[k]].Header ? headerH : rowH;
            return h;
        }

        /// How many rows (from `first`) fit under the pick inside `maxH`.
        public static int OverFit(DropdownItem[] items, int[] rows, int n, int first, float maxH, float pickH, float rowH, float headerH)
        {
            float h = pickH + 2f;
            int shown = 0;
            for (int k = first; k < n; k++)
            {
                float rh = items[rows[k]].Header ? headerH : rowH;
                if (h + rh > maxH && shown > 0) break;
                h += rh;
                shown++;
            }
            return shown;
        }

        /// What a click at (x, y) hit in the open panel: an item index (the
        /// option), -2 the pick's row (closes it), -1 a heading, a gap or outside.
        public static int HitOver(DropdownItem[] items, int[] rows, int n, int first, int shown, float left, float top, float width,
                                  float pickH, float rowH, float headerH, float x, float y)
        {
            if (x < left || x >= left + width || y < top) return -1;
            float t = top + 1f;
            if (y < t + pickH) return -2;
            t += pickH;
            for (int k = first; k < first + shown && k < n; k++)
            {
                float rh = items[rows[k]].Header ? headerH : rowH;
                if (y < t + rh) return items[rows[k]].Header ? -1 : rows[k];
                t += rh;
            }
            return -1;
        }

        // --- the filter line (T-0512) ---------------------------------------------
        // A list of more than FilterMin choices has a filter line under the pick; the
        // letters typed match the shown words in order, anywhere (a subsequence), and
        // while any are typed the list is flat, best match first.

        public const int FilterMin = 6;      // 1-6 choices: no filter line
        public const float FilterH = 30f;    // the filter line's row

        /// True when the list has more than FilterMin choices (headers are not choices).
        public static bool Filterable(DropdownItem[] items)
        {
            int n = 0;
            for (int i = 0; i < items.Length; i++) if (!items[i].Header) n++;
            return n > FilterMin;
        }

        /// The query as the filter reads it: lower case, spaces gone.
        public static string NormQuery(string query)
        {
            return string.IsNullOrEmpty(query) ? "" : query.Replace(" ", "").ToLowerInvariant();
        }

        /// How well `query` matches `text`: -1 no match, else lower is better (a prefix
        /// 0, a run of the letters 1000+, the letters spread out 2000+). Case and spaces
        /// in the query do not count.
        public static int Score(string query, string text)
        {
            if (string.IsNullOrEmpty(query)) return 0;
            if (string.IsNullOrEmpty(text)) return -1;
            string q = NormQuery(query);
            return q.Length == 0 ? 0 : ScoreLow(q, text.ToLowerInvariant());
        }

        /// Score with the query already normalised (NormQuery) and the text lower case:
        /// no allocation, for the per-event filter.
        public static int ScoreLow(string q, string t)
        {
            if (q.Length == 0) return 0;
            if (string.IsNullOrEmpty(t)) return -1;
            int at = t.IndexOf(q, StringComparison.Ordinal);
            if (at == 0) return 0;
            if (at > 0) return 1000 + at;
            int ti = 0, first = -1, last = -1;
            for (int qi = 0; qi < q.Length; qi++)
            {
                while (ti < t.Length && t[ti] != q[qi]) ti++;
                if (ti >= t.Length) return -1;
                if (first < 0) first = ti;
                last = ti++;
            }
            return 2000 + (last - first) * 4 + first;
        }

        /// Where the query's letters sit in `text` (the places the list lights up), into
        /// `pos`: the run when the letters are together, else each letter's first place
        /// after the one before. Returns how many (0: no match).
        public static int MatchPositions(string query, string text, int[] pos)
        {
            string q = NormQuery(query);
            if (q.Length == 0 || string.IsNullOrEmpty(text) || q.Length > pos.Length) return 0;
            string t = text.ToLowerInvariant();
            int at = t.IndexOf(q, StringComparison.Ordinal);
            if (at >= 0)
            {
                for (int i = 0; i < q.Length; i++) pos[i] = at + i;
                return q.Length;
            }
            int ti = 0;
            for (int qi = 0; qi < q.Length; qi++)
            {
                while (ti < t.Length && t[ti] != q[qi]) ti++;
                if (ti >= t.Length) return 0;
                pos[qi] = ti++;
            }
            return q.Length;
        }

        /// The group heading above item `index` ("" when the list has none).
        public static string GroupOf(DropdownItem[] items, int index)
        {
            for (int i = Math.Min(index, items.Length - 1); i >= 0; i--)
                if (items[i].Header) return items[i].Text;
            return "";
        }

        /// The options matching `query`, best first (ties keep the list's order), into
        /// `rows`; returns how many. A match is on the option's text, else its group or
        /// mark (the grey words shown beside it), which count for less.
        public static int FilterRows(DropdownItem[] items, string query, int[] rows)
        {
            string[] low = new string[items.Length], extra = new string[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                low[i] = items[i].Text.ToLowerInvariant();
                extra[i] = (items[i].Header ? "" : GroupOf(items, i) + " " + items[i].Mark).ToLowerInvariant();
            }
            return FilterRows(items, low, extra, NormQuery(query), rows, new int[rows.Length]);
        }

        /// The same on texts made once (lower case: the options' text and their group + mark)
        /// and a score buffer as long as `rows`: nothing is allocated, so it can run
        /// when the letters change.
        public static int FilterRows(DropdownItem[] items, string[] low, string[] extra, string q, int[] rows, int[] score)
        {
            int n = 0;
            for (int i = 0; i < items.Length && n < rows.Length; i++)
            {
                if (items[i].Header) continue;
                int s = ScoreLow(q, low[i]);
                if (s < 0)
                {
                    int g = ScoreLow(q, extra[i]);
                    s = g < 0 ? -1 : 5000 + g;
                }
                if (s < 0) continue;
                int k = n++;
                while (k > 0 && score[k - 1] > s) { rows[k] = rows[k - 1]; score[k] = score[k - 1]; k--; }
                rows[k] = i;
                score[k] = s;
            }
            return n;
        }

        /// The first option whose text is `text` (case-insensitive), -1 if none.
        public static int IndexOf(DropdownItem[] items, string text)
        {
            for (int i = 0; i < items.Length; i++)
                if (!items[i].Header && string.Equals(items[i].Text, text, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }
    }
}
