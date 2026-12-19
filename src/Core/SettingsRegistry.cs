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
        internal float Min, Reach, Max, Step;
        internal int Decimals;
        internal string Unit;
        // an action word
        internal GUIContent ActionWord;
        internal Func<bool> Can;
        internal Action Click;
        // a part
        internal PagePart Part;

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

    public sealed class SettingsRegistry
    {
        /// The config section of the answered flags the registry keeps itself (AskOnce).
        public const string AskedSection = "Asked";

        private readonly SettingCatalog _catalog = new SettingCatalog();
        private readonly List<Setting> _settings = new List<Setting>();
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

        /// A slider from `min` to `reach` with its number, typed up to `max`.
        public Setting Slider(OverlayModule owner, SettingGroup group, int order, string id, string label, ConfigEntry<float> entry,
                              float min, float reach, float max, float step, int decimals, string unit)
        {
            Setting s = Add(owner, group, order, id, SettingKind.Slider, label);
            s.FloatEntry = entry;
            s.Min = min; s.Reach = reach; s.Max = max; s.Step = step; s.Decimals = decimals; s.Unit = unit;
            return s;
        }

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

        /// A module was disabled after throwing: its rows go with it.
        public void OwnerFailed(OverlayModule owner)
        {
            if (owner == null) return;
            for (int i = 0; i < _settings.Count; i++)
                if (ReferenceEquals(_settings[i].Owner, owner)) _settings[i].Dead = true;
        }

        /// The Settings page a row is on (SettingsPages), -1 for an id nobody declared.
        public int PageOf(string id) { return _catalog.PageOf(id); }

        public Setting Find(string id)
        {
            int i = _catalog.IndexOf(id);
            return i < 0 ? null : _settings[i];
        }

        // --- drawing a page ------------------------------------------------------------

        private bool[] _shown = new bool[16];

        /// Draws `page` from `y` across `w`: each group's heading band, then its rows, in columns
        /// of at most MenuRows.ColW. Two columns side by side, a hairline between them, when there
        /// is room and each has a group to show, else one (Data/SettingCatalog.TwoColumns: the one rule for every page).
        /// A group with no row to show has no band. Returns the y below the page.
        public float DrawPage(int page, float y, float w)
        {
            int[] rows = _catalog.Rows(page);
            if (_shown.Length < rows.Length) _shown = new bool[rows.Length];
            for (int i = 0; i < rows.Length; i++) _shown[i] = Shown(_settings[rows[i]]);

            float colW = Mathf.Min(w, MenuRows.ColW);
            if (!_catalog.TwoColumns(rows, _shown, w, MenuRows.ColW, MenuRows.ColGap))
                return DrawColumn(rows, -1, 0f, y, colW);
            float left = DrawColumn(rows, SettingGroup.Left, 0f, y, colW);
            BlockFrame.ColumnEnd(left);
            float right = DrawColumn(rows, SettingGroup.Right, colW + MenuRows.ColGap, y, colW);
            float end = Mathf.Max(left, right);
            MenuRows.ColumnRule(colW, MenuRows.ColGap, y, end);   // every split frame has its hairline (T-0963)
            return end;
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

        // The shown rows of one column (-1: every group), under their groups' bands.
        private float DrawColumn(int[] rows, int column, float x, float y, float w)
        {
            SettingGroup open = null;
            bool first = true;
            for (int i = 0; i < rows.Length; i++)
            {
                Setting s = _settings[rows[i]];
                if (!_shown[i] || s.Dead) continue;
                if (column >= 0 && s.Def.Group.Column != column) continue;
                try
                {
                    if (!ReferenceEquals(s.Def.Group, open))
                    {
                        open = s.Def.Group;
                        y = MenuRows.Band(x, y, w, Head(open), first ? 0f : MenuRows.BandGap);
                        first = false;
                    }
                    y = DrawRow(s, x, y, w);
                }
                catch (ExitGUIException) { throw; }   // IMGUI's own way out of a draw, not a fault
                catch (Exception ex)
                {
                    s.Dead = true;
                    Logger.LogError("Settings: the row '" + s.Def.Id + "' failed and is not drawn again: " + ex);
                }
            }
            return y;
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
                    if (a >= 0 && a != picked) s.SetInt(a);
                    break;
                }
                case SettingKind.Slider:
                {
                    float set;
                    if (MenuRows.SliderRow(x, ref y, w, k, s.Label, s.FloatEntry.Value, s.Min, s.Reach, s.Max, s.Step, s.Decimals, s.Unit, off, out set))
                    {
                        s.FloatEntry.Value = set;
                        Logger.LogInfo("Settings: " + (s.Def.LogName ?? s.Def.Label) + " set to " + SliderNumber.Format(set, s.Decimals) + ".");
                    }
                    break;
                }
                case SettingKind.Action:
                    if (MenuRows.ActionRow(x, ref y, w, k, s.Label, s.ActionWord, !off && (s.Can == null || s.Can()))) s.Click();
                    break;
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
                Logger.LogInfo("Settings: " + (s.Def.LogName ?? s.Def.Label) + (on ? " on." : " off."));
            }
            else s.SetBool(on);
            if (s.AskedEntry != null && !s.AskedEntry.Value) s.AskedEntry.Value = true;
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
