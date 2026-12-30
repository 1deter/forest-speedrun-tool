using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The timer of record (T-0467; decisions.md *Refactor and race build*).
    //
    // A timed spot ARMS a run; the clock starts when the spot's start
    // trigger is crossed (usually walking out of the start zone), checkpoints
    // split, the end finishes, and the attempt is saved and compared with the
    // runner's others on that spot. The state machine is Data/RunTimer
    // (tested); this module is what a runner sees of it: the attempts on
    // file, the splits panel (RunTimerModule.Splits), the HUD's Run / Delta /
    // LRT / Next / Last values, the F12 and abort keys, the upload and run
    // mode's hooks (IRunTimer).
    //
    // It belongs to the run file: it never names a practice type. What the
    // practice file adds (run lines, replay, checkpoint states, results,
    // the restart hold, other runners' times, TAS) is a listener it sets
    // (Core/IRunTimerListener); practice mode (the practice file loaded) is the listener's answer.
    //
    // Attempts are keyed on the SEGMENT ID, not on a position or a name,
    // because that is what makes two people's runs of the same route
    // comparable. A segment with no triggers is just a teleport; this module
    // ignores it rather than inventing a run around it.
    // ------------------------------------------------------------------
    public sealed partial class RunTimerModule : OverlayModule, IRunTimer, ITimerSink
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }
        public override string Id { get { return "runtimer"; } }
        public override string DisplayName { get { return "Run timer"; } }
        // Timing off (practice file only, T-0786): no timer / splits HUD and no timer keys; a timed spot is a plain one.
        public override ForestOverlay.Data.Feature Feature { get { return ForestOverlay.Data.Feature.Timing; } }

        // The practice file's part, behind a try / catch (never null).
        private IRunTimerListener _l = new SafeRunTimerListener(null, null);

        /// Set by PracticeRunModule when it starts.
        public void SetListener(IRunTimerListener listener)
        {
            _l = new SafeRunTimerListener(listener, Ctx.Log);
        }

        /// The results panel (Core, set by RunResultsModule when it starts);
        /// null only if that module is off.
        public RunResultsModule Results;

        /// The results panel is up (the splits panel steps aside).
        public bool ResultsShowing { get { return Results != null && Results.Showing; } }

        // The panel is another module's: a throw in it must not disable the
        // timer of record (as for the practice listener).
        private void ShowResults(Attempt done, RunModeOutcome outcome)
        {
            if (Results == null) return;
            try { Results.Show(done, outcome, -1); }
            catch (System.Exception e) { Ctx.Log.LogWarning("Run timer: the results panel failed (the run is saved): " + e); }
        }

        /// The finished run's card goes; the splits panel shows its times until the next clock starts.
        public void CloseResults()
        {
            if (Results == null) return;
            try { Results.Close(); }
            catch (System.Exception e) { Ctx.Log.LogWarning("Run timer: closing the results panel failed: " + e); }
        }

        /// The replay camera plays the comparison (practice file; false without it).
        public bool ReplayCameraOn { get { return _l.ReplayCameraOn; } }

        /// The results panel's RESTART key: the practice file's F7, so only
        /// with it.
        public bool CanRestartSpot { get { return _l.CanRestartSpot; } }

        /// The state machine: the clock, the start, the checkpoints, the end.
        public readonly RunTimer Run = new RunTimer();

        // Who armed the run: practice mode, or a run spot's run start in run mode, which
        // times it whatever practice mode says (Data/RunTiming).
        public ArmSource ArmSource { get { return Run.Source; } }

        /// The timer works: practice mode on, or a run mode run while run mode is on.
        /// Gates the triggers, the HUD's Run line, splits and results - not
        /// what else practice mode does (run lines, auto-restart, the practice revive).
        public bool Timing { get { return Run.Timing(_l.PracticeOn, Ctx.Run.Active); } }

        // Inventory counts, recorded as changes (the website's state panel).
        private ItemCounter _items;
        public readonly List<Attempt> Attempts = new List<Attempt>();
        public AttemptStore Store { get; private set; }
        public LiveItemCounts Live { get; private set; }

        // --- the segment being run ----------------------------------------
        public Segment Segment { get; private set; }
        public string LoadedSegmentId { get; private set; }
        private int _armedRevision;
        private string _armedCheckpoints = "";

        // The level a run was armed in (build index: an int, no string per
        // tick). Quitting to the title screen kept the run's clock going and
        // its line drawn there (author, v0.24.7); a load restore reloads the
        // same level, so its index does not change.
        public int ArmedScene { get; private set; }
        public string ArmedRoute { get; private set; }
        private int _otherRouteCount;
        /// The runner's own attempts LoadAttemptsFor left out as another route's (the Runs tab says so, T-2554).
        public int OwnOtherRoute { get; private set; }
        /// Saved runs of the loaded segment that did not read (the Runs tab's NOT READ while it is played, T-2556).
        public int Unread { get; private set; }
        // Set around ArmRun when a Go switched segments: the dropped attempt
        // was another segment's, not this one's failure.
        private bool _failedFromOtherSegment;

        // --- comparison ----------------------------------------------------
        public Attempt ReferenceAttempt { get; set; }
        public Reference ReferenceKind { get; set; }
        // The live delta (T-0745): where the runner is on the comparison's
        // recorded path, against its time there (Data/LiveDelta).
        private readonly LiveDelta _pathDelta = new LiveDelta();
        private Attempt _pathFor;
        private float _delta;
        public bool HasDelta { get; set; }
        /// The live delta to show, seconds (one decimal; NaN: none - off the
        /// comparison's path, no recording, no run).
        public float LiveDeltaNow { get { return HasDelta ? _delta : float.NaN; } }

        /// What the timer last said about itself (the Runs tab shows it).
        public string Status { get; set; }

        // Runs started on this segment, finished or not (AttemptStore
        // started.txt); never fewer than the finished ones on file.
        public int Started { get; private set; }

        /// Runs finished since launch (a TAS recording stops on the next
        /// one) and the last one's time.
        public int FinishedRuns { get; private set; }
        public float LastFinishSeconds { get; private set; }

        private RunUploadModule _upload;
        // The run's performance summary (T-0953): collected while the clock runs, only with the runner's yes to sending.
        private PerfSampler _perfSampler;
        private RunModeModule _runMode;

        // IRunTimer: run mode's view of the timer (T-0466).
        private System.Action<int, float> _splitReached;
        private System.Func<Segment, float, RunModeOutcome> _finished;
        long IRunTimer.TimerMs() { return TimerMsNow(); }
        long IRunTimer.TimedLoadMs() { return TimedLoadMsNow(); }
        void IRunTimer.RecordMark(RunMark mark)
        {
            Attempt cur = Run.Recorder.Current;
            if (Run.Recorder.State == RunRecorder.RunState.Running && cur != null && cur.Marks.Count < RunMarkLog.Cap) cur.Marks.Add(mark);
        }
        private System.Action _beforeFinish;
        System.Action IRunTimer.BeforeFinish { get { return _beforeFinish; } set { _beforeFinish = value; } }
        System.Action<int, float> IRunTimer.SplitReached { get { return _splitReached; } set { _splitReached = value; } }
        System.Func<Segment, float, RunModeOutcome> IRunTimer.Finished { get { return _finished; } set { _finished = value; } }

        public RunTimerModule()
        {
            ArmedScene = -1;
            ArmedRoute = "";
            Status = "";
            ReferenceKind = Reference.Best;
        }

        // ------------------------------------------------------------------
        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            DeclareCommands(ctx.Commands);
            if (ctx.Notice != null) ctx.Notice.KeepClearToo = CardOnScreen;   // notices never run under the card (T-2552)
            _l = new SafeRunTimerListener(null, ctx.Log);
            _perfSampler = ctx.Perf.Create();

            Store = new AttemptStore(new Core.BepLog(ctx.Log), ctx.ConfigDirectory);
            Live = new LiveItemCounts(ctx.Inventory);

            // Pulled only when a state sample is due (5 Hz), not read every
            // frame and thrown away.
            Run.Recorder.StateSource = ReadState;
            _items = new ItemCounter(ctx.Log, ctx.Inventory);
            ItemCounter.Install(ctx.Log, OverlayPlugin.PluginGuid);
            Run.Recorder.ItemSource = _items.Fill;

            // Finished runs to the website (Modules/RunUploadModule).
            _upload = Host.Find<RunUploadModule>();
            _runMode = Host.Find<RunModeModule>();
            // Load-removed time reads the game's load state (gotcha 16: say what it found).
            Ctx.Log.LogInfo("Load-removed time: the game's load state from " + GameLoading.Resolve() + ".");
            Ctx.Timer = this;   // run mode reads it from the context (T-0466)
            if (_upload != null)
            {
                _upload.CurrentSegment = SegmentForUpload;
                _upload.SavedRunTexts = SavedRunsForUpload;
                _upload.RunnerIdNow = RunnerIdNow;
                _upload.PreviousRunnerIdNow = PreviousRunnerIdNow;
                _upload.NewRunnerId = LocalRunnerId;
                _upload.SetRunnerId = delegate(string id) { _localRunnerId.Value = id; };
                _upload.NewRunnerIdTaken = delegate { _localRunnerId.Value = RunnerIdentity.RandomRunnerId(); };
                _upload.RunnerNameNow = RunnerNameNow;
            }

            InitSounds(ctx);   // before InitSplits: its Edit HUD rows include the sounds row
            InitSplits(ctx);
            InitRunner(ctx);
            InitActors(ctx);
            InitWorld(ctx);
            InitBuildings(ctx);
        }

        public override void Shutdown()
        {
            ItemCounter.Uninstall();
            ShutdownActors();
            ShutdownWorld();
            ShutdownBuildings();
            Store.SwapReady();
            RecordUnfinished("the game closed");
        }

        private float[] ReadState()
        {
            return Ctx.PlayerState.Read();
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            map.Add("run.manualSplit", KeyCode.F12, "Manual split / finish", ManualAdvance);
            // Held past the threshold into the attempt, red ring (T-0516).
            map.AddHeld("run.abort", KeyCode.LeftBracket, "Abort run", AbortRun, TimerMsNow, true);
            map.Add("run.cycleComparison", KeyCode.None, "Splits: next comparison", CycleComparison);
            // Settings > Keys, TIMER's show / hide (T-0748): the timer of where you are - the
            // run's or spot's splits panel, else the free timer (T-0749).
            map.Add("run.showTimer", KeyCode.None, "Show / hide the timer", ToggleTimerShown);
            // The free timer's own keys (T-0749), unbound: F8 / F9 / \ clashed with practice keys before;
            // new ids, as v0.6.0 saved those keys under timer.toggle / reset / split.
            map.Add("timer.free.startStop", KeyCode.None, "Free timer: start / stop", FreeStartStop);
            map.Add("timer.free.reset", KeyCode.None, "Free timer: reset", FreeReset);
            map.Add("timer.free.split", KeyCode.None, "Free timer: split", FreeSplit);
            map.Add("timer.free.undoSplit", KeyCode.None, "Free timer: undo split", FreeUndoSplit);
            // what these keys leave unsaid (the command line's `do`)
            map.ForLine("run.manualSplit", delegate
            {
                if (Run.Recorder.State == RunRecorder.RunState.Idle) return NoRunOn;
                return Run.Recorder.State == RunRecorder.RunState.Armed && !Ctx.Player.Found ? NoticeRules.LoadGameFirst : null;
            }, null);
            map.ForLine("run.abort", delegate { return Segment == null || (_l.PracticeOn && Run.Recorder.State == RunRecorder.RunState.Armed) ? NoRunOn : null; }, null);
            map.ForLine("timer.free.split", delegate { return !AutoTiming && !Free.Running ? "the free timer is not running" : null; }, null);
            map.ForLine("timer.free.undoSplit", delegate { return !AutoTiming && Free.SplitCount == 0 ? "no split to undo" : null; }, null);
        }

        private const string NoRunOn = "no run is on";

        // The command line's compare (T-2192) in the run file; the practice file's has the runners too (PracticeRunModule).
        private static readonly string[] CompareWords = { "Best", "Last", "Average", "Best segments" };

        private void DeclareCommands(CommandSet set)
        {
            set.Add(this, 131, new CommandDef
            {
                Name = "compare", Does = "Compare your run to", Keywords = "comparison against splits delta", Examples = new[] { "compare best segments" },
                Args = delegate { return new List<CommandArg> { CommandArg.Words("run", CompareWords, (int)ReferenceKind < CompareWords.Length ? CompareWords[(int)ReferenceKind] : null) }; },
                Run = delegate(IList<string> a)
                {
                    if (!SelectComparison((Reference)System.Array.IndexOf(CompareWords, a[0]))) return CommandOutcome.Not("COMPARISON NOT CHANGED", "a run is on, end it first");
                    return CommandOutcome.Done("COMPARE TO", NoticeRules.Grey(ComparisonName()));
                },
            });
        }

        /// The running timer in ms, -1 when none (run mode's chain).
        private long TimerMsNow()
        {
            return Run.TimerMs();
        }

        /// Every ms of load the timer has counted, ever (run mode's `load`
        /// lines take the difference over one load).
        private long TimedLoadMsNow()
        {
            return Run.TimedLoadMs();
        }

        /// A timed segment is armed or running (TAS "Record timed runs").
        public bool TimedRunArmed
        {
            get { return Timing && Segment != null && Run.Recorder.State != RunRecorder.RunState.Idle; }
        }

        /// The run's state for this spot, Idle when the armed run is
        /// another spot's or nothing times it (the start strip).
        public RunRecorder.RunState StateFor(Segment s)
        {
            if (s == null || !ReferenceEquals(s, Segment) || !Timing) return RunRecorder.RunState.Idle;
            return Run.Recorder.State;
        }

        /// The spot the runner is on: the armed segment, else `FallbackSpot`
        /// (the practice file's current spot; practice mode off arms nothing).
        public System.Func<Segment> FallbackSpot;

        private Segment SegmentForUpload()
        {
            if (Segment != null) return Segment;
            return FallbackSpot != null ? FallbackSpot() : null;
        }

        /// The runner's own saved runs only - an imported .foseg's runs are
        /// other runners' and theirs to upload.
        private List<string> SavedRunsForUpload()
        {
            Segment s = SegmentForUpload();
            if (s == null) return null;
            List<string> texts = Store.RunTexts(s.Id);
            if (texts == null) return null;
            string own = RunnerIdNow(), previous = PreviousRunnerIdNow();
            List<string> mine = new List<string>(texts.Count);
            string name = RunnerNameNow();
            for (int i = 0; i < texts.Count; i++)
                if (AttemptOwners.IsOwn(AttemptOwners.RunnerIdOf(texts[i]), own, previous))
                    // an old one: name it, as an export does; one under the Steam-id hash: the current id (T-0478)
                    mine.Add(AttemptFormat.WithRunner(AttemptOwners.Restamp(texts[i], previous, own), own, name));
            return mine;
        }

        public Vector3 PlayerPosition()
        {
            return Ctx.Player.Found ? Ctx.Player.Transform.position : Vector3.zero;
        }

        // --- arming and dropping ------------------------------------------------

        /// The player was placed at a spot (the practice file decided who
        /// times it: `source`). False when nothing is armed (a plain spot).
        public bool PlaceAtSpot(Segment s, ArmSource source, string cause)
        {
            // Before Segment / the splits move on to the new entry.
            RecordUnfinished("placed at a spot");

            if (s == null || !s.IsTimed || !Host.FeatureShown(ForestOverlay.Data.Feature.Timing))
            {
                Run.Placed(false, ArmSource.None, _l.PracticeOn);
                // A plain spot is a teleport, not a run.
                Segment = null;
                Run.Abort();
                _l.Dropped(DropKind.PlainSpot);
                if (s != null && s.Start.IsSet != s.End.IsSet)
                    Ctx.Log.LogInfo("Run '" + s.Id + "': not armed - the spot has " + (s.Start.IsSet ? "a start and no end" : "an end and no start") + ".");
                Status = s == null
                    ? "no entry selected"
                    : !s.IsTimed ? "'" + s.Name + "' is a spot, not a timed segment"
                    : "Timing is off";
                return false;
            }

            Segment = s;
            Run.Placed(true, source, _l.PracticeOn);
            if (source == ArmSource.RunMode && !_l.PracticeOn)
                Ctx.Log.LogInfo("Run '" + s.Id + "': timed by run mode (practice mode is off).");
            // Another segment's still-running attempt is not this one's failure.
            _failedFromOtherSegment = Run.Recorder.State == RunRecorder.RunState.Running &&
                                      !(s.Id == LoadedSegmentId && s.RouteFingerprint() == ArmedRoute);
            LoadAttemptsFor(s);
            ArmRun(cause);
            _failedFromOtherSegment = false;
            return true;
        }

        /// Run mode's own start (IRunTimer): a timed segment armed for run
        /// mode, in the frame control arrives. `startNow` (a category whose
        /// clock starts at control, T-0536): the clock runs from this call,
        /// with no start event. Otherwise the start trigger is primed here,
        /// so its event later in this same frame starts the clock
        /// (Data/RunTimer.ArmedAtControl).
        public bool ArmRunStart(Segment s, string cause, bool startNow)
        {
            if (!PlaceAtSpot(s, ArmSource.RunMode, cause)) return false;
            Run.ArmedAtControl(Ctx.Player.Body, Live, Time.frameCount, startNow);
            if (startNow && Run.Recorder.State == RunRecorder.RunState.Running)
            {
                ClockStarted();
                Status = "running";
                Ctx.Log.LogInfo("Run '" + s.Id + "': clock started at control (frame " + Time.frameCount + ").");
            }
            return true;
        }

        /// A fresh attempt on the current segment.
        public void ArmRun(string cause)
        {
            // An official run whose clock already ran is never armed again,
            // whoever asks (T-0536): only a new placement - a new-game start,
            // which PlaceAtSpot has told the timer before this - arms one.
            if (!Run.CanArm(_l.PracticeOn))
            {
                Ctx.Log.LogInfo("Run '" + (Segment != null ? Segment.Id : "?") + "': not armed after " + cause +
                                " - an official run's clock has run; a new game starts the next run.");
                return;
            }
            _l.Arming();   // a new arming is a new attempt (the restart hold goes)

            RecordUnfinished("re-armed");   // before its splits are cleared
            _pathDelta.Clear();
            _pathFor = null;
            HasDelta = false;

            _armedRevision = Segment.Revision;
            _armedCheckpoints = Segment.CheckpointsKey();
            ArmedScene = SceneManager.GetActiveScene().buildIndex;
            ArmedRoute = Segment.RouteFingerprint();

            Ctx.PlayerState.Resolve();   // T-0397: names must exist before the copy
            Run.Recorder.StateChannels = Ctx.PlayerState.Channels;
            Run.Recorder.ChannelSource = delegate { return Ctx.PlayerState.Channels; };
            if (!_failedFromOtherSegment) _l.Dropping(DropKind.Rearm);   // a Go / restart without a start state re-arms mid-run
            // The timer primes the start trigger on its first look (standing
            // in the start zone after teleporting in does not start the run),
            // captures the item baseline and the events seen so far.
            Run.Arm(Segment, ArmedRoute, Segment.HasSpawn ? Segment.SpawnPosition : PlayerPosition(),
                    Live, Ctx.Events.Count, this);

            _l.Armed(cause);
            SelectReference();
            ArmSplits();
            Status = "armed: " + Segment.Name;
            Ctx.Log.LogInfo("Run '" + Segment.Id + "': armed after " + cause + " (start: " + Segment.Start.Describe() + ").");
        }

        // Run mode ended under a run it timed (the run file alone, where practice
        // mode is off): the timer stops with it; with the practice file loaded the
        // run goes on as practice's.
        private void RunModeEnded()
        {
            if (Run.RunModeEnded(_l.PracticeOn))
            {
                if (Segment != null)
                    Ctx.Log.LogInfo("Run '" + Segment.Id + "': " +
                                    (Run.Recorder.State == RunRecorder.RunState.Running ? "aborted" : "disarmed") +
                                    " - run mode ended.");
                _l.Dropping(DropKind.RunModeEnded);
                RecordUnfinished("run mode ended");
                Run.Abort();
                HasDelta = false;
                Segment = null;
                _l.Dropped(DropKind.RunModeEnded);
                Status = "run mode ended";
            }
        }

        public Func<float> EndTime { get; set; }
        public Action<string> Aborted { get; set; }

        /// Timing ticked off (T-0786): the spot becomes plain, as PlaceAtSpot makes it with Timing
        /// off - a running attempt kept as unfinished, an armed one disarmed, never armed again - and
        /// a running free timer stops, so nothing times with no HUD and no keys.
        public override void FeatureTurnedOff(ForestOverlay.Data.Feature f)
        {
            if (f != ForestOverlay.Data.Feature.Timing) return;
            if (Free.Running) Free.StartStop();
            if (Segment == null && Run.Recorder.State != RunRecorder.RunState.Running) return;
            bool wasRunning = Run.Recorder.State == RunRecorder.RunState.Running;
            float at = Run.Recorder.Elapsed;
            Ctx.Log.LogInfo("Run '" + (Segment != null ? Segment.Id : "?") + "': Timing turned off - " +
                            (wasRunning ? "the attempt dropped" : "disarmed") + ", the spot is plain.");
            _l.Dropping(DropKind.Abort);
            RecordUnfinished("Timing turned off");
            Run.Placed(false, ArmSource.None, _l.PracticeOn);
            Segment = null;
            Run.Abort();
            HasDelta = false;
            MarkAborted(wasRunning, at);
            _l.Dropped(DropKind.PlainSpot);
            Status = "Timing is off";
        }

        /// The runner's abort ([): kept as an unfinished attempt, the spot
        /// armed again - but never an official run whose clock has run
        /// (RunTimer.AbortByRunner / CanArm, RunTiming.RearmAfterAbort,
        /// T-0536): its clock only starts by the category's rule, so the
        /// timed run is over, however often the key is pressed, and the
        /// next starts with a new game.
        public void AbortRun()
        {
            bool wasRunning = Run.Recorder.State == RunRecorder.RunState.Running;
            float at = Run.Recorder.Elapsed;
            _l.Dropping(DropKind.Abort);
            RecordUnfinished("aborted");
            AbortOutcome outcome = Run.AbortByRunner(_l.PracticeOn);
            HasDelta = false;
            _l.Dropped(DropKind.Abort);
            MarkAborted(wasRunning, at);
            Status = "aborted";

            if (outcome == AbortOutcome.Ended)
            {
                Status = OfficialAbortedText;
                Ctx.Notice.Show(NoticeKind.Happened, "RUN ABORTED", NextRunNewGame);
                Ctx.Log.LogInfo("Run '" + (Segment != null ? Segment.Id : "?") + "': aborted by the runner - an official run's clock " +
                                "is not armed again; a new game starts the next run.");
                if (Aborted != null) Aborted("the clock had run");
                return;
            }
            if (outcome == AbortOutcome.Over)
            {
                // Finished, or aborted before (T-0647): nothing to abort.
                Status = OfficialOverText;
                Ctx.Notice.Show(NoticeKind.Happened, "RUN OVER", NextRunNewGame);
                Ctx.Log.LogInfo("Run '" + (Segment != null ? Segment.Id : "?") + "': abort key with no run going - nothing aborted; " +
                                "a new game starts the next run.");
                if (Aborted != null) Aborted("no run going");
                return;
            }
            if (Segment != null) ArmRun("abort");
        }

        private const string OfficialAbortedText = "Run aborted. The next run starts with a new game.";
        private const string OfficialOverText = "The run is over. The next run starts with a new game.";
        private const string NextRunNewGame = "the next run starts a new game";

        /// A reload on death, or run mode's end of an official attempt, ends
        /// the running attempt (IRunTimer): the runner's abort, with its own cause.
        public bool EndAttemptForReload(string cause)
        {
            if (Run.Recorder.State != RunRecorder.RunState.Running) return false;
            float at = Run.Recorder.Elapsed;
            Ctx.Log.LogInfo("Run '" + (Segment != null ? Segment.Id : "?") + "': aborted - " + cause + ".");
            _l.Dropping(DropKind.Abort);
            RecordUnfinished(cause);
            Run.Abort();
            HasDelta = false;
            _l.Dropped(DropKind.Abort);
            MarkAborted(true, at);
            Status = cause;
            if (Segment != null) ArmRun("reload");
            return true;
        }

        /// The spot's files were deleted while its attempts are still in memory (they outlive a Go to
        /// another place and the title screen): the next arming reads them again and builds new stats.
        public void SavedTimesGone(string id)
        {
            if (LoadedSegmentId != id) return;
            LoadedSegmentId = null;
            _statsKey = "";
        }

        /// Practice deleted a spot: if it is the armed one, the run, the
        /// splits, the lines and the "armed" HUD line go with it.
        public void SpotDeleted(Segment gone)
        {
            if (gone != null) SavedTimesGone(gone.Id);
            if (gone == null || Segment == null || !ReferenceEquals(Segment, gone)) return;
            Ctx.Log.LogInfo("Run '" + gone.Id + "': " + (Run.Recorder.State == RunRecorder.RunState.Running ? "aborted" : "disarmed") +
                            " - the spot was deleted.");
            _l.Dropping(DropKind.SpotDeleted);
            Run.Abort();
            HasDelta = false;
            Segment = null;
            Run.Released(_l.PracticeOn);
            _l.Dropped(DropKind.SpotDeleted);
            _splitsDirty = true;
            _l.AttemptsChanged();
            Status = "the spot was deleted";
        }

        /// A restart voids the run at once; PlaceAtSpot arms it again once
        /// the spot is ready.
        public void Restarting()
        {
            _l.Dropping(DropKind.Restart);
            if (Run.Recorder.State == RunRecorder.RunState.Running && Segment != null)
                Ctx.Log.LogInfo("Run '" + Segment.Id + "': aborted - restarting the spot.");
            RecordUnfinished("restart");
            Run.Abort();
            HasDelta = false;
            _l.Dropped(DropKind.Restart);
            _splitsDirty = true;
        }

        // Left the level (title screen): the run is not finished and not
        // saved, and nothing of it is drawn. Going back to the spot (F7,
        // Go) arms it again.
        // Recorded as an abort ([): an unfinished attempt (PB chance,
        // playtime), its line kept as the failed one - and said on screen,
        // since the runner did not ask for it (runner request: "runs
        // continue at the main menu").
        private void LeaveLevel()
        {
            bool running = Run.Recorder.State == RunRecorder.RunState.Running;
            string where = PlayerRef.AtTitleScreen ? "the game went back to the title screen" : "the level unloaded";
            Ctx.Log.LogInfo("Run '" + Segment.Id + "': " + (running ? "aborted" : "disarmed") +
                            " - left the level, " + where + " (not saved).");
            _l.Dropping(DropKind.LeftLevel);
            RecordUnfinished("left the level");
            Run.Abort();
            HasDelta = false;
            Segment = null;
            // A run mode run's timing went with it; the next run start arms again.
            Run.Released(_l.PracticeOn);
            _l.Dropped(DropKind.LeftLevel);
            Status = (running ? "run aborted - " + where : "left the level") + " - go to the spot again to run it";
            if (running) Ctx.Notice.Show(NoticeKind.Happened, "RUN ABORTED", (PlayerRef.AtTitleScreen ? "back at the title screen" : "the level unloaded") + ", kept as unfinished");
        }

        private LiveRunPack _livePack;

        /// The run being played is packed as it goes (T-1234); one that is not finished is dropped.
        private void PackLive()
        {
            Attempt now = Run.Recorder.Current;
            if (_livePack != null && !ReferenceEquals(_livePack.Run, now)) { _livePack.Drop(); _livePack = null; }
            if (now == null || _l.NotRunnersRun || Run.ResumedFrom >= 0) return;
            if (_livePack == null) _livePack = new LiveRunPack(now);
            if (!_livePack.Waits) return;
            double ms = PackPace.Take();
            if (ms <= 0) return;
            try { _livePack.Go(ms); }
            catch (System.Exception e)
            {
                // Its text is written at the finish instead.
                Ctx.Log.LogWarning("Run '" + now.AnchorLabel + "': packing it while it is played failed: " + e.Message);
                _livePack.Fail();
            }
        }

        // ------------------------------------------------------------------
        public override void Tick()
        {
#if DEV
            FinishMemory.Tick(Ctx.Log);
#endif
            RefreshSplits();
            TickFree();
#if DEV
            RunMemory.Tick(Run.Recorder.State == RunRecorder.RunState.Running ? Run.Recorder.Current : null, Run.Recorder.Elapsed, Ctx.Log);
#endif
            TickRunner();
            TickActors();
            TickSounds();
            TickWorld();
            TickBuildings();
            Asked("what happened");
            PackLive();
            if (Store.PackingWaits(PackPace.Free))   // the last saved runs, made small on disk (T-1231)
            {
                double packMs = PackPace.Take();
                if (packMs > 0) Store.PackSome(packMs, PackPace.Free);
            }
            Asked("packing");
            // A run that ended without a finish (aborted, left): nothing to keep.
            if (_perfSampler.Active && Run.Recorder.State != RunRecorder.RunState.Running) _perfSampler.End();

            if (Segment != null && SceneManager.GetActiveScene().buildIndex != ArmedScene) LeaveLevel();
            if (ArmSource == ArmSource.RunMode && !Ctx.Run.Active) RunModeEnded();

            // The replay camera plays the comparison back: no triggers are
            // read meanwhile (the player is held; no run arms or starts).
            if (_l.SuspendTriggers)
            {
                Run.SyncEvents(Ctx.Events.Count);
                if (BagReturning != null && BagReturning()) Run.BagReturningUnseen();
                return;
            }

            // Events that arrive while nothing is armed are not ours to
            // act on later.
            if (!Timing) { Run.SyncEvents(Ctx.Events.Count); return; }

            if (!Ctx.Player.Found || Segment == null) { Run.SyncEvents(Ctx.Events.Count); return; }

            // TIMED unticked: a plain spot now, as after a Go to one - a running attempt
            // kept as unfinished, no panel, and the free timer's keys free again.
            if (Segment.Revision != _armedRevision && !Segment.IsTimed)
            {
                Ctx.Log.LogInfo("Run '" + Segment.Id + "': " + (Run.Recorder.State == RunRecorder.RunState.Running ? "aborted" : "disarmed") +
                                " - the spot is not timed any more.");
                PlaceAtSpot(Segment, ArmSource.None, "not timed");
                Run.SyncEvents(Ctx.Events.Count);
                return;
            }

            // The segment can be edited while armed. Re-arm against the
            // new geometry rather than keeping a run pointed at a zone
            // that has moved.
            // A running attempt whose checkpoints changed (added, removed,
            // reordered, moved) cannot be timed against the old layout, and
            // its splits would not match the new rows (T-0501): it is
            // stopped as an unfinished one (a gold it set is kept, T-0494)
            // and the spot re-armed. Other edits wait for the run to end.
            if (Segment.Revision != _armedRevision &&
                Run.Recorder.State == RunRecorder.RunState.Running &&
                Segment.CheckpointsKey() != _armedCheckpoints)
            {
                Ctx.Log.LogInfo("Run '" + Segment.Id + "': checkpoints edited mid-run - attempt stopped, spot re-armed.");
                RecordUnfinished("checkpoints edited");   // under the old route, before the reload
                LoadAttemptsFor(Segment);
                ArmRun("checkpoints edited");
                Status = "checkpoints changed - the attempt was stopped; restart to time it again";
            }
            else if (Segment.Revision != _armedRevision &&
                Run.Recorder.State != RunRecorder.RunState.Running)
            {
                LoadAttemptsFor(Segment);
                ArmRun("segment edit");
                Status = "segment edited - re-armed";
            }

            Vector3 pos = Ctx.Player.Transform.position;

            // Item triggers read the live inventory, so it has to be fresh.
            RefreshTriggerInventory();

            Ctx.PlayerState.Resolve();

            // The triggers, then the clock (Data/RunTimer.Frame); what a start,
            // a split or the end does comes back through the ITimerSink members
            // below. Load-removed time reads the game's load state this frame.
            Run.BagReturning = BagReturning != null && Run.ReferencedItemIds.Count > 0 && BagReturning();
            Run.ItemsSettling = Run.BagReturning || (HandsSettling != null && Run.ReferencedItemIds.Count > 0 && HandsSettling());
            Asked(AskedByTheRest);
            Run.Frame(Ctx.Player.Body, Ctx.Player.HorizontalSpeed, Time.unscaledDeltaTime, GameLoading.Now, Live,
                      Ctx.Events, Time.frameCount, this);
            Asked("the runner");

            // Only against the run the splits compare to (a times-only
            // comparison has no recording of its own: no live delta).
            if (Run.Recorder.State == RunRecorder.RunState.Running && ReferenceAttempt != null && LiveDelta.Fits(ReferenceKind))
            {
                // Another comparison picked mid-run: its path from the current split.
                if (!ReferenceEquals(_pathFor, ReferenceAttempt)) AnchorDelta(Run.Splits.Count - 1);
                HasDelta = _pathDelta.Step(pos, Run.Recorder.Elapsed, Time.unscaledDeltaTime);
                _delta = _pathDelta.Shown;
            }
            else HasDelta = false;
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

        /// Set by the practice file (PracticeRunModule): a restore is still putting
        /// its captured items back in the hands. Null in the run file alone, where
        /// nothing restores (T-1340).
        public Func<bool> HandsSettling;

        /// The same for a replay's end that still has the watcher's own bag and hands to put back (T-1349).
        public Func<bool> BagReturning;

        private void RefreshTriggerInventory()
        {
            if (Run.ReferencedItemIds.Count == 0) return;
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

        // --- ITimerSink: what the timer found, as a runner sees it --------------

        void ITimerSink.RefreshInventory()
        {
            Ctx.Inventory.Resolve();
            Ctx.Inventory.Refresh();
        }

        void ITimerSink.EventSeen(int index, Vector3 position)
        {
            _marks.Event(index, position);   // a replay shows it
        }

        void ITimerSink.Started()
        {
            ClockStarted();
            Status = "running";
            // An official run's start is its category's rule: in the log, so
            // a report shows which frame the clock took (T-0536).
            if (Run.Official(_l.PracticeOn))
                Ctx.Log.LogInfo("Run '" + Segment.Id + "': clock started on " + Segment.Start.Describe() + " (frame " + Time.frameCount + ").");
        }

        void ITimerSink.Split(int row, float t)
        {
            RecordSplit(row, t);
            Status = "split " + Run.Splits.Count + "/" + Segment.Checkpoints.Count +
                     "  " + Format(t);
            Ctx.Log.LogInfo("Run '" + Segment.Id + "': checkpoint " + Run.Splits.Count + "/" +
                            Segment.Checkpoints.Count + " at " + Format(t) + ".");
            _l.Split(row);   // a gold from practice, a checkpoint state
            CheckpointSound();   // T-1055
        }

        void ITimerSink.EndBlocked(int next, Trigger outstanding)
        {
            // Said, not silently ignored: a run that will not
            // finish looks exactly like a broken end trigger.
            Status = "end reached, but checkpoint " + (next + 1) + "/" + Segment.Checkpoints.Count +
                     " (" + outstanding.Describe() + ") was not - the run goes on. F12 skips it.";
            Ctx.Log.LogInfo("Run '" + Segment.Id + "': end reached with checkpoint " + (next + 1) +
                            " (" + outstanding.Describe() + ") outstanding" + ItemReading(outstanding) + ".");
        }

        void ITimerSink.Finished()
        {
            FinishRun();
        }

        void ITimerSink.AutoSplit(string why)
        {
            Ctx.Log.LogInfo("Run '" + Segment.Id + "': autosplit on " + why + " at " + Format(Run.Recorder.Elapsed) + ".");
        }

        /// The clock stands until the first input after a restart (T-0497).
        float ITimerSink.ClockDt(float dt)
        {
            return _l.ClockDt(dt);
        }

        /// The run just started (by its trigger or F12): the started count,
        /// the replay's watch, the splits table's fresh rows.
        private void ClockStarted()
        {
            if (Segment != null && !_l.NotRunnersRun)
            {
                Started = Mathf.Max(Started, Attempts.Count) + 1;
                Started = Store.SetStarted(Segment.Id, Started);
            }
            _marks.Start();
            BuildWatch.RunBegan();
            _l.Started();
            ResetSplits();   // the last run's times stay up until now
            if (_upload != null && !_l.NotRunnersRun && _upload.PerfStarting(false)) Ctx.Perf.Start(_perfSampler, SplitRows);
            AnchorDelta(-1);
        }

        /// The live delta starts over at split `row` (-1: the start), where
        /// the comparison was when it reached it: the run's start, a split, a
        /// checkpoint restore. A comparison with no recording has no path.
        public void AnchorDelta(int row)
        {
            Attempt a = ReferenceAttempt;
            if (!ReferenceEquals(_pathFor, a))
            {
                _pathFor = a;
                _pathDelta.Begin(a != null ? a.Samples : null);
            }
            HasDelta = false;
            float at = ComparisonTimeAt(a, row);
            _pathDelta.Section(row < 0 ? 0f : at, ComparisonTimeAt(a, row + 1));
            _pathDelta.Anchor(at);
        }

        // The recording's time at split `row` (-1: 0, the start; the last row:
        // its end); NaN when it has no time for it (another route's splits).
        private float ComparisonTimeAt(Attempt a, int row)
        {
            if (a == null || Segment == null) return float.NaN;
            if (row < 0) return 0f;
            int checkpoints = Segment.Checkpoints.Count;
            if (row == checkpoints) return a.Duration;
            if (row > checkpoints || a.Splits == null || a.Splits.Length != checkpoints) return float.NaN;
            return a.Splits[row];
        }

        // What an item trigger reads now - the log line a "checkpoint never
        // fired" report needs.
        private string ItemReading(Trigger t)
        {
            if (t.Kind != TriggerKind.Item) return "";
            return "; holding " + Live.AmountOf(t.ItemId) + ", " + Run.Baseline.AmountOf(t.ItemId) + " at the start";
        }

        /// Manual split, or finish when all checkpoints are done. Lets a
        /// segment be driven by hand while its triggers are still being
        /// worked out.
        public void ManualAdvance()
        {
            RunRecorder.RunState state = Run.Recorder.State;
            if (state == RunRecorder.RunState.Armed && !Ctx.Player.Found) return;
            if (state == RunRecorder.RunState.Idle) { Status = "no run armed"; return; }

            switch (Run.Advance(Ctx.Player.Found ? Ctx.Player.Transform.position : Vector3.zero, Live, Run.Official(_l.PracticeOn)))
            {
                case ManualStep.Refused:
                    // An official run starts and ends by its category's rule
                    // (T-0536): said, so the key does not look dead.
                    Status = state == RunRecorder.RunState.Armed ? OfficialStartText(Segment) : OfficialEndText(Segment);
                    Ctx.Notice.Show(NoticeKind.NotDone, "SPLIT KEY NOT USED", state == RunRecorder.RunState.Armed ? OfficialStartShort(Segment) : NoticeRules.Grey(OfficialEndText(Segment)));
                    Ctx.Log.LogInfo("Run '" + (Segment != null ? Segment.Id : "?") + "': manual split key ignored - an official run " +
                                    (state == RunRecorder.RunState.Armed ? "starts" : "ends") + " by its category's rule.");
                    break;

                case ManualStep.Started:
                    ClockStarted();
                    Status = "running (manual start)";
                    break;

                case ManualStep.Split:
                    RecordSplit(Run.Splits.Count - 1, Run.Recorder.Elapsed);
                    CheckpointSound();   // T-1055
                    Status = "split " + Run.Splits.Count + " (manual)";
                    Ctx.Log.LogInfo("Run '" + Segment.Id + "': checkpoint " + Run.Splits.Count + " split by hand at " +
                                    Format(Run.Recorder.Elapsed) + ".");
                    break;

                case ManualStep.Finish:
                    FinishRun();
                    break;
            }
        }

        /// What starts an armed official run's clock, said when F12 is
        /// pressed for it: the category's start. Armed means it waits for
        /// the first input - a clock that starts at control is running from
        /// the arming and never waits (an aborted one is not armed again).
        // The notice's grey part of OfficialStartText (T-0761).
        private static string OfficialStartShort(Segment s)
        {
            bool input = s != null && s.Start.Kind == TriggerKind.Event &&
                         TriggerEvaluator.EventMatches(s.Start.EventName, TriggerParser.FirstInput);
            return input ? "the clock starts on the first input" : "the clock starts by itself";
        }

        private static string OfficialStartText(Segment s)
        {
            bool input = s != null && s.Start.Kind == TriggerKind.Event &&
                         TriggerEvaluator.EventMatches(s.Start.EventName, TriggerParser.FirstInput);
            return input ? "The clock starts on the first input: any key, button or movement, not the camera."
                         : "The clock starts by itself when a run starts.";
        }

        /// "The run ends at the end button." - or by itself, for a category
        /// that ends on another event.
        private static string OfficialEndText(Segment s)
        {
            bool button = s != null && s.End.Kind == TriggerKind.Event && s.End.EventName == EndgameEvents.EndButton;
            return button ? "The run ends at the end button." : "The run ends by itself.";
        }

        // The Dev build logs what a finish asks of the memory (Game/FinishMemory, T-1237); a release build has no calls.
        [System.Diagnostics.Conditional("DEV")]
        private void FinishStep(string step)
        {
#if DEV
            if (step == null) { FinishFrame.Finished(); RunMemory.End(Ctx.Log); FinishMemory.Begin(); }
            else FinishMemory.Mark(step);
#endif
        }

        // The same for the run itself (Game/RunMemory, T-1238): what was asked for since the last mark was this part's.
        private const string AskedByTheRest = "the game and the rest";

        [System.Diagnostics.Conditional("DEV")]
        private static void Asked(string part)
        {
#if DEV
            RunMemory.Mark(part);
#endif
        }

        /// The reader itself; in the Dev build what it asks for is counted as `part`'s.
        private static PropSource Counted(string part, PropSource read)
        {
#if DEV
            return delegate(RunRecorder run, float t, bool full)
            {
                RunMemory.Mark("the runner");
                read(run, t, full);
                RunMemory.Mark(part);
            };
#else
            return read;
#endif
        }

        // The run was left: what follows (a restore) is not its own.
        [System.Diagnostics.Conditional("DEV")]
        private void AskedEnds()
        {
#if DEV
            RunMemory.End(Ctx.Log);
#endif
        }

        [System.Diagnostics.Conditional("DEV")]
        private void FinishStepsEnd()
        {
#if DEV
            FinishMemory.End(Ctx.Log);
#endif
        }

        private void FinishRun()
        {
            FinishStep(null);
            if (EndTime != null)
            {
                float now = Run.Elapsed, at = EndTime();
                if (Run.Recorder.EndAt(at)) Ctx.Log.LogInfo("Run '" + (Segment != null ? Segment.Id : "?") + "': ended at " + Format(at) + ", the clock was at " + Format(now) + ".");
            }
            if (_beforeFinish != null && Run.Recorder.State == RunRecorder.RunState.Running)
            {
                try { _beforeFinish(); }
                catch (System.Exception e) { Ctx.Log.LogWarning("Run timer: the before-finish listener failed: " + e.Message); }
            }
            Attempt done = Run.Finish();
            if (done == null) { Status = "no run in progress"; return; }
            _l.RunFinishing(done);
            FinishedRuns++;
            LastFinishSeconds = done.Duration;
            // Played by a TAS replay: shown and logged, never saved.
            if (_l.NotRunnersRun)
            {
                _l.TasFinished(done);
                Status = "finished " + Format(done.Duration) + " (TAS replay - not saved)";
                Ctx.Log.LogInfo("Run '" + done.AnchorLabel + "': finished in " + Format(done.Duration) + " by a TAS replay (not saved).");
                return;
            }
            // From a checkpoint state: practice, never a saved run.
            if (Run.ResumedFrom >= 0) { FinishSound(UiSound.Finish); _l.ResumedFinished(done); return; }

            FinishStep("end the recording");
            StampAttempt(done);
            AttachPerf(done);
            LogRunner(done);
            LogActors(done);
            LogWorld(done);
            LogBuildings(done);
            FinishStep("header and performance");
            Attempts.Add(done);
            PlayedFinished += done.Duration;
            string text = null;
            RunParts parts = null;
            LiveRunPack live = _livePack;
            _livePack = null;
            bool saved = live != null && ReferenceEquals(live.Run, done) && live.Begun && Store.Save(live, out parts);
            if (!saved) saved = Store.Save(done, out text) || text == null;   // no text: there was nothing to save
            FinishStep("save");
            if (_upload != null && Segment != null && (text != null || parts != null))
                _upload.Enqueue(Segment, text, parts, done.RunnerId, done.RunnerName);
            FinishStep("queue the upload");
            FinishSplits(done);
            RunModeOutcome outcome = _finished != null ? _finished(Segment, done.Duration) : null;
            ShowResults(done, outcome);
            if (!saved) Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotSaved, NoticeRules.RunNotSavedWhy);
            FinishStep("results");

            Attempt best = RunCompare.Best(Attempts);
            // the stats are the ones from before this run, the runner's best on the website among them (T-1320)
            bool isPb = ReferenceEquals(best, done) && (Stats == null || RunResults.BeatsPb(done.Duration, Stats.Pb));

            Status = "finished " + Format(done.Duration) + (isPb ? "   NEW BEST" : "");
            FinishSound(isPb ? UiSound.NewBest : UiSound.Finish);   // T-1055
            if (isPb) { _pbSinceStats = true; _splitsDirty = true; }   // the timer's line: VS PREVIOUS PB (T-1145)
            SelectReference();
            Ctx.Log.LogInfo("Run '" + done.AnchorLabel + "': finished in " + Format(done.Duration) + (isPb ? " (best)" : "") +
                            " - " + done.Splits.Length + " split time(s) saved, runner '" + done.RunnerName + "' (" + done.RunnerId + ")" +
                            "; load-removed " + Format(LoadClock.LrtOf(done)) + " (" + LoadClock.Describe(done.Loads, done.LoadTime) + ").");
            FinishStep("compare and log");
            _l.RunFinished(done, isPb);
            FinishStepsEnd();
        }

        // The run's performance summary onto the attempt (so its .run text and the upload carry it).
        private void AttachPerf(Attempt done)
        {
            if (!_perfSampler.Active) return;
            try
            {
                done.Perf = Ctx.Perf.Build(_perfSampler, Ctx.Config);
                Ctx.Log.LogInfo("Upload: performance summary of '" + done.AnchorLabel + "': " + done.Perf.Hitches.Count + " hitch(es) " +
                                "(over " + done.Perf.HitchRatio.ToString("0.0#") + "x the median, " + done.Perf.HitchMinMs.ToString("0.0#") + " ms or more above it), " + done.Perf.Loads.Count + " load(s), GC x" + done.Perf.GcCount + ".");
            }
            catch (System.Exception ex) { Ctx.Log.LogWarning("Upload: performance summary not made: " + ex.Message); }
            _perfSampler.End();
        }

        /// After a WATCH whose Full load start let the spot go (LeaveLevel), the runner is put back
        /// where they stood: the spot is shown again as it was - its attempts, stats and last times
        /// kept when they are the same spot's - and nothing is armed (T-1284). Only with no spot and no run.
        public bool ShowSpotAgain(Segment s)
        {
            if (s == null || Segment != null || Run.Recorder.State != RunRecorder.RunState.Idle) return false;
            if (!s.IsTimed || !Host.FeatureShown(ForestOverlay.Data.Feature.Timing)) return false;
            Segment = s;
            ArmedScene = SceneManager.GetActiveScene().buildIndex;   // this level is the spot's now: LeaveLevel leaves it
            LoadAttemptsFor(s);
            ArmedRoute = s.RouteFingerprint();
            SelectReference();
            ArmSplits();   // the same spot and route: the last times stay
            return true;
        }

        public void LoadAttemptsFor(Segment s)
        {
            string route = s.RouteFingerprint();
            if (s.Id == LoadedSegmentId && route == ArmedRoute) return;

            LoadedSegmentId = s.Id;
            Attempts.Clear();
            _otherRouteCount = 0;
            OwnOtherRoute = 0;

            // Attempts are keyed on the segment id so they can be
            // compared between players - but moving a start zone changes
            // what the times mean while leaving the id alone. Times from
            // a different route are kept on disk and left out of the
            // comparison rather than silently racing the new one.
            System.Diagnostics.Stopwatch read = System.Diagnostics.Stopwatch.StartNew();
            int unread;
            List<Attempt> all = Store.LoadAll(s.Id, true, out unread);
            read.Stop();
            Unread = unread;
            // Other runners' attempts (an imported .foseg) compare, never
            // count (Data/AttemptOwners, v0.24.190).
            string own = RunnerIdNow(), previous = PreviousRunnerIdNow();
            List<Attempt> others = new List<Attempt>();

            // An empty route means the attempt predates route tracking: it belongs to the current one
            // rather than throwing away someone's history. The Runs tab's read makes the same split (T-2554).
            OwnOtherRoute = OwnRunData.Pick(all, route, own, previous, Attempts, others);
            for (int i = 0; i < all.Count; i++) if (!OwnRunData.Same(all[i], route)) _otherRouteCount++;
            // The practice file clears another segment's lines and failure,
            // takes the other runners' times as comparisons, and loads its
            // checkpoint practice.
            int otherRunners = _l.AttemptsLoaded(s, others);
            _l.AttemptsChanged();
            Started = Mathf.Max(Store.Started(s.Id), Attempts.Count);
            LoadPlaytime(s.Id, all, own, previous);

            Ctx.Log.LogInfo("Loaded " + Attempts.Count + " attempt(s) for " + s.Id +
                            (others.Count > 0 ? ", " + others.Count + " by other runners (" + otherRunners + " runner(s), comparisons only)" : "") +
                            (_otherRouteCount > 0 ? " (" + _otherRouteCount + " from another route)" : "") +
                            ", files read in " + read.ElapsedMilliseconds + " ms");
        }

        /// The comparison's attempt for the delta, the ghost and the lines.
        public void SelectReference()
        {
            _l.AttemptsChanged();
            switch (ReferenceKind)
            {
                case Reference.Best:
                case Reference.BestSegments:   // no single attempt: race the PB's line
                    ReferenceAttempt = OwnBest();
                    break;
                case Reference.Last:
                    ReferenceAttempt = Attempts.Count > 0 ? Attempts[Attempts.Count - 1] : null;
                    break;
                case Reference.Average:
                    ReferenceAttempt = NearestToAverage();
                    break;
                case Reference.Runner:   // another runner's PB from the website
                    ReferenceAttempt = _l.ExternalReference(Reference.Runner);
                    break;
                case Reference.LiveSplit:   // times only: race your own PB's line
                case Reference.Board:       // a board run: times only, likewise

                    ReferenceAttempt = OwnBest();
                    break;
            }
        }

        /// The personal best's run: the best one saved on this PC, or the runner's own on the website
        /// when that is faster (null until its file is here; the slower local line is not the PB's).
        public Attempt OwnBest()
        {
            Attempt local = RunCompare.Best(Attempts), site;
            return _l.SiteBestIsFaster(local, out site) ? site : local;
        }

        private Attempt NearestToAverage()
        {
            float avg = RunCompare.AverageDuration(Attempts);
            if (avg <= 0f) return null;

            Attempt best = null;
            float bestGap = float.MaxValue;

            for (int i = 0; i < Attempts.Count; i++)
            {
                if (!Attempts[i].Completed) continue;
                float gap = Mathf.Abs(Attempts[i].Duration - avg);
                if (gap >= bestGap) continue;
                bestGap = gap;
                best = Attempts[i];
            }
            return best;
        }

        /// "23 attempts (9 finished)", or "9 attempts" when every one finished.
        /// The attempts line's value: started runs, the finished ones in
        /// brackets when they differ ("4 (2 finished)"; its label says ATTEMPTS).
        public string AttemptsValue()
        {
            int started = Mathf.Max(Started, Attempts.Count);
            return started + (started > Attempts.Count ? " (" + Attempts.Count + " finished)" : "");
        }

        public static string Format(float seconds)
        {
            int m = (int)(seconds / 60f);
            float s = seconds - m * 60f;
            return m.ToString("00") + ":" + s.ToString("00.000");
        }

        // --- the HUD's Run / Delta / LRT / Next / Last values ------------------------

        public override void ContributeHud(HudBuilder hud)
        {
            if (!Timing) return;

            // No timed segment: nothing (author, 2026-12-13, T-0739: no HUD
            // line explains an absence).
            if (Segment == null) return;

            // One number, one value, nothing appended (author, 2026-10-14,
            // T-0336): the clock is the Run timer - here only when it is not
            // in the splits panel - and the delta its own value.
            bool running = Run.Recorder.State == RunRecorder.RunState.Running;
            if (!TimerInPanel) hud.Pair("Run", HudClock(running));
            // The live delta placed freely (T-0745): as in the split's cell,
            // from the run's start - HasDelta holds only while it has a number.
            // Off the path (or before its first match) a dash, so a runner in
            // a cave sees it is on, not broken (T-0758); no recorded
            // comparison: nothing, as before.
            // Placed on its own it is drawn in the timer's ahead / behind
            // colour (T-0757, mock T-0712-hud PLACED VALUES).
            // A level 0.0 is neither (forest-ux I-0130): white. The colour
            // follows the shown one-decimal value (LiveDelta.Shown is already
            // Round1; rounded again so it never depends on that).
            if (running && HasDelta && hud.Shows(DeltaLabel))
            {
                float shown = LiveDelta.Round1(_delta);
                hud.Pair(DeltaLabel, HudDelta(), SplitStyles.Palette[(int)(shown < 0f ? SplitColour.AheadGaining : shown > 0f ? SplitColour.BehindLosing : SplitColour.None)]);
            }
            else if (LiveDelta.ShowsNoValue(running, ReferenceKind, ReferenceAttempt != null, LiveDeltaNow) && hud.Shows(DeltaLabel))
                hud.Pair(DeltaLabel, LiveDelta.NoValue);
            // Next waits for the first split (mock T-0712-hud, RUN START:
            // before it there is nothing to show, so nothing is drawn).
            if (running && Run.Splits.Count > 0)
            {
                // The comparison's time at the next split, as the mock (T-0757);
                // no time there: hidden until there is one (author, 2026-12-14,
                // I-0128: no n/total, no dash).
                float nextAt = PlacedRow.NextCompare(Times, ComparisonSplits());
                if (!float.IsNaN(nextAt)) hud.Pair("Next", HudNextTime(nextAt));
            }
            // Built only when shown (off by default): a string a refresh.
            if (running) { if (hud.Shows(LrtLabel)) hud.Pair(LrtLabel, ClockText.Clock(Run.Recorder.Lrt)); }
            else if (Attempts.Count > 0 && hud.Shows(LrtLabel)) hud.Pair(LrtLabel, HudLastLrt());
            // The previous time stays in view while the next one runs
            // (runners: the HUD showed only the current one).
            if (Attempts.Count > 0) hud.Pair("Last", HudLast());
            if ((Attempts.Count > 0 || Started > 0) && hud.Shows(AttemptsLabel)) hud.Pair(AttemptsLabel, HudAttempts());
        }

        // The attempts count (T-0779), kept until a count moves.
        private const string AttemptsLabel = "Attempts";
        private string _hudAttempts;
        private int _hudAttemptsStarted = -1, _hudAttemptsDone = -1;

        private string HudAttempts()
        {
            int started = Mathf.Max(Started, Attempts.Count);
            if (_hudAttempts == null || started != _hudAttemptsStarted || Attempts.Count != _hudAttemptsDone)
            {
                _hudAttemptsStarted = started;
                _hudAttemptsDone = Attempts.Count;
                _hudAttempts = TimerLayout.AttemptsText(started, Attempts.Count);
            }
            return _hudAttempts;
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
            _hudClock = new string(_timerChars, 0, TimerText.Write(_timerChars, t, TimeDecimals.Value));
            return _hudClock;
        }

        // The last attempt's, kept until another attempt is the last.
        private string HudLastLrt()
        {
            Attempt a = Attempts[Attempts.Count - 1];
            if (_hudLrtLast == null || !ReferenceEquals(a, _hudLrtLastFor))
            {
                _hudLrtLastFor = a;
                _hudLrtLast = ClockText.Clock(LoadClock.LrtOf(a));
            }
            return _hudLrtLast;
        }

        // The HUD's texts that only change with the run's state, kept until
        // they do (the HUD refreshes ten times a second).
        private string _hudLast;
        private float _hudLastFor = float.NaN;

        // Made when the shown value moves (4 times a second at most).
        private string _hudDelta;
        private float _hudDeltaFor = float.NaN;

        private string HudDelta()
        {
            if (_hudDelta == null || _delta != _hudDeltaFor) { _hudDeltaFor = _delta; _hudDelta = SplitTable.Delta(_delta, 1); }
            return _hudDelta;
        }

        private readonly char[] _nextChars = new char[TimerText.MaxLength];
        private string _hudNextTime;
        private float _hudNextTimeFor = float.NaN;
        private int _hudNextTimeDec = -1;

        /// The next split's comparison time, in the splits' decimals; a string only when it moves.
        private string HudNextTime(float t)
        {
            int dec = TimeDecimals.Value;
            if (_hudNextTime == null || t != _hudNextTimeFor || dec != _hudNextTimeDec)
            {
                _hudNextTimeFor = t;
                _hudNextTimeDec = dec;
                _hudNextTime = new string(_nextChars, 0, TimerText.Write(_nextChars, t, dec));
            }
            return _hudNextTime;
        }

        private string HudLast()
        {
            float d = Attempts[Attempts.Count - 1].Duration;
            if (_hudLast == null || d != _hudLastFor) { _hudLastFor = d; _hudLast = Format(d); }
            return _hudLast;
        }
    }
}
