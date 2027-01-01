using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // T-0497 (author, 2026-11-28): after a practice restart of a timed
    // segment the run clock stands and the player is held in place until
    // the runner's first gameplay input (the first-input event's list,
    // WorldEvents.AnyInputNow), so a segmented run's time does not count
    // the wait. On, no setting. Only when the wait would count (T-0570,
    // author 2026-12-09): a checkpoint restore (the clock runs) or a start
    // on the first-input event - a start zone starts the clock itself.
    // The body is held still too, in the air as well (T-0568).
    //
    // The lock is the host's (HoldsPlayerKeepInput: LockView, but NOT the
    // Menu key map that blocks the game's input - the reader needs it).
    // Never in run mode: a run spot's start is run mode's to time
    // (source != Practice), and the run file is untouched.
    // The state machine is Data/RestartHold (tested).
    //
    // T-1179 (author, 2026-12-22: "it should also freeze the other
    // instances too - not just the player"): the world waits with him.
    // Once the restore has placed its enemies, the ones it sent away are
    // gone (EnemyKeeper.Restoring off or MembersPlaced, and Clearing off: 1.2 s of
    // game time after any placement, the game's despawn takes 1 s of game time), its sleepers
    // near by lie as captured (SleepersDown.Laying, T-1254: at most 3 s; SleepersKept.Busy) and its late
    // jobs are through (no savestate action running, SavestateModule
    // .Settling off: held items, the rope grab, a ride, a door, a cutscene
    // need game time to pass), and never in the hold's first two frames, the
    // game's time scale is 0 until the hold ends, as under the pause
    // menu: cannibals and animals stand visible in their pose, and every
    // timer of theirs (attacks, despawns, respawns, fire, the day) waits
    // too, so nothing is skewed and all of it starts in the clock's first
    // frame. Not per enemy (the replay's switch-off, T-1152): a switched
    // off script's Invokes and coroutines run on, which skews exactly
    // those timers. Sounds already playing play on, as under the pause
    // menu. The pause menu writes 0 and 1 itself: left alone while it is
    // open, 0 again the frame after it closes. `[Runs] HoldFreezesWorld`
    // in the config file turns it off (no row: it would need a mock).
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private readonly RestartHold _restartHold = new RestartHold();
        private int _holdDeaths;
        private string _holdId = "";
        private bool _bodyHeld, _bodyLogged;
        private bool _worldStill, _worldLogged;
        private int _holdFrom;
        private BepInEx.Configuration.ConfigEntry<bool> _holdWorldCfg;
        private const string HoldLine = "Waiting for the first move";

        public override bool HoldsPlayerKeepInput { get { return _restartHold.Holding; } }

        /// A replay shows, or WATCH waits for its cave's walls (T-1302): the keys are the replay's and
        /// the game's time runs.
        private bool WatchHasTheGame { get { return _camOn || _wallsWait || KeepingOwn; } }

        private bool InputReaderReady { get { return Ctx.WorldEvents != null && Ctx.WorldEvents.InputReaderReady; } }

        /// The spot is armed (T-1346, author 2026-12-22: a movement key held
        /// through the restart moved him with no clock): the first input down
        /// from here starts a clock that waits for one, a held key included.
        /// Not the restart key's own press, nor the click on GO. Not run
        /// mode's start, which arms its own (RunModeModule.NewGame).
        private void AwaitFirstInput()
        {
            if (Ctx.WorldEvents == null || _timer.ArmSource != ArmSource.Practice) return;
            Ctx.WorldEvents.SpotPlaced(RestartKeyDown());
            if (WaitsForFirstInput) Ctx.WorldEvents.AwaitFirstInput();
        }

        /// The clock is armed and starts on the first input.
        private bool WaitsForFirstInput
        {
            get
            {
                return _timer.Segment != null && _timer.Run.Recorder.State == RunRecorder.RunState.Armed &&
                       RestartHold.Wanted(false, _timer.Segment.Start);
            }
        }

        // The restart key that is down now, None when the restart came another way.
        private KeyCode RestartKeyDown()
        {
            if (Host == null) return KeyCode.None;
            HotkeyMap.Binding spot = Host.Hotkeys.Find("practice.goToSpot"), checkpoint = Host.Hotkeys.Find("run.restartCheckpoint");
            if (spot != null && spot.Key != KeyCode.None && Input.GetKey(spot.Key)) return spot.Key;
            if (checkpoint != null && checkpoint.Key != KeyCode.None && Input.GetKey(checkpoint.Key)) return checkpoint.Key;
            return KeyCode.None;
        }

        /// After a restart's placement (`why`: "start" or "checkpoint N";
        /// `clockRunning`: a checkpoint restore resumed the clock). Held
        /// only when the wait would count (RestartHold.Wanted, T-0570).
        private void BeginRestartHold(string why, bool clockRunning)
        {
            if (_timer.Segment == null || _timer.ArmSource != ArmSource.Practice || !Enabled) return;
            if (!RestartHold.Wanted(clockRunning, _timer.Segment.Start)) return;
            AwaitFirstInput();
            if (!_restartHold.Begin(InputReaderReady))
            {
                Ctx.Log.LogInfo("Run '" + _timer.Segment.Id + "': not held after the restart (" + why + ") - the first-input reader is not available.");
                return;
            }
            _holdDeaths = DeathHooks.Deaths;
            _holdId = _timer.Segment.Id;
            _bodyLogged = false;
            _worldLogged = false;
            _timer.Status = "restarted - the clock waits for the first move";
            Ctx.Log.LogInfo("Run '" + _holdId + "': held after the restart (" + why + ") until your first input.");
            Ctx.Notice.Pin(HoldLine);
            // At once, in the restore's own frame: the long frame after a
            // restore runs several physics steps (0.26 m of fall when the
            // first hold tick did it, bridge 2026-12-09). A hold still on
            // from before lets go first: this one holds where he is now.
            if (_bodyHeld || _farHeld) { _bodyHeld = false; Ctx.Bridge.ReleaseBody(); }
            HoldBodyStill();
            Ctx.Bridge.SnapView();
            _holdFrom = Time.frameCount;
            _keptHealth = -1f; _keptTarget = -1f; _hitsBack = 0;
            HoldHealth();
        }

        private bool HoldFreezesWorld
        {
            get
            {
                if (_holdWorldCfg == null)
                    _holdWorldCfg = Ctx.Config.Bind("Runs", "HoldFreezesWorld", true,
                        "While a spot waits for your first move, the world waits too (enemies, animals, every timer), as under the pause menu. Off: only you are held.");
                return _holdWorldCfg.Value;
            }
        }

        private float _keptHealth = -1f, _keptTarget = -1f;
        private int _hitsBack;

        /// Nobody held in place loses health or dies: the world stops only once the
        /// restore is through, and captured attackers 3 to 5 m away hit in that time (PC
        /// 2026-12-22: 100 health to 40-58 in 4 of 5 restarts). Each frame of the hold,
        /// once the restore has given him his health: what a hit took is put back, and no
        /// death counts (DeathHooks.HeldFrame). Not the game's god mode, which sets health
        /// to 100. No hit lands at all in the hold (T-2513: it also cost armour, which nothing gave
        /// back), standing world or not: a second restart or the pause menu lets time run for a
        /// frame. The health put back stays for what takes it another way. Not when
        /// the world does not wait (the option off: as before), never in an official run.
        private void HoldHealth()
        {
            if (!HoldFreezesWorld || Ctx.Run.Active) return;
            DeathHooks.HeldFrame = Time.frameCount;
            if (_restartHold.Holding) HoldUnharmedInLoad();   // not in the frame it ends
            // The restore has set his health before the hold begins, on every path: taken
            // from the hold's first frame; only a restore still running starts it over.
            // Nor is a replay's time his: the game heals him while it plays, and what he had before
            // it is put back as it ends (T-1181), so the reading starts over there (T-1363).
            bool restoring = RestartHold.HealthNotHis(WatchHasTheGame, _savestates != null && _savestates.Busy);
            float health, target;
            if (!DeathHooks.ReadHealth(out health, out target)) return;
            _keptHealth = RestartHold.KeptHealth(_keptHealth, health, restoring);
            _keptTarget = RestartHold.KeptHealth(_keptTarget, target, restoring);
            // Never read above 0 (a killing hit before the first reading): alive at 1, as the
            // game's own last stand leaves him.
            if (_keptHealth < 0f && !restoring && health <= 0f) _keptHealth = 1f;
            if (_keptHealth < 0f || !DeathHooks.RaiseHealth(_keptHealth, _keptTarget)) return;
            if (_hitsBack++ == 0)
                Ctx.Log.LogInfo("Run '" + _holdId + "': hit while held, health back to " + _keptHealth.ToString("0") + " (was " + health.ToString("0") + ").");
        }

        /// Each frame of the hold: the world stands once the restore is through
        /// (the decision: RestartHold.WorldStep, tested).
        private void HoldWorldStill()
        {
            HoldHealth();
            // A WATCH that restores nothing leaves the wait on: the replay has the game's time (Game/WorldPace),
            // and so has its wait for a cave's walls, which come in on game time (I-0495), and for a load's late step (T-2511).
            if (WatchHasTheGame) { ReleaseWorld(); return; }
            // Not under the pause menu: no first press comes there, and it is where old runs are packed (T-2646).
            if (!MenuClose.PauseMenuOpen()) Core.PackPace.SomeoneWaits();
            // Not in the hold's first two frames: the restore starts its late jobs right after it began the hold.
            bool restoring = Time.frameCount - _holdFrom < 2 || NearViewsComing || (EnemyKeeper.Restoring && !EnemyKeeper.MembersPlaced) || EnemyKeeper.Clearing || SleepersDown.Laying || SleepersKept.Busy || (_savestates != null && (_savestates.Busy || _savestates.Settling));
            // Co-op: the others play on, as under the game's own pause and in a replay (Game/WorldPace); he is still held unharmed.
            RestartHold.World step = RestartHold.WorldStep(HoldFreezesWorld && !MenuClose.Multiplayer(), restoring, MenuClose.PauseMenuOpen(), _worldStill, Time.timeScale);
            if (HoldFreezesWorld && !MenuClose.Multiplayer()) BodyTurns.WaitFrame = Time.frameCount;   // the awake ones are kept turned until it stands (T-2278)
            if (step == RestartHold.World.Release) { ReleaseWorld(); return; }
            if (step != RestartHold.World.Stop) return;
            Time.timeScale = 0f;
            Ctx.Bridge.SnapView();   // what still eases to him would stand short of it (T-1355)
            _worldStill = true;
            if (!_worldLogged) Ctx.Log.LogInfo("Run '" + _holdId + "': the world waits with you (time scale 0) until your first input.");
            _worldLogged = true;
        }

        private void ReleaseWorld()
        {
            if (!_worldStill) return;
            _worldStill = false;
            float to = RestartHold.ReleaseScale(MenuClose.PauseMenuOpen(), Time.timeScale);
            if (to >= 0f) Time.timeScale = to;
        }

        /// Still, not only locked: the game's lock lets a body in the air
        /// fall (T-0568, Game/PlayerTeleport.HoldBody). Each frame of the hold.
        private void HoldBodyStill()
        {
            _bodyHeld = true;
            if (Ctx.Bridge.HoldBody() && !_bodyLogged)
            {
                _bodyLogged = true;
                Ctx.Log.LogInfo("Run '" + _holdId + "': held still in the air until your first input (the game's lock lets a body in the air fall).");
            }
        }

        // Ticked once a frame: by the clock's dt (the timer's frame asks for it
        // first, so the frame the hold ends is the clock's) or by Tick.
        private int _holdTickFrame = -1;

        private void TickRestartHold()
        {
            if (!_restartHold.Holding)
            {
                // Ended outside this tick (a new arming's Cancel): let go.
                if (_bodyHeld) { _bodyHeld = false; Ctx.Bridge.ReleaseBody(); }
                ReleaseWorld();
                return;
            }
            if (Time.frameCount == _holdTickFrame) return;
            _holdTickFrame = Time.frameCount;
            bool left = _timer.Segment == null || !Enabled || _timer.ArmSource != ArmSource.Practice ||
                        _timer.Run.Recorder.State == RunRecorder.RunState.Idle ||
                        UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex != _timer.ArmedScene;
            bool died = DeathHooks.Deaths != _holdDeaths;
            bool ready = InputReaderReady;
            // While a replay shows, the keys and the cursor are the replay's: neither is the first move.
            // Nor while the timer drops events (a replay's put-back): the start would be dropped with them.
            bool input = !left && !died && ready && !WatchHasTheGame && Time.frameCount > _quietUntil && Ctx.WorldEvents.AnyInputNow();
            // The clock's own reading has not taken it (a placement in this frame or the last): held
            // on until it has, or a key let go now leaves him free with no clock (T-1389).
            bool clockWaits = _timer.Timing && WaitsForFirstInput;
            if (input && clockWaits) Ctx.WorldEvents.AwaitFirstInput();
            // A cursor with no window and no pause menu to explain it: the
            // reader is blind (failsafe, ends the hold after BlindLimit).
            bool blind = ready && !WatchHasTheGame && Cursor.visible && !Host.AnyPanelOpen() && !MenuClose.PauseMenuOpen();
            bool ended = _restartHold.Update(RestartHold.InputEnds(input, clockWaits), died, left, ready, blind, Time.unscaledDeltaTime);
            if (!ended)
            {
                HoldBodyStill();
                HoldWorldStill();
                if (WatchHasTheGame) { if (Ctx.Notice.Showing(HoldLine)) Ctx.Notice.Clear(HoldLine); }
                else if (!Ctx.Notice.Showing(HoldLine)) Ctx.Notice.Pin(HoldLine);
                return;
            }
            // The ending frame: what a hit took since the last tick goes back, then deaths count again at once.
            HoldHealth();
            DeathHooks.HeldFrame = -1000;
            if (_bodyHeld) { _bodyHeld = false; Ctx.Bridge.ReleaseBody(); }
            ReleaseWorld();
            Ctx.Notice.Clear(HoldLine);
            Ctx.Log.LogInfo("Run '" + _holdId + "': hold ended (" + _restartHold.LastEnd + ").");
            // The event starts the clock in this same frame, before this. Ended another way (a death,
            // no reader): the next input starts it.
            if (_restartHold.LastEnd != RestartHold.EndReason.Left && WaitsForFirstInput && Ctx.WorldEvents != null) Ctx.WorldEvents.AwaitFirstInput();
            if (_restartHold.LastEnd == RestartHold.EndReason.Input && _timer.Segment != null)
                _timer.Status = _timer.Run.Recorder.State == RunRecorder.RunState.Running ? "running" : "armed: " + _timer.Segment.Name;
        }
    }
}
