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
        public override bool HasTab { get { return true; } }
        // The tab is Timing's. Run lines and replay options are on Views' pages (T-0763);
        // only the Dev build's speed graph and recordings are Views' here, so only there
        // does Views alone keep the tab (a Release tab with Timing off would be empty).
        public override ForestOverlay.Data.Feature TabFeature { get { return ForestOverlay.Data.Feature.Timing; } }
#if DEV
        public override ForestOverlay.Data.Feature TabAlsoFeature { get { return ForestOverlay.Data.Feature.Views; } }
#endif

        private bool TimingOn { get { return Host.FeatureShown(ForestOverlay.Data.Feature.Timing); } }
        private bool ViewsOn { get { return Host.FeatureShown(ForestOverlay.Data.Feature.Views); } }
        public override string TabTitle { get { return "Runs"; } }
        public override int TabOrder { get { return 30; } }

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
        private float _tabW;
        private float _tabH;
        // The attempts scroll by whole rows with the flat bar (T-0775).
        private int _attemptFirst;
        private const int AttemptBarId = 0x5e7a;
        // The page scrolls by whole rows with the flat bar (Core/BlockFrame, T-0775).
        private readonly BlockFrame _pageFrame = new BlockFrame();
        private const int PageBarId = 0x5e7f;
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
        private int _ghostHint;

        // ------------------------------------------------------------------
        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            // Views' RUN LINES and REPLAY pages (T-0763; moved from this module's Runs tab)
            ctx.SettingsParts.RegisterPage("views.runlines", DrawRunLinesA);
            ctx.SettingsParts.RegisterPage("views.runlines.b", DrawRunLinesB);
            ctx.SettingsParts.RegisterPage("views.replay", DrawReplayPage);
            ctx.SettingsParts.RegisterPreview("views.runlines", PreviewRunLines);
            ctx.SettingsParts.RegisterPreview("views.replay", PreviewReplay);

            _timer = Host.Find<RunTimerModule>();
            if (_timer == null) throw new System.InvalidOperationException("no RunTimerModule (registered before this module)");
            _timer.SetListener(this);
            _results = Host.Find<RunResultsModule>();
            _timer.FallbackSpot = delegate { return _practice != null ? _practice.CurrentSegment : null; };

            _practice = Host.Find<PracticeModule>();
            if (_practice != null)
            {
                _practice.OnPlacedAtSpot += OnPlacedAtSpot;
                _practice.OnRestartStarting += _timer.Restarting;
                _practice.OnSpotDeleted += _timer.SpotDeleted;
            }
            else ctx.Log.LogWarning("PracticeRunModule: no PracticeModule found.");

            _lineHost = new GameObject("ForestOverlay_RunLines");
            _lineHost.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(_lineHost);
            _lines = _lineHost.AddComponent<RunLineBehaviour>();

            // Finished runs to the website (Modules/RunUploadModule).
            _upload = Host.Find<RunUploadModule>();
            _runsTab = Host.Find<RunsTabModule>();
            ctx.RunsTabOwner = this;   // this tab draws the run mode and upload sections (RunsTabModule)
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
            InitRecorder(ctx);   // after the camera: it shares the look and arms readers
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

        /// Views ticked off (T-0786): the replay camera and a recording stop, as their bar and keys are gone.
        public override void FeatureTurnedOff(ForestOverlay.Data.Feature f)
        {
            if (f != ForestOverlay.Data.Feature.Views) return;
            if (_camOn) EndReplayCamera("Views turned off");
            if (Recording) FinishTake("Views turned off");
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            // The tab's key is there while its tab is: Timing's or Views' (its replays), so it is registered
            // with no feature and OpenAt ignores a tab that is hidden.
            map.Add("tab.runs", KeyCode.None, "Open Runs tab", OpenMyTab);
            // Held past the threshold counted from the checkpoint's time (T-0516, author 2026-12-12).
            // Timing's keys, then Views' (replays, recordings): each is gone with its feature off (T-0786).
            map.Registering = ForestOverlay.Data.Feature.Timing;
            map.AddHeld("run.restartCheckpoint", KeyCode.None, "Restart from checkpoint (the last one used, else the latest)", RestartFromCheckpointKey, CheckpointKeyAttemptMs, false);
            map.Registering = ForestOverlay.Data.Feature.Views;
            map.Add("run.replayCamera", KeyCode.None, "Replay camera on / off (watch the comparison run)", ToggleReplayCamera);
            map.Add("rec.toggle", KeyCode.None, "Recordings: record / done (no spot needed)", ToggleRecording);
            _replayKeys.Register(map);   // REPLAY and FLY on Settings > KEYS (T-0776)
            _replayFly.Register(map);
            map.Registering = ForestOverlay.Data.Feature.None;
        }

        public override void Shutdown()
        {
            if (_camOn) EndReplayCamera("shutdown");
            ShutdownRecorder();
            if (_lineHost != null) Object.Destroy(_lineHost);
            ShutdownReplay();
        }

        // ------------------------------------------------------------------
        /// Called when the player is placed at the current entry: who times
        /// it is decided here (practice mode, or a run spot's run start in run mode); the
        /// timer arms it.
        private void OnPlacedAtSpot()
        {
            if (_practice == null) return;
            string cause = _practice.PlaceCause.Take();   // read once, whatever happens below
            // A run spot's run start is timed whatever practice mode says (run mode).
            ArmSource source = RunTiming.Source(Enabled, _practice.PlacingRunStart);
            if (source == ArmSource.None) return;

            if (!_timer.PlaceAtSpot(_practice.CurrentSegment, source, cause)) return;
            // A restart holds when the clock starts on the first input
            // (T-0570); a Go (a plain teleport) never does.
            if (RestartHold.IsRestartCause(cause)) BeginRestartHold("start", false);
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
            BuildEventLine();
            FlushLineOptions();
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
            TickReplayRecording();
            TickTake();

            // The replay camera plays the comparison back: no triggers are
            // read meanwhile (the player is held; no run arms or starts).
            if (_camOn)
            {
                TickCameraOnce();
                if (_camOn) return;
            }

            if (!_timer.Timing) { ClearLines(); return; }

            // No segment = a plain spot: the last segment's lines went with
            // it (runner report, v0.22.6: they stayed until practice mode was
            // toggled).
            if (_timer.Segment == null) ClearLines();
            if (!Ctx.Player.Found || _timer.Segment == null) return;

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
            List<Attempt> all = _timer.Store.LoadAll(s.Id);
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

        /// The spot's own saved runs on its current route, oldest file first (what arming loads);
        /// `into` is cleared first. The Practice tab's TIMES frame and its best times read it.
        public void OwnAttempts(Segment s, List<Attempt> into)
        {
            into.Clear();
            if (s == null || !s.IsTimed) return;
            string route = s.RouteFingerprint();
            System.Predicate<string> own = _timer.IsOwnRunner;
            List<Attempt> all = _timer.Store.LoadAll(s.Id);
            for (int i = 0; i < all.Count; i++)
                if (OwnRuns.Shown(all[i], route, own)) into.Add(all[i]);
        }

        /// How many saved runs CLEAR TIMES would remove: the ones TIMES shows.
        public int CountSavedTimes(Segment s)
        {
            if (s == null || !s.IsTimed) return 0;
            List<Attempt> mine = new List<Attempt>();
            OwnAttempts(s, mine);
            return mine.Count;
        }

        /// CLEAR TIMES (asked first by the Practice tab): the spot's own runs on its current route
        /// (what TIMES shows) deleted; imported runs, other routes, the started count and the
        /// checkpoint segments stay. The loaded times go with them when it is the armed spot.
        /// Returns the files removed, -1 when one could not be (then nothing else changes).
        public int ClearSavedTimes(Segment s)
        {
            if (s == null) return 0;
            string route = s.RouteFingerprint();
            System.Predicate<string> own = _timer.IsOwnRunner;
            int n = _timer.Store.DeleteWhere(s.Id, delegate(Attempt a) { return OwnRuns.Shown(a, route, own); });
            if (n >= 0 && _timer.Segment != null && _timer.Segment.Id == s.Id) { ClearTimes(); _timer.Status = "times cleared"; }
            return n;
        }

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
            // comparison line and ghost the replay's (always shown there).
            bool running = _timer.Run.Recorder.State == RunRecorder.RunState.Running;
            bool ghostOn = _camOn || (_ghostCfg.Value && running);
            if (running && _doneLine.Count > 0) _doneLine.Clear();   // before the Show return: a run started with lines hidden
            // A recording being watched (T-0344) is drawn wherever it was made,
            // practice mode or not: its line is the one the camera follows.
            // Views off (T-0786): no run lines, ghost or watched take in the world.
            _lines.Show = ViewsOn && (_watchTake || ((_showLines || ghostOn) && Enabled &&
                          (_practice == null || ReferenceEquals(_practice.SelectedSegment, _timer.Segment))));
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
            // The segment's checkpoint marks belong to the comparison run, not to a recording.
            if (_watchTake) ClearLineMarks();
            else UpdateLineMarks();
            UpdateExtraLines(!_watchTake && (_camOn || _showLines));

            _lines.HasGhost = false;
            if (lineRef != null && _camOn) SetGhost(_clock.T, Vector3.zero, true);
            else if (_timer.ReferenceAttempt != null && ghostOn)
            {
                Vector3 ghost;
                if (RunCompare.PositionAt(_timer.ReferenceAttempt.Samples, _timer.ReferenceAttempt.Duration, _timer.Run.Recorder.Elapsed,
                                          ref _ghostHint, out ghost))
                    SetGhost(_timer.Run.Recorder.Elapsed, ghost, false);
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
            if (!ViewsOn) return;
            if (_camOn && _camHud.Length > 0) hud.Pair("Replay", _camHud);
            if (_take.State == RunRecorder.RunState.Running) hud.Pair("Recording", TakeClock());
        }

        // ------------------------------------------------------------------
        public override void DrawTab(Rect area)
        {
            _tabW = area.width;
            _tabH = area.height;
            Dropdown.BeginFrame();   // before the strip above the page: an open dropdown takes the click first (T-0512)

            if (_rowStyle == null)
            {
                _rowStyle = UiKit.Style(GUI.skin.label);
                _rowStyle.alignment = TextAnchor.MiddleLeft;
            }

            float w = _tabW;
            // Timing off: run lines and the replay options are on Views' own pages since T-0763,
            // so what is left here (the speed graph and recordings, Views') exists in the Dev
            // build only; in the Release build a Timing-off runner has no Runs tab.
            bool timing = TimingOn;
            if (timing) DrawRunsTop(w);
            DrawRunsPage(w, timing);
        }

        private void DrawRunsTop(float w)
        {
            // --- the essentials, always in view ----------------------------------
            WinPx.Label(new Rect(0, 2, w, 22), _segmentText);

            Rect restartR = new Rect(0, 30, 110, 26);
            if (UiKit.PrimaryButton(restartR, TextRestart)) Restart();
            UiKit.Hint(restartR, TipRestart);
            Rect splitR = new Rect(116, 30, 120, 26);
            if (WinPx.Button(splitR, "Split / finish")) _timer.ManualAdvance();
            UiKit.Hint(splitR, TipSplit);
            Rect abortR = new Rect(242, 30, 80, 26);
            if (WinPx.Button(abortR, "Abort")) AbortRun();
            UiKit.Hint(abortR, TipAbort);

            // Compare to: one list (T-0774; mock T-0712-practice.html cmp): best, last, average,
            // best segments, then the site's runners for this segment, opened in place under its row.
            if (!ReferenceEquals(_cmpItemsFor, _runnerItems)) BuildCompareItems();
            _cmpDd.Configure(false);
            _cmpDd.SetItems(_cmpItems);
            Color labelWas = GUI.color;
            Color lt = _cmpDd.LabelTint(labelWas);
            GUI.color = new Color(lt.r, lt.g, lt.b, labelWas.a);
            WinPx.Label(new Rect(0, 60, 120, 24), CompareText);
            GUI.color = labelWas;
            Reference kind = _timer.ReferenceKind;
            int cmpAt = kind == Reference.Runner ? (_runnerPick >= 0 && _runnerPick < _runnerItems.Length ? 4 + _runnerPick : -1) : (int)kind < 4 ? (int)kind : -1;
            // a runner no longer on the board: the stored name, grey
            _cmpDd.DimEmpty = kind == Reference.Runner;
            int picked = _cmpDd.Draw(new Rect(0, 60, Mathf.Min(w, 420f), 24), cmpAt,
                                     kind == Reference.LiveSplit ? "LiveSplit" : kind == Reference.Board ? "The board" : kind == Reference.Runner ? _runnerPickName ?? "" : "");
            if (!_cmpDd.IsOpen) UiKit.Hint(new Rect(0, 62, Mathf.Min(w, 420f), 20), TipCompare);
            if (picked >= 0) PickCompare(picked);
        }

        private void DrawRunsPage(float w, bool timing)
        {
            // Flowing, each line as tall as its text (UiText) - these
            // messages vary in length and clipped at fixed heights. The rest
            // of the tab scrolls, in sections: what a runner needs is open,
            // the advanced ones are closed behind a header (docs/ui-redesign.md).
            float top = timing ? 90f + _cmpDd.ListHeight : 0f;   // the open Compare to list moves the page down
            float viewH = _tabH - top - 4f;
            _tabViewH = viewH;   // the recordings list draws only its rows in view
            float cw = _pageFrame.Begin(PageBarId, new Rect(0, top, w, viewH), MenuRows.Black);
            Dropdown.BeginFrame();   // the open list takes the clicks and wheel (T-0512, T-0583)

            float y = timing && _runsTab != null ? _runsTab.DrawModeSection(cw) : 0f;
            // No repeated lines (T-0583): the timer's state while a timed
            // segment is current, and the last action's result (a click's
            // answer: Clear times, a finish) - never the idle "go to a timed
            // segment" line. The game events line is a developer fact: Dev builds only.
            if (timing && _timer.Segment != null) y += UiText.Draw(0, y, cw, _diagnoseText);
            if (timing && _showStatus) y += UiText.Draw(0, y, cw, _statusText);
#if DEV
            y += UiText.Draw(0, y, cw, _eventText);
#endif

            // No splits table here (author, 2026-10-10, T-0257): the splits
            // and results panels are overlays, set up in Edit HUD mode.

            // Attempts: open, and takes the room the closed sections leave.
            if (timing && UiKit.Section(0f, ref y, cw, "runs.attempts", TextAttempts, null, null, true))
            {
                y += UiText.Draw(0, y, cw, _whenSetText);
                // As tall as its rows (no dead space, the page wheel works over it); long lists scroll inside.
                float room = Mathf.Min(320f, Mathf.Max(24f, _timer.Attempts.Count * 20f + 4f));
                DrawAttemptList(new Rect(0, y, cw, room));
                y += room + 4f;
            }

            if (timing && _timer.Segment != null && _cpCapture != null &&
                UiKit.Section(0f, ref y, cw, "runs.checkpoints", TextCheckpoints, _cpCapture.Value ? SummaryOn : SummaryOff, TipCheckpoints, false))
                y = DrawCheckpointSection(y, cw);

            if (timing && _timer.Segment != null &&
                UiKit.Section(0f, ref y, cw, "runs.sources", TextSources, null, TipSources, false))
            {
                y = DrawRunnersSection(y, cw);
                y = DrawLiveSplitSection(y, cw);
            }

            if (timing && UiKit.Section(0f, ref y, cw, "runs.options", TextOptions, null, TipOptions, false))
            {
                bool auto = UiKit.Toggle(new Rect(0, y, cw, 22), _autoRestart.Value, " Auto-restart when a run finishes");
                if (auto != _autoRestart.Value) _autoRestart.Value = auto;
                y += 28f;
                if (WinPx.Button(new Rect(0, y, 120, 24), "Clear times")) ClearTimes();
                UiKit.Hint(new Rect(0, y, 120, 24), TipClear);
                y += 30f;
                // the run lines moved to Views > RUN LINES (T-0763)
            }

            // Keep or cut (author, 2026-12-16, T-0782): the speed graph is later, free recordings and
            // the replay bar's values chooser are cut from the 1.0 UI - the code stays, the Dev
            // build still shows them; outside it a replay's bar shows Basic (a stored pick is ignored).
#if DEV
            if (UiKit.Section(0f, ref y, cw, "runs.graph", TextGraph, null, TipGraph, false))
                y = DrawGraphSection(y, cw);

            if (UiKit.Section(0f, ref y, cw, "runs.recordings", TextRecordings, RecorderSummary, TipRecordings, false))
                y = DrawRecorderSection(y, cw);
#endif

            // the ghost and replay options moved to Views > REPLAY (T-0763)

            // The held problem reports are one notice and one row on Settings > GENERAL (T-0782).

            // the open list (category, runner, LiveSplit) over everything, last (T-0512)
            float vt = _pageFrame.ViewTop, vb = _pageFrame.ViewTop + viewH;
            if (timing && _runsTab != null) _runsTab.DrawModeMenus(vt, vb);
            _pageFrame.End(y + 4f);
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

        // Section titles, summaries and hover tips of the Runs tab: made
        // once (nothing is built in DrawTab).
        private static readonly GUIContent TextRestart = new GUIContent("Restart");
        private static readonly GUIContent TextAttempts = new GUIContent("Attempts");
        private static readonly GUIContent TextCheckpoints = new GUIContent("Checkpoint states");
        private static readonly GUIContent TextSources = new GUIContent("Compare to another runner or LiveSplit");
        private static readonly GUIContent TextOptions = new GUIContent("Run options");
        private static readonly GUIContent SummaryOn = new GUIContent("on");
        private static readonly GUIContent SummaryOff = new GUIContent("off");
        private static readonly GUIContent TipRestart = new GUIContent("Back to the spot selected in Practice, with its start state (F7). On a timed segment it arms the run.");
        private static readonly GUIContent TipSplit = new GUIContent("Split by hand, or finish the run (F12).");
        private static readonly GUIContent TipAbort = new GUIContent("Throw the run away without saving a time ([).");
        private static readonly GUIContent TipCompare = new GUIContent("What the delta, the ghost and the lines compare against.");
        private static readonly GUIContent TipCheckpoints = new GUIContent("Save the game at each checkpoint of a practice run, to restart from there.");
        private static readonly GUIContent TipSources = new GUIContent("Another runner's times from the website, or a LiveSplit .lss file, as the comparison.");
        private static readonly GUIContent TipOptions = new GUIContent("Auto-restart, clear times.");
        private static readonly GUIContent RunLinesHead = new GUIContent("LINES");

        // RUN LINES' band tick: a click, not per frame.
        private void ToggleRunLines()
        {
            _showLines = !_showLines;
            _showLinesCfg.Value = _showLines;
            Ctx.Log.LogInfo("Run lines: drawn " + (_showLines ? "on" : "off") + ".");
        }
        private static readonly GUIContent TipLines = new GUIContent("Draw the path of this run (yellow) and the comparison (blue) in the world.");
        private static readonly GUIContent TipClear = new GUIContent("Clears the attempts from view; the files are kept.");

        // Tab text, rebuilt from Tick a few times a second - never in
        // DrawTab, which runs several times a frame (module rules).
        private const float TabTextInterval = 0.25f;
        private float _nextTabText;
        private bool _runsTabWasShowing;
        private readonly GUIContent _segmentText = new GUIContent("");
        // The status before any action: not shown on the page (T-0583; Data/RunsTabLines).
        private const string IdleStatus = RunsTabLines.IdleStatus;
        private bool _showStatus;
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
            if (_runsTab != null) _runsTab.TabShown(showing);   // the run mode and upload sections' text
            // At once: it answers a click.
            if (!ReferenceEquals(_statusText.text, _timer.Status)) _statusText.text = _timer.Status;
            _showStatus = RunsTabLines.ShowStatus(_timer.Status, _timer.Segment != null);
            if (!showing) { _nextTabText = 0f; return; }
            if (Time.unscaledTime < _nextTabText) return;
            _nextTabText = Time.unscaledTime + TabTextInterval;

            _segmentText.text = _timer.Segment != null ? "Segment: " + _timer.Segment.Name : "";   // T-0583: no line repeating the status
            _diagnoseText.text = Diagnose();
            _eventText.text = _eventLine;
            RefreshReplayText();
            // "today" / "yesterday" move on at midnight.
            if (_timer.Attempts.Count > 0 && System.DateTime.Now.Date != _rowsDay) _rowsDirty = true;

        }

        private void RebuildAttemptRows()
        {
            _rowsDirty = false;
            Attempt best = RunCompare.Best(_timer.Attempts);
            System.DateTime now = System.DateTime.Now;
            _rowsDay = now.Date;

            for (int i = 0; i < _timer.Attempts.Count; i++)
            {
                Attempt a = _timer.Attempts[i];
                string when = RunDates.WhenUtc(a.RecordedUtc, now);
                string row = "#" + (i + 1) + "   " + Format(a.Duration) +
                             (when.Length > 0 ? "   " + when : "") +
                             "   max " + a.TopSpeed.ToString("F1") + " u/s" +
                             (ReferenceEquals(a, best) ? "   BEST" : "") +
                             (ReferenceEquals(a, _timer.ReferenceAttempt) ? "   [ref]" : "");
                if (i < _attemptRows.Count) _attemptRows[i].text = row;
                else _attemptRows.Add(new GUIContent(row));
            }

            if (_timer.Attempts.Count == 0)
                _emptyListText.text = _timer.OtherRouteCount > 0
                    ? "No attempts on this route yet. " + _timer.OtherRouteCount +
                      " saved time(s) belong to an earlier version of it."
                    : "No attempts yet for this segment.";
            else
                _emptyListText.text = _timer.OtherRouteCount > 0
                    ? _timer.OtherRouteCount + " older time(s) hidden - recorded before this route changed"
                    : "";

            _whenSetText.text = WhenSetText(now);
        }

        /// "Personal best 1:23.45, set today 14:32. Golds: Cave 5 30.10
        /// (3 Oct 14:32); End 12.00 (yesterday 20:01)." - "" with no
        /// finished attempt.
        private string WhenSetText(System.DateTime now)
        {
            if (_timer.Segment == null || _timer.Segment.Id != _timer.LoadedSegmentId || _timer.Attempts.Count == 0) return "";
            int cps = _timer.Segment.Checkpoints.Count;
            SplitStats st = SplitStats.Build(_timer.Attempts, cps);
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
                    sb.Append(_timer.Segment.SplitName(r)).Append(' ').Append(SplitTable.Time(st.BestSegments[r], 3));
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
            if (!_timer.Timing) return "practice mode is off";
            if (!Ctx.Player.Found) return "player not found";
            if (_timer.Segment == null) return "no timed segment - Go to one in the Practice tab";

            if (_timer.Run.Recorder.State == RunRecorder.RunState.Armed)
            {
                if (_timer.Segment.Start.Kind == TriggerKind.Event)
                    return "armed - waiting for game event '" + _timer.Segment.Start.EventName + "'";

                Vector3 p = Ctx.Player.Transform.position;
                bool inside = TriggerEvaluator.IsSatisfied(_timer.Segment.Start, p, _timer.Live, null, _timer.Run.Baseline);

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

        private void Restart()
        {
            if (_practice == null) { _timer.Status = "no practice module"; return; }
            _practice.RestartTarget();   // as F7: the selected spot (T-0256)
        }

        private void ClearTimes()
        {
            _timer.Attempts.Clear();
            _rowsDirty = true;
            _timer.SelectReference();
            _timer.ResetSplits();
            ClearLines();
            _timer.Status = "times cleared from view (files kept)";
        }

        private void DrawAttemptList(Rect listRect)
        {
            const float rowH = 20f;

            // Whole rows only: one per wheel step, none cut at either edge.
            int rows = Mathf.Min(_timer.Attempts.Count, _attemptRows.Count);
            int vis = Mathf.Max(1, (int)(listRect.height / rowH));
            bool scrolls = rows > vis;
            _attemptFirst = RowScroll.Clamp(_attemptFirst, rows, vis);
            if (scrolls)
                _attemptFirst = FlatBar.Draw(AttemptBarId, new Rect(listRect.xMax - FlatBar.Width, listRect.y, FlatBar.Width, vis * rowH),
                                             listRect, rows, vis, _attemptFirst);
            float cw = listRect.width - (scrolls ? FlatBar.Width + 6f : 0f);
            for (int k = 0; k < vis && _attemptFirst + k < rows; k++)
                WinPx.Label(new Rect(listRect.x + 4f, listRect.y + k * rowH, cw - 8f, rowH), _attemptRows[_attemptFirst + k], _rowStyle);

            if (_timer.Attempts.Count == 0)
                UiText.Draw(listRect.x + 4, listRect.y + 4, listRect.width - 8, _emptyListText);
            else if (_emptyListText.text.Length > 0)
                UiText.Draw(listRect.x + 4, listRect.yMax - 20f, listRect.width - 8, _emptyListText);
        }

    }
}
