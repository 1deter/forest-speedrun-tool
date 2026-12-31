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
    public sealed partial class PracticeRunModule : OverlayModule, IRunTimerListener
    {
        public override ModuleKind Kind { get { return ModuleKind.Practice; } }


        public override string Id { get { return "practicerun"; } }
        public override string DisplayName { get { return "Practice runs"; } }
        // No tab of its own since T-0762 stage 3: what the old Runs tab held lives in the Practice
        // tab (Compare to, Auto-restart and the checkpoint states in EDIT, attempts in TIMES, the
        // run's state on its status line), on Views' pages (run lines, replay) and, in the Dev
        // build, on the Developer tab (the speed graph and the recordings).
        // It only marks the practice file loaded (RunsTabOwner); the practice file has no Runs tab (T-0762).

        private bool TimingOn { get { return Host.FeatureShown(ForestOverlay.Data.Feature.Timing); } }
        private bool ViewsOn { get { return Host.FeatureShown(ForestOverlay.Data.Feature.Views); } }

        /// The Practice tab is the one tab this module's text is built for.
        private new bool TabShowing { get { return _practice != null && _practice.TabIsShowing; } }

        /// Off until asked for: otherwise every teleport arms a run whether
        /// or not one was wanted.
        /// Practice mode is the practice file being loaded (T-0574): always on here, no switch.
        public bool Enabled { get { return true; } }

        // The timer of record (RunTimerModule, Core, registered before this
        // module): the clock, the attempts, the splits panel. This module is
        // its listener - everything practice does around a run.
        private RunTimerModule _timer;
        private PracticeModule _practice;

        // Auto-restart (runner maks, author 2026-09-23: one global setting,
        // off until ticked; it acts for load-mode start states too). The
        // time shows as a notice and the spot restarts this long after the
        // end fired - "a 0.4 s text of your time and then you're ready to go
        // again".
        private const float AutoRestartDelay = 0.4f;
        private ConfigEntry<bool> _autoRestart;
        // Kept across launches (runner maks, twice: practice mode and run
        // lines came back off; v0.24.191).
        private ConfigEntry<bool> _showLinesCfg, _ownLineLiveCfg, _keepDoneCfg;
        private ConfigEntry<string> _compareCfg;
        private float _autoRestartAt;

        // A line for the tab saying the game-event hooks are alive and
        // what fired last.
        private int _eventLineBuiltFor = -1;
        private string _eventLine = "";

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
        private static readonly System.Func<Vector3, float> LineGround = TerrainGround.At;   // one delegate for every line (T-1149)
        private int _ghostHint;

        // ------------------------------------------------------------------
        private static bool HandsSettlingNow() { return SavestateBridge.HandsSettling || LoadStep.HandsPending; }

        private bool BagReturningNow()
        {
            if (_savestates == null) _savestates = Host.Find<SavestateModule>();
            return _savestates != null && _savestates.PuttingHandsBack;
        }

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            // Views' RUN LINES and REPLAY pages (T-0763; moved from this module's Runs tab), declared (T-0956)
            DeclareViews(ctx.Settings);
            DeclareEditRows(ctx.Settings);   // the Practice EDIT frame's rows that are this module's (T-0957)

            // the command line's compare, before the timer's own four (T-2192)
            ctx.Commands.Add(this, 130, ForestOverlay.Data.Feature.Timing, new CommandDef
            {
                Name = "compare", Does = "Compare your run to", Keywords = "comparison against splits delta runner", Examples = new[] { "compare best segments" },
                Args = delegate { return new List<CommandArg> { CommandArg.Of("run", CompareNames) }; },
                Run = CompareNamed,
            });

            _timer = Host.Find<RunTimerModule>();
            // an item coming back to the hands after a restore is no item-change split (T-1340)
            if (_timer != null) _timer.HandsSettling = HandsSettlingNow;
            // nor is the watcher's own bag, back a moment after the replay's end armed the spot (T-1349)
            if (_timer != null) _timer.BagReturning = BagReturningNow;
            if (_timer == null) throw new System.InvalidOperationException("no RunTimerModule (registered before this module)");
            _timer.SetListener(this);
            _results = Host.Find<RunResultsModule>();
            _timer.FallbackSpot = delegate { return _practice != null ? _practice.CurrentSegment : null; };

            _practice = Host.Find<PracticeModule>();
            if (_practice != null)
            {
                _practice.OnPlacedAtSpot += OnPlacedAtSpot;
                _practice.OnRestartStarting += _timer.Restarting;
                _practice.OnRestartStarting += OnRestartDuringReplay;
                _practice.GoBlocked = delegate { return (WatchLoading && !_wallsWait) || GivingBack; };   // a Full load's hold is not Busy (I-0615); the walls wait takes a Go (T-1357)
                _practice.BackFirst = BackFirst;
                _practice.StartFailed = StartFailed;
                SavestateModule states = Host.Find<SavestateModule>();
                if (states != null) states.StartUnwanted = StartUnwanted;
                SaveHold.Blocked = NoSaveNow;
                SaveHold.Refused = delegate(string why) { Ctx.Notice.Show(NoticeKind.NotDone, "GAME NOT SAVED", why); };
                ReplayEnemies.Restoring = OnRestoreDuringReplay;
                _practice.OnLeavingSpot += OnLeavingSpot;
                _practice.OnSpotDeleted += _timer.SpotDeleted;
            }
            else ctx.Log.LogWarning("PracticeRunModule: no PracticeModule found.");

            _lineHost = new GameObject("ForestOverlay_RunLines");
            _lineHost.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(_lineHost);
            _lines = _lineHost.AddComponent<RunLineBehaviour>();
            _lines.LineDrop = GhostBody.LineDrop;   // at the feet, not by the camera (author, 2026-12-22)
            // ... and over the terrain where the feet sank into it (beach sand, T-1149)
            _referenceLine.Ground = _currentLine.Ground = _failedLine.Ground = _doneLine.Ground = LineGround;

            // Finished runs to the website (Modules/RunUploadModule).
            _upload = Host.Find<RunUploadModule>();
            if (_upload != null) _upload.SpotGone += SiteSpotGone;
            _runsTab = Host.Find<RunsTabModule>();
            ctx.RunsTabOwner = this;   // marks the practice file loaded (no Runs tab there since T-0762: RunsTabModule has none either)
#if DEV
            _tas = Host.Find<TasModule>();
#endif

            _autoRestart = ctx.Config.Bind("Runs", "AutoRestartAtEnd", false,
                "Restart the spot (as F7 does, start state included) as soon as a timed run finishes. " +
                "The time shows on screen for a moment.");

            _showLinesCfg = ctx.Config.Bind("Runs", "RunLines", true, "Draw the run lines (this run's and the comparison's).");
            _compareCfg = ctx.Config.Bind("Runs", "CompareTo", "Best",
                "The comparison picked in the Runs tab: Best, Last, Average or BestSegments.");
            _timer.Status = IdleStatus;
            _showLines = _showLinesCfg.Value;
            try
            {
                Reference saved = (Reference)System.Enum.Parse(typeof(Reference), _compareCfg.Value, true);
                if (saved == Reference.Best || saved == Reference.Last || saved == Reference.Average || saved == Reference.BestSegments)
                    _timer.ReferenceKind = saved;
            }
            catch (System.Exception) { }

            InitLineOptions(ctx);
            InitCheckpoints(ctx);
            InitReplay(ctx);
            InitCamera(ctx);
            InitRecorder(ctx);
        }

        private RunUploadModule _upload;
        private RunsTabModule _runsTab;
        private RunResultsModule _results;   // Core: the results panel

