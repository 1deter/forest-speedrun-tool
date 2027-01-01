using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The world around a replay (T-0975; docs/decisions.md *Replay world
    // restore*). WATCH of a spot's run restores the spot's start first, as
    // RESTART does, and turns the camera on once that is done. While it
    // plays, the cave state is switched from the run's recorded cave events
    // (not by the hidden player riding along: that does not trigger the
    // cave doors) and an endgame entry loads the lab. When it ends the
    // runner is put back where they stood, with the health and other stats
    // they had (Game/PlayerKeep), and armed again if they were. A
    // run with no spot, or a spot with no start state, plays in the world as
    // it is, but in the cave state the run began in: when that is not the
    // runner's, the held runner is moved to the run's first place in it and
    // put back after, and the caves follow the run (T-1302). A timed run
    // going is aborted first (T-1285).
    //
    // The cave's walls are spawned around the held runner and come in over
    // a few seconds (game-notes *Cave collision*; tester-1: a replay begun
    // 0.8 s after a teleport into a cave drew none, 5 s after it did): in a
    // cave the camera waits until they are there (T-1302).
    //
    // At the title screen there is no world (T-0974): a spot with a start
    // state loads the game through it, as a restart from the title does, and
    // anything else is refused ("load a game first"). There is no place to go
    // back to afterwards: the runner stays in the game at the spot's start.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        /// What happens to the runner when the camera goes off.
        private enum ReplayEnd
        {
            PutBack,   // back where they stood at WATCH
            Stay,      // something else placed them (a load, a restart), or the game must not be touched
            Switch,    // another replay follows: the place is kept for its end
        }

        // A load can finish without its callback (a return to the title): WATCH works again after this.
        private const float WatchLoadTimeout = 90f;

        private PracticeModule.Place _before;
        private bool _placeKept;
        private bool _bagBackOnStay;   // this Stay end loads nothing: the bag goes back too (T-1357)
        private List<string> _rememberedBefore;   // the hands' put-away memory at WATCH (T-1351)
        private bool _lampBefore;                 // the game's `cavelight` lamp was lit at WATCH (T-2517)
        private readonly PlayerKeep _statsBefore = new PlayerKeep();   // ... and the stats and inventory they had
        private readonly PlayerKeep _statsInPlace = new PlayerKeep(); // the same for a replay that loaded no start
        private int _statsRestores;       // PlayerKeep.Restores when they were taken
        private PlayerKeep _itemsReturning;   // the watcher's items the last put-back gives back
        private List<string> _rememberedReturning;   // ... and the hands' memory it writes back (T-1351)
        private bool _fromTitle;          // WATCH was pressed at the title: _placeKept has no place in _before
        private Segment _titleSpot;       // ... the spot whose start the runner ends at
        private CaveState _titleCave;     // ... and the cave state its restore left
        private bool _ownRestore;         // the restart starting now is this module's own
        private int _clockRunsFrom;         // the first frame the replay's clock runs in
        private int _camRestores;         // ReplayEnemies.Restores when the camera went on
        private bool _watchPending;
        private bool _watchCancelled;     // Esc while the start loads: no camera when it lands (T-1143)
        private float _watchPendingUntil;
        private bool _replayOfComparison; // asked for as the comparison run's; a Full load plays that one as a recording
        private int _watchSeq;
        private int _watchRestores;       // RestoresBegun once the WATCH had asked for its start (I-0379)
        private bool _worldFollows;       // the start was restored: the run's caves and lab follow
        private bool _labAsked;
        private bool _lightBehind;        // the cave's light has not yet faded as far as the run's (T-2268)
        private float _fadedBefore;       // seconds a cave's light had had in the world the start is loaded over
        private CaveState _startCave, _appliedCave;
        private Attempt _trackOf;
        private int _trackCount;
        private IList<RunEvent> _track;
        private readonly ReplayWorld _world = new ReplayWorld();
        private Segment _armedBefore;     // the spot that was armed at WATCH, else null
        private Segment _spotBefore;      // the timer's spot at WATCH, armed or not (T-1284: shown again after a Full load)
        private bool _keyWatch;           // the replay key asked (not a WATCH click): a run going is not ended
        private ArmSource _armSourceBefore;
        private int _quietUntil = -1;     // SuspendTriggers until this frame (the put-back's cave switch)

        // The wait for the cave's walls before the camera goes on (T-1302).
        private const float WallsRadius = 50f;      // the cave LODs' nearest range (game-notes *Cave collision*)
        private const float WallsSteady = 0.5f;     // the count unchanged this long: they are in
        private const float WallsWaitMax = 10f;     // then it plays all the same
        private const string WallsLine = "Loading the cave";
        private bool _wallsWait;
        private bool _wallsTake, _wallsRestored;
        private string _wallsLog;
        private float _wallsFrom, _wallsSteadySince;
        private int _wallsCount;

        private bool WatchLoading { get { return _watchPending && Time.realtimeSinceStartup < _watchPendingUntil; } }

        /// WATCH: restores `spot`'s start first when it has one, then the camera. True when it is on,
        /// or on its way.
        private bool RequestReplay(bool take, Segment spot, string logName)
        {
            _camAskedTake = take;
            if (WatchLoading) { CamRefused("Still loading the spot's start.", "still loading the spot's start"); return true; }
            if (GivingBack) { CamRefused("Your game is still coming back.", "your game is still coming back"); return false; }
            WatchCost.Begin(Ctx.Log);
            _replayOfComparison = !take;
            if (_watchPending) { _watchPending = false; _placeKept = false; }   // that load never finished: its place is stale

            string why = _practice == null ? "no spot" : _practice.NoReplayStart(spot);
            bool atTitle = PlayerRef.AtTitleScreen;
            // No world to play in (the title's own scene has a "player" and a
            // camera). Run spots and new-game runs are refused here too until
            // their replay loads a fresh game under the cover (T-1099).
            WatchStart how = ReplayWorld.StartFor(why == null, atTitle);
            if (how == WatchStart.LoadAGameFirst)
            {
                Ctx.Log.LogInfo("Replay camera: not started at the title screen - " + why + "; load a game first.");
                CamRefused("Load a game first.", "load a game first");
                return false;
            }
            if (how == WatchStart.AsItIs)
            {
                // another replay's place, when this one followed it
                if (_placeKept && OwnGoesBack) return GiveBackThenPlay(take, spot, logName, why);
                PutRunnerBack();
                if (spot != null) Ctx.Log.LogInfo("Replay camera: playing in the world as it is - " + why + ".");
                return PlayAsItIs(take, spot, logName);
            }

            // Before anything closes the inventory or the book: its close equips late.
            List<int> hands = _placeKept || atTitle ? null : _practice.HandsNow();
            if (!CanRestoreFor(take)) { PutRunnerBack(); return false; }
            KeepPlace(atTitle, hands);
            WatchCost.Lap("place, bag and hands kept");
            int seq = ++_watchSeq;
            _watchPending = true;
            _watchCancelled = false;
            _watchPendingUntil = Time.realtimeSinceStartup + WatchLoadTimeout;
            SetCamStatus("Loading the spot's start...");
            _watchRestores = RestoresBegun();
            if (!KeepOwnFirst(seq, take, spot, logName)) LoadStartFor(seq, take, spot, logName);
            return _camOn || _watchPending;
        }

        private void LoadStartFor(int seq, bool take, Segment spot, string logName)
        {
            Attempt compared = take ? null : _timer.ReferenceAttempt;
            Ctx.Log.LogInfo("Replay camera: restoring the start state of '" + spot.Id + "' before playing, from " +
                            (_fromTitle ? "the title screen" : _before.Cave.Describe()) + ".");
            _startLoaded = true;
            PrepareReplayHud(take ? _watchRun : compared);
            WatchCost.Stage("the start loads");
            // Now, not _before: a replay that follows another one keeps the first one's place.
            _fadedBefore = !PlayerRef.AtTitleScreen && _practice.CaveNow().InCave ? _world.Faded : 0f;
            _ownRestore = true;
            try
            {
                _practice.RestoreForReplay(spot, delegate(string error) { StartAfterRestore(seq, take, compared, spot, logName, error); });
            }
            finally { _ownRestore = false; }
            _watchRestores = RestoresBegun();
        }

        private int RestoresBegun()
        {
            if (_savestates == null) _savestates = Host.Find<SavestateModule>();
            return _savestates != null ? _savestates.RestoresBegun : 0;
        }

        /// Where the runner stands, kept once for the put-back (a replay that follows another keeps the first's).
        private void KeepPlace(bool atTitle, List<int> hands)
        {
            if (_placeKept) return;
            _world.LightBegins(true, ReplayWorld.FadeFor);   // the watcher's own world: a cave there is long dark
            _startLoaded = false;
            // Still getting the last one's hands and bag: what was given back then is his game (no capture is taken now).
            _own = !atTitle && OwnLastStands && (BagReturningNow() || LoadStep.StepRunning) ? _ownLast : null;
            _ownLast = null;
            _lampBefore = GameConsole.LampOn();
            DropHeldBag();   // a new WATCH: an older restart's held bag is not for its end
            // At the title the player is the menu's own stand-in: no place to keep.
            _fromTitle = atTitle;
            if (!_farHeld) _stoodBefore = atTitle || CaveDoorWalk.OnFoot || Ctx.Bridge.StandsOnGround();
            _titleSpot = null;
            if (!atTitle)
            {
                _before = _practice.HerePlace("a replay");
                _before.Hands = hands;
                // The inventory too: the restored start's is not theirs (author, 2026-12-22: "of course
                // you'd get your own inventory back"); the held items come back by Place.Hands.
                string lost = _statsBefore.TakeWithViews();
                if (lost.Length > 0) Ctx.Log.LogWarning("Replay camera: stats not kept - " + lost + ".");
                // Carrying logs puts the weapon away into this memory, not the hands (HandsNow misses it):
                // written back once the logs are lifted again, so dropping them brings it out (T-1351).
                _rememberedBefore = _practice.RememberedHands();
                // The replay before this one is still giving them back: what he has now is its start's (T-1349),
                // the hands' memory too.
                if (BagReturningNow())
                {
                    _before.Hands = _savestates.HandsReturning;
                    if (_itemsReturning != null) _statsBefore.ItemsOf(_itemsReturning);
                    _rememberedBefore = _rememberedReturning;
                }
            }
            else { _statsBefore.Forget(); _rememberedBefore = null; }
            _armedBefore = !atTitle && _timer.Run.Recorder.State == RunRecorder.RunState.Armed ? _timer.Segment : null;
            _spotBefore = atTitle ? null : _timer.Segment;
            _armSourceBefore = _timer.ArmSource;
            _placeKept = true;
        }

        /// No start state to restore, in a game (T-1302): the run plays where the world is, in the
        /// cave state it began in. When that is not the runner's, or the run changes it, the held runner goes to the run's
        /// first place in it (PracticeModule.PlaceForReplay) and is put back after; the caves then
        /// follow the run as after a restore. In a cave the camera waits for the walls.
        private bool PlayAsItIs(bool take, Segment spot, string logName)
        {
            Attempt src = take ? _watchRun : (_timer.Segment != null ? _timer.ReferenceAttempt : null);
            if (src == null || src.Samples.Count < 2 || _practice == null || !Ctx.Player.Found)
            {
                StartReplayCamera(take);   // says why it does not play
                if (_camOn) LogWatching(logName);
                return _camOn;
            }
            Vector3 first = src.Samples[0].P;
            CaveState want = ReplayWorld.Began(src, ReplayWorld.StartOf(spot != null ? spot.Cave : "", CaveTrack(src), PlayerTeleport.UnderGround(first)));
            // Also when it goes into a cave later on: the runner's own state is kept and given back with their place.
            bool move = ReplayWorld.MoveFor(want, _practice.CaveSide()) || ReplayWorld.ChangesCave(CaveTrack(src));
            if (move)
            {
                List<int> hands = _placeKept ? null : _practice.HandsNow();
                if (!CanRestoreFor(take)) { PutRunnerBack(); return false; }
                KeepPlace(false, hands);
                Ctx.Log.LogInfo("Replay camera: the run began " + want.Describe() + ", the runner is " + _before.Cave.Describe() +
                                " - held at its start " + _practice.PlaceForReplay(first, Ctx.Player.Transform.eulerAngles.y, want) + ".");
                _worldFollows = true;
                _labAsked = false;
                _startCave = _appliedCave = want;
                _world.LightBegins(want.InCave, _before.Cave.InCave ? ReplayWorld.FadeFor : 0f);
            }
            // Every refusal before the wait closes the window, or its reason lands in a closed window
            // after up to 10 s of nothing (checker).
            // Only then: a WATCH on the surface plays at once, its refusals as before.
            else if (WallsWaitWanted() || CaveDoorWalk.On)
            {
                if (!CanRestoreFor(take)) return false;
                _practice.BackToDoor();
            }
            ++_watchSeq;
            PlayWhenWallsIn(take, logName, false);
            return _camOn || _watchPending;
        }

        /// In a cave the camera waits until the cave's walls are around the held runner (their
        /// count near them unchanged for WallsSteady), at most WallsWaitMax; elsewhere it goes on now.
        private void PlayWhenWallsIn(bool take, string logName, bool restored)
        {
            int n = WallsNear();
            if (!WallsWaitWanted())
            {
                PlayNow(take, logName, restored);
                return;
            }
            // A click in the overlay is made over the paused game: time stands there and no wall comes
            // in (PC tester, 2026-12-22: 0 pieces after 10 s; with time running, 83 in 6.1 s). The
            // window and the pause menu close now, as the camera closes them when it goes on.
            if (Host != null && Host.AnyPanelOpen())
            {
                Host.CloseAllToGame();
                Ctx.Log.LogInfo("Replay camera: the overlay closed to the game.");
            }
            string menu = MenuClose.IfOpen();
            if (menu.Length > 0) Ctx.Log.LogInfo("Replay camera: " + menu + ".");
            _wallsWait = true;
            _statsRestores = PlayerKeep.Restores;
            _wallsRestored = restored;
            _wallsTake = take;
            _wallsLog = logName;
            _wallsFrom = _wallsSteadySince = Time.realtimeSinceStartup;
            _wallsCount = n;
            // As a start that loads: Esc cancels it, the restart keys are off, WATCH says it is loading.
            _watchPending = true;
            _watchCancelled = false;
            _watchPendingUntil = Time.realtimeSinceStartup + WallsWaitMax + 5f;
            SetCamStatus("Loading the cave...");
            Ctx.Notice.Pin(WallsLine);   // the window is closed: said on screen
            Ctx.Log.LogInfo("Replay camera: waiting for the cave's walls (" + n + " piece(s) near the runner).");
        }

        /// In a cave with its pieces' pool found, not in the endgame: the camera waits for the walls.
        private bool WallsWaitWanted() { return WallsNear() >= 0 && Ctx.Bridge.IsInCaves() && !AreaReport.InEndgame(); }

        private int WallsNear() { return Ctx.Player.Found ? AreaReport.CavePiecesNear(Ctx.Player.Transform.position, WallsRadius) : -1; }

        /// Every frame while the walls are awaited.
        private void TickWallsWait()
        {
            if (!_wallsWait) return;
            if (!_watchPending) { _wallsWait = false; Ctx.Notice.Clear(WallsLine); return; }   // a restart, a Go or a new WATCH took over
            HoldUnharmed();   // held (HoldsPlayer) and unharmed as under the camera
            float now = Time.realtimeSinceStartup;
            int n = WallsNear();
            if (n != _wallsCount) { _wallsCount = n; _wallsSteadySince = now; }
            bool cancelled = _watchCancelled;
            bool steady = n > 0 && now - _wallsSteadySince >= WallsSteady;
            bool late = now - _wallsFrom >= WallsWaitMax;
            if (!cancelled && !steady && !late && n >= 0) return;
            _wallsWait = false;
            Ctx.Notice.Clear(WallsLine);
            _watchPending = false;
            _watchCancelled = false;
            if (cancelled)
            {
                _worldFollows = false;
                Ctx.Log.LogInfo("Replay camera: not started - cancelled.");
                PutRunnerBack();
                PrimeAgain();
                return;
            }
            Ctx.Log.LogInfo("Replay camera: " + (steady ? "the cave's walls are in" : late ? "the cave's walls did not settle" : "the cave's pieces are not found") +
                            " after " + (now - _wallsFrom).ToString("0.0") + " s (" + n + " piece(s) near the runner).");
            PlayNow(_wallsTake, _wallsLog, _wallsRestored);
        }

        /// The camera on, or the runner back where they stood when it would not go on.
        /// `restored`: the spot's start was restored for it (the log line says so).
        private void PlayNow(bool take, string logName, bool restored)
        {
            StartReplayCamera(take);
            if (_camOn) LogWatching(logName);
            else if (_placeKept)
            {
                if (restored) Ctx.Log.LogWarning("Replay camera: did not start after the restore.");
                else Ctx.Log.LogWarning("Replay camera: did not start.");
                _worldFollows = false;
                PutRunnerBack();
            }
        }

        /// WATCH ends a run that is going instead of refusing (author, 2026-12-22: "clicking watch on a
        /// replay should automatically abort the run"): aborted as the abort key does, kept as an
        /// unfinished attempt, the spot armed again and re-armed after the replay. False only if it is
        /// still going (an official run is never here: the practice file is loaded). T-1285.
        private bool EndRunForWatch()
        {
            if (_timer.Run.Recorder.State != RunRecorder.RunState.Running) return true;
            if (_keyWatch) return false;   // the replay key refuses as before
            string id = _timer.Segment != null ? _timer.Segment.Id : "?";
            _timer.AbortRun();
            bool ended = _timer.Run.Recorder.State != RunRecorder.RunState.Running;
            Ctx.Log.LogInfo("Replay camera: the run of '" + id + "' " + (ended ? "aborted for WATCH (kept as unfinished)" : "would not abort - WATCH refused") + ".");
            return ended;
        }

        /// Everything that can refuse, asked before the world is touched.
        private bool CanRestoreFor(bool take)
        {
            if (Ctx.Run.Refuse("replaycam", "the replay camera")) { SetCamStatus(Ctx.Run.RefusedText("The replay camera")); return false; }
            if (_take.State == RunRecorder.RunState.Running) { CamRefused("Recording - press Done first.", "recording, press Done first"); return false; }
            if (take)
            {
                if (_watchRun == null || _watchRun.Samples.Count < 2) { CamRefused("That recording has no path to play.", "that recording has no path"); return false; }
            }
            else
            {
                // It would end at once ("practice mode off") with the world already reloaded.
                if (!Enabled) { CamRefused("Practice mode is off.", "practice mode is off"); return false; }
                if (_timer.Segment == null) { CamRefused("No timed segment - Go to one in the Practice tab first.", "no timed spot, go to one first"); return false; }
                if (_timer.ReferenceAttempt == null || _timer.ReferenceAttempt.Samples.Count < 2) { CamRefused("No comparison run to watch - finish a run of this segment first (or pick another Compare to).", NoComparisonRun); return false; }
            }
            if (DrawTarget.FreeCam != null) { CamRefused("Switch the freecam off first.", "switch the freecam off first"); return false; }
            if (_practice.ReplayStartBusy) { CamRefused("A savestate action is still running.", "a savestate action is still running"); return false; }
            // Before the camera is asked for: the inventory switches the game's off (I-0349).
            CloseGameViews();
            // At the title both are the menu's and say nothing; the load brings the real ones.
            if (!PlayerRef.AtTitleScreen && (!Ctx.Player.Found || Camera.main == null)) { CamRefused("No player yet.", "no player yet"); return false; }
            // Last, once nothing else refuses: a run going is ended rather than refused (T-1285).
            if (!EndRunForWatch()) { CamRefused("A run is going - finish or abort it first.", "a run is going, finish or abort it first"); return false; }
            return true;
        }

        /// Every WATCH path, before the camera is asked for: the inventory (or a
        /// storage's view) and the book closed the game's own way, as a restart
        /// closes them (I-0349, I-0350).
        private void CloseGameViews()
        {
            if (!MenuClose.InventoryOrBookOpen() && !(MenuClose.AnyOpen() && !MenuClose.PauseMenuOpen())) return;
            if (Host != null && Host.AnyPanelOpen()) Host.CloseAllToGame();
            string menu = MenuClose.IfOpen();
            if (menu.Length > 0) Ctx.Log.LogInfo("Replay camera: " + menu + ".");
            string book = BookClose.IfOpen();
            if (book.Length > 0) Ctx.Log.LogInfo("Replay camera: " + book + ".");
        }

        /// From the WATCH click until the camera is on, in a game (T-1143; PC tester: Esc in the first
        /// 0.08 s opened the pause menu, and the replay began when it closed): the mode counts as on
        /// (ModeOn), so the game's Esc opens no pause menu (Game/PauseMenuEntry, ModeEsc.Hides) - a
        /// cancelled one too, until its restore lands. The HUD column hides as in the replay.
        private bool WatchOnItsWay { get { return WatchLoading && !PlayerRef.AtTitleScreen; } }

        /// Esc then cancels the WATCH: the start's restore still lands, then the runner goes back
        /// where they stood, with no replay. The key read itself, not ModeEscDown: that one skips the
        /// frame after a window was open, which is the WATCH click's (checker); read in Update,
        /// before the window's own Esc, so an Esc that closes the overlay is not taken here.
        private void TickWatchPending()
        {
            TickCaptureNext();
            TickWallsWait();
            // The restart keys are off from the click on, as in the replay itself.
            if (WatchOnItsWay && !_watchCancelled && Host != null) Host.Hotkeys.HoldRestarts();
            if (!WatchOnItsWay || _watchCancelled || Host == null || Host.AnyPanelOpen() || MenuClose.PauseMenuOpen()) return;
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            CancelWatch("Esc");
        }

        /// A WATCH whose start still loads plays nothing when it lands (Esc, or its feature switched off).
        private void CancelWatch(string why)
        {
            if (!WatchLoading || _watchCancelled) return;
            _watchCancelled = true;
            SetCamStatus("Replay cancelled.");
            Ctx.Log.LogInfo("Replay camera: cancelled while the start loads - " + why + ".");
        }

        private void StartAfterRestore(int seq, bool take, Attempt compared, Segment spot, string logName, string error)
        {
            if (_failedOwn != null) { FailedLoadLanded(error); return; }
            if (seq != _watchSeq || !_watchPending) return;   // a restart or a Go since
            _watchPending = false;
            if (error == SavestateModule.GameLeft)
            {
                _hudNext.Clear();
                _placeKept = false;
                Ctx.Log.LogInfo("Replay camera: not started - " + error + ".");
                return;
            }
            if (PlayerRef.AtTitleScreen)
            {
                // The load from the title did not happen: never a camera over the title's scene.
                _hudNext.Clear();
                _placeKept = false;
                Ctx.Log.LogWarning("Replay camera: not started - still at the title screen (" + (error ?? "no load") + ").");
                CamRefused("Load a game first.", "load a game first");
                return;
            }
            if (_fromTitle)
            {
                _titleSpot = WatchSpotFromSite ? null : spot;   // the website's copy is no spot to arm (T-2662)
                _titleCave = _practice.CaveNow();
            }
            if (error != null)
            {
                Ctx.Log.LogWarning("Replay camera: start state not restored - " + error + "; playing in the world as it is.");
                Ctx.Notice.Show(NoticeKind.NotDone, "START STATE NOT RESTORED", NoticeRules.Grey(error));
            }
            else
            {
                _worldFollows = true;
                _labAsked = false;
                _startCave = _appliedCave = _practice.CaveNow();
                _world.LightBegins(_startCave.InCave, _fadedBefore);
                Ctx.Log.LogInfo("Replay camera: start restored, " + _startCave.Describe() + ".");
            }
            if (_watchCancelled)
            {
                _watchCancelled = false;
                _worldFollows = false;
                Ctx.Log.LogInfo("Replay camera: not started - cancelled.");
                PutRunnerBack();
                return;
            }
            // A Full load leaves the level, and the timer lets its spot go: the compared run plays on its own.
            // The timer shows the spot for the replay all the same (T-1284).
            if (!take && _timer.Segment == null) { take = true; _watchRun = compared; _watchSpot = spot; }
            PlayWhenWallsIn(take, logName, true);
        }

        private void LogWatching(string logName)
        {
            if (logName != null) Ctx.Log.LogInfo("Recording: watching " + logName + ".");
        }

        // The run's events with a capture's cave entry, which older runs do not have; worked out once a run.
        private IList<RunEvent> CaveTrack(Attempt src)
        {
            if (!ReferenceEquals(src, _trackOf) || _trackCount != src.Events.Count)
            {
                _trackOf = src;
                _trackCount = src.Events.Count;
                _track = ReplayWorld.WithCapture(src.Events, src.Samples, src.Samples.Count > 0 && PlayerTeleport.UnderGround(src.Samples[0].P));
                if (!ReferenceEquals(_track, src.Events)) Ctx.Log.LogInfo("Replay camera: this run's first death captured the runner, taken from its path.");
            }
            return _track;
        }

        /// Every frame of the replay: the caves and the lab as the run had them at this time.
        private void FollowWorld(Attempt src)
        {
            // Not while the playhead is dragged: each switch is a long frame, so one when it is let go.
            _lightBehind = false;
            if (!_worldFollows || _barScrub) return;

            CaveState want = _world.At(CaveTrack(src), _clock.T, ReplayWorld.Began(src, _startCave));
            if (!want.Same(_appliedCave))
            {
                _appliedCave = want;
                WorldPace.Settle();
                Ctx.Log.LogInfo("Replay camera: cave switch at " + _clock.T.ToString("0.00") + " s to " + want.Describe() + " - " +
                                _practice.SwitchCave(want) + ".");
            }
            _lightBehind = _world.LightBehind(Time.deltaTime);
            if (!_labAsked && _world.LabNeeded)
            {
                _labAsked = true;
                WorldPace.Settle();
                string note = EndgameLoader.EnsureLoaded(ReplayWorld.LabAreas);
                Ctx.Log.LogInfo("Replay camera: endgame at " + _clock.T.ToString("0.00") + " s - " +
                                (note.Length > 0 ? note : "the lab is loaded") + ".");
            }
        }

        /// The game goes on healing them during a replay (0.5 a second up to HealthTarget, IL), and a
        /// replay must not (author, T-1181). With a start loaded, _statsBefore has them from before
        /// the load; in the world as it is they are taken here, from the title the start's.
        private void KeepStatsInPlace()
        {
            _statsInPlace.Forget();
            _statsRestores = PlayerKeep.Restores;
            if (_placeKept && !_fromTitle) return;
            if (!_placeKept && _practice != null && _practice.ReplayStartBusy) return;   // a load is still setting them
            string lost = _statsInPlace.TakeStats();
            if (lost.Length > 0) Ctx.Log.LogWarning("Replay camera: stats not kept - " + lost + ".");
        }

        /// `loaded`: a load or a restore has set them since. A Go or a restart that only moves the
        /// runner has not, and one that restores a start does so after this; but a Keep loaded one
        /// has put its own back by now (PlayerKeep.Restores).
        private void StatsBack(ReplayEnd end, bool loaded)
        {
            // Put back in their place, PutRunnerBack gives _statsBefore back; a switch keeps them for later.
            PlayerKeep keep = _statsInPlace.Has ? _statsInPlace : end == ReplayEnd.Stay && _placeKept && !_fromTitle ? _statsBefore : null;
            if (keep == null) return;
            bool bagBack = _bagBackOnStay;
            _bagBackOnStay = false;
            if (!loaded && PlayerKeep.Restores == _statsRestores && keep.Has && Ctx.Player.Found && !PlayerRef.AtTitleScreen && !Ctx.Run.Active)
            {
                // A Go, a Go to or a restart to a spot with no start state loads nothing: the
                // watcher's own bag, logs, upgrades and hands come back where they now stand (T-1357,
                // the author's "of course you'd get your own inventory back"). Otherwise the stats
                // alone: with the hands not put back, the items would come without them (T-1350).
                if (bagBack && keep == _statsBefore)
                {
                    List<int> hands = _before.Hands;
                    Func<bool, string> bag;
                    Func<string> logs;
                    BagSteps(TakeItems(), TakeRemembered(), out bag, out logs);
                    if (bag != null || hands != null)
                    {
                        string now = _practice.HandsBack(hands, bag, logs);
                        Ctx.Log.LogInfo("Replay camera: the bag from WATCH back where they stand" + (now.Length > 0 ? " - " + now : "") + ".");
                    }
                    LampBack();
                }
                Ctx.Log.LogInfo("Replay camera: stats as before - " + keep.RestoreStats() + ".");
            }
            keep.Forget();
        }

        /// Back where they stood, with their own game when WATCH kept it (T-2511): the place at once, the
        /// rest once it is loaded.
        private void PutRunnerBack() { PutRunnerBack(null, true); }

        /// `then`: what goes on after it (a Go); `arm` false: that arms, not this.
        private void PutRunnerBack(System.Action then, bool arm)
        {
            _hudNext.Clear();   // of a WATCH that came to nothing
            if (!_placeKept) { if (then != null) then(); return; }
            _placeKept = false;
            SavestateFile own = OwnGoesBack ? _own : null;
            _own = null;
            _startLoaded = false;
            if (own != null && Ctx.Player.Found && !PlayerRef.AtTitleScreen && !Ctx.Run.Active)
            {
                PracticeModule.Place at = _before;
                at.Hands = null;
                Ctx.Log.LogInfo("Replay camera: put back " + _practice.PutBack(at) + "; their own game next.");
                GiveBack(own, delegate { PutBackWhole(arm); if (then != null) then(); });
                return;
            }
            PutBackWhole(arm);
            if (then != null) then();
        }

        private void PutBackWhole(bool arm)
        {
            if (!Ctx.Player.Found || PlayerRef.AtTitleScreen || Ctx.Run.Active)
            {
                Ctx.Log.LogInfo("Replay camera: not put back - " + (Ctx.Run.Active ? "run mode" : "no player") + ".");
                return;
            }
            // The cave switch below is read next frame, with the camera already
            // off: the timer drops events a little longer.
            _quietUntil = Time.frameCount + 2;
            if (_fromTitle) { StayAtStart(); return; }
            // The watcher's item counts go back between the start's hands put away and theirs filled
            // (an item in the hand reads 0 in the bag's list; T-1350). The start's logs are dropped
            // there too (Equip reads HasLogs), the watcher's lifted once the hands are filled, then the
            // weapon the logs had put away is remembered again (T-1351).
            Func<bool, string> bag;
            Func<string> logs;
            BagSteps(TakeItems(), TakeRemembered(), out bag, out logs);
            Ctx.Log.LogInfo("Replay camera: put back " + _practice.PutBack(_before, bag, logs) + ".");
            if (_statsBefore.Has) Ctx.Log.LogInfo("Replay camera: stats as before - " + _statsBefore.RestoreStats() + ".");
            _statsBefore.Forget();
            LampBack();
            if (!arm) { _armedBefore = null; _spotBefore = null; return; }
            ArmAgain();
            ShowSpotAgain();
            PrimeAgain();
        }

        /// The `cavelight` lamp from WATCH, wherever the watcher's bag comes back: the start's load took it,
        /// and their own game's load did too if one came back (T-2517).
        private void LampBack()
        {
            GameConsoleModule console = _lampBefore ? Host.Find<GameConsoleModule>() : null;
            _lampBefore = false;
            if (console != null) console.LampAgain();
        }

        /// The two steps of giving the watcher's bag back around HandsBack (null when no items were
        /// taken): the counts, upgrades and the start's extra logs before the hands are filled, the
        /// watcher's logs and the hands' memory after.
        private void BagSteps(PlayerKeep items, List<string> remembered, out Func<bool, string> bag, out Func<string> logs)
        {
            _itemsReturning = items;
            _rememberedReturning = remembered;
            bag = items == null ? null : (Func<bool, string>)delegate(bool toEquip)
            {
                string down = items.LogsDown(toEquip);
                string counts = items.RestoreItems();
                LoadStep.BagReplaced();   // the start's load may still be setting its bag up (T-2510)
                return down.Length > 0 ? counts + ", " + down : counts;
            };
            logs = items == null ? null : (Func<string>)delegate
            {
                string up = items.LogsUp(), meat = items.MeatAgain();
                if (meat.Length > 0) up = up.Length > 0 ? up + ", " + meat : meat;
                // Whenever logs are carried again, lifted now or kept from the start: never with every
                // Lift refused (the weapon would wait on a drop that cannot come).
                if (remembered == null || remembered.Count == 0 || !items.CarriesTakenLogs()) return up;
                string set = _practice.RememberHands(remembered) + " remembered hand(s) set back";
                return up.Length > 0 ? up + ", " + set : set;
            };
        }

        /// A Full load start left the level and the timer let its spot go (LeaveLevel): the runner
        /// is back where they stood, so the timer shows that spot again as it was, nothing armed
        /// (T-1284; the author wants WATCH to leave things as they stood). An armed spot came back
        /// through ArmAgain already.
        private void ShowSpotAgain()
        {
            Segment s = _spotBefore;
            _spotBefore = null;
            if (s == null || _timer.Segment != null) return;
            if (_timer.ShowSpotAgain(s)) Ctx.Log.LogInfo("Replay camera: the timer shows '" + s.Id + "' again (a Full load had let it go).");
        }

        /// Loaded from the title for the replay: no place to go back to, so the
        /// runner ends at the spot's start as a RESTART from the title leaves it,
        /// teleported and armed (the wait for the first input where the start is
        /// that). Arming starts no run: the start has not been crossed, and no
        /// run spot comes here (refused at the title).
        private void StayAtStart()
        {
            Segment s = _titleSpot;
            _titleSpot = null;
            if (s == null || !s.HasSpawn)
            {
                Ctx.Log.LogInfo("Replay camera: left where the start state puts you - " + (s == null ? "the spot is not here" : "no spawn point") + ".");
                return;
            }
            if (!_practice.CaveNow().Same(_titleCave)) _practice.SwitchCave(_titleCave);
            Ctx.Log.LogInfo("Replay camera: at the start of '" + s.Id + "' - loaded from the title screen, no place to go back to.");
            _ownRestore = true;   // this placement is the replay's own: nothing to leave
            // Always the full placement (cave, area, death, rope and ride clean-ups), as the
            // in-game put-back does: the replay may have switched caves or loaded the lab.
            try { _practice.ArriveAsRestart(s, true); }
            finally { _ownRestore = false; }
        }

        /// The spot stayed armed on the first input while a replay was watched: its keys spent that
        /// input with the triggers off, so the next one counts again, a key held now too (T-1349).
        private void PrimeAgain()
        {
            if (Ctx.WorldEvents != null && _timer.ArmSource == ArmSource.Practice && WaitsForFirstInput) Ctx.WorldEvents.AwaitFirstInput();
        }

        /// Armed before WATCH: armed again as RESTART arms (PlaceAtSpot, and the
        /// wait for the first input where the start is that), without its
        /// teleport. Wherever they stood: an armed runner has not crossed the
        /// start yet, and arming takes where they are now as the start
        /// trigger's first look, so nothing fires from being put back.
        private void ArmAgain()
        {
            Segment s = _armedBefore;
            _armedBefore = null;
            if (s == null || (!Enabled && _armSourceBefore == ArmSource.Practice)) return;   // practice mode went off meanwhile
            if (_timer.PlaceAtSpot(s, _armSourceBefore, "replay ended")) BeginRestartHold("start", false);
        }

        /// A restart, a Go or a run start moves the runner itself: the replay ends where it is and a
        /// load on its way is dropped.
        private void LeaveReplayToTheRunner(string why) { LeaveReplayToTheRunner(why, false); }

        /// `bagBack`: the move loads nothing (a Go, a Go to, a restart to a spot with no start
        /// state), so a start WATCH loaded leaves the watcher's own bag to give back (T-1357).
        private void LeaveReplayToTheRunner(string why, bool bagBack)
        {
            if (_ownRestore) return;
            _bagBackOnStay = bagBack;
            _watchSeq++;
            _watchPending = false;
            _watchCancelled = false;
            if (_wallsWait)
            {
                _wallsWait = false;   // no camera when the cave comes in
                _worldFollows = false;
                Ctx.Notice.Clear(WallsLine);
                SetCamStatus("");
                Ctx.Log.LogInfo("Replay camera: not started - " + why + " while the cave came in.");
                StatsBack(ReplayEnd.Stay, false);   // the loaded start's stats, as with the camera on (T-1349)
            }
            EndReplayCamera(why, ReplayEnd.Stay);
            _bagBackOnStay = false;
            _placeKept = false;
            _own = null;
        }

        private PlayerKeep TakeItems() { return _statsBefore.ItemsOnly(); }

        private List<string> TakeRemembered()
        {
            List<string> r = _rememberedBefore;
            _rememberedBefore = null;
            return r;
        }

        // A restart that restores a start leaves the replay before its restore: the watcher's own bag
        // is held until its placement, given back there if the restore failed (I-0614).
        private PlayerKeep _heldItems;
        private List<int> _heldHands;
        private List<string> _heldRemembered;
        private int _heldFailures;
        private bool _bagHeld;

        private void OnRestartDuringReplay()
        {
            DropHeldBag();
            if (!_ownRestore && _placeKept && !_fromTitle && (_camOn || _wallsWait))
            {
                _heldItems = TakeItems();
                _heldHands = _before.Hands;
                _heldRemembered = TakeRemembered();
                _heldFailures = _practice.StartsNotRestored;
                _heldOwn = OwnGoesBack ? _own : null;
                _bagHeld = true;
            }
            LeaveReplayToTheRunner("a restart");
        }

        private void DropHeldBag() { _bagHeld = false; _heldOwn = null; _heldItems = null; _heldHands = null; _heldRemembered = null; }

        /// At the placement after such a restart: the held bag back where they stand when its start
        /// was not restored ("teleported only"), else dropped (the start's bag is the restart's).
        private void HeldBagAtPlacement()
        {
            if (!_bagHeld) return;
            _bagHeld = false;
            PlayerKeep items = _heldItems;
            List<int> hands = _heldHands;
            List<string> remembered = _heldRemembered;
            DropHeldBag();
            if (_practice.StartsNotRestored == _heldFailures) return;
            if (!Ctx.Player.Found || PlayerRef.AtTitleScreen || Ctx.Run.Active) return;
            LampBack();
            if (items == null && hands == null) return;
            Func<bool, string> bag;
            Func<string> logs;
            BagSteps(items, remembered, out bag, out logs);
            string now = _practice.HandsBack(hands, bag, logs);
            Ctx.Log.LogInfo("Replay camera: the start was not restored, the bag from WATCH back where they stand" + (now.Length > 0 ? " - " + now : "") + ".");
        }

        /// A quick load, a checkpoint or a savestate loaded under a replay that is on, or one waiting for
        /// its cave's walls (its own start is restored before the camera is) or for its start to load (a
        /// savestate or a death's reload over it, I-0379): the replay ends before the restore touches the
        /// world, and the runner stays where the load puts them (I-0375, I-0352).
        private void OnRestoreDuringReplay()
        {
            _ear.Return();
            PutBack("far cells", _farCells.Return);
            // A replay this restore ends: its parts first, as in EndReplayCamera (T-2275).
            if (_camOn && !_ownRestore && _partStage != null) PutBack("moving parts", _partStage.Clear);
            PutBack("far views", _farViews.Return);   // before the restore touches the world
            if (GivingBack) return;   // the replay's own (T-2511)
            // Also while WATCH waits for its cave's walls: its end would put back the place and stats from before the load (I-0494).
            bool loading = !_wallsWait && ReplayWorld.DropsLoad(WatchLoading, _ownRestore, RestoresBegun(), _watchRestores);
            if (!_camOn && !_wallsWait && !loading) return;
            try
            {
                if (loading && !_watchCancelled) CamRefused("A state was loaded.", "a state was loaded");
                LeaveReplayToTheRunner(NoticeRules.EndRestoring);
            }
            catch (System.Exception e)
            {
                // Never into the restore that called this. The WATCH place is the load's now.
                _placeKept = false;
                Ctx.Log.LogWarning("Replay camera: ending it for a restore failed: " + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
