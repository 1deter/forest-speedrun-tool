using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The splits table (v0.24.146; author, 2026-09-27): LiveSplit's view of
    // a timed segment, on the game screen and in the Runs tab, built from
    // this runner's attempts on the current route (Data/SplitTable).
    //
    // - One comparison drives everything: the Runs tab's "Compare to"
    //   (best, last, average, best segments) - the table, the delta, the
    //   ghost and the lines (best segments races the PB's line: it is no
    //   single attempt). Cycle it with the (unbound) comparison key.
    // - Every LiveSplit column and summary line, each toggleable (author:
    //   "all of the above, and anything missing from livesplit").
    // - Stats are built before a run and kept through it, so a gold is
    //   judged against the golds before this run, as LiveSplit does.
    // - Text is rebuilt in Tick (10 Hz), never in OnGUI.
    // ------------------------------------------------------------------
    public sealed partial class RunTimerModule : IHudElement
    {
        private enum Col { Delta, SplitTime, SegmentTime, SegmentDelta, BestSegment, TimeSave, Lrt }
        private const int ColCount = 7;
        private static readonly string[] ColTitles = { "Delta", "Split time", "Segment", "Seg +/-", "Best seg", "Save", "LRT" };
        private static readonly string[] ColOptions =
        {
            "Delta", "Split time", "Segment time", "Segment delta", "Best segment", "Possible time save",
            "Load-removed split time (LRT)"
        };

        private enum Line { Previous, SumOfBest, BestPossible, Pace, Save, Pb, Attempts, PbChance, Playtime }
        private const int LineCount = 9;
        private static readonly string[] LineOptions =
        {
            "Previous segment", "Sum of best", "Best possible time", "Current pace", "Possible time save", "Personal best", "Attempts",
            "PB chance", "Total playtime"
        };

        private ConfigEntry<bool> _splitsPanel, _timerInPanel;
        private ConfigEntry<float> _panelX, _panelY, _panelWidth, _panelOpacity, _compactOpacity;
        private ConfigEntry<bool> _opacityMoved;
        private ConfigEntry<int> _panelRows;
        // T-0742 (mock T-0712-timer rev 3c): the look, column headings, the three colours.
        private ConfigEntry<string> _lookCfg, _aheadCfg, _behindCfg, _goldCfg;
        private ConfigEntry<bool> _headingsCfg, _clockColourCfg, _liveDeltaCfg;
        private ConfigEntry<string> _clockOrderCfg;
        public ConfigEntry<int> TimeDecimals { get; private set; }
        public ConfigEntry<int> DeltaDecimals { get; private set; }
        /// The deltas' decimal places as drawn: the times' while Delta decimals is cut (T-0849).
        public int DeltaPlaces { get { return TimerLayout.DeltaDecimalsOffered ? DeltaDecimals.Value : TimeDecimals.Value; } }
        private readonly ConfigEntry<bool>[] _cols = new ConfigEntry<bool>[ColCount];
        private readonly ConfigEntry<bool>[] _lines2 = new ConfigEntry<bool>[LineCount];
        private ConfigEntry<string> _runnerName, _localRunnerId;

        /// The stats and this run's split times (the results panel, the line
        /// marks and the checkpoint states read them).
        public SplitStats Stats { get; private set; }
        public float[] Times { get; private set; }
        private float[] _watchTimes = new float[0];   // the watched run's splits so far (replay bar)
        // The timer's load seconds when each row was reached (NaN = not
        // reached / unknown): the LRT column, the attempt's SplitLoads.
        public float[] LoadsAt { get; private set; }
        private SplitRow[] _rowsData = new SplitRow[0];
        private SplitSummary _summary;
        private bool _splitsDirty = true;
        private float _nextSplitText;

        // PB chance and total playtime (v0.24.204, Data/RunHistory). The
        // unfinished runs of the loaded segment (every route), the finished
        // ones' time on every route, and PB chance's pool, rebuilt on start,
        // split, finish and reset as LiveSplit's component is.
        public List<UnfinishedAttempt> Unfinished { get; private set; }
        public float PlayedFinished { get; private set; }
        private Attempt _recordedUnfinished;
        private bool _pbChanceDirty = true;
        private readonly List<HistoryRun> _history = new List<HistoryRun>();
        private readonly System.Random _pbRandom = new System.Random();
        private float[] _notStarted = new float[0];
        private long _playtimeShown = -1;

        // Cached text: row r, column c -> _cells[r * ColCount + c].
        private readonly List<GUIContent> _rowNames = new List<GUIContent>();
        // What each row draws: its name, cut with "..." to its column (T-0779),
        // cut again only when the name, the column or the text size changes.
        private readonly List<GUIContent> _rowShown = new List<GUIContent>();
        private readonly List<CutMemo> _rowCuts = new List<CutMemo>();
        private System.Func<string, float> _nameWidth;
        private readonly GUIContent _nameMeasure = new GUIContent("");
        private readonly List<GUIContent> _cells = new List<GUIContent>();
        private SplitColour[] _rowColours = new SplitColour[0];
        private bool[] _rowCurrent = new bool[0];
        private readonly GUIContent[] _lineLabels = new GUIContent[LineCount];
        private readonly GUIContent[] _lineValues = new GUIContent[LineCount];
        private readonly GUIContent[] _colTitles = new GUIContent[ColCount];
        private readonly GUIContent[] _lineOptionText = new GUIContent[LineCount];
        // The header (T-0742): the category, the comparison under it, n / total.
        private readonly GUIContent _catTitle = new GUIContent("");
        private readonly GUIContent _vsText = new GUIContent("");
        private readonly GUIContent _countText = new GUIContent("");
        private int _focusRow, _countFocus = -1, _countRows = -1;
        private bool[] _rowReached = new bool[0];
        private string[] _rowNameFrom = new string[0];
        private readonly GUIContent _panelSizeText = new GUIContent("");
        private readonly GUIContent _opacityText = new GUIContent("");
        private int _opacityShown = -1, _sizeShownW = -1, _sizeShownRows = -1;
        private readonly GUIContent _noSteamHint = new GUIContent(
            "Steam was not found - type the name the times should carry.");

        // Dragging the panel: only in Edit HUD, T-0317 (the cursor is
        // free then). The position is kept here while dragging and written
        // to the config once, on release - a config write per mouse event
        // would rewrite the file dozens of times a second.
        private bool _dragging;
        private Vector2 _dragOffset;
        private float _dragX, _dragY;

        // Resizing in Edit HUD mode (HandleResize): 1 right edge, 2 rows,
        // 4 left edge, 3 / 6 a corner.
        // The live size is kept here and written once, on release.
        private int _resizeMode;
        private Vector2 _resizeStart;
        private float _resizeStartW, _resizeStartX, _resizeStartY, _resizeX, _resizeY, _liveW;
        private bool _resizeDocked;
        private int _resizeStartRows, _liveRows;

        // The runner field: one text box, pre-filled with the Steam name
        // (author, 2026-09-27: one field, the name already typed). Filled
        // from Tick when the field is first drawn; null = not filled yet.
        private string _runnerEdit;
        private string _steamName;
        private bool _runnerFill;

        // A config write saves the whole file (86 ms measured, bridge
        // 2026-09-27): the slider and the name field would hitch on every
        // step / keystroke. They hold their value here and write once,
        // half a second after the last change (FlushSplitSettings, Tick).
        private float _opacityNow = -1f;       // < 0 = the config's value
        private string _pendingName;           // null = nothing to write
        private bool _opacityPending;
        private ConfigEntry<float> _opacityFor;   // the entry the held value belongs to: a look change does not carry it over
        private float _writeAt;

        /// The look's own backdrop: the compact list has one (0 until set), the panel and the clock share one (T-1073).
        private ConfigEntry<float> OpacityEntry { get { return Look == TimerLook.Compact ? _compactOpacity : _panelOpacity; } }

        public float Opacity
        {
            get
            {
                ConfigEntry<float> e = OpacityEntry;
                return _opacityNow >= 0f && ReferenceEquals(_opacityFor, e) ? _opacityNow : e.Value;
            }
        }

        /// The Lrt column is shown (the results panel's load line starts from it).
        public bool LrtColumnOn { get { return _cols[(int)Col.Lrt].Value; } }

        // A column the timer draws: ticked and still offered (the possible time save column is gone, T-0782).
        private bool ColShown(int c) { return _cols[c].Value && TimerLayout.ColumnOffered(c); }

        // The show / hide key (T-0748): the splits panel's own switch, as
        // Edit HUD's, while a run or spot is timed; in untimed play it steps
        // the free timer (T-0749): start, stop, hide.
        private void ToggleTimerShown()
        {
            if (!AutoTiming)
            {
                Free.Cycle();
                Ctx.Log.LogInfo("Free timer: " + FreeWord() + " by the show / hide key.");
                return;
            }
            if (_splitsPanel == null) return;
            _splitsPanel.Value = !_splitsPanel.Value;
            Ctx.Log.LogInfo("Splits panel: " + (_splitsPanel.Value ? "shown" : "hidden") + " by the show / hide key.");
        }

        /// The runner name as Settings > General shows it; null until it is read (the next frame).
        public string RunnerNameShown
        {
            get { if (_runnerEdit == null) _runnerFill = true; return _runnerEdit; }
        }

        /// A name typed in Settings > General: kept as the field kept it (the Steam name or nothing is stored as "").
        public void SetRunnerName(string typed)
        {
            if (typed == null || typed == _runnerEdit) return;
            _runnerEdit = typed;
            string t = typed.Trim();
            _pendingName = t.Length == 0 || t == _steamName ? "" : t;
            _writeAt = Time.unscaledTime + 0.5f;
        }

        private void WriteOpacity()
        {
            _opacityPending = false;
            _opacityFor.Value = _opacityNow;
            _opacityNow = -1f;
        }

        private void FlushSplitSettings()
        {
            if ((!_opacityPending && _pendingName == null) || Time.unscaledTime < _writeAt) return;
            if (_opacityPending) WriteOpacity();
            if (_pendingName != null) { _runnerName.Value = _pendingName; _pendingName = null; }
        }
        // The table's texts by what they were made from (RefreshSplits).
        private readonly TextMemo _cellText = new TextMemo();
        private readonly TextMemo _lineText = new TextMemo();
        private string _titleFor, _titleVs, _previousFor;
        private int _titleFrom = -1;
        private bool _titleHasCompare;
        private bool _previousLive;
        private int _attemptsLineStarted = -1, _attemptsLineCount = -1;
        private int _shownRows;

        /// The cell / name / title styles and the delta colours, shared with
        /// the results panel, the replay bar and the line marks.
        public readonly SplitStyles Styles = new SplitStyles();

        private void InitSplits(ModuleContext ctx)
        {
            ConfigFile c = ctx.Config;
            _splitsPanel = c.Bind("Splits", "Panel", true, "Show the splits panel on the game screen while a timed segment is current.");
            _panelX = c.Bind("Splits", "PanelX", -1f, "Panel position from the left, in pixels (-1 = against the right edge).");
            _panelY = c.Bind("Splits", "PanelY", 40f, "Panel position from the top, in pixels.");
            _panelWidth = c.Bind("Splits", "PanelWidth", 430f, "Panel width in pixels.");
            _panelRows = c.Bind("Splits", "PanelRows", TimerLayout.DefaultShown,
                "Splits shown at a time: the rows follow the current split, the last split pinned under them.");
            Times = new float[0];
            LoadsAt = new float[0];
            Unfinished = new List<UnfinishedAttempt>();
            TimeDecimals = c.Bind("Splits", "TimeDecimals", 2, "Decimal places for split times (0-3). Attempts always save milliseconds.");
            DeltaDecimals = c.Bind("Splits", "DeltaDecimals", 2, "Decimal places for deltas (0-3). The live delta keeps one. Not read while Edit HUD has one Decimals (T-0849): the deltas take TimeDecimals.");
            // The own pick of Compare to is kept across launches (the practice file's tab shares the entry);
            // a board run is not: it is never written, a launch starts on the saved own pick.
            _compareCfg = c.Bind("Runs", "CompareTo", "Best",
                "The comparison picked in the Runs tab: Best, Last, Average or BestSegments.");
            Reference savedCmp;
            if (RunsBoard.ParseOwnKind(_compareCfg.Value, out savedCmp)) { ReferenceKind = savedCmp; _prevOwn = savedCmp; }
            _panelOpacity = c.Bind("Splits", "PanelOpacity", TimerLayout.DefaultOpacity, "Opacity of the panel's background, 0 (none) to 1 (solid). The text stays solid.");
            _compactOpacity = c.Bind("Splits", "CompactOpacity", TimerLayout.DefaultCompactOpacity, "Opacity of the compact look's background, 0 (none) to 1 (solid).");
            // 62% was the default until T-0893 (86%, the author's decision of 2026-12-16): a value still on it moves once.
            ConfigEntry<bool> opacityMoved = c.Bind("Splits", "PanelOpacityMoved", false,
                "Set once the panel backdrop's old default (62%) was moved to the new one (86%); leave it.");
            float nextOpacity = TimerLayout.MoveOldOpacity(_panelOpacity.Value, opacityMoved.Value);
            _opacityMoved = opacityMoved;   // set by HudWidgets once the profile files moved too (RegisterSplitsProfile)
            if (nextOpacity != _panelOpacity.Value)
            {
                _panelOpacity.Value = nextOpacity;
                ctx.Log.LogInfo("Splits: the panel backdrop moved from the old default 62% to " + Mathf.RoundToInt(nextOpacity * 100f) + "%.");
            }
            _timerInPanel = c.Bind("Splits", "TimerInPanel", true,
                "The run timer inside the splits panel, as in LiveSplit (false: on its own - the HUD's Run timer value). Not read while cut to the mock (T-0849): the clock stays in the panel.");
            bool[] colDefaults = TimerLayout.ColumnDefaults;
            for (int i = 0; i < ColCount; i++)
            {
                _cols[i] = c.Bind("Splits", "Column" + (Col)i, colDefaults[i], "Splits column: " + ColOptions[i] + ".");
                _colTitles[i] = new GUIContent(ColTitles[i].ToUpperInvariant());
            }
            // The lean default (author, 2026-12-13): no summary line until ticked.
            bool[] lineDefaults = TimerLayout.LineDefaults;
            for (int i = 0; i < LineCount; i++)
            {
                _lines2[i] = c.Bind("Splits", "Show" + (Line)i, lineDefaults[i], "Splits summary line: " + LineOptions[i] + ".");
                _lineLabels[i] = new GUIContent(LineOptions[i].ToUpperInvariant());
                _lineValues[i] = new GUIContent("");
                _lineOptionText[i] = new GUIContent(LineOptions[i]);
            }
            _lookCfg = c.Bind("Splits", "Look", "Panel",
                "The timer's look: Panel (its backdrop is PanelOpacity, 0 for none), Compact (a right-aligned list, its backdrop is CompactOpacity) or ClockOnly.");
            if (TimerLayout.WasTransparent(_lookCfg.Value))
            {
                _lookCfg.Value = TimerLayout.LookNames[(int)TimerLook.Panel];
                _panelOpacity.Value = 0f;
                ctx.Log.LogInfo("Splits: the Transparent timer is now the panel with its backdrop at 0%.");
            }
            _headingsCfg = c.Bind("Splits", "ColumnHeadings", false, "Headings over the timer's columns.");
            _clockColourCfg = c.Bind("Splits", "ClockColoured", false,
                "The clock coloured ahead / behind as LiveSplit's (T-0336); off: white, as the T-0712 mock (the deltas carry it). Not read while cut to the mock (T-0849).");
            _liveDeltaCfg = c.Bind("Splits", "LiveDelta", true,
                "The current split's delta follows the player's place on the comparison's recorded path (personal best, last run, a runner's run): ahead or behind right now, a dash off the path. Off: the running delta shows once behind, as LiveSplit's.");
            _aheadCfg = c.Bind("Splits", "ColourAhead", HudTrend.Format(SplitColours.DefaultAhead), "Timer and finish screen: ahead of the comparison (#RRGGBB).");
            _behindCfg = c.Bind("Splits", "ColourBehind", HudTrend.Format(SplitColours.DefaultBehind), "Timer and finish screen: behind the comparison (#RRGGBB).");
            _goldCfg = c.Bind("Splits", "ColourGold", HudTrend.Format(SplitColours.DefaultGold), "Timer and finish screen: a best segment (#RRGGBB).");
            RegisterSplitsProfile();
            // T-0743: what sits under the clock is one list in the runner's order.
            _clockOrderCfg = c.Bind("Splits", "UnderTheClock", "",
                "The order under the timer's clock: summary lines (L:Name) and HUD values placed in the timer (V:Key), comma-separated. Empty = the lines, then the values.");
            Host.Hud.Widgets.RegisterProfileEntry(_clockOrderCfg, SplitsOptionApplier(_clockOrderCfg));
            Host.Hud.Widgets.AddElement(this);
            DeclareEditRows(ctx.Settings);
            _runnerName = c.Bind("Runs", "RunnerName", "", "The runner name on recorded attempts. Empty = the Steam name.");
            _localRunnerId = c.Bind("Runs", "LocalRunnerId", "", "The runner id on the website: random, made once, not tied to the Steam account.");
        }

        // Everything Edit HUD sets up for the panel belongs to the HUD profile
        // (T-0019, author 2026-10-11): its switch, place, size, columns, lines,
        // decimals and background. The cached ones rebuild when a profile
        // switches them.
        private void RegisterSplitsProfile()
        {
            HudWidgets profiles = Host.Hud.Widgets;
            // the profile files hold the backdrop too and put it back on load: they move first, then the flag is set (T-0893)
            profiles.RegisterProfileMigration("Splits.PanelOpacity", TimerLayout.MoveOldOpacityText, _opacityMoved);
            profiles.RegisterProfileEntry(_splitsPanel, null);
            profiles.RegisterProfileEntry(_timerInPanel, SplitsOptionApplier(_timerInPanel));
            profiles.RegisterProfileEntry(_panelX, null, ProfileUnit.X);
            profiles.RegisterProfileEntry(_panelY, null, ProfileUnit.Y);
            profiles.RegisterProfileEntry(_panelWidth, null, ProfileUnit.Size);
            profiles.RegisterProfileEntry(_panelRows, null);
            for (int i = 0; i < ColCount; i++) profiles.RegisterProfileEntry(_cols[i], SplitsOptionApplier(_cols[i]));
            for (int i = 0; i < LineCount; i++) profiles.RegisterProfileEntry(_lines2[i], SplitsOptionApplier(_lines2[i]));
            profiles.RegisterProfileEntry(TimeDecimals, SplitsOptionApplier(TimeDecimals));
            profiles.RegisterProfileEntry(DeltaDecimals, SplitsOptionApplier(DeltaDecimals));
            profiles.RegisterProfileEntry(_lookCfg, SplitsOptionApplier(_lookCfg));
            profiles.RegisterProfileEntry(_headingsCfg, SplitsOptionApplier(_headingsCfg));
            profiles.RegisterProfileEntry(_clockColourCfg, SplitsOptionApplier(_clockColourCfg));
            profiles.RegisterProfileEntry(_liveDeltaCfg, SplitsOptionApplier(_liveDeltaCfg));
            profiles.RegisterProfileEntry(_aheadCfg, SplitsOptionApplier(_aheadCfg));
            profiles.RegisterProfileEntry(_behindCfg, SplitsOptionApplier(_behindCfg));
            profiles.RegisterProfileEntry(_goldCfg, SplitsOptionApplier(_goldCfg));
            profiles.RegisterProfileEntry(_panelOpacity, OpacityApplier(_panelOpacity));
            profiles.RegisterProfileEntry(_compactOpacity, OpacityApplier(_compactOpacity));
        }

        private System.Action<object> OpacityApplier(ConfigEntry<float> entry)
        {
            return delegate (object v)
            {
                if (ReferenceEquals(_opacityFor, entry)) { _opacityPending = false; _opacityNow = -1f; }
                entry.Value = (float)v;
            };
        }

        private System.Action<object> SplitsOptionApplier(ConfigEntryBase entry)
        {
            return delegate (object v)
            {
                entry.BoxedValue = v;
                _splitsDirty = true;
                _playtimeShown = -1;
            };
        }

        // --- identity ---------------------------------------------------------

        public string RunnerNameNow()
        {
            // linked to speedrun.com: that account's name, the typed one kept for an unlink (T-0750)
            string linked = _upload != null ? _upload.LinkedName : "";
            if (linked.Length > 0) return linked;
            string typed = _pendingName ?? (_runnerName.Value != null ? _runnerName.Value.Trim() : "");
            if (typed.Length > 0) return typed;
            string steam = RunnerIdentity.SteamName();
            return steam ?? "";
        }

        /// Who new attempts are stamped as (T-0478): the install's random id
        /// (Runs.LocalRunnerId, made once), never the Steam-id hash - also
        /// before the website has moved an old registration to it
        /// (RunUploadModule moves it before anything is sent).
        public string RunnerIdNow()
        {
            return LocalRunnerId();
        }

        private string LocalRunnerId()
        {
            if (string.IsNullOrEmpty(_localRunnerId.Value)) _localRunnerId.Value = RunnerIdentity.RandomRunnerId();
            return _localRunnerId.Value;
        }

        private string _legacyId;

        /// The Steam-id hash this install used before T-0478 (null without
        /// Steam); asked of Steam until it answers once.
        private string LegacyRunnerId()
        {
            if (_legacyId == null) _legacyId = RunnerIdentity.LegacySteamRunnerId();
            return _legacyId;
        }

        /// The other id the runner's own attempts may carry: the Steam-id
        /// hash after the move, null when it is the current one or none.
        public string PreviousRunnerIdNow()
        {
            string legacy = LegacyRunnerId();
            return legacy != null && legacy != RunnerIdNow() ? legacy : null;
        }

        /// The id the website knows this runner by (RunUploadModule.SiteRunnerId):
        /// for matching website data, never for stamping.
        public string SiteRunnerIdNow()
        {
            string id = _upload != null ? _upload.SiteRunnerId() : null;
            return id ?? RunnerIdNow();
        }

        /// An attempt's runner id is this runner's, now or before the move.
        public bool IsOwnRunner(string runnerId)
        {
            return AttemptOwners.IsOwn(runnerId, RunnerIdNow(), PreviousRunnerIdNow());
        }

        public void StampAttempt(Attempt done)
        {
            if (Segment != null && Run.Splits.Count == Segment.Checkpoints.Count) done.Splits = Run.Splits.ToArray();
            // The loads before each checkpoint (Data/LoadTimes): only when
            // there were any - none listed reads as none before any.
            if (done.Loads > 0 && done.Splits.Length > 0 && LoadsAt.Length == done.Splits.Length + 1)
            {
                float[] at = new float[done.Splits.Length];
                for (int i = 0; i < at.Length; i++) at[i] = float.IsNaN(LoadsAt[i]) ? 0f : LoadsAt[i];
                done.SplitLoads = at;
            }
            done.RunnerId = RunnerIdNow();
            done.RunnerName = RunnerNameNow();
            done.ModApi = Ctx.Practice != null && Ctx.Practice.ModApi;
            done.Mods = Ctx.Practice != null ? Ctx.Practice.Mods : "";
            Vector3 plane;
            float yaw;
            if (PlaneSite.TryRead(Ctx.Log, out plane, out yaw)) { done.HasPlane = true; done.Plane = plane; done.PlaneYaw = yaw; }
        }

        // --- state ------------------------------------------------------------

        public int SplitRows { get { return Segment == null ? 0 : Segment.Checkpoints.Count + 1; } }

        // Which segment + route the stats were built for.
        private string _statsKey = "";

        /// On arming (a restart, auto-restart, Go): the last run's times
        /// stay on screen until the next run's clock starts (author,
        /// 2026-09-27: "so you can skim through your times once you've
        /// finished a run"), as LiveSplit keeps them until a reset. Only a
        /// different segment or route clears them now.
        public void ArmSplits()
        {
            string key = Segment == null ? "" : Segment.Id + "|" + ArmedRoute + "|" + SplitRows;
            if (Stats == null || key != _statsKey) ResetSplits();
            else _splitsDirty = true;
        }

        /// When a run starts (and on a new segment): stats from every
        /// attempt so far - golds are judged against the ones before this
        /// run - and no times yet.
        public void ResetSplits()
        {
            _statsKey = Segment == null ? "" : Segment.Id + "|" + ArmedRoute + "|" + SplitRows;
            int rows = SplitRows;
            Stats = rows > 0 ? SplitStats.Build(Attempts, rows - 1) : null;
            _l.StatsBuilt(Stats);   // golds from checkpoint practice
            if (Times.Length != rows) Times = new float[rows];
            for (int i = 0; i < rows; i++) Times[i] = float.NaN;
            if (LoadsAt.Length != rows) LoadsAt = new float[rows];
            for (int i = 0; i < rows; i++) LoadsAt[i] = float.NaN;
            if (_rowsData.Length != rows) _rowsData = new SplitRow[rows];
            _splitsDirty = true;
            _pbChanceDirty = true;
            _aborted = false;   // the next run started: ABORTED and the stopped clock go
            CloseResults();   // the next run started, or another segment / route
        }

        public void RecordSplit(int row, float t)
        {
            if (_splitReached != null) _splitReached(row, t);
            if (row >= 0 && row < Times.Length) Times[row] = t;
            if (row >= 0 && row < LoadsAt.Length) LoadsAt[row] = Run.Recorder.LoadClock.LoadTime;
            if (_perfSampler != null) _perfSampler.SetSplit(row + 1);   // the frames from here are the next split's
            AnchorDelta(row);   // the live delta goes on from the comparison's split here
            _splitsDirty = true;
            _pbChanceDirty = true;
        }

        public void FinishSplits(Attempt done)
        {
            if (Times.Length > 0) Times[Times.Length - 1] = done.Duration;
            if (LoadsAt.Length > 0) LoadsAt[LoadsAt.Length - 1] = done.LoadTime;
            _splitsDirty = true;
            _pbChanceDirty = true;
        }

        // --- unfinished runs, PB chance, playtime ------------------------------

        /// A running attempt about to be dropped (abort, restart, death,
        /// another spot, practice off, the title screen): kept as an
        /// unfinished one - LiveSplit's reset - for PB chance and playtime.
        /// Once per attempt, whichever path gets there first.
        public void RecordUnfinished(string why)
        {
            Attempt cur = Run.Recorder.Current;
            if (Run.Recorder.State != RunRecorder.RunState.Running || cur == null || ReferenceEquals(cur, _recordedUnfinished)) return;
            if (Run.ResumedFrom >= 0) return;   // from a checkpoint: practice, not a run that started
            if (_l.NotRunnersRun) return;    // a TAS replay's run is not the runner's
            _recordedUnfinished = cur;

            UnfinishedAttempt u = new UnfinishedAttempt();
            u.StartedUtc = cur.RecordedUtc;
            u.Route = cur.Route ?? "";
            u.Duration = Run.Recorder.Elapsed;
            u.Splits = Run.Splits.ToArray();
            Store.AddUnfinished(cur.AnchorLabel, u);
            if (cur.AnchorLabel == LoadedSegmentId) Unfinished.Add(u);
            _pbChanceDirty = true;
            _splitsDirty = true;
            Ctx.Log.LogInfo("Run '" + cur.AnchorLabel + "': unfinished after " + Format(u.Duration) + " (" + why + ", " +
                            u.Splits.Length + " split(s) reached) - kept for PB chance and playtime.");
        }

        /// CLEAR TIMES removed the spot's unfinished runs (T-0840): read them again (none now),
        /// so PB chance and the golds stop counting them.
        public void ReloadUnfinished(string id)
        {
            Unfinished = Store.LoadUnfinished(id);
            _pbChanceDirty = true;
            _splitsDirty = true;
        }

        /// On loading a segment's attempts: its unfinished runs and the
        /// time of this runner's finished ones, every route (time played is
        /// time played, whatever the zones were then).
        private void LoadPlaytime(string id, List<Attempt> all, string own, string previous)
        {
            Unfinished = Store.LoadUnfinished(id);
            PlayedFinished = 0f;
            for (int i = 0; i < all.Count; i++)
                if (all[i].Completed && AttemptOwners.IsOwn(all[i].RunnerId, own, previous)) PlayedFinished += all[i].Duration;
            _pbChanceDirty = true;
            _playtimeShown = -1;
        }

        /// PB chance's attempts on the current route, oldest first.
        private void BuildHistory(int rows)
        {
            _history.Clear();
            for (int i = 0; i < Attempts.Count; i++)
            {
                if (!Attempts[i].Completed) continue;
                HistoryRun h;
                h.StartedUtc = Attempts[i].RecordedUtc;
                h.Times = SplitStats.SplitsOf(Attempts[i], rows);
                h.Finished = true;
                _history.Add(h);
            }
            for (int i = 0; i < Unfinished.Count; i++)
            {
                UnfinishedAttempt u = Unfinished[i];
                if (u.Route.Length > 0 && u.Route != ArmedRoute) continue;
                HistoryRun h;
                h.StartedUtc = u.StartedUtc;
                h.Times = SplitStats.Filled(rows);
                for (int k = 0; k < u.Splits.Length && k < rows - 1; k++) h.Times[k] = u.Splits[k];
                h.Finished = false;
                _history.Add(h);
            }
            _history.Sort(ByStart);
        }

        private static int ByStart(HistoryRun a, HistoryRun b) { return a.StartedUtc.CompareTo(b.StartedUtc); }

        private void RefreshHistoryLines(int rows, bool running)
        {
            if (_lines2[(int)Line.PbChance].Value && _pbChanceDirty)
            {
                _pbChanceDirty = false;
                BuildHistory(rows);
                // Between runs a run that did not finish shows from the
                // start, as LiveSplit's does after a reset.
                bool finished = rows > 0 && !float.IsNaN(Times[rows - 1]);
                float[] times = Times;
                if (!running && !finished)
                {
                    if (_notStarted.Length != rows) _notStarted = SplitStats.Filled(rows);
                    times = _notStarted;
                }
                _lineValues[(int)Line.PbChance].text = PbChance.Compute(_history, times, Stats.Pb, _pbRandom);
            }
            if (_lines2[(int)Line.Playtime].Value)
            {
                float total = Playtime.Total(null, Unfinished, (running ? Run.Recorder.Elapsed : 0f) + PlayedFinished);
                long whole = (long)total;
                if (whole != _playtimeShown)
                {
                    _playtimeShown = whole;
                    _lineValues[(int)Line.Playtime].text = Playtime.Format(total);
                }
            }
        }

        /// The live delta goes in the current split's cell: switched on, and
        /// the splits compare against the very recording it follows.
        private bool LiveDeltaInSplits
        {
            get { return _liveDeltaCfg != null && _liveDeltaCfg.Value && LiveDelta.Fits(ReferenceKind); }
        }

        public float[] ComparisonSplits()
        {
            if (Stats == null) return null;
            switch (ReferenceKind)
            {
                case Reference.Last: return Stats.LastSplits;
                case Reference.Average: return Stats.AverageSplits;
                case Reference.BestSegments: return Stats.BestSegmentSplits;
                case Reference.Board: return _boardCmp != null ? _boardCmp.Splits(Stats.Rows) : Stats.PbSplits;
                case Reference.Runner:
                case Reference.LiveSplit: return _l.ExternalSplits(ReferenceKind) ?? Stats.PbSplits;
                default: return Stats.PbSplits;
            }
        }

        public string ComparisonName()
        {
            switch (ReferenceKind)
            {
                case Reference.Runner:
                case Reference.LiveSplit: return _l.ExternalName(ReferenceKind) ?? "Personal best";
                case Reference.Last: return "Last run";
                case Reference.Average: return "Average";
                case Reference.BestSegments: return "Best segments";
                case Reference.Board: return _boardCmp != null ? _boardCmp.Name : "Personal best";
                default: return "Personal best";
            }
        }

        // --- a run from the category's board as the comparison (T-0545 slice 2) ---
        // Core, so the run file has it: times only (LiveSplit-style), the delta
        // and the ghost race your own best. One category's; it ends with it.

        private BoardComparison _boardCmp;
        private Reference _prevOwn = Reference.Best;
        private ConfigEntry<string> _compareCfg;

        // One write per change of your own pick (never a board run).
        private void SaveCompare()
        {
            if (_compareCfg == null || (int)ReferenceKind > (int)Reference.BestSegments) return;
            string v = ReferenceKind.ToString();
            if (_compareCfg.Value != v) _compareCfg.Value = v;
        }

        /// The board run being compared to (null: none). One truth: set only
        /// while Compare to IS that run.
        public BoardComparison BoardComparisonNow { get { return ReferenceKind == Reference.Board ? _boardCmp : null; } }

        /// Your own pick Compare to had before a board run replaced it (what
        /// clicking COMPARING goes back to).
        public Reference PreviousOwnKind { get { return _prevOwn; } }

        /// What the Runs tab says under Compare to after the comparison fell
        /// back to Best ("" none); cleared when another comparison is picked.
        public string BoardComparisonNote { get; private set; }

        /// The comparison cannot change while an attempt is open ("Compare
        /// and Watch: after this run").
        public bool ComparisonLocked { get { return _runMode != null && _runMode.AttemptOpen; } }

        /// Compare to a run from the board. False (nothing changes) while an attempt is open.
        public bool SetBoardComparison(BoardComparison c)
        {
            if (c == null || ComparisonLocked) return false;
            _prevOwn = RunsBoard.RememberOwn(ReferenceKind, _prevOwn);
            _boardCmp = c;
            ReferenceKind = Reference.Board;
            BoardComparisonNote = "";
            SelectReference();
            _splitsDirty = true;
            Ctx.Log.LogInfo("Compare: to " + c.Name + "'s run on the board (" + c.CategoryId + ", " + RunsBoard.Time(c.TotalMs) + ").");
            return true;
        }

        /// Compare to one of your own four (Best, Last, Average, Best segments).
        /// False while an attempt is open or for another kind.
        public bool SelectComparison(Reference kind)
        {
            if (ComparisonLocked || (int)kind > (int)Reference.BestSegments) return false;
            if (ReferenceKind == kind) return true;
            _boardCmp = null;   // an own pick replaces a board run
            ReferenceKind = kind;
            SaveCompare();
            BoardComparisonNote = "";
            SelectReference();
            _splitsDirty = true;
            Ctx.Log.LogInfo("Compare: to " + ComparisonName() + ".");
            return true;
        }

        /// The board comparison ends, back to Best, with `why` as the note under Compare to.
        public void ClearBoardComparison(string why)
        {
            if (_boardCmp == null) return;
            Ctx.Log.LogInfo("Compare: " + _boardCmp.Name + "'s board run dropped, back to Best - " + why + ".");
            _boardCmp = null;
            if (ReferenceKind == Reference.Board) ReferenceKind = Reference.Best;
            BoardComparisonNote = "Compare to went back to Best - " + why + ".";
            SelectReference();
            SaveCompare();   // the saved pick follows what the tab shows (Best)
            _splitsDirty = true;
        }

        // IRunTimer: the picked category changed; a board run of another one ends.
        void IRunTimer.CategoryChanged(string categoryId)
        {
            if (_boardCmp != null && _boardCmp.CategoryId != categoryId) ClearBoardComparison("the category changed");
        }

        public void CycleComparison()
        {
            // Your own four, then each other runner on the website's board,
            // then each comparison in the linked LiveSplit file (the practice
            // file's, NextExternal).
            if (!_l.NextExternal(ReferenceKind))
            {
                if (ReferenceKind == Reference.Runner || ReferenceKind == Reference.LiveSplit || ReferenceKind == Reference.Board) ReferenceKind = Reference.Best;
                else ReferenceKind = (Reference)(((int)ReferenceKind + 1) % 4);
                SelectReference();
            }
            if (ReferenceKind != Reference.Board) _boardCmp = null;
            SaveCompare();
            _splitsDirty = true;
            if (!_l.TabShowing) Ctx.Notice.Repeat("COMPARE TO", NoticeRules.Grey(ComparisonName()));
        }

        /// The Runs tab picked another comparison.
        public void MarkSplitsDirty() { _splitsDirty = true; }

        /// PB chance for the NEXT run (the results panel): this run in the
        /// history, `pb` the PB if it beat it.
        public string PbChanceText(int rows, float pb)
        {
            BuildHistory(rows);
            return PbChance.Compute(_history, SplitStats.Filled(rows), pb, _pbRandom);
        }

        /// The splits panel rebuilds its PB chance (the results panel did its own).
        public void MarkPbChanceDirty() { _pbChanceDirty = true; }

        public string PlaytimeText()
        {
            return Playtime.Format(Playtime.Total(null, Unfinished, PlayedFinished));
        }

        // --- text (Tick) ---------------------------------------------------------

        /// The Edit HUD texts (background %, the size while resizing) and
        /// the runner field, built only when their value moved.
        private void RefreshEditTexts()
        {
            if (_runnerFill)
            {
                _runnerFill = false;
                _steamName = RunnerIdentity.SteamName();
                string typed = _runnerName.Value != null ? _runnerName.Value.Trim() : "";
                _runnerEdit = typed.Length > 0 ? typed : (_steamName ?? "");
            }
            if (!HudEditing) return;
            int op = Mathf.RoundToInt(Opacity * 100f);
            if (op != _opacityShown) { _opacityShown = op; _opacityText.text = op + "%"; }   // the mock reads 62% (T-0895)
            int pw = Mathf.RoundToInt(PanelWidthNow), pr = PanelRowsNow;
            if (pw != _sizeShownW || pr != _sizeShownRows)
            {
                _sizeShownW = pw;
                _sizeShownRows = pr;
                _panelSizeText.text = pw + " px wide, " + pr + " splits shown";
            }
        }

        private void RefreshSplits()
        {
            FlushSplitSettings();
            RefreshEditTexts();
            // Every Tick (a reference compare): a colour typed into the config
            // shows at once, on the timer and the finish screen alike.
            RefreshColours();
            bool running = Run.Recorder.State == RunRecorder.RunState.Running;
            // Watching the comparison run, the panel shows ITS splits as its
            // clock reaches them (author, 2026-10-16), as a live run would.
            bool watching = _l.WatchingComparison;
            if (!_splitsDirty && !((running || watching) && Time.unscaledTime >= _nextSplitText)) return;
            if (!_splitsDirty && !HudEditing && !PanelShowing) return;
            _splitsDirty = false;
            _nextSplitText = Time.unscaledTime + 0.1f;

            int rows = SplitRows;
            float[] compare = ComparisonSplits();
            if (Segment == null || Stats == null || compare == null || rows != Times.Length || rows != Stats.Rows)
            {
                _shownRows = 0;
                _sample = false;
                _catTitle.text = "";
                _titleFor = null;   // set again when the table comes back
                _timerColour = SplitColour.None;   // no comparison: no colour left from the last run
                return;
            }

            float[] shownTimes = Times;
            float elapsed = Run.Recorder.Elapsed;
            if (watching)
            {
                if (_watchTimes.Length != rows) _watchTimes = new float[rows];
                ReplayBar.WatchTimes(ReferenceAttempt.Splits, ReferenceAttempt.Duration, _l.WatchClock, _watchTimes);
                shownTimes = _watchTimes;
                elapsed = _l.WatchClock;
            }
            bool live = running || watching;
            _summary = SplitTable.Fill(Stats, compare, shownTimes, live, elapsed, _rowsData);
            // The live delta in the current split's cell (T-0745), one decimal.
            int liveRow = running && !watching && LiveDeltaInSplits ? SplitTable.WithLiveDelta(_rowsData, LiveDeltaNow) : -1;
            string compareName = ComparisonName();
            // A run resumed from a checkpoint says so here (it was appended
            // to the HUD's clock before T-0336).
            int from = running && Run.ResumedFrom >= 0 ? Run.ResumedFrom : -1;
            // The category is the title, the comparison under it (T-0742).
            // Nothing to compare against (a first run): no VS words (tester run 30).
            bool hasCompare = false;
            for (int i = 0; i < compare.Length; i++) if (!float.IsNaN(compare[i])) { hasCompare = true; break; }
            if (!ReferenceEquals(Segment.Name, _titleFor) || !string.Equals(compareName, _titleVs) || from != _titleFrom || hasCompare != _titleHasCompare)
            {
                _titleFor = Segment.Name;
                _titleVs = compareName;
                _titleFrom = from;
                _titleHasCompare = hasCompare;
                _catTitle.text = Segment.Name;
                string vs = hasCompare ? TimerLayout.VsLine(compareName, false) : "";
                string fromText = from >= 0 ? "FROM CHECKPOINT " + (from + 1) : "";
                _vsText.text = vs.Length > 0 && fromText.Length > 0 ? vs + ", " + fromText : vs + fromText;
            }
            if (_rowColours.Length != rows)
            {
                _rowColours = new SplitColour[rows];
                _rowCurrent = new bool[rows];
                _rowReached = new bool[rows];
                _rowNameFrom = new string[rows];
            }
            while (_rowNames.Count < rows) _rowNames.Add(new GUIContent(""));
            while (_cells.Count < rows * ColCount) _cells.Add(new GUIContent(""));

            // While a run is on this is ten times a second: each cell's text
            // comes from the memo, formatted only when its value moved.
            for (int r = 0; r < rows; r++)
            {
                SplitRow d = _rowsData[r];
                // Names in capitals, as the replay viewer's (made only when the name changes).
                string rowName = Segment.SplitName(r);
                if (!string.Equals(_rowNameFrom[r], rowName))
                {
                    _rowNameFrom[r] = rowName;
                    _rowNames[r].text = rowName != null ? rowName.ToUpperInvariant() : "";
                }
                _rowColours[r] = d.Colour;
                _rowCurrent[r] = d.Current;
                bool reached = !float.IsNaN(d.Time);
                _rowReached[r] = reached;
                // A row not reached shows the comparison's time in its split
                // and segment columns, as LiveSplit does.
                int td = TimeDecimals.Value, dd = DeltaPlaces;
                int c0 = r * ColCount;
                // Off the comparison's path the live cell is a dash, not a
                // blank: the live delta is on, it has no number here (T-0758).
                _cells[c0 + (int)Col.Delta].text = r == liveRow && LiveDelta.ShowsNoValue(running, ReferenceKind, ReferenceAttempt != null, d.Delta) ? LiveDelta.NoValue
                    : _cellText.Delta(c0 + (int)Col.Delta, d.Delta, r == liveRow ? 1 : dd);
                _cells[c0 + (int)Col.SplitTime].text = _cellText.Time(c0 + (int)Col.SplitTime, reached ? d.Time : d.Compare, td);
                _cells[c0 + (int)Col.SegmentTime].text = _cellText.Time(c0 + (int)Col.SegmentTime, reached ? d.Segment : d.CompareSegment, td);
                _cells[c0 + (int)Col.SegmentDelta].text = _cellText.Delta(c0 + (int)Col.SegmentDelta, d.SegmentDelta, dd);
                _cells[c0 + (int)Col.BestSegment].text = _cellText.Time(c0 + (int)Col.BestSegment, d.BestSegment, td);
                _cells[c0 + (int)Col.TimeSave].text = _cellText.TimeOrEmpty(c0 + (int)Col.TimeSave, d.TimeSave, td);
                // This run's split time with its loads taken out; blank until reached.
                float lrt = reached && !watching && r < LoadsAt.Length ? LoadClock.Without(d.Time, LoadsAt[r]) : float.NaN;
                _cells[c0 + (int)Col.Lrt].text = _cellText.TimeOrEmpty(c0 + (int)Col.Lrt, lrt, td);
            }
            _shownRows = rows;
            _sample = false;
            _timerColour = SplitTable.TimerColour(_rowsData, shownTimes, live, elapsed);
            // Which split the rows follow, and "n / total" beside the category
            // while the window is cut.
            _focusRow = ReplayBar.FocusRow(_rowCurrent, shownTimes, rows);
            if (_focusRow != _countFocus || rows != _countRows)
            {
                _countFocus = _focusRow;
                _countRows = rows;
                _countText.text = (_focusRow + 1) + " / " + rows;
            }

            int tdl = TimeDecimals.Value, ddl = DeltaPlaces;
            string previous = _lineText.Delta(0, _summary.PreviousSegment, ddl);
            if (!ReferenceEquals(previous, _previousFor) || _summary.PreviousLive != _previousLive)
            {
                _previousFor = previous;
                _previousLive = _summary.PreviousLive;
                // The label says "Live segment"; the number carries nothing (T-0336).
                _lineValues[(int)Line.Previous].text = previous;
            }
            _lineLabels[(int)Line.Previous].text = _summary.PreviousLive ? "LIVE SEGMENT" : "PREVIOUS SEGMENT";
            _lineValues[(int)Line.SumOfBest].text = _lineText.Time(1, _summary.SumOfBest, tdl);
            _lineValues[(int)Line.BestPossible].text = _lineText.Time(2, _summary.BestPossible, tdl);
            _lineValues[(int)Line.Pace].text = _lineText.Time(3, _summary.CurrentPace, tdl);
            _lineValues[(int)Line.Save].text = _lineText.Time(4, _summary.PossibleSave, tdl);
            _lineValues[(int)Line.Pb].text = _lineText.Time(5, _summary.Pb, tdl);
            // Started runs, as LiveSplit counts them (failed ones too); the
            // finished ones in brackets when they differ.
            int started = Mathf.Max(Started, Attempts.Count);
            if (started != _attemptsLineStarted || Attempts.Count != _attemptsLineCount)
            {
                _attemptsLineStarted = started;
                _attemptsLineCount = Attempts.Count;
                _lineValues[(int)Line.Attempts].text = TimerLayout.AttemptsText(started, Attempts.Count);
            }
            RefreshHistoryLines(rows, running);
        }

        // --- drawing ---------------------------------------------------------------
        //
        // The timer as in the mock (T-0742, docs/mocks/T-0712-timer.html rev
        // 3c): the category as the title with the comparison under it, the
        // splits (names in capitals, the current one on a band, the ones to
        // come faded), the clock under them, then the summary lines the
        // runner ticked. Three looks (TimerLook): the panel, a compact
        // right-aligned list, the clock alone. Every text has the HUD's dark
        // outline (CrispText), so it reads over sky with no backdrop.

        // The mock's sizes at 1920x1080 (rev 3c CSS), where a HUD pixel is a screen pixel.
        private const float RowH = 34f, TimerH = 56f, PadX = 17f, PadTop = 10f;
        private const float TitleH = 30f, VsH = 18f, HeadingH = 20f, LineH = 23f;
        private const float RightMargin = 40f;   // a panel against the right edge (mock: right 40)
        private const float MinPanelW = 160f, MaxPanelW = 900f;
        private const int MinPanelRows = 2, MaxPanelRows = 40;
        private const float EdgeGrab = 6f;

        private TimerLook Look { get { return TimerLayout.ParseLook(_lookCfg != null ? _lookCfg.Value : null); } }

        // The timer's own sizes (the shared Styles stay the replay bar's and
        // the line marks'): rebuilt when the colours change.
        private GUIStyle _tTitle, _tTitleR, _tVsR, _tAbortedR, _tVs, _tAborted, _tCount, _tName, _tNameDim, _tCell, _tCellDim, _tHeading, _tHeadingL, _tLineLabel, _tLineValue, _tLinePrevious;
        private GUIStyle[] _tColour, _tColourDim;
        private int _tStylesFor = -1;
        private static readonly Color AbortRed = new Color(1f, 0.3f, 0.25f, 1f);
        private static readonly Color StoppedGrey = new Color(0.62f, 0.62f, 0.62f, 1f);
        // Rows to come: 0.8 white, solid so the outline holds over foliage
        // (half alpha measured 1.6:1 there, ux runs 25-28 finding 2; the
        // mock's #b9b9b9 = .73 measured 2.3:1 over a lit panel at 1366, run 30).
        private const float FadeShade = 0.8f;

        private void EnsureTimerStyles()
        {
            Styles.Ensure();
            if (_tStylesFor == Styles.ColourVersion && _tTitle != null) return;
            _tStylesFor = Styles.ColourVersion;
            _tTitle = UiKit.Style(Styles.Name);
            _tTitle.fontSize = 24;
            _tVs = UiKit.Style(Styles.Name);
            _tVs.fontSize = 14;
            _tVs.normal.textColor = UiKit.HudDim;
            _tAborted = UiKit.Style(_tVs);
            _tAborted.fontStyle = FontStyle.Bold;
            _tAborted.normal.textColor = AbortRed;
            _tTitleR = Right(_tTitle);
            _tVsR = Right(_tVs);
            _tAbortedR = Right(_tAborted);
            _tCount = UiKit.Style(_tVs);
            _tCount.alignment = TextAnchor.MiddleRight;
            _tName = UiKit.Style(Styles.Name);
            _tName.fontSize = 17;
            _tNameDim = Faded(_tName);
            _tCell = UiKit.Style(Styles.Cell);
            _tCell.fontSize = 17;
            _tCellDim = Faded(_tCell);
            _tHeading = UiKit.Style(_tCount);
            _tHeading.fontSize = 12;
            _tHeadingL = UiKit.Style(_tHeading);
            _tHeadingL.alignment = TextAnchor.MiddleLeft;
            _tLineLabel = UiKit.Style(_tVs);
            _tLineValue = UiKit.Style(Styles.Cell);
            _tLineValue.fontSize = 14;
            _tLinePrevious = UiKit.Style(_tLineValue);
            _tColour = new GUIStyle[Styles.Colour.Length];
            _tColourDim = new GUIStyle[Styles.Colour.Length];
            for (int i = 0; i < _tColour.Length; i++)
            {
                _tColour[i] = UiKit.Style(_tCell);
                _tColour[i].normal.textColor = Styles.Colour[i].normal.textColor;
                _tColourDim[i] = Faded(_tColour[i]);
            }
            _timerStyle = null;   // the clock's colours too
        }

        private static GUIStyle Right(GUIStyle s)
        {
            GUIStyle r = UiKit.Style(s);
            r.alignment = TextAnchor.MiddleRight;
            return r;
        }

        private static GUIStyle Faded(GUIStyle s)
        {
            GUIStyle f = UiKit.Style(s);
            Color c = s.normal.textColor;
            f.normal.textColor = new Color(c.r * FadeShade, c.g * FadeShade, c.b * FadeShade, c.a);
            return f;
        }

        // The runner's colours, read again only when a setting changed.
        private string _aheadSeen, _behindSeen, _goldSeen;

        private void RefreshColours()
        {
            if (_aheadCfg == null) return;
            string a = _aheadCfg.Value, b = _behindCfg.Value, g = _goldCfg.Value;
            if (ReferenceEquals(a, _aheadSeen) && ReferenceEquals(b, _behindSeen) && ReferenceEquals(g, _goldSeen)) return;
            _aheadSeen = a;
            _behindSeen = b;
            _goldSeen = g;
            Styles.SetColours(SplitColours.Palette(HudTrend.ParseOr(a, SplitColours.DefaultAhead),
                HudTrend.ParseOr(b, SplitColours.DefaultBehind), HudTrend.ParseOr(g, SplitColours.DefaultGold)));
        }

        // --- the timer (T-0336) ------------------------------------------------------------
        //
        // LiveSplit's Timer component, in the panel by default (author,
        // 2026-10-14: built around what LiveSplit users know) or popped out:
        // then it is the HUD's Run timer value, placed on its own. Drawn every
        // frame from TimerText's characters, one cached GUIContent each, so
        // the hundredths run smoothly and nothing allocates.

        /// The clock is drawn in the splits panel (else the HUD's Run timer shows it).
        public bool TimerInPanel
        {
            get { return _splitsPanel != null && _splitsPanel.Value && (_timerInPanel.Value || !TimerLayout.ClockOnItsOwnOffered || Look == TimerLook.ClockOnly); }
        }

        private SplitColour _timerColour;
        private GUIStyle[] _timerColours;
        private readonly char[] _timerChars = new char[TimerText.MaxLength];
        private static readonly GUIContent[] TimerGlyphs = MakeTimerGlyphs();
        private const string ClockGlyphs = "0123456789:.";
        private GUIStyle _timerStyle, _timerGrey;
        private float _timerMeasuredAt = -1f, _digitW, _colonW, _dotW;

        // After the runner's abort (or a reload on death) the timer stays as
        // it was, undimmed, until the next run starts: ABORTED in red under
        // the category and the clock stopped, grey, at the abort (author,
        // 2026-12-13, mock rev 3c).
        private bool _aborted;
        private float _abortedAt;

        private void MarkAborted(bool wasRunning, float at)
        {
            if (!wasRunning) return;
            _aborted = true;
            _abortedAt = at;
            _splitsDirty = true;
        }

        private static GUIContent[] MakeTimerGlyphs()
        {
            GUIContent[] g = new GUIContent[128];
            for (int i = 0; i < ClockGlyphs.Length; i++) g[ClockGlyphs[i]] = new GUIContent(ClockGlyphs[i].ToString());
            return g;
        }

        /// What the timer shows: the running clock; between runs the time
        /// of the run whose splits the panel still shows (it finished, or
        /// was aborted), as LiveSplit keeps it until a reset; else 0.
        public float TimerSeconds(bool running)
        {
            if (_l.WatchingComparison) return _l.WatchClock;   // watching a replay: its time (author, 2026-10-16)
            if (running) return Run.Recorder.Elapsed;
            if (_aborted) return _abortedAt;
            int n = Times.Length;
            return n > 0 && !float.IsNaN(Times[n - 1]) ? Times[n - 1] : 0f;
        }

        private void EnsureClockStyle()
        {
            if (_timerStyle != null) return;
            _timerStyle = UiKit.Style(Styles.Cell);
            _timerStyle.fontSize = 44;
            _timerStyle.fontStyle = FontStyle.Bold;
            _timerStyle.alignment = TextAnchor.MiddleCenter;
            _timerStyle.padding = new RectOffset(0, 0, 0, 0);
            _timerStyle.normal.textColor = Color.white;
            _timerColours = new GUIStyle[Styles.Colour.Length];
            for (int i = 0; i < _timerColours.Length; i++)
            {
                _timerColours[i] = UiKit.Style(_timerStyle);
                _timerColours[i].normal.textColor = Styles.Colour[i].normal.textColor;
            }
            _timerGrey = UiKit.Style(_timerStyle);
            _timerGrey.normal.textColor = StoppedGrey;
            _timerMeasuredAt = -1f;
        }

        /// The clock's width now (digits in equal cells).
        private float ClockWidth()
        {
            bool running = Run.Recorder.State == RunRecorder.RunState.Running;
            return ClockWidth(TimerSeconds(running));
        }

        private float ClockWidth(float seconds)
        {
            MeasureClock();
            int n = TimerText.Write(_timerChars, seconds, TimeDecimals.Value);
            float total = 0f;
            for (int i = 0; i < n; i++) total += CharW(_timerChars[i]);
            return total;
        }

        private void MeasureClock()
        {
            EnsureClockStyle();
            float f = GUI.matrix.m00;
            if (f == _timerMeasuredAt) return;
            _timerMeasuredAt = f;
            _digitW = 0f;
            for (char c = '0'; c <= '9'; c++) _digitW = Mathf.Max(_digitW, CrispText.CalcSize(_timerStyle, TimerGlyphs[c]).x);
            _colonW = CrispText.CalcSize(_timerStyle, TimerGlyphs[':']).x;
            _dotW = CrispText.CalcSize(_timerStyle, TimerGlyphs['.']).x;
        }

        /// The timer right-aligned in (x, y, w): digits in equal cells so
        /// they never shift while it runs.
        private void DrawTimer(float x, float y, float w)
        {
            MeasureClock();
            bool running = Run.Recorder.State == RunRecorder.RunState.Running;
            // White as in the mock (the deltas carry ahead / behind); grey once aborted.
            GUIStyle st = _aborted && !running ? _timerGrey
                : _clockColourCfg.Value && TimerLayout.ClockColouredOffered ? _timerColours[(int)_timerColour] : _timerStyle;
            DrawClock(x, y, w, TimerSeconds(running), st);
        }

        /// `seconds` right-aligned in (x, y, w) in `st`, digits in equal cells.
        private void DrawClock(float x, float y, float w, float seconds, GUIStyle st)
        {
            MeasureClock();
            // Every digit kept in the font's texture at this size (gotcha 107).
            CrispText.Keep(_timerStyle, ClockGlyphs);
            int n = TimerText.Write(_timerChars, seconds, TimeDecimals.Value);
            float total = 0f;
            for (int i = 0; i < n; i++) total += CharW(_timerChars[i]);
            float cx = x + Mathf.Max(0f, w - total);
            for (int i = 0; i < n; i++)
            {
                char c = _timerChars[i];
                float cw = CharW(c);
                CrispText.Label(new Rect(cx, y, cw, TimerH), TimerGlyphs[c], st);
                cx += cw;
            }
        }

        private float CharW(char c)
        {
            return c == ':' ? _colonW : c == '.' ? _dotW : _digitW;
        }

        public bool PanelShowing
        {
            get { return _splitsPanel != null && _splitsPanel.Value && Timing && Segment != null && _shownRows > 0 && !_sample; }
        }

        // The panel's name as an Edit HUD piece (snapping, T-0020).
        private const string SplitsPiece = "splits";

        /// Edit HUD mode (Core/HudWidgets): the panels show even with nothing
        /// in them, with an outline and their resize edges.
        private bool HudEditing
        {
            get { return Host != null && Host.Hud.Widgets != null && Host.Hud.Widgets.Editing; }
        }

        // The size while a resize is under way, else the setting.
        private float PanelWidthNow { get { return _resizeMode != 0 ? _liveW : _panelWidth.Value; } }
        private int PanelRowsNow { get { return _resizeMode != 0 ? _liveRows : _panelRows.Value; } }

        // The panels are drawn in the scaled screen (T-0318); the replay labels
        // sit at world positions in real screen pixels, so they stay outside.
        private UiScale HudUi { get { return Host.Hud.Settings.Scale(); } }

        // Over a loading screen and on the title screen too, in a run (HudGate, T-0779).
        public override HudPiece ScreenPiece { get { return HudPiece.Timer; } }

        public override void DrawScreen()
        {
            Matrix4x4 outer = Host.Hud.Settings.BeginScaled();
            try { DrawPanels(); }
            finally { GUI.matrix = outer; }
        }

        private void DrawPanels()
        {
            bool editing = HudEditing;
            if (!editing && _resizeMode != 0) EndResize();   // the edit ended mid-gesture
            // A replay's SPLITS off hides the panel (T-0783, Core/ReplayShow).
            if (!editing && Ctx.Replay != null && Ctx.Replay.HidesSplits) { if (_dragging) EndDrag(); return; }

            // The results panel has the splits in it and used to be drawn
            // over this panel (author, 2026-10-05): this one steps aside
            // until the next run starts - except while the runner lays the
            // HUD out, when both show.
            bool real = PanelShowing && (editing || !ResultsShowing);
            if (!real && !editing && Free.Shown && !AutoTiming)
            {
                if (_dragging) EndDrag();
                DrawFreePanel();
                return;
            }
            // Switched off, it is not drawn in edit mode either: the tick in
            // the Edit HUD list is how it comes back.
            if (!real && !(editing && _splitsPanel.Value))
            {
                if (_dragging) EndDrag();   // hidden mid-drag (the edit ended)
                if (_sample) EndSample();
                return;
            }
            EnsureTimerStyles();
            // Docked HUD values show here while the panel does (T-0338).
            if (Host.Hud.Widgets != null) Host.Hud.Widgets.DockHostFrame = Time.frameCount;
            // Edit HUD with no run: the splits of the loaded segment, or sample
            // numbers that say SAMPLE (T-0743; the mock: drawn as it will look).
            if (!real && (_shownRows == 0 || _sample)) FillSample();
            RefreshClockOrder();

            TimerLook look = Look;
            float w = Mathf.Clamp(PanelWidthNow, MinPanelW, HudUi.VW);
            int rows = PanelRowsNow;
            float h = TimerBody(0f, 0f, w, rows, look, false);
            float x, y;
            if (_resizeMode != 0) { x = _resizeX; y = _resizeY; }
            else
            {
                float px = _dragging ? _dragX : HudUi.PosX(_panelX.Value);
                float py = _dragging ? _dragY : HudUi.PosY(_panelY.Value);
                // PanelX < 0 means "against the right edge" - but only as a
                // saved setting: a drag past the left edge must stop at 0, not
                // read as that and jump right (author, v0.24.151, windowed).
                x = px < 0f && !_dragging ? HudUi.VW - w - RightMargin : Mathf.Clamp(px, 0f, Mathf.Max(0f, HudUi.VW - w));
                y = Mathf.Clamp(py, 0f, Mathf.Max(0f, HudUi.VH - h));
            }
            Rect panel = new Rect(x, y, w, h);
            _panelDrawn = panel;
            _panelDrawnFrame = Time.frameCount;
            if (editing) Host.Hud.Widgets.ReportPiece(SplitsPiece, panel);   // the others snap to it (T-0020)

            if (editing) HandleResize(panel);
            if (_resizeMode == 0) HandleDrag(panel);

            TimerBody(x, y, w, rows, look, true);

            // The picked timer has a dashed frame, sized from any edge or
            // corner; the others have none (T-0743, mock rev 3b).
            bool picked = editing && Host.Hud.Widgets.IsPicked(this);
            if (picked || _dragging) EditRows.DashedFrame(panel);
            if (editing && _sample) DrawSampleTag(panel);
            // The size while it changes, under the panel.
            if (editing && _resizeMode != 0) CrispText.Label(new Rect(x, panel.yMax + 6f, w, RowH), _panelSizeText, Styles.Title);
        }

        // --- sample numbers (Edit HUD with no run, T-0743) ------------------------------

        private bool _sample;
        private static readonly string[] SampleNames = { "PLANE", "CAVE 2", "KEYCARD", "SINKHOLE", "END" };
        private static readonly string[] SampleTimes = { "0:40.10", "3:05.10", "6:41.00", "8:59.40", "11:20.90" };
        private static readonly string[] SampleDeltas = { "-1.20", "+1.90", "-5.60", "", "" };
        private static readonly string[] SampleSegments = { "0:40.10", "2:25.00", "3:35.90", "2:18.40", "2:21.50" };
        private static readonly SplitColour[] SampleColours = { SplitColour.AheadGaining, SplitColour.BehindLosing, SplitColour.Gold, SplitColour.None, SplitColour.None };
        private static readonly string[] SampleLines = { "-1.20", "10:41.20", "10:52.31", "11:14.30", "0:11.40", "11:20.90", "4 (2 finished)", "38%", "2:14:05" };
        private static readonly GUIContent SampleText = new GUIContent("SAMPLE");
        private static readonly GUIContent SampleTitle = new GUIContent("Any%");
        private static readonly GUIContent SampleVs = new GUIContent("VS PB");

        /// Five made-up splits, the current one the fourth, in the fields the
        /// timer draws from (nothing real is there: no table). A run's first
        /// refresh writes over them (RefreshSplits clears _sample).
        private void FillSample()
        {
            if (_sample) return;
            _sample = true;
            int rows = SampleNames.Length;
            if (_rowColours.Length != rows)
            {
                _rowColours = new SplitColour[rows];
                _rowCurrent = new bool[rows];
                _rowReached = new bool[rows];
                _rowNameFrom = new string[rows];
            }
            while (_rowNames.Count < rows) _rowNames.Add(new GUIContent(""));
            while (_cells.Count < rows * ColCount) _cells.Add(new GUIContent(""));
            for (int r = 0; r < rows; r++)
            {
                _rowNameFrom[r] = null;   // the next real table names its rows afresh
                _rowNames[r].text = SampleNames[r];
                _rowColours[r] = SampleColours[r];
                _rowCurrent[r] = r == 3;
                _rowReached[r] = r < 3;
                int c0 = r * ColCount;
                for (int c = 0; c < ColCount; c++) _cells[c0 + c].text = "";
                _cells[c0 + (int)Col.Delta].text = SampleDeltas[r];
                _cells[c0 + (int)Col.SplitTime].text = SampleTimes[r];
                _cells[c0 + (int)Col.SegmentTime].text = SampleSegments[r];
                _cells[c0 + (int)Col.BestSegment].text = SampleSegments[r];
                _cells[c0 + (int)Col.SegmentDelta].text = SampleDeltas[r];
            }
            for (int i = 0; i < LineCount && i < SampleLines.Length; i++) _lineValues[i].text = SampleLines[i];
            _lineLabels[(int)Line.Previous].text = "PREVIOUS SEGMENT";
            _catTitle.text = SampleTitle.text;
            _vsText.text = SampleVs.text;
            _titleFor = null;
            _focusRow = 3;
            _countText.text = "4 / " + rows;
            _countFocus = -1;
            _shownRows = rows;
        }

        /// Edit HUD closed (or the timer off): the sample goes, the next refresh builds the real table.
        private void EndSample()
        {
            _sample = false;
            _shownRows = 0;
            _catTitle.text = "";
            _titleFor = null;
            _previousFor = null;
            _attemptsLineStarted = -1;
            _playtimeShown = -1;
            _splitsDirty = true;
        }

        private GUIStyle _tSample;

        /// SAMPLE on a dark tab over the element's top right corner.
        private void DrawSampleTag(Rect panel)
        {
            if (_tSample == null)
            {
                _tSample = UiKit.Style(_tVs);
                _tSample.fontStyle = FontStyle.Bold;
                _tSample.alignment = TextAnchor.MiddleCenter;
                _tSample.normal.textColor = UiKit.TextColour;
            }
            float tw = CrispText.CalcSize(_tSample, SampleText).x + 12f;
            Rect r = new Rect(panel.xMax - tw, panel.y - 22f, tw, 16f);
            Band(r, DarkBand);
            CrispText.Label(r, SampleText, _tSample);
        }

        /// The backdrop at `alpha` (opacity on the background only: the text stays solid).
        private void DrawBackdrop(Rect r, float alpha)
        {
            // Flat black at the opacity, as the mock's rgba(0,0,0,.62).
            if (alpha <= 0.004f) return;
            Band(r, new Color(0f, 0f, 0f, Mathf.Clamp01(alpha)));
        }

        /// A flat band (the current split, separators) in `c`.
        private static void Band(Rect r, Color c)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            Color before = GUI.color;
            GUI.color = c;
            WinPx.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = before;
        }
        private void HandleDrag(Rect panel)
        {
            Event e = Event.current;
            if (e == null) return;
            MainWindowModule main = Host != null ? Host.Find<MainWindowModule>() : null;

            // Edit HUD only: the F2 window alone is not a drag mode (author, 2026-10-11, T-0317).
            if (!HudEditing || main == null)
            {
                if (_dragging) EndDrag();
                return;
            }

            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button != 0 || !panel.Contains(e.mousePosition) || Host.Hud.Settings.Virtual(main.ScreenRect).Contains(e.mousePosition)) return;
                    _dragging = true;
                    _dragOffset = e.mousePosition - new Vector2(panel.x, panel.y);
                    _dragX = panel.x;
                    _dragY = panel.y;
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (!_dragging) return;
                    _dragX = Mathf.Max(0f, e.mousePosition.x - _dragOffset.x);
                    _dragY = Mathf.Max(0f, e.mousePosition.y - _dragOffset.y);
                    if (HudEditing)
                    {
                        Vector2 at = Host.Hud.Widgets.SnapDrag(SplitsPiece, new Rect(_dragX, _dragY, panel.width, panel.height));
                        _dragX = at.x;
                        _dragY = at.y;
                    }
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (!_dragging) return;
                    EndDrag();
                    e.Use();
                    break;
            }
        }

        private void EndDrag()
        {
            _dragging = false;
            if (HudEditing) Host.Hud.Widgets.EndSnap();
            float w = Mathf.Clamp(_panelWidth.Value, MinPanelW, HudUi.VW);
            _panelX.Value = HudUi.ToRefX(Mathf.Clamp(_dragX, 0f, Mathf.Max(0f, HudUi.VW - w)));   // saved in reference pixels
            _panelY.Value = HudUi.ToRefY(Mathf.Max(0f, _dragY));
            Ctx.Log.LogInfo("Splits panel moved to (" + Mathf.RoundToInt(_panelX.Value) + ", " + Mathf.RoundToInt(_panelY.Value) + ").");
        }

        /// Edit HUD mode: the right edge sets the width, the bottom edge the
        /// rows, the corner both (author, 2026-10-09: by dragging, as modern
        /// apps do - not +/- buttons). Written once, on release.
        private void HandleResize(Rect panel)
        {
            Event e = Event.current;
            if (e == null) return;
            Vector2 m = e.mousePosition;
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button != 0 || _resizeMode != 0 || _dragging) return;
                    // Only the picked timer has its frame to size it by (T-0743, mock rev 3b).
                    if (!Host.Hud.Widgets.IsPicked(this)) return;
                    MainWindowModule main = Host != null ? Host.Find<MainWindowModule>() : null;
                    if (main != null && Host.Hud.Settings.Virtual(main.ScreenRect).Contains(m)) return;
                    // 1 right edge, 4 left edge (a panel against the right edge
                    // widens from there), 2 bottom, 8 top (the rows); a corner is two.
                    int mode = EditRows.FrameEdges(panel, m, EdgeGrab);
                    if (mode == 0) return;
                    _resizeMode = mode;
                    _resizeStart = m;
                    _resizeX = _resizeStartX = panel.x;
                    _resizeY = _resizeStartY = panel.y;
                    _resizeDocked = _panelX.Value < 0f;
                    _liveW = _resizeStartW = panel.width;
                    _liveRows = _resizeStartRows = Mathf.Clamp(_panelRows.Value, MinPanelRows, MaxPanelRows);
                    _splitsDirty = true;
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (_resizeMode == 0) return;
                    if ((_resizeMode & 1) != 0)
                        _liveW = Mathf.Clamp(Mathf.Round(_resizeStartW + m.x - _resizeStart.x), MinPanelW,
                                             Mathf.Max(MinPanelW, Mathf.Min(MaxPanelW, HudUi.VW - _resizeX)));
                    if ((_resizeMode & 4) != 0)
                    {
                        // The right edge stays put.
                        float rightEdge = _resizeStartX + _resizeStartW;
                        _liveW = Mathf.Clamp(Mathf.Round(_resizeStartW - (m.x - _resizeStart.x)), MinPanelW,
                                             Mathf.Max(MinPanelW, Mathf.Min(MaxPanelW, rightEdge)));
                        _resizeX = rightEdge - _liveW;
                    }
                    if ((_resizeMode & 2) != 0)
                        _liveRows = Mathf.Clamp(_resizeStartRows + Mathf.RoundToInt((m.y - _resizeStart.y) / RowH), MinPanelRows, MaxPanelRows);
                    if ((_resizeMode & 8) != 0)
                    {
                        // The bottom edge stays put.
                        _liveRows = Mathf.Clamp(_resizeStartRows - Mathf.RoundToInt((m.y - _resizeStart.y) / RowH), MinPanelRows, MaxPanelRows);
                        _resizeY = Mathf.Max(0f, _resizeStartY - (_liveRows - _resizeStartRows) * RowH);
                    }
                    _splitsDirty = true;
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (_resizeMode == 0) return;
                    EndResize();
                    e.Use();
                    break;
            }
        }

        // One file write for the four values (each entry would save the
        // whole file: 86 ms, bridge 2026-09-27).
        private void EndResize()
        {
            ConfigFile c = Ctx.Config;
            bool saveEach = c.SaveOnConfigSet;
            c.SaveOnConfigSet = false;
            // A panel against the right edge stays there unless its right
            // edge was the one dragged.
            _panelX.Value = _resizeDocked && (_resizeMode & 1) == 0 ? -1f : Mathf.Round(HudUi.ToRefX(_resizeX));
            _panelY.Value = Mathf.Round(HudUi.ToRefY(_resizeY));
            _panelWidth.Value = _liveW;
            _panelRows.Value = _liveRows;
            c.SaveOnConfigSet = saveEach;
            c.Save();
            _resizeMode = 0;
            _splitsDirty = true;
            Ctx.Log.LogInfo("Splits panel resized to " + Mathf.RoundToInt(_liveW) + " px, " + _liveRows + " rows.");
        }

        /// How many rows HUD value `li` (docked in the panel, T-0338) shows now.
        private int DockedSlots(int li)
        {
            HudBuilder hud = Host.Hud;
            HudWidgets widgets = hud.Widgets;
            if (widgets == null || !widgets.IsDocked(li)) return 0;
            int n = 0;
            for (int j = 0; j < hud.Count; j++) if (hud.LineIndex(j) == li) n++;
            return n;
        }

        /// HUD value `li`'s rows at (x, y): its label left, its value right.
        private void DrawDockedRow(int li, float x, float y, float w)
        {
            HudBuilder hud = Host.Hud;
            for (int j = 0; j < hud.Count; j++)
            {
                if (hud.LineIndex(j) != li) continue;
                GUIContent label = hud.LabelAt(j);
                GUIContent value = hud.ValueAt(j);
                // The value keeps what it needs (never over the label); the
                // label gets the rest, clipped (CalcSize does not allocate).
                float valueW = Mathf.Min(w, CrispText.CalcSize(Styles.Cell, value).x + 4f);
                if (HudLines.All[li].Label != null && !HudLines.IsItemSlot(li) && !string.IsNullOrEmpty(label.text) && w - valueW > 14f)
                    CrispText.Label(new Rect(x, y, w - valueW - 4f, RowH), label, Styles.Name);
                int trend = hud.TrendAt(j);
                RollingNumber roll = hud.RollAt(j);
                if (roll != null) RollDraw.DrawLine(new Rect(x + w - valueW, y, valueW, RowH), hud.PrefixAt(j), roll, hud.SuffixAt(j), Styles.Cell, Time.unscaledTime, false);
                else if (trend >= 0)
                {
                    // The colour only: the glyphs (and the font's texture) stay.
                    Color normal = Styles.Cell.normal.textColor;
                    Styles.Cell.normal.textColor = Host.Hud.Settings.TrendColour((TrendState)trend);
                    CrispText.Label(new Rect(x + w - valueW, y, valueW, RowH), value, Styles.Cell);
                    Styles.Cell.normal.textColor = normal;
                }
                else CrispText.Label(new Rect(x + w - valueW, y, valueW, RowH), value, Styles.Cell);
                y += RowH;
            }
        }

        // --- the order under the clock (T-0743) ------------------------------------------

        private static readonly string[] LineKeys = { "Previous", "SumOfBest", "BestPossible", "Pace", "Save", "Pb", "Attempts", "PbChance", "Playtime" };
        // >= 0: a summary line (Line); < 0: -(HudLines index + 1), a docked value.
        private readonly List<int> _orderItems = new List<int>();
        private List<string> _orderEntries = new List<string>();
        private string _orderFrom;
        private int _orderDockVersion = -1;
        private readonly List<string> _dockedKeysNow = new List<string>();

        /// The merged order, rebuilt only when the saved text or the docked values changed.
        private void RefreshClockOrder()
        {
            HudWidgets widgets = Host.Hud.Widgets;
            if (widgets == null || _clockOrderCfg == null) return;
            string saved = _clockOrderCfg.Value;
            if (ReferenceEquals(saved, _orderFrom) && widgets.TextVersion == _orderDockVersion && _orderItems.Count > 0) return;
            _orderFrom = saved;
            _orderDockVersion = widgets.TextVersion;
            _dockedKeysNow.Clear();
            List<int> docked = widgets.DockedLines;
            for (int i = 0; i < docked.Count; i++) if (HudLines.Offered(docked[i])) _dockedKeysNow.Add(HudLines.All[docked[i]].ConfigKey);   // a value with no row (cut to the mock) is not in the order (T-0920)
            _orderEntries = EditHudLayout.ClockOrder(saved, LineKeys, _dockedKeysNow);
            _orderItems.Clear();
            for (int i = 0; i < _orderEntries.Count; i++)
            {
                string key = EditHudLayout.KeyOf(_orderEntries[i]);
                if (EditHudLayout.IsLine(_orderEntries[i])) _orderItems.Add(System.Array.IndexOf(LineKeys, key));
                else _orderItems.Add(-(HudLines.IndexOfKey(key) + 1));
            }
        }

        /// Lays the timer out at (x, y), `w` wide, and returns its height;
        /// draws only when `draw` (a first pass measures it for the backdrop).
        private float TimerBody(float x, float y0, float w, int maxRows, TimerLook look, bool draw)
        {
            if (look == TimerLook.ClockOnly)
            {
                // The clock alone, in a box as wide as it needs at the panel's right.
                float bw = Mathf.Min(w, ClockWidth() + 2f * PadX), bh = TimerH + 8f;
                if (draw)
                {
                    Rect box = new Rect(x + w - bw, y0, bw, bh);
                    DrawBackdrop(box, Opacity);
                    DrawTimer(box.x + PadX, y0 + 4f, bw - 2f * PadX);
                }
                return bh;
            }
            bool compact = look == TimerLook.Compact;
            if (draw)
            {
                float full = TimerBody(x, y0, w, maxRows, look, false);
                DrawBackdrop(new Rect(x, y0, w, full), Opacity);
            }
            float ix = x + PadX, iw = w - 2f * PadX;
            float y = y0 + PadTop;
            int total = _shownRows;
            int shown = TimerLayout.Shown(maxRows, total);
            bool windowed = shown < total;

            // A replay's timer (T-0783, mock T-0712-modes.html rp): no title, no VS line and
            // no big clock; the comparison heads the name column, the column headings always on.
            bool replay = ReplayForm;
            // The category, the comparison (or ABORTED) under it, n / total while cut.
            if (replay) { }
            else if (draw)
            {
                CrispText.Label(new Rect(ix, y, iw, TitleH), _catTitle, compact ? _tTitleR : _tTitle);
                if (windowed && !compact) CrispText.Label(new Rect(ix, y, iw, TitleH), _countText, _tCount);
            }
            if (!replay) y += TitleH;
            if (draw && !replay)
            {
                GUIStyle vs = _aborted ? (compact ? _tAbortedR : _tAborted) : (compact ? _tVsR : _tVs);
                CrispText.Label(new Rect(ix, y, iw, VsH), _aborted ? AbortedText : _vsText, vs);
                if (windowed && compact) CrispText.Label(new Rect(ix, y, iw, VsH), _countText, _tVs);
            }
            if (!replay)
            {
                y += VsH + 6f;
                if (draw && !compact) Band(new Rect(x, y - 3f, w, 1f), SeparatorColour);
            }

            int cols = 0;
            for (int c = 0; c < ColCount; c++) if (ColShown(c)) cols++;
            float colW = 76f + 12f * Mathf.Max(TimeDecimals.Value, DeltaPlaces);   // the mock's 100 at 2 decimals
            // Many columns on a narrow panel: they share what the names leave (at least 90 px).
            if (cols > 0 && cols * colW > iw - 90f) colW = Mathf.Max(40f, (iw - 90f) / cols);
            float nameW = Mathf.Max(40f, iw - cols * colW);
            float cellsX = ix + iw - cols * colW;

            if ((_headingsCfg.Value || replay) && cols > 0)
            {
                if (draw)
                {
                    if (replay) CrispText.Label(new Rect(ix, y, nameW, HeadingH), _vsText, _tHeadingL);
                    float cx = cellsX;
                    for (int c = 0; c < ColCount; c++)
                    {
                        if (!ColShown(c)) continue;
                        CrispText.Label(new Rect(cx, y, colW, HeadingH), _colTitles[c], _tHeading);
                        cx += colW;
                    }
                }
                y += HeadingH;
            }

            int start = TimerLayout.WindowStart(_focusRow, shown, total);
            for (int k = 0; k < shown; k++)
            {
                int r = TimerLayout.RowAt(k, start, shown, total);
                if (windowed && k == shown - 1)
                {
                    // The last split, pinned under a line.
                    if (draw && !compact) Band(new Rect(x, y + 1f, w, 1f), SeparatorColour);
                    y += 3f;
                }
                if (draw && r >= 0 && r < total) DrawTimerRow(r, x, w, ix, iw, y, nameW, cellsX, colW, look);
                if (draw && replay && r >= 0 && r < total) SplitRowClick(r, total, new Rect(x, y, w, RowH));
                y += RowH;
                if (replay && Ctx.Replay.Actions && r >= 0 && r < total) y = ActionLines(r, total, ix, iw, y, draw);
            }
            // Edit mode: the rows the setting has room for but this run does
            // not fill stay empty, so the bottom edge shows the setting.
            if (HudEditing && maxRows > shown) y += (maxRows - shown) * RowH;

            // LiveSplit's order: the splits, the timer, then the summary lines.
            if (TimerInPanel && !replay)
            {
                if (draw) DrawTimer(ix, y, iw);
                y += TimerH;
            }

            // Under the clock: the summary lines and the values placed in the
            // timer, one list in the runner's order (T-0743).
            bool any = false;
            for (int k = 0; k < _orderItems.Count; k++)
            {
                int item = _orderItems[k];
                if (item >= 0)
                {
                    if (!_lines2[item].Value) continue;
                    if (!any)
                    {
                        y += 6f;
                        if (draw && !compact) Band(new Rect(x, y - 3f, w, 1f), SeparatorColour);
                        any = true;
                    }
                    if (draw)
                    {
                        CrispText.Label(new Rect(ix, y, iw - 90f, LineH), _lineLabels[item], _tLineLabel);
                        GUIStyle st = _tLineValue;
                        if (item == (int)Line.Previous)
                        {
                            // The line's own size in the delta's colour (set, nothing allocated).
                            st = _tLinePrevious;
                            st.normal.textColor = Styles.Colour[(int)SplitTable.ColourOf(_summary.PreviousSegment, _summary.PreviousSegment, float.NaN, float.NaN)].normal.textColor;
                        }
                        // The whole row, right-aligned: a long value ("100% (Congrats!)")
                        // is cut only when it meets its label, not at a fixed column.
                        CrispText.Label(new Rect(ix, y, iw, LineH), _lineValues[item], st);
                    }
                    y += LineH;
                }
                else
                {
                    // A HUD value placed in the timer (T-0338): a name left, its value right.
                    int li = -item - 1;
                    int slots = DockedSlots(li);
                    if (slots == 0) continue;
                    if (!any)
                    {
                        y += 6f;
                        if (draw && !compact) Band(new Rect(x, y - 3f, w, 1f), SeparatorColour);
                        any = true;
                    }
                    if (draw) DrawDockedRow(li, ix, y, iw);
                    y += slots * RowH;
                }
            }

            // The 100% lines (T-0752): "FOUND 120 / 195", a block or a group; the number rolls.
            CollectiblesModule hundred = Hundred;
            if (hundred != null)
            {
                IList<HundredTimerLine> hl = hundred.TimerLines;
                for (int k = 0; k < hl.Count; k++)
                {
                    if (!any)
                    {
                        y += 6f;
                        if (draw && !compact) Band(new Rect(x, y - 3f, w, 1f), SeparatorColour);
                        any = true;
                    }
                    if (draw) DrawHundredLine(hl[k], ix, y, iw);
                    y += LineH;
                }
            }
            return y + 6f - y0;
        }

        // A replay's actions under their split (T-0783, mock ra): the watched run's merged
        // actions up to its clock, at most ActionsPerSplit a split, the latest kept; the
        // name left, its time right, in the summary lines' look.
        private const int ActionsPerSplit = 4;
        private readonly List<ReplayActions.Group> _rActions = new List<ReplayActions.Group>();
        private Attempt _rActionsFor;
        private int _rActionsCount = -1;
        private readonly GUIContent _rActionName = new GUIContent(""), _rActionTime = new GUIContent("");

        private float ActionLines(int r, int rows, float ix, float iw, float y, bool draw)
        {
            Attempt a = ReferenceAttempt;
            if (a == null) return y;
            int count = a.Events != null ? a.Events.Count : 0;
            if (!ReferenceEquals(a, _rActionsFor) || count != _rActionsCount)
            {
                _rActionsFor = a;
                _rActionsCount = count;
                ReplayActions.Merge(a.Events, _rActions);
            }
            int first;
            int n = ReplayActions.OfSplit(_rActions, a.Splits, rows, r, _l.WatchClock, ActionsPerSplit, out first);
            for (int i = 0; i < n; i++)
            {
                if (draw)
                {
                    ReplayActions.Group g = _rActions[first + i];
                    _rActionName.text = g.Plain;      // strings kept in the group: nothing allocated
                    _rActionTime.text = g.TimeText;
                    CrispText.Label(new Rect(ix + 12f, y, iw - 102f, LineH), _rActionName, _tLineLabel);
                    CrispText.Label(new Rect(ix, y, iw, LineH), _rActionTime, _tLineValue);
                }
                y += LineH;
            }
            return y;
        }

        // A replay with its cursor freed (mock rc): a click on a split row jumps to where
        // that split's stretch starts (the split before's time; the run's start for the first).
        private void SplitRowClick(int r, int rows, Rect row)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.MouseDown || e.button != 0 || !Cursor.visible || !row.Contains(e.mousePosition)) return;
            Attempt a = ReferenceAttempt;
            if (a == null) return;
            float t = 0f;
            if (r > 0)
            {
                if (a.Splits == null || a.Splits.Length != rows - 1 || float.IsNaN(a.Splits[r - 1])) return;
                t = a.Splits[r - 1];
            }
            e.Use();
            _l.SeekWatch(t);
        }

        /// The timer as a replay shows it (T-0783): watching the comparison, not laying the HUD out.
        private bool ReplayForm
        {
            get { return Ctx.Replay != null && Ctx.Replay.On && _l.WatchingComparison && !HudEditing; }
        }

        private CollectiblesModule _hundred;
        private CollectiblesModule Hundred
        {
            get
            {
                if (_hundred == null) _hundred = Host.Find<CollectiblesModule>();
                return _hundred;
            }
        }

        /// One 100% line: its name left, the number right (green when complete); the found number rolls.
        private void DrawHundredLine(HundredTimerLine line, float x, float y, float w)
        {
            GUIStyle st = line.Complete ? _tColour[(int)SplitColour.AheadGaining] : _tCell;
            CrispText.Label(new Rect(x, y, w - 90f, LineH), line.LabelText, _tLineLabel);
            CrispText.Label(new Rect(x, y, w, LineH), line.Suffix, st);
            float sw = CrispText.CalcSize(st, line.Suffix).x;
            RollDraw.Draw(new Rect(x, y, w - sw, LineH), line.Roll, st, Time.unscaledTime);
        }

        private readonly Dictionary<string, GUIContent> _hundredLabels = new Dictionary<string, GUIContent>();

        /// Edit HUD: tick the 100% total, a block or a group as a line under the clock.
        private float DrawHundredPicks(float y, float w)
        {
            CollectiblesModule hundred = Hundred;
            if (hundred == null) return y;
            IList<HundredChoice> choices = hundred.TimerChoices();
            for (int i = 0; i < choices.Count; i++)
            {
                GUIContent label;
                if (!_hundredLabels.TryGetValue(choices[i].Key, out label))
                {
                    label = new GUIContent((choices[i].Indented ? "    " : " ") + choices[i].Label);
                    _hundredLabels[choices[i].Key] = label;
                }
                bool on = hundred.TimerLineOn(choices[i].Key);
                bool v = EditRows.Tick(ref y, w, on, label);
                if (v != on) hundred.ToggleTimerLine(choices[i].Key);
            }
            return y;
        }

        private static readonly GUIContent AbortedText = new GUIContent("ABORTED");
        private static readonly Color SeparatorColour = new Color(1f, 1f, 1f, 0.12f);
        private static readonly Color DarkBand = new Color(0f, 0f, 0f, 0.55f);

        /// The current split's band, in every look: a tint, never a dark one.
        private static Color CurrentBand { get { return new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0.22f); } }

        // Nothing dark of its own behind a delta: the Backdrop slider alone says how dark
        // the timer is (author, 2026-12-22, T-1073; a pad for contrast was here since run 32).

        /// One split: the current one on a band with the accent bar, the ones
        /// to come faded. The compact list is right-aligned and its band ends
        /// at the split's name.
        private void DrawTimerRow(int r, float x, float w, float ix, float iw, float y, float nameW, float cellsX, float colW, TimerLook look)
        {
            bool cur = _rowCurrent[r];
            bool future = !cur && !_rowReached[r];
            GUIStyle nameSt = future ? _tNameDim : _tName;
            if (look == TimerLook.Compact)
            {
                GUIContent shown = RowName(r, cellsX - ix - 8f);
                float nw = CrispText.CalcSize(_tName, shown).x;
                float nx = Mathf.Max(ix, cellsX - nw - 8f);
                if (cur)
                {
                    Band(new Rect(nx - 6f, y, x + w - (nx - 6f), RowH), CurrentBand);
                    Band(new Rect(x + w - 3f, y, 3f, RowH), UiKit.Accent);
                }
                CrispText.Label(new Rect(nx, y, cellsX - nx, RowH), shown, nameSt);
            }
            else
            {
                if (cur)
                {
                    Band(new Rect(x, y, w, RowH), CurrentBand);
                    Band(new Rect(x, y, 3f, RowH), UiKit.Accent);
                }
                CrispText.Label(new Rect(ix, y, nameW, RowH), RowName(r, nameW - 8f), nameSt);
            }
            float cx = cellsX;
            for (int c = 0; c < ColCount; c++)
            {
                if (!ColShown(c)) continue;
                GUIStyle st = future ? _tCellDim : _tCell;
                GUIContent cell = _cells[r * ColCount + c];
                if (c == (int)Col.Delta || c == (int)Col.SegmentDelta)
                    st = (future ? _tColourDim : _tColour)[(int)_rowColours[r]];
                CrispText.Label(new Rect(cx, y, colW, RowH), cell, st);
                cx += colW;
            }
        }

        /// Row r's name as drawn: cut with "..." to `room` (the gap before the
        /// numbers kept), measured only when the name, the room or the size moved.
        private GUIContent RowName(int r, float room)
        {
            while (_rowShown.Count <= r) { _rowShown.Add(new GUIContent("")); _rowCuts.Add(new CutMemo()); }
            if (_nameWidth == null) _nameWidth = NameWidth;
            if (_rowCuts[r].Update(_rowNames[r].text, Mathf.Floor(room), _tName.fontSize, _nameWidth))
                _rowShown[r].text = _rowCuts[r].Text;
            return _rowShown[r];
        }

        private float NameWidth(string s)
        {
            _nameMeasure.text = s;
            return CrispText.CalcSize(_tName, _nameMeasure).x;
        }

        // --- Edit HUD's Timer page (T-0743) ---------------------------------------------
        //
        // The timer is switched on and set up where it is shown (author,
        // 2026-10-10, T-0257): picked in Edit HUD's list, its options are one
        // flat page (mock docs/mocks/T-0712-edithud.html rev 1b) while it
        // redraws on screen. A layout hides the options it does not use and
        // never rewrites them (Data/EditHudLayout.Uses).

        private static readonly GUIContent ElementTitle = new GUIContent("Timer");
        private static readonly GUIContent[] LookChoices =
        {
            new GUIContent("PANEL"), new GUIContent("COMPACT"), new GUIContent("CLOCK")
        };
        private readonly GUIContent _rowsShown = new GUIContent("");
        private int _rowsShownFor = -1;
        private static readonly GUIContent[] ClockChoices = { new GUIContent("IN THE TIMER"), new GUIContent("ON ITS OWN") };
        private static readonly GUIContent LiveDeltaText = new GUIContent("Live delta");
        private static readonly GUIContent LiveDeltaTip = new GUIContent(
            "Ahead or behind right now, from the player's place on the comparison's path. A dash off it.");
        private static readonly GUIContent LiveDeltaNeedsText = new GUIContent("Needs a recording: PB, last run or a runner");
        private static readonly GUIContent[] DecimalChoices = { new GUIContent("0"), new GUIContent("1"), new GUIContent("2"), new GUIContent("3") };
        private static readonly GUIContent[] ColourNames = { new GUIContent("Ahead"), new GUIContent("Behind"), new GUIContent("Best segment") };
        private readonly List<GUIContent> _orderLabels = new List<GUIContent>();
        private readonly List<bool> _orderOn = new List<bool>();
        private readonly Dictionary<int, GUIContent> _valueLabels = new Dictionary<int, GUIContent>();

        public int ElementOrder { get { return 0; } }
        public GUIContent ElementName { get { return ElementTitle; } }
        public bool ElementOn { get { return _splitsPanel.Value; } }
        /// The panel as drawn this frame or the last; empty once it stops
        /// drawing (a spot cleared, the results showing), so the held 100%
        /// list does not keep room for a panel that is gone (T-0752 F5).
        public Rect ElementRect { get { return Time.frameCount - _panelDrawnFrame <= 2 ? _panelDrawn : new Rect(); } }
        public GUIContent ElementSummary { get { return LookChoices[(int)Look]; } }

        public void SetElementOn(bool on)
        {
            if (_splitsPanel.Value != on) _splitsPanel.Value = on;
        }

        public float DrawElementPage(float y, float w)
        {
            return Ctx.Settings.DrawPageAt(SettingsPages.EditTimer, 0f, y, w);
        }

        // The Timer page's rows, declared once (T-0957): the registry draws them in Edit HUD's column
        // with its bands (the same ground over every band, first included). An option a layout does
        // not use is not shown and never rewritten (Data/EditHudLayout.Uses).
        private sealed class ColumnRow
        {
            public RunTimerModule M;
            public int C;
            public bool Get() { return M._cols[C].Value; }
            public void Set(bool v) { M._cols[C].Value = v; M._splitsDirty = true; }
            public bool Shown() { return EditHudLayout.Uses(M.Look, TimerOption.Columns) && TimerLayout.ColumnOffered(C); }
        }

        private bool UsesSplitsShown() { return EditHudLayout.Uses(Look, TimerOption.SplitsShown); }
        private bool UsesColumns() { return EditHudLayout.Uses(Look, TimerOption.Columns); }
        private bool UsesUnderClock() { return EditHudLayout.Uses(Look, TimerOption.UnderTheClock); }
        private bool ClockOnItsOwnShown() { return TimerLayout.ClockOnItsOwnOffered; }
        private bool ClockColouredShown() { return TimerLayout.ClockColouredOffered; }
        private bool DeltaDecimalsShown() { return TimerLayout.DeltaDecimalsOffered; }
        private bool HundredShown() { return UsesUnderClock() && Hundred != null && !HundredTimerLines.ChooserCutToMock; }   // the chooser has no row in any mock; the lines still draw (T-0920)
        private bool LiveDeltaShown() { return UsesColumns() && TimerLayout.ColumnOffered(0); }

        private int LookNow() { return (int)Look; }
        private void SetLook(int pick)
        {
            if (pick == (int)Look) return;
            _lookCfg.Value = TimerLayout.LookNames[pick];
            _splitsDirty = true;
            Ctx.Log.LogInfo("Splits panel: look " + TimerLayout.LookNames[pick] + ".");
        }

        private GUIContent RowsShownNow()
        {
            int rows = _panelRows.Value;
            if (rows != _rowsShownFor) { _rowsShownFor = rows; _rowsShown.text = rows.ToString(); }
            return _rowsShown;
        }
        private bool CanFewerRows() { return _panelRows.Value > MinPanelRows; }
        private bool CanMoreRows() { return _panelRows.Value < MaxPanelRows; }
        private void StepRows(int step)
        {
            _panelRows.Value = Mathf.Clamp(_panelRows.Value + step, MinPanelRows, MaxPanelRows);
            _splitsDirty = true;
            Ctx.Log.LogInfo("Splits panel: " + _panelRows.Value + " splits shown.");
        }

        private int ClockNow() { return _timerInPanel.Value ? 0 : 1; }
        private void SetClock(int clock) { if (clock != ClockNow()) SetTimerInPanel(clock == 0); }
        private bool ClockColourNow() { return _clockColourCfg.Value; }
        private void SetClockColour(bool v) { if (v != _clockColourCfg.Value) _clockColourCfg.Value = v; }
        private int TimeDecimalsNow() { return Mathf.Clamp(TimeDecimals.Value, 0, 3); }
        private void SetTimeDecimals(int td) { if (td != TimeDecimals.Value) { TimeDecimals.Value = td; _splitsDirty = true; } }
        private int DeltaDecimalsNow() { return Mathf.Clamp(DeltaDecimals.Value, 0, 3); }
        private void SetDeltaDecimals(int dd) { if (dd != DeltaDecimals.Value) { DeltaDecimals.Value = dd; _splitsDirty = true; } }
        private float OpacityNow() { return Opacity; }
        private GUIContent OpacityShownNow() { return _opacityText; }
        private void SetOpacity(float op)
        {
            // Written half a second after the last move (FlushSplitSettings).
            ConfigEntry<float> e = OpacityEntry;
            if (_opacityPending && !ReferenceEquals(_opacityFor, e)) WriteOpacity();   // the other look's last move first
            _opacityFor = e;
            _opacityNow = Mathf.Round(op * 100f) / 100f;
            _opacityPending = true;
            _writeAt = Time.unscaledTime + 0.5f;
        }
        private bool HeadingsNow() { return _headingsCfg.Value; }
        private void SetHeadings(bool v) { if (v != _headingsCfg.Value) _headingsCfg.Value = v; }

        private void DeclareEditRows(SettingsRegistry s)
        {
            s.PageBands(SettingsPages.EditTimer, EditRows.BandGap, EditRows.BandGap);
            // Edit HUD lists the Timer whatever Overlay features says, as before: no feature gate on its rows
            s.Choice(this, SettingGroups.TimerLayout, 10, "edit.timer.look", "", LookChoices, LookNow, SetLook).Rows(MenuRows.SideRow).OfFeature(ForestOverlay.Data.Feature.None);
            s.Stepper(this, SettingGroups.TimerLayout, 20, "edit.timer.rows", "Splits shown", RowsShownNow, CanFewerRows, CanMoreRows, StepRows)
                .Rows(MenuRows.SideRow).Shown(UsesSplitsShown).OfFeature(ForestOverlay.Data.Feature.None);
            s.Choice(this, SettingGroups.TimerLayout, 30, "edit.timer.clock", "Clock", ClockChoices, ClockNow, SetClock)
                .Rows(MenuRows.SideRow).Shown(ClockOnItsOwnShown).OfFeature(ForestOverlay.Data.Feature.None);
            s.Tick(this, SettingGroups.TimerLayout, 40, "edit.timer.clockColour", "Clock coloured ahead / behind", ClockColourNow, SetClockColour)
                .Rows(MenuRows.SideRow).Shown(ClockColouredShown).OfFeature(ForestOverlay.Data.Feature.None);
            // one Decimals row as the mock while Delta decimals is cut (T-0849)
            s.Choice(this, SettingGroups.TimerLayout, 50, "edit.timer.decimals", TimerLayout.DeltaDecimalsOffered ? "Time decimals" : "Decimals", DecimalChoices, TimeDecimalsNow, SetTimeDecimals)
                .Rows(MenuRows.SideRow).SetOnLit().OfFeature(ForestOverlay.Data.Feature.None);
            s.Choice(this, SettingGroups.TimerLayout, 60, "edit.timer.deltaDecimals", "Delta decimals", DecimalChoices, DeltaDecimalsNow, SetDeltaDecimals)
                .Rows(MenuRows.SideRow).SetOnLit().Shown(DeltaDecimalsShown).OfFeature(ForestOverlay.Data.Feature.None);
            s.Fraction(this, SettingGroups.TimerLayout, 70, "edit.timer.backdrop", "Backdrop", OpacityNow, OpacityShownNow, 0f, 100f, SetOpacity)
                .Rows(MenuRows.SideRow).OfFeature(ForestOverlay.Data.Feature.None);

            for (int c = 0; c < ColCount; c++)
            {
                ColumnRow row = new ColumnRow { M = this, C = c };
                s.Tick(this, SettingGroups.TimerColumns, 10 + c * 10, "edit.timer.col" + c, ColOptions[c], row.Get, row.Set).Rows(MenuRows.SideRow).Shown(row.Shown).OfFeature(ForestOverlay.Data.Feature.None);
            }
            // the mock's order: Delta, Live delta (T-0845)
            s.Part(this, SettingGroups.TimerColumns, 15, "edit.timer.liveDelta", DrawLiveDeltaPart).Shown(LiveDeltaShown).OfFeature(ForestOverlay.Data.Feature.None);
            s.Tick(this, SettingGroups.TimerColumns, 1000, "edit.timer.headings", "Headings", HeadingsNow, SetHeadings).Rows(MenuRows.SideRow).Shown(UsesColumns).OfFeature(ForestOverlay.Data.Feature.None);

            s.Part(this, SettingGroups.TimerUnder, 10, "edit.timer.order", DrawClockOrderPart).Shown(UsesUnderClock).OfFeature(ForestOverlay.Data.Feature.None);
            s.Part(this, SettingGroups.TimerHundred, 10, "edit.timer.hundred", DrawHundredPart).Shown(HundredShown).OfFeature(ForestOverlay.Data.Feature.None);
            s.Part(this, SettingGroups.TimerColours, 10, "edit.timer.colours", DrawColourPart).OfFeature(ForestOverlay.Data.Feature.None);
        }

        private float DrawLiveDeltaPart(float x, float y, float w) { return DrawLiveDeltaTick(y, w); }
        private float DrawClockOrderPart(float x, float y, float w) { return DrawClockOrder(y, w); }
        private float DrawHundredPart(float x, float y, float w) { return DrawHundredPicks(y, w); }
        private float DrawColourPart(float x, float y, float w) { return DrawColourChoices(x, y, w); }

        /// Live delta (T-0745), a column of the current split's cell: a
        /// times-only comparison has no path, so the tick is greyed with what
        /// it needs under it.
        private float DrawLiveDeltaTick(float y, float w)
        {
            bool fits = LiveDelta.Fits(ReferenceKind);
            bool wasEnabled = GUI.enabled;
            if (!fits) GUI.enabled = false;
            float ldY = y;
            bool ld = EditRows.Tick(ref y, w, _liveDeltaCfg.Value, LiveDeltaText);
            GUI.enabled = wasEnabled;
            UiKit.Hint(new Rect(0f, ldY, w, y - ldY), LiveDeltaTip);
            if (!fits) y += UiText.Draw(18f, y, w - 18f, LiveDeltaNeedsText) + 4f;
            if (ld != _liveDeltaCfg.Value)
            {
                _liveDeltaCfg.Value = ld;
                _splitsDirty = true;
                Ctx.Log.LogInfo("Splits panel: live delta " + (ld ? "on" : "off") + ".");
            }
            return y;
        }

        /// The lines under the clock and the values placed in the timer, one
        /// list: a tick shows or hides a line or a value (a hidden value keeps
        /// its place in the timer), the grip drags a row to a new place.
        private float DrawClockOrder(float y, float w)
        {
            RefreshClockOrder();
            _orderLabels.Clear();
            _orderOn.Clear();
            for (int k = 0; k < _orderItems.Count; k++)
            {
                int item = _orderItems[k];
                if (item >= 0)
                {
                    _orderLabels.Add(_lineOptionText[item]);
                    _orderOn.Add(_lines2[item].Value);
                }
                else
                {
                    int li = -item - 1;
                    GUIContent label;
                    if (!_valueLabels.TryGetValue(li, out label))
                    {
                        label = new GUIContent(HudLines.All[li].Name);
                        _valueLabels[li] = label;
                    }
                    if (HudLines.IsItemSlot(li))
                    {
                        // A tracked item reads by its name (T-0752).
                        string said = ItemWords.Say(Host.Hud.Settings.ItemName(li - HudLines.ItemFirst));
                        if (label.text.Length != said.Length + 1 || string.CompareOrdinal(label.text, 1, said, 0, said.Length) != 0) label.text = " " + said;
                    }
                    _orderLabels.Add(label);
                    _orderOn.Add(ValueShown(li));
                }
            }
            int ticked, from, to;
            y = Host.Hud.Widgets.OrderList(y, w, _orderLabels, _orderOn, out ticked, out from, out to);
            if (ticked >= 0 && ticked < _orderItems.Count)
            {
                int item = _orderItems[ticked];
                if (item >= 0)
                {
                    _lines2[item].Value = !_lines2[item].Value;
                    _splitsDirty = true;
                    _playtimeShown = -1;
                }
                else
                {
                    // Hidden, still in the timer's list (T-0743, the lean direction): ticked again, it shows there.
                    int li = -item - 1;
                    bool now = !ValueShown(li);
                    Host.Hud.Settings.SetShows(li, now);
                }
            }
            if (from >= 0 && EditHudLayout.Move(_orderEntries, from, to))
            {
                _clockOrderCfg.Value = EditHudLayout.Format(_orderEntries);
                _orderFrom = null;   // rebuilt from the new text
                Ctx.Log.LogInfo("Splits panel: order under the clock " + _clockOrderCfg.Value + ".");
            }
            return y;
        }

        private bool ValueShown(int li)
        {
            HudSettings s = Host.Hud.Settings;
            return s.Shows(li);
        }

        private Rect _panelDrawn;   // the splits panel as last drawn (virtual pixels)
        private int _panelDrawnFrame = -100;

        /// Pops the timer out (the HUD's Run timer value, switched on and placed
        /// under the panel) or puts it back in the panel (the value back in the
        /// column, where it shows nothing while the panel has the timer).
        private void SetTimerInPanel(bool inPanel)
        {
            _timerInPanel.Value = inPanel;
            _splitsDirty = true;
            int line = HudLines.IndexOfKey("ShowRunTimer");
            HudWidgets widgets = Host.Hud.Widgets;
            HudSettings settings = Host.Hud.Settings;
            if (inPanel)
            {
                widgets.Attach(line);
                Ctx.Log.LogInfo("Splits panel: run timer in the panel.");
                return;
            }
            if (!settings.Shows(line)) settings.SetShows(line, true);
            if (!widgets.IsFree(line))
            {
                UiScale ui = HudUi;
                Rect p = _panelDrawn.width > 0f ? _panelDrawn : new Rect(ui.VW - 320f, 140f, 300f, 200f);
                float y = p.yMax + 6f;
                if (y > ui.VH - 60f) y = Mathf.Max(0f, p.y - 60f);
                widgets.Detach(line, ui.ToRefX(p.x), ui.ToRefY(y), 2f);
            }
            Ctx.Log.LogInfo("Splits panel: run timer on its own (the HUD's Run timer value).");
        }

        // The three colours (ahead, behind, a best segment) on the kit (T-0773; mock
        // T-0712-edithud.html COLOURS): a row each, the name at the left, the colour as one
        // square at the right; a click opens the presets in place under it (the list form,
        // T-0774), the current one framed in yellow, a click on one sets it and closes them.
        // Any other colour is typed in the config (#RRGGBB).
        private int _colourOpen = -1;

        private float DrawColourChoices(float x, float y, float w)
        {
            if (_colourEntries == null) _colourEntries = new[] { _aheadCfg, _behindCfg, _goldCfg };
            ConfigEntry<string>[] entries = _colourEntries;
            uint[] defaults = ColourDefaults;
            RowLook k = MenuRows.SideRow;
            const float SwW = 16f, SwH = 10f, Sz = 14f, Step = 20f;
            for (int r = 0; r < entries.Length; r++)
            {
                uint current = HudTrend.ParseOr(entries[r].Value, defaults[r]);
                bool open = _colourOpen == r;
                Rect row = new Rect(x, y, w, k.H);
                MenuRows.RowLine(x, y, w);
                bool hot = MenuRows.Hot(row);
                MenuRows.Text(new Rect(x, y, w - SwW - 20f, k.H), ColourNames[r], k.Label, TextAnchor.MiddleLeft, open ? MenuRows.Yellow : hot ? MenuRows.Hover : MenuRows.White, false);
                MenuRows.Fill(new Rect(x + w - MenuRows.Inset - SwW, y + (k.H - SwH) * 0.5f, SwW, SwH), Rgb(current));
                if (MenuRows.Click(row)) _colourOpen = open ? -1 : r;
                y += k.H;
                if (!open) continue;

                // the presets, in place under the row: the colour's own default first
                float sx = x;
                for (int p = 0; p < ColourPresets.Length; p++)
                {
                    if (sx + Sz > x + w) { sx = x; y += Step; }
                    uint pc = p == 0 ? defaults[r] : ColourPresets[p];
                    Rect sw = new Rect(sx + 3f, y + 3f, Sz, Sz);
                    bool on = pc == current, sh = MenuRows.Hot(sw);
                    if (on || sh) MenuRows.Frame(new Rect(sw.x - 3f, sw.y - 3f, sw.width + 6f, sw.height + 6f), on ? MenuRows.Yellow : MenuRows.Hover);
                    MenuRows.Fill(sw, Rgb(pc));
                    if (MenuRows.Click(sw))
                    {
                        _colourOpen = -1;
                        if (!on)
                        {
                            entries[r].Value = HudTrend.Format(pc);
                            _splitsDirty = true;
                            Ctx.Log.LogInfo("Splits panel: " + ColourNames[r].text.ToLowerInvariant() + " colour " + entries[r].Value + ".");
                        }
                    }
                    sx += Step + 4f;
                }
                y += Step + 6f;
            }
            return y + 4f;
        }

        private static Color Rgb(uint c) { return new Color(UiPalette.R(c), UiPalette.G(c), UiPalette.B(c), 1f); }

        private ConfigEntry<string>[] _colourEntries;
        private static readonly uint[] ColourDefaults = { SplitColours.DefaultAhead, SplitColours.DefaultBehind, SplitColours.DefaultGold };

        // The swatches after each colour's own default (the first).
        private static readonly uint[] ColourPresets =
        {
            0, 0x33DD55FF, 0xFF4444FF, 0x3399FFFF, 0xFFDD33FF, 0xFF9933FF, 0x33DDDDFF, 0xDD55DDFF, 0xFFFFFFFF
        };

        // --- the runner name (Settings) ------------------------

        /// The name your attempts and uploads carry (T-0257: it lived in the
        /// splits options; the site is where it shows). Filled from Tick.
        private GUIStyle _nameLabel, _nameField;
        private object _nameStylesFor;

        public float DrawRunnerName(float y, float w)
        {
            // the tab's font (UiKit.Style), 14 like the Runs tab's other controls
            if (!ReferenceEquals(_nameStylesFor, UiKit.Palette) || _nameLabel == null)
            {
                _nameStylesFor = UiKit.Palette;
                _nameLabel = UiKit.Style(GUI.skin.label);
                _nameLabel.fontSize = 14;
                _nameField = UiKit.Style(GUI.skin.textField);
                _nameField.fontSize = 14;
            }
            WinPx.Label(new Rect(0, y, 110, 24), "Runner name", _nameLabel);
            if (_runnerEdit == null) _runnerFill = true;
            else
            {
                string typed = WinPx.TextField(new Rect(114, y - 2, Mathf.Min(260f, Mathf.Max(80f, w - 124f)), 26), _runnerEdit, _nameField);
                if (typed != _runnerEdit)
                {
                    _runnerEdit = typed;
                    // The Steam name (or nothing) is stored as "", so the
                    // name follows a Steam rename; anything else is kept.
                    string t = typed.Trim();
                    _pendingName = t.Length == 0 || t == _steamName ? "" : t;
                    _writeAt = Time.unscaledTime + 0.5f;
                }
            }
            y += 26f;
            if (_steamName == null && _runnerEdit != null && _runnerEdit.Trim().Length == 0) y += UiText.Draw(0, y, w, _noSteamHint);
            return y + 4f;
        }
    }
}