#if DEV
        private TasModule _tas;   // TAS: Dev build only (author, 2026-12-04)
#endif

        // What the other practice modules ask of the timer (they find this
        // module, as they always did).
        public int FinishedRuns { get { return _timer.FinishedRuns; } }
        public float LastFinishSeconds { get { return _timer.LastFinishSeconds; } }
        public bool TimedRunArmed { get { return _timer.TimedRunArmed; } }
        public RunRecorder.RunState StateFor(Segment s) { return _timer.StateFor(s); }

        // A run a TAS replay plays: never the runner's attempt.
#if DEV
        private bool TasRun { get { return _tas != null && _tas.Replaying; } }
#else
        private bool TasRun { get { return false; } }
#endif

        private float[] ReadState()
        {
            return Ctx.PlayerState.Read();
        }

        /// A replay goes with the last feature it can be started from (Timing, Online; T-1251: it needs no
        /// Views); a recording with Views, whose key and HUD line it has (T-0786).
        public override void FeatureTurnedOff(ForestOverlay.Data.Feature f)
        {
            // the comparison run is the timer's: it goes with Timing whatever else is on
            if (!Host.FeaturesShown(FeatureSet.Replays) || (f == ForestOverlay.Data.Feature.Timing && _replayOfComparison))
            {
                if (_camOn) EndReplayCamera(FeatureSet.Name(f) + " turned off");
                else CancelWatch(FeatureSet.Name(f) + " turned off");
            }
            if (f == ForestOverlay.Data.Feature.Views && Recording) FinishTake("Views turned off");
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            // No Runs tab key: the practice file has no Runs tab since T-0762 stage 3.
            // Held past the threshold counted from the checkpoint's time (T-0516, author 2026-12-12).
            // Each key is gone with its feature off (T-0786): the comparison run's are Timing's, recordings
            // Views'; a replay's own keys and flying are there wherever WATCH is, Timing or Online (T-1251).
            map.Registering = ForestOverlay.Data.Feature.Timing;
            map.AddHeld("run.restartCheckpoint", KeyCode.None, "Restart from checkpoint (the last one used, else the latest)", RestartFromCheckpointKey, CheckpointKeyAttemptMs, false);
            map.Add("run.resultsWatch", KeyCode.F9, "Finish screen: watch the run", WatchFinishedRun);
            map.Add("run.replayCamera", KeyCode.None, "Replay camera", ToggleReplayCamera);
            map.ForLine("run.resultsWatch", delegate { return _camOn || WatchLoading ? "a replay is on" : _results == null || _results.RunToWatch == null ? "no finished run on screen" : null; }, null);
            map.Registering = ForestOverlay.Data.Feature.Views;
            map.Add("rec.toggle", KeyCode.None, "Recordings: record / done (no spot needed)", ToggleRecording);
            map.Registering = ForestOverlay.Data.Feature.Timing;
            map.RegisteringAlso = ForestOverlay.Data.Feature.Online;
            _replayKeys.Register(map);   // REPLAY and FLY on Settings > KEYS (T-0776)
            _replayFly.Register(map);
            map.Registering = map.RegisteringAlso = ForestOverlay.Data.Feature.None;
        }

        public override void Failed()
        {
            WatchCost.End();   // no Tick of this module ends it any more
            // The replay goes first and whole: the camera, the live enemies and the runner's body are
            // held by parts that run on without this module (T-1360).
            if (_wallsWait)   // not on yet: the triggers would stay off for good
            {
                _wallsWait = _watchPending = _worldFollows = false;
                Ctx.Notice.Clear(WallsLine);
                PutBack("runner", PutRunnerBack);
            }
            try { EndForFailure(); }
            catch (System.Exception e)
            {
                Ctx.Log.LogWarning("Replay camera: ending it failed: " + e.GetType().Name + ": " + e.Message);
                _replayCam.End();
                PlayerBodyHide.Show();
                ReplayEnemies.Back();
            }
            // Both go on after a replay, and nothing would end them now.
            if (_ear != null) _ear.Return();
            if (_farCells != null) _farCells.Drop();
            if (_farViews != null) PutBack("far views", _farViews.Leave);
            _farUntil = 0f;
            _farHeld = false;
            if (_bodyHeld) _bodyHeld = false;
            Ctx.Bridge.ReleaseBody();   // nothing when it is not held
            ReleaseWorld();
            PutBack("run's sounds", HushRun);
            WorldPace.Release();
            EndReplayProps();   // a sound that runs on would play for good
            _hudNext.Clear();
            if (_arms != null && _arms.Fx != null) _arms.Fx.Quiet();
        }

        public override void Shutdown()
        {
            WatchCost.End();
            if (_camOn) EndReplayCamera("shutdown", ReplayEnd.Stay);
            WorldPace.LetGo();
            _farViews.Uninstall();
            _farCells.Uninstall();
            _ear.Uninstall();
            _stand.Uninstall();
            WakeNotes.Uninstall();
            NavGather.Uninstall();
            _bushes.Remove();
            DestroyArms();
            ShutdownRecorder();
            if (_lineHost != null) Object.Destroy(_lineHost);
            ShutdownReplay();
            ReleaseWorld();
        }

        // ------------------------------------------------------------------
        /// Called when the player is placed at the current entry: who times
        /// it is decided here (practice mode, or a run spot's run start in run mode); the
        /// timer arms it.
        private void OnPlacedAtSpot()
        {
            if (_practice == null) return;
            // A Go or a restart during a replay (T-0975): a move that loaded nothing, so the watcher's
            // own bag comes back (T-1357), also for a Go to a spot with a start state (a Go only
            // teleports). A restart that restores left the replay before its restore already.
            HeldBagAtPlacement();   // after a restart whose start failed to restore (I-0614)
            LeaveReplayToTheRunner("moved to a spot", true);
            string cause = _practice.PlaceCause.Take();   // read once, whatever happens below
            // A run spot's run start is timed whatever practice mode says (run mode).
            ArmSource source = RunTiming.Source(Enabled, _practice.PlacingRunStart);
            if (source == ArmSource.None) return;

            if (!_timer.PlaceAtSpot(_practice.CurrentSegment, source, cause)) return;
            // A restart holds when the clock starts on the first input
            // (T-0570); a Go (a plain teleport) never does.
            if (!RestartHold.IsRestartCause(cause)) return;
            BeginRestartHold("start", false);
            if (_restartHold.Holding && RestartHold.ClosesCard(cause)) _timer.CloseResults();
        }

        /// Go to (T-0451): the timer as after a Go to a plain spot - a running attempt kept as
        /// unfinished, nothing armed (a clock waiting for the first input would start far from
        /// its spot) - and no replay flies the view.
        private void OnLeavingSpot()
        {
            LeaveReplayToTheRunner("Go to", true);   // stays where the tool takes them: no put back (T-0975), their own bag (T-1357)
            _timer.PlaceAtSpot(null, ArmSource.None, "Go to");
            _timer.Status = IdleStatus;
        }

        private Vector3 PlayerPosition()
        {
            return Ctx.Player.Found ? Ctx.Player.Transform.position : Vector3.zero;
        }

        // ------------------------------------------------------------------
        // The timer's own Tick ran first (it is registered before this module):
        // the triggers, the clock, the delta. This is what practice does in
        // the same frame.
        public override void Tick()
        {
            WatchCost.Tick();
            WorldPace.Tick();
            if (!_camOn && !_watchPending) WatchCost.End();   // refused or cancelled
            BuildEventLine();
            FlushLineOptions();
            TickOnlineSwitch();
            RefreshTabText();
            RefreshLss();
            RefreshCheckpointText();

            if (_autoRestartAt > 0f && Time.unscaledTime >= _autoRestartAt)
            {
                _autoRestartAt = 0f;
                int checkpoint = _autoRestartCheckpoint;
                _autoRestartCheckpoint = -1;
                // Only if nothing changed meanwhile: still on, still this
                // segment, no new run started by hand.
                if (Enabled && _timer.Segment != null && _practice != null &&
                    ReferenceEquals(_practice.CurrentSegment, _timer.Segment) &&
                    _timer.Run.Recorder.State != RunRecorder.RunState.Running)
                {
                    Ctx.Log.LogInfo("Run '" + _timer.Segment.Id + "': auto-restart" + (checkpoint >= 0 ? " from checkpoint " + (checkpoint + 1) : "") + ".");
                    if (checkpoint >= 0) RestartFromCheckpoint(checkpoint);
                    else _practice.ReturnToSpot("auto-restart");
                }
            }

            TickRestartHold();
            TickFarViews();
            TickReplayRecording();
            TickTake();

            TickWatchPending();   // the WATCH click until the camera is on: Esc cancels (T-1143)

            // The replay camera plays the comparison back: no triggers are
            // read meanwhile (the player is held; no run arms or starts).
            if (_camOn)
            {
                TickCameraOnce();
                if (_camOn) return;
            }

            WarmFigure();

            if (!_timer.Timing) { ClearLines(); return; }

            // No segment = a plain spot: the last segment's lines went with
            // it (runner report, v0.22.6: they stayed until practice mode was
            // toggled).
            if (_timer.Segment == null) ClearLines();
            if (!Ctx.Player.Found || _timer.Segment == null) { HideGhostFigure(); return; }

            UpdateLines();
            UpdateReplay();
            UpdateRunPreview();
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

        /// A running attempt about to be dropped: its line stays as the
        /// failed one (Runs -> Run lines -> Keep the last unfinished run's line).
        private void KeepFailed()
        {
            if (_timer.Run.Recorder.State != RunRecorder.RunState.Running || _timer.Run.Recorder.Current == null) return;
            if (_timer.Run.Recorder.Current.Samples.Count < 2) return;
            _failedLine.Clear();
            _failedLine.Sync(_timer.Run.Recorder.Current.Samples);
            KeepFailedSamples();
        }

        // --- the bridge's practice setup (T-0500) ------------------------------

        /// Before the bridge changes a spot's triggers: its running attempt
        /// is aborted (recorded as unfinished, as the Abort button does), so
        /// nothing in flight meets a changed route. Re-arming follows by the
        /// segment's revision. True when an attempt was running.
        public bool BridgeAbortRunning(Segment s)
        {
            if (s == null || _timer.Segment == null || !ReferenceEquals(_timer.Segment, s)) return false;
            if (_timer.Run.Recorder.State != RunRecorder.RunState.Running) return false;
            AbortRun();
            return true;
        }

        /// The spot's records, read from its saved runs (own runs on its
        /// current route, as arming loads them), as text lines.
        public List<string> BridgeGolds(Segment s)
        {
            if (!s.IsTimed) return BridgeSetup.GoldsText(s, null, 0, 0);
            string route = s.RouteFingerprint();
            List<Attempt> mine = new List<Attempt>();
            List<Attempt> all = _timer.Store.LoadAll(s.Id, true);
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Route.Length > 0 && all[i].Route != route) continue;
                if (_timer.IsOwnRunner(all[i].RunnerId)) mine.Add(all[i]);
            }
            SplitStats st = SplitStats.Build(mine, s.Checkpoints.Count);
            List<PracticeSegment> segs = _timer.Store.LoadPracticeSegments(s.Id);
            if (segs.Count > 0) PracticeGolds.Apply(st, segs, route);
            PracticeGolds.ApplyUnfinished(st, _timer.Store.LoadUnfinished(s.Id), route);
            int started = Mathf.Max(_timer.Store.Started(s.Id), mine.Count);
            return BridgeSetup.GoldsText(s, st, started, mine.Count);
        }

        /// The spot's unfinished runs on its current route added to `into` (TIMES' ALL list, T-1345).
        public void OwnUnfinished(Segment s, List<Attempt> into)
        {
            if (s == null || !s.IsTimed) return;
            OwnRuns.AddUnfinished(_timer.Store.LoadUnfinished(s.Id), s.RouteFingerprint(), into);
        }

        /// The spot's own saved runs on its current route, oldest file first (what arming loads);
        /// `into` is cleared first. The Practice tab's TIMES frame and its best times read it.
        public void OwnAttempts(Segment s, List<Attempt> into)
        {
            into.Clear();
            if (s == null || !s.IsTimed) return;
            string route = s.RouteFingerprint();
            System.Predicate<string> own = _timer.IsOwnRunner;
            List<Attempt> all = _timer.Store.LoadAll(s.Id, true);
            for (int i = 0; i < all.Count; i++)
                if (OwnRuns.Shown(all[i], route, own)) into.Add(all[i]);
        }

        /// CLEAR TIMES (asked first by the Practice tab): the spot's own runs on its current route
        /// (what TIMES shows) deleted, and with them its golds' files, the checkpoint segments and
        /// the unfinished runs (T-0840); imported runs, other routes and the started count stay.
        /// The loaded times and golds go with them when it is the armed spot. Returns the attempt
        /// files removed; -1 when one could not be (a failed attempt delete leaves the golds too).
        public int ClearSavedTimes(Segment s)
        {
            if (s == null) return 0;
            string route = s.RouteFingerprint();
            System.Predicate<string> own = _timer.IsOwnRunner;
            int n = _timer.Store.DeleteWhere(s.Id, delegate(Attempt a) { return OwnRuns.Shown(a, route, own); });
            // not armed now but still loaded (a plain spot or the title screen since): read again when it is armed
            if (_timer.Segment == null || _timer.Segment.Id != s.Id) _timer.SavedTimesGone(s.Id);
            if (n < 0) return n;   // the times stay, so the golds stay with them
            // the golds go with the times: the checkpoint segments and the unfinished runs (author, 2026-12-17, T-0840)
            int g = _timer.Store.ClearGolds(s.Id);
            _timer.Store.ClearPins(s.Id);
            if (_timer.Segment != null && _timer.Segment.Id == s.Id)
            {
                // the armed spot's copies in memory too, or the rebuilt stats would merge them back in
                LoadPracticeSegments(s.Id);
                _timer.ReloadUnfinished(s.Id);
                ClearTimes();
                _timer.Status = "times cleared";
            }
            return g < 0 ? -1 : n;
        }

        /// The spot's pinned attempts' file names (T-0897), and the pin on one run file.
        public System.Collections.Generic.HashSet<string> PinsOf(Segment s) { return _timer.Store.LoadPins(s.Id); }
        public bool SetPinned(Segment s, Attempt a, bool pinned)
        {
            return _timer.Store.SetPinned(s.Id, System.IO.Path.GetFileName(_timer.Store.FileFor(a)), pinned);
        }
        public string FileNameOf(Attempt a) { return System.IO.Path.GetFileName(_timer.Store.FileFor(a)); }

        /// The spot's saved runs folder removed; the files that went, -1 on a failure.
        public int BridgeDeleteSaved(string id) { return _timer.Store.DeleteFolder(id); }

        // ------------------------------------------------------------------
        // While running the Practice module draws the run's zones per its
        // Zones setting - by default only the NEXT objective: every zone at
        // once is a field of overlapping spheres with no indication of
        // where to actually go.
        private void UpdateRunPreview()
        {
            if (_practice == null) return;

            if (_timer.Run.Recorder.State != RunRecorder.RunState.Running || _timer.Segment == null)
            {
                ClearRunPreview();
                return;
            }

            _practice.SetRunPreview(_timer.Segment, _timer.Run.Sequence.Next);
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
            // ghost is always shown, the lines only with LINES on (the author, 2026-12-23).
            bool running = _timer.Run.Recorder.State == RunRecorder.RunState.Running;
            bool ghostOn = _camOn || (_ghostCfg.Value && running);
            if (running && _doneLine.Count > 0) _doneLine.Clear();   // before the Show return: a run started with lines hidden
            // A recording being watched (T-0344) is drawn wherever it was made,
            // practice mode or not: its line is the one the camera follows.
            // Views off (T-0786): no run lines or ghost in the world, but a replay is whole (T-1251).
            _lines.Show = (ViewsOn || _camOn) && (_watchTake || ((_showLines || ghostOn) && Enabled &&
                          (_practice == null || ReferenceEquals(_practice.SelectedSegment, _timer.Segment))));
            if (!_lines.Show) { HideGhostFigure(); return; }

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
            _lines.ReferenceCount = _showLines ? _referenceLine.Count : 0;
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
                // The replay camera shows the whole line.
                float from = running ? _timer.Run.Recorder.Elapsed : 0f;
                int s, e;
                _referenceLine.Window(from, from + LineAhead, out s, out e);
                _lines.ReferenceStart = s;
                _lines.ReferenceCount = e;
            }

            // Your own line is hidden while a run is going unless the setting is on (T-0393);
            // once the run ends its line stays until the next start, if kept (T-0410).
            Attempt current = ForestOverlay.Data.RunLineRules.ShowOwn(_showLines, _ownLineLiveCfg.Value, _camOn, running) ? _timer.Run.Recorder.Current : null;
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
            // The segment's checkpoint marks belong to the comparison run, not to a recording, and sit on its line.
            if (_watchTake || !_showLines) ClearLineMarks();
            else UpdateLineMarks();
            UpdateExtraLines(!_watchTake && _showLines);

            _lines.HasGhost = false;
            _figureShown = false;
            if (lineRef != null && _camOn) SetGhost(_clock.T, Vector3.zero, true);
            else if (_timer.ReferenceAttempt != null && ghostOn)
            {
                Vector3 ghost;
                if (RunCompare.PositionAt(_timer.ReferenceAttempt.Samples, _timer.ReferenceAttempt.Duration, _timer.Run.Recorder.Elapsed,
                                          ref _ghostHint, out ghost))
                    SetGhost(_timer.Run.Recorder.Elapsed, ghost, false);
            }
            if (!_figureShown) HideGhostFigure();
        }

        private void ClearLines()
        {
            if (_lines == null) return;

            _lines.Show = false;
            _lines.ReferenceCount = 0;
            _lines.CurrentCount = 0;
            _lines.FailedCount = 0;
            _lines.HasGhost = false;
            HideGhostFigure();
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
            if (!ViewsOn) return;
            if (_take.State == RunRecorder.RunState.Running) hud.Pair("Recording", TakeClock());
        }

        // The Compare to list's choices: the four kinds, then the runners (their items, reused).
        private readonly Dropdown _cmpDd = new Dropdown();
        private DropdownItem[] _cmpItems = new DropdownItem[0];
        private DropdownItem[] _cmpItemsFor;
        private static readonly DropdownItem[] KindItems =
            { DropdownItem.Option("Best"), DropdownItem.Option("Last"), DropdownItem.Option("Average"), DropdownItem.Option("Best segments") };
        private static readonly GUIContent CompareText = new GUIContent("Compare to");

        // A Compare to choice: a kind (0..3) or a runner (4 on); once per pick.
        private void PickCompare(int picked)
        {
            if (picked >= 4 && picked - 4 < _others.Count)
            {
                Ctx.Log.LogInfo("Site board: runner picked - " + _others[picked - 4].Name + ".");
                PickRunner(picked - 4);
            }
            else if (picked < 4 && (Reference)picked != _timer.ReferenceKind)
            {
                _timer.ReferenceKind = (Reference)picked;
                _compareCfg.Value = _timer.ReferenceKind.ToString();   // one write per pick
                _timer.SelectReference();
                _timer.MarkSplitsDirty();
            }
        }

        private void BuildCompareItems()
        {
            _cmpItemsFor = _runnerItems;
            _cmpItems = new DropdownItem[KindItems.Length + _runnerItems.Length];
            System.Array.Copy(KindItems, _cmpItems, KindItems.Length);
            System.Array.Copy(_runnerItems, 0, _cmpItems, KindItems.Length, _runnerItems.Length);
        }

        // The Compare to list by name, the one picked marked as `set` marks its value.
        private List<CommandValue> CompareNames()
        {
            if (!ReferenceEquals(_cmpItemsFor, _runnerItems)) BuildCompareItems();
            List<CommandValue> l = new List<CommandValue>();
            for (int i = 0; i < _cmpItems.Length; i++) l.Add(new CommandValue(_cmpItems[i].Text, i == ComparePicked ? "NOW" : ""));
            return l;
        }

        private CommandOutcome CompareNamed(IList<string> a)
        {
            for (int i = 0; i < _cmpItems.Length; i++)
            {
                if (_cmpItems[i].Text != a[0]) continue;
                PickCompare(i);
                return CommandOutcome.Done("COMPARE TO", NoticeRules.Grey(_timer.ComparisonName()));
            }
            return CommandOutcome.Not("COMPARISON NOT CHANGED", "that runner is gone");
        }

        // The picked row of Compare to's list; -1 for one that is not in it.
        private int ComparePicked
        {
            get
            {
                Reference kind = _timer.ReferenceKind;
                return kind == Reference.Runner ? (_runnerPick >= 0 && _runnerPick < _runnerItems.Length ? 4 + _runnerPick : -1) : (int)kind < 4 ? (int)kind : -1;
            }
        }

        // RUN LINES' band tick: a click, not per frame.
        private void ToggleRunLines()
        {
            _showLines = !_showLines;
            _showLinesCfg.Value = _showLines;
            Ctx.Log.LogInfo("Run lines: drawn " + (_showLines ? "on" : "off") + ".");
        }
        private static readonly GUIContent TipLines = new GUIContent("Draw the path of this run (yellow) and the comparison (blue) in the world.");

        // The Practice tab's status line text (the run's state and the last action's answer), rebuilt
        // from Tick a few times a second - never in the draw, which runs several times a frame.
        private const float TabTextInterval = 0.25f;
        private float _nextTabText;
        private bool _runsTabWasShowing;
        // The status before any action: not shown (T-0583; Data/RunsTabLines).
        private const string IdleStatus = RunsTabLines.IdleStatus;
        private bool _showStatus;
        private readonly GUIContent _statusText = new GUIContent("");
        private readonly GUIContent _diagnoseText = new GUIContent("");
        private readonly GUIContent _eventText = new GUIContent("");

        /// The armed spot (the one a Restart armed): the Practice tab shows the run's state only under it.
        public Segment ArmedSegment { get { return _timer != null ? _timer.Segment : null; } }

        /// Why the run is where it is ("armed - start is ...", "running - next is checkpoint 2/5"):
        /// empty while idle, so the status line stays quiet.
        public GUIContent RunState { get { return _diagnoseText; } }

        /// The last action's answer (a finish, an abort), empty when there is none worth showing.
        public GUIContent RunAnswer { get { return _showStatus ? _statusText : NoAnswer; } }
        private static readonly GUIContent NoAnswer = new GUIContent("");

        private void RefreshTabText()
        {
            // Built only while the Practice tab shows (the upload line listed a folder twice a
            // second), and at once when it opens.
            bool showing = TabShowing;
            if (showing && !_runsTabWasShowing) RunsTabOpened();
            _runsTabWasShowing = showing;
            if (_runsTab != null) _runsTab.TabShown(showing);   // the run mode and upload sections' text
            // At once: it answers a click.
            if (!ReferenceEquals(_statusText.text, _timer.Status)) _statusText.text = _timer.Status;
            _showStatus = RunsTabLines.ShowStatus(_timer.Status, _timer.Segment != null);
            if (!showing) { _nextTabText = 0f; return; }
            if (Time.unscaledTime < _nextTabText) return;
            _nextTabText = Time.unscaledTime + TabTextInterval;

            RunRecorder.RunState rs = _timer.Run.Recorder.State;
            string d = _timer.Segment != null && (rs == RunRecorder.RunState.Armed || rs == RunRecorder.RunState.Running) ? Diagnose() : "";
            if (!string.Equals(_diagnoseText.text, d)) _diagnoseText.text = d;
            _eventText.text = _eventLine;
            RefreshReplayText();
        }

