using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The ghost with a body and the replay camera (docs/run-audit-and-
    // replays.md part 2: the "grenade camera" idea, first-person replays;
    // author, 2026-10-03: in game first, every trajectory variant, runners
    // say which helps).
    //
    // GHOST LOOK (Runs tab, `[Runs] GhostLook`): the comparison run's ghost
    // as the old marker or as a figure: the player's own model (T-0979,
    // PracticeRunModule.Figure). The facing is the run's recorded look (the
    // `l|` track) or, for older runs, the way it moved.
    //
    // REPLAY CAMERA (Experimental, practice; locked in run mode as
    // "replaycam"): plays the comparison run - or the recorder's last
    // one of the recordings (T-0344, PracticeRunModule.Recordings: no spot,
    // no practice mode needed) - back on its own clock (pause,
    // seek, 0.1x - 2x) and flies the game's own camera after the ghost -
    // through a second FreeCamBehaviour, the freecam's tested handling
    // (gotchas 56 / 58: no camera copied, none switched off; the gameplay
    // children parked on a stand-in, the look scripts paused). Views:
    //   PLAYER, first person: how every replay opens, at the recorded eye with the recorded look
    //                 (a run with no look track: where it moved, level)
    //   PLAYER, third person (scrolled out): centred on the ghost; the mouse turns it around them and
    //                 the wheel zooms, and past the closest is first person again; never by itself (Data/OrbitView)
    //   FREE CAM      the runner flies it on FLY's keys (Settings > KEYS;
    //                 by default W A S D, Q / E, Shift / Ctrl; the mouse
    //                 looks while the cursor is locked - RIGHT CLICK frees
    //                 it for the bar; T-0344, T-0776, T-0783)
    // (Two views, the author, 2026-12-22.)
    // The restart keys do nothing while it is on (HotkeyMap.HoldRestarts).
    // The player is held while it is on (HoldsPlayer: LockView + the game's
    // input map, gotcha 1). It ends on Esc, its key, the tab's button,
    // run mode, a new run starting, or the camera torn down by a load.
    // No timed run arms or starts while it is on (triggers are not read).
    // WATCH of a spot's run restores the spot's start first and puts the
    // runner back after (PracticeRunModule.ReplayWorld, T-0975).
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        public const string GhostMarker = "Marker";
        public const string GhostFigureLook = "Figure";
        private const float SeekStep = 1f, SeekStepShift = 5f, FrameStep = 1f / 30f;
        private const float CameraTextEvery = 0.1f;

        private ConfigEntry<string> _ghostLookCfg;

        // The replay's binds (T-0776, Settings > KEYS REPLAY), by Data/ReplayBar's constants;
        // the free view flies on FLY's. T-0783 (round 5, mock rp): the arrows step 5 s and
        // Shift + the arrows 1 s, V the next view, 1 / 2 / 3 SPLITS / INPUTS / ACTIONS, RIGHT
        // CLICK frees the cursor; the per-view keys (replay.chase .. replay.free) went. A
        // runner's stored binds keep loading.
        private readonly ModeKeys _replayKeys = new ModeKeys(
            new[]
            {
                "replay.pause", "replay.back", "replay.forward", "replay.back5", "replay.forward5", "replay.frameBack", "replay.frameForward",
                "replay.slower", "replay.faster", "replay.view", "replay.splits", "replay.inputs", "replay.actions", "replay.cursor",
            },
            new[]
            {
                KeyCode.None, KeyCode.LeftShift, KeyCode.LeftShift, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None,
                KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None,
            },
            new[]
            {
                KeyCode.Space, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Comma, KeyCode.Period,
                KeyCode.DownArrow, KeyCode.UpArrow, KeyCode.V, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Mouse1,
            },
            new[]
            {
                "Replay: play / pause", "Replay: back 1 s", "Replay: forward 1 s", "Replay: back 5 s", "Replay: forward 5 s",
                "Replay: back a frame", "Replay: forward a frame", "Replay: slower", "Replay: faster",
                "Replay: next view", "Replay: show / hide the splits", "Replay: show / hide the inputs", "Replay: show / hide the actions",
                "Replay: free / lock the cursor",
            });
        private readonly ModeKeys _replayFly = FlyKeys.Make();
        private FreeCamBehaviour _replayCam;
        private ScreenFxShow _screenFx;
        private PlayerLightsHide _lightsHide;
        private bool _camOn;
        private ReplayView _camView = ReplayView.FirstPerson;
        private readonly OrbitView _orbit = new OrbitView();   // PLAYER: first or third person, and third person's angle and zoom
        private readonly ReplayClock _clock = new ReplayClock();
        private Attempt _camSource;
        private CamPose _camPose;
        private bool _camSnap;
        private float _ghostYaw;
        private float _runView, _bookShare;   // the run's normal field of view (0 = not recorded); 1 = its book is open, eased
        private Attempt _viewOf;
        private int _viewFrame;
        private float _viewT;
        private float _nextCameraText;

        public override bool HoldsPlayer { get { return _camOn || _wallsWait || KeepingOwn; } }   // and while its cave comes in (T-1302), or a load just before it ends (T-2511)
        public override bool ModeOn { get { return _camOn || WatchOnItsWay || GivingBack; } }   // WATCH's load too: its Esc is the mode's (T-1143); and while the own game comes back: a pause menu would stop that
        public override bool ModeHidesHud { get { return false; } }   // SPLITS / INPUTS are the replay's own (T-0810)

        /// The replay bar's controls are clicked with the mouse (T-0369).
        /// (T-0783: only once RIGHT CLICK has freed the cursor; locked, the free view looks.)
        public override bool WantsMouse { get { return BarShowing && _cursorFree; } }

        private bool FigureLook { get { return _ghostLookCfg == null || _ghostLookCfg.Value != GhostMarker; } }

        /// The replay camera is on (the bridge reads this).
        public bool ReplayCameraOn { get { return _camOn; } }

        private void InitCamera(ModuleContext ctx)
        {
            _ghostLookCfg = ctx.Config.Bind("Runs", "GhostLook", GhostFigureLook,
                "The comparison run's ghost: Figure (the player's own model, moving as the run did) or Marker (the old post).");
            _replayCam = _lineHost.AddComponent<FreeCamBehaviour>();
            _lightsHide = _lineHost.AddComponent<PlayerLightsHide>();
            _replayCam.KeyHeld = _replayFly.HeldFn;
            _replayCam.Owner = "the replay camera";
            _replayCam.InputEnabled = false;
            InitReplayBar(ctx);
            _screenFx = _lineHost.AddComponent<ScreenFxShow>();
            _screenFx.Log = ctx.Log;
        }

        // --- on / off ----------------------------------------------------------------

        /// The replay camera on / off (its hotkey, the Runs tab, the bridge).
        public void ToggleReplayCamera()
        {
            if (_camOn) { EndReplayCamera("turned off"); return; }
            // The key never ends a run (T-1285: only the WATCH click does; a key hit by accident would cost one).
            _keyWatch = true;
            try { RequestReplay(false, _timer.Segment, null); }
            finally { _keyWatch = false; }
        }

        /// `take`: the recorder's last recording, else the comparison run.
        private void StartReplayCamera(bool take)
        {
            _camAskedTake = take;   // where its messages show
            if (Ctx.Run.Refuse("replaycam", "the replay camera")) { SetCamStatus(Ctx.Run.RefusedText("The replay camera")); return; }   // Refuse has its own notice
            if (take)
            {
                if (_take.State == RunRecorder.RunState.Running) { CamRefused("Recording - press Done first.", "recording, press Done first"); return; }
                if (_watchRun == null || _watchRun.Samples.Count < 2) { CamRefused("That recording has no path to play.", "that recording has no path"); return; }
            }
            else
            {
                if (_timer.Segment == null) { CamRefused("No timed segment - Go to one in the Practice tab first.", "no timed spot, go to one first"); return; }
                if (_timer.ReferenceAttempt == null || _timer.ReferenceAttempt.Samples.Count < 2) { CamRefused("No comparison run to watch - finish a run of this segment first (or pick another Compare to).", NoComparisonRun); return; }
            }
            WatchCost.Stage("the camera goes on");
            WatchCost.Lap("before the camera");
            CloseGameViews();
            if (!Ctx.Player.Found) { CamRefused("No player yet.", "no player yet"); return; }
            Camera cam = Camera.main;
            if (cam == null) { CamRefused("No main camera.", "no camera yet"); return; }
            WatchCost.Lap("inventory and book closed");
            // The game eases the body, with the camera on it, to where the start put the runner: there at
            // once, or it goes on under the replay's first pictures (T-2325).
            Vector3 drawn;
            float trailed = AnimReader.BodyPlace(out drawn) ? Vector3.Distance(drawn, Ctx.Player.Transform.position) : 0f;
            // Not in a run still going: WATCH may yet be refused below, and nothing has just moved them.
            if (_timer.Run.Recorder.State != RunRecorder.RunState.Running) Ctx.Bridge.SnapView();
            // The arms' copy is made before the camera is flown (its offset from the head is read off the live view camera).
            _watchTake = take;
            _armsFailed = false;
            DestroyArms();   // a fresh copy: what the player wears now
            _orbit.Forget();
            if (_camView == ReplayView.ThirdPerson) _camView = PlayerView;   // every replay opens in first person (or the free cam)
            if (_camView == ReplayView.FirstPerson || FigureLook) EnsureArms(Watched);
            WatchCost.Lap("the arms' copy");
            if (!_replayCam.Begin(cam))
            {
                _watchTake = false;
                DestroyArms();
                CamRefused("Replay camera: " + _replayCam.LastReport + " - switch it off first.", NoticeRules.Grey(_replayCam.LastReport) + ", switch it off first");
                return;
            }
            // Nothing else refused: a run going is ended now (T-1285), never before a refusal.
            if (!EndRunForWatch())
            {
                _replayCam.End();
                _watchTake = false;
                DestroyArms();
                CamRefused("A run is going - finish or abort it first.", "a run is going, finish or abort it first");
                return;
            }
            _replayCam.InputEnabled = false;

            Attempt src = Watched;
            _camOn = true;
            KeepStatsInPlace();
            _camRestores = ReplayEnemies.Restores;
            _camSource = src;
            _clock.Start(ReplayCamera.EndOf(src), 0f);
            // Making the copies below is a long frame (213 ms for 22, PC 2026-12-22), and the frame
            // after it reports that length: the clock waits both out, or the replay began 0.1 to 0.2 s in.
            _clockRunsFrom = Time.frameCount + 2;
            _ghostYaw = ReplayCamera.HeadingAt(src, 0f, 0f);
            _camSnap = true;
            _nextCameraText = 0f;
            _timer.MarkSplitsDirty();
            Ctx.Practice.Mark("replay camera");
            StartReplayKeys(src);   // the input overlay plays the run's keys
            WatchCost.Lap("camera and keys");
            StartReplayActors(src);
            WatchCost.Lap("enemies and animals");
            StartReplaySky(src);
            WatchCost.Lap("the world, the rest");
            WorldPace.Settle();   // the start's last pieces come in on game time
            StartReplayProps(src);
            WatchCost.Lap("sounds");
            SetCamStatus("");
            Ctx.Log.LogInfo("Replay camera: on - " + (take ? "the recording" : "'" + _timer.Segment.Id + "' comparison run") + " of " + _clock.Duration.ToString("0.00") + " s, " +
                            src.Looks.Count + " look sample(s), " + (src.BodyLag != null ? src.BodyLag.Keys.Count : 0) + " body place(s), " + (src.Screen != null ? src.Screen.Keys.Count : 0) + " screen change(s), " + src.Samples.Count + " position(s), view " +
                            ReplayCamera.Label(_camView) + ". " + _replayCam.LastReport + "; the runner's body was " + trailed.ToString("0.00") + " m from the runner.");
            _cursorFree = false;   // locked: the key row names RIGHT CLICK CURSOR (T-0783)
            ResetBarTuck();
            // WATCH takes the screen as the zone editor does: the window and the pause menu under it close,
            // so no Esc is needed to see the replay, and that Esc no longer ends it (T-0976 / T-0978,
            // author QA 2026-12-19 #7 / #12). Esc then belongs to the replay (ESC DONE).
            if (Host != null && Host.AnyPanelOpen())
            {
                Host.CloseAllToGame();
                Ctx.Log.LogInfo("Replay camera: the overlay closed to the game.");
            }
            // The pause menu alone (the finish screen's WATCH pressed in it): a start state's restore
            // closed it already, a replay in the world as it is did not (T-1295).
            if (MenuClose.PauseMenuOpen()) Ctx.Log.LogInfo("Replay camera: " + MenuClose.IfOpen() + ".");
            WatchCost.Lap("windows closed");
            TickReplayCamera();
            WatchCost.Playing();
        }

        private void EndReplayCamera(string why) { EndReplayCamera(why, ReplayEnd.PutBack); }

        private void EndReplayCamera(string why, ReplayEnd end)
        {
            if (!_camOn) return;
            _camOn = false;
            WatchCost.Left();
            PutBack("run's sounds", HushRun);   // before the game's sound is let go: held ones would sound on for a moment
            WorldPace.Release();   // what follows may wait in game time
            bool loaded = !_replayCam.Active || ReplayEnemies.Restores != _camRestores;
            _worldFollows = false;
            _watchTake = false;
            GameActions.ReplayHeld = null;
            GameActions.ReplayPressed = null;
            _barScrub = false;
            _replayCam.InputEnabled = false;
            _replayCam.LookOff = false;
            _cursorFree = false;
            // Each by itself (PutBack): nothing tries again once the camera is off, so one that fails must not
            // keep the enemies, the body or his health from coming back (T-1360).
            PutBack("camera", _replayCam.End);
            // Before the zones go: a suitcase's lid is shut as the pool takes it (game-notes), and put back after that a lid the
            // watcher had open would be open wherever the pool puts it up next (T-2275).
            if (_partStage != null) PutBack("moving parts", _partStage.Clear);
            PutBack("far views", EndFarViews);
            PutBack("runner's body", PlayerBodyHide.Show);   // every way out, before a frame of play
            PutBack("runner's lights", _lightsHide.Show);    // and before a new copy is made of him (WATCH pressed again, in OnGUI)
            _runnerHidLogged = false;
            PutBack("bottom-left lines", GameHudLines.Show);
            if (_dialShow != null) PutBack("dial's place", _dialShow.Unlift);   // exactly where the game had it (T-2652)
            PutBack("key prompts", PromptStage.ShowGame);
            PutBack("held sounds", HeldSounds.Release);
            if (Ctx.Replay != null) Ctx.Replay.On = false;
            PutBack("figure", HideFigure);   // kept for the next run while it is wanted (WarmFigure)
            PutBack("enemies", EndReplayActors);
            EndReplaySky();
            PutBack("props", EndReplayProps);
            PutBack("copies", ActorReplica.Forget);   // materials can unload with a scene, also after a run with bodies alone
            _orbit.Forget();
            if (_camView == ReplayView.ThirdPerson) _camView = PlayerView;   // as the next one opens: Views > REPLAY's preview
            _camSource = null;
            _timer.MarkSplitsDirty();   // the panel and the timer go back to the live run
            string unasked = NoticeRules.ReplayEndedWhy(why);
            if (unasked != null) Ctx.Notice.Show(NoticeKind.Happened, "REPLAY ENDED", unasked);
            Ctx.Log.LogInfo("Replay camera: off - " + why + ", at " + _clock.T.ToString("0.00") + " s; view put right before drawing by " + _replayCam.Farthest.ToString("0.00") + " m at most.");
            PutBack("runner's health", delegate { StatsBack(end, loaded); });
            if (end == ReplayEnd.PutBack) { PutBack("runner", PutRunnerBackThen); PutBack("trees where they stand", _farCells.DrawNow); PutBack("armed spot", PrimeAgain); }
            else if (end == ReplayEnd.Stay) _placeKept = false;
            LetBodyGo(end == ReplayEnd.PutBack);
        }

        private const string NoComparisonRun = "no comparison run, finish one of this spot first";
        private bool _camCallerShows;   // WATCH on an attempt: its caller shows the returned words itself

        /// A replay that did not start: its words for the caller (WATCH on an attempt), else a notice
        /// (the replay key has no row on screen, and a start that loads answers after the click).
        private void CamRefused(string status, string grey)
        {
            SetCamStatus(status);
            Ctx.Log.LogInfo("Replay camera: not started - " + grey + ".");
            if (!_camCallerShows) Ctx.Notice.Show(NoticeKind.NotDone, "REPLAY NOT STARTED", grey);
        }

        /// The recorder's line (the recordings and the attempts' WATCH); the comparison run has none.
        private void SetCamStatus(string text)
        {
            if (_camAskedTake && text != _takeStatus.text) _takeStatus.text = text;
        }

        /// What PLAYER shows now.
        private ReplayView PlayerView { get { return _orbit.Inside ? ReplayView.FirstPerson : ReplayView.ThirdPerson; } }

        private void SetView(ReplayView v)
        {
            if (v == _camView) return;
            _camView = v;
            _camSnap = true;
            _replayCam.Upright();   // the free view starts level, whatever shook the runner
            Ctx.Log.LogInfo("Replay camera: view " + ReplayCamera.Label(v) + ".");
        }

        // --- every frame while on ------------------------------------------------------

        /// From Tick while the camera is on (instead of the run's triggers).
        private void TickReplayCamera()
        {
            if (!_camOn) return;
            WatchCost.From();
            if (!_replayCam.Active) { EndReplayCamera(NoticeRules.EndCameraChanged, ReplayEnd.Stay); return; }
            // A restore under the replay ends it as it begins (OnRestoreDuringReplay); this is the
            // same end for one that got past that: no cave switch after it, no way back to the
            // WATCH place, the spot and the hands as the load left them (I-0375, I-0352).
            if (ReplayEnemies.Restores != _camRestores) { LeaveReplayToTheRunner(NoticeRules.EndRestored); return; }
            if (!_watchTake && !Enabled) { EndReplayCamera("practice mode off"); return; }
            if (Ctx.Run.Active && Ctx.Run.Locks("replaycam")) { EndReplayCamera("run mode", ReplayEnd.Stay); return; }
            if (_timer.Run.Recorder.State == RunRecorder.RunState.Running) { EndReplayCamera(NoticeRules.EndRunStarted, ReplayEnd.Stay); return; }
            if (!Ctx.Player.Found) { EndReplayCamera(NoticeRules.EndNoPlayer, ReplayEnd.Stay); return; }
            if (!_watchTake && _timer.Segment == null) { EndReplayCamera(NoticeRules.EndNoPlayer); return; }
            Attempt src = Watched;
            if (src == null || src.Samples.Count < 2) { EndReplayCamera(_watchTake ? NoticeRules.EndNoRecording : NoticeRules.EndNoComparison); return; }
            if (!ReferenceEquals(_camSource, src))
            {
                // Compare to changed: the new run, from the same time.
                _camSource = src;
                _clock.Switch(ReplayCamera.EndOf(src));
                _clockRunsFrom = Time.frameCount + 2;   // new copies: the same long frame as at the start
                _camSnap = true;
                WatchCost.From();
                StartReplayKeys(src);
                StartReplayActors(src);
                StartReplaySky(src);
                StartReplayProps(src);
            }

            // The game's own actions do nothing while the replay shows (T-1102); not under the
            // pause menu, whose buttons the game reads the same way.
            if (!MenuClose.PauseMenuOpen()) ReplayButtons.Hold(Ctx.Log, OverlayPlugin.PluginGuid);
            else DrawTarget.CoveredFrame = Time.frameCount;   // nothing of ours in the world under it (T-2030)

            if (Host != null) Host.Hotkeys.HoldRestarts();
            bool panel = Host != null && Host.AnyPanelOpen();
            bool free = _camView == ReplayView.Free;
            if (!panel)
            {
                if (Host.ModeEscDown()) { EndReplayCamera("Esc"); return; }
                // The replay owns its keys while it plays, and flying's in the free view (Data/KeyModes).
                if (Host != null)
                {
                    Host.Hotkeys.HoldMode(KeyModes.Replay);
                    if (free) Host.Hotkeys.HoldMode(KeyModes.Fly);
                }
                ReadCameraKeys();
                free = _camView == ReplayView.Free;
                if (!free) ReadOrbit();
            }
            // The free view flies on the runner's keys - not while the window takes them.
            _replayCam.InputEnabled = free && !panel;
            _replayCam.LookOff = _cursorFree;   // the mouse looks only while the cursor is locked
            PublishReplayShow();
            LiftDial();

            float dt = Time.frameCount < _clockRunsFrom ? 0f : Time.unscaledDeltaTime;
            if (!BarShowing) _barScrub = false;   // hidden mid-drag: never leave the clock held
            // Held still while the playhead is dragged. Any other way the clock moved is a jump (Data/PropPlay).
            float played = _barScrub ? 0f : _clock.Advance(dt);
            // The world stands with the replay and runs at its speed (T-1216).
            bool stands = _clock.Paused || _barScrub;
            WorldPace.Hold(stands, _clock.Speed, stands && _lightBehind || _savestates != null && (_savestates.Busy || _savestates.Settling), Ctx.Log);
            if (src.Keys != null)
            {
                if (GameActions.ReplayHeld == null) StartReplayKeys(src);   // the actions were not read yet
                _keysCache.Seek(src.Keys, _clock.T);   // every frame: the input overlay reads it
            }
            WatchCost.Lap("keys and clock held");
            HoldUnharmed();
            FollowWorld(src);
            WatchCost.Lap("caves and lab as in the run");
            HideRunner();
            if (GameHudLines.Hide()) Ctx.Log.LogInfo("Replay camera: the game's bottom-left lines off screen.");
            HeldSounds.Hold(Ctx.Player.Transform, Ctx.Log);
            if (PromptStage.HideGame()) Ctx.Log.LogInfo("Replay camera: the game's own key prompts hidden.");

            WatchCost.Lap("the player hidden");

            GhostPose g;
            if (!ReplayCamera.PoseAt(src, _clock.T, _ghostYaw, out g)) return;
            _ghostYaw = g.Yaw;

            CamPose target;
            float rate;
            // The runner's own screen in the first person; the others are nobody's eyes: clear, the watcher's own effects too.
            ScreenFxState screen = _camView == ReplayView.FirstPerson && src.Screen != null ? src.Screen.At(_clock.T) : default(ScreenFxState);
            switch (_camView)
            {
                case ReplayView.FirstPerson:
                    target = ReplayCamera.FirstPerson(g);
                    rate = g.HasLook ? 0f : 8f;   // a recorded look as it was; a heading turns smoothly
                    if (TickArms(g, screen, ref target)) rate = 0f;
                    break;
                case ReplayView.ThirdPerson:
                    target = _orbit.Around(g);
                    rate = 0f;   // with the ghost, never behind it
                    break;
                default:
                    target = _camPose;   // the runner flies it (FreeCamBehaviour)
                    rate = 0f;
                    break;
            }

            if (!free)
            {
                _camPose = _camSnap ? target : ReplayCamera.Smooth(_camPose, target, rate, dt);
                _replayCam.Place(_camPose.Position, _camPose.Pitch, _camPose.Yaw, screen.Roll);
            }
            _camSnap = false;
            _screenFx.Show(_replayCam.Camera, screen, ViewNow(src, screen));
            WatchCost.Lap("camera and arms placed");
            LendFarViews(ReplayCamera.PositionAt(src.Samples, _clock.T));
            WatchCost.Lap("far views");

            TickReplayActors(src, _clock.T);
            WatchCost.Lap("enemies and animals shown");
            TickReplaySky(src, _clock.T);
            TickReplayProps(src, _clock.T, played);
            // At its end nothing goes on from here: PLAY begins anew, and would let the held rests out first.
            bool over = _clock.AtEnd && WorldPace.Silent;
            if (over && !_endHushed) HushRun();
            _endHushed = over;
            WatchCost.Lap("sounds shown");
            UpdateLines();
            UpdateReplay();
            WatchCost.Lap("run lines");
            RefreshCameraText();
            WatchCost.Lap("the bar");
        }

        // As the run zoomed, on top of the watcher's own field of view (Data/ScreenFxTrack.ViewFor); 0 = as it is.
        private float ViewNow(Attempt src, ScreenFxState screen)
        {
            // Eased only while this view plays on: not after another view, a jump or a new WATCH.
            float went = Mathf.Abs(_clock.T - _viewT);
            bool cut = _viewFrame != Time.frameCount - 1 || went > 0.25f;
            _viewFrame = Time.frameCount;
            _viewT = _clock.T;
            bool first = !ReferenceEquals(_viewOf, src);
            if (first)
            {
                _viewOf = src;
                _runView = src.Screen != null ? src.Screen.NormalView(_clock.Duration, src.Menus) : 0f;
            }
            if (screen.View <= 0f || _runView <= 0f) { _viewFrame = 0; return 0f; }
            float book = src.Menus != null && src.Menus.ValueAt(MenuTrack.View, _clock.T) == "Book" ? 1f : 0f;
            _bookShare = first || cut ? book : Mathf.MoveTowards(_bookShare, book, went * 4f);
            return ScreenFxTrack.ViewFor(_screenFx.OwnView(_replayCam.Camera), _runView, screen.View, src.Screen.AboutBook(_clock.T, _runView, src.Menus), _bookShare);
        }

        private DeathModule _deaths;
        private Noclip _air;   // its hold on the breath alone, never a flight
        private int _airFrame = -1000;

        /// While a load runs or a held start waits for the first move: harm alone, the air is the load's to set.
        private void HoldUnharmedInLoad()
        {
            if (_deaths == null && Host != null) _deaths = Host.Find<DeathModule>();
            if (_deaths != null) _deaths.HoldUnharmedInLoad();
        }

        /// Nobody watching gets hurt (T-1100): noclip's hold, asked every frame the camera is on. No
        /// god mode, whose Update refills health; it lapses when the asking stops, however the replay ended.
        private void HoldUnharmed()
        {
            if (_deaths == null && Host != null) _deaths = Host.Find<DeathModule>();
            if (_deaths != null) _deaths.HoldUnharmed();
            // From what he has in the first frame asked, the wait for a cave's walls included: like the
            // hold above it lapses when the asking stops, and the next replay reads his air afresh.
            if (_air == null) _air = new Noclip(Ctx.Bridge, Ctx.Log);
            _air.KeepAir(Time.frameCount - _airFrame > 1);
            _airFrame = Time.frameCount;
        }

        private bool _runnerHidLogged;

        /// The runner's own body stands where the restore left it: not drawn while the camera is on.
        private void HideRunner()
        {
            Transform keep = _replayCam.Camera != null ? _replayCam.Camera.transform : null;
            int n = PlayerBodyHide.Hide(keep);
            _lightsHide.Hide(keep);
            if (n == 0 || _runnerHidLogged) return;
            _runnerHidLogged = true;
            Ctx.Log.LogInfo("Replay camera: the runner's body hidden, " + n + " renderer(s).");
        }

        private void ReadCameraKeys()
        {
            // A pair (Shift + Left: 1 s) wins over the single key on it (Data/KeyChord).
            ModeKeys k = _replayKeys;
            // Any of the bar's keys brings the bar back up (T-1601), and acts as always.
            for (int i = 0; i < ReplayBar.KeyCount; i++)
                if (k.Pressed(i)) { TouchBar(); break; }
            if (k.Pressed(ReplayBar.Pause))
            {
                if (_clock.AtEnd) _camSnap = true;   // from the start: cut there, no glide back
                _clock.TogglePause();
            }
            if (k.Pressed(ReplayBar.Back)) BarStep(-SeekStep);
            if (k.Pressed(ReplayBar.Forward)) BarStep(SeekStep);
            if (k.Pressed(ReplayBar.Back5)) BarStep(-SeekStepShift);
            if (k.Pressed(ReplayBar.Forward5)) BarStep(SeekStepShift);
            // a frame: pauses first (round 5: ", ." FRAME)
            bool fb = k.Pressed(ReplayBar.FrameBack), ff = k.Pressed(ReplayBar.FrameForward);
            if (fb || ff)
            {
                if (!_clock.Paused) _clock.TogglePause();
                _clock.Seek(fb ? -FrameStep : FrameStep);
            }
            if (k.Pressed(ReplayBar.Faster)) _clock.Faster();
            if (k.Pressed(ReplayBar.Slower)) _clock.Slower();
            if (k.Pressed(ReplayBar.View)) SetCameraWord(ReplayBar.NextWord(CameraNow(), ReplayBar.ViewWords.Length));
            if (k.Pressed(ReplayBar.Splits)) ToggleShow(0);
            if (k.Pressed(ReplayBar.Inputs)) ToggleShow(1);
            if (k.Pressed(ReplayBar.Actions)) ToggleShow(2);
            if (k.Pressed(ReplayBar.Cursor)) ToggleCursor();
        }

        // The player view: the wheel moves it in and out; in third person the mouse turns it while
        // the cursor is locked, as in the free cam.
        private void ReadOrbit()
        {
            const float look = FreeCamBehaviour.LookSensitivity;
            if (!_cursorFree && !_orbit.Inside) _orbit.Turn(Input.GetAxis("Mouse X") * look, Input.GetAxis("Mouse Y") * look);
            if (_orbit.Wheel(Input.mouseScrollDelta.y)) SetView(PlayerView);
        }

        // Throttled text for the replay bar (never built in OnGUI). No HUD line: the bar shows
        // the view, the time and the speed (T-0970, docs/ux.md 23b: each fact on screen once).
        private void RefreshCameraText()
        {
            if (Time.unscaledTime < _nextCameraText) return;
            _nextCameraText = Time.unscaledTime + CameraTextEvery;
            Attempt src = Watched;
            RefreshBarText(src);
            if (src != null)
            {
                _barStats.text = _valuesCache.Get(src, _clock.T, _valuesChosen, _valuesVersion, NamesVersion(), _itemNameFn);
                _barKeys.text = src.Keys != null ? _keysCache.Text(src.Keys, _clock.T, _keyLabelFn) : "";
            }
        }

        // --- the ghost's figure (UpdateLines) --------------------------------------------

        /// The Map tab (Modules/MapModule): the segment being timed - reads only.
        public Segment TimedSegment { get { return _timer.Segment; } }

        /// The ghost at `t`: the player's model when the look is Figure (its
        /// wire figure in RunLineBehaviour when there is no copy), else the
        /// marker. Hidden in first person (the camera is inside it).
        private void SetGhost(float t, Vector3 position, bool exact)
        {
            GhostPose g;
            bool pose = ReplayCamera.PoseAt(Watched, t, _ghostYaw, out g);
            if (pose) _ghostYaw = g.Yaw;
            _lines.GhostPosition = exact && pose ? g.P : position;
            Vector3 body = _lines.GhostPosition + g.Lag;   // the figure stands where the run drew it, the marker where the player was
            bool inside = _camOn && _camView == ReplayView.FirstPerson;   // the camera is the ghost: TickArms has the copy
            if (inside) _figureShown = true;
            else if (FigureLook && pose) _figureShown = ShowFigure(Watched, t, body, g.Yaw, g.Pitch);
            _lines.HasGhost = !_figureShown;
            _lines.DrawFigure = FigureLook && pose && !_figureShown;
            _lines.FigureCount = _lines.DrawFigure
                ? GhostFigure.Build(body - new Vector3(0f, GhostBody.FeetBelow, 0f), g.Yaw, g.Pitch, ReplayCamera.FigureHeight(g), _lines.FigureVerts)
                : 0;
        }

    }
}
