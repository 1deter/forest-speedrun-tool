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
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private readonly RestartHold _restartHold = new RestartHold();
        private int _holdDeaths;
        private string _holdId = "";
        private bool _bodyHeld, _bodyLogged;
        private const string HoldLine = "Waiting for the first move";

        public override bool HoldsPlayerKeepInput { get { return _restartHold.Holding; } }

        private bool InputReaderReady { get { return Ctx.WorldEvents != null && Ctx.WorldEvents.InputReaderReady; } }

        /// After a restart's placement (`why`: "start" or "checkpoint N";
        /// `clockRunning`: a checkpoint restore resumed the clock). Held
        /// only when the wait would count (RestartHold.Wanted, T-0570).
        private void BeginRestartHold(string why, bool clockRunning)
        {
            if (_timer.Segment == null || _timer.ArmSource != ArmSource.Practice || !Enabled) return;
            if (!RestartHold.Wanted(clockRunning, _timer.Segment.Start)) return;
            if (!_restartHold.Begin(InputReaderReady))
            {
                Ctx.Log.LogInfo("Run '" + _timer.Segment.Id + "': not held after the restart (" + why + ") - the first-input reader is not available.");
                return;
            }
            _holdDeaths = DeathHooks.Deaths;
            _holdId = _timer.Segment.Id;
            _bodyLogged = false;
            _timer.Status = "restarted - the clock waits for the first move";
            Ctx.Log.LogInfo("Run '" + _holdId + "': held after the restart (" + why + ") until your first input.");
            Ctx.Notice.Pin(HoldLine);
            // At once, in the restore's own frame: the long frame after a
            // restore runs several physics steps (0.26 m of fall when the
            // first hold tick did it, bridge 2026-12-09). A hold still on
            // from before lets go first: this one holds where he is now.
            if (_bodyHeld) { _bodyHeld = false; Ctx.Bridge.ReleaseBody(); }
            HoldBodyStill();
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
                return;
            }
            if (Time.frameCount == _holdTickFrame) return;
            _holdTickFrame = Time.frameCount;
            if (_camOn)
            {
                // A replay plays over the hold: its line is not for the watcher, and his keys and
                // cursor are the replay's. It waits on as it was, line and all, when the replay ends.
                if (Ctx.Notice.Showing(HoldLine)) Ctx.Notice.Clear(HoldLine);
                HoldBodyStill();
                return;
            }
            bool left = _timer.Segment == null || !Enabled || _timer.ArmSource != ArmSource.Practice ||
                        _timer.Run.Recorder.State == RunRecorder.RunState.Idle ||
                        UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex != _timer.ArmedScene;
            bool died = DeathHooks.Deaths != _holdDeaths;
            bool ready = InputReaderReady;
            bool input = !left && !died && ready && Ctx.WorldEvents.AnyInputNow();
            // A cursor with no window and no pause menu to explain it: the
            // reader is blind (failsafe, ends the hold after BlindLimit).
            bool blind = ready && Cursor.visible && !Host.AnyPanelOpen() && !MenuClose.PauseMenuOpen();
            bool ended = _restartHold.Update(input, died, left, ready, blind, Time.unscaledDeltaTime);
            if (!ended)
            {
                HoldBodyStill();
                if (!Ctx.Notice.Showing(HoldLine)) Ctx.Notice.Pin(HoldLine);
                return;
            }
            if (_bodyHeld) { _bodyHeld = false; Ctx.Bridge.ReleaseBody(); }
            Ctx.Notice.Clear(HoldLine);
            Ctx.Log.LogInfo("Run '" + _holdId + "': hold ended (" + _restartHold.LastEnd + ").");
            if (_restartHold.LastEnd == RestartHold.EndReason.Input && _timer.Segment != null)
                _timer.Status = _timer.Run.Recorder.State == RunRecorder.RunState.Running ? "running" : "armed: " + _timer.Segment.Name;
        }
    }
}
