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

        /// FinishedRuns when Stats was built: Stats is the one from before the runs since (golds
        /// and the finish's PB are judged against it), so the Runs tab builds its own (I-1502).
        public int StatsFinishedRuns { get; private set; }

        /// Stats from every attempt now, the runs finished since the last build included; null with
        /// no segment.
        public SplitStats StatsNow()
        {
            int rows = SplitRows;
            if (rows <= 0) return null;
            SplitStats s = SplitStats.Build(Attempts, rows - 1);
            _l.StatsBuilt(s);   // the practice golds and the website's own best, as ResetSplits adds them
            return s;
        }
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
        // A new best finished since Stats was built (at the run's start): the PB the splits compare
        // against is the one before it, until the next run (T-1145; WATCH of that best said VS PB).
        private bool _pbSinceStats, _titlePbSince;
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
            Host.Hud.Widgets.ClockInTimer = () => TimerInPanel;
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
            profiles.RegisterProfileX(_panelX, _panelWidth, MinPanelW);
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
            StatsFinishedRuns = FinishedRuns;
            _timesRun = System.DateTime.MinValue;
            _pbSinceStats = false;   // built from every attempt, the last best included
            _cpSoundPending = false;   // a restart just after a split: its checkpoint sound is not played (T-1148 checker)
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
            _timesRun = done.RecordedUtc;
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
            AskedEnds();   // before anything is read or loaded for what comes next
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

        public float[] ComparisonSplits() { return CompareOf(Stats, false); }

        // When the run whose times show (Times) was recorded; MinValue while they are no finished run's.
        private System.DateTime _timesRun = System.DateTime.MinValue;

        /// The run line is the very run whose times show (a new best, Compare to Last, or the one nearest the average): the times that
        /// run was up against, as the finish screen's deltas (Stats is the one from before it); null otherwise.
        /// A line that is the personal best's under another comparison (best segments, LiveSplit, a board run)
        /// keeps the personal best's times, as its labels do in the run (T-2877).
        public float[] TimesBeforeLastRun
        {
            get
            {
                if (ReferenceAttempt == null || Stats == null || _timesRun == System.DateTime.MinValue || ReferenceAttempt.RecordedUtc != _timesRun) return null;
                switch (ReferenceKind)
                {
                    case Reference.Last:
                    case Reference.Average: return CompareOf(Stats, false);
                    default: return Stats.PbSplits;
                }
            }
        }

        // `view`: another spot's stats shown for a WATCHed attempt (T-1284): the board run, another
        // runner and LiveSplit belong to the timer's own spot, so a view compares to its personal best.
        private float[] CompareOf(SplitStats st, bool view)
        {
            if (st == null) return null;
            if (view)
            {
                switch (ReferenceKind)
                {
                    case Reference.Last: return st.LastSplits;
                    case Reference.Average: return st.AverageSplits;
                    case Reference.BestSegments: return st.BestSegmentSplits;
                    default: return st.PbSplits;
                }
            }
            switch (ReferenceKind)
            {
                case Reference.Last: return st.LastSplits;
                case Reference.Average: return st.AverageSplits;
                case Reference.BestSegments: return st.BestSegmentSplits;
                case Reference.Board: return _boardCmp != null ? _boardCmp.Splits(st.Rows) : st.PbSplits;
                case Reference.Runner:
                case Reference.LiveSplit: return _l.ExternalSplits(ReferenceKind) ?? st.PbSplits;
                default: return st.PbSplits;
            }
        }

        // --- a WATCHed attempt of another spot (T-1284) ---------------------------------
        // The author watched an online run of a spot the timer did not have (2026-12-22): no timer.
        // The panel shows that spot from its own attempts while the replay plays; the timer's own
        // spot, attempts, finished run and lines are left as they are.
        private SplitStats _viewStats;
        private bool _viewing;   // the panel shows another spot: its lines from your own spot's history are left out
        private int _viewAttempts;
        private string _viewFor;

        /// The spot whose splits the panel shows for a WATCHed attempt, when the timer has another, another version or none.
        private Segment ViewSpot
        {
            get
            {
                Segment ws = _l.WatchedRun != null ? _l.WatchedSpot : null;
                return ws != null && ws.IsTimed && (Segment == null || Segment.Id != ws.Id || _l.WatchedSpotFromSite) ? ws : null;
            }
        }

        /// `s`'s stats from the runner's own attempts of its route, read once per spot.
        private SplitStats ViewStats(Segment s)
        {
            string route = s.RouteFingerprint();
            string key = s.Id + "|" + route + "|" + s.Checkpoints.Count;
            if (key == _viewFor) return _viewStats;
            _viewFor = key;
            List<Attempt> all = Store.LoadAll(s.Id, true);
            string own = RunnerIdNow(), previous = PreviousRunnerIdNow();
            List<Attempt> mine = new List<Attempt>();
            OwnRunData.Pick(all, route, own, previous, mine, null);   // the one rule (T-2554)
            _viewStats = SplitStats.Build(mine, s.Checkpoints.Count);
            _viewAttempts = mine.Count;
            Ctx.Log.LogInfo("Timer: showing '" + s.Id + "' for the replay (" + mine.Count + " attempt(s) of yours" + (Segment != null ? "; the timer keeps '" + Segment.Id + "'" : "") + ").");
            return _viewStats;
        }

        private string ViewComparisonName()
        {
            switch (ReferenceKind)
            {
                case Reference.Last: return "Last run";
                case Reference.Average: return "Average";
                case Reference.BestSegments: return "Best segments";
                default: return "Personal best";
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

        /// The Runs tab opened again: the note was for the pick that caused it, not for later (I-1503).
        public void ForgetBoardComparisonNote() { BoardComparisonNote = ""; }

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
            BoardComparisonNote = "Back to Best: " + why + ".";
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
            if (ComparisonLocked)   // as the Runs tab and `compare`: not while an attempt is open
            {
                Ctx.Notice.Show(NoticeKind.NotDone, "COMPARISON NOT CHANGED", "a run is on, end it first");
                return;
            }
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
            // Watching a replay, the panel shows the watched run's splits as its
            // clock reaches them (author, 2026-10-16), as a live run would: the
            // comparison, or another attempt of this spot WATCHed from the list.
            Attempt watched = _l.WatchedRun;
            bool watching = watched != null;
            if (!_splitsDirty && !((running || watching) && Time.unscaledTime >= _nextSplitText)) return;
            if (!_splitsDirty && !HudEditing && !PanelShowing) return;
            _splitsDirty = false;
            _nextSplitText = Time.unscaledTime + 0.1f;

            Segment view = watching ? ViewSpot : null;
            if (view == null) _viewFor = null;   // read again next time: runs finished since, a new runner name
            _viewing = view != null;
            Segment seg = view ?? Segment;
            SplitStats stats = view != null ? ViewStats(view) : Stats;
            int rows = view != null ? view.Checkpoints.Count + 1 : SplitRows;
            float[] compare = view != null ? CompareOf(stats, true) : ComparisonSplits();
            if (seg == null || stats == null || compare == null || (view == null && rows != Times.Length) || rows != stats.Rows)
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
                ReplayBar.WatchTimes(watched.Splits, watched.Duration, _l.WatchClock, _watchTimes);
                shownTimes = _watchTimes;
                elapsed = _l.WatchClock;
            }
            bool live = running || watching;
            if (_rowsData.Length != rows) _rowsData = new SplitRow[rows];
            _summary = SplitTable.Fill(stats, compare, shownTimes, live, elapsed, _rowsData);
            // The live delta in the current split's cell (T-0745), one decimal.
            int liveRow = running && !watching && LiveDeltaInSplits ? SplitTable.WithLiveDelta(_rowsData, LiveDeltaNow) : -1;
            string compareName = view != null ? ViewComparisonName() : ComparisonName();
            bool pbSince = view == null && _pbSinceStats;
            // A run resumed from a checkpoint says so here (it was appended
            // to the HUD's clock before T-0336).
            int from = running && Run.ResumedFrom >= 0 ? Run.ResumedFrom : -1;
            // The category is the title, the comparison under it (T-0742).
            // Nothing to compare against (a first run): no VS words (tester run 30).
            bool hasCompare = false;
            for (int i = 0; i < compare.Length; i++) if (!float.IsNaN(compare[i])) { hasCompare = true; break; }
            if (!ReferenceEquals(seg.Name, _titleFor) || !string.Equals(compareName, _titleVs) || from != _titleFrom || hasCompare != _titleHasCompare || pbSince != _titlePbSince)
            {
                _titleFor = seg.Name;
                _titleVs = compareName;
                _titleFrom = from;
                _titleHasCompare = hasCompare;
                _titlePbSince = pbSince;
                _catTitle.text = seg.Name;
                string vs = hasCompare ? TimerLayout.VsLine(compareName, pbSince) : "";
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
                string rowName = seg.SplitName(r);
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
            int finishedCount = view != null ? _viewAttempts : Attempts.Count;
            int started = view != null ? finishedCount : Mathf.Max(Started, Attempts.Count);
            if (started != _attemptsLineStarted || finishedCount != _attemptsLineCount)
            {
                _attemptsLineStarted = started;
                _attemptsLineCount = finishedCount;
                _lineValues[(int)Line.Attempts].text = TimerLayout.AttemptsText(started, finishedCount);
            }
            if (view == null) RefreshHistoryLines(rows, running);
        }
    }
}
