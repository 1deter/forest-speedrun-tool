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
    // as the old marker or as a figure (Data/GhostFigure: capsule body,
    // head, an arrow out of the chest along where it faced, a gaze line
    // along where it looked). The facing is the run's recorded look (the
    // `l|` track, recorded with every position sample since this version)
    // or, for older runs, the way it moved.
    //
    // REPLAY CAMERA (Experimental, practice; locked in run mode as
    // "replaycam"): plays the comparison run - or the recorder's last
    // one of the recordings (T-0344, PracticeRunModule.Recordings: no spot,
    // no practice mode needed) - back on its own clock (pause,
    // seek, 0.1x - 2x) and flies the game's own camera after the ghost -
    // through a second FreeCamBehaviour, the freecam's tested handling
    // (gotchas 56 / 58: no camera copied, none switched off; the gameplay
    // children parked on a stand-in, the look scripts paused). Views:
    //   chase         behind and above, smoothed
    //   first person  at the recorded eye with the recorded look (a run
    //                 with no look track: where it moved, level)
    //   trajectory    side-on, framing the next 4 / last 2 s of the path,
    //                 the framed stretch drawn white - for boosts / ziplines
    //   free          the runner flies it on FLY's keys (Settings > KEYS;
    //                 by default W A S D, Q / E, Shift / Ctrl; the mouse
    //                 looks while the cursor is locked - RIGHT CLICK frees
    //                 it for the bar; T-0344, T-0776, T-0783)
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
                "replay.slower", "replay.faster", "replay.view", "replay.splits", "replay.inputs", "replay.actions", "replay.cursor", "replay.restart",
            },
            new[]
            {
                KeyCode.None, KeyCode.LeftShift, KeyCode.LeftShift, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None,
                KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None,
            },
            new[]
            {
                KeyCode.Space, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Comma, KeyCode.Period,
                KeyCode.DownArrow, KeyCode.UpArrow, KeyCode.V, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Mouse1, KeyCode.R,
            },
            new[]
            {
                "Replay: play / pause", "Replay: back 1 s", "Replay: forward 1 s", "Replay: back 5 s", "Replay: forward 5 s",
                "Replay: back a frame", "Replay: forward a frame", "Replay: slower", "Replay: faster",
                "Replay: next view", "Replay: show / hide the splits", "Replay: show / hide the inputs", "Replay: show / hide the actions",
                "Replay: free / lock the cursor", "Replay: from the start",
            });
        private readonly ModeKeys _replayFly = FlyKeys.Make();
        private FreeCamBehaviour _replayCam;
        private bool _camOn;
        private ReplayView _camView = ReplayView.Chase;
        private readonly ReplayClock _clock = new ReplayClock();
        private Attempt _camSource;
        private CamPose _camPose;
        private bool _camSnap;
        private float _ghostYaw;
        private float _nextCameraText;

        // First-person arms (T-0387): a copy of the player's body posed from the run's recorded animator state.
        private AnimReader _animReader;
        private ArmsReplica _arms;
        private Attempt _armsFor;
        private bool _armsFailed;
        private int[] _armsHashes = new int[0];
        private AnimLayerState[] _poseLayers = new AnimLayerState[0];
        private float[] _poseFloats = new float[0];
        private int _armsHeldIdx = -2;
        private static readonly int[] NoHeld = new int[0];
        private readonly GUIContent _armsFailText = new GUIContent("");
        private static readonly GUIContent ArmsRecordedText = new GUIContent("First person: arms recorded - the replay shows the runner's own arms and held item.");
        private static readonly GUIContent ArmsOlderText = new GUIContent("First person: arms not recorded (an older run) - the view shows where the runner looked, no arms.");

        private readonly GUIContent _camStatusText = new GUIContent("");
        private readonly GUIContent _camTimeText = new GUIContent("");
        private string _camHud = "";
        // What follows the replay time in the HUD: " / duration  x1 paused" -
        // rebuilt when the duration, speed or play state moves, not every refresh.
        private string _camTail = "";
        private float _camTailDuration = -1f;
        private int _camTailSpeed = -1;
        private bool _camTailPaused, _camTailAtEnd;

        private static readonly GUIContent CameraHeading = new GUIContent(
            "Replay camera - Experimental, a practice view (it holds you still while it plays):");
        // The help names the bound keys (T-0776): built with the bar's key line (SyncBarHint), on a change.
        private readonly GUIContent _cameraHelp = new GUIContent("");

        public override bool HoldsPlayer { get { return _camOn; } }
        public override bool ModeOn { get { return _camOn; } }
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
                "The comparison run's ghost: Figure (a body facing where the run looked) or Marker (the old post).");
            _replayCam = _lineHost.AddComponent<FreeCamBehaviour>();
            _replayCam.KeyHeld = _replayFly.HeldFn;
            _replayCam.Owner = "the replay camera";
            _replayCam.InputEnabled = false;
            InitReplayBar(ctx);
            _timer.Run.Recorder.LookSource = ReadLook;
            _animReader = new AnimReader(ctx.Inventory);
            _timer.Run.Recorder.AnimSource = ReadAnim;
        }

        /// The arms' animator state read while a run records (the `ak|` /
        /// `af|` / `ay|` / `ah|` track): the layers every frame, the rest
        /// with the position (`floats`).
        private bool ReadAnim(AnimSnapshot snap, bool floats)
        {
            if (!Ctx.Player.Found) return false;
            return _animReader.Read(snap, Ctx.Player.Transform, floats);
        }

        /// The look sampled with each position (the run's `l|` track): the
        /// view camera's angles and height above the player. None while the
        /// view is flown away (freecam, the replay camera).
        private bool ReadLook(out float yaw, out float pitch, out float eye)
        {
            yaw = 0f; pitch = 0f; eye = 0f;
            if (DrawTarget.FreeCam != null || !Ctx.Player.Found) return false;
            Camera cam = DrawTarget.View();
            if (cam == null) return false;
            Transform t = cam.transform;
            Vector3 e = t.eulerAngles;
            yaw = ReplayCamera.Wrap180(e.y);
            pitch = ReplayCamera.Wrap180(e.x);
            eye = t.position.y - Ctx.Player.Transform.position.y;
            return true;
        }

        // --- on / off ----------------------------------------------------------------

        /// The replay camera on / off (its hotkey, the Runs tab, the bridge).
        public void ToggleReplayCamera()
        {
            if (_camOn) { EndReplayCamera("turned off"); return; }
            RequestReplay(false, _timer.Segment, null);
        }

        /// `take`: the recorder's last recording, else the comparison run.
        private void StartReplayCamera(bool take)
        {
            _camAskedTake = take;   // where its messages show
            if (Ctx.Run.Refuse("replaycam", "the replay camera")) { SetCamStatus(Ctx.Run.RefusedText("The replay camera")); return; }
            if (_timer.Run.Recorder.State == RunRecorder.RunState.Running) { CamRefused("A run is going - finish or abort it first.", "a run is going, finish or abort it first"); return; }
            if (take)
            {
                if (_take.State == RunRecorder.RunState.Running) { SetCamStatus("Recording - press Done first."); return; }
                if (_watchRun == null || _watchRun.Samples.Count < 2) { SetCamStatus("That recording has no path to play."); return; }
            }
            else
            {
                if (_timer.Segment == null) { CamRefused("No timed segment - Go to one in the Practice tab first.", "no timed spot, go to one first"); return; }
                if (_timer.ReferenceAttempt == null || _timer.ReferenceAttempt.Samples.Count < 2) { CamRefused("No comparison run to watch - finish a run of this segment first (or pick another Compare to).", "no comparison run yet"); return; }
            }
            if (!Ctx.Player.Found) { SetCamStatus("No player yet."); return; }
            Camera cam = Camera.main;
            if (cam == null) { SetCamStatus("No main camera."); return; }
            // The arms' copy is made before the camera is flown (its offset from the head is read off the live view camera).
            _watchTake = take;
            _armsFailed = false;
            if (_camView == ReplayView.FirstPerson) EnsureArms();
            if (!_replayCam.Begin(cam))
            {
                _watchTake = false;
                DestroyArms();
                SetCamStatus("Replay camera: " + _replayCam.LastReport + " - switch it off first.");
                return;
            }
            _replayCam.InputEnabled = false;

            Attempt src = Watched;
            _camOn = true;
            _camSource = src;
            _clock.Start(ReplayCamera.EndOf(src), 0f);
            _ghostYaw = ReplayCamera.HeadingAt(src, 0f, 0f);
            _camSnap = true;
            _nextCameraText = 0f;
            _timer.MarkSplitsDirty();
            Ctx.Practice.Mark("replay camera");
            StartReplayKeys(src);   // the input overlay plays the run's keys
            SetCamStatus("");
            Ctx.Log.LogInfo("Replay camera: on - " + (take ? "the recording" : "'" + _timer.Segment.Id + "' comparison run") + " of " + _clock.Duration.ToString("0.00") + " s, " +
                            src.Looks.Count + " look sample(s), " + src.Samples.Count + " position(s), view " +
                            ReplayCamera.Label(_camView) + ". " + _replayCam.LastReport + ".");
            _cursorFree = false;   // locked: the key row names RIGHT CLICK CURSOR (T-0783)
            // WATCH takes the screen as the zone editor does: the window and the pause menu under it close,
            // so no Esc is needed to see the replay, and that Esc no longer ends it (T-0976 / T-0978,
            // author QA 2026-12-19 #7 / #12). Esc then belongs to the replay (ESC DONE).
            if (Host != null && Host.AnyPanelOpen())
            {
                Host.CloseAllToGame();
                Ctx.Log.LogInfo("Replay camera: the overlay closed to the game.");
            }
            TickReplayCamera();
        }

        private void EndReplayCamera(string why) { EndReplayCamera(why, ReplayEnd.PutBack); }

        private void EndReplayCamera(string why, ReplayEnd end)
        {
            if (!_camOn) return;
            _camOn = false;
            _worldFollows = false;
            _watchTake = false;
            GameActions.ReplayHeld = null;
            GameActions.ReplayPressed = null;
            _barScrub = false;
            _replayCam.InputEnabled = false;
            _replayCam.LookOff = false;
            _cursorFree = false;
            _replayCam.End();
            PlayerBodyHide.Show();   // every way out, before a frame of play
            _runnerHidLogged = false;
            GameHudLines.Show();
            if (Ctx.Replay != null) Ctx.Replay.On = false;
            DestroyArms();
            _camSource = null;
            if (_lines != null) _lines.PathCount = 0;
            _camHud = "";
            _timer.MarkSplitsDirty();   // the panel and the timer go back to the live run
            SetCamStatus("Replay camera off (" + why + ").");
            Ctx.Log.LogInfo("Replay camera: off - " + why + ", at " + _clock.T.ToString("0.00") + " s.");
            if (end == ReplayEnd.PutBack) PutRunnerBack();
            else if (end == ReplayEnd.Stay) _placeKept = false;
        }

        /// A refused start of the comparison replay: its status line, and a notice too - the replay key
        /// has no row on screen since WATCH left Views > REPLAY (T-0981), so it said nothing (forest-ux I-0333).
        private void CamRefused(string status, string grey)
        {
            SetCamStatus(status);
            if (!_camAskedTake) Ctx.Notice.Show(NoticeKind.NotDone, "REPLAY NOT STARTED", grey);
        }

        /// Under the button that was clicked: the recorder's Watch, else the camera section's.
        private void SetCamStatus(string text)
        {
            GUIContent c = _camAskedTake ? _takeStatus : _camStatusText;
            if (text != c.text) c.text = text;
        }

        private void SetView(ReplayView v)
        {
            if (v == _camView) return;
            // Out of the free view: the next view flies from where the runner left the camera.
            if (_camView == ReplayView.Free && _replayCam.Camera != null)
            {
                Transform t = _replayCam.Camera.transform;
                _camPose.Position = t.position;
                _camPose.Pitch = ReplayCamera.Wrap180(t.eulerAngles.x);
                _camPose.Yaw = t.eulerAngles.y;
            }
            _camView = v;
            _camSnap = v == ReplayView.FirstPerson;   // the others fly there
            Ctx.Log.LogInfo("Replay camera: view " + ReplayCamera.Label(v) + ".");
        }

        // --- every frame while on ------------------------------------------------------

        /// From Tick while the camera is on (instead of the run's triggers).
        private void TickReplayCamera()
        {
            if (!_camOn) return;
            if (!_replayCam.Active) { EndReplayCamera("the camera changed (a load)", ReplayEnd.Stay); return; }
            if (!_watchTake && !Enabled) { EndReplayCamera("practice mode off", ReplayEnd.Stay); return; }
            if (Ctx.Run.Active && Ctx.Run.Locks("replaycam")) { EndReplayCamera("run mode", ReplayEnd.Stay); return; }
            if (_timer.Run.Recorder.State == RunRecorder.RunState.Running) { EndReplayCamera("a run started", ReplayEnd.Stay); return; }
            if (!Ctx.Player.Found || (!_watchTake && _timer.Segment == null)) { EndReplayCamera("no player / segment", ReplayEnd.Stay); return; }
            Attempt src = Watched;
            if (src == null || src.Samples.Count < 2) { EndReplayCamera(_watchTake ? "no recording" : "no comparison run"); return; }
            if (!ReferenceEquals(_camSource, src))
            {
                // Compare to changed: the new run, from the same time.
                _camSource = src;
                _clock.Start(ReplayCamera.EndOf(src), _clock.T);
                _camSnap = true;
                StartReplayKeys(src);
            }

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
            }
            // The free view flies on the runner's keys - not while the window takes them.
            _replayCam.InputEnabled = free && !panel;
            _replayCam.LookOff = _cursorFree;   // the mouse looks only while the cursor is locked
            PublishReplayShow();

            float dt = Time.unscaledDeltaTime;
            if (!BarShowing) _barScrub = false;   // hidden mid-drag: never leave the clock held
            if (!_barScrub) _clock.Advance(dt);   // held still while the playhead is dragged
            if (src.Keys != null)
            {
                if (GameActions.ReplayHeld == null) StartReplayKeys(src);   // the actions were not read yet
                _keysCache.Seek(src.Keys, _clock.T);   // every frame: the input overlay reads it
            }
            HoldUnharmed();
            FollowWorld(src);
            HideRunner();
            if (GameHudLines.Hide()) Ctx.Log.LogInfo("Replay camera: the game's bottom-left lines off screen.");

            GhostPose g;
            if (!ReplayCamera.PoseAt(src, _clock.T, _ghostYaw, out g)) return;
            _ghostYaw = g.Yaw;

            Camera cam = _replayCam.Camera;
            CamPose target;
            float rate;
            int window = 0;
            switch (_camView)
            {
                case ReplayView.FirstPerson:
                    target = ReplayCamera.FirstPerson(g);
                    rate = g.HasLook ? 0f : 8f;   // a recorded look as it was; a heading turns smoothly
                    if (TickArms(g, ref target)) rate = 0f;
                    break;
                case ReplayView.Trajectory:
                    target = ReplayCamera.Trajectory(src, _clock.T, ReplayCamera.TrajectoryBack, ReplayCamera.TrajectoryAhead,
                                                     cam != null ? cam.fieldOfView : 60f, cam != null ? cam.aspect : 16f / 9f,
                                                     g.Yaw, _lines.PathWindow, out window);
                    rate = ReplayCamera.TrajectoryRate;
                    break;
                case ReplayView.Free:
                    target = _camPose;   // the runner flies it (FreeCamBehaviour)
                    rate = 0f;
                    break;
                default:
                    target = ReplayCamera.Chase(g);
                    rate = ReplayCamera.ChaseRate;
                    break;
            }
            if (_camView != ReplayView.FirstPerson && _arms != null) _arms.Show(false);
            _lines.PathCount = window;

            if (!free)
            {
                _camPose = _camSnap ? target : ReplayCamera.Smooth(_camPose, target, rate, dt);
                _replayCam.Place(_camPose.Position, _camPose.Pitch, _camPose.Yaw);
            }
            _camSnap = false;

            UpdateLines();
            UpdateReplay();
            RefreshCameraText();
        }

        private DeathModule _deaths;

        /// Nobody watching gets hurt (T-1100): noclip's hold, asked every frame the camera is on; the
        /// runner's own god mode is back when the asking stops, however the replay ended.
        private void HoldUnharmed()
        {
            if (_deaths == null && Host != null) _deaths = Host.Find<DeathModule>();
            if (_deaths != null) _deaths.HoldGodMode();
        }

        private bool _runnerHidLogged;

        /// The runner's own body stands where the restore left it: not drawn while the camera is on.
        private void HideRunner()
        {
            int n = PlayerBodyHide.Hide(_replayCam.Camera != null ? _replayCam.Camera.transform : null);
            if (n == 0 || _runnerHidLogged) return;
            _runnerHidLogged = true;
            Ctx.Log.LogInfo("Replay camera: the runner's body hidden, " + n + " renderer(s).");
        }

        // --- the arms (T-0387) -----------------------------------------------------------

        /// The replica is there and set up for the comparison run; false when
        /// the run has no recorded arms or the copy could not be made (then the
        /// view is the plain first person, and the Runs tab says why).
        private bool EnsureArms()
        {
            Attempt src = Watched;
            if (src == null || src.Anim == null || !src.Anim.HasPose) return false;
            if (_arms != null && !_arms.Alive) { _arms = null; _armsFailed = false; _armsFor = null; }   // a load took it
            if (_arms == null)
            {
                if (_armsFailed) return false;
                string why;
                _arms = ArmsReplica.Build(Ctx.Log, out why);
                if (_arms == null)
                {
                    _armsFailed = true;
                    _armsFailText.text = "First person: the arms could not be shown (" + why + ") - the view shows where the runner looked, no arms.";
                    Ctx.Log.LogWarning("Replay camera: arms not shown - " + why + ".");
                    return false;
                }
                Ctx.Log.LogInfo("Replay camera: arms replica ready (" + src.Anim.LayerKeys.Count + " layer keys, " +
                                src.Anim.HeldChanges.Count + " held changes).");
                _armsFor = null;
            }
            if (!ReferenceEquals(_armsFor, src))
            {
                AnimTrack an = src.Anim;
                _armsHashes = new int[an.Floats.Length];
                for (int i = 0; i < _armsHashes.Length; i++) _armsHashes[i] = Animator.StringToHash(an.Floats[i]);
                _poseLayers = new AnimLayerState[an.Layers];
                _poseFloats = new float[an.Floats.Length];
                System.Collections.Generic.List<int> ids = new System.Collections.Generic.List<int>();
                an.AllHeldIds(ids);
                _arms.Prepare(ids);   // one hitch now, not mid-replay
                _armsHeldIdx = -2;
                _armsFor = src;
            }
            return true;
        }

        /// The copy posed at the clock's time; the camera goes to its head.
        private bool TickArms(GhostPose g, ref CamPose target)
        {
            // A run without arms (another comparison run picked mid-replay) or a
            // copy that could not be made: the replica must not stay up at its last pose.
            if (!EnsureArms()) { if (_arms != null) _arms.Show(false); return false; }
            AnimTrack an = Watched.Anim;
            float yaw;
            if (!an.PoseAt(_clock.T, _poseLayers, _poseFloats, out yaw)) { _arms.Show(false); return false; }
            _arms.Show(true);
            _arms.Place(g.P, yaw);
            _arms.PoseLayers(_poseLayers, _armsHashes, _poseFloats);
            int held = an.HeldIndexAt(_clock.T);
            if (held != _armsHeldIdx)
            {
                _armsHeldIdx = held;
                _arms.SetHeld(held < 0 ? NoHeld : an.HeldChanges[held].Ids);
            }
            target.Position = _arms.EyeAt(Quaternion.Euler(target.Pitch, target.Yaw, 0f));
            return true;
        }

        private void DestroyArms()
        {
            if (_arms != null) _arms.Destroy();
            _arms = null;
            _armsFor = null;
            _armsFailed = false;
        }

        private void ReadCameraKeys()
        {
            // A pair (Shift + Left: 1 s) wins over the single key on it (Data/KeyChord).
            ModeKeys k = _replayKeys;
            if (k.Pressed(ReplayBar.Pause)) _clock.TogglePause();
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
            if (k.Pressed(ReplayBar.View)) SetView((ReplayView)(((int)_camView + 1) % 4));
            if (k.Pressed(ReplayBar.Splits)) ToggleShow(0);
            if (k.Pressed(ReplayBar.Inputs)) ToggleShow(1);
            if (k.Pressed(ReplayBar.Actions)) ToggleShow(2);
            if (k.Pressed(ReplayBar.Cursor)) ToggleCursor();
            if (k.Pressed(ReplayBar.Restart)) { _clock.Seek(-_clock.Duration); _clock.Paused = false; _camSnap = true; }
        }

        // Throttled text for the HUD and the tab (never built in OnGUI).
        private void RefreshCameraText()
        {
            if (Time.unscaledTime < _nextCameraText) return;
            _nextCameraText = Time.unscaledTime + CameraTextEvery;
            if (_clock.Duration != _camTailDuration || _clock.SpeedIndex != _camTailSpeed ||
                _clock.Paused != _camTailPaused || _clock.AtEnd != _camTailAtEnd)
            {
                _camTailDuration = _clock.Duration;
                _camTailSpeed = _clock.SpeedIndex;
                _camTailPaused = _clock.Paused;
                _camTailAtEnd = _clock.AtEnd;
                string pause = _replayKeys.Name(ReplayBar.Pause);
                _camTail = " / " + Format(_clock.Duration) + "  x" + _clock.Speed.ToString("0.##") +
                           (_clock.Paused ? (_clock.AtEnd ? "  (end - " + (pause.Length == 0 ? "-" : pause) + " plays again)" : "  paused") : "");
            }
            _camHud = ReplayCamera.Label(_camView) + "  " + ClockText.Clock(_clock.T) + _camTail;
            Attempt src = Watched;
            RefreshBarText(src);
            if (src != null)
            {
                _barStats.text = _valuesCache.Get(src, _clock.T, _valuesChosen, _valuesVersion, NamesVersion(), _itemNameFn);
                _barKeys.text = src.Keys != null ? _keysCache.Text(src.Keys, _clock.T, _keyLabelFn) : "";
            }
            // The tab's line: only built while the tab shows it.
            if (!TabShowing) return;
            _camTimeText.text = "Watching: " + _camHud +
                                (src != null && src.Looks.Count == 0 && _camView == ReplayView.FirstPerson
                                    ? " - this run has no recorded look: the view faces where it moved." : "");
        }

        // --- the ghost's figure (UpdateLines) --------------------------------------------

        /// The Map tab (Modules/MapModule): the segment being timed - reads only.
        public Segment TimedSegment { get { return _timer.Segment; } }

        /// The ghost at `t` into RunLineBehaviour: position always, the
        /// figure's lines when the look is Figure. Hidden in first person
        /// (the camera is inside it).
        private void SetGhost(float t, Vector3 position, bool exact)
        {
            GhostPose g;
            bool pose = ReplayCamera.PoseAt(Watched, t, _ghostYaw, out g);
            if (pose) _ghostYaw = g.Yaw;
            _lines.GhostPosition = exact && pose ? g.P : position;
            _lines.HasGhost = !(_camOn && _camView == ReplayView.FirstPerson);
            _lines.DrawFigure = FigureLook && pose;
            _lines.FigureCount = _lines.DrawFigure
                ? GhostFigure.Build(_lines.GhostPosition, g.Yaw, g.Pitch, ReplayCamera.FigureHeight(g), _lines.FigureVerts)
                : 0;
        }

        // --- the Runs tab --------------------------------------------------------------------

        // The next control's rect, wrapping to a new row when it would pass `right`.
    }
}
