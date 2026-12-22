using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Practice spots and segments - ONE list.
    //
    // A spot and a segment used to be separate features with separate
    // lists, files and editors, which was duplication for a single idea:
    // somewhere to stand, optionally with a start and an end attached.
    // Every entry here is a place you can teleport to; tick "Timed
    // segment" and it additionally becomes a run with triggers and splits.
    //
    // That also removed the old "anchor": the entry you last went to IS
    // where the next attempt starts from.
    //
    // Everything positional is captured from where the player is standing
    // via Here buttons, and zones are previewed in the world while
    // editing, because typing a radius and hoping is guesswork.
    //
    // Every edit is written to the entry's local file by itself (author,
    // 2026-10-10, T-0217: maks lost a rename, category moves and a timed
    // spot's end to a restart). An edit marks its entry unsaved and the
    // write waits until the edits pause (Data/EditDebounce: no write per
    // frame while a value is dragged); selecting another entry, Export /
    // Submit and quitting write at once. The file is replaced whole
    // (Data/SafeFile), so a crash mid-write cannot corrupt it. Nothing goes
    // to the website by itself: Submit sends the saved entry. No Save or
    // Reload button (author, 2026-10-10): the file always matches the
    // editor; the library is read once, at startup.
    // Selection never waits on a write: a guard that refused the click
    // while anything was unsaved read as a stuck list (runner maks,
    // v0.23.1: "clicking on the others and nothing is happening").
    // ------------------------------------------------------------------
    public sealed partial class PracticeModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Practice; } }

        private const float RowHeight = MenuRows.DenseH;   // the kit's list row, 36 px (T-0773)
        private const float DefaultRadius = 3f;
        private const string FullRunsGroup = "Full runs";
        private const float ListWidth = 318f;   // the mock's 430 px list
        // The practice mock's page (T-0712-practice, T-0884 / T-0898), in menu units from its 1920x1080 px: the
        // list column 430 wide, the rule at 470 from the page's left, the picked spot's pane at 512 and at most
        // 1124 wide, its two frames 84 apart; LOCAL / ONLINE at the body's top, the find line at 46 under it
        // (40 high) and the first band 14 below that.
        private static readonly float RuleX = MenuFrame.Units(470f), PaneX = MenuFrame.Units(512f), PaneMaxW = MenuFrame.Units(1124f),
            FrameGap = MenuFrame.Units(84f), RuleH = MenuFrame.Units(760f), FindTop = MenuFrame.Units(46f),
            FindH = MenuFrame.Units(40f), ListTop = MenuFrame.Units(46f + 40f + 14f);
        private static readonly RowLook FindRow = new RowLook(FindH, MenuRows.DenseLabelSize, MenuRows.ValueSize);

        public override string Id { get { return "practice"; } }
        public override float MenuBodyTop { get { return MenuFrame.BodyPlain; } }   // the mock's 200 px, as the list and pane start
        public override string DisplayName { get { return "Practice"; } }
        public override bool HasTab { get { return true; } }
        public override string TabTitle { get { return "Practice"; } }
        public override int TabOrder { get { return TabOrders.Practice; } }
        public override bool IsPracticeOnly { get { return true; } }

        private SegmentLibrary _library;
        private Segment _selected;
        private readonly List<Segment> _unsaved = new List<Segment>();
        // 1 s after the last edit, at most 5 s after the first (T-0217).
        private readonly EditDebounce _autosave = new EditDebounce(1f, 5f);
        private readonly HeldReport _heldReport = new HeldReport();
        // Failed writes in a row: the retry stops after MaxAutosaveRetries
        // (a locked file would warn every second) until the next edit.
        private int _autosaveFails;
        private const int MaxAutosaveRetries = 5;
        // A status is said, not kept: the pane's foot shows it for StatusSeconds (T-0933, a finished "Deleted." stayed).
        private string _statusText = "";
        private float _statusAt;
        private string _status
        {
            get { return _statusText; }
            set { _statusText = value ?? ""; _statusAt = Time.unscaledTime; }
        }
        private string _filter = "";

        // --- current entry (what a practice attempt starts from) ----------
        private Segment _current;
        public bool HasSpot { get { return _current != null && _current.HasSpawn; } }
        public string SpotLabel { get { return _current != null ? _current.Name : ""; } }
        public Segment CurrentSegment { get { return _current; } }

        /// The entry selected in the editor list (not necessarily current).
        public Segment SelectedSegment { get { return _selected; } }

        /// A file check - for a death, not per frame. A new-game run spot
        /// counts (T-0595): its Restart is a new attempt, like a save's.
        public bool CurrentHasStartState
        {
            get
            {
                if (!HasSpot) return false;
                if (RunPreset.IsRunSpot(_current.RunCategory, false, _current.IsNewGameStart)) return true;
                return _savestates != null && _savestates.HasStartState(_current);
            }
        }

        /// Raised when the player is placed at the current entry, so a run
        /// can arm without this module knowing the timer exists.
        public Action OnPlacedAtSpot;

        /// Why the next placement happens (Data/ArmCause); the run module takes it.
        public readonly ArmCause PlaceCause = new ArmCause();

        /// True during OnPlacedAtSpot when the placement ends a run spot's
        /// run start (its start state restored): run mode times it whatever
        /// practice mode says (Data/RunTiming).
        public bool PlacingRunStart { get; private set; }

        /// Raised when a start-state restore begins, before the world
        /// changes: a run in progress is void from here (author, v0.24.11:
        /// the clock ran on through a load restore until it finished).
        public Action OnRestartStarting;
        /// Raised before a Go to moves the player off to typed coordinates (T-0451): a timed
        /// attempt ends as unfinished, nothing is armed until the next Go or restart.
        public Action OnLeavingSpot;
        /// Raised before a teleport moves the player: noclip lets him go first (T-0451).
        public Action OnMoving;

        /// Raised before the runner's place is kept to put them back later: noclip lands them first,
        /// so the place is one they can stand at. The argument says why, for the log.
        public Action<string> OnKeepingPlace;
        /// A spot was deleted here (Runs clears it if it armed it).
        public Action<Segment> OnSpotDeleted;

        private float _tabW;
        private float _tabH;
        // The spot list scrolls by whole rows, its group's header sticking at the top (T-0775).
        private int _listFirst;
        private const int ListBarId = 0x5e79;
        // The editor, a community spot's page and the import list scroll by whole rows
        // with the flat bar (Core/BlockFrame, T-0775).
        private readonly BlockFrame _editFrame = new BlockFrame(), _editFrameB = new BlockFrame();
        private const int EditBarId = 0x5e7d, ImportBarId = 0x5e7e, EditBarBId = 0x5e8a;

        private GUIStyle _rowStyle;
        private GUIStyle _selectedRowStyle;
        private GUIStyle _dimStyle;
        private GUIStyle _headerStyle;

        // The list is grouped by category with collapsible headers.
        // Merging spots and segments flattened this by accident, and a
        // flat list stops being navigable the moment someone has more
        // than a screenful of spots.
        private struct Row
        {
            public bool IsHeader;
            public string Category;
            public Segment Entry;
        }

        private readonly List<Row> _rows = new List<Row>();
        private readonly List<GUIContent> _rowLabels = new List<GUIContent>();
        private readonly Dictionary<string, bool> _collapsed = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        private int _entryCount;
        private int _pageSpots;   // the spots this page lists before the Find filter (T-0884: NoMatch needs a filter that cut them all)

        // The list in display order. The library is sorted only when it
        // loads, so an entry whose category was edited to an existing one
        // ("Caves") made a second "Caves" header at the bottom that opened
        // and closed with the first (author, v0.24.7).
        private readonly List<Segment> _sorted = new List<Segment>();
        private static readonly Comparison<Segment> ByCategoryThenName = SegmentLibrary.Compare;

        // A name / category edit regroups the list once typing pauses, not
        // on every keystroke (the row would jump while being typed).
        private float _regroupAt = -1f;

        // Zone preview.
        private GameObject _previewHost;
        private ZonePreviewBehaviour _preview;
        // Zones: all / next only / off (runner request; was the "show
        // zones" tick before - its old key seeds the new one).
        private ZoneMode _zoneMode = ZoneMode.NextOnly;
        private BepInEx.Configuration.ConfigEntry<bool> _showPreviewCfg;
        private BepInEx.Configuration.ConfigEntry<string> _zoneModeCfg;
        private int[] _zoneSlots = new int[8];

        // While a run is in progress the run module takes over the
        // preview: the run's segment and which trigger fires next. "Next
        // only" (the default) draws just that one - the whole route drawn
        // at once is a field of overlapping spheres with no indication of
        // where to go; "all" draws the route (Data/ZoneDisplay).
        private Segment _runPreviewSegment;
        private int _runPreviewNext = -1;

        public SegmentLibrary Library { get { return _library; } }

        // Segment start states live in the Savestates module; this module
        // only decides when to restore one (every restart) and shows it in
        // the editor. The label is rebuilt on selection change or after a
        // capture/delete, never per frame.
        private SavestateModule _savestates;
        private RunUploadModule _upload;
        private AreaKeeper _areas;
        private Segment _startStateFor;
        private string _startStateForId;
        private readonly GUIContent _startStateLabel = new GUIContent("");
        private readonly GUIContent _startStatusLabel = new GUIContent("");
        private static readonly GUIContent QuickLoadHint =
            new GUIContent("Quick load: in place, fastest. Full load is the game's full reset (a scene load) for states Quick load misses.");
        private RunModeModule _runMode;
        private static readonly GUIContent FullLoadHint =
            new GUIContent("Full load: the game's full reset with a scene load, slower. Quick load is in place and fastest.");
        // Keep loaded (T-0212): which restarts may skip the start state.
        private readonly KeepLoaded _keep = new KeepLoaded();
        private static readonly GUIContent KeepLoadedHint =
            new GUIContent("Keep loaded: the start state loads once; restarts then teleport and put back the player and the endgame's " +
                           "elevators and doors. It loads again when the world changes (a scene loads, a death, another load).");

        // --- the runner's own spot on the website (On the site) ---
        private Segment _shareFor;
        private string _shareForId;
        private readonly GUIContent _shareStatus = new GUIContent("");
        private string _shareQueued;    // the line said when runs were queued ("Sending N runs.", "N runs wait: ..."): goes once none wait and the row's tick is on
        private int _sitePending;       // files of the shown spot still waiting to go up (RefreshSiteStatus)
        private CommunityModule _community;


        // Only to count what a start-state change would retire.
        private AttemptStore _attempts;

        // ------------------------------------------------------------------
        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            DeclareEditRows(ctx.Settings);   // the Practice EDIT frame's rows (T-0957)
            _eventItems = ctx.Inventory;

            _library = new SegmentLibrary(new Core.BepLog(ctx.Log), ctx.ConfigDirectory);
            Reload();

            _savestates = Host.Find<SavestateModule>();
            if (_savestates != null) _savestates.OnRestoreSettled += OnRestoreSettled;
            _community = Host.Find<CommunityModule>();
            _upload = Host.Find<RunUploadModule>();
            _runMode = Host.Find<RunModeModule>();
            _runs = Host.Find<PracticeRunModule>();   // the start strip (T-0256)
            _areas = new AreaKeeper(ctx.Log);
            _attempts = new AttemptStore(new Core.BepLog(ctx.Log), ctx.ConfigDirectory);
            _showPreviewCfg = ctx.Config.Bind("Practice", "ShowZones", true,
                "Old setting, read once: false turns ZoneDisplay to Off. ZoneDisplay is the one used.");
            _zoneModeCfg = ctx.Config.Bind("Practice", "ZoneDisplay", "",
                "Which zones are drawn: All (the whole route, during runs too), NextOnly (during a run only the trigger that fires next) " +
                "or Off. Checkpoints ticked 'hide' in the editor are never drawn during a run.");
            ZoneMode? savedMode = ZoneDisplay.Parse(_zoneModeCfg.Value);
            if (savedMode.HasValue) _zoneMode = savedMode.Value;
            else
            {
                _zoneMode = _showPreviewCfg.Value ? ZoneMode.NextOnly : ZoneMode.Off;
                _zoneModeCfg.Value = _zoneMode.ToString();
            }

            _previewHost = new GameObject("ForestOverlay_ZonePreview");
            _previewHost.hideFlags = HideFlags.HideAndDontSave;
            UnityEngine.Object.DontDestroyOnLoad(_previewHost);
            _preview = _previewHost.AddComponent<ZonePreviewBehaviour>();
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            map.Add("practice.saveSpot", KeyCode.F6, "Save spot here", QuickSaveSpot);
            // Held past the threshold into the attempt (T-0516).
            map.AddHeld("practice.goToSpot", KeyCode.F7, "Restart the selected spot (restores its start state)", RestartTarget, AttemptMs, false);
            map.Add("tab.practice", KeyCode.None, "Open Practice tab", OpenMyTab);
        }

        /// "restart (R)": the runner's Restart key, not the default (T-0262).
        /// Built on a refusal only, never per frame.
        private string RestartWhat()
        {
            HotkeyMap.Binding b = Host.Hotkeys.Find("practice.goToSpot");
            string name = b != null ? b.Name : "";
            return KeyText.With("restart", name.Length == 0 ? null : name);
        }

        private void Reload()
        {
            // Reload rebuilds every Segment object, so a remembered
            // reference becomes an orphan: it is no longer in the
            // library and still holds the OLD spawn and zones. That is
            // how Restart could teleport you to a start position you had
            // already moved. Re-resolve it by id instead.
            string currentId = _current != null ? _current.Id : null;

            // An edit still waiting for its autosave is written, not dropped.
            FlushAutosave();
            _library.Reload();
            _selected = null;
            _unsaved.Clear();
            _heldReport.Clear();
            _autosave.Clear();

            _current = currentId != null ? _library.ById(currentId) : null;

            RebuildVisible();
        }

        private bool _stateHashesChecked;

        /// Once, on the first frame (the savestate module is ready by then):
        /// the runner's own spots that name their start state the old way
        /// (eight hex digits, FNV-1a) are named by SHA-256 instead (author,
        /// 2026-10-21, T-0414 D4: re-hash existing spots). Only when the file
        /// here is the state the old hash names; the route fingerprint
        /// changes with it, as for a new start state. Community and website
        /// spots are the site's and stay as they come.
        private void RehashStartStates()
        {
            if (_savestates == null) return;
            List<string> files = new List<string>();
            for (int i = 0; i < _library.All.Count; i++)
            {
                Segment s = _library.All[i];
                if (SegmentLibrary.IsCommunity(s) || !Segment.IsLegacyStateHash(s.StartState)) continue;
                try
                {
                    string text = _savestates.ReadStartStateText(s);
                    if (text == null) continue;
                    string perr;
                    SavestateFile f = SavestateFile.Parse(text, out perr);
                    if (f == null || Segment.HashText(f.HashedText) != s.StartState) continue;   // not the state it names: the restore says so
                    string oldRoute = s.RouteFingerprint();
                    s.StartState = f.StateHash();
                    Ctx.Log.LogInfo("Practice: start state of '" + s.Id + "' named by SHA-256 now (" + s.StartState.Substring(0, 12) +
                                    "...) - route " + oldRoute + " -> " + s.RouteFingerprint() + ".");
                    string file = string.IsNullOrEmpty(s.SourceFile) ? SegmentLibrary.UserFileName : s.SourceFile;
                    if (!files.Contains(file)) files.Add(file);
                }
                catch (Exception ex) { Ctx.Log.LogWarning("Practice: start state of '" + s.Id + "' not re-hashed: " + ex.Message); }
            }
            for (int i = 0; i < files.Count; i++)
                if (!WriteFile(files[i])) Ctx.Log.LogWarning("Practice: " + files[i] + " not saved after re-hashing start states.");
        }

        public override void Tick()
        {
            if (!_stateHashesChecked) { _stateHashesChecked = true; RehashStartStates(); }
            // What the hands rest in, so a reset can cut an action back to it.
            AnimReset.Track();
            StaggerReset.Tick();
            UpdatePreview();
            TickEdit();
            TickOnline();

            if (_regroupAt > 0f && Time.realtimeSinceStartup >= _regroupAt)
            {
                _regroupAt = -1f;
                RebuildVisible();
            }

            if (_autosave.Due(Time.realtimeSinceStartup)) Autosave();
            TickTimes();
        }

        public override void Shutdown()
        {
            // Quitting within a second of an edit still keeps it.
            FlushAutosave();
            if (_previewHost != null) UnityEngine.Object.Destroy(_previewHost);
        }

        // ------------------------------------------------------------------
        private void RebuildVisible()
        {
            _rows.Clear();
            _entryCount = 0;
            _pageSpots = 0;

            bool online = _page == SpotPage.Online;

            // Sorted here by category then name, so a single pass emits a
            // header whenever the category changes.
            _sorted.Clear();
            _sorted.AddRange(_library.All);
            _sorted.Sort(ByCategoryThenName);

            string current = null;
            bool collapsed = false;

            // a category's full runs are one group on top (T-0762), then the groups in order
            for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < _sorted.Count; i++)
            {
                Segment e = _sorted[i];

                if (SegmentLibrary.IsCommunity(e) != online) continue;   // LOCAL and ONLINE are two lists
                bool full = !online && !string.IsNullOrEmpty(e.RunCategory) && IsRunSpot(e);
                if (full != (pass == 0)) continue;
                string group = full ? FullRunsGroup : e.Category;
                _pageSpots++;
                // the typed letters in order, in the name or the group (Data/SpotFind)
                if (!SpotFind.Matches(_filter, e.Name, e.Category)) continue;

                if (current == null || !SegmentLibrary.SameCategory(group, current))
                {
                    current = SegmentLibrary.CategoryKey(group);
                    collapsed = IsCollapsed(current);

                    Row header;
                    header.IsHeader = true;
                    header.Category = current;
                    header.Entry = null;
                    _rows.Add(header);
                }

                _entryCount++;
                if (collapsed) continue;

                Row row;
                row.IsHeader = false;
                row.Category = current;
                row.Entry = e;
                _rows.Add(row);
            }

            // the bottom line's typed-name answer, once per filter / list change (no per-event allocation)
            _findMakes = false;
            if (!online && (_filter ?? "").Trim().Length > 0)
            {
                _allNames.Clear();
                for (int i = 0; i < _library.All.Count; i++) _allNames.Add(_library.All[i].Name);
                _findMakes = SpotFind.EnterCreates(_filter, _entryCount, _allNames);
            }

            RebuildLabels();
        }
        private bool _findMakes;
        private readonly List<string> _allNames = new List<string>();

        private void RebuildLabels()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                string text;

                if (_rows[i].IsHeader)
                {
                    // a band's capitals; folded, its count after the name (T-0773)
                    bool folded = IsCollapsed(_rows[i].Category);
                    text = _rows[i].Category.ToUpperInvariant() + (folded ? "   " + CountIn(_rows[i].Category) : "");
                }
                else
                {
                    // a timed spot says TIMED at the row's right (drawn there); plain ones are somewhere to go
                    text = _rows[i].Entry.Name + (_unsaved.Contains(_rows[i].Entry) ? "  (unsaved)" : "");
                }

                if (i < _rowLabels.Count) _rowLabels[i].text = text;
                else _rowLabels.Add(new GUIContent(text));
            }
        }

        private int CountIn(string category)
        {
            IList<Segment> all = _library.All;
            int n = 0;

            for (int i = 0; i < all.Count; i++)
                if (SegmentLibrary.SameCategory(all[i].Category, category)) n++;

            return n;
        }

        private bool IsCollapsed(string category)
        {
            bool v;
            return _collapsed.TryGetValue(category, out v) && v;
        }

        private void ToggleCategory(string category)
        {
            _collapsed[category] = !IsCollapsed(category);
            RebuildVisible();
        }

        /// A run is going on `s`: draw its zones per the Zones setting,
        /// overriding the editing preview. `next` is the trigger that fires
        /// next (a checkpoint index, or Checkpoints.Count for the end).
        public void SetRunPreview(Segment s, int next)
        {
            _runPreviewSegment = s;
            _runPreviewNext = next < 0 ? 0 : next;
        }

        public void ClearRunPreview()
        {
            _runPreviewSegment = null;
            _runPreviewNext = -1;
        }

        private void UpdatePreview()
        {
            if (_preview == null) return;

            // The run's segment while one is going, else the selection.
            bool running = _runPreviewSegment != null;
            Segment s = running ? _runPreviewSegment : _selected;

            // The zone editor shows the whole segment it edits, hidden
            // checkpoints too, whatever the Zones setting or the tab says.
            if (_zoneEditor == null) _zoneEditor = Host.Find<ZoneEditorModule>();
            Segment edited = _zoneEditor != null ? _zoneEditor.EditedSegment : null;
            bool editing = edited != null;
            if (editing) { s = edited; running = false; }
            if ((_zoneMode == ZoneMode.Off && !editing) || s == null || !s.IsTimed)
            {
                _preview.Show = false;
                _preview.Count = 0;
                return;
            }

            int cps = s.Checkpoints.Count;
            int needed = 2 + cps;
            if (_zoneSlots.Length < needed) _zoneSlots = new int[needed + 8];
            if (_preview.Zones == null || _preview.Zones.Length < needed)
                _preview.Zones = new PreviewZone[needed + 8];

            // Hidden checkpoints show only where they are edited.
            int slots = ZoneDisplay.Pick(editing ? ZoneMode.All : _zoneMode, cps, running ? _runPreviewNext : -1, s.CheckpointHidden, TabShowing || editing, _zoneSlots);

            int n = 0;
            for (int k = 0; k < slots; k++)
            {
                int slot = _zoneSlots[k];
                int kind = ZoneDisplay.KindOf(slot, cps);
                if (slot == ZoneDisplay.StartSlot) n = AddZone(s.Start, kind, n);
                else if (slot < cps) n = AddZone(s.Checkpoints[slot], kind, n);
                else n = AddZone(s.End, kind, n);
            }

            _preview.Count = n;
            _preview.Show = n > 0;
        }

        private int AddZone(Trigger t, int kind, int n)
        {
            if (t.Kind != TriggerKind.Zone) return n;

            PreviewZone z;
            z.Center = t.Position;
            z.Radius = t.Radius;
            z.Extents = t.Extents;
            z.IsBox = t.Shape == ZoneShape.Box;
            z.Yaw = t.Yaw;
            z.Points = t.Shape == ZoneShape.Polygon ? t.Points : null;
            z.Kind = kind;

            _preview.Zones[n] = z;
            return n + 1;
        }

        // ------------------------------------------------------------------
        // Teleporting
        // ------------------------------------------------------------------
        /// A restart. With a start state the world is restored first (in
        /// place, or with a load per the segment), then the teleport runs as
        /// before - it sets the view angles and the cave state, and fires
        /// OnPlacedAtSpot for the run module once the world is final.
        private void Restart(Segment s) { Restart(s, null, RestartFrom.Editor); }

        /// Who asked for a restart: a runner's (the editor's buttons, the
        /// start strip, F7 / the Runs tab / the bridge) turns practice mode
        /// on for a timed segment (T-0256); a death's or the auto-restart's
        /// never does. Its messages go where the click was.
        private enum RestartFrom { Auto, Editor, Strip, Key }

        /// `cause` null = a plain restart (F7 / the buttons); the auto-restart names itself.
        private void Restart(Segment s, string cause, RestartFrom from)
        {
            if (s == null || !s.HasSpawn) { _status = NoSpawn; return; }
            // A run spot's Restart starts (or resets) a run - the one Restart
            // run mode allows.
            // A category over a capture is a plain practice spot (author,
            // 2026-12-02): only the game's own save, or a new game
            // (T-0595), starts a run.
            bool runStart = _runMode != null && _savestates != null && IsRunSpot(s);
            if (!runStart && Ctx.Run.Refuse("restart", RestartWhat())) { _status = _refusedByRun = Ctx.Run.RefusedText("Restart"); return; }

            // The pause menu and the inventory stop game time, and a restore
            // runs over game time: F7 in the ESC menu sat half-loaded until
            // the menu closed (runner Tom). Closed first - before the busy
            // check, so a restore already waiting on the menu goes on too.
            // F7 or the Practice tab's RESTART with the overlay open goes to the game, as the zone
            // editor does: the runner sees the load, not the menu (T-0986, author QA 2026-12-19 #13).
            // Not when the restart is about to be refused (a load or savestate action still running, a run
            // spot with no run start): that refusal is said under the button, so the window stays.
            bool refused = runStart
                ? Ctx.RunStart == null || Ctx.RunStart.Busy || _savestates.Busy
                : _savestates != null && _savestates.Busy && _savestates.HasStartState(s);
            if ((from == RestartFrom.Key || from == RestartFrom.Strip) && !refused && Host != null && Host.AnyPanelOpen())
            {
                Host.CloseAllToGame();
                Ctx.Log.LogInfo("Restart '" + s.Id + "': the overlay closed to the game.");
            }
            string menu = MenuClose.IfOpen();
            if (menu.Length > 0) Ctx.Log.LogInfo("Restart '" + s.Id + "': " + menu + ".");

            if (runStart) { StartRun(s, cause, from); return; }

            if (_savestates != null && _savestates.HasStartState(s))
            {
                if (_savestates.Busy) { _status = StillLoading; return; }
                if (s.KeepLoaded && RestartKept(s, false, cause)) return;

                _current = s;
                PlaceCause.Set(cause ?? "start-state restore");
                if (OnRestartStarting != null) OnRestartStarting();
                RestartStatus(s, from, "");   // the load itself is on screen (T-1068)
                Ctx.Log.LogInfo("Restart '" + s.Id + "': restoring its start state " + (s.StartRestoreWithLoad ? "with a load." : "in place."));
                if (s.KeepLoaded) _keep.Restoring(s.Id);
                else _keep.Drop("another spot was restored");
                _savestates.RestoreStartState(s, delegate(string error)
                {
                    // Keep loaded: the player as the restore left it, before
                    // the teleport (T-0212).
                    if (s.KeepLoaded && error == null)
                    {
                        string took = _savestates.TakePlayer();
                        if (took.Length > 0) { _keep.Drop(took); Ctx.Log.LogWarning("Restart '" + s.Id + "': keep loaded off for now - " + took + "."); }
                    }
                    else if (error != null) _keep.Drop("the last restore failed");
                    // A restored state has set the cave state from its file;
                    // the terrain guess below can be wrong at a cave mouth.
                    PlaceAt(s, error != null);
                    if (error == null) return;

                    // After the teleport, which writes its own status. Shown
                    // beside the buttons, and on screen when the window is
                    // closed (F7, a death): the log alone went unseen.
                    Ctx.Log.LogWarning("Start state of '" + s.Id + "' not restored: " + error);
                    string msg = "Start not restored, teleported only: " + error + ".";
                    _status = "";   // said once, under the button clicked
                    RestartStatus(s, from, msg);
                    if (!Host.AnyPanelOpen()) Ctx.Notice.Show(NoticeKind.NotDone, "START STATE NOT RESTORED", "teleported only, " + NoticeRules.Grey(error));
                });
                return;
            }

            if (_savestates != null) Ctx.Log.LogInfo("Restart '" + s.Id + "': no start state - teleport only.");
            PlaceCause.Set(cause ?? "F7 restart");
            PlaceAt(s, true);
        }

        /// A run spot's Restart (T-0469): its start state through the game's
        /// own load (Core/IRunStart), not the savestate restore - no
        /// fix-ups, no teleport after: the save puts the player where it
        /// has them, as vanilla does. Run mode starts the attempt once in game.
        /// Its start state is the game's own save (Restart routes here only
        /// then: RunPreset.IsRunSpot).
        private void StartRun(Segment s, string cause, RestartFrom from)
        {
            if (Ctx.RunStart == null)
            {
                Ctx.Log.LogWarning("Run start error: no run start (its set-up failed at load; see the lines then).");
                _status = "Run not started: restart the game.";
                return;
            }
            if (Ctx.RunStart.Busy || _savestates.Busy) { _status = StillLoading; return; }
            // A new game at the spot's difficulty and plane spawn (T-0595):
            // no file - the start is the game's own New Game.
            if (s.IsNewGameStart)
            {
                BeginRun(s, cause, from, RunPreset.NewGame(s.Name, s.NewGameDifficulty, s.NewGameSpawn));
                return;
            }
            string text = null, perr = null;
            try { text = _savestates.ReadStartStateText(s); }
            catch (Exception ex) { perr = ex.Message; }
            SavestateFile f = text != null ? SavestateFile.Parse(text, out perr) : null;
            if (f == null)
            {
                string msg = "Start state unreadable - " + (perr ?? "no file") + ". No run started.";
                Ctx.Log.LogWarning("Restart '" + s.Id + "': " + msg);
                RestartStatus(s, from, msg);
                if (!Host.AnyPanelOpen()) Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, NoticeRules.Grey("start state unreadable, " + (perr ?? "no file")));
                return;
            }
            // The file changed under the cached check (a hand copy): never
            // a capture as a run's start.
            if (!f.IsPreset)
            {
                string msg = "Run not started - this spot has no game save.";
                Ctx.Log.LogWarning("Restart '" + s.Id + "': " + msg);
                RestartStatus(s, from, msg);
                if (!Host.AnyPanelOpen()) Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, "this spot has no game save");
                return;
            }
            RunPreset preset = RunPreset.From(f);
            text = null;
            BeginRun(s, cause, from, preset);
        }

        /// A spot's run start can begin (its start is read): through Core/IRunStart.
        private void BeginRun(Segment s, string cause, RestartFrom from, RunPreset preset)
        {
            _labHold++;
            // With the practice pack loaded no official run starts (author,
            // 2026-12-08, T-0474): the spot's save loads the same way and a
            // timed spot is timed as practice, like any other spot.
            bool official = _runMode.OfficialRunsAllowed;
            _current = s;
            PlaceCause.Set(cause ?? "run start");
            if (OnRestartStarting != null) OnRestartStarting();
            _runMode.SpotRunStarting(s);
            _keep.Drop("a run started");
            RestartStatus(s, from, "");   // the load itself is on screen (T-1068)
            Ctx.Log.LogInfo("Restart '" + s.Id + "': a " + s.RunCategory + " run - " +
                            (preset.IsNewGame ? "the game's own new game (" + preset.Describe() + ")."
                                              : "its start state (" + (preset.IsPreset ? "a preset save" : "a capture") + ") through the game's own load."));
            Ctx.RunStart.Start(preset, delegate(string error)
            {
                PlacingRunStart = error == null;
                try
                {
                    if (error == null) PlacedByLoad(s);
                    else if (s.HasSpawn) PlaceAt(s, true);
                }
                finally { PlacingRunStart = false; }
                _runMode.SpotRunReady(s, preset, error);
                if (error == null) return;
                string msg = "Run not started: " + error + ".";
                _status = "";
                RestartStatus(s, from, msg);
                if (!Host.AnyPanelOpen()) NotStartedNotice(error);
            });
        }

        /// RUN NOT STARTED and its cause, with a key to the fix where one
        /// goes there (as run mode's NotStarted, T-0815 checker).
        private void NotStartedNotice(string cause)
        {
            NoticeRules.Go go;
            string why = NoticeRules.RunNotStartedWhy(cause, out go);
            if (go == NoticeRules.Go.Updates)
                Ctx.Notice.ShowGo(NoticeKind.NotDone, NoticeRules.RunNotStarted, why, UpdateModule.TabId, "Updates");
            else if (go == NoticeRules.Go.Runs)
                // the fix (a category, spawn or difficulty pick) lives on the Runs tab, which the practice
                // file has not (T-0762): say what a runner can do here instead
                Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, NoticeRules.PracticeStartUnusable);
            else Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, why);
        }

        /// A run start's load placed the player (its save's own place and
        /// facing): the spot is current and the run arms, with no move.
        private void PlacedByLoad(Segment s)
        {
            _current = s;
            _selectedIdAtPlace = _selected != null ? _selected.Id : null;
            _status = "-> " + s.Name + " (where its save puts you)";
            if (OnPlacedAtSpot != null) OnPlacedAtSpot();
        }

        /// What a restart says, under the control that started it: the
        /// start strip's own line, else the editor's Start state line (as
        /// before - F7 and the Runs tab's Restart wrote there too).
        /// A restore's error arrives later: the strip only says it while it
        /// still shows that spot.
        private void RestartStatus(Segment s, RestartFrom from, string text)
        {
            if (from == RestartFrom.Strip && ReferenceEquals(_selected, s)) _stripStatus.text = text ?? "";
            else StartStatus(text);
        }

        /// Keep loaded (T-0212): a restart without the restore while the
        /// world is still the one it made. False = restore as usual (the
        /// reason is logged).
        private bool RestartKept(Segment s, bool runStart, string cause)
        {
            string why = _keep.Check(s.Id, s.KeepLoaded, runStart, SceneCache.SceneEvents, SavestateBridge.Restores);
            string note = "";
            if (why == null) why = _savestates.RestartKept(s, out note);
            if (why != null)
            {
                Ctx.Log.LogInfo("Restart '" + s.Id + "': keep loaded - loading the start state: " + why + ".");
                return false;
            }

            _current = s;
            PlaceCause.Set(cause ?? "keep loaded restart");
            if (OnRestartStarting != null) OnRestartStarting();
            // The cave state is the restore's still (no scene since).
            PlaceAt(s, false);
            Ctx.Log.LogInfo("Restart '" + s.Id + "': kept loaded - no restore, " + note + ".");
            StartStatus("");   // the restart is on screen (T-1068)
            return true;
        }

        private void OnRestoreSettled(bool matches)
        {
            Segment s = _current;
            if (s == null || !s.KeepLoaded) return;
            _keep.Settled(s.Id, matches, SceneCache.SceneEvents, SavestateBridge.Restores);
            if (_keep.Segment == s.Id) Ctx.Log.LogInfo("Restart '" + s.Id + "': kept loaded - the next restarts skip the start state while no scene loads.");
            else if (!matches) Ctx.Log.LogInfo("Restart '" + s.Id + "': keep loaded off for now - the areas after the restore are not the start state's.");
        }

        /// A death: the next restart restores (author: a death reloads).
        public void DropKeptLoaded(string why) { _keep.Drop(why); }

        /// Go: a teleport and nothing else, start state or not (author,
        /// v0.22.0: one button, one job - restoring is Restart / F7).
        private void Teleport(Segment s)
        {
            if (Ctx.Run.Refuse("go", "Go (teleport)")) { _status = _refusedByRun = Ctx.Run.RefusedText("Go"); return; }
            if (s == null || !s.HasSpawn) { _status = NoSpawn; return; }
            PlaceCause.Set("Go");
            PlaceAt(s, true);
        }

        /// Go to may act now: in play, with no load or restore under way.
        public bool CanGoTo { get { return InPlay && !(_savestates != null && _savestates.Busy) && !(Ctx.RunStart != null && Ctx.RunStart.Busy); } }

        /// A capture or a game save is reading the player where he is.
        public bool Capturing { get { return InPlay && _savestates != null && _savestates.Capturing; } }

        /// Go to (Views > WORLD, T-0451): the overlay closes with the player at `to`, facing as
        /// before. The current spot stays, so the restart key goes back to it.
        public void GoTo(Vector3 to)
        {
            if (!CanGoTo || Ctx.Run.Refuse("go", "Go to")) return;
            Host.CloseAllToGame();
            // Before the move, so no attempt records it and the replay camera has let the player go.
            LeaveSpot("the player went to typed coordinates");
            string cave, fall;
            if (!MovePlayer(to, Ctx.Player.Transform.eulerAngles.y, Ctx.Bridge.GetLookPitch(), "", true, out cave, out fall)) return;
            Ctx.Practice.Mark("teleport: typed coordinates");
            Ctx.Log.LogInfo("Teleport to " + CoordsText(to) + " (Go to): " + cave + (cave.Length > 0 && fall.Length > 0 ? ", " : "") + fall + ".");
        }

        /// The player leaves the spot by a tool (Go to, noclip): a timed attempt ends as unfinished
        /// and nothing is armed until the next Go or restart.
        public void LeaveSpot(string why)
        {
            _labHold++;
            if (OnLeavingSpot != null) OnLeavingSpot();
            _keep.Drop(why);
        }

        /// Noclip's landing (Game/Noclip.Land found the place): the teleport's own move, so the
        /// fall, the endgame's area and a ride are settled as after a Go to. False = no player.
        public bool LandAt(Vector3 to, float yaw, float pitch, out string did)
        {
            string cave, fall;
            bool ok = MovePlayer(to, yaw, pitch, Ctx.Bridge.CurrentCaveId(), true, out cave, out fall, true);
            did = cave + (cave.Length > 0 && fall.Length > 0 ? ", " : "") + fall;
            return ok;
        }

        private void PlaceAt(Segment s, bool syncCave)
        {
            string cave, fall;
            if (!MovePlayer(s.SpawnPosition, s.SpawnYaw, s.SpawnPitch, s.Cave, syncCave, out cave, out fall)) { _status = NoGame; return; }
            Ctx.Practice.Mark("teleport: " + s.Name);

            _current = s;
            _selectedIdAtPlace = _selected != null ? _selected.Id : null;
            _status = "-> " + s.Name + (cave.Length > 0 ? " (" + cave + ")" : "");

            // Logged too: the status line is easy to miss, and the log is
            // what a runner sends when a cave teleport misbehaves.
            if (cave.Length > 0 || fall.Length > 0)
                Ctx.Log.LogInfo("Teleport to '" + s.Name + "': " + cave +
                                (cave.Length > 0 && fall.Length > 0 ? ", " : "") + fall + ".");

            if (OnPlacedAtSpot != null) OnPlacedAtSpot();
        }

        /// The one move behind Go, a restart and Go to (gotcha 34): the cave, area, rope and ride
        /// states before it, the fall, menus and action after it. `caveId` = the cave at `to`
        /// ("" = not known). `cave` and `fall` say what was done; false = no player.
        private bool MovePlayer(Vector3 to, float yaw, float pitch, string caveId, bool syncCave, out string cave, out string fall, bool onlyMove = false)
        {
            fall = "";
            _labHold++;
            if (OnMoving != null) OnMoving();
            // The pause menu or the inventory closes first (as Restart does): ending a death below sets
            // the game's view to World, and a pause menu it no longer sees stayed up with time stopped
            // (Go to while captured, PC check 2026-12-22). Noclip's landing leaves a menu alone.
            string menu = onlyMove ? "" : MenuClose.IfOpen();
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);

            // Before moving, as the game's own Goto does: a spot inside a
            // cave needs the cave state (no terrain collision, cave
            // lighting), or you arrive under the terrain in the dark.
            cave = Ctx.Player.Found && syncCave ? Ctx.Bridge.SyncCaveState(to) : "";
            // The endgame's area and overlook flag (the red elevator's ride)
            // outlive leaving the endgame (AreaKeeper). A restore sets its own.
            string area = syncCave ? _areas.ForTeleport(to) : "";
            if (area.Length > 0) cave += (cave.Length > 0 ? ", " : "") + area;
            // The game's own death in progress would carry on at the spot
            // (the capture, the menu) - T-0248. After a restore it has run.
            string death = syncCave ? DeathSequence.End() : "";
            if (death.Length > 0) cave += (cave.Length > 0 ? ", " : "") + death;
            // A rope climb outlives a move (runner maks, cave 4); after a
            // start state the restore has put back the captured one.
            string rope = syncCave ? RopeTools.Leave() : "";
            if (rope.Length > 0) cave += (cave.Length > 0 ? ", " : "") + rope;
            // Cliff climb, sled, glider, zipline: the same (Game/RideModes).
            string ride = syncCave ? RideTools.Leave() : "";
            if (ride.Length > 0) cave += (cave.Length > 0 ? ", " : "") + ride;

            if (!Ctx.Player.MoveTo(to, rot)) return false;

            // Which cave, as a cave mouth would say (WorldEvents' splits and
            // the game's cave streaming read it). After a restore the save
            // has set it.
            if (syncCave)
            {
                string which = Ctx.Bridge.SetCurrentCave(Ctx.Bridge.IsInCaves() ? caveId : "");
                if (which.Length > 0) cave += (cave.Length > 0 ? ", " : "") + which;
            }

            // MoveTo zeroes the speed; the fall's air time and last impact
            // speed live in the game's controller, and a Go in mid-air kept
            // them for the landing.
            fall = Ctx.Bridge.EndFall();
            string stagger = StaggerReset.End(Ctx.Bridge.Fpc);
            if (stagger.Length > 0) fall += (fall.Length > 0 ? ", " : "") + stagger;
            if (onlyMove)
            {
                Ctx.Bridge.ApplyLook(Ctx.Player.Transform, yaw, pitch);
                return true;   // noclip's landing: a menu he opened over it stays
            }
            // The game menu closed above, the book (runner sxczurass), then a
            // swing / action in progress is cut (runner maks).
            if (menu.Length > 0) fall += (fall.Length > 0 ? ", " : "") + menu;
            string book = BookClose.IfOpen();
            if (book.Length > 0) fall += (fall.Length > 0 ? ", " : "") + book;
            string anim = AnimReset.Cancel();
            if (anim.Length > 0) fall += (fall.Length > 0 ? ", " : "") + anim;

            Ctx.Bridge.ApplyLook(Ctx.Player.Transform, yaw, pitch);
            return true;
        }

        public void ReturnToSpot() { ReturnToSpot(null); }

        public void ReturnToSpot(string cause)
        {
            if (_current == null) { _status = NoticeRules.PickSpotStatus; return; }
            Restart(_current, cause, RestartFrom.Auto);
        }

        /// The timed attempt's clock in ms, -1 when none: past the
        /// threshold the restart key must be held (T-0516).
        private long AttemptMs() { return Ctx.Timer != null ? Ctx.Timer.TimerMs() : -1; }

        /// F7 and the Runs tab's Restart (author, 2026-10-10, T-0256): the
        /// spot selected in the list when the selection changed since the
        /// last placement, else the current spot (Go on a row selects it,
        /// T-0271, so the two agree after a Go).
        public void RestartTarget()
        {
            Segment s = TargetSpot;
            if (s == null)
            {
                _status = NoticeRules.PickSpotStatus;
                if (NoticeRules.PickSpotNoticeShows(TabShowing, _page == SpotPage.Online)) Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.NotRestarted, NoticeRules.PickSpotFirst);
                return;
            }
            Restart(s, null, RestartFrom.Key);
        }

        /// What F7 restarts now (see RestartTarget).
        public Segment TargetSpot
        {
            get
            {
                return StartStrip.FollowsSelection(_selected != null ? _selected.Id : null, _selected != null && _selected.HasSpawn, _selectedIdAtPlace)
                    ? _selected : _current;
            }
        }

        // The selection's id when the player was last placed at a spot (an
        // id: a Reload rebuilds every entry object under the same ids).
        private string _selectedIdAtPlace;

        /// A death's "Revive at the current spot" (Settings > DEATHS): Go to the
        /// current spot, its start state left alone.
        public void TeleportToCurrent()
        {
            if (_current == null) { _status = NoticeRules.PickSpotStatus; return; }
            Teleport(_current);
        }

        /// The current spot's Restart starts a run (a run spot with a start
        /// state) - the one Restart run mode allows. A file check.
        public bool CurrentIsRunSpot
        {
            get
            {
                return _runMode != null && _current != null && HasSpot && _savestates != null && IsRunSpot(_current);
            }
        }

        /// A category over a run start: the game's own save or a new game.
        private bool IsRunSpot(Segment s)
        {
            return s != null && RunPreset.IsRunSpot(s.RunCategory, _savestates != null && _savestates.HasGameSave(s), s.IsNewGameStart);
        }

        // The test bridge (Modules/BridgeModule): null, or why not.
        public string BridgeGo(string id)
        {
            Segment s = _library.ById(id);
            if (s == null) return "no practice entry '" + id + "' (spots lists them)";
            if (!s.HasSpawn) return "'" + id + "' has no spawn point";
            _refusedByRun = null;
            Teleport(s);
            return _refusedByRun;   // run mode's refusal, not ok
        }

        /// `id` null: the current spot (F7 follows the list's selection,
        /// which the bridge does not drive). A runner's restart all the same.
        public string BridgeRestart(string id)
        {
            Segment s = id == null ? _current : _library.ById(id);
            if (s == null) return id == null ? "no current spot" : "no practice entry '" + id + "' (spots lists them)";
            if (!s.HasSpawn) return "'" + s.Id + "' has no spawn point";
            if (_savestates != null && _savestates.Busy) return "a savestate action is still running";
            _refusedByRun = null;
            Restart(s, null, RestartFrom.Key);
            return _refusedByRun;   // run mode's refusal, not ok
        }

        /// The spot's start state from the current slot's own save - a run
        /// preset (T-0469; bridge `call`, no button yet). Its spawn moves to
        /// where the player stands. Null, or why not.
        public string BridgePresetFromSlot(string id)
        {
            Segment s = _library.ById(id);
            if (s == null) return "no practice entry '" + id + "' (spots lists them)";
            if (_savestates == null) return "no savestates module";
            return SaveGameForSpot(s);   // the result is logged (Game save:, Savestate:)
        }

        /// The game's own save into its slot, then that save as the spot's
        /// start state (Savestate module); the spawn where the player
        /// stands. The bridge's only (no button: run spots are configured
        /// in the run file, T-0544). Null = started, or why not.
        private string SaveGameForSpot(Segment s)
        {
            if (!_library.IsIdAvailable(s.Id, s)) FreshId(s);   // the start state is named after it
            string error = _savestates.SaveGameAsStartState(s, delegate(string err)
            {
                if (err != null)
                {
                    _status = "Not saved: " + err + ".";
                    return;
                }
                SetSpawnHere(s);
                _current = s;   // as Capture: F7 now restarts this spot
                _keep.Drop("a new start state was taken");
                RefreshStartStateLabel(s);
                Touch(s);
                // The segment is written with it; only a failure is said.
                _status = SaveStartStateChange(s) ?? "";
            });
            if (error != null)
            {
                _status = "Not saved: " + error + ".";
                return error;
            }
            _status = "";
            return null;
        }

        /// Bridge `select <id>`: a click on the entry's row (Select), so the
        /// comparison line and checkpoint labels draw without a click.
        public string BridgeSelect(string id)
        {
            Segment s = _library.ById(id);
            if (s == null) return "no practice entry '" + id + "' (spots lists them)";
            if (!ReferenceEquals(s, _selected)) Select(s);
            return null;
        }

        // --- the bridge's practice setup (T-0500) ------------------------------
        // Commands of the bridge's own, so a live session may use them while
        // the guard still refuses the overlay's object. Run mode is refused
        // and practice marked by BridgeModule before these run.

        // Ids of the spots the bridge made in this game session: the only
        // ones `delspot` may delete.
        private readonly BridgeSpots _bridgeMade = new BridgeSpots();

        /// A timed test spot where the player stands: spawn here, start
        /// zone at the feet, end at the feet until set; selected and current.
        /// Null (and the id in `id`), or why not.
        public string BridgeNewSpot(string name, out string id)
        {
            id = null;
            if (!Ctx.Player.Found) return "no player - load a game first";
            if (name.Length == 0) name = "bridge spot " + DateTime.Now.ToString("HH:mm:ss");
            Segment s = NewFromHere(name);
            if (s == null) return "no player ref";
            s.Start = ZoneHere();
            s.End = ZoneHere();
            _library.Add(s);
            _bridgeMade.Made(s.Id, _selected != null ? _selected.Id : null, _current != null ? _current.Id : null);
            Select(s);
            _current = s;
            RebuildVisible();
            string result = WriteFile(s.SourceFile) ? null : "the spot was made but writing its file failed - see the log";
            id = s.Id;
            Ctx.Log.LogInfo("Bridge setup: new timed spot '" + s.Id + "' '" + s.Name + "' at " +
                            s.SpawnPosition.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "," +
                            s.SpawnPosition.y.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "," +
                            s.SpawnPosition.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ".");
            return result;
        }

        /// The selected spot, when the bridge may change its triggers; else
        /// the reason in `error`.
        public Segment BridgeEditable(out string error)
        {
            error = null;
            Segment s = _selected;
            if (s == null) { error = "no spot selected (select <id> or newspot)"; return null; }
            if (SegmentLibrary.IsCommunity(s)) { error = "'" + s.Id + "' is a community spot (read-only)"; return null; }
            if (!s.IsTimed) { error = "'" + s.Id + "' is not a timed spot"; return null; }
            if (!Ctx.Player.Found) { error = "no player - load a game first"; return null; }
            return s;
        }

        /// A checkpoint where the player stands, appended to the selected
        /// spot. The caller aborted its running attempt first. Answer text, or null.
        public string BridgeAddCheckpoint(Segment s)
        {
            s.Checkpoints.Add(ZoneHere());
            Touch(s);
            FlushAutosave();
            Ctx.Log.LogInfo("Bridge setup: checkpoint " + s.Checkpoints.Count + " added to '" + s.Id + "' where the player stands.");
            return "'" + s.Id + "' now has " + s.Checkpoints.Count + " checkpoint(s)";
        }

        /// The end zone moved to where the player stands.
        public string BridgeSetEnd(Segment s)
        {
            s.End = ZoneHere();
            Touch(s);
            FlushAutosave();
            Ctx.Log.LogInfo("Bridge setup: end of '" + s.Id + "' set where the player stands.");
            return "end of '" + s.Id + "' set here";
        }

        /// Deletes a spot this bridge made in this game session, as Practice's
        /// Delete does (the list, the file, the armed run). Null, or why not.
        public string BridgeDelete(string id, out Segment gone)
        {
            gone = _library.ById(id);
            if (gone == null) return "no practice entry '" + id + "' (spots lists them)";
            if (!_bridgeMade.IsMade(gone.Id)) return "'" + gone.Id + "' was not made by the bridge in this game session - refused";
            Segment keep = _selected;
            _selected = gone;
            Delete();
            _selected = ReferenceEquals(keep, gone) ? null : keep;
            // The runner's own selection and current spot come back (when they still exist).
            string wasSelected, wasCurrent;
            _bridgeMade.Take(gone.Id, out wasSelected, out wasCurrent);
            Segment sel = _selected == null && wasSelected != null ? _library.ById(wasSelected) : null;
            Segment cur = _current == null && wasCurrent != null ? _library.ById(wasCurrent) : null;
            if (sel != null) Select(sel);
            if (cur != null) _current = cur;
            Ctx.Log.LogInfo("Bridge setup: deleted the bridge's spot '" + gone.Id + "'.");
            return null;
        }

        // Set where run mode refuses a Go / Restart, so the bridge can answer it.
        private string _refusedByRun;

        /// The Map tab (Modules/MapModule): select an entry as a click on
        /// it in the list does.
        public void SelectFromMap(Segment s)
        {
            if (s == null || ReferenceEquals(s, _selected)) return;
            Select(s);
        }

        /// The Map tab's Go: this tab's own Go (refused in run mode the same
        /// way, practice marked by the teleport). Returns the status line.
        public string GoFromMap(Segment s)
        {
            _status = "";
            Teleport(s);
            return _status;
        }

        /// Opens the window on this tab (the Map tab's "Edit in Practice").
        public void ShowTab() { OpenMyTab(); }

        /// A player in a loaded game: the title scene's FakeCave stand-in counts as Found but is no place
        /// to make a spot (PC tester, PR 75 step 7: a click at the title saved one at the FakeCave).
        private bool InPlay { get { return Ctx.Player.Found && !PlayerRef.AtTitleScreen; } }

        /// Typing holds the save key back (the host's Dispatch rule plus the tab's own); the footer's cap dims with it.
        private bool SaveKeyTyping { get { return _finding || MenuRows.KitTyping || MenuRows.TypingNow || GUIUtility.keyboardControl != 0 || Dropdown.AnyOpen; } }

        /// Saves where you stand as a new entry and selects it.
        private void QuickSaveSpot()
        {
            Segment s = NewFromHere("spot " + DateTime.Now.ToString("HH:mm:ss"));
            if (s == null) return;

            _library.Add(s);
            _selected = s;
            _current = s;

            RebuildVisible();

            // Written straight through: a quick-save that only lived in
            // memory would vanish on the next reload.
            // the new row in the list says it; only a failure is said (T-1068)
            _status = WriteFile(s.SourceFile) ? "" : SpotNotSaved;
        }

        private Segment NewFromHere(string name)
        {
            if (!InPlay) { _status = NoGame; return null; }

            Segment s = new Segment();
            s.Name = name;
            s.Category = SegmentFormat.DefaultGroup;
            s.Id = NewId();
            s.SourceFile = SegmentLibrary.UserFileName;

            s.SpawnPosition = Ctx.Player.Transform.position;
            s.SpawnYaw = Ctx.Player.Transform.eulerAngles.y;
            s.SpawnPitch = Ctx.Bridge.GetLookPitch();
            s.HasSpawn = true;
            s.Cave = Ctx.Bridge.CurrentCaveId();

            return s;
        }

        // ------------------------------------------------------------------
        public override void ContributeHud(HudBuilder hud)
        {
            // The spot F7 restarts (HudLines: "Spot").
            Segment target = TargetSpot;
            if (target != null) hud.Pair("Spot", target.Name);
            if (_status.Length > 0) hud.Pair("Prac", _status);
        }

        public override void DrawTab(Rect area)
        {
            // the confirm box (one for every removal here): its ENTER first, the tab dead under it
            _confirm.Keys();
            _confirm.TakeMouse(area.width, area.height, 0f);   // modal: the box's clicks before any control under it (T-0848)
            bool was = GUI.enabled;
            if (_confirm.Open) GUI.enabled = false;
            DrawTabBody(area);
            GUI.enabled = was;
            PageKeys();
            _confirm.Draw(area.width, area.height, 0f);
        }

        /// The bottom line's keys and the save key; a key that acts is used, so one press acts once.
        private void PageKeys()
        {
            // ENTER on the ONLINE page is the bottom line's ENTER cap (T-0762 checker)
            Event ke = Event.current;
            if (ke != null && ke.type == EventType.KeyDown
                && OnlineSpots.EnterTakesAction(_page == SpotPage.Online, ke.keyCode == KeyCode.Return || ke.keyCode == KeyCode.KeypadEnter,
                                                _confirm.Open, _finding || MenuRows.KitTyping || MenuRows.TypingNow))
            {
                ke.Use();
                OnlineEnter();
            }
            // the save key, read here while the tab is shown: HotkeyGate holds it back with the window open (T-0940)
            if (ke != null && ke.type == EventType.KeyDown && Host.Hotkeys != null)
            {
                HotkeyMap.Binding sb = Host.Hotkeys.Find("practice.saveSpot");
                // the map's own check (held key and its right-hand twin, a pair wins over its single key, once per press: no OS key repeat)
                bool bound = sb != null && ke.keyCode == sb.Key && Host.Hotkeys.IsPressed(sb);
                if (SaveKeyRule.TabReads(InPlay, bound,   // typing as the host's Dispatch counts it, plus the tab's own
                                         SaveKeyTyping, _confirm.Open))
                {
                    ke.Use();
                    QuickSaveSpot();
                }
            }
            // ENTER watches the picked attempt, P pins it (the bottom line's keys; T-0897)
            if (ke != null && ke.type == EventType.KeyDown && PickShown && !_confirm.Open && !_finding && !MenuRows.KitTyping && !MenuRows.TypingNow)
            {
                if (ke.keyCode == KeyCode.Return || ke.keyCode == KeyCode.KeypadEnter) { ke.Use(); WatchPicked(); }
                else if (ke.keyCode == KeyCode.P) { ke.Use(); PinPicked(); }
            }
        }

        private void DrawTabBody(Rect area)
        {
            _tabW = area.width;
            _tabH = area.height;
            EnsureStyles();
            Dropdown.BeginFrame();   // before the list and the toolbar: an open dropdown takes the click first (T-0512)

            float w = _tabW;

            RefreshStripText();   // the strip is the bottom line's now (RESTART) and a reason line under the pane

            // --- LOCAL / ONLINE over the list (T-0762) -------------------------------
            DrawPageRow(0f);

            // --- find or create: a typed line, no box; a click types, ESC puts it back ---
            {
                float fy = FindTop;
                if (!_finding)
                {
                    Rect fr = new Rect(0f, fy, ListWidth, FindH);
                    bool fh = MenuRows.Hot(fr);
                    if (_filter.Length > 0)
                    {
                        if (!ReferenceEquals(_filterShownFor, _filter)) { _filterShownFor = _filter; _filterShown.text = _filter; }
                        MenuRows.Text(new Rect(0f, fy, ListWidth - 24f, FindH), _filterShown, MenuRows.DenseLabelSize, TextAnchor.MiddleLeft, fh ? MenuRows.Hover : MenuRows.White, false);
                        if (MenuRows.Action(new Rect(ListWidth - 20f, fy, 20f, FindH), ClearMark, MenuRows.DenseLabelSize, true, TextAnchor.MiddleRight)) { _filter = ""; RebuildVisible(); }
                    }
                    else MenuRows.Text(fr, _page == SpotPage.Online ? FindHintOnline : FindHint, MenuRows.DenseLabelSize, TextAnchor.MiddleLeft, fh ? MenuRows.Hover : MenuRows.Grey, false);
                    if (MenuRows.Click(new Rect(0f, fy, ListWidth - 24f, FindH))) { _finding = true; _findFrom = _filter; }
                    FindEdge(fy, false);
                }
                else if (MenuRows.Pressed && !new Rect(0f, fy, ListWidth, FindH).Contains(WinPx.Mouse))
                {
                    // a click elsewhere keeps the typed filter (the kit's rule, I-0199); an edit
                    // that click began on another row is left alone
                    // the footer draws after this tab: a press on its NEW SPOT HERE button must still find it
                    _findLatched = SpotFind.FooterMakesSpot(_finding, false, _findMakes);
                    _finding = false;
                    MenuRows.KeepTyping(_findField);
                }
                else
                {
                    string typed;
                    float ry = fy;
                    CaretEdit.Result r = MenuRows.FieldRow(0f, ref ry, ListWidth, FindRow, _findField, _page == SpotPage.Online ? FindHintOnline : FindHint, true, _filter, false, out typed);
                    FindEdge(fy, true);
                    if (r != CaretEdit.Result.None && r != CaretEdit.Result.Typed) _finding = false;
                    if (!string.Equals(typed, _filter)) { _filter = typed; RebuildVisible(); }
                    // ENTER on a name nothing matches makes a spot here (stage 2); then its group is typed
                    if (r == CaretEdit.Result.Commit && _page == SpotPage.Local) CreateFromFind(typed);
                }
            }

            // The list column, the 1 px rule, then the picked spot's pane; the reasons and answers sit at the
            // pane's foot (T-0884: no note at the top, no sentence in the middle).
            float listTop = ListTop;
            Rect listArea = new Rect(0, listTop, ListWidth, _tabH - listTop - 4f);
            if (_page == SpotPage.Online) DrawOnlineList(listArea); else DrawList(listArea);
            MenuRows.Fill(new Rect(RuleX, 0f, MenuRows.Px, Mathf.Min(RuleH, _tabH)), MenuRows.Line);

            float fw, ex, paneW;
            PracticeLayout.Frames(w, PaneX, PaneMaxW, FrameGap, out paneW, out fw, out ex);
            float msgH = MessagesHeight(paneW);
            Rect right = new Rect(PaneX, 0f, paneW, Mathf.Max(0f, _tabH - msgH - 4f));
            DrawMessages(PaneX, right.yMax + 4f, paneW);

            // One pane with the TIMES | EDIT pages (DrawSpotPane, T-0896); ONLINE's are the splits and the top times.
            if (_page == SpotPage.Online) { DrawOnline(right, PaneX, fw, ex); return; }
            if (_selected == null || SegmentLibrary.IsCommunity(_selected)) return;   // the mock draws nothing: the list says it
            DrawSpotPane(right, ex, fw, _selected);
        }

        // --- the reasons line --------------------------------------------------
        // Under the pane, plain text: why Restart cannot go (the strip's line, only for a reason),
        // the last click's answer, the run's answer and the status. Drawn only when there is one.
        private readonly GUIContent _statusShown = new GUIContent("");
        private readonly GUIContent[] _msgs = new GUIContent[4];

        private int Messages()
        {
            int n = 0;
            if (_page == SpotPage.Local && _stripReason && _stripText.text.Length > 0) _msgs[n++] = _stripText;
            if (_page == SpotPage.Local && _stripStatus.text.Length > 0) _msgs[n++] = _stripStatus;
            if (PracticeMock.ShowRunAnswer && _runs != null && _selected != null && ReferenceEquals(_runs.ArmedSegment, _selected) && _runs.RunAnswer.text.Length > 0) _msgs[n++] = _runs.RunAnswer;
            if (_page == SpotPage.Local && PracticeMock.ShowsStatus(_status) && (PracticeMock.StatusLive(Time.unscaledTime - _statusAt) || PracticeMock.StatusLasts(_status, _unsaved.Count)))
            {
                if (!ReferenceEquals(_statusShownFor, _status)) { _statusShownFor = _status; _statusShown.text = _status; }
                _msgs[n++] = _statusShown;
            }
            return n;
        }
        private string _statusShownFor;

        private float MessagesHeight(float width)
        {
            int n = Messages();
            float h = 0f;
            for (int i = 0; i < n; i++) h += UiText.Height(width, _msgs[i], UiText.Plain);
            return h;
        }

        private void DrawMessages(float x, float y, float width)
        {
            int n = Messages();
            for (int i = 0; i < n; i++) y += UiText.Draw(x, y, width, _msgs[i]);
        }

        // --- the start strip (T-0256) --------------------------------------
        // Pinned on top for the selected spot: Restart, a copy of the Runs
        // tab's Practice mode toggle (decisions.md: "a copy of the control
        // under each") and the spot's run state, so a timed segment starts
        // here in two clicks (select, Restart) with its state in view.
        private PracticeRunModule _runs;
        private readonly GUIContent _stripText = new GUIContent("");
        private readonly GUIContent _stripStatus = new GUIContent("");
        private bool _stripReason;
        private float _stripNextCheck;
        private Segment _stripFor;
        private string _stripName;
        private bool _stripSpawn, _stripTimed, _stripHasState, _stripPractice, _stripBusy, _stripLocked;
        private RunRecorder.RunState _stripState;
        private static readonly GUIContent TextStripRestart = new GUIContent("Restart");
        private static readonly GUIContent TipStripRestart = new GUIContent(
            "Restore the selected spot's start state and go there (F7). On a timed segment it arms the run.");

        private static readonly GUIContent FindHint = new GUIContent("Find or create");
        private static readonly GUIContent NoSpotsYet = new GUIContent("No spots yet. Type a name above and press ENTER to make one here.");
        private static readonly Color FindEdgeGrey = new Color(0.4f, 0.4f, 0.4f, 1f);   // the mock's #666 under the field

        /// The find field's edge: the mock's `.find` has a 1 px line under it (grey, yellow while typing) and none over it,
        /// so the page row's underline is the only rule above the field (T-0989).
        private void FindEdge(float fy, bool typing)
        {
            MenuRows.Fill(new Rect(0f, fy + FindH - MenuRows.Px, ListWidth, MenuRows.Px), typing ? MenuRows.Yellow : FindEdgeGrey);
        }
        private static readonly GUIContent ClearMark = new GUIContent("\u00d7");
        private static readonly GUIContent ZonesText = new GUIContent("Zones");
        private static readonly GUIContent[] ZoneWords = { new GUIContent("ALL"), new GUIContent("NEXT ONLY"), new GUIContent("OFF") };

        /// Which zones are drawn (all / during a run only the next / off), three underlined words:
        /// drawn by Views > WORLD (author, 2026-12-16, T-0782 keep or cut). Returns the new y.
        public float DrawZoneDisplayRow(float x, float y, float w, RowLook k)
        {
            int zi = MenuRows.Choice(x, ref y, w, k, ZonesText, ZoneWords,
                                     _zoneMode == ZoneMode.All ? 0 : _zoneMode == ZoneMode.NextOnly ? 1 : 2, false);
            ZoneMode mode = zi == 0 ? ZoneMode.All : zi == 1 ? ZoneMode.NextOnly : zi == 2 ? ZoneMode.Off : _zoneMode;
            if (mode != _zoneMode) { _zoneMode = mode; _zoneModeCfg.Value = mode.ToString(); }   // one write per click
            return y;
        }
        private static readonly GUIContent TimedWord = new GUIContent("TIMED");
        private readonly GUIContent _filterShown = new GUIContent("");
        private string _filterShownFor;
        private readonly object _findField = new object();
        private bool _finding;
        private bool _findLatched;   // the find line lost the press this frame, the footer still owes the click
        private string _findFrom = "";   // the filter when the find line began typing (ESC puts it back)
        private SettingsModule _keysPage;

        /// Esc's first level: the find line types (the kit's typed value is MainWindow's own check).
        public override bool MenuLevelOpen { get { return _finding || _confirm.Open; } }

        /// The confirm box's ENTER and the page's own keys, whatever window has the focus: a menu just
        /// opened by F2 has none, so ENTER on a run still picked did nothing (PC check 2026-12-22).
        public override void MenuKeysOutsideWindow() { _confirm.Keys(); if (!SaveKeyTyping) PageKeys(); }   // a focused field has the key first

        public override void LeaveMenuLevel()
        {
            if (_confirm.Open) { CloseAsk(); return; }
            _finding = false;
            MenuRows.CancelTyping();
            if (!string.Equals(_filter, _findFrom)) { _filter = _findFrom; RebuildVisible(); }   // the kit's Cancel: ESC puts it back
        }

        /// The strip's line, rebuilt only when what it says changes (no
        /// string per frame); the start-state file is looked at twice a second.
        private void RefreshStripText()
        {
            Segment s = _selected;
            bool changed = !ReferenceEquals(s, _stripFor);
            if (changed)
            {
                _stripFor = s;
                _stripStatus.text = "";   // never describes another spot
                _stripNextCheck = 0f;
            }

            if (Time.unscaledTime >= _stripNextCheck)
            {
                _stripNextCheck = Time.unscaledTime + 0.5f;
                // Any start state (T-0272): a plain spot without one says
                // "teleport only". A game save or a new game is a start
                // state like any other here: no run starts in practice (T-0544).
                bool has = s != null && (s.IsNewGameStart || (_savestates != null && _savestates.HasStartState(s)));
                if (has != _stripHasState) { _stripHasState = has; changed = true; }
            }

            bool practice = _runs != null && _runs.Enabled;
            RunRecorder.RunState state = _runs != null ? _runs.StateFor(s) : RunRecorder.RunState.Idle;
            if (s != null && (!ReferenceEquals(s.Name, _stripName) ||
                              s.HasSpawn != _stripSpawn || TimedShown(s) != _stripTimed))
                changed = true;
            if (practice != _stripPractice || state != _stripState) changed = true;
            bool busy = _savestates != null && _savestates.Busy;
            bool locked = Ctx.Run.Locks("restart");
            if (busy != _stripBusy || locked != _stripLocked) { _stripBusy = busy; _stripLocked = locked; changed = true; }
            if (!changed) return;

            _stripName = s != null ? s.Name : null;
            _stripSpawn = s != null && s.HasSpawn;
            _stripTimed = TimedShown(s);
            _stripPractice = practice;
            _stripState = state;
            _stripReason = StartStrip.IsReason(_stripName, _stripSpawn, state, _stripBusy, _stripLocked);
            _stripText.text = StartStrip.Text(_stripName, _stripSpawn, _stripTimed, _stripHasState, practice, state,
                                              _stripBusy, _stripLocked);
        }

        /// A timed spot counts as timed only while Timing is on (off: it restarts as a plain spot, T-0821).
        private bool TimedShown(Segment s)
        {
            return s != null && s.IsTimed && Host.FeatureShown(ForestOverlay.Data.Feature.Timing);
        }

        private void EnsureStyles()
        {
            if (_rowStyle != null) return;

            _rowStyle = UiKit.Style(GUI.skin.button);
            _rowStyle.alignment = TextAnchor.MiddleLeft;
            _rowStyle.padding = new RectOffset(6, 4, 0, 0);

            _selectedRowStyle = UiKit.Style(_rowStyle);
            _selectedRowStyle.fontStyle = FontStyle.Bold;

            _dimStyle = UiKit.Style(GUI.skin.label);
            _dimStyle.alignment = TextAnchor.MiddleLeft;

            _headerStyle = UiKit.Style(GUI.skin.box);
            _headerStyle.alignment = TextAnchor.MiddleLeft;
            _headerStyle.padding = new RectOffset(6, 4, 0, 0);
            _headerStyle.fontStyle = FontStyle.Bold;
        }

        // The spot list on the kit (T-0773; mock T-0712-practice.html): a group is a band (a click
        // folds it, its count shown folded), a spot a 36 px row, the picked one lit in yellow, a
        // timed spot TIMED in grey, GO as bare capitals at the right. Whole rows only, the band of
        // the group at the top stuck there while its group is in view; the flat bar at the right.
        private void DrawList(Rect area)
        {
            int total = Mathf.Min(_rows.Count, _rowLabels.Count);
            if (total == 0 && _filter.Length == 0) { UiText.DrawDim(area.x, area.y + 4f, area.width, NoSpotsYet); return; }   // an empty LOCAL says so (T-0989)
            // the first band's own ground (DenseGap) sits in the find line's 14 px margin: the band's top is at
            // the mock's 300, not 8 px under it (T-0929)
            float top = area.y - MenuRows.DenseGap;
            int vis = Mathf.Max(1, (int)((area.height + MenuRows.DenseGap) / RowHeight));
            bool scrolls = total > vis;
            _listFirst = RowScroll.Clamp(_listFirst, total, vis);
            if (scrolls)
                _listFirst = FlatBar.Draw(ListBarId, new Rect(area.xMax - FlatBar.Width, top, FlatBar.Width, vis * RowHeight),
                                          area, total, vis, _listFirst);
            float cx = area.x, cw = area.width - (scrolls ? FlatBar.Width + 8f : 0f);
            int stuck = -1;
            if (scrolls && _listFirst > 0 && _listFirst < total && !_rows[_listFirst].IsHeader)
                for (int h = _listFirst - 1; h >= 0; h--) if (_rows[h].IsHeader) { stuck = h; break; }

            RowLook k = MenuRows.DenseRow;
            float tagW = Mathf.Max(60f, MenuRows.ActionWidth(TimedWord, MenuRows.CapSize));
            bool timingOn = Host.FeatureShown(ForestOverlay.Data.Feature.Timing);   // off: no TIMED tag, no times (T-0821)
            for (int n = 0; n < vis; n++)
            {
                int i = n == 0 && stuck >= 0 ? stuck : _listFirst + n;
                if (i >= total) break;
                float rowY = top + n * RowHeight;

                if (_rows[i].IsHeader)
                {
                    // the band, on a strip of ground (the list's 8 px over a 28 px band)
                    Rect band = new Rect(cx, rowY + MenuRows.DenseGap, cw, RowHeight - MenuRows.DenseGap);
                    MenuRows.PaintBand(band, _rowLabels[i], -1, false);
                    if (MenuRows.Click(band))
                    {
                        ToggleCategory(_rows[i].Category);
                        break;   // _rows was rebuilt underneath us
                    }
                    continue;
                }

                Segment entry = _rows[i].Entry;
                bool isSelected = ReferenceEquals(entry, _selected);
                Rect row = new Rect(cx, rowY, cw, RowHeight);
                MenuRows.RowLine(cx, rowY, cw);
                if (isSelected)
                {
                    MenuRows.Fill(new Rect(cx, rowY, cw, RowHeight), new Color(MenuRows.Yellow.r, MenuRows.Yellow.g, MenuRows.Yellow.b, 0.14f));
                    MenuRows.Fill(new Rect(cx, rowY, 2f, RowHeight), MenuRows.Yellow);
                }
                bool hot = MenuRows.Hot(row);
                float nw = row.width - 10f - (timingOn && entry.IsTimed ? tagW + 8f : 0f);
                // shrunk a little first, then cut with '...' clear of the time / TIMED tag (T-0942)
                int rowSize = MenuRows.FitSize(_rowLabels[i], k.Label, nw);
                while (_rowCut.Count <= i) { _rowCut.Add(new CutMemo()); _rowShown.Add(new GUIContent("")); }
                GUIContent rowName = CutInto(_rowCut[i], _rowShown[i], _rowLabels[i].text, nw, rowSize, false);
                MenuRows.Text(new Rect(cx + 10f, rowY, nw, RowHeight), rowName, rowSize, TextAnchor.MiddleLeft,
                              isSelected ? MenuRows.Yellow : hot ? MenuRows.Hover : MenuRows.White, false);
                if (timingOn && entry.IsTimed)
                {
                    // the best finished time, else the grey TIMED tag
                    GUIContent best = _page == SpotPage.Local ? BestFor(entry) : null;
                    if (best != null && best.text.Length > 0)
                        MenuRows.Text(new Rect(row.xMax - tagW, rowY, tagW, RowHeight), best, 12, TextAnchor.MiddleRight, MenuRows.Grey, false);
                    else
                        MenuRows.Text(new Rect(row.xMax - tagW, rowY, tagW, RowHeight), TimedWord, MenuRows.CapSize, TextAnchor.MiddleRight, MenuRows.Grey, true);
                }

                // a click picks the spot; Restart (the bottom line, F7) is the one way to go there
                if (!isSelected && MenuRows.Click(row))
                {
                    Select(entry);
                    break;   // its autosave may have rebuilt _rows underneath us
                }
            }

            if (_entryCount == 0 && _pageSpots > 0)
                UiText.DrawDim(area.x, area.y + 8f, area.width, NoMatch);   // an empty library says nothing: the mock's empty list is the field alone
        }

        // The empty list's line, drawn (T-0826: a Note is only a hover hint).
        private static readonly GUIContent NoMatch = new GUIContent("No spot matches.");

        // --- autosplit list (v0.24.186) ---------------------------------------
        private Segment _autoFor;
        private string _autoText = "";
        private string _autoDescFor;
        private readonly GUIContent _autoDesc = new GUIContent("");

        /// The segment's autosplit list: what `event autosplit` splits on.
        /// Shown when the segment has one or a trigger uses it.
        private float DrawAutoSplit(float y, float cw, Segment s)
        {
            if (s.AutoSplit.Count == 0 && !UsesAutoSplit(s)) return y;
            if (!ReferenceEquals(_autoFor, s)) { _autoFor = s; _autoText = SegmentFormat.AutoSplitText(s); }

            WinPx.Label(new Rect(0, y, 74, 20), "Autosplit");
            string edited = WinPx.TextField(new Rect(80, y - 2, cw - 90, 22), _autoText);
            if (edited != _autoText)
            {
                _autoText = edited;
                SegmentFormat.SetAutoSplit(s, edited);
                Touch();
            }
            y += 26f;

            string key = SegmentFormat.AutoSplitText(s);
            if (key != _autoDescFor) { _autoDescFor = key; _autoDesc.text = AutoSplitDescription(s); }
            y += UiText.DrawDim(80, y, cw - 90, _autoDesc) + 6f;
            return y;
        }

        private static bool UsesAutoSplit(Segment s)
        {
            if (IsAuto(s.End)) return true;
            for (int i = 0; i < s.Checkpoints.Count; i++) if (IsAuto(s.Checkpoints[i])) return true;
            return false;
        }

        private static bool IsAuto(Trigger t)
        {
            return t.Kind == TriggerKind.Event && string.Equals(t.EventName, Segment.AutoSplitEvent, StringComparison.OrdinalIgnoreCase);
        }

        private string AutoSplitDescription(Segment s)
        {
            if (s.AutoSplit.Count == 0)
                return "Empty: an 'autosplit' trigger never fires. Event names separated by spaces - item-<id> (first pickup), " +
                       "item-change-<id>, cave-enter-cave06, clothing-<id>, passenger-<n>, endgame-cutscene ...";
            System.Text.StringBuilder sb = new System.Text.StringBuilder("Each 'autosplit' trigger fires on the next of: ");
            for (int i = 0; i < s.AutoSplit.Count; i++)
            {
                if (i > 0) sb.Append("; ");
                sb.Append(AutoSplitLabel(s.AutoSplit[i]));
            }
            return sb.Append('.').ToString();
        }

        private string AutoSplitLabel(string e)
        {
            int id;
            if (e.StartsWith(LssAutoSplit.ItemChange) && int.TryParse(e.Substring(LssAutoSplit.ItemChange.Length), out id))
                return ItemLabel(id) + " count changes";
            if (e.StartsWith(LssAutoSplit.ItemFirst) && int.TryParse(e.Substring(LssAutoSplit.ItemFirst.Length), out id))
                return "first " + ItemLabel(id) + " picked up";
            return GameEvents.LabelFor(e) ?? ("'" + e + "' (unknown - never fires)");
        }

        private string ItemLabel(int id)
        {
            string name = null;
            try { name = Ctx.Inventory.NameForId(id); } catch (Exception) { }
            return string.IsNullOrEmpty(name) ? "item " + id : name;
        }

        // --- the spawn's cave (v0.24.193) -------------------------------------
        private string _caveLabelFor;
        private readonly GUIContent _caveLabel = new GUIContent("");
        private static readonly string[] CaveChoices = BuildCaveChoices();

        private static string[] BuildCaveChoices()
        {
            string[] ids = WorldEvents.CaveIdList;
            string[] all = new string[ids.Length + 1];
            all[0] = "";
            Array.Copy(ids, 0, all, 1, ids.Length);
            return all;
        }

        // One dropdown with a filter line (T-0512): NONE (THE SURFACE), then every cave by its name.
        private readonly Dropdown _caveDd = new Dropdown();
        private static readonly DropdownItem[] CaveItems = BuildCaveItems();

        private static DropdownItem[] BuildCaveItems()
        {
            DropdownItem[] items = new DropdownItem[CaveChoices.Length];
            items[0] = DropdownItem.Option("None (the surface)");
            for (int i = 1; i < CaveChoices.Length; i++)
                items[i] = DropdownItem.Option(WorldEvents.CaveLabel(CaveChoices[i]) ?? CaveChoices[i]);
            return items;
        }

        private float DrawCave(float y, float cw, Segment s)
        {
            // One list, opened in place under its row (T-0774).
            ListLabel(new Rect(0, y, 74, 20), CaveText, _caveDd);
            int at = Array.IndexOf(CaveChoices, s.Cave ?? "");
            _caveDd.Configure(false);
            _caveDd.SetItems(CaveItems);
            _caveDd.MaxWidth = cw - 90f;
            int p = _caveDd.Draw(new Rect(0, y - 2, cw, 24), at, s.Cave ?? "");
            if (p >= 0 && p < CaveChoices.Length && !string.Equals(s.Cave ?? "", CaveChoices[p]))
            {
                s.Cave = CaveChoices[p];
                Ctx.Log.LogInfo("Practice: cave picked - " + (p == 0 ? "none" : CaveChoices[p]) + " on '" + s.Name + "'.");
                Touch();
            }
            y += _caveDd.Height + 4f;
            if (!ReferenceEquals(_caveLabelFor, s.Cave))
            {
                _caveLabelFor = s.Cave;
                _caveLabel.text = string.IsNullOrEmpty(s.Cave) ? "Here sets it where you stand." : "Go tells the game you are in it.";
            }
            y += UiText.DrawDim(80, y, cw - 90, _caveLabel) + 6f;
            return y;
        }

        private static readonly GUIContent CaveText = new GUIContent("Cave");
        private static readonly GUIContent GroupText = new GUIContent("Group");

        // The spot's group (its category): one list of the groups the spots use; typed letters
        // narrow it (T-0774, mock T-0712-practice.html new2: TAB COMPLETE / ENTER KEEP): Enter
        // keeps the letters - an existing group when they are its name, any case, else a new
        // group - unless a row was lit by the arrows or the mouse; Tab completes the letters to
        // the lit group; letters taken back to nothing and Enter move the spot to the default group
        // (SegmentFormat.DefaultGroup, where a spot saved with none loads).
        private readonly Dropdown _groupDd = new Dropdown();
        private DropdownItem[] _groupItems = new DropdownItem[0];
        private readonly List<string> _groupNames = new List<string>();
        private int _groupsFor = -1;

        private float DrawGroup(float y, float cw, Segment s)
        {
            if (_groupsFor != _library.All.Count || _groupDd.IsOpen == false && _groupsDirty) BuildGroups();
            ListLabel(new Rect(0, y, 74, 20), GroupText, _groupDd);
            _groupDd.Configure(false);
            _groupDd.FreeText = true;
            _groupDd.FreeTextHint = "Enter makes a new group";
            _groupDd.SetItems(_groupItems);
            _groupDd.MaxWidth = cw - 90f;
            int at = -1;
            for (int i = 0; i < _groupNames.Count; i++) if (SegmentLibrary.SameCategory(_groupNames[i], s.Category)) { at = i; break; }
            int p = _groupDd.Draw(new Rect(0, y - 2, cw, 24), at, s.Category ?? "");
            string typed = _groupDd.TakeTyped();
            string to = p >= 0 && p < _groupNames.Count ? _groupNames[p] : typed;
            bool made = typed != null && typed.Length > 0;
            // letters that are an existing group's name (any case) keep that group's own spelling
            if (made)
                for (int i = 0; i < _groupNames.Count; i++)
                    if (SegmentLibrary.SameCategory(_groupNames[i], typed)) { to = _groupNames[i]; made = false; break; }
            // cleared: the group a spot saved with none loads into, never a blank heading
            if (to != null && to.Length == 0) to = SegmentFormat.DefaultGroup;
            if (to != null && !SegmentLibrary.SameCategory(to, s.Category))
            {
                s.Category = to;
                _groupsDirty = true;
                Ctx.Log.LogInfo("Practice: group picked - '" + to + "'" + (made ? " (new)" : "") + " on '" + s.Name + "'.");
                Touch();
            }
            return y + _groupDd.Height + 2f;
        }

        private bool _groupsDirty;

        private void BuildGroups()
        {
            _groupsFor = _library.All.Count;
            _groupsDirty = false;
            _groupNames.Clear();
            for (int i = 0; i < _library.All.Count; i++)
            {
                string c = _library.All[i].Category;
                if (string.IsNullOrEmpty(c) || SegmentLibrary.IsCommunity(_library.All[i])) continue;
                bool seen = false;
                for (int k = 0; k < _groupNames.Count && !seen; k++) seen = SegmentLibrary.SameCategory(_groupNames[k], c);
                if (!seen) _groupNames.Add(c.Trim());
            }
            _groupItems = new DropdownItem[_groupNames.Count];
            for (int i = 0; i < _groupNames.Count; i++) _groupItems[i] = DropdownItem.Option(_groupNames[i]);
        }

        // A list's label: the menu's yellow while its list is open (T-0774).
        private static void ListLabel(Rect r, GUIContent label, Dropdown dd)
        {
            Color was = GUI.color;
            Color c = dd.LabelTint(was);
            GUI.color = new Color(c.r, c.g, c.b, was.a);
            WinPx.Label(r, label);
            GUI.color = was;
        }

        private void ToggleTimed(Segment s, bool on)
        {
            if (on)
            {
                // Both ends default to where you stand, so a fresh segment is
                // immediately coherent rather than pointing at world origin.
                if (!s.Start.IsSet) s.Start = ZoneHere();
                if (!s.End.IsSet) s.End = ZoneHere();
            }
            else
            {
                s.Start = new Trigger();
                s.End = new Trigger();
                s.Checkpoints.Clear();
                s.CheckpointNames.Clear();
                s.CheckpointHidden.Clear();
            }

            Touch();
            RebuildVisible();
        }

        // ------------------------------------------------------------------
        /// What a trigger's kind says, under its editor row: its fields (the zone's place, the item's
        /// list and amount, the event's list). Rows from x0; returns the new y.
        private float DrawTriggerBody(float y, float w, float x0, ref Trigger t, int slot)
        {
            switch (t.Kind)
            {
                case TriggerKind.Zone:
                    {
                        // A polygon's position is its middle: typing one or
                        // Here moves the whole outline (and sets its height).
                        bool poly = t.Shape == ZoneShape.Polygon;
                        Vector3 typed;
                        if (CoordsField(new Rect(x0, y - 1, w - x0 - 70f, 20), slot, 0, t.Position, true, out typed))
                        {
                            if (poly) MovePolygon(ref t, typed);
                            else t.Position = typed;
                            Touch();
                        }

                        if (WinPx.Button(new Rect(w - 64f, y - 2f, 58f, 22f), "Here"))
                        {
                            Vector3 p;
                            if (TryPlayerPosition(out p))
                            {
                                if (poly) MovePolygon(ref t, p);
                                else t.Position = p;
                                if (t.Shape == ZoneShape.Box) t.Yaw = PlayerYaw();
                                Touch();
                            }
                        }
                        y += 24f;

                        if (poly) y = PolygonFields(y, w, x0, ref t, slot);
                        else if (t.Shape == ZoneShape.Box) y = BoxFields(y, w, x0, ref t, slot);
                        else y = SphereFields(y, w, x0, ref t, slot);
                        break;
                    }

                case TriggerKind.Item:
                    y = ItemFields(y, w, x0, ref t, slot);
                    break;

                case TriggerKind.Event:
                    {
                        // One dropdown of every known event under its group's
                        // heading, with a filter line (T-0512): the names are
                        // ids and a typo would never fire, so a name not in
                        // the list is not accepted (author, 2026-12-12). A
                        // stored name the list lacks still shows, with its
                        // description under it, until another is picked.
                        Dropdown dd = EventDropdown(slot);
                        int at = EventIndex(t.EventName);
                        dd.MaxWidth = w - x0 - 6f;
                        int p = dd.Draw(new Rect(x0, y - 2f, w - x0, 24f), at, string.IsNullOrEmpty(t.EventName) ? "pick an event" : t.EventName);
                        if (p >= 0 && _evNames != null && p < _evNames.Length && _evNames[p] != null && t.EventName != _evNames[p])
                        {
                            t.EventName = _evNames[p];
                            Ctx.Log.LogInfo("Practice: event picked - " + t.EventName + " (" + (slot == -2 ? "start" : slot == -3 ? "end" : "checkpoint " + (slot + 1)) + ")" +
                                            (_selected != null ? " on '" + _selected.Name + "'" : "") + ".");
                            Touch();
                        }
                        y += dd.Height + 4f;
                        if (at < 0) y += UiText.DrawDim(x0, y, w - x0 - 6f, EventLabel(t.EventName)) + 2f;
                        // The clock from the first input (maks): already an event.
                        if (slot == -2 && !string.Equals(t.EventName, WorldEvents.FirstInput, StringComparison.OrdinalIgnoreCase))
                            y += UiText.Note(x0, y, w - x0 - 6f, FirstInputHint) + 2f;
                        break;
                    }

                case TriggerKind.Manual:
                    WinPx.Label(new Rect(x0, y, w - x0 - 6f, 20), "only fires on the hotkey", _dimStyle);
                    y += 22f;
                    break;

                default:
                    WinPx.Label(new Rect(x0, y, w - x0 - 6f, 20), "not set - pick a kind above", _dimStyle);
                    y += 22f;
                    break;
            }

            return y + 6f;
        }

        // The event picker's groups. Built once; a group that reads the
        // game (clothing, structures, items, story) is rebuilt every few
        // seconds until the game has it (empty at the title screen).
        private static readonly string[] EventGroupNames =
        {
            "Endgame", "Starts", "Caves", "Clothing", "Passengers", "Autosplit",
            "Rides, rope", "Building", "Crafting", "Eat, drink", "Fights", "Story, sleep",
        };
        private const int GroupCaves = 2, GroupClothing = 3, GroupPassengers = 4, GroupRides = 6,
                          GroupBuilding = 7, GroupCrafting = 8, GroupEating = 9, GroupFights = 10, GroupStory = 11;
        private static readonly string[][] EventGroups = new string[EventGroupNames.Length][];
        private static readonly float[] EventGroupRetryAt = new float[EventGroupNames.Length];
        private const float EventGroupRetry = 5f;
        private static InventoryReader _eventItems;

        private static string[] EventGroup(int g)
        {
            string[] list = EventGroups[g];
            float retry = EventGroupRetryAt[g];
            if (list != null && (retry <= 0f || Time.unscaledTime < retry)) return list;

            bool complete = true;
            switch (g)
            {
                case 1: list = new[] { WorldEvents.HoldInteract, WorldEvents.FirstInput }; break;
                case GroupCaves: list = WorldEvents.CaveEvents(); break;
                case GroupClothing: list = WorldEvents.ClothingEvents(); complete = list.Length > 0; break;
                case GroupPassengers: list = WorldEvents.PassengerEvents(); break;
                case 5: list = new[] { Segment.AutoSplitEvent }; break;
                case GroupRides: list = Join(new[] { WorldEvents.RopeGrab, WorldEvents.RopeLeave }, BusEvents.RideEvents()); break;
                case GroupBuilding:
                    {
                        string[] s = AuditWatch.StructureNames();
                        complete = s.Length > 0;
                        list = BusEvents.Group(BusEvents.Built, s, BusEvents.TreeCut);
                        break;
                    }
                case GroupCrafting:
                case GroupEating:
                    list = BusEvents.Group(g == GroupCrafting ? BusEvents.Crafted : BusEvents.Used, ItemNames(out complete));
                    break;
                case GroupFights: list = BusEvents.FightEvents(); break;
                case GroupStory:
                    {
                        string[] s = AuditWatch.StoryNames();
                        complete = s.Length > 0;
                        list = BusEvents.Group(BusEvents.Story, s, BusEvents.Slept);
                        break;
                    }
                default: list = Join(GameEvents.RouteOrder, new[] { BusEvents.EndgameEnter, BusEvents.EndgameLeave }); break;
            }
            if (list.Length == 0) list = new[] { WorldEvents.Clothing + "-1" };
            EventGroups[g] = list;
            EventGroupRetryAt[g] = complete ? 0f : Time.unscaledTime + EventGroupRetry;
            return list;
        }

        private static string[] Join(string[] a, string[] b)
        {
            string[] all = new string[a.Length + b.Length];
            Array.Copy(a, all, a.Length);
            Array.Copy(b, 0, all, a.Length, b.Length);
            return all;
        }

        // The item database's names (crafted-<item>, used-<item>); empty
        // until it is readable.
        private static string[] ItemNames(out bool complete)
        {
            complete = false;
            try
            {
                if (_eventItems == null || !_eventItems.CatalogReady) return new string[0];
                IList<ItemInfo> catalog = _eventItems.Catalog;
                string[] names = new string[catalog.Count];
                for (int i = 0; i < names.Length; i++) names[i] = catalog[i].Name;
                complete = true;
                return names;
            }
            catch (Exception) { return new string[0]; }
        }

        // --- the event dropdown (T-0512) ------------------------------------------
        // Every group's heading and its events, shown by their words (only the
        // shown words match the filter, never the ids). Rebuilt when a group's
        // list changes (the item groups fill in once the game has them).
        private readonly Dictionary<int, Dropdown> _eventDds = new Dictionary<int, Dropdown>();
        private readonly string[][] _evFrom = new string[EventGroupNames.Length][];
        private DropdownItem[] _evItems;
        private string[] _evNames;   // per item: its event id, null for a heading
        private readonly Dictionary<string, int> _evIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        // No taken flags (SetTaken): an event another checkpoint of the spot uses stays offered,
        // since an event can fire more than once (I-0197).
        private Dropdown EventDropdown(int slot)
        {
            Dropdown dd;
            if (!_eventDds.TryGetValue(slot, out dd)) { dd = new Dropdown(); dd.Configure(false); _eventDds[slot] = dd; }
            RefreshEventItems();
            dd.SetItems(_evItems);
            return dd;
        }

        private void RefreshEventItems()
        {
            // A group still waiting for the game hands back a new array every few seconds,
            // mostly the same names: rebuild (and reset an open list) only when a name changed.
            bool same = _evItems != null;
            for (int g = 0; g < EventGroupNames.Length; g++)
            {
                string[] list = EventGroup(g);
                if (ReferenceEquals(list, _evFrom[g])) continue;
                if (same && SameNames(list, _evFrom[g])) { _evFrom[g] = list; continue; }
                same = false;
            }
            if (same) return;
            List<DropdownItem> items = new List<DropdownItem>();
            List<string> names = new List<string>();
            _evIndex.Clear();
            for (int g = 0; g < EventGroupNames.Length; g++)
            {
                string[] list = EventGroup(g);
                _evFrom[g] = list;
                items.Add(DropdownItem.Group(EventGroupNames[g]));
                names.Add(null);
                for (int i = 0; i < list.Length; i++)
                {
                    if (string.IsNullOrEmpty(list[i]) || _evIndex.ContainsKey(list[i])) continue;
                    _evIndex[list[i]] = items.Count;
                    items.Add(DropdownItem.Option(GameEvents.LabelFor(list[i]) ?? list[i]));
                    names.Add(list[i]);
                }
            }
            _evItems = items.ToArray();
            _evNames = names.ToArray();
        }

        private static bool SameNames(string[] a, string[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
            return true;
        }

        private int EventIndex(string name)
        {
            int at;
            return !string.IsNullOrEmpty(name) && _evIndex.TryGetValue(name, out at) ? at : -1;
        }

        // Labels are cached per name: OnGUI runs several times a frame and
        // LabelFor builds a string for keycard-door-<id>.
        private readonly Dictionary<string, GUIContent> _eventLabels = new Dictionary<string, GUIContent>();
        private static readonly GUIContent PickEventLabel = new GUIContent("pick an event from the list");
        private static readonly GUIContent FirstInputHint = new GUIContent(
            "Tip: Starts -> first-input starts the clock on the first button or move after a restart.");

        private GUIContent EventLabel(string name)
        {
            if (string.IsNullOrEmpty(name)) return PickEventLabel;

            GUIContent label;
            if (_eventLabels.TryGetValue(name, out label)) return label;

            label = new GUIContent(name.IndexOf('|') >= 0 ? EitherLabel(name)
                                   : GameEvents.LabelFor(name) ?? "unknown event - this will never fire");
            _eventLabels[name] = label;
            return label;
        }

        // "hold-interact|first-input": any of them.
        private static string EitherLabel(string name)
        {
            string[] parts = name.Split('|');
            System.Text.StringBuilder sb = new System.Text.StringBuilder("Any of: ");
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i].Trim();
                if (i > 0) sb.Append(" / ");
                sb.Append(GameEvents.LabelFor(p) ?? ("'" + p + "' (unknown)"));
            }
            return sb.ToString();
        }

        private float SphereFields(float y, float w, float x0, ref Trigger t, int slot)
        {
            WinPx.Label(new Rect(x0, y, 110f, 20), MetresLabel(slot, 1, "radius", t.Radius));

            // Written only when dragged: the slider shows a default for a
            // zero size and clamps to its range, and writing that back
            // marked an entry edited just for being looked at.
            float sliderX = x0 + 114f;
            float shown = Mathf.Clamp(t.Radius <= 0f ? DefaultRadius : t.Radius, 0.5f, 25f);
            float r = WinPx.HorizontalSlider(new Rect(sliderX, y + 6f, w - sliderX - 6f, 18f), shown, 0.5f, 25f);
            if (!Mathf.Approximately(r, shown)) { t.Radius = r; Touch(); }

            return y + 26f;
        }

        private float BoxFields(float y, float w, float x0, ref Trigger t, int slot)
        {
            Vector3 e = t.Extents;
            if (e.x <= 0f && e.y <= 0f && e.z <= 0f) e = new Vector3(3f, 3f, 3f);

            // Written only when dragged (see SphereFields).
            Vector3 shown = new Vector3(Mathf.Clamp(e.x, 0.5f, 30f), Mathf.Clamp(e.y, 0.5f, 30f), Mathf.Clamp(e.z, 0.5f, 30f));
            e = shown;

            // Shown as full size because "width 6m" is what a player can
            // pace out; extents are the half-size the maths wants.
            e.x = ExtentSlider(y, w, x0, slot, 2, "width", e.x);
            y += 24f;
            e.y = ExtentSlider(y, w, x0, slot, 3, "height", e.y);
            y += 24f;
            e.z = ExtentSlider(y, w, x0, slot, 4, "depth", e.z);
            y += 24f;

            if (e != shown) { t.Extents = e; Touch(); }

            // The turn: Here / switching to box set it from your facing;
            // this fine-tunes. Depth runs along it.
            WinPx.Label(new Rect(x0, y, 110f, 20), DegreesLabel(slot, 6, "turn", t.Yaw));
            float sliderX = x0 + 114f;
            float yaw = WinPx.HorizontalSlider(new Rect(sliderX, y + 6f, w - sliderX - 6f, 18f), t.Yaw, 0f, 359f);
            if (Mathf.Abs(yaw - t.Yaw) > 0.01f) { t.Yaw = TriggerParser.NormalizeYaw(Mathf.Round(yaw)); Touch(); }
            y += 26f;
            return y;
        }

        // --- polygon zones ----------------------------------------------------
        private static readonly GUIContent PolygonHint = new GUIContent(
            "Fires inside the outline, within the height around the middle (the position above; " +
            "Here there moves the whole shape). Add a point at each corner, in order around the area.");

        private float PolygonFields(float y, float w, float x0, ref Trigger t, int slot)
        {
            // Height, as a box's: the full size shown, the half kept.
            // Written only when dragged (see SphereFields).
            float shown = Mathf.Clamp(t.Extents.y <= 0f ? 3f : t.Extents.y, 0.5f, 30f);
            float h = ExtentSlider(y, w, x0, slot, 3, "height", shown);
            if (!Mathf.Approximately(h, shown)) { t.Extents = new Vector3(t.Extents.x, h, t.Extents.z); Touch(); }
            y += 26f;

            Vector2[] pts = t.Points;
            int n = pts != null ? pts.Length : 0;
            for (int i = 0; i < n; i++)
            {
                WinPx.Label(new Rect(x0, y, 34f, 20), PointName(i));

                Vector2 typed;
                if (PointField(new Rect(x0 + 36f, y - 1, w - x0 - 36f - 100f, 20), slot, i, pts[i], out typed))
                {
                    t.Points = ZonePolygon.WithPoint(pts, i, typed);
                    ZonePolygon.Recentre(ref t);
                    Touch();
                }

                if (WinPx.Button(new Rect(w - 92f, y - 2f, 54f, 22f), "Here"))
                {
                    Vector3 p;
                    if (TryPlayerPosition(out p))
                    {
                        t.Points = ZonePolygon.WithPoint(pts, i, new Vector2(p.x, p.z));
                        ZonePolygon.Recentre(ref t);
                        Touch();
                    }
                }

                // Three points is the least an outline can have.
                bool was = GUI.enabled;
                GUI.enabled = was && n > 3;
                bool remove = WinPx.Button(new Rect(w - 34f, y - 2f, 26f, 22f), "x");
                GUI.enabled = was;
                y += 24f;
                if (remove)
                {
                    t.Points = ZonePolygon.Removed(pts, i);
                    ZonePolygon.Recentre(ref t);
                    Touch();
                    break;
                }
            }

            if (WinPx.Button(new Rect(x0, y - 2f, 130f, 22f), "Add point here"))
            {
                Vector3 p;
                if (TryPlayerPosition(out p))
                {
                    t.Points = ZonePolygon.Added(t.Points, new Vector2(p.x, p.z));
                    ZonePolygon.Recentre(ref t);
                    Touch();
                }
            }
            y += 26f;

            y += UiText.Note(x0, y, w - x0 - 6f, PolygonHint) + 2f;
            return y;
        }

        /// Moves a polygon so its middle is at `to` (x / z), its height
        /// centred on to.y - the outline's shape kept.
        private static void MovePolygon(ref Trigger t, Vector3 to)
        {
            t.Points = ZonePolygon.Translated(t.Points, to.x - t.Position.x, to.z - t.Position.z);
            t.Position = new Vector3(t.Position.x, to.y, t.Position.z);
            ZonePolygon.Recentre(ref t);
        }

        private readonly List<string> _pointNames = new List<string>();

        private string PointName(int i)
        {
            while (_pointNames.Count <= i) _pointNames.Add("p" + (_pointNames.Count + 1));
            return _pointNames[i];
        }

        private float ExtentSlider(float y, float w, float x0, int slot, int field, string label, float value)
        {
            WinPx.Label(new Rect(x0, y, 110f, 20), MetresLabel(slot, field, label, value * 2f));

            float sliderX = x0 + 114f;
            return WinPx.HorizontalSlider(new Rect(sliderX, y + 6f, w - sliderX - 6f, 18f),
                                        value, 0.5f, 30f);
        }

        // Item triggers search by NAME, because nobody knows item ids.
        private float ItemFields(float y, float w, float x0, ref Trigger t, int slot)
        {
            // The item: one list of the game's items, typed letters narrowing it (T-0774).
            _itemChoices.Refresh(Ctx.Inventory);
            Dropdown dd = ItemDropdown(slot);
            int at = _itemChoices.IndexOf(t.ItemId);
            int p = dd.Draw(new Rect(x0, y - 2f, w - x0, 24f), at, t.ItemId > 0 ? ItemLabel(slot, t.ItemId).text : "pick an item");
            if (p >= 0 && p < _itemChoices.Ids.Length && _itemChoices.Ids[p] != t.ItemId)
            {
                t.ItemId = _itemChoices.Ids[p];
                Ctx.Log.LogInfo("Practice: item picked - " + t.ItemId + " (" + (slot == -2 ? "start" : slot == -3 ? "end" : "checkpoint " + (slot + 1)) + ")" +
                                (_selected != null ? " on '" + _selected.Name + "'" : "") + ".");
                Touch();
            }
            y += dd.Height + 4f;
            if (_itemChoices.Items.Length == 0)
            {
                // the catalogue never loaded: said, not an empty list (an empty search once looked the same)
                string st = Ctx.Inventory.CatalogStatus;
                if (!ReferenceEquals(st, _catalogStatusFor)) { _catalogStatusFor = st; _noMatchesLabel.text = "The item list is not read yet (" + st + ")."; }
                y += UiText.DrawDim(x0, y, w - x0 - 6f, _noMatchesLabel) + 2f;
            }

            if (WinPx.Button(new Rect(x0, y - 2f, 44f, 22f), Trigger.OpText(t.Compare)))
            {
                t.Compare = (Comparison)(((int)t.Compare + 1) % 3);
                Touch();
            }

            string amtText = WinPx.TextField(new Rect(x0 + 50f, y - 2f, 50f, 22f), AmountText(slot, t.Amount));
            if (!ReferenceEquals(amtText, AmountText(slot, t.Amount)))
            {
                _amountText[slot] = amtText;
                int parsedAmt;
                if (int.TryParse(amtText, out parsedAmt) && parsedAmt != t.Amount) { t.Amount = parsedAmt; Touch(); }
            }

            bool rel = UiKit.Toggle(new Rect(x0 + 108f, y, 100f, 20), t.Relative, " relative");
            if (rel != t.Relative) { t.Relative = rel; Touch(); }
            y += 24f;

            WinPx.Label(new Rect(x0, y, w - x0 - 6f, 20),
                      t.Relative
                          ? "fires after gaining this many MORE than at the start"
                          : "fires when the total held crosses this",
                      _dimStyle);
            y += 22f;
            return y + 4f;
        }

        // The item lists, one per trigger slot (-2 start, -3 end, else a checkpoint).
        private readonly ItemChoices _itemChoices = new ItemChoices();
        private readonly Dictionary<int, Dropdown> _itemDds = new Dictionary<int, Dropdown>();
        private string _catalogStatusFor;

        private Dropdown ItemDropdown(int slot)
        {
            Dropdown dd;
            if (!_itemDds.TryGetValue(slot, out dd)) { dd = new Dropdown(); dd.Configure(false); dd.Tight = true; _itemDds[slot] = dd; }   // the game's items (T-0863)
            dd.SetItems(_itemChoices.Items);
            return dd;
        }

        /// Changes a trigger's kind (a zone's shape too): a zone keeps its place and facing when only the
        /// shape changes, a trigger that was not a zone has no place yet (author, 2026-11-28, T-0486).
        private void ChangeKind(ref Trigger t, TriggerKind kind, ZoneShape shape)
        {
            // Zone -> box -> poly changes the shape only: the place
            // and facing stay, Here moves it (author, 2026-11-28,
            // T-0486). A trigger that was not a zone has no place yet.
            bool wasZone = t.Kind == TriggerKind.Zone;
            t.Kind = kind;

            if (kind == TriggerKind.Zone)
            {
                t.Shape = shape;

                Vector3 p;
                if (!wasZone && TryPlayerPosition(out p)) t.Position = p;

                if (shape == ZoneShape.Sphere && t.Radius <= 0f) t.Radius = DefaultRadius;
                if (shape == ZoneShape.Box && t.Extents.x <= 0f)
                    t.Extents = new Vector3(3f, 3f, 3f);
                // A new box faces the way you look (runners).
                if (shape == ZoneShape.Box && !wasZone) t.Yaw = PlayerYaw();
                if (shape == ZoneShape.Polygon)
                {
                    if (t.Extents.y <= 0f) t.Extents = new Vector3(t.Extents.x, 3f, t.Extents.z);
                    // An outline kept from before moves here whole;
                    // a new one starts as a 6 m square facing your way,
                    // or the zone's own way when it was one (T-0486).
                    if (t.Points != null && t.Points.Length >= 3)
                    {
                        Vector2 c = ZonePolygon.Centre(t.Points);
                        t.Points = ZonePolygon.Translated(t.Points, t.Position.x - c.x, t.Position.z - c.y);
                    }
                    else t.Points = ZonePolygon.Square(t.Position.x, t.Position.z, 3f, wasZone ? t.Yaw : PlayerYaw());
                    ZonePolygon.Recentre(ref t);
                }
            }
            Touch();
        }

        // ------------------------------------------------------------------
        /// A spot here, named; selected, written by the autosave. Null when the player is not found.
        private Segment CreateNew(string name)
        {
            Segment s = NewFromHere(name);
            if (s == null) return null;

            _library.Add(s);
            _selected = s;
            RebuildVisible();
            Touch();
            return s;
        }

        private void Duplicate()
        {
            Segment src = _selected;
            Segment s = new Segment();

            s.Id = NewId();   // a copy is a fork: its own times
            s.Name = src.Name + " (copy)";
            s.Category = SegmentLibrary.IsCommunity(src) ? SegmentFormat.DefaultGroup : src.Category;
            s.Notes = src.Notes;
            // A full run's copy restarts and is never On the site (T-0762 stage 3). From a
            // game save it is a practice spot over a copy of the save, restored by the
            // practice restore rather than the game's own load (no category, so no run
            // start), marked `copyof`; a new-game start has no
            // way to restart without its category (a plain spot only teleports), so that
            // copy keeps the category and stays a full run, which the Edit frame never
            // offers On the site either.
            bool srcFull = !SegmentLibrary.IsCommunity(src) && !string.IsNullOrEmpty(src.RunCategory) && IsRunSpot(src);
            SpotStart.MarkCopy(s, src, srcFull);
            s.NewGameDifficulty = src.NewGameDifficulty;
            s.NewGameSpawn = src.NewGameSpawn;
            s.HasSpawn = src.HasSpawn;
            s.SpawnPosition = src.SpawnPosition;
            s.SpawnYaw = src.SpawnYaw;
            s.SpawnPitch = src.SpawnPitch;
            s.Cave = src.Cave;
            s.StartRestoreWithLoad = src.StartRestoreWithLoad;
            s.KeepLoaded = src.KeepLoaded;
            s.Start = src.Start;
            s.End = src.End;
            s.Checkpoints.AddRange(src.Checkpoints);
            s.CheckpointNames.AddRange(src.CheckpointNames);
            s.CheckpointHidden.AddRange(src.CheckpointHidden);
            s.EndName = src.EndName;
            s.AutoSplit.AddRange(src.AutoSplit);

            // Copies land in the user's own file, never back in a shared set.
            s.SourceFile = SegmentLibrary.UserFileName;

            // The start state comes along (a community spot is mostly its
            // start state); same file, same hash - the same route.
            string copied = "";
            if (_savestates != null && _savestates.HasStartState(src))
            {
                try
                {
                    string error = _savestates.WriteStartStateText(s, _savestates.ReadStartStateText(src));
                    if (error == null) s.StartState = src.StartState;
                    else copied = "Start not copied: " + error + ".";
                }
                catch (Exception ex) { copied = "Start not copied: " + ex.Message + "."; }
            }

            _library.Add(s);
            _selected = s;
            RebuildVisible();
            Touch();
            _status = copied;   // the copy is the picked row; only a start that did not come is said (T-1068)
        }

        /// The ids of every entry that is not a community one - a pack
        /// never shadows these.
        public HashSet<string> OwnIds()
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < _library.All.Count; i++)
                if (!SegmentLibrary.IsCommunity(_library.All[i])) ids.Add(_library.All[i].Id);
            return ids;
        }

        /// The runner's own (not community) entry with this id, or null.
        public Segment OwnById(string id)
        {
            for (int i = 0; i < _library.All.Count; i++)
            {
                Segment s = _library.All[i];
                if (!SegmentLibrary.IsCommunity(s) && string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase)) return s;
            }
            return null;
        }

        /// The runner's own spot from the website (T-0265 / T-0218): into
        /// their own list under its id - editable; their uploads on it
        /// change the site's copy - replacing their entry with that id when
        /// there is one (in its file; its attempts stay, they go by the id).
        /// Written at once and selected; an error text, or null.
        public string TakeOwnFromWebsite(Segment incoming)
        {
            Segment mine = OwnById(incoming.Id);
            string file = mine != null && !string.IsNullOrEmpty(mine.SourceFile) ? mine.SourceFile : SegmentLibrary.UserFileName;
            if (mine != null)
            {
                if (ReferenceEquals(_current, mine)) _current = null;
                if (ReferenceEquals(_selected, mine)) _selected = null;
                _library.Remove(mine);
                _unsaved.Remove(mine);
                ForgetReplaced(mine);
            }
            incoming.SourceFile = file;
            _library.Add(incoming);
            bool saved = WriteFile(file);
            _selected = incoming;
            RebuildVisible();
            return saved ? null : "writing " + file + " failed - see the log";
        }

        /// An entry replaced by another object of the same id (website
        /// take-back, Import's Replace?): what held the old object lets go -
        /// the share and delete-from-site targets, and the armed run
        /// (PracticeRunModule drops its segment, so a run finished next
        /// does not upload the OLD route over the site's copy).
        private void ForgetReplaced(Segment old)
        {
            if (ReferenceEquals(_shareFor, old)) _shareFor = null;
            try { if (OnSpotDeleted != null) OnSpotDeleted(old); }
            catch (Exception ex) { Ctx.Log.LogWarning("Practice: clearing a replaced spot failed: " + ex.Message); }
        }

        /// The website spots' file changed (an Add / a Check now): reload only
        /// that file and re-point what referred to its old objects (see Reload).
        public void ReloadCommunity()
        {
            string selectedId = SegmentLibrary.IsCommunity(_selected) ? _selected.Id : null;
            string currentId = SegmentLibrary.IsCommunity(_current) ? _current.Id : null;
            _library.ReloadFile(SiteSpots.SegmentFile);
            if (selectedId != null) _selected = _library.ById(selectedId);
            if (currentId != null) _current = _library.ById(currentId);
            RebuildVisible();
        }

        private void Delete()
        {
            string file = _selected.SourceFile;

            if (ReferenceEquals(_current, _selected)) _current = null;

            Segment gone = _selected;
            _library.Remove(_selected);
            _unsaved.Remove(_selected);
            _selected = null;
            if (ReferenceEquals(_shareFor, gone)) _shareFor = null;
            try { if (OnSpotDeleted != null) OnSpotDeleted(gone); }
            catch (Exception ex) { Ctx.Log.LogWarning("Practice: clearing a deleted spot failed: " + ex.Message); }

            // Written straight through: a delete that only existed in memory
            // would reappear on reload and look like a bug.
            bool written = WriteFile(file);
            // its saved data goes with it (author, 2026-12-17, T-0840): attempts, recordings, golds, unfinished runs
            int files = SharesData(gone) ? 0 : _attempts.DeleteFolder(gone.Id);
            // the row is gone; only what did not go is said (T-1068)
            _status = !written ? "Delete not saved."
                    : files < 0 ? "Some of its attempts could not be deleted." : "";
            // Here only (author, 2026-10-09, T-0265): the website copy stays
            // until Share -> Delete from the website; the owner can add it
            // back from Import -> Website spots.
            Ctx.Log.LogInfo("Practice: deleted '" + gone.Id + "' here" + (written ? "" : " (the file was not written)") +
                            (files > 0 ? ", " + files + " saved file(s) removed" : files < 0 ? ", its saved files not all removed" : "") +
                            "; any website copy stays.");
        }

        /// Another spot in the list has the same id, so the saved-runs folder (by id) is shared:
        /// a delete then leaves it (T-0840).
        private bool SharesData(Segment s)
        {
            int n = 0;
            for (int i = 0; i < _library.All.Count; i++)
                if (string.Equals(_library.All[i].Id, s.Id, StringComparison.OrdinalIgnoreCase)) n++;
            return n > (_library.All.Contains(s) ? 1 : 0);
        }

        /// Why an entry cannot be exported / submitted: spots autosave, so it
        /// is either held back (invalid) or its write failed.
        private static string NotSavedWhy(Segment s)
        {
            return !s.IsValid ? NeedsZones : SpotNotSaved;
        }
        private const string NeedsZones = "Not saved: needs a spawn, or a start and an end.";
        private const string StillLoading = "Still busy.";
        private const string NoSpawn = "No spawn point.";
        private const string NoGame = "Load a game first.";

        /// The autosave (T-0217): the files of every unsaved entry, once the
        /// edits pause. Quiet when it works - it is not a runner's action,
        /// the edits were - and only a failure takes the status line. An
        /// entry that cannot be saved holds back its own file only.
        private void Autosave()
        {
            _autosave.Clear();
            if (_unsaved.Count == 0) return;

            List<string> files = new List<string>();
            List<string> held = new List<string>();
            Segment invalid = null;
            for (int i = 0; i < _unsaved.Count; i++)
            {
                Segment u = _unsaved[i];
                if (!_library.IsIdAvailable(u.Id, u)) FreshId(u);
                string f = string.IsNullOrEmpty(u.SourceFile) ? SegmentLibrary.UserFileName : u.SourceFile;
                if (!u.IsValid) { invalid = u; AddOnce(held, f); }
                else AddOnce(files, f);
            }

            // Named before the write empties the list: the log says which
            // entries changed (a rename shows as its new name).
            System.Text.StringBuilder names = new System.Text.StringBuilder();
            for (int i = 0; i < _unsaved.Count; i++)
                if (!ContainsFile(held, _unsaved[i].SourceFile))
                    names.Append(names.Length > 0 ? ", '" : "'").Append(_unsaved[i].Name).Append('\'');

            List<string> written = new List<string>();
            bool ok = true;
            for (int i = 0; i < files.Count; i++)
            {
                if (ContainsFile(held, files[i])) continue;
                if (WriteFile(files[i])) written.Add(files[i]);
                else ok = false;
            }

            if (written.Count > 0)
                Ctx.Log.LogInfo("Practice: autosaved " + names + " to " + string.Join(", ", written.ToArray()) + ".");

            // Held back: said once per entry, not on every Select / Export / Submit.
            List<string> heldIds = new List<string>();
            for (int i = 0; i < _unsaved.Count; i++)
                if (!_unsaved[i].IsValid) heldIds.Add(_unsaved[i].Id);
            _heldReport.Keep(heldIds);

            if (ok) _autosaveFails = 0;
            if (!ok)
            {
                _status = PracticeMock.AutosaveFailedPrefix + " (" + _unsaved.Count + " unsaved). Retrying.";
                if (++_autosaveFails < MaxAutosaveRetries)
                    _autosave.Edit(Time.realtimeSinceStartup);   // tries again after the quiet time
            }
            else if (invalid != null && _heldReport.First(invalid.Id))
            {
                _status = "'" + invalid.Name + "' not saved: needs a spawn, or a start and an end.";
                Ctx.Log.LogInfo("Practice: autosave held back " + string.Join(", ", held.ToArray()) + " - '" + invalid.Id + "' needs a spawn, or a start and an end.");
            }
        }

        /// Writes now what the autosave is waiting to write.
        private void FlushAutosave()
        {
            if (_autosave.Pending || _unsaved.Count > 0) Autosave();
        }

        private static bool ContainsFile(List<string> files, string file)
        {
            if (string.IsNullOrEmpty(file)) file = SegmentLibrary.UserFileName;
            for (int i = 0; i < files.Count; i++)
                if (string.Equals(files[i], file, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static void AddOnce(List<string> files, string file)
        {
            if (!ContainsFile(files, file)) files.Add(file);
        }

        /// A new entry's key (author, 2026-09-26: hidden from runners).
        /// Random, so two players' entries never share one by accident -
        /// the same id means the same original (an import, a community
        /// pack), and its times compare. Which times compare within an id
        /// is still the route fingerprint (zones + start state).
        private string NewId()
        {
            for (int i = 0; i < 10; i++)
            {
                string id = "s-" + Guid.NewGuid().ToString("N").Substring(0, 12);
                if (_library.IsIdAvailable(id, null)) return id;
            }
            return "s-" + Guid.NewGuid().ToString("N");
        }

        private void FreshId(Segment s)
        {
            string old = s.Id;
            s.Id = NewId();
            Ctx.Log.LogInfo("Practice: '" + s.Name + "' had the id '" + old + "' of another entry - now '" + s.Id + "'.");
        }

        private static string Slug(string text)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder(text.Length);

            for (int i = 0; i < text.Length; i++)
            {
                char c = char.ToLowerInvariant(text[i]);

                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
            }

            string slug = sb.ToString().Trim('-');
            return slug.Length == 0 ? "unnamed" : slug;
        }

        private static readonly bool ZoneEditorShown = true;   // T-0492 (the "Edit zones in the world" button)
        private ZoneEditorModule _zoneEditor;
        private readonly GUIContent _zoneEditorNote = new GUIContent("");

        /// The zone editor's segment is still this library's (a Reload
        /// rebuilds every entry; a delete drops it).
        public bool Holds(Segment s)
        {
            if (s == null) return false;
            IList<Segment> all = _library.All;
            for (int i = 0; i < all.Count; i++)
                if (ReferenceEquals(all[i], s)) return true;
            return false;
        }

        /// A zone the zone editor placed or removed: saved and shown as an
        /// edit in this tab would be (the armed run re-arms on the change).
        public void EditedByZoneEditor(Segment s)
        {
            Touch(s);
            RebuildVisible();
        }

        private void Touch() { Touch(_selected); }

        private void Touch(Segment s)
        {
            if (s == null || SegmentLibrary.IsCommunity(s)) return;

            // Anything holding this segment - a run armed against its
            // start zone - can see that it changed underneath them.
            s.Revision++;
            _autosaveFails = 0;
            _autosave.Edit(Time.realtimeSinceStartup);

            if (_unsaved.Contains(s)) return;
            _unsaved.Add(s);
            RebuildLabels();
        }

        /// Switching never loses an edit, so it is never refused - it only
        /// says what was left unsaved, where the click was.
        private void Select(Segment entry)
        {
            Segment left = _selected;
            // The entry left behind is written now, not a second later.
            FlushAutosave();
            bool leftUnsaved = left != null && _unsaved.Contains(left);

            _selected = entry;
            _status = "";

            // Selection was invisible in the log, so a stuck list could
            // not be told from a click that never arrived.
            Ctx.Log.LogInfo("Practice: selected '" + entry.Id + "'" +
                            (leftUnsaved ? ", '" + left.Id + "' left unsaved" : "") +
                            " (" + _unsaved.Count + " unsaved).");
        }

        /// Every write goes through here. SaveFile writes every entry of
        /// that file, unsaved edits included, so all of them are saved now.
        private bool WriteFile(string file)
        {
            if (string.IsNullOrEmpty(file)) file = SegmentLibrary.UserFileName;
            if (!_library.SaveFile(file)) return false;

            for (int i = _unsaved.Count - 1; i >= 0; i--)
                if (string.Equals(_unsaved[i].SourceFile, file, StringComparison.OrdinalIgnoreCase))
                    _unsaved.RemoveAt(i);

            RebuildVisible();
            return true;
        }

        // --- start state (a savestate restored on every restart) -----------
        // The Start row of EDIT (PracticeModule.Edit.cs) takes SAVE HERE; what is left of the old
        // block sits under EDIT's MORE band: delete, restart, how it loads, keep loaded.
        private float DrawStartStateMore(float y, float cw, Segment s)
        {
            if (_savestates == null) return y;
            WinPx.Label(new Rect(0, y, 74, 20), "Start state");
            GUI.enabled = Live && !_savestates.Busy && _savestates.HasStartState(s);
            if (WinPx.Button(new Rect(80, y - 2, 70, 22), "Delete")) DeleteStartState(s);
            GUI.enabled = Live;
            y += 26f;

            // A two-button switch: the active mode shows pressed at a glance.
            WinPx.Label(new Rect(80, y, 70, 20), "Restore by");
            bool quick = UiKit.Toggle(new Rect(152, y - 2, 100, 22), !s.StartRestoreWithLoad, "Quick load", GUI.skin.button);
            bool full = UiKit.Toggle(new Rect(256, y - 2, 100, 22), s.StartRestoreWithLoad, "Full load", GUI.skin.button);
            if (quick && s.StartRestoreWithLoad) { s.StartRestoreWithLoad = false; Touch(); }
            else if (full && !s.StartRestoreWithLoad) { s.StartRestoreWithLoad = true; Touch(); }
            y += 26f;
            y += UiText.Note(80, y, cw - 90, s.StartRestoreWithLoad ? FullLoadHint : QuickLoadHint);
            // Only with a start state to keep (it does nothing without one).
            if (_savestates.HasStartState(s))
            {
                bool keep = WinPx.Toggle(new Rect(80, y, 200, 20), s.KeepLoaded, "Keep loaded");
                if (keep != s.KeepLoaded)
                {
                    s.KeepLoaded = keep;
                    if (!keep) _keep.Drop("keep loaded was turned off");
                    Ctx.Log.LogInfo("Practice: '" + s.Id + "' keep loaded " + (keep ? "on" : "off") + ".");
                    Touch();
                }
                y += 22f;
                y += UiText.Note(80, y, cw - 90, KeepLoadedHint);
            }
            y += 6f;
            return y;
        }

        private void StartStatus(string text)
        {
            _startStatusLabel.text = text ?? "";
        }

        private void RefreshStartStateLabel(Segment s)
        {
            _startStateFor = s;
            _startStateForId = s.Id;
            _startStateLabel.text = _savestates != null ? _savestates.DescribeStartState(s) : "";
        }

        // SAVE HERE: asks first when it replaces a start state or retires recorded times (one confirm
        // box, T-0762 stage 2), then captures.
        private void CaptureStartState(Segment s)
        {
            if (!_library.IsIdAvailable(s.Id, s)) FreshId(s);   // the start state is named after it

            // A capture over an existing start state replaces it (maks: one
            // click lost a good one), and a new start state is a new route:
            // times recorded from the old one are retired (author,
            // 2026-09-23) - so say both first.
            string replaces = _savestates.HasStartState(s)
                ? "" : null;   // the title asks it; the box only adds what else goes (T-1068)
            string warning = RetireWarning(s);
            if (replaces != null || warning != null)
            {
                Segment ask = s;
                Ask(replaces != null ? "Replace the start?" : "Save the start here?",
                    warning ?? "", replaces != null ? "Replace" : "Save",
                    delegate { CaptureStartNow(ask); });
                return;
            }
            CaptureStartNow(s);
        }

        // The state includes where you stand, so the spawn moves here too -
        // a restart then restores and teleports to the same place.
        private void CaptureStartNow(Segment s)
        {
            if (!ReferenceEquals(s, _selected) && !_library.All.Contains(s)) return;   // deleted since the ask
            SetSpawnHere(s);

            // F7 restarts the CURRENT spot. Capturing on the editor's entry
            // left another spot current, so F7 teleported there as if no
            // start state existed (author, v0.21.0). Capturing is choosing.
            _current = s;
            _keep.Drop("a new start state was captured");
            StartStatus("");
            Ctx.Log.LogInfo("Practice: start state of '" + s.Id + "' saved here.");
            _savestates.CaptureStartState(s, delegate(string error)
            {
                RefreshStartStateLabel(s);
                if (error != null) { StartStatus("Not saved: " + error); return; }

                Touch(s);
                StartStatus(SaveStartStateChange(s));   // the Start row's word changes; only a failure is said (T-1068)
            });
        }

        /// Null when nothing would be retired.
        private string RetireWarning(Segment s)
        {
            int n = _attempts.CountOnRoute(s.Id, s.RouteFingerprint());
            if (n == 0) return null;
            return n + (n == 1 ? " time leaves" : " times leave") + " the comparisons.";
        }

        // The .fosave is already written or gone, so the segment's note of
        // which state it expects is written straight through too - left
        // unsaved, a reload would pair the new state with the old times.
        /// Null when the spot's file was written; else the one thing to say.
        private string SaveStartStateChange(Segment s)
        {
            if (!s.IsValid) return NotSavedWhy(s);
            if (!WriteFile(s.SourceFile)) return SpotNotSaved;
            return null;
        }
        private const string SpotNotSaved = "Spot not saved.";

        private void DeleteStartState(Segment s)
        {
            string warning = RetireWarning(s);
            Segment ask = s;
            Ask("Delete the start?", "Restarts then only teleport." + (warning != null ? " " + warning : ""), "Delete", delegate
            {
                string error = _savestates.DeleteStartState(ask);
                RefreshStartStateLabel(ask);
                if (error != null) { StartStatus("Not deleted: " + error); return; }

                Touch(ask);
                Ctx.Log.LogInfo("Practice: start state of '" + ask.Id + "' deleted.");
                StartStatus(SaveStartStateChange(ask));
            });
        }

        /// The runner exports and uploads name: Runs' identity (the runner
        /// id, the name set there or the Steam name); no id and the Steam
        /// name if that module is missing.
        private void OwnRunner(out string id, out string name)
        {
            id = _upload != null && _upload.RunnerIdNow != null ? _upload.RunnerIdNow() : null;
            name = _upload != null && _upload.RunnerNameNow != null ? _upload.RunnerNameNow() : RunnerIdentity.SteamName();
            if (id == null) id = "";
            if (name == null) name = "";
        }

        /// The runner's id before the move to a random one (T-0478), or null.
        private string PreviousRunner()
        {
            return _upload != null && _upload.PreviousRunnerIdNow != null ? _upload.PreviousRunnerIdNow() : null;
        }

        // --- the selected spot on the website (T-0495) ----------------------
        private readonly GUIContent _siteStatus = new GUIContent("");
        private float _siteNext;
        private int _siteSavedRuns, _siteUploadedSeen;
        private float _siteCountNext;

        /// The status line under the Share buttons, rebuilt once a second
        /// (a folder listing and a string - never per frame).
        private void RefreshSiteStatus(Segment s)
        {
            if (_community != null) _community.WebEnsureFresh();
            if (Time.unscaledTime < _siteNext) return;
            _siteNext = Time.unscaledTime + 1f;
            if (Time.unscaledTime >= _siteCountNext)
            {
                _siteCountNext = Time.unscaledTime + 5f;
                _siteSavedRuns = _attempts.CountFiles(s.Id);   // a new attempt shows within 5 s
            }
            if (_upload.UploadedCount != _siteUploadedSeen)
            {
                _siteUploadedSeen = _upload.UploadedCount;
                if (_community != null) _community.WebInvalidate();
            }
            string id, name;
            OwnRunner(out id, out name);
            _sitePending = _upload.PendingFor(s.Id);
            string text = SpotUploadStatus.Text(s.Id.Length > 0, s.IsTimed, _upload.SendOn, _upload.TokenRefused,
                _community != null && _community.WebListKnown, _community != null ? _community.WebSpotById(s.Id) : null,
                id, _sitePending, _siteSavedRuns);
            if (_siteStatus.text != text) _siteStatus.text = text;
        }

        /// Queues every saved run of the selected spot that is the runner's
        /// own (named, as an export does) for the website.
        private void UploadSaved(Segment s)
        {
            FlushAutosave();
            if (_unsaved.Contains(s) || !s.IsValid) { _shareStatus.text = !s.IsValid ? "Not sent: needs a spawn, or a start and an end." : SpotNotSaved; return; }
            string id, name;
            OwnRunner(out id, out name);
            string previous = PreviousRunner();
            List<string> texts = _attempts.RunTexts(s.Id);
            List<string> mine = new List<string>(texts.Count);
            for (int i = 0; i < texts.Count; i++)
                if (AttemptOwners.IsOwn(AttemptOwners.RunnerIdOf(texts[i]), id, previous))
                    mine.Add(AttemptFormat.WithRunner(AttemptOwners.Restamp(texts[i], previous, id), id, name));
            _shareFor = s; _shareForId = s.Id;
            string said = _upload.EnqueueSavedFor(s, mine);
            _shareStatus.text = char.ToUpper(said[0]) + said.Substring(1) + ".";
            _sitePending = _upload.PendingFor(s.Id);
            _shareQueued = _sitePending > 0 ? _shareStatus.text : null;   // a refusal queued nothing and stays
            _siteNext = 0f;
            _siteCountNext = 0f;
        }

        private static readonly GUIContent NotYourSpotText = new GUIContent("A website spot: only its owner can remove it from the website.");
        private const string DeleteSitePrompt = "The spot and all its runs there. The local spot stays.";

        /// Takes the runner's own spot off the website (its runs too), after
        /// the confirm box. The site refuses another
        /// runner's spot and one other runners have times on.
        private void DeleteFromSite(Segment s)
        {
            Segment ask = s;
            Ask("Take it off the website?", DeleteSitePrompt, "Delete", delegate
            {
                _shareFor = ask; _shareForId = null;
                _upload.DeleteFromSite(ask, delegate(string text)
                {
                    if (_shareFor == null || ReferenceEquals(_shareFor, ask)) { _shareFor = ask; _shareForId = null; _shareStatus.text = text; }
                    if (_community != null) { _community.WebInvalidate(); _siteNext = 0f; }   // the tick follows the website's list at once (T-1068)
                });
            });
        }

        private void SetSpawnHere(Segment s)
        {
            Vector3 p;
            if (!TryPlayerPosition(out p)) { _status = NoGame; return; }

            s.SpawnPosition = p;
            s.SpawnYaw = Ctx.Player.Transform.eulerAngles.y;
            s.SpawnPitch = Ctx.Bridge.GetLookPitch();
            s.HasSpawn = true;
            s.Cave = Ctx.Bridge.CurrentCaveId();
            Touch();
        }

        private Trigger ZoneHere()
        {
            Trigger t = new Trigger();
            // A new trigger is a box facing the way you look (author,
            // 2026-11-28, T-0486); the radius is kept for a switch to zone.
            t.Kind = TriggerKind.Zone;
            t.Shape = ZoneShape.Box;
            t.Radius = DefaultRadius;
            t.Extents = new Vector3(3f, 3f, 3f);
            t.Yaw = PlayerYaw();

            Vector3 p;
            if (TryPlayerPosition(out p)) t.Position = p;
            return t;
        }

        private bool TryPlayerPosition(out Vector3 p)
        {
            if (Ctx.Player.Found) { p = Ctx.Player.Transform.position; return true; }
            p = Vector3.zero;
            return false;
        }

        // --- labels ------------------------------------------------------
        // Numbers the editor shows, formatted only when they change: doing
        // it inline allocated on every OnGUI pass, several times a frame.
        // Keyed by trigger slot (-2 start, -3 end, >= 0 checkpoint, -4 the
        // spawn) and field.
        private const int SpawnSlot = -4;

        private sealed class NumLabel
        {
            public bool Set;
            public Vector3 Value;
            public readonly GUIContent Content = new GUIContent("");
        }

        private readonly Dictionary<int, NumLabel> _numLabels = new Dictionary<int, NumLabel>();
        private readonly Dictionary<int, string> _amountText = new Dictionary<int, string>();
        private readonly List<string> _checkNames = new List<string>();
        private readonly GUIContent _noMatchesLabel = new GUIContent("");

        private NumLabel Num(int slot, int field, Vector3 value, out bool changed)
        {
            int key = (slot + 8) * 8 + field;
            NumLabel l;
            if (!_numLabels.TryGetValue(key, out l)) _numLabels[key] = l = new NumLabel();
            changed = !l.Set || l.Value != value;
            l.Set = true;
            l.Value = value;
            return l;
        }

        // Coordinates as text fields (maks, 2026-09-26: selectable to copy,
        // and editable). The text is cached per slot / field and rebuilt
        // only when the value changes from outside (Here, a reload), so a
        // half-typed value is never overwritten and OnGUI allocates
        // nothing while nothing changes.
        private sealed class CoordField
        {
            public bool Set;
            public Vector3 Value;
            public string Text = "";
            public bool Bad;
        }

        private readonly Dictionary<int, CoordField> _coordFields = new Dictionary<int, CoordField>();

        /// True, with the value in `typed`, when the runner typed a new
        /// valid position. `editable` false: selectable (to copy) only.
        private bool CoordsField(Rect r, int slot, int field, Vector3 v, bool editable, out Vector3 typed)
        {
            typed = v;
            int key = (slot + 8) * 8 + field;
            CoordField f;
            if (!_coordFields.TryGetValue(key, out f)) _coordFields[key] = f = new CoordField();
            if (!f.Set || f.Value != v)
            {
                f.Set = true;
                f.Value = v;
                f.Text = CoordsText(v);
                f.Bad = false;
            }

            Color before = GUI.color;
            if (f.Bad) GUI.color = new Color(1f, 0.55f, 0.55f);
            string text = WinPx.TextField(r, f.Text);
            GUI.color = before;
            if (ReferenceEquals(text, f.Text) || text == f.Text) return false;
            if (!editable) return false;   // the text stays as it was

            // Anything but a number's characters never reaches the box;
            // red is left for an incomplete value (two numbers).
            // A space or comma after a complete value is dropped too
            // (author, v0.24.83: it marked the spot as changed).
            text = TriggerParser.TidyCoords(TriggerParser.FilterCoords(text));
            if (text == f.Text) return false;
            f.Text = text;
            Vector3 p;
            if (!TriggerParser.ParseCoords(text, out p)) { f.Bad = true; return false; }
            f.Bad = false;
            // The same position typed differently ("3.0" for "3.00") is no
            // change - nothing to save.
            if (p == f.Value) return false;
            f.Value = p;
            typed = p;
            return true;
        }

        // A polygon point's "x z" text, cached as CoordsField's is: keyed by
        // trigger slot and point index.
        private readonly Dictionary<int, CoordField> _pointFields = new Dictionary<int, CoordField>();

        /// True, with the value in `typed`, when the runner typed a new
        /// valid point.
        private bool PointField(Rect r, int slot, int index, Vector2 v, out Vector2 typed)
        {
            typed = v;
            int key = (slot + 8) * 1024 + index;
            Vector3 v3 = new Vector3(v.x, 0f, v.y);
            CoordField f;
            if (!_pointFields.TryGetValue(key, out f)) _pointFields[key] = f = new CoordField();
            if (!f.Set || f.Value != v3)
            {
                f.Set = true;
                f.Value = v3;
                f.Text = TriggerParser.Num(v.x) + " " + TriggerParser.Num(v.y);
                f.Bad = false;
            }

            Color before = GUI.color;
            if (f.Bad) GUI.color = new Color(1f, 0.55f, 0.55f);
            string text = WinPx.TextField(r, f.Text);
            GUI.color = before;
            if (ReferenceEquals(text, f.Text) || text == f.Text) return false;

            text = TriggerParser.TidyPoint(TriggerParser.FilterCoords(text));
            if (text == f.Text) return false;
            f.Text = text;
            Vector2 p;
            if (!TriggerParser.ParsePoint(text, out p)) { f.Bad = true; return false; }
            f.Bad = false;
            Vector3 p3 = new Vector3(p.x, 0f, p.y);
            if (p3 == f.Value) return false;
            f.Value = p3;
            typed = p;
            return true;
        }

        /// "x y z", two decimals - as the segment file and the bridge's tp
        /// write it, so a copied value pastes into either.
        private static string CoordsText(Vector3 v)
        {
            return TriggerParser.Num(v.x) + " " + TriggerParser.Num(v.y) + " " + TriggerParser.Num(v.z);
        }

        /// `name` must be the same text every call for a given slot/field.
        private GUIContent DegreesLabel(int slot, int field, string name, float degrees)
        {
            bool changed;
            NumLabel l = Num(slot, field, new Vector3(degrees, 0f, 0f), out changed);
            if (changed) l.Content.text = name + " " + degrees.ToString("F0") + " deg";
            return l.Content;
        }

        /// The player's heading, as a box's Yaw.
        private float PlayerYaw()
        {
            return Ctx.Player.Found ? TriggerParser.NormalizeYaw(Mathf.Round(Ctx.Player.Transform.eulerAngles.y)) : 0f;
        }

        /// `name` must be the same text every call for a given slot/field.
        private GUIContent MetresLabel(int slot, int field, string name, float metres)
        {
            bool changed;
            NumLabel l = Num(slot, field, new Vector3(metres, 0f, 0f), out changed);
            if (changed) l.Content.text = name + " " + metres.ToString("F1") + "m";
            return l.Content;
        }

        // The item's name arrives once the catalogue loads, so it is part
        // of what is compared.
        private GUIContent ItemLabel(int slot, int itemId)
        {
            string name = Ctx.Inventory.NameForId(itemId);
            bool changed;
            NumLabel l = Num(slot, 5, new Vector3(itemId, name != null ? 1f : 0f, 0f), out changed);
            if (changed) l.Content.text = "item " + itemId + (name != null ? "  -  " + ItemWords.Say(name) : "");   // runner words (T-0863)
            return l.Content;
        }

        private string AmountText(int slot, int amount)
        {
            string text;
            int parsed;
            if (_amountText.TryGetValue(slot, out text) &&
                (!int.TryParse(text, out parsed) || parsed == amount))
                return text;   // what was typed, even half-typed
            _amountText[slot] = text = amount.ToString();
            return text;
        }

        private string CheckName(int i)
        {
            while (_checkNames.Count <= i) _checkNames.Add("Check " + (_checkNames.Count + 1));
            return _checkNames[i];
        }

        private float Field(float y, float w, string label, ref string value)
        {
            WinPx.Label(new Rect(0, y, 74, 20), label);

            string edited = WinPx.TextField(new Rect(80, y - 2, w - 90, 22), value ?? "");
            if (edited != value) { value = edited; Touch(); }

            return y + 26f;
        }
    }
}