#if DEV
        /// The Dev build's Developer tab: the game-events line, the speed graph and the recordings
        /// (kept out of the 1.0 UI, T-0782; they lived on the Runs tab). `viewTop` / `viewH` are
        /// the tab's scroll window, so the recordings list draws only the rows in view.
        public float DrawDevSections(float y, float w, float viewTop, float viewH)
        {
            _devViewTop = viewTop;
            _tabViewH = viewH;
            y += UiText.Draw(0, y, w, _eventText);
            if (UiKit.Section(0f, ref y, w, "runs.graph", TextGraph, null, TipGraph, false))
                y = DrawGraphSection(y, w);
            if (UiKit.Section(0f, ref y, w, "runs.recordings", TextRecordings, RecorderSummary, TipRecordings, false))
                y = DrawRecorderSection(y, w);
            return y;
        }
#endif

        /// Says WHY a run is not progressing. A silent "nothing
        /// happens" is the hardest thing to report and the hardest to
        /// debug, so the state is on screen.
        private string Diagnose()
        {
            if (!_timer.Timing) return "practice mode is off";
            if (!Ctx.Player.Found) return "player not found";
            if (_timer.Segment == null) return "no timed segment - Go to one in the Practice tab";

            if (_timer.Run.Recorder.State == RunRecorder.RunState.Armed)
            {
                if (_timer.Segment.Start.Kind == TriggerKind.Event)
                    return "armed - waiting for game event '" + _timer.Segment.Start.EventName + "'";

                bool inside = _timer.Segment.Start.Kind == TriggerKind.Zone
                    ? TriggerEvaluator.StandsIn(_timer.Segment.Start, Ctx.Player.Body)
                    : TriggerEvaluator.IsSatisfied(_timer.Segment.Start, Ctx.Player.Body, _timer.Live, null, _timer.Run.Baseline);

                return "armed - start is " + _timer.Segment.Start.Describe() +
                       (inside ? ", you are INSIDE it (leave to start)"
                               : ", you are outside it (enter to start)");
            }

            if (_timer.Run.Recorder.State == RunRecorder.RunState.Running)
                return _timer.Run.Sequence.OnlyEndLeft
                    ? "running - end is " + _timer.Segment.End.Describe()
                    : "running - next is checkpoint " + (_timer.Run.Sequence.Next + 1) + "/" + _timer.Segment.Checkpoints.Count +
                      ", " + _timer.Run.Sequence.Current.Describe() + " (the end waits for it)";

            return "idle - Restart to arm";
        }

        private void ClearTimes()
        {
            _timer.Attempts.Clear();
            _timer.SelectReference();
            _timer.ResetSplits();
            ClearLines();
            _timer.Status = "times cleared from view (files kept)";
        }

    }
}
