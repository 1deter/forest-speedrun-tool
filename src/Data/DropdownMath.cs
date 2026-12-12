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

        public const float NoMatch = -1e9f;
        public const int MaxQuery = 40, MaxText = 160;
        private static readonly float[] _dp = new float[MaxQuery * MaxText];
        private static readonly int[] _bk = new int[MaxQuery * MaxText];

        // A letter that starts a word or a number (the mock's isStart).
        private static bool IsStart(string t, int j)
        {
            if (j == 0) return true;
            char p = t[j - 1];
            if (char.IsWhiteSpace(p) || p == '-' || p == '(' || p == '/' || p == ':' || p == '.' || p == ',' || p == '#' || p == '_') return true;
            return char.IsDigit(t[j]) && !char.IsDigit(p);
        }

        /// The mock's fuzzy(): the best way to lay the query's letters in order along the
        /// text, higher is better, NoMatch if they do not fit. A letter at a word start
        /// scores 4 (else 1), one right after the last +2, each skipped letter costs a
        /// little. `q` is NormQuery's, `t` lower case. `pos` (may be null) gets the
        /// letters' places. No allocation (shared buffers: one thread, OnGUI).
        public static float Fuzzy(string q, string t, int[] pos)
        {
            int m = q.Length, n = Math.Min(t.Length, MaxText);
            if (m == 0) return 0f;
            if (m > MaxQuery || n == 0) return NoMatch;
            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    int at = i * MaxText + j;
                    _dp[at] = NoMatch;
                    _bk[at] = -1;
                    if (t[j] != q[i]) continue;
                    float bonus = 1f + (IsStart(t, j) ? 3f : 0f);
                    if (i == 0) { _dp[at] = bonus - j * 0.01f; continue; }
                    float best = NoMatch;
                    int b = -1;
                    for (int k = 0; k < j; k++)
                    {
                        float prev = _dp[(i - 1) * MaxText + k];
                        if (prev == NoMatch) continue;
                        float v = prev + (k == j - 1 ? 2f : 0f) - (j - k - 1) * 0.02f;
                        if (v > best) { best = v; b = k; }
                    }
                    if (b >= 0) { _dp[at] = best + bonus; _bk[at] = b; }
                }
            }
            float top = NoMatch;
            int bj = -1;
            for (int j = 0; j < n; j++)
                if (_dp[(m - 1) * MaxText + j] > top) { top = _dp[(m - 1) * MaxText + j]; bj = j; }
            if (bj < 0) return NoMatch;
            if (pos != null && pos.Length >= m)
                for (int i = m - 1, j = bj; i >= 0; i--) { pos[i] = j; j = _bk[i * MaxText + j]; }
            return top;
        }

        /// How well `query` fits `text` (higher is better; NoMatch if it does not).
        public static float Score(string query, string text)
        {
            string q = NormQuery(query);
            if (q.Length == 0) return 0f;
            return string.IsNullOrEmpty(text) ? NoMatch : Fuzzy(q, text.ToLowerInvariant(), null);
        }

        /// Where the query's letters sit in `text` (the places the list lights up), into
        /// `pos`; returns how many (0: no match).
        public static int MatchPositions(string query, string text, int[] pos)
        {
            string q = NormQuery(query);
            if (q.Length == 0 || string.IsNullOrEmpty(text) || q.Length > pos.Length) return 0;
            return Fuzzy(q, text.ToLowerInvariant(), pos) == NoMatch ? 0 : q.Length;
        }

        /// The group heading above item `index` ("" when the list has none).
        public static string GroupOf(DropdownItem[] items, int index)
        {
            for (int i = Math.Min(index, items.Length - 1); i >= 0; i--)
                if (items[i].Header) return items[i].Text;
            return "";
        }

        /// The options whose own text fits `query`, best first (ties keep the list's order),
        /// into `rows`; returns how many. `exclude` (the pick, shown on top) is not listed.
        /// Only the text matches: never a group name or the grey words beside it.
        public static int FilterRows(DropdownItem[] items, string query, int[] rows, int exclude)
        {
            string[] low = new string[items.Length];
            for (int i = 0; i < items.Length; i++) low[i] = items[i].Text.ToLowerInvariant();
            return FilterRows(items, low, NormQuery(query), rows, new float[rows.Length], exclude);
        }

        /// The same on texts made once (lower case) and a score buffer as long as `rows`:
        /// nothing is allocated, so it can run when the letters change.
        public static int FilterRows(DropdownItem[] items, string[] low, string q, int[] rows, float[] score, int exclude)
        {
            int n = 0;
            for (int i = 0; i < items.Length && n < rows.Length; i++)
            {
                if (items[i].Header || i == exclude) continue;
                float s = Fuzzy(q, low[i], null);
                if (s == NoMatch) continue;
                int k = n++;
                while (k > 0 && score[k - 1] < s) { rows[k] = rows[k - 1]; score[k] = score[k - 1]; k--; }
                rows[k] = i;
                score[k] = s;
            }
            return n;
        }

        /// What a runner sees of an event's label: its first words, cut at " (" and, except
        /// for a cave's "Entered Cave 8 - Sinkhole cave", at " - " (the long notes after it).
        public static string ShortLabel(string label)
        {
            if (string.IsNullOrEmpty(label)) return label;
            int cut = label.IndexOf(" (", StringComparison.Ordinal);
            if (!label.StartsWith("Entered ", StringComparison.Ordinal) && !label.StartsWith("Left ", StringComparison.Ordinal))
            {
                int dash = label.IndexOf(" - ", StringComparison.Ordinal);
                if (dash >= 0 && (cut < 0 || dash < cut)) cut = dash;
            }
            return cut > 0 ? label.Substring(0, cut) : label;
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
