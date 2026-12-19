using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The settings registry's pure half (T-0954; decisions.md *Settings
    // registry*): what a setting is, the group it sits in, and the order a
    // page draws its rows in. A module declares a setting once
    // (Core/SettingsRegistry); nothing else lists it. The draw code asks
    // here for a page's rows; the first-start box asks for the rows flagged
    // for it. No Unity types: tested.
    //
    // Adding a setting to an existing group is one declaration in its
    // module. A new group is one line in SettingGroups. A new page is a
    // SettingsPages id and its groups.
    // ------------------------------------------------------------------

    /// How a row is drawn: a tick, underlined words, a slider with its number, a label with an
    /// action word, or a part its module draws itself at that place in the group. Edit HUD's
    /// pages add a - n + stepper and a 0..1 fraction slider typed in place (T-0957).
    public enum SettingKind { Tick, Choice, Slider, Action, Part, Stepper, Fraction }

    /// A page's group: its heading band (none for a null heading) and its place on the page.
    public sealed class SettingGroup
    {
        public const int Left = 0, Right = 1;

        public readonly string Id;
        public readonly int Page;
        public readonly string Heading;
        public readonly int Order;
        /// The column it takes when its page is wide enough for two and both have a group to
        /// show (SettingCatalog.TwoColumns); otherwise the page is one column in Order.
        public readonly int Column;

        public SettingGroup(string id, int page, string heading, int order) : this(id, page, heading, order, Left) { }

        public SettingGroup(string id, int page, string heading, int order, int column)
        {
            Id = id;
            Page = page;
            Heading = heading;
            Order = order;
            Column = column == Right ? Right : Left;
        }
    }

    /// Every group, in one place: a page's layout is read here top to bottom.
    public static class SettingGroups
    {
        // Settings > GENERAL. Left: the practice file's column as mock T-0712-first-open.html
        // (general); right: the column of mock T-0712-settings.html (general). The run file has
        // only the right-hand groups, so its page is that one column, as its mock; with the
        // practice file the two sit side by side instead of one list that scrolls (T-0960,
        // author 2026-12-19: "put some of the extra vertical rows in the right pane").
        public static readonly SettingGroup Features = new SettingGroup("general.features", SettingsPages.General, "OVERLAY FEATURES", 10, SettingGroup.Left);
        public static readonly SettingGroup KeyHints = new SettingGroup("general.keyhints", SettingsPages.General, "KEY HINTS", 20, SettingGroup.Left);
        public static readonly SettingGroup Runner = new SettingGroup("general.runner", SettingsPages.General, "RUNNER", 30, SettingGroup.Right);
        public static readonly SettingGroup Sends = new SettingGroup("general.sends", SettingsPages.General, "SENDS TO THE WEBSITE", 40, SettingGroup.Right);
        public static readonly SettingGroup Updates = new SettingGroup("general.updates", SettingsPages.General, "UPDATES", 50, SettingGroup.Right);
        public static readonly SettingGroup Performance = new SettingGroup("general.performance", SettingsPages.General, "PERFORMANCE", 60, SettingGroup.Right);

        // Settings > DEATHS (mock docs/mocks/T-0712-settings.html deaths; T-0759): one group, no heading
        public static readonly SettingGroup Deaths = new SettingGroup("deaths.rows", SettingsPages.Deaths, null, 10);

        // Settings > GAME (mock T-0712-practice-settings.html; T-0781): one column, as its mock, until
        // the author picks which groups go right (inbox I-0282)
        public static readonly SettingGroup Player = new SettingGroup("game.player", SettingsPages.Game, "PLAYER", 10);
        public static readonly SettingGroup World = new SettingGroup("game.world", SettingsPages.Game, "WORLD", 20);
        public static readonly SettingGroup ItemCaps = new SettingGroup("game.itemcaps", SettingsPages.Game, "ITEM CAPS", 30);

        // Views > RUN LINES (mock T-0712-views.html rev 4; T-0763): the left column, then the right
        public static readonly SettingGroup Lines = new SettingGroup("views.lines", SettingsPages.ViewsRunLines, "LINES", 10);
        public static readonly SettingGroup ThisRun = new SettingGroup("views.thisrun", SettingsPages.ViewsRunLines, "THIS RUN", 20);
        public static readonly SettingGroup ComparedRun = new SettingGroup("views.compared", SettingsPages.ViewsRunLinesB, "COMPARED RUN", 10);
        public static readonly SettingGroup MoreLines = new SettingGroup("views.morelines", SettingsPages.ViewsRunLinesB, "MORE LINES", 20);
        // Views > REPLAY: one group, no heading (T-0886)
        public static readonly SettingGroup Replay = new SettingGroup("views.replay", SettingsPages.ViewsReplay, null, 10);

        // Edit HUD > Timer (mock T-0712-edithud.html; T-0957): the same bands as the page had
        public static readonly SettingGroup TimerLayout = new SettingGroup("edit.timer.layout", SettingsPages.EditTimer, "LAYOUT", 10);
        public static readonly SettingGroup TimerColumns = new SettingGroup("edit.timer.columns", SettingsPages.EditTimer, "COLUMNS", 20);
        public static readonly SettingGroup TimerUnder = new SettingGroup("edit.timer.under", SettingsPages.EditTimer, "UNDER THE CLOCK", 30);
        public static readonly SettingGroup TimerHundred = new SettingGroup("edit.timer.hundred", SettingsPages.EditTimer, "100% LINES", 40);
        public static readonly SettingGroup TimerColours = new SettingGroup("edit.timer.colours", SettingsPages.EditTimer, "COLOURS", 50);

        // Edit HUD > Finish screen and Inputs (T-0957); the first group of each has no band
        public static readonly SettingGroup ResultsTop = new SettingGroup("edit.results.top", SettingsPages.EditResults, null, 10);
        public static readonly SettingGroup ResultsColumns = new SettingGroup("edit.results.columns", SettingsPages.EditResults, "COLUMNS", 20);
        public static readonly SettingGroup ResultsLines = new SettingGroup("edit.results.lines", SettingsPages.EditResults, "LINES", 30);
        public static readonly SettingGroup InputsTop = new SettingGroup("edit.inputs.top", SettingsPages.EditInputs, null, 10);
        public static readonly SettingGroup InputsKeys = new SettingGroup("edit.inputs.keys", SettingsPages.EditInputs, "KEYS", 20);

        // Edit HUD > Values (THE COLUMN) and a value's page (T-0957): the value's page is one group, no band
        public static readonly SettingGroup TheColumn = new SettingGroup("edit.column", SettingsPages.EditColumn, "THE COLUMN", 10);
        public static readonly SettingGroup ValueRows = new SettingGroup("edit.value", SettingsPages.EditValue, null, 10);

        // Practice > EDIT (mock T-0712-practice.html rev 9; T-0957): one group a column, no band; the
        // scope is the edited spot, which each row's module reads
        public static readonly SettingGroup SpotLeft = new SettingGroup("edit.spot.left", SettingsPages.PracticeEditLeft, null, 10);
        public static readonly SettingGroup SpotRight = new SettingGroup("edit.spot.right", SettingsPages.PracticeEditRight, null, 10);

        // Settings > PAINT (mock T-0712-practice-settings.html; T-0470); its PREVIEW is the page's aside
        public static readonly SettingGroup PaintKeys = new SettingGroup("paint.keys", SettingsPages.Paint, "IN THE WORLD", 10);
        public static readonly SettingGroup Brush = new SettingGroup("paint.brush", SettingsPages.Paint, "BRUSH", 20);
        public static readonly SettingGroup Marks = new SettingGroup("paint.marks", SettingsPages.Paint, "MARKS", 30);
    }

    /// The first-open boxes a setting can be asked in.
    public static class AskBoxes
    {
        /// The first-start box "Online" (T-0457, T-0748): everything that sends or fetches.
        public const string FirstStart = "first-start";
    }

    /// One declared setting: where it sits and how it is drawn. Its value lives with its module.
    public sealed class SettingDef
    {
        public string Id;
        public SettingKind Kind;
        public SettingGroup Group;
        /// Its place inside the group: lower first; ties in the order declared.
        public int Order;
        /// The row's label (sentence case); a part has none.
        public string Label;
        /// The words of a log line about it ("Settings: <LogName> on.").
        public string LogName;

        /// The first-open box it is asked in (AskBoxes), or null.
        public string AskBox;
        public int AskOrder;
        /// Rides in the box with another setting's question (its id): shown while that one is
        /// asked, never asked by itself (the update check beside Runs).
        public string AskWith;
    }

    public sealed class SettingCatalog
    {
        private readonly List<SettingDef> _defs = new List<SettingDef>();
        private readonly Dictionary<string, int> _index = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<int, int[]> _pageRows = new Dictionary<int, int[]>();
        private readonly Dictionary<string, int[]> _askRows = new Dictionary<string, int[]>(StringComparer.Ordinal);
        private static readonly int[] None = new int[0];

        public int Count { get { return _defs.Count; } }

        /// Goes up with every setting added: a cached layout is redone when it changes.
        public int Version { get; private set; }

        public SettingDef At(int i) { return _defs[i]; }

        /// The setting's index, -1 for an id nobody declared.
        public int IndexOf(string id)
        {
            int i;
            return id != null && _index.TryGetValue(id, out i) ? i : -1;
        }

        /// Adds a setting; false with `why` for one that cannot be placed (no id, no group, an id
        /// already declared), so a second module never takes over another's row.
        public bool Add(SettingDef d, out string why)
        {
            why = null;
            if (d == null || string.IsNullOrEmpty(d.Id)) { why = "no id"; return false; }
            if (d.Group == null) { why = "no group"; return false; }
            if (_index.ContainsKey(d.Id)) { why = "declared twice"; return false; }
            _index[d.Id] = _defs.Count;
            _defs.Add(d);
            _pageRows.Clear();
            _askRows.Clear();
            Version++;
            return true;
        }

        /// Puts a declared setting in a first-open box: at `order` there, riding with `with`'s
        /// question when that is given (null: it has its own). False with `why` for a setting
        /// nobody declared, no box, or one that would ride with itself. The box's rows are read
        /// again, whenever this is called.
        public bool Ask(string id, string box, int order, string with, out string why)
        {
            why = null;
            int i = IndexOf(id);
            if (i < 0) { why = "not declared"; return false; }
            if (string.IsNullOrEmpty(box)) { why = "names no box"; return false; }
            if (with != null && string.Equals(with, id, StringComparison.Ordinal)) { why = "rides with itself"; return false; }
            SettingDef d = _defs[i];
            d.AskBox = box;
            d.AskOrder = order;
            d.AskWith = with;
            _askRows.Clear();
            Version++;
            return true;
        }

        /// The page a setting is on (SettingsPages), -1 for an id nobody declared.
        public int PageOf(string id)
        {
            int i = IndexOf(id);
            return i < 0 ? -1 : _defs[i].Group.Page;
        }

        /// A page's rows in drawing order: by the group's place, then the row's, ties in the order
        /// declared. Kept until a setting is added; the caller does not change the array.
        public int[] Rows(int page)
        {
            int[] rows;
            if (_pageRows.TryGetValue(page, out rows)) return rows;
            List<int> on = new List<int>();
            for (int i = 0; i < _defs.Count; i++) if (_defs[i].Group.Page == page) on.Add(i);
            rows = on.ToArray();
            // insertion sort: stable, and List.Sort is not
            for (int i = 1; i < rows.Length; i++)
            {
                int r = rows[i], at = i;
                while (at > 0 && PageBefore(r, rows[at - 1])) { rows[at] = rows[at - 1]; at--; }
                rows[at] = r;
            }
            _pageRows[page] = rows;
            return rows;
        }

        private bool PageBefore(int a, int b)
        {
            SettingDef x = _defs[a], y = _defs[b];
            if (x.Group.Order != y.Group.Order) return x.Group.Order < y.Group.Order;
            int g = string.CompareOrdinal(x.Group.Id, y.Group.Id);   // two groups on one place stay apart
            if (g != 0) return g < 0;
            return x.Order < y.Order;
        }

        /// A first-open box's rows in its order (AskOrder, ties in the order declared).
        public int[] AskRows(string box)
        {
            if (box == null) return None;
            int[] rows;
            if (_askRows.TryGetValue(box, out rows)) return rows;
            List<int> on = new List<int>();
            for (int i = 0; i < _defs.Count; i++) if (string.Equals(_defs[i].AskBox, box, StringComparison.Ordinal)) on.Add(i);
            rows = on.ToArray();
            for (int i = 1; i < rows.Length; i++)
            {
                int r = rows[i], at = i;
                while (at > 0 && _defs[r].AskOrder < _defs[rows[at - 1]].AskOrder) { rows[at] = rows[at - 1]; at--; }
                rows[at] = r;
            }
            _askRows[box] = rows;
            return rows;
        }

        /// Which of a box's rows show now. `rows` is AskRows(box); `needs[k]` says row k's own
        /// question is unanswered (false for a row that rides with another). A row shows while
        /// its question is unanswered, or while the one it rides with is. Fills `shown` and
        /// returns how many show; 0 = no box.
        public int AskShown(int[] rows, bool[] needs, bool[] shown)
        {
            int n = 0;
            for (int k = 0; k < rows.Length; k++)
            {
                SettingDef d = _defs[rows[k]];
                bool on;
                if (d.AskWith == null) on = needs[k];
                else
                {
                    on = false;
                    for (int j = 0; j < rows.Length; j++)
                        if (string.Equals(_defs[rows[j]].Id, d.AskWith, StringComparison.Ordinal)) { on = _defs[rows[j]].AskWith == null && needs[j]; break; }
                }
                shown[k] = on;
                if (on) n++;
            }
            return n;
        }

        /// The one rule for every registry page's columns (T-0960): two columns side by side
        /// when the page is wide enough for both (`w` at least two of `colW` and the `gap`) and
        /// each column has a row to show; else one column, the groups in their Order. So a page
        /// fills its right-hand side before it scrolls, and a page with one column's worth of
        /// groups (the run file's GENERAL) stays the single column of its mock. `rows` is
        /// Rows(page); `shown[i]` says row i is drawn now.
        public bool TwoColumns(int[] rows, bool[] shown, float w, float colW, float gap)
        {
            if (w < colW * 2f + gap) return false;
            bool left = false, right = false;
            for (int i = 0; i < rows.Length; i++)
            {
                if (!shown[i]) continue;
                if (_defs[rows[i]].Group.Column == SettingGroup.Right) right = true; else left = true;
                if (left && right) return true;
            }
            return false;
        }

        // --- a page's band rule (T-0957) ----------------------------------------------------

        private readonly Dictionary<int, float[]> _bands = new Dictionary<int, float[]>();

        /// The ground above a page's first band and above every later one. A page that says
        /// nothing keeps the Settings rule (0 for the first, `gap` after); Edit HUD's pages put
        /// the same ground over every band, the first included.
        public void SetBands(int page, float firstGap, float gap) { _bands[page] = new[] { firstGap, gap }; }

        /// The ground over a band on `page`: `first` for the page's first band, else the rest.
        public float BandGap(int page, bool first, float defaultGap)
        {
            float[] b;
            if (_bands.TryGetValue(page, out b)) return first ? b[0] : b[1];
            return first ? 0f : defaultGap;
        }

        /// The shown rows as bits (row k of the box = bit k): the box is sized again when it changes.
        public static int AskMask(bool[] shown, int count)
        {
            int m = 0;
            for (int k = 0; k < count && k < 31; k++) if (shown[k]) m |= 1 << k;
            return m;
        }
    }

    /// The ticks a first-open box carries until it is answered: nothing is written before
    /// CONTINUE. A question starts off (nothing is sent or turned on until the runner ticks
    /// it); a row that rides beside a question starts at its setting's own value.
    public sealed class AskTicks
    {
        private bool[] _value = new bool[0];

        /// The first values have been taken (Start) and no answer has come since.
        public bool Ready { get; private set; }

        /// Takes the first values once: `rides[k]` says row k rides beside a question,
        /// `current[k]` is its setting's value now. A second call before Answered changes nothing.
        public void Start(bool[] rides, bool[] current)
        {
            if (Ready) return;
            Ready = true;
            if (_value.Length != rides.Length) _value = new bool[rides.Length];
            for (int k = 0; k < rides.Length; k++) _value[k] = rides[k] && current[k];
        }

        public bool Value(int k) { return k >= 0 && k < _value.Length && _value[k]; }

        public void Toggle(int k) { if (k >= 0 && k < _value.Length) _value[k] = !_value[k]; }

        /// The box was answered: the next one starts from its settings again.
        public void Answered() { Ready = false; }
    }
}
