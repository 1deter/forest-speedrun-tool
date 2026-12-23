using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The settings registry (T-0954; decisions.md *Settings registry*,
    // author 2026-12-19: a setting is declared once and shows wherever it
    // belongs "without having to manually adjust a bunch of things").
    //
    // A module declares each of its settings once, in Initialise:
    //
    //   ctx.Settings.Tick(this, SettingGroups.Updates, 10, "net.atStartup",
    //       "Check for updates at startup", entry).Log("check for updates at startup");
    //
    // and from that one line the registry
    //   - draws the row in its group on its Settings page, in the kit's look
    //     (Core/MenuRows.Kit), under the group's heading band;
    //   - marks it for the notice light by its id (Core/LitRow), so a notice
    //     can open the page on it (PageOf);
    //   - writes the value and logs the change;
    //   - with .AskOnce(...), asks it in a first-open box until answered, and
    //     keeps the answered flag itself.
    // A row the kit has no shape for (the runner's name, the held reports'
    // SEND / DELETE) is a Part: its module draws it, at its place in a group.
    //
    // Isolation, as the host's: a row that throws is dropped and logged and
    // the page goes on; a disabled module's rows go with it (OwnerFailed).
    // Nothing allocates in a draw: labels are made at declaration, a note's
    // text is set only when it changes, delegates are made once.
    // The layout itself (groups, order, which box rows show) is
    // Data/SettingCatalog, tested.
    //
    // Edit HUD's option pages and the Practice EDIT frame draw from it too
    // (T-0957): a page is a registry page id drawn in the caller's column
    // (DrawPageAt) and its scope - the picked HUD value, the edited spot - is
    // read by each row's getter and setter. A page's band rule (PageBands:
    // Edit HUD puts the same ground over every band, the first included), a
    // - n + Stepper and a typed-in-place Fraction slider are kinds of their
    // own; a row's rect for its hover tip (TipRect), a choice that also
    // answers a click on its lit word (SetOnLit) and a tick written without
    // a "Settings:" line (Silent: the page's own line, or none, as before).
    // ------------------------------------------------------------------
    public sealed class Setting
    {
        public readonly SettingDef Def;
        internal readonly OverlayModule Owner;
        internal SettingsRegistry Registry;
        internal GUIContent Label;
        internal Func<GUIContent> LabelNow;
        internal RowLook Look = MenuRows.PageRow;
        internal Feature Gate;
        internal Func<bool> ShownIf, OffIf, WaitingIf;
        internal GUIContent FixedNote;
        internal Func<string> NoteNow;
        internal readonly GUIContent NoteShown = new GUIContent("");
        internal bool Dead;

        // a tick
        internal ConfigEntry<bool> BoolEntry;
        internal Func<bool> GetBool;
        internal Action<bool> SetBool;
        // underlined words
        internal GUIContent[] Words;
        internal Func<int> GetInt;
        internal Action<int> SetInt;
        // a slider and its number
        internal ConfigEntry<float> FloatEntry;
        internal Func<float> GetFloat;
        internal Action<float> SetFloat;
        internal float Min, Reach, Max, Step;
        internal int Decimals;
        internal string Unit;
        // an action word
        internal GUIContent ActionWord;
        internal Func<bool> Can;
        internal Action Click;
        // a part
        internal PagePart Part;
        // a hover tip over the row
        internal GUIContent FixedTip;
        internal Func<GUIContent> TipNow;
        internal float TipInset = -1f, TipLess;   // the tip's rect: inset (-1: the row's Pad) and height cut
        internal bool Quiet;                       // a config-entry tick the registry writes without its own log line
        internal bool ClickLit;                    // a click on a choice's lit word counts
        // a stepper (- n +) and a fraction slider typed in place (Edit HUD)
        internal Func<GUIContent> ValueNow;
        internal Func<bool> CanDown, CanUp;
        internal Action<int> OnStep;
        internal float ShownMin, ShownMax;
        // a page's aside (SettingsRegistry.Aside)
        internal PageAside Aside;

        // a first-open box
        internal GUIContent AskLabel, AskNote;
        internal string AskLogName;
        internal Func<bool> AskNeeds;
        internal Action<bool> AskApply;
        internal ConfigEntry<bool> AskedEntry;

        internal Setting(SettingDef def, OverlayModule owner)
        {
            Def = def;
            Owner = owner;
            Gate = owner != null ? owner.Feature : Feature.None;
        }

        /// The words of its log line: "Settings: <name> on." (a setter of the module's own logs itself).
        public Setting Log(string name) { Def.LogName = name; return this; }

        /// A grey line under the row, always there.
        public Setting Note(string text) { FixedNote = new GUIContent(text); return this; }

        /// A grey line under the row while `text` gives one ("" or null: none): a result, a queue.
        public Setting NoteWhen(Func<string> text) { NoteNow = text; return this; }

        /// The row is there only while `shown` says so.
        public Setting Shown(Func<bool> shown) { ShownIf = shown; return this; }

        /// The row is grey and dead while `off` says so (a run's category holds it).
        public Setting Off(Func<bool> off) { OffIf = off; return this; }

        /// A tick drawn yellow while a second click is wanted; `label` gives the words meanwhile.
        public Setting Waiting(Func<bool> waiting, Func<GUIContent> label) { WaitingIf = waiting; LabelNow = label; return this; }

        /// The overlay feature the row belongs to when it is not its module's (None: always).
        public Setting OfFeature(Feature f) { Gate = f; return this; }

        public Setting Rows(RowLook look) { Look = look; return this; }

        /// A slider whose setter is cheap (a field and a queued write): it is called while the
        /// handle is dragged, so a preview follows the drag (T-1001).
        public Setting Live() { LiveDrag = true; return this; }
        internal bool LiveDrag;

        /// A hover tip over the row (the Views pages' rows say what they do).
        public Setting Tip(GUIContent tip) { FixedTip = tip; return this; }

        /// The same, its words from the module while it gives some (a status), else none.
        public Setting TipWhen(Func<GUIContent> tip) { TipNow = tip; return this; }

        /// The tip's rect when it is not the row's inside: `inset` each side, `less` shorter
        /// (Edit HUD's rows hint over the whole width, 4 short).
        public Setting TipRect(float inset, float less) { TipInset = inset; TipLess = less; return this; }

        /// A config-entry tick written with no "Settings:" line (the page's own line says it, or none did before).
        public Setting Silent() { Quiet = true; return this; }

        /// A click on a choice's lit word calls the setter too (the saved value may be another).
        public Setting SetOnLit() { ClickLit = true; return this; }

        /// Asked in a first-open box until answered, by the module's own question: `needs` says it
        /// is still open, `answer` takes the tick the runner left and closes it.
        public Setting Ask(string box, int order, string label, string note, string logName, Func<bool> needs, Action<bool> answer)
        {
            AskLabel = new GUIContent(label);
            AskNote = note != null ? new GUIContent(note) : null;
            AskLogName = logName;
            AskNeeds = needs;
            AskApply = answer;
            if (Registry != null) Registry.PutInBox(this, box, order, null);
            return this;
        }

        /// Shown in the box beside another setting's question (`with`: its id), starting at its
        /// own value; never asked by itself.
        public Setting AskBeside(string box, int order, string with, string label, string logName)
        {
            AskLabel = new GUIContent(label);
            AskLogName = logName;
            if (Registry != null) Registry.PutInBox(this, box, order, with);
            return this;
        }
    }

    /// A page's aside (PAINT's PREVIEW): from the page's `top` with its rows ending at `rowsEnd`,
    /// in a column `w` of a page `wide` across; returns the page's bottom.
    public delegate float PageAside(float top, float rowsEnd, float w, float wide);

    public sealed class SettingsRegistry
    {
        /// The config section of the answered flags the registry keeps itself (AskOnce).
        public const string AskedSection = "Asked";

        private readonly SettingCatalog _catalog = new SettingCatalog();
        private readonly List<Setting> _settings = new List<Setting>();
        private readonly Dictionary<ConfigEntryBase, string> _claims = new Dictionary<ConfigEntryBase, string>();
        private readonly Dictionary<SettingGroup, GUIContent> _heads = new Dictionary<SettingGroup, GUIContent>();
        private readonly ModuleContext _ctx;

        public SettingsRegistry(ModuleContext ctx) { _ctx = ctx; }

        public SettingCatalog Catalog { get { return _catalog; } }

        private ManualLogSource Logger { get { return _ctx.Log; } }

        // --- declaring ---------------------------------------------------------------

        /// A tick on a config entry: the registry writes it and logs the change.
        public Setting Tick(OverlayModule owner, SettingGroup group, int order, string id, string label, ConfigEntry<bool> entry)
        {
            Setting s = Add(owner, group, order, id, SettingKind.Tick, label);
            s.BoolEntry = entry;
            Claim(id, entry);
            return s;
        }

        /// A tick the module reads and writes itself (its setter does what a change needs, and logs).
        public Setting Tick(OverlayModule owner, SettingGroup group, int order, string id, string label, Func<bool> get, Action<bool> set)
        {
            Setting s = Add(owner, group, order, id, SettingKind.Tick, label);
            s.GetBool = get;
            s.SetBool = set;
            return s;
        }

        /// A choose-one of up to four words (capitals); `set` gets the word clicked.
        public Setting Choice(OverlayModule owner, SettingGroup group, int order, string id, string label, string[] words, Func<int> get, Action<int> set)
        {
            Setting s = Add(owner, group, order, id, SettingKind.Choice, label);
            s.Words = new GUIContent[words.Length];
            for (int i = 0; i < words.Length; i++) s.Words[i] = new GUIContent(words[i]);
            s.GetInt = get;
            s.SetInt = set;
            return s;
        }

        /// The same with words the module keeps (its summary reads them too).
        public Setting Choice(OverlayModule owner, SettingGroup group, int order, string id, string label, GUIContent[] words, Func<int> get, Action<int> set)
        {
            Setting s = Add(owner, group, order, id, SettingKind.Choice, label);
            s.Words = words;
            s.GetInt = get;
            s.SetInt = set;
            return s;
        }

        /// A slider from `min` to `reach` with its number, typed up to `max`.
        public Setting Slider(OverlayModule owner, SettingGroup group, int order, string id, string label, ConfigEntry<float> entry,
                              float min, float reach, float max, float step, int decimals, string unit)
        {
            Setting s = Add(owner, group, order, id, SettingKind.Slider, label);
            s.FloatEntry = entry;
            Claim(id, entry);
            s.Min = min; s.Reach = reach; s.Max = max; s.Step = step; s.Decimals = decimals; s.Unit = unit;
            return s;
        }

        /// A slider the module reads and writes itself (a value shown in other units than it is kept
        /// in: paint's size in cm, kept in metres); its setter writes once and logs.
        public Setting Slider(OverlayModule owner, SettingGroup group, int order, string id, string label, Func<float> get, Action<float> set,
                              float min, float reach, float max, float step, int decimals, string unit)
        {
            Setting s = Add(owner, group, order, id, SettingKind.Slider, label);
            s.GetFloat = get;
            s.SetFloat = set;
            s.Min = min; s.Reach = reach; s.Max = max; s.Step = step; s.Decimals = decimals; s.Unit = unit;
            return s;
        }

        /// Edit HUD's - n + stepper: `value` gives the number's words, `step` gets -1 or 1.
        public Setting Stepper(OverlayModule owner, SettingGroup group, int order, string id, string label,
                               Func<GUIContent> value, Func<bool> canDown, Func<bool> canUp, Action<int> step)
        {
            Setting s = Add(owner, group, order, id, SettingKind.Stepper, label);
            s.ValueNow = value; s.CanDown = canDown; s.CanUp = canUp; s.OnStep = step;
            return s;
        }

        /// Edit HUD's slider of a 0..1 fraction with its number typed in place (`shown` gives the
        /// words, reading `shownMin`..`shownMax` across); `set` gets the fraction after a move,
        /// and keeps its own write timing.
        public Setting Fraction(OverlayModule owner, SettingGroup group, int order, string id, string label,
                                Func<float> get, Func<GUIContent> shown, float shownMin, float shownMax, Action<float> set)
        {
            Setting s = Add(owner, group, order, id, SettingKind.Fraction, label);
            s.GetFloat = get; s.ValueNow = shown; s.ShownMin = shownMin; s.ShownMax = shownMax; s.SetFloat = set;
            return s;
        }

        /// A page's band rule: `firstGap` of ground over its first band, `gap` over the rest
        /// (the default is 0 and MenuRows.BandGap; Edit HUD's pages use EditRows.BandGap for both).
        public void PageBands(int page, float firstGap, float gap) { _catalog.SetBands(page, firstGap, gap); }

        /// A label with an action word at the right (OPEN, DELETE); `can` false greys it.
        public Setting ActionWord(OverlayModule owner, SettingGroup group, int order, string id, string label, string action, Func<bool> can, Action click)
        {
            Setting s = Add(owner, group, order, id, SettingKind.Action, label);
            s.ActionWord = new GUIContent(action);
            s.Can = can;
            s.Click = click;
            return s;
        }

        /// A part the module draws itself at this place in the group: at `x` from `y` across `w`
        /// (its column, wherever the page put it); it returns the y below.
        public Setting Part(OverlayModule owner, SettingGroup group, int order, string id, PagePart part)
        {
            Setting s = Add(owner, group, order, id, SettingKind.Part, null);
            s.Part = part;
            return s;
        }

        /// Asks a config-entry tick once in a first-open box: the registry keeps the answered flag
        /// ([Asked] <id>), so the module declares nothing else. The box's tick starts off, as every
        /// question's (the entry keeps its value until the box is answered); a tick by hand on its
        /// Settings page answers it too.
        public Setting AskOnce(Setting s, string box, int order, string note)
        {
            if (s == null || s.BoolEntry == null || s.Dead) return s;
            s.AskLabel = s.Label;
            s.AskNote = note != null ? new GUIContent(note) : null;
            s.AskLogName = s.Def.LogName ?? s.Def.Label;
            s.AskedEntry = _ctx.Config.Bind(AskedSection, s.Def.Id, false,
                "The first-open question about '" + s.Def.Label + "' was answered; it never comes back.");
            PutInBox(s, box, order, null);
            return s;
        }

        // A setting joins a first-open box: the catalog checks it, and every box is read again
        // (a module may ask after a box was first looked at).
        internal void PutInBox(Setting s, string box, int order, string with)
        {
            if (s.Dead) return;
            string why;
            if (!_catalog.Ask(s.Def.Id, box, order, with, out why))
                Logger.LogWarning("Settings: setting '" + s.Def.Id + "' not asked in a first-open box (" + why + ").");
            _asks.Clear();
        }

        private Setting Add(OverlayModule owner, SettingGroup group, int order, string id, SettingKind kind, string label)
        {
            SettingDef d = new SettingDef { Id = id, Kind = kind, Group = group, Order = order, Label = label };
            Setting s = new Setting(d, owner);
            s.Registry = this;
            if (label != null) s.Label = new GUIContent(label);
            string why;
            if (!_catalog.Add(d, out why))
            {
                // the declaration is kept out of every page; its module still gets an object to finish its line on
                s.Dead = true;
                Logger.LogWarning("Settings: setting '" + id + "' not registered (" + why + ").");
                return s;
            }
            _settings.Add(s);
            _asks.Clear();
            return s;
        }

        // --- a group's band and a page's aside (T-0955) -------------------------------------

        // What a group's band carries beyond its heading: grey capitals at its right (the run's
        // category holds the rows) and a tick that governs the group's rows.
        private sealed class BandParts
        {
            public OverlayModule Owner;
            public Func<GUIContent> Note;
            public Func<bool> On, Locked;
            public Action Flip;
            public GUIContent Tip;
            public bool Dead;
        }

        private readonly Dictionary<SettingGroup, BandParts> _bandParts = new Dictionary<SettingGroup, BandParts>();

        private BandParts BandOf(OverlayModule owner, SettingGroup g)
        {
            BandParts b;
            if (!_bandParts.TryGetValue(g, out b)) { b = new BandParts(); _bandParts[g] = b; }
            b.Owner = owner;
            return b;
        }

        /// Grey capitals at the right of `group`'s band while `note` gives them (null: none);
        /// left of the band's tick when it has one.
        public void BandNote(OverlayModule owner, SettingGroup group, Func<GUIContent> note) { BandOf(owner, group).Note = note; }

        /// A tick in `group`'s band (the band is the click; dead while `locked`); off, the module
        /// greys the group's rows in place (their Off), so nothing moves.
        public void BandTick(OverlayModule owner, SettingGroup group, Func<bool> on, Func<bool> locked, Action flip)
        {
            BandParts b = BandOf(owner, group);
            b.On = on;
            b.Locked = locked;
            b.Flip = flip;
        }

        /// A hover tip over `group`'s band (the LINES band's).
        public void BandTip(OverlayModule owner, SettingGroup group, GUIContent tip) { BandOf(owner, group).Tip = tip; }

        private readonly Dictionary<int, PreviewOf> _previews = new Dictionary<int, PreviewOf>();
        private sealed class PreviewOf { public OverlayModule Owner; public PreviewPart Draw; public bool Dead; }

        /// A Views page's PREVIEW sample, drawn by Views in its frame (T-0956). One a page.
        public void Preview(OverlayModule owner, int page, PreviewPart draw)
        {
            _previews[page] = new PreviewOf { Owner = owner, Draw = draw };
        }

        /// The page's PREVIEW sample, null with none (or its module disabled).
        public PreviewPart PreviewFor(int page)
        {
            PreviewOf p;
            return _previews.TryGetValue(page, out p) && !p.Dead ? p.Draw : null;
        }

        private readonly Dictionary<int, Setting> _asides = new Dictionary<int, Setting>();

        /// A page's aside: drawn after its rows, beside them when the page is wide enough (PAINT's
        /// PREVIEW), by its module. It gets the page's top, the rows' bottom, the column and the
        /// whole width, and returns the page's bottom. One a page.
        public void Aside(OverlayModule owner, int page, string id, PageAside aside)
        {
            if (_asides.ContainsKey(page)) { Logger.LogWarning("Settings: the aside '" + id + "' not registered (the page has one)."); return; }
            Setting s = new Setting(new SettingDef { Id = id, Kind = SettingKind.Part }, owner);
            s.Aside = aside;
            _asides[page] = s;
        }

        /// A module was disabled after throwing: its rows go with it.
        public void OwnerFailed(OverlayModule owner)
        {
            if (owner == null) return;
            for (int i = 0; i < _settings.Count; i++)
                if (ReferenceEquals(_settings[i].Owner, owner)) _settings[i].Dead = true;
            foreach (KeyValuePair<SettingGroup, BandParts> b in _bandParts)
                if (ReferenceEquals(b.Value.Owner, owner)) b.Value.Dead = true;
            foreach (KeyValuePair<int, Setting> a in _asides)
                if (ReferenceEquals(a.Value.Owner, owner)) a.Value.Dead = true;
            foreach (KeyValuePair<int, PreviewOf> p in _previews)
                if (ReferenceEquals(p.Value.Owner, owner)) p.Value.Dead = true;
        }

        /// The page has a row to draw now (a page with none is not offered).
        public bool HasRows(int page)
        {
            int[] rows = _catalog.Rows(page);
            for (int i = 0; i < rows.Length; i++)
            {
                Setting s = _settings[rows[i]];
                if (!s.Dead && (s.Gate == Data.Feature.None || OverlayFeatures.Shows(_ctx.Features, s.Gate))) return true;
            }
            return false;
        }

        /// The Settings page a row is on (SettingsPages), -1 for an id nobody declared.
        public int PageOf(string id) { return _catalog.PageOf(id); }

        /// Says that the declared setting `id` is the row for config entry `e` (T-0958): the search
        /// menu then lists the setting's row, not a second plain row for the entry. A config-entry
        /// tick or slider claims its entry itself; a row on a getter and setter claims the entries
        /// it reads, whenever they are bound.
        public void Claim(string id, ConfigEntryBase e)
        {
            if (e != null && !string.IsNullOrEmpty(id)) _claims[e] = id;
        }

        /// The declared setting that claimed `e`, or null.
        public Setting ClaimOf(ConfigEntryBase e)
        {
            string id;
            return e != null && _claims.TryGetValue(e, out id) ? Find(id) : null;
        }

        public Setting Find(string id)
        {
            int i = _catalog.IndexOf(id);
            return i < 0 ? null : _settings[i];
        }

        // --- drawing a page ------------------------------------------------------------

        private bool[] _shown = new bool[16];
        private float[] _groupH = new float[8];
        // each group's height (band and rows, no ground above) from its last draw; the split's input
        private readonly Dictionary<SettingGroup, float> _measured = new Dictionary<SettingGroup, float>();
        // each page's split, decided when the page opens (ColumnSplit.Decides): the split, its group
        // count, the frame the page opened and the frame it was last drawn
        private readonly Dictionary<int, int[]> _split = new Dictionary<int, int[]>();

        /// Draws `page` from `y` across `w`: each group's heading band, then its rows, in columns
        /// of at most MenuRows.ColW. When there is room for two and two or more groups show, the
        /// groups in Order fill the left column then the right, split where the taller column is
        /// shortest, a hairline between them (Data/ColumnSplit, T-0964: the one rule for every page).
        /// A group with no row to show has no band. Returns the y below the page.
        public float DrawPage(int page, float y, float w)
        {
            int[] rows = _catalog.Rows(page);
            if (_shown.Length < rows.Length) _shown = new bool[rows.Length];
            for (int i = 0; i < rows.Length; i++) _shown[i] = Shown(_settings[rows[i]]);

            float colW = Mathf.Min(w, MenuRows.ColW);
            int groups = GroupHeights(rows);
            if (!ColumnSplit.Fits(w, MenuRows.ColW, MenuRows.ColGap, groups))
                return DrawColumn(rows, 0, int.MaxValue, 0f, y, colW);
            // the split is decided when the page opens and then holds while the runner is on it
            // (author's rule, T-0964): a cap added, a list opened, a note shown move nothing
            int[] st;
            if (!_split.TryGetValue(page, out st)) _split[page] = st = new int[] { 0, 0, int.MinValue, int.MinValue };
            int frame = Time.frameCount;
            if (ColumnSplit.Opened(st[3], frame)) st[2] = frame;
            st[3] = frame;
            if (ColumnSplit.Decides(frame - st[2], st[1], groups))
            {
                st[0] = ColumnSplit.Left(_groupH, groups, 0, MenuRows.RowH, MenuRows.BandGap);
                st[1] = groups;
            }
            int k = st[0];
            float left = DrawColumn(rows, 0, k, 0f, y, colW);
            BlockFrame.ColumnEnd(left);
            float right = DrawColumn(rows, k, int.MaxValue, colW + MenuRows.ColGap, y, colW);
            float end = Mathf.Max(left, right);
            MenuRows.ColumnRule(colW, MenuRows.ColGap, y, end);   // every split frame has its hairline (T-0963)
            return end;
        }

        // The shown groups' heights into _groupH, in Order: the measured one, or before a group's
        // first draw its band and a row's height per row. Returns how many groups show.
        private int GroupHeights(int[] rows)
        {
            int n = 0;
            SettingGroup open = null;
            for (int i = 0; i < rows.Length; i++)
            {
                Setting s = _settings[rows[i]];
                if (!_shown[i] || s.Dead) continue;
                if (!ReferenceEquals(s.Def.Group, open))
                {
                    open = s.Def.Group;
                    if (n == _groupH.Length) Array.Resize(ref _groupH, n * 2);
                    float h;
                    _groupH[n++] = _measured.TryGetValue(open, out h) ? h : (open.Heading != null ? MenuRows.BandH : 0f);
                    if (_measured.ContainsKey(open)) continue;
                }
                if (!_measured.ContainsKey(open)) _groupH[n - 1] += MenuRows.RowH;
            }
            return n;
        }

        /// One column of `page` from `x` (a Views page's column, placed by its tab): every group in
        /// Order, whatever column it names. Returns the y below it.
        public float DrawPageAt(int page, float x, float y, float w)
        {
            int[] rows = _catalog.Rows(page);
            if (_shown.Length < rows.Length) _shown = new bool[rows.Length];
            // every row's condition is read before any row draws (as DrawPage does): a row that
            // hangs on a tick above it follows a click one event later, by the next repaint
            for (int i = 0; i < rows.Length; i++) _shown[i] = Shown(_settings[rows[i]]);
            return DrawColumn(rows, 0, int.MaxValue, x, y, w);
        }

        // A row is drawn now: alive, its feature on, its own condition true. A condition that
        // throws drops the row, as a draw that throws does.
        private bool Shown(Setting s)
        {
            if (s.Dead) return false;
            try { return Shows(s); }
            catch (Exception ex)
            {
                s.Dead = true;
                Logger.LogError("Settings: the row '" + s.Def.Id + "' failed and is not drawn again: " + ex);
                return false;
            }
        }

        // The shown rows of the shown groups from..to-1 (counted in Order), under their groups'
        // bands; each group's height is measured for the split.
        private float DrawColumn(int[] rows, int from, int to, float x, float y, float w)
        {
            SettingGroup open = null;
            bool first = true;
            int g = -1;
            float groupTop = y;
            for (int i = 0; i < rows.Length; i++)
            {
                Setting s = _settings[rows[i]];
                if (!_shown[i] || s.Dead) continue;
                if (!ReferenceEquals(s.Def.Group, open))
                {
                    if (open != null && g >= from && g < to) _measured[open] = y - groupTop;
                    open = s.Def.Group;
                    g++;
                    if (g >= to) break;
                    if (g < from) continue;
                    groupTop = y;
                    if (open.Heading != null)   // a page of one group may have no heading (DEATHS)
                    {
                        float gap = _catalog.BandGap(open.Page, first, MenuRows.BandGap);
                        y = DrawBand(open, x, y, w, gap);   // a band that throws keeps its plain band (DrawBand)
                        groupTop += gap;   // the ground above a band is the column's, not the group's
                        first = false;
                    }
                }
                else if (g < from) continue;
                try
                {
                    y = DrawRow(s, x, y, w);
                }
                catch (ExitGUIException) { throw; }   // IMGUI's own way out of a draw, not a fault
                catch (Exception ex)
                {
                    s.Dead = true;
                    Logger.LogError("Settings: the row '" + s.Def.Id + "' failed and is not drawn again: " + ex);
                }
            }
            if (open != null && g >= from && g < to) _measured[open] = y - groupTop;
            return y;
        }

        /// DrawPage, then the page's aside: `w` is the rows' column, `wide` the whole width the
        /// aside may take. Returns the y below both.
        public float DrawPageWithAside(int page, float y, float w, float wide)
        {
            float top = y;
            y = DrawPage(page, y, w);
            Setting a;
            if (!_asides.TryGetValue(page, out a) || a.Dead) return y;
            if (a.Owner != null && a.Owner.Feature != Data.Feature.None && !OverlayFeatures.Shows(_ctx.Features, a.Owner.Feature)) return y;
            try { return a.Aside(top, y, w, wide); }
            catch (ExitGUIException) { throw; }
            catch (Exception ex)
            {
                a.Dead = true;
                Logger.LogError("Settings: the aside '" + a.Def.Id + "' failed and is not drawn again: " + ex);
                return y;
            }
        }

        // A group's band: its heading, and its tick and note when it has them. A band part that
        // throws is dropped (the plain band stays).
        private float DrawBand(SettingGroup g, float x, float y, float w, float gap)
        {
            BandParts b;
            if (!_bandParts.TryGetValue(g, out b) || b.Dead) return MenuRows.Band(x, y, w, Head(g), gap);
            float at = y;
            try
            {
                float bandTop = y + gap;
                bool tick = b.On != null;
                if (tick)
                {
                    bool was = GUI.enabled;
                    GUI.enabled = was && (b.Locked == null || !b.Locked());
                    bool flip = MenuRows.BandTick(x, ref y, w, Head(g), b.On(), gap);
                    GUI.enabled = was;
                    if (flip) b.Flip();
                }
                else y = MenuRows.Band(x, y, w, Head(g), gap);
                GUIContent note = b.Note != null ? b.Note() : null;
                if (note != null)
                {
                    float right = w - MenuRows.BandPad - (tick ? MenuRows.TickSide + MenuRows.BandPad : 0f);
                    MenuRows.Text(new Rect(x, y - MenuRows.BandH, Mathf.Max(0f, right), MenuRows.BandH), note, MenuRows.BandSize, TextAnchor.MiddleRight, MenuRows.Grey, true);
                }
                if (b.Tip != null) UiKit.Hint(new Rect(x, bandTop, w, MenuRows.BandH), b.Tip);
                return y;
            }
            catch (ExitGUIException) { throw; }
            catch (Exception ex)
            {
                b.Dead = true;
                Logger.LogError("Settings: the band of '" + g.Id + "' failed; its tick and note are not drawn again: " + ex);
                return at + gap + MenuRows.BandH;
            }
        }

        private bool Shows(Setting s)
        {
            if (s.Gate != Data.Feature.None && !OverlayFeatures.Shows(_ctx.Features, s.Gate)) return false;
            return s.ShownIf == null || s.ShownIf();
        }

        private GUIContent Head(SettingGroup g)
        {
            GUIContent c;
            if (!_heads.TryGetValue(g, out c)) _heads[g] = c = new GUIContent(g.Heading);   // once a group
            return c;
        }

        private float DrawRow(Setting s, float x, float y, float w)
        {
            if (s.Def.Kind == SettingKind.Part) return s.Part(x, y, w);

            RowLook k = s.Look;
            bool off = s.OffIf != null && s.OffIf();
            float top = y;
            LitRow.Mark(_ctx.Lit, s.Def.Id, new Rect(x, y, w, k.H));   // a notice's row (T-0784)
            switch (s.Def.Kind)
            {
                case SettingKind.Tick:
                {
                    bool on = Value(s);
                    bool waiting = s.WaitingIf != null && s.WaitingIf();
                    GUIContent label = waiting && s.LabelNow != null ? s.LabelNow() : s.Label;
                    if (MenuRows.TickRow(x, ref y, w, k, label, on, off, waiting)) Set(s, !on);
                    break;
                }
                case SettingKind.Choice:
                {
                    int picked = s.GetInt();
                    int a = MenuRows.Choice(x, ref y, w, k, s.Label, s.Words, picked, off);
                    if (a >= 0 && (a != picked || s.ClickLit)) s.SetInt(a);
                    break;
                }
                case SettingKind.Slider:
                {
                    float set;
                    float now = s.FloatEntry != null ? s.FloatEntry.Value : s.GetFloat();
                    if (MenuRows.SliderRow(x, ref y, w, k, s.Label, now, s.Min, s.Reach, s.Max, s.Step, s.Decimals, s.Unit, off, out set))
                    {
                        if (s.FloatEntry == null) s.SetFloat(set);   // the module's setter writes and logs
                        else
                        {
                            s.FloatEntry.Value = set;
                            Logger.LogInfo("Settings: " + (s.Def.LogName ?? s.Def.Label) + " set to " + SliderNumber.Format(set, s.Decimals) + ".");
                        }
                    }
                    else if (s.LiveDrag && s.FloatEntry == null && MenuRows.DragValue(s.Label, s.Min, s.Reach, s.Step, out set)) s.SetFloat(set);   // the preview follows the drag (T-1001)
                    break;
                }
                case SettingKind.Stepper:
                {
                    int step = EditRows.Stepper(x, ref y, w, s.Label, s.ValueNow(), s.CanDown(), s.CanUp());
                    if (step != 0) s.OnStep(step);
                    break;
                }
                case SettingKind.Fraction:
                {
                    float now = s.GetFloat();
                    float to = EditRows.Slider(x, ref y, w, s.Label, now, s.ValueNow(), s.ShownMin, s.ShownMax);
                    if (Mathf.Abs(to - now) > 0.004f) s.SetFloat(to);
                    break;
                }
                case SettingKind.Action:
                    if (MenuRows.ActionRow(x, ref y, w, k, s.Label, s.ActionWord, !off && (s.Can == null || s.Can()))) s.Click();
                    break;
            }
            GUIContent tip = s.TipNow != null ? s.TipNow() : s.FixedTip;
            if (tip != null && tip.text.Length > 0)
            {
                float inset = s.TipInset >= 0f ? s.TipInset : k.Pad;
                UiKit.Hint(new Rect(x + inset, top, w - inset * 2f, k.H - s.TipLess), tip);
            }
            if (s.FixedNote != null) y = Note(x, y, w, s.FixedNote);
            if (s.NoteNow != null)
            {
                string text = s.NoteNow();
                if (!string.IsNullOrEmpty(text))
                {
                    if (!ReferenceEquals(s.NoteShown.text, text) && s.NoteShown.text != text) s.NoteShown.text = text;
                    y = Note(x, y, w, s.NoteShown);
                }
            }
            return y;
        }

        /// A grey line under a row, at the rows' edges (T-0882); returns the y below it.
        public static float Note(float x, float y, float w, GUIContent text)
        {
            return y + UiText.DrawDim(x + MenuRows.BandPad, y + 2f, w - MenuRows.BandPad * 2f, text) + 6f;
        }

        private static bool Value(Setting s) { return s.BoolEntry != null ? s.BoolEntry.Value : s.GetBool(); }

        // A tick by hand: written, logged, and its first-open question is answered by it.
        private void Set(Setting s, bool on)
        {
            if (s.BoolEntry != null)
            {
                s.BoolEntry.Value = on;
                if (!s.Quiet) Logger.LogInfo("Settings: " + (s.Def.LogName ?? s.Def.Label) + (on ? " on." : " off."));
            }
            else s.SetBool(on);
            if (s.AskedEntry != null && !s.AskedEntry.Value) s.AskedEntry.Value = true;
        }

        // --- by its id, as text (T-0958: the bridge's `setting`) ------------------------------
        // Read and written by the same paths a click takes (a tick's write and log line, a
        // choice's setter, a slider's number snapped to its step). Not on a draw path.

        /// How many settings are declared; SettingAt(i) for i below it (dead ones included).
        public int SettingCount { get { return _settings.Count; } }
        public Setting SettingAt(int i) { return _settings[i]; }
        public bool IsLive(Setting s) { return s != null && !s.Dead; }

        /// A live row that its page draws now: its feature on and its own Shown test true (the search
        /// menu offers only a row it can light, T-0958).
        public bool IsShown(Setting s)
        {
            if (!IsLive(s)) return false;
            // read outside a draw (the search menu, the bridge): a row whose test needs its page's
            // scope (Edit HUD's picked value) may throw there; it is not shown, and not dropped
            try { return Shows(s); }
            catch (Exception) { return false; }
        }

        /// True while the row is held (greyed by its Off test): a write waits until it is free.
        public bool IsHeld(Setting s) { return s != null && s.OffIf != null && s.OffIf(); }

        /// True for a kind that holds a value a restore can give back (tick, choice, slider, fraction).
        public bool HoldsValue(Setting s)
        {
            SettingKind k = s.Def.Kind;
            return k == SettingKind.Tick || k == SettingKind.Choice || k == SettingKind.Slider || k == SettingKind.Fraction;
        }

        /// The value as stored, not as shown (T-0958): a tick 1 or 0, a choice its index (-1 none),
        /// a slider or a fraction its float. SetRaw gives it back exactly.
        public float RawValue(Setting s)
        {
            switch (s.Def.Kind)
            {
                case SettingKind.Tick: return Value(s) ? 1f : 0f;
                case SettingKind.Choice: return s.GetInt();
                case SettingKind.Slider: return s.FloatEntry != null ? s.FloatEntry.Value : s.GetFloat();
                case SettingKind.Fraction: return s.GetFloat();
                default: return 0f;
            }
        }

        /// Writes a value RawValue read, through the same paths as SetText but with no parse or
        /// snap; null when done, else why not.
        public string SetRaw(Setting s, float raw)
        {
            if (s == null || s.Dead) return "not declared or dropped";
            if (!HoldsValue(s)) return "no value to restore";
            if (s.Def.Kind != SettingKind.Fraction && s.OffIf != null && s.OffIf()) return "the row is held now (greyed)";
            switch (s.Def.Kind)
            {
                case SettingKind.Tick:
                {
                    bool on = raw != 0f;
                    if (Value(s) != on) Set(s, on);
                    return null;
                }
                case SettingKind.Choice:
                {
                    int a = (int)raw;
                    if (a < 0 || a >= s.Words.Length) return "no word was picked before; nothing to give back";
                    if (a != s.GetInt() || s.ClickLit) s.SetInt(a);   // as SetText: a lit word's click counts
                    return null;
                }
                case SettingKind.Slider:
                    if (s.FloatEntry == null) s.SetFloat(raw);
                    else
                    {
                        s.FloatEntry.Value = raw;
                        Logger.LogInfo("Settings: " + (s.Def.LogName ?? s.Def.Label) + " set to " + SliderNumber.Format(raw, s.Decimals) + ".");
                    }
                    return null;
                default:
                    s.SetFloat(raw);
                    return null;
            }
        }

        /// The setting's value in words: on / off, the picked word, the number, a stepper's or a
        /// fraction's shown words; "-" for an action or a part (no value of its own).
        public string ValueText(Setting s)
        {
            // read outside its page (the bridge): a getter scoped to its page (Edit HUD's picked
            // value, a practice-file service) may throw there; the row is not dropped for it
            try { return ValueNow(s); }
            catch (Exception ex) { return "(cannot read now: " + ex.GetType().Name + ")"; }
        }

        private string ValueNow(Setting s)
        {
            switch (s.Def.Kind)
            {
                case SettingKind.Tick: return Value(s) ? "on" : "off";
                case SettingKind.Choice:
                {
                    int i = s.GetInt();
                    return i >= 0 && i < s.Words.Length ? s.Words[i].text : "(none)";
                }
                case SettingKind.Slider:
                    return SliderNumber.Format(s.FloatEntry != null ? s.FloatEntry.Value : s.GetFloat(), s.Decimals);
                case SettingKind.Stepper:
                case SettingKind.Fraction:
                {
                    GUIContent c = s.ValueNow != null ? s.ValueNow() : null;
                    if (c != null && c.text.Length > 0) return c.text;
                    // its page, which words the value, has not been drawn yet (the command line reads it from anywhere); each is a percentage
                    return s.Def.Kind == SettingKind.Fraction && s.GetFloat != null ? SliderNumber.Format(s.ShownMin + s.GetFloat() * (s.ShownMax - s.ShownMin), 0) + "%" : "";
                }
                default: return "-";
            }
        }

        /// What a row takes, for the listing: on|off, the words, the range, up|down, click.
        public string TakesText(Setting s)
        {
            switch (s.Def.Kind)
            {
                case SettingKind.Tick: return "on|off";
                case SettingKind.Choice:
                {
                    string[] w = new string[s.Words.Length];
                    for (int i = 0; i < w.Length; i++) w[i] = s.Words[i].text;
                    return string.Join("|", w);
                }
                case SettingKind.Slider: return SliderNumber.Format(s.Min, s.Decimals) + ".." + SliderNumber.Format(s.Max, s.Decimals);
                case SettingKind.Fraction: return SliderNumber.Format(s.ShownMin, 0) + ".." + SliderNumber.Format(s.ShownMax, 0);
                case SettingKind.Stepper: return "up|down";
                case SettingKind.Action: return "click";
                default: return "(drawn by its module)";
            }
        }

        /// Sets the setting from words (Data/SettingText); null when done, else why not.
        public string SetText(Setting s, string text)
        {
            if (s == null || s.Dead) return "not declared or dropped";
            switch (s.Def.Kind)
            {
                case SettingKind.Tick:
                {
                    bool on;
                    if (!BridgeSetup.TryParseSwitch(text, out on)) return "a tick takes on or off";
                    if (s.OffIf != null && s.OffIf()) return "the row is held now (greyed)";
                    if (Value(s) != on) Set(s, on);
                    return null;
                }
                case SettingKind.Choice:
                {
                    string[] w = new string[s.Words.Length];
                    for (int i = 0; i < w.Length; i++) w[i] = s.Words[i].text;
                    int a;
                    if (!SettingText.TryWord(text, w, out a)) return "a choice of " + string.Join(" | ", w);
                    if (s.OffIf != null && s.OffIf()) return "the row is held now (greyed)";
                    if (a != s.GetInt() || s.ClickLit) s.SetInt(a);
                    return null;
                }
                case SettingKind.Slider:
                {
                    float v;
                    if (!SliderNumber.TryParse(text, s.Min, s.Max, out v)) return "a number from " + TakesText(s);
                    if (s.OffIf != null && s.OffIf()) return "the row is held now (greyed)";
                    v = SliderNumber.Snap(v, s.Min, s.Max, s.Step);
                    if (s.FloatEntry == null) s.SetFloat(v);
                    else
                    {
                        s.FloatEntry.Value = v;
                        Logger.LogInfo("Settings: " + (s.Def.LogName ?? s.Def.Label) + " set to " + SliderNumber.Format(v, s.Decimals) + ".");
                    }
                    return null;
                }
                case SettingKind.Fraction:
                {
                    float v;
                    if (!SliderNumber.TryParse(text != null ? text.Trim().TrimEnd((char)37) : null, s.ShownMin, s.ShownMax, out v)) return "a number from " + TakesText(s);
                    s.SetFloat(SliderNumber.Fraction(v, s.ShownMin, s.ShownMax));
                    return null;
                }
                case SettingKind.Stepper:
                {
                    int step;
                    if (!SettingText.TryStep(text, out step)) return "a stepper takes up or down";
                    if (step > 0 ? !s.CanUp() : !s.CanDown()) return "at its end";
                    s.OnStep(step);
                    return null;
                }
                case SettingKind.Action:
                    if (!SettingText.IsClick(text)) return "an action takes click";
                    if (s.Can != null && !s.Can()) return "not now (greyed)";
                    s.Click();
                    return null;
                default: return "drawn by its module: no value to set here";
            }
        }

        // --- a first-open box ------------------------------------------------------------

        private sealed class AskState
        {
            public int[] Rows;
            public bool[] Needs, Shown, Rides, Current;
            public int Count, Mask;
            public readonly AskTicks Ticks = new AskTicks();
        }

        private readonly Dictionary<string, AskState> _asks = new Dictionary<string, AskState>();

        private AskState StateOf(string box)
        {
            AskState a;
            if (_asks.TryGetValue(box, out a)) return a;
            a = new AskState();
            a.Rows = _catalog.AskRows(box);
            a.Needs = new bool[a.Rows.Length];
            a.Shown = new bool[a.Rows.Length];
            a.Rides = new bool[a.Rows.Length];
            a.Current = new bool[a.Rows.Length];
            _asks[box] = a;
            return a;
        }

        // Which rows show now: asked each time, an answer or a tick by hand closes a question at once.
        private AskState Look(string box)
        {
            AskState a = StateOf(box);
            for (int k = 0; k < a.Rows.Length; k++) a.Needs[k] = Needs(_settings[a.Rows[k]]);
            a.Count = _catalog.AskShown(a.Rows, a.Needs, a.Shown);
            a.Mask = SettingCatalog.AskMask(a.Shown, a.Rows.Length);
            return a;
        }

        private bool Needs(Setting s)
        {
            if (s.Dead || s.Def.AskWith != null) return false;
            try
            {
                if (s.Gate != Data.Feature.None && !OverlayFeatures.Shows(_ctx.Features, s.Gate)) return false;
                if (s.AskedEntry != null) return !s.AskedEntry.Value;
                return s.AskNeeds != null && s.AskNeeds();
            }
            catch (Exception ex)
            {
                s.Dead = true;
                Logger.LogError("Settings: the question of '" + s.Def.Id + "' failed and is not asked again: " + ex);
                return false;
            }
        }

        /// How many rows `box` shows now; 0 = nothing to ask.
        public int AskCount(string box) { return Look(box).Count; }

        /// The shown rows as bits: the box is sized again when it changes.
        public int AskMask(string box) { return Look(box).Mask; }

        /// The box's rows (shown or not), for AskShown / AskLabel / AskValue by index.
        public int AskRows(string box) { return StateOf(box).Rows.Length; }

        public bool AskShown(string box, int k) { return StateOf(box).Shown[k]; }
        public GUIContent AskLabel(string box, int k) { return _settings[StateOf(box).Rows[k]].AskLabel; }
        public GUIContent AskNote(string box, int k) { return _settings[StateOf(box).Rows[k]].AskNote; }

        /// The tick row k carries until the box is answered (nothing is written before then).
        public bool AskValue(string box, int k) { return Ready(box).Ticks.Value(k); }

        public void AskToggle(string box, int k) { Ready(box).Ticks.Toggle(k); }

        // The ticks' first values, before any draw or answer (an Enter can come before the first
        // draw): Data/AskTicks - off for a question, its own value for a row beside one.
        private AskState Ready(string box)
        {
            AskState a = StateOf(box);
            if (a.Ticks.Ready) return a;
            for (int k = 0; k < a.Rows.Length; k++)
            {
                Setting s = _settings[a.Rows[k]];
                a.Rides[k] = s.Def.AskWith != null;
                a.Current[k] = a.Rides[k] && !s.Dead && Value(s);
            }
            a.Ticks.Start(a.Rides, a.Current);
            return a;
        }

        /// The runner's answer: each shown row's tick is written and its question closed. Returns
        /// the words for the box's log line (", runs on, problem reports off").
        public string AskAnswer(string box)
        {
            Ready(box);
            AskState a = Look(box);
            string said = "";
            for (int k = 0; k < a.Rows.Length; k++)
            {
                if (!a.Shown[k]) continue;
                Setting s = _settings[a.Rows[k]];
                bool v = a.Ticks.Value(k);
                try
                {
                    if (s.AskApply != null) s.AskApply(v);
                    else
                    {
                        if (Value(s) != v) { if (s.BoolEntry != null) s.BoolEntry.Value = v; else s.SetBool(v); }
                        if (s.AskedEntry != null) s.AskedEntry.Value = true;
                    }
                    said += ", " + s.AskLogName + (v ? " on" : " off");
                }
                catch (Exception ex)
                {
                    s.Dead = true;
                    Logger.LogError("Settings: the answer for '" + s.Def.Id + "' failed: " + ex);
                }
            }
            a.Ticks.Answered();
            return said;
        }
    }
}
