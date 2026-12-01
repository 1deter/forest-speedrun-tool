using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Timed practice runs, driven by a segment's triggers.
    //
    // Teleporting to a timed segment ARMS a run. The clock starts when the
    // segment's start trigger fires - usually walking out of the start
    // zone - so lining up costs nothing. Checkpoints split, the end
    // trigger finishes, and the attempt is compared against the best for
    // that segment.
    //
    // Attempts are keyed on the SEGMENT ID, not on a position or a name,
    // because that is what makes two people's runs of the same route
    // comparable.
    //
    // A segment with no triggers is just a teleport; this module ignores
    // it rather than inventing a run around it.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule : OverlayModule, IRunTimer
    {
        public override ModuleKind Kind { get { return ModuleKind.Practice; } }

        public enum Reference { Best, Last, Average, BestSegments, Runner, LiveSplit }

        public override string Id { get { return "practicerun"; } }
        public override string DisplayName { get { return "Practice runs"; } }
        public override bool HasTab { get { return true; } }
        public override string TabTitle { get { return "Runs"; } }
        public override int TabOrder { get { return 30; } }

        /// Off until asked for: otherwise every teleport arms a run whether
        /// or not one was wanted.
        public bool Enabled;

        /// Who armed the run: F9, or a run spot's run start in run mode,
        /// which times it whatever F9 says (Data/RunTiming).
        private ArmSource _armSource = ArmSource.None;

        /// The timer works: F9 on, or a run mode run while run mode is on.
        /// Gates the triggers, the HUD's Run line, splits and results - not
        /// what else F9 does (run lines, auto-restart, the practice revive).
        private bool Timing { get { return RunTiming.TimingOn(Enabled, _armSource, Ctx.Run.Active); } }

        private readonly RunRecorder _recorder = new RunRecorder();

        // Inventory counts, recorded as changes (the website's state panel).
        private ItemCounter _items;
        private readonly List<Attempt> _attempts = new List<Attempt>();
        private AttemptStore _store;
        private PracticeModule _practice;

        // --- the segment being run ----------------------------------------
        private Segment _segment;
        private string _loadedSegmentId;
        private int _armedRevision;
        private string _armedCheckpoints = "";

        // The level a run was armed in (build index: an int, no string per
        // tick). Quitting to the title screen kept the run's clock going and
        // its line drawn there (author, v0.24.7); a load restore reloads the
        // same level, so its index does not change.
        private int _armedScene = -1;
        private string _armedRoute = "";
        private int _otherRouteCount;

        private TriggerState _startState;
        // Checkpoints in order, then the end - see Data/SplitSequence.
        private readonly SplitSequence _sequence = new SplitSequence();
        private readonly OccurrenceGate _occurrence = new OccurrenceGate();

        private LiveItemCounts _live;
        private readonly ItemSnapshot _baseline = new ItemSnapshot();
        private readonly List<int> _referencedItemIds = new List<int>();
        private readonly List<float> _splits = new List<float>();

        // --- comparison ----------------------------------------------------
        private Attempt _reference;
        private Reference _referenceKind = Reference.Best;
        private int _deltaHint;
        private float _delta;
        private bool _hasDelta;

        private string _status = "";

        // Auto-restart (runner maks, author 2026-09-23: one global setting,
        // off until ticked; it acts for load-mode start states too). The
        // time shows as a notice and the spot restarts this long after the
        // end fired - "a 0.4 s text of your time and then you're ready to go
        // again".
        private const float AutoRestartDelay = 0.4f;
        private ConfigEntry<bool> _autoRestart;
        // Kept across launches (runner maks, twice: practice mode and run
        // lines came back off; v0.24.191).
        private ConfigEntry<bool> _practiceModeCfg, _showLinesCfg, _ownLineLiveCfg, _keepDoneCfg;
        private ConfigEntry<string> _compareCfg;
        private float _autoRestartAt;

        // Game events: how many of Ctx.Events have been evaluated, and a
        // line for the tab saying the hooks are alive and what fired last.
        private int _eventsSeen;
        // Runs started on this segment, finished or not (AttemptStore
        // started.txt); never fewer than the finished ones on file.
        private int _started;

        // `event autosplit` (v0.24.186, a LiveSplit import): what in the
        // segment's autosplit list splits, with the ASL's per-run memory
        // (Data/AutoSplitWatch); one split per frame at most, as the ASL.
        private readonly AutoSplitWatch _auto = new AutoSplitWatch();
        private int _autoFrame = -1;
        private int _eventLineBuiltFor = -1;
        private string _eventLine = "";
        private float _tabW;
        private float _tabH;
        private Vector2 _scroll;
        private Vector2 _pageScroll;
        private float _pageH;
        private GUIStyle _rowStyle;

        // Run line rendering.
        private GameObject _lineHost;
        private RunLineBehaviour _lines;
        private bool _showLines = true;
        private Attempt _lineSource;
        // Appended to, not rebuilt - see Data/LineBuffer.
        private readonly LineBuffer _referenceLine = new LineBuffer();
        private readonly LineBuffer _currentLine = new LineBuffer();
        // The last run cut short (a restart, an abort, a death) - kept to
        // see where it went wrong (maks, sxczurass; v0.24.200).
        private readonly LineBuffer _failedLine = new LineBuffer();
        private readonly LineBuffer _doneLine = new LineBuffer();   // the just-finished run's own line (T-0410)
        private bool _failedFromOtherSegment;   // set around ArmRun when the Go switched segments
        private int _ghostHint;

        // ------------------------------------------------------------------
        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);

            _store = new AttemptStore(ctx.Log, ctx.ConfigDirectory);
            _live = new LiveItemCounts(ctx.Inventory);

            _practice = Host.Find<PracticeModule>();
            if (_practice != null)
            {
                _practice.OnPlacedAtSpot += OnPlacedAtSpot;
                _practice.OnRestartStarting += OnRestartStarting;
                _practice.OnSpotDeleted += OnSpotDeleted;
            }
            else ctx.Log.LogWarning("PracticeRunModule: no PracticeModule found.");

            _lineHost = new GameObject("ForestOverlay_RunLines");
            _lineHost.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(_lineHost);
            _lines = _lineHost.AddComponent<RunLineBehaviour>();

            // Pulled only when a state sample is due (5 Hz), not read every
            // frame and thrown away.
            _recorder.StateSource = ReadState;
            _items = new ItemCounter(ctx.Log, ctx.Inventory);
            ItemCounter.Install(ctx.Log, OverlayPlugin.PluginGuid);
            _recorder.ItemSource = _items.Fill;

            // Finished runs to the website (Modules/RunUploadModule).
            _upload = Host.Find<RunUploadModule>();
            _runMode = Host.Find<RunModeModule>();
            _tas = Host.Find<TasModule>();
            // Load-removed time reads the game's load state (gotcha 16: say what it found).
            Ctx.Log.LogInfo("Load-removed time: the game's load state from " + GameLoading.Resolve() + ".");
            if (_runMode != null)
            {
                Ctx.Timer = this;
                _runMode.AttachTimer(this);
            }
            if (_upload != null)
            {
                _upload.CurrentSegment = SegmentForUpload;
                _upload.SavedRunTexts = SavedRunsForUpload;
                _upload.RunnerIdNow = RunnerIdNow;
                _upload.RunnerNameNow = RunnerNameNow;
            }

            _autoRestart = ctx.Config.Bind("Runs", "AutoRestartAtEnd", false,
                "Restart the spot (as F7 does, start state included) as soon as a timed run finishes. " +
                "The time shows on screen for a moment.");

            _practiceModeCfg = ctx.Config.Bind("Runs", "PracticeMode", false,
                "Practice mode (F9) on: teleporting to a timed segment arms a run. Kept across launches.");
            _showLinesCfg = ctx.Config.Bind("Runs", "RunLines", true, "Draw the run lines (yours and the comparison's).");
            _compareCfg = ctx.Config.Bind("Runs", "CompareTo", "Best",
                "The comparison picked in the Runs tab: Best, Last, Average or BestSegments.");
            Enabled = _practiceModeCfg.Value;
            if (Enabled) _status = "on - go to a timed segment in Practice";
            _showLines = _showLinesCfg.Value;
            try
            {
                Reference saved = (Reference)System.Enum.Parse(typeof(Reference), _compareCfg.Value, true);
                if (saved == Reference.Best || saved == Reference.Last || saved == Reference.Average || saved == Reference.BestSegments)
                    _referenceKind = saved;
            }
            catch (System.Exception) { }

            InitSplits(ctx);
            InitLineOptions(ctx);
            InitResults(ctx);
            InitCheckpoints(ctx);
            InitReplay(ctx);
            InitCamera(ctx);
            InitRecorder(ctx);   // after the camera: it shares the look and arms readers
        }

        private RunUploadModule _upload;
        private RunModeModule _runMode;

        // IRunTimer: run mode's view of the timer (T-0466).
        private System.Action<int, float> _splitReached;
        private System.Func<Segment, float, RunModeOutcome> _finished;
        long IRunTimer.TimerMs() { return TimerMsNow(); }
        long IRunTimer.TimedLoadMs() { return TimedLoadMsNow(); }
        System.Action<int, float> IRunTimer.SplitReached { get { return _splitReached; } set { _splitReached = value; } }
        System.Func<Segment, float, RunModeOutcome> IRunTimer.Finished { get { return _finished; } set { _finished = value; } }
        private TasModule _tas;

        /// Runs finished since launch (Modules/TasModule stops a recording
        /// on the next one) and the last one's time.
        public int FinishedRuns { get; private set; }
        public float LastFinishSeconds { get; private set; }

        /// A timed segment is armed or running (TAS "Record timed runs").
        public bool TimedRunArmed
        {
            get { return Timing && _segment != null && _recorder.State != RunRecorder.RunState.Idle; }
        }

        // A run a TAS replay plays: never the runner's attempt.
        private bool TasRun { get { return _tas != null && _tas.Replaying; } }

        /// The running timer in ms, -1 when none (run mode's chain).
        private long TimerMsNow()
        {
            return _recorder.State == RunRecorder.RunState.Running ? (long)System.Math.Round(_recorder.Elapsed * 1000.0) : -1;
        }

        /// Every ms of load the timer has counted, ever (run mode's `load`
        /// lines take the difference over one load).
        private long TimedLoadMsNow()
        {
            return (long)System.Math.Round(_recorder.LoadClock.Ever * 1000.0);
        }

        /// The spot the runner is on: the armed segment, else the Practice
        /// tab's current spot (practice mode off arms nothing).
        private Segment SegmentForUpload()
        {
            if (_segment != null) return _segment;
            return _practice != null ? _practice.CurrentSegment : null;
        }

        /// The runner's own saved runs only - an imported .foseg's runs are
        /// other runners' and theirs to upload.
        private List<string> SavedRunsForUpload()
        {
            Segment s = SegmentForUpload();
            if (s == null) return null;
            List<string> texts = _store.RunTexts(s.Id);
            if (texts == null) return null;
            string own = RunnerIdNow();
            List<string> mine = new List<string>(texts.Count);
            string name = RunnerNameNow();
            for (int i = 0; i < texts.Count; i++)
                if (AttemptOwners.IsOwn(AttemptOwners.RunnerIdOf(texts[i]), own))
                    mine.Add(AttemptFormat.WithRunner(texts[i], own, name));   // an old one: name it, as an export does
            return mine;
        }

        private float[] ReadState()
        {
            return Ctx.PlayerState.Read();
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            map.Add("run.toggleMode", KeyCode.F9, "Practice mode on / off", ToggleMode);
            map.Add("run.manualSplit", KeyCode.F12, "Manual split / finish", ManualAdvance);
            map.Add("run.abort", KeyCode.LeftBracket, "Abort practice run", AbortRun);
            map.Add("run.cycleComparison", KeyCode.None, "Splits: next comparison", CycleComparison);
            map.Add("run.closeResults", KeyCode.None, "Close the results panel", CloseResultsKey);
            map.Add("run.restartCheckpoint", KeyCode.None, "Restart from checkpoint (the last one used, else the latest)", RestartFromCheckpointKey);
            map.Add("tab.runs", KeyCode.None, "Open Runs tab", OpenMyTab);
            map.Add("run.replayCamera", KeyCode.None, "Replay camera on / off (watch the comparison run)", ToggleReplayCamera);
            map.Add("rec.toggle", KeyCode.None, "Recordings: record / done (no spot needed)", ToggleRecording);
        }

        public override void Shutdown()
        {
            if (_camOn) EndReplayCamera("shutdown");
            ShutdownRecorder();
            if (_lineHost != null) Object.Destroy(_lineHost);
            ItemCounter.Uninstall();
            ShutdownReplay();
        }

        // ------------------------------------------------------------------
        private void ToggleMode()
        {
            _turnedOnByRestart = false;   // F9 since: the Restart's words no longer apply
            Enabled = !Enabled;
            if (_practiceModeCfg != null && _practiceModeCfg.Value != Enabled) _practiceModeCfg.Value = Enabled;

            // A run mode run keeps its timer either way: F9 off would abort
            // the run, F9 on re-arm it mid-run.
            if (!RunTiming.ToggleTouchesRun(_armSource, Ctx.Run.Active))
            {
                _status = Enabled ? "practice mode on - this run is timed by run mode"
                                  : "practice mode off - run mode still times this run";
                return;
            }

            if (!Enabled)
            {
                RecordUnfinished("practice mode off");
                _recorder.Abort();
                _hasDelta = false;
                _armSource = ArmSource.None;
                ClearLines();
                ClearRunPreview();
                _status = "practice mode off";
                return;
            }

            _status = "on - go to a timed segment in Practice";
            OnPlacedAtSpot();
        }

        /// The Practice tab's copy of the toggle (its start strip, T-0256).
        public void TogglePracticeMode() { ToggleMode(); }

        /// A runner's Restart on a timed segment with practice mode off
        /// (Modules/PracticeModule, T-0256): on, without arming here - the
        /// restart's placement arms it at the spot. Never reached in run
        /// mode (its Restart of a plain spot is refused, a run spot is run
        /// mode's to time - Data/RunTiming).
        public void TurnOnForRestart(Segment s)
        {
            if (Enabled) return;
            Enabled = true;
            if (_practiceModeCfg != null && !_practiceModeCfg.Value) _practiceModeCfg.Value = true;
            _status = "practice mode turned on by Restart - '" + s.Name + "' is timed";
            _turnedOnByRestart = true;
            Ctx.Log.LogInfo("Run '" + s.Id + "': practice mode turned on by Restart.");
        }

        // Set by TurnOnForRestart, said and cleared by the arming that follows.
        private bool _turnedOnByRestart;

        /// The run's state for this spot, Idle when the armed run is
        /// another spot's or nothing times it (the start strip).
        public RunRecorder.RunState StateFor(Segment s)
        {
            if (s == null || !ReferenceEquals(s, _segment) || !Timing) return RunRecorder.RunState.Idle;
            return _recorder.State;
        }

        /// Called when the player is placed at the current entry.
        private void OnPlacedAtSpot()
        {
            if (_practice == null) return;
            string cause = _practice.PlaceCause.Take();   // read once, whatever happens below
            // A run spot's run start is timed whatever F9 says (run mode).
            ArmSource source = RunTiming.Source(Enabled, _practice.PlacingRunStart);
            if (source == ArmSource.None) return;

            // Before _segment / _splits move on to the new entry.
            RecordUnfinished("placed at a spot");
            Segment s = _practice.CurrentSegment;

            if (s == null || !s.IsTimed)
            {
                _armSource = Enabled ? ArmSource.Practice : ArmSource.None;
                // A plain spot is a teleport, not a run.
                _segment = null;
                _recorder.Abort();
                ClearRunPreview();
                _status = s == null
                    ? "no entry selected"
                    : "'" + s.Name + "' is a spot, not a timed segment";
                return;
            }

            _segment = s;
            _armSource = source;
            if (source == ArmSource.RunMode && !Enabled)
                Ctx.Log.LogInfo("Run '" + s.Id + "': timed by run mode (practice mode is off).");
            // Another segment's still-running attempt is not this one's failure.
            _failedFromOtherSegment = _recorder.State == RunRecorder.RunState.Running &&
                                      !(s.Id == _loadedSegmentId && s.RouteFingerprint() == _armedRoute);
            LoadAttemptsFor(s);
            ArmRun(cause);
            _failedFromOtherSegment = false;
            // Every restart holds; a Go (a plain teleport) does not.
            if (RestartHold.IsRestartCause(cause)) BeginRestartHold("start");
        }

        // Run mode ended under a run it timed: back to the runner's own F9
        // state - with F9 off the timer stops, as F9 off would stop it.
        private void RunModeEnded()
        {
            if (RunTiming.DropOnRunModeEnd(Enabled, _armSource))
            {
                if (_segment != null)
                    Ctx.Log.LogInfo("Run '" + _segment.Id + "': " +
                                    (_recorder.State == RunRecorder.RunState.Running ? "aborted" : "disarmed") +
                                    " - run mode ended, practice mode (F9) is off.");
                _autoRestartAt = 0f;
                KeepFailed();
                RecordUnfinished("run mode ended");
                _recorder.Abort();
                _hasDelta = false;
                _segment = null;
                ClearLines();
                ClearRunPreview();
                _status = "run mode ended - practice mode (F9) is off";
            }
            _armSource = Enabled ? ArmSource.Practice : ArmSource.None;
        }

        private void ArmRun(string cause)
        {
            // Priming (rather than firing) on the first evaluation is what
            // stops the start trigger going off while you are still standing
            // in the start zone after teleporting in.
            TriggerEvaluator.Reset(ref _startState);
            _restartHold.Cancel();   // a new arming is a new attempt (T-0497)
            Ctx.Notice.Clear(HoldLine);

            RecordUnfinished("re-armed");   // before its splits are cleared
            _resumedFrom = -1;   // a full run unless ResumeFrom says otherwise
            _resumeSkipDt = false;
            _splits.Clear();
            _deltaHint = 0;
            _eventsSeen = Ctx.Events.Count;
            _hasDelta = false;

            CollectReferencedItemIds(_segment);
            if (_referencedItemIds.Count > 0)
            {
                Ctx.Inventory.Resolve();
                Ctx.Inventory.Refresh();
            }
            _baseline.Capture(_live, _referencedItemIds);

            _armedRevision = _segment.Revision;
            _armedCheckpoints = _segment.CheckpointsKey();
            _armedScene = SceneManager.GetActiveScene().buildIndex;
            _armedRoute = _segment.RouteFingerprint();

            Ctx.PlayerState.Resolve();   // T-0397: names must exist before the copy
            _recorder.StateChannels = Ctx.PlayerState.Channels;
            _recorder.ChannelSource = delegate { return Ctx.PlayerState.Channels; };
            _recorder.Route = _armedRoute;
            if (!_failedFromOtherSegment) KeepFailed();   // a Go / restart without a start state re-arms mid-run
            _recorder.Arm(_segment.HasSpawn ? _segment.SpawnPosition : PlayerPosition(), _segment.Id);

            MaybeFetchBoard();
            _lssDirty = true;   // re-read the linked file if it changed
            SelectReference();
            ArmSplits();
            // Said where a Runs tab Restart was clicked (T-0270): this line
            // replaces the "turned on" one before anyone reads it.
            _status = (_turnedOnByRestart ? "practice mode turned on - " : "") + "armed: " + _segment.Name;
            _turnedOnByRestart = false;
            Ctx.Log.LogInfo("Run '" + _segment.Id + "': armed after " + cause + " (start: " + _segment.Start.Describe() + ").");
        }

        private void CollectReferencedItemIds(Segment s)
        {
            _referencedItemIds.Clear();

            AddItemId(s.Start);
            AddItemId(s.End);
            for (int i = 0; i < s.Checkpoints.Count; i++) AddItemId(s.Checkpoints[i]);

            // Autosplit items are read every frame like item triggers.
            _auto.Configure(s.AutoSplit);
            for (int i = 0; i < _auto.ItemIds.Count; i++)
                if (!_referencedItemIds.Contains(_auto.ItemIds[i])) _referencedItemIds.Add(_auto.ItemIds[i]);
        }

        private void AddItemId(Trigger t)
        {
            if (t.Kind != TriggerKind.Item) return;
            if (_referencedItemIds.Contains(t.ItemId)) return;
            _referencedItemIds.Add(t.ItemId);
        }

        /// "23 attempts (9 finished)", or "9 attempts" when every one finished.
        private string AttemptsText()
        {
            int started = Mathf.Max(_started, _attempts.Count);
            return started + " attempts" + (started > _attempts.Count ? " (" + _attempts.Count + " finished)" : "");
        }

        private Vector3 PlayerPosition()
        {
            return Ctx.Player.Found ? Ctx.Player.Transform.position : Vector3.zero;
        }

        // ------------------------------------------------------------------
        public override void Tick()
        {
            BuildEventLine();
            FlushLineOptions();
            RefreshTabText();
            RefreshLss();
            RefreshSplits();
            RefreshResults();
            RefreshCheckpointText();

            if (_autoRestartAt > 0f && Time.unscaledTime >= _autoRestartAt)
            {
                _autoRestartAt = 0f;
                int checkpoint = _autoRestartCheckpoint;
                _autoRestartCheckpoint = -1;
                // Only if nothing changed meanwhile: still on, still this
                // segment, no new run started by hand.
                if (Enabled && _segment != null && _practice != null &&
                    ReferenceEquals(_practice.CurrentSegment, _segment) &&
                    _recorder.State != RunRecorder.RunState.Running)
                {
                    Ctx.Log.LogInfo("Run '" + _segment.Id + "': auto-restart" + (checkpoint >= 0 ? " from checkpoint " + (checkpoint + 1) : "") + ".");
                    if (checkpoint >= 0) RestartFromCheckpoint(checkpoint);
                    else _practice.ReturnToSpot("auto-restart");
                }
            }

            TickRestartHold();
            TickReplayRecording();
            TickTake();

            if (_segment != null && SceneManager.GetActiveScene().buildIndex != _armedScene) LeaveLevel();
            if (_armSource == ArmSource.RunMode && !Ctx.Run.Active) RunModeEnded();

            // The replay camera plays the comparison back: no triggers are
            // read meanwhile (the player is held; no run arms or starts).
            if (_camOn)
            {
                TickReplayCamera();
                if (_camOn) { _eventsSeen = Ctx.Events.Count; return; }
            }

            // Events that arrive while nothing is armed are not ours to
            // act on later.
            if (!Timing) { ClearLines(); _eventsSeen = Ctx.Events.Count; return; }

            // No segment = a plain spot: the last segment's lines went with
            // it (runner report, v0.22.6: they stayed until practice mode was
            // toggled).
            if (_segment == null) ClearLines();
            if (!Ctx.Player.Found || _segment == null) { _eventsSeen = Ctx.Events.Count; return; }

            // The segment can be edited while armed. Re-arm against the
            // new geometry rather than keeping a run pointed at a zone
            // that has moved.
            // A running attempt whose checkpoints changed (added, removed,
            // reordered, moved) cannot be timed against the old layout, and
            // its splits would not match the new rows (T-0501): it is
            // stopped as an unfinished one (a gold it set is kept, T-0494)
            // and the spot re-armed. Other edits wait for the run to end.
            if (_segment.Revision != _armedRevision &&
                _recorder.State == RunRecorder.RunState.Running &&
                _segment.CheckpointsKey() != _armedCheckpoints)
            {
                Ctx.Log.LogInfo("Run '" + _segment.Id + "': checkpoints edited mid-run - attempt stopped, spot re-armed.");
                RecordUnfinished("checkpoints edited");   // under the old route, before the reload
                LoadAttemptsFor(_segment);
                ArmRun("checkpoints edited");
                _status = "checkpoints changed - the attempt was stopped; restart to time it again";
            }
            else if (_segment.Revision != _armedRevision &&
                _recorder.State != RunRecorder.RunState.Running)
            {
                LoadAttemptsFor(_segment);
                ArmRun("segment edit");
                _status = "segment edited - re-armed";
            }

            Vector3 pos = Ctx.Player.Transform.position;

            // Item triggers read the live inventory, so it has to be fresh.
            RefreshTriggerInventory();

            Ctx.PlayerState.Resolve();

            // Once with no event, or once per event that fired since the
            // last frame - so two cutscenes starting in one frame both
            // count. Events are instants: satisfied only in the pass that
            // carries them, which gives the rising edge by itself.
            int events = Ctx.Events.Count;
            if (_eventsSeen > events) _eventsSeen = events;

            if (_eventsSeen == events) EvaluateTriggers(pos, null);
            while (_eventsSeen < events)
            {
                // One occurrence under several names (cave-enter-cave06 +
                // cave-enter, crafted-bomb-timed + crafted) moves the run
                // on once (Data/SplitSequence OccurrenceGate).
                int at = _eventsSeen++;
                string fired = Ctx.Events.NameAt(at);
                RecordReplayEvent(at, pos);   // before the gate: the companion carries the detail
                if (!_occurrence.Evaluate(Ctx.Events.CompanionAt(at))) continue;
                RunRecorder.RunState stateBefore = _recorder.State;
                int splitsBefore = _splits.Count;
                EvaluateTriggers(pos, fired);
                if (_auto.Any && _recorder.State == RunRecorder.RunState.Running && _auto.OnEvent(fired))
                    AutoSplit(pos, fired);
                if (_recorder.State != stateBefore || _splits.Count != splitsBefore) _occurrence.Moved();
            }
            if (_auto.ItemIds.Count > 0 && _recorder.State == RunRecorder.RunState.Running && _auto.OnItems(_live))
                AutoSplit(pos, "an item");

            // The first frame after a checkpoint resume holds the restore.
            float dt = _resumeSkipDt ? 0f : Time.unscaledDeltaTime;
            _resumeSkipDt = false;
            dt = _restartHold.ClockDt(dt);   // the clock stands until the first input (T-0497)
            // Load-removed time: the game's load state this frame (Game/GameLoading).
            _recorder.LoadingNow = GameLoading.Now;
            _recorder.Tick(pos, Ctx.Player.HorizontalSpeed, dt, null);

            if (_recorder.State == RunRecorder.RunState.Running && _reference != null)
            {
                _hasDelta = RunCompare.Delta(_reference.Samples, pos, _recorder.Elapsed,
                                             ref _deltaHint, out _delta);
            }
            else _hasDelta = false;

            UpdateLines();
            UpdateReplay();
            UpdateRunPreview();
        }

        // Refresh() rebuilds and sorts the stack list - garbage every call, and
        // this ran every frame of a run with an item trigger (or an item
        // autosplit). With the item hooks in (Game/ItemCounter) it runs when an
        // item amount was written, or the inventory object is another one, and
        // on a quarter-second clock besides for a write the hooks missed.
        // Without the hooks it is every frame as before.
        private const float InventoryRefreshEvery = 0.25f;
        private int _invVersion = -1, _invGeneration = -1;
        private float _invAt = -10f;

        private void RefreshTriggerInventory()
        {
            if (_referencedItemIds.Count == 0) return;
            Ctx.Inventory.Resolve();
            float now = Time.unscaledTime;
            if (ItemCounter.Watching && ItemCounter.Version == _invVersion && Ctx.Inventory.Generation == _invGeneration &&
                now >= _invAt && now - _invAt < InventoryRefreshEvery)
                return;
            _invVersion = ItemCounter.Version;
            _invGeneration = Ctx.Inventory.Generation;
            _invAt = now;
            Ctx.Inventory.Refresh();
        }

        private void EvaluateTriggers(Vector3 pos, string firedEvent)
        {
            if (_recorder.State == RunRecorder.RunState.Armed)
            {
                // Crossing, not entering: the spawn usually sits inside
                // the start zone, so the run begins when you leave it.
                if (TriggerEvaluator.Crossed(_segment.Start, ref _startState, pos, _live, firedEvent, _baseline))
                {
                    StartClock(pos);
                    _status = "running";
                }
            }
            else if (_recorder.State == RunRecorder.RunState.Running)
            {
                switch (_sequence.Evaluate(pos, _live, firedEvent, _baseline))
                {
                    case SplitEvent.Split:
                        _splits.Add(_recorder.Elapsed);
                        RecordSplit(_splits.Count - 1, _recorder.Elapsed);
                        _status = "split " + _splits.Count + "/" + _segment.Checkpoints.Count +
                                  "  " + Format(_recorder.Elapsed);
                        Ctx.Log.LogInfo("Run '" + _segment.Id + "': checkpoint " + _splits.Count + "/" +
                                        _segment.Checkpoints.Count + " at " + Format(_recorder.Elapsed) + ".");
                        OnCheckpointSplit(_splits.Count - 1);   // a gold from practice, a checkpoint state
                        break;

                    case SplitEvent.EndBlocked:
                        // Said, not silently ignored: a run that will not
                        // finish looks exactly like a broken end trigger.
                        _status = "end reached, but checkpoint " + (_sequence.Next + 1) + "/" + _segment.Checkpoints.Count +
                                  " (" + _sequence.Current.Describe() + ") was not - the run goes on. F12 skips it.";
                        Ctx.Log.LogInfo("Run '" + _segment.Id + "': end reached with checkpoint " + (_sequence.Next + 1) +
                                        " (" + _sequence.Current.Describe() + ") outstanding" + ItemReading(_sequence.Current) + ".");
                        break;

                    case SplitEvent.Finished:
                        FinishRun();
                        break;
                }
            }
        }

        /// The ASL splits once per update, whatever else also matched.
        private void AutoSplit(Vector3 pos, string why)
        {
            if (Time.frameCount == _autoFrame) return;
            _autoFrame = Time.frameCount;
            Ctx.Log.LogInfo("Run '" + _segment.Id + "': autosplit on " + why + " at " + Format(_recorder.Elapsed) + ".");
            EvaluateTriggers(pos, Segment.AutoSplitEvent);
        }

        private void StartClock(Vector3 pos)
        {
            _auto.Begin(_live);   // what is held now is the ASL's baseline
            if (_segment != null && !TasRun)
            {
                _started = Mathf.Max(_started, _attempts.Count) + 1;
                _store.SetStarted(_segment.Id, _started);
            }
            _recorder.ForceStart(pos);
            ReplayRunStarted();
            _sequence.Begin(_segment.Checkpoints, _segment.End);
            ResetSplits();   // the last run's times stay up until now
        }

        // What an item trigger reads now - the log line a "checkpoint never
        // fired" report needs.
        private string ItemReading(Trigger t)
        {
            if (t.Kind != TriggerKind.Item) return "";
            return "; holding " + _live.AmountOf(t.ItemId) + ", " + _baseline.AmountOf(t.ItemId) + " at the start";
        }

        private void BuildEventLine()
        {
            int n = Ctx.Events.Count;
            if (n == _eventLineBuiltFor) return;
            _eventLineBuiltFor = n;

            string last = n == 0 ? null : Ctx.Events.NameAt(n - 1);
            _eventLine = "Game events: " + Ctx.Events.Status +
                         (n == 0 ? ", none fired yet"
                                 : ", last '" + last + "' at " + Ctx.Events.StampAt(n - 1)) +
                         // Which keypad: the vault, automatic door and red
                         // elevator all share one action.
                         (last != null && (last.StartsWith(GameEvents.KeycardDoor) || last == GameEvents.RedElevator) && GameEvents.LastDoor != null
                             ? " - " + GameEvents.LastDoor : "");
        }

        /// Manual split, or finish when all checkpoints are done. Lets a
        /// segment be driven by hand while its triggers are still being
        /// worked out.
        private void ManualAdvance()
        {
            if (_recorder.State == RunRecorder.RunState.Armed)
            {
                if (Ctx.Player.Found && _segment != null)
                {
                    StartClock(Ctx.Player.Transform.position);
                    _status = "running (manual start)";
                }
                return;
            }

            if (_recorder.State != RunRecorder.RunState.Running) { _status = "no run armed"; return; }

            if (_segment != null && !_sequence.OnlyEndLeft)
            {
                _splits.Add(_recorder.Elapsed);
                RecordSplit(_splits.Count - 1, _recorder.Elapsed);
                _sequence.SkipCheckpoint();
                _status = "split " + _splits.Count + " (manual)";
                Ctx.Log.LogInfo("Run '" + _segment.Id + "': checkpoint " + _splits.Count + " split by hand at " +
                                Format(_recorder.Elapsed) + ".");
                return;
            }

            FinishRun();
        }

        private void FinishRun()
        {
            Attempt done = _recorder.Finish();
            if (done == null) { _status = "no run in progress"; return; }
            _doneLine.Clear();
            if (done.Samples.Count >= 2) _doneLine.Sync(done.Samples);
            _autoRestartCheckpoint = -1;
            FinishedRuns++;
            LastFinishSeconds = done.Duration;
            // Played by a TAS replay: shown and logged, never saved.
            if (TasRun)
            {
                _tas.ReplayRunFinished(done.Duration);
                _status = "finished " + Format(done.Duration) + " (TAS replay - not saved)";
                ClearRunPreview();
                Ctx.Log.LogInfo("Run '" + done.AnchorLabel + "': finished in " + Format(done.Duration) + " by a TAS replay (not saved).");
                return;
            }
            // From a checkpoint state: practice, never a saved run.
            if (Resumed) { FinishResumedRun(done); return; }

            StampAttempt(done);
            _attempts.Add(done);
            _playedFinished += done.Duration;
            _store.Save(done);
            if (_upload != null && _segment != null)
                _upload.Enqueue(_segment, AttemptFormat.Write(done), done.RunnerId, done.RunnerName);
            FinishSplits(done);
            RunModeOutcome outcome = _finished != null ? _finished(_segment, done.Duration) : null;
            ShowResults(done, outcome, -1);

            Attempt best = RunCompare.Best(_attempts);
            bool isPb = ReferenceEquals(best, done);

            _status = "finished " + Format(done.Duration) + (isPb ? "   NEW BEST" : "");
            SelectReference();
            ClearRunPreview();
            Ctx.Log.LogInfo("Run '" + done.AnchorLabel + "': finished in " + Format(done.Duration) + (isPb ? " (best)" : "") +
                            " - " + done.Splits.Length + " split time(s) saved, runner '" + done.RunnerName + "' (" + done.RunnerId + ")" +
                            "; load-removed " + Format(LoadClock.LrtOf(done)) + " (" + LoadClock.Describe(done.Loads, done.LoadTime) + ").");

            if (_autoRestart.Value && _segment != null)
            {
                // The results panel shows the time (T-0036); the toast only
                // when the panel is off.
                if (!_resultsOpen) Ctx.Notice.Show(Format(done.Duration) + (isPb ? "   NEW BEST" : ""), 1.2f);
                _autoRestartAt = Time.unscaledTime + AutoRestartDelay;
            }
        }

        /// A running attempt about to be dropped: its line stays as the
        /// failed one (Runs -> Run lines -> Keep the last unfinished run's line).
        private void KeepFailed()
        {
            if (_recorder.State != RunRecorder.RunState.Running || _recorder.Current == null) return;
            if (_recorder.Current.Samples.Count < 2) return;
            _failedLine.Clear();
            _failedLine.Sync(_recorder.Current.Samples);
            KeepFailedSamples();
        }

        // --- the bridge's practice setup (T-0500) ------------------------------

        /// Before the bridge changes a spot's triggers: its running attempt
        /// is aborted (recorded as unfinished, as the Abort button does), so
        /// nothing in flight meets a changed route. Re-arming follows by the
        /// segment's revision. True when an attempt was running.
        public bool BridgeAbortRunning(Segment s)
        {
            if (s == null || _segment == null || !ReferenceEquals(_segment, s)) return false;
            if (_recorder.State != RunRecorder.RunState.Running) return false;
            AbortRun();
            return true;
        }

        /// The spot's records, read from its saved runs (own runs on its
        /// current route, as arming loads them), as text lines.
        public List<string> BridgeGolds(Segment s)
        {
            if (!s.IsTimed) return BridgeSetup.GoldsText(s, null, 0, 0);
            string route = s.RouteFingerprint();
            string own = RunnerIdNow();
            List<Attempt> mine = new List<Attempt>();
            List<Attempt> all = _store.LoadAll(s.Id);
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Route.Length > 0 && all[i].Route != route) continue;
                if (AttemptOwners.IsOwn(all[i].RunnerId, own)) mine.Add(all[i]);
            }
            SplitStats st = SplitStats.Build(mine, s.Checkpoints.Count);
            List<PracticeSegment> segs = _store.LoadPracticeSegments(s.Id);
            if (segs.Count > 0) PracticeGolds.Apply(st, segs, route);
            PracticeGolds.ApplyUnfinished(st, _store.LoadUnfinished(s.Id), route);
            int started = Mathf.Max(_store.Started(s.Id), mine.Count);
            return BridgeSetup.GoldsText(s, st, started, mine.Count);
        }

        /// The spot's saved runs folder removed; the files that went, -1 on a failure.
        public int BridgeDeleteSaved(string id) { return _store.DeleteFolder(id); }

        private void AbortRun()
        {
            _autoRestartAt = 0f;
            KeepFailed();
            RecordUnfinished("aborted");
            _recorder.Abort();
            _hasDelta = false;
            ClearRunPreview();
            _status = "aborted";

            if (_segment != null) ArmRun("abort");
        }

        // Practice deleted a spot: if it is the armed one, the run, the
        // splits, the lines and the "armed" HUD line go with it.
        private void OnSpotDeleted(Segment gone)
        {
            if (gone == null || _segment == null || !ReferenceEquals(_segment, gone)) return;
            Ctx.Log.LogInfo("Run '" + gone.Id + "': " + (_recorder.State == RunRecorder.RunState.Running ? "aborted" : "disarmed") +
                            " - the spot was deleted.");
            _autoRestartAt = 0f;
            _recorder.Abort();
            _hasDelta = false;
            _segment = null;
            if (_armSource == ArmSource.RunMode) _armSource = Enabled ? ArmSource.Practice : ArmSource.None;
            ClearLines();
            ClearRunPreview();
            _splitsDirty = true;
            _rowsDirty = true;
            _status = "the spot was deleted";
        }

        // Left the level (title screen): the run is not finished and not
        // saved, and nothing of it is drawn. Going back to the spot (F7,
        // Go) arms it again.
        // A restart voids the run at once; OnPlacedAtSpot arms it again
        // once the spot is ready.
        private void OnRestartStarting()
        {
            _autoRestartAt = 0f;
            if (_recorder.State == RunRecorder.RunState.Running && _segment != null)
                Ctx.Log.LogInfo("Run '" + _segment.Id + "': aborted - restarting the spot.");
            KeepFailed();
            RecordUnfinished("restart");
            _recorder.Abort();
            _hasDelta = false;
            ClearRunPreview();
            _splitsDirty = true;
        }

        // Recorded as an abort ([): an unfinished attempt (PB chance,
        // playtime), its line kept as the failed one - and said on screen,
        // since the runner did not ask for it (runner request: "runs
        // continue at the main menu").
        private void LeaveLevel()
        {
            bool running = _recorder.State == RunRecorder.RunState.Running;
            string where = PlayerRef.AtTitleScreen ? "the game went back to the title screen" : "the level unloaded";
            Ctx.Log.LogInfo("Run '" + _segment.Id + "': " + (running ? "aborted" : "disarmed") +
                            " - left the level, " + where + " (not saved).");
            _autoRestartAt = 0f;
            KeepFailed();
            RecordUnfinished("left the level");
            _recorder.Abort();
            _hasDelta = false;
            _segment = null;
            // A run mode run's timing went with it; the next run start arms again.
            if (_armSource == ArmSource.RunMode) _armSource = Enabled ? ArmSource.Practice : ArmSource.None;
            ClearLines();
            ClearRunPreview();
            _status = (running ? "run aborted - " + where : "left the level") + " - go to the spot again to run it";
            if (running) Ctx.Notice.Show("Run aborted: " + where + ". Kept as an unfinished attempt.", 6f);
        }

        private void LoadAttemptsFor(Segment s)
        {
            string route = s.RouteFingerprint();
            if (s.Id == _loadedSegmentId && route == _armedRoute) return;

            _loadedSegmentId = s.Id;
            _attempts.Clear();
            _failedLine.Clear();   // another segment's failure is not this one's
            _failedSamples.Clear();
            _doneLine.Clear();
            _rowsDirty = true;
            // Cleared here, not left to UpdateLines: a segment with no
            // attempts has no reference either, and null == null never
            // told UpdateLines the old segment's line had to go.
            _lineSource = null;
            _referenceLine.Clear();
            _otherRouteCount = 0;

            // Attempts are keyed on the segment id so they can be
            // compared between players - but moving a start zone changes
            // what the times mean while leaving the id alone. Times from
            // a different route are kept on disk and left out of the
            // comparison rather than silently racing the new one.
            List<Attempt> all = _store.LoadAll(s.Id);
            // Other runners' attempts (an imported .foseg) compare, never
            // count (Data/AttemptOwners, v0.24.190).
            string own = RunnerIdNow();
            List<Attempt> others = new List<Attempt>();

            for (int i = 0; i < all.Count; i++)
            {
                // An empty route means the attempt predates route
                // tracking; treat it as belonging to the current one
                // rather than throwing away someone’s history.
                if (all[i].Route.Length > 0 && all[i].Route != route)
                {
                    _otherRouteCount++;
                    continue;
                }

                if (AttemptOwners.IsOwn(all[i].RunnerId, own)) _attempts.Add(all[i]);
                else others.Add(all[i]);
            }
            SetLocalOthers(others, s.Checkpoints.Count);
            LoadPracticeSegments(s.Id);
            _started = Mathf.Max(_store.Started(s.Id), _attempts.Count);
            LoadPlaytime(s.Id, all, own);

            Ctx.Log.LogInfo("Loaded " + _attempts.Count + " attempt(s) for " + s.Id +
                            (others.Count > 0 ? ", " + others.Count + " by other runners (" + _localOthers.Count + " runner(s), comparisons only)" : "") +
                            (_otherRouteCount > 0 ? " (" + _otherRouteCount + " from another route)" : ""));
        }

        private void SelectReference()
        {
            _rowsDirty = true;
            switch (_referenceKind)
            {
                case Reference.Best:
                case Reference.BestSegments:   // no single attempt: race the PB's line
                    _reference = RunCompare.Best(_attempts);
                    break;
                case Reference.Last:
                    _reference = _attempts.Count > 0 ? _attempts[_attempts.Count - 1] : null;
                    break;
                case Reference.Average:
                    _reference = NearestToAverage();
                    break;
                case Reference.Runner:   // another runner's PB from the website
                    _reference = RunnerReference();
                    break;
                case Reference.LiveSplit:   // times only: race your own PB's line
                    _reference = RunCompare.Best(_attempts);
                    break;
            }
        }

        private Attempt NearestToAverage()
        {
            float avg = RunCompare.AverageDuration(_attempts);
            if (avg <= 0f) return null;

            Attempt best = null;
            float bestGap = float.MaxValue;

            for (int i = 0; i < _attempts.Count; i++)
            {
                if (!_attempts[i].Completed) continue;
                float gap = Mathf.Abs(_attempts[i].Duration - avg);
                if (gap >= bestGap) continue;
                bestGap = gap;
                best = _attempts[i];
            }
            return best;
        }

        // ------------------------------------------------------------------
        // While running the Practice module draws the run's zones per its
        // Zones setting - by default only the NEXT objective: every zone at
        // once is a field of overlapping spheres with no indication of
        // where to actually go.
        private void UpdateRunPreview()
        {
            if (_practice == null) return;

            if (_recorder.State != RunRecorder.RunState.Running || _segment == null)
            {
                ClearRunPreview();
                return;
            }

            _practice.SetRunPreview(_segment, _sequence.Next);
        }

        private void ClearRunPreview()
        {
            if (_practice != null) _practice.ClearRunPreview();
        }

        // ------------------------------------------------------------------
        private void UpdateLines()
        {
            if (_lines == null) return;

            // Lines belong to the selected entry only when it is the one
            // being run (author, 2026-09-24): selecting another entry hid
            // its zones but left this segment's line drawn.
            // Each drawing follows its own feature's settings (T-0253): your
            // lines and the comparison's during a run the run lines', the
            // ghost its switch, and while the replay camera plays the
            // comparison line and ghost the replay's (always shown there).
            bool running = _recorder.State == RunRecorder.RunState.Running;
            bool ghostOn = _camOn || (_ghostCfg.Value && running);
            if (running && _doneLine.Count > 0) _doneLine.Clear();   // before the Show return: a run started with lines hidden
            // A recording being watched (T-0344) is drawn wherever it was made,
            // practice mode or not: its line is the one the camera follows.
            _lines.Show = _watchTake || ((_showLines || ghostOn) && Enabled &&
                          (_practice == null || ReferenceEquals(_practice.SelectedSegment, _segment)));
            if (!_lines.Show) return;

            Attempt lineRef = Watched;
            if (!ReferenceEquals(_lineSource, lineRef))
            {
                _lineSource = lineRef;
                _ghostHint = 0;
                _referenceLine.Clear();
                if (lineRef != null) _referenceLine.Sync(lineRef.Samples);
            }
            _lines.ReferenceLine = _referenceLine.Points;
            _lines.ReferenceStart = 0;
            _lines.ReferenceCount = _camOn || _showLines ? _referenceLine.Count : 0;
            _lines.Opacity = LineOpacity;
            _lines.ReferenceOpacity = _camOn ? ReplayOpacity : LineOpacity;
            _lines.GhostOpacity = ReplayOpacity;
            _lines.Width = LineWidth;
            _lines.Behind = LineBehind;
            _lines.BySpeed = _lineBySpeedCfg.Value && _referenceLine.Count >= 2;
            _lines.ReferenceSpeeds = _referenceLine.Speeds;
            if (_referenceLine.Count != _speedCount || !ReferenceEquals(_speedSource, _lineSource))
            {
                _speedCount = _referenceLine.Count;
                _speedSource = _lineSource;
                ForestOverlay.Data.SpeedRamp.Range(_referenceLine.Speeds, _speedCount, out _speedLo, out _speedHi);
            }
            _lines.SpeedMin = _speedLo;
            _lines.SpeedMax = _speedHi;
            if (!_camOn && _showLines && _lineAheadOn.Value)
            {
                // Only the next few seconds of the comparison (author, QA
                // 2026-09-26): from where its ghost is now, or its start.
                // The replay camera shows the whole line (its trajectory
                // view frames the stretch it is on).
                float from = running ? _recorder.Elapsed : 0f;
                int s, e;
                _referenceLine.Window(from, from + LineAhead, out s, out e);
                _lines.ReferenceStart = s;
                _lines.ReferenceCount = e;
            }

            // Your own line is hidden while a run is going unless the setting is on (T-0393);
            // once the run ends its line stays until the next start, if kept (T-0410).
            Attempt current = ForestOverlay.Data.RunLineRules.ShowOwn(_showLines, _ownLineLiveCfg.Value, _camOn, running) ? _recorder.Current : null;
            if (current == null) _currentLine.Clear();
            else _currentLine.Sync(current.Samples);
            _lines.CurrentLine = _currentLine.Points;
            _lines.CurrentCount = _currentLine.Count;
            if (_currentLine.Count == 0 && !running && _showLines && _keepDoneCfg.Value && _doneLine.Count > 0 && !_watchTake)
            {
                _lines.CurrentLine = _doneLine.Points;
                _lines.CurrentCount = _doneLine.Count;
            }
            _lines.FailedLine = _failedLine.Points;
            _lines.FailedCount = _showLines && _keepFailedCfg.Value && !_watchTake ? _failedLine.Count : 0;
            // The segment's checkpoint marks belong to the comparison run, not to a recording.
            if (_watchTake) ClearLineMarks();
            else UpdateLineMarks();
            UpdateExtraLines(!_watchTake && (_camOn || _showLines));

            _lines.HasGhost = false;
            if (lineRef != null && _camOn) SetGhost(_clock.T, Vector3.zero, true);
            else if (_reference != null && ghostOn)
            {
                Vector3 ghost;
                if (RunCompare.PositionAt(_reference.Samples, _reference.Duration, _recorder.Elapsed,
                                          ref _ghostHint, out ghost))
                    SetGhost(_recorder.Elapsed, ghost, false);
            }
        }

        private void ClearLines()
        {
            if (_lines == null) return;

            _lines.Show = false;
            _lines.ReferenceCount = 0;
            _lines.CurrentCount = 0;
            _lines.FailedCount = 0;
            _lines.HasGhost = false;
            _doneLine.Clear();
            ClearLineMarks();
            ClearExtraLines();
            _lineSource = null;
            _referenceLine.Clear();
            _currentLine.Clear();
            _ghostHint = 0;
            ClearReplay();
        }

        // ------------------------------------------------------------------
        public override void ContributeHud(HudBuilder hud)
        {
            if (_camOn && _camHud.Length > 0) hud.Pair("Replay", _camHud);
            if (_take.State == RunRecorder.RunState.Running) hud.Pair("Recording", TakeClock());
            if (!Timing) return;

            if (_segment == null)
            {
                hud.Pair("Run", "no timed segment selected");   // why there is no timer (no splits panel either)
                return;
            }

            // One number, one value, nothing appended (author, 2026-10-14,
            // T-0336): the clock is the Run timer - here only when it is not
            // in the splits panel - and the delta its own value.
            bool running = _recorder.State == RunRecorder.RunState.Running;
            if (!TimerInPanel) hud.Pair("Run", HudClock(running));
            if (running)
            {
                if (_hasDelta && hud.Shows(DeltaLabel)) hud.Pair(DeltaLabel, ClockText.Signed(_delta));
                // Built only when shown (off by default): a string a refresh.
                if (hud.Shows(LrtLabel)) hud.Pair(LrtLabel, ClockText.Clock(_recorder.Lrt));

                if (_sequence.OnlyEndLeft) hud.Pair("Next", "finish");
                else
                {
                    int next = _sequence.Next, of = _segment.Checkpoints.Count;
                    if (next != _hudNextAt || of != _hudNextOf || _hudNext == null)
                    {
                        _hudNextAt = next;
                        _hudNextOf = of;
                        _hudNext = "checkpoint " + (next + 1) + "/" + of;
                    }
                    hud.Pair("Next", _hudNext);
                }
            }
            else if (_attempts.Count > 0 && hud.Shows(LrtLabel)) hud.Pair(LrtLabel, HudLastLrt());
            // The previous time stays in view while the next one runs
            // (runners: the HUD showed only the current one).
            if (_attempts.Count > 0) hud.Pair("Last", HudLast());
        }

        // The HUD's Delta and load-removed time values (Data/HudLines).
        private const string DeltaLabel = "Delta", LrtLabel = "LRT";
        private string _hudLrtLast, _hudClock;
        private Attempt _hudLrtLastFor;
        private float _hudClockFor = float.NaN;

        /// The Run timer value: the panel timer's text (LiveSplit's look, the
        /// splits' time decimals) - running, a string a refresh as before;
        /// between runs kept until it moves.
        private string HudClock(bool running)
        {
            float t = TimerSeconds(running);
            if (!running && _hudClock != null && t == _hudClockFor) return _hudClock;
            _hudClockFor = t;
            _hudClock = new string(_timerChars, 0, TimerText.Write(_timerChars, t, _timeDecimals.Value));
            return _hudClock;
        }

        // The last attempt's, kept until another attempt is the last.
        private string HudLastLrt()
        {
            Attempt a = _attempts[_attempts.Count - 1];
            if (_hudLrtLast == null || !ReferenceEquals(a, _hudLrtLastFor))
            {
                _hudLrtLastFor = a;
                _hudLrtLast = ClockText.Clock(LoadClock.LrtOf(a));
            }
            return _hudLrtLast;
        }

        // The HUD's texts that only change with the run's state, kept until
        // they do (the HUD refreshes ten times a second).
        private string _hudNext, _hudLast;
        private int _hudNextAt = -1, _hudNextOf = -1;
        private float _hudLastFor = float.NaN;

        private string HudLast()
        {
            float d = _attempts[_attempts.Count - 1].Duration;
            if (_hudLast == null || d != _hudLastFor) { _hudLastFor = d; _hudLast = Format(d); }
            return _hudLast;
        }

        // ------------------------------------------------------------------
        public override void DrawTab(Rect area)
        {
            _tabW = area.width;
            _tabH = area.height;

            if (_rowStyle == null)
            {
                _rowStyle = UiKit.Style(GUI.skin.label);
                _rowStyle.alignment = TextAnchor.MiddleLeft;
            }

            float w = _tabW;

            // --- the essentials, always in view ----------------------------------
            Rect modeR = new Rect(0, 2, 140, 22);
            bool on = UiKit.Toggle(modeR, Enabled, " Practice mode");
            if (on != Enabled) ToggleMode();
            UiKit.Hint(modeR, TipPracticeMode);
            WinPx.Label(new Rect(150, 2, w - 160, 22), _segmentText);

            Rect restartR = new Rect(0, 30, 110, 26);
            if (UiKit.PrimaryButton(restartR, TextRestart)) Restart();
            UiKit.Hint(restartR, TipRestart);
            Rect splitR = new Rect(116, 30, 120, 26);
            if (WinPx.Button(splitR, "Split / finish")) ManualAdvance();
            UiKit.Hint(splitR, TipSplit);
            Rect abortR = new Rect(242, 30, 80, 26);
            if (WinPx.Button(abortR, "Abort")) AbortRun();
            UiKit.Hint(abortR, TipAbort);

            WinPx.Label(new Rect(0, 62, 80, 20), "Compare to");
            Reference kind = _referenceKind;
            if (UiKit.Toggle(new Rect(84, 62, 60, 20), kind == Reference.Best, " best")) kind = Reference.Best;
            if (UiKit.Toggle(new Rect(148, 62, 60, 20), kind == Reference.Last, " last")) kind = Reference.Last;
            if (UiKit.Toggle(new Rect(212, 62, 80, 20), kind == Reference.Average, " average")) kind = Reference.Average;
            if (UiKit.Toggle(new Rect(296, 62, 120, 20), kind == Reference.BestSegments, " best segments")) kind = Reference.BestSegments;
            UiKit.Hint(new Rect(0, 62, 420, 20), TipCompare);
            if (kind != _referenceKind)
            {
                _referenceKind = kind;
                _compareCfg.Value = kind.ToString();   // one write per click
                SelectReference();
                _splitsDirty = true;
            }

            // Flowing, each line as tall as its text (UiText) - these
            // messages vary in length and clipped at fixed heights. The rest
            // of the tab scrolls, in sections: what a runner needs is open,
            // the advanced ones are closed behind a header (docs/ui-redesign.md).
            const float top = 90f;
            float viewH = _tabH - top - 4f;
            _tabViewH = viewH;   // the value chooser draws only its rows in view
            bool scrolls = _pageH > viewH;
            float cw = scrolls ? w - 20f : w;
            _pageScroll = WinPx.BeginScrollView(new Rect(0, top, w, viewH), _pageScroll, new Rect(0, 0, cw, Mathf.Max(_pageH, viewH)));

            float y = _runMode != null ? _runMode.DrawSection(0f, cw) + 4f : 0f;
            y += UiText.Draw(0, y, cw, _statusText);
            y += UiText.Draw(0, y, cw, _diagnoseText);
            y += UiText.Draw(0, y, cw, _eventText);

            // No splits table here (author, 2026-10-10, T-0257): the splits
            // and results panels are overlays, set up in Edit HUD mode.

            // Attempts: open, and takes the room the closed sections leave.
            if (UiKit.Section(0f, ref y, cw, "runs.attempts", TextAttempts, null, null, true))
            {
                y += UiText.Draw(0, y, cw, _whenSetText);
                // As tall as its rows (no dead space, the page wheel works over it); long lists scroll inside.
                float room = Mathf.Min(320f, Mathf.Max(24f, _attempts.Count * 20f + 4f));
                DrawAttemptList(new Rect(0, y, cw, room));
                y += room + 4f;
            }

            if (_segment != null && _cpCapture != null &&
                UiKit.Section(0f, ref y, cw, "runs.checkpoints", TextCheckpoints, _cpCapture.Value ? SummaryOn : SummaryOff, TipCheckpoints, false))
                y = DrawCheckpointSection(y, cw);

            if (_segment != null &&
                UiKit.Section(0f, ref y, cw, "runs.sources", TextSources, null, TipSources, false))
            {
                y = DrawRunnersSection(y, cw);
                y = DrawLiveSplitSection(y, cw);
            }

            if (UiKit.Section(0f, ref y, cw, "runs.options", TextOptions, null, TipOptions, false))
            {
                bool lines = UiKit.Toggle(new Rect(0, y, cw, 22), _showLines, " Run lines");
                if (lines != _showLines) { _showLines = lines; _showLinesCfg.Value = lines; }
                UiKit.Hint(new Rect(0, y, cw, 22), TipLines);
                y += 24f;
                if (_showLines) y = DrawLineOptions(20f, y, cw);
                bool auto = UiKit.Toggle(new Rect(0, y, cw, 22), _autoRestart.Value, " Auto-restart when a run finishes");
                if (auto != _autoRestart.Value) _autoRestart.Value = auto;
                y += 28f;
                if (WinPx.Button(new Rect(0, y, 120, 24), "Clear times")) ClearTimes();
                UiKit.Hint(new Rect(0, y, 120, 24), TipClear);
                y += 30f;
            }

            if (UiKit.Section(0f, ref y, cw, "runs.graph", TextGraph, null, TipGraph, false))
                y = DrawGraphSection(y, cw);

            if (UiKit.Section(0f, ref y, cw, "runs.recordings", TextRecordings, RecorderSummary, TipRecordings, false))
                y = DrawRecorderSection(y, cw);

            if (UiKit.Section(0f, ref y, cw, "runs.replay", TextReplay, null, TipReplay, false))
            {
                y = DrawGhostOptions(y, cw);
                y = DrawReplayOptions(y, cw);
                y = DrawCameraSection(y, cw);
                y = DrawValueChooser(y, cw);
            }

            bool uploadOpen = _upload != null && UiKit.Section(0f, ref y, cw, "runs.upload", TextUpload, null, TipUpload, false);
            if (uploadOpen)
            {
                y = _upload.DrawSection(y, cw);
                y = DrawRunnerName(y, cw);
            }
            if (!uploadOpen) _runnerEdit = null;   // re-read the Steam name and the setting on the next open

            _pageH = y + 4f;
            WinPx.EndScrollView();
        }

        // Section titles, summaries and hover tips of the Runs tab: made
        // once (nothing is built in DrawTab).
        private static readonly GUIContent TextRestart = new GUIContent("Restart");
        private static readonly GUIContent TextAttempts = new GUIContent("Attempts");
        private static readonly GUIContent TextCheckpoints = new GUIContent("Checkpoint states");
        private static readonly GUIContent TextSources = new GUIContent("Compare to another runner or LiveSplit");
        private static readonly GUIContent TextOptions = new GUIContent("Run options");
        private static readonly GUIContent TextReplay = new GUIContent("Ghost and replay");
        private static readonly GUIContent TextUpload = new GUIContent("Upload to the website");
        private static readonly GUIContent SummaryOn = new GUIContent("on");
        private static readonly GUIContent SummaryOff = new GUIContent("off");
        private static readonly GUIContent TipPracticeMode = new GUIContent("Practice mode makes the overlay's tools usable; the HUD says PRACTICE once one is used.");
        private static readonly GUIContent TipRestart = new GUIContent("Back to the spot selected in Practice, with its start state (F7). On a timed segment it arms the run, turning practice mode on.");
        private static readonly GUIContent TipSplit = new GUIContent("Split by hand, or finish the run (F12).");
        private static readonly GUIContent TipAbort = new GUIContent("Throw the run away without saving a time ([).");
        private static readonly GUIContent TipCompare = new GUIContent("What the delta, the ghost and the lines compare against.");
        private static readonly GUIContent TipCheckpoints = new GUIContent("Save the game at each checkpoint of a practice run, to restart from there.");
        private static readonly GUIContent TipSources = new GUIContent("Another runner's times from the website, or a LiveSplit .lss file, as the comparison.");
        private static readonly GUIContent TipOptions = new GUIContent("Run lines and their look, auto-restart, clear times.");
        private static readonly GUIContent TipLines = new GUIContent("Draw the path of your run (yellow) and the comparison (blue) in the world.");
        private static readonly GUIContent TipClear = new GUIContent("Clears the attempts from view; the files are kept.");
        private static readonly GUIContent TipReplay = new GUIContent("The ghost and its look, what the replay shows, and watching the comparison run (chase, first person, trajectory).");
        private static readonly GUIContent TipUpload = new GUIContent("Finished runs go to forest.deter.cloud automatically, under your runner name; the queue and refused files are here.");

        // Tab text, rebuilt from Tick a few times a second - never in
        // DrawTab, which runs several times a frame (module rules).
        private const float TabTextInterval = 0.25f;
        private float _nextTabText;
        private bool _runsTabWasShowing;
        private readonly GUIContent _segmentText = new GUIContent("");
        private readonly GUIContent _statusText = new GUIContent("");
        private readonly GUIContent _diagnoseText = new GUIContent("");
        private readonly GUIContent _eventText = new GUIContent("");
        private readonly GUIContent _emptyListText = new GUIContent("");
        // When the PB and each gold were set (runner request; the .run
        // files have always carried `recorded|`).
        private readonly GUIContent _whenSetText = new GUIContent("");
        private System.DateTime _rowsDay;
        private readonly List<GUIContent> _attemptRows = new List<GUIContent>();
        private bool _rowsDirty = true;

        private void RefreshTabText()
        {
            if (_rowsDirty) RebuildAttemptRows();
            // The rest is drawn by the Runs tab only: not built behind a
            // closed window (the upload line listed a folder twice a
            // second), and at once when the tab opens.
            bool showing = TabShowing;
            if (showing && !_runsTabWasShowing) RunsTabOpened();
            _runsTabWasShowing = showing;
            if (_upload != null && showing) _upload.RefreshText();
            // At once: it answers a click.
            if (!ReferenceEquals(_statusText.text, _status)) _statusText.text = _status;
            if (!showing) { _nextTabText = 0f; return; }
            if (Time.unscaledTime < _nextTabText) return;
            _nextTabText = Time.unscaledTime + TabTextInterval;

            _segmentText.text = _segment != null ? "Segment: " + _segment.Name
                                                 : "Pick a timed segment in the Practice tab";
            _diagnoseText.text = Diagnose();
            _eventText.text = _eventLine;
            RefreshReplayText();
            // "today" / "yesterday" move on at midnight.
            if (_attempts.Count > 0 && System.DateTime.Now.Date != _rowsDay) _rowsDirty = true;

        }

        private void RebuildAttemptRows()
        {
            _rowsDirty = false;
            Attempt best = RunCompare.Best(_attempts);
            System.DateTime now = System.DateTime.Now;
            _rowsDay = now.Date;

            for (int i = 0; i < _attempts.Count; i++)
            {
                Attempt a = _attempts[i];
                string when = RunDates.WhenUtc(a.RecordedUtc, now);
                string row = "#" + (i + 1) + "   " + Format(a.Duration) +
                             (when.Length > 0 ? "   " + when : "") +
                             "   max " + a.TopSpeed.ToString("F1") + " u/s" +
                             (ReferenceEquals(a, best) ? "   BEST" : "") +
                             (ReferenceEquals(a, _reference) ? "   [ref]" : "");
                if (i < _attemptRows.Count) _attemptRows[i].text = row;
                else _attemptRows.Add(new GUIContent(row));
            }

            if (_attempts.Count == 0)
                _emptyListText.text = _otherRouteCount > 0
                    ? "No attempts on this route yet. " + _otherRouteCount +
                      " saved time(s) belong to an earlier version of it."
                    : "No attempts yet for this segment.";
            else
                _emptyListText.text = _otherRouteCount > 0
                    ? _otherRouteCount + " older time(s) hidden - recorded before this route changed"
                    : "";

            _whenSetText.text = WhenSetText(now);
        }

        /// "Personal best 1:23.45, set today 14:32. Golds: Cave 5 30.10
        /// (3 Oct 14:32); End 12.00 (yesterday 20:01)." - "" with no
        /// finished attempt.
        private string WhenSetText(System.DateTime now)
        {
            if (_segment == null || _segment.Id != _loadedSegmentId || _attempts.Count == 0) return "";
            int cps = _segment.Checkpoints.Count;
            SplitStats st = SplitStats.Build(_attempts, cps);
            ApplyPracticeGolds(st);
            if (st.Completed == 0) return "";

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append("Personal best ").Append(SplitTable.Time(st.Pb, 3));
            string pbWhen = RunDates.WhenUtc(st.PbSetUtc, now);
            if (pbWhen.Length > 0) sb.Append(", set ").Append(pbWhen);
            sb.Append('.');

            // Golds only mean something with more than one row.
            if (st.Rows > 1)
            {
                bool any = false;
                for (int r = 0; r < st.Rows; r++)
                {
                    if (float.IsNaN(st.BestSegments[r])) continue;
                    sb.Append(any ? "; " : "  Golds: ");
                    any = true;
                    sb.Append(_segment.SplitName(r)).Append(' ').Append(SplitTable.Time(st.BestSegments[r], 3));
                    string w = RunDates.WhenUtc(st.BestSegmentSetUtc[r], now);
                    if (w.Length > 0) sb.Append(" (").Append(w).Append(')');
                }
                if (any) sb.Append('.');
            }
            return sb.ToString();
        }

        /// Says WHY a run is not progressing. A silent "nothing
        /// happens" is the hardest thing to report and the hardest to
        /// debug, so the state is on screen.
        private string Diagnose()
        {
            if (!Timing) return "practice mode is off";
            if (!Ctx.Player.Found) return "player not found";
            if (_segment == null) return "no timed segment - Go to one in the Practice tab";

            if (_recorder.State == RunRecorder.RunState.Armed)
            {
                if (_segment.Start.Kind == TriggerKind.Event)
                    return "armed - waiting for game event '" + _segment.Start.EventName + "'";

                Vector3 p = Ctx.Player.Transform.position;
                bool inside = TriggerEvaluator.IsSatisfied(_segment.Start, p, _live, null, _baseline);

                return "armed - start is " + _segment.Start.Describe() +
                       (inside ? ", you are INSIDE it (leave to start)"
                               : ", you are outside it (enter to start)");
            }

            if (_recorder.State == RunRecorder.RunState.Running)
                return _sequence.OnlyEndLeft
                    ? "running - end is " + _segment.End.Describe()
                    : "running - next is checkpoint " + (_sequence.Next + 1) + "/" + _segment.Checkpoints.Count +
                      ", " + _sequence.Current.Describe() + " (the end waits for it)";

            return "idle - Restart to arm";
        }

        private void Restart()
        {
            if (_practice == null) { _status = "no practice module"; return; }
            _practice.RestartTarget();   // as F7: the selected spot (T-0256)
        }

        private void ClearTimes()
        {
            _attempts.Clear();
            _rowsDirty = true;
            SelectReference();
            ResetSplits();
            ClearLines();
            _status = "times cleared from view (files kept)";
        }

        private void DrawAttemptList(Rect listRect)
        {
            const float rowH = 20f;

            Rect content = new Rect(0, 0, listRect.width - 20f, _attempts.Count * rowH + 4f);
            _scroll = WinPx.BeginScrollView(listRect, _scroll, content);

            int rows = Mathf.Min(_attempts.Count, _attemptRows.Count);
            for (int i = 0; i < rows; i++)
            {
                float y = i * rowH;
                if (y + rowH < _scroll.y || y > _scroll.y + listRect.height) continue;
                WinPx.Label(new Rect(4, y, content.width - 8, rowH), _attemptRows[i], _rowStyle);
            }

            WinPx.EndScrollView();

            if (_attempts.Count == 0)
                UiText.Draw(listRect.x + 4, listRect.y + 4, listRect.width - 8, _emptyListText);
            else if (_emptyListText.text.Length > 0)
                UiText.Draw(listRect.x + 4, listRect.yMax - 20f, listRect.width - 8, _emptyListText);
        }

        // ------------------------------------------------------------------
        public static string Format(float seconds)
        {
            int m = (int)(seconds / 60f);
            float s = seconds - m * 60f;
            return m.ToString("00") + ":" + s.ToString("00.000");
        }
    }
}
