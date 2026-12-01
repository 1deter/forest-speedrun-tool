using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // T-0497 (author, 2026-11-28): after ANY practice restart of a timed
    // segment (to the start, or from a checkpoint) the run clock stands and
    // the player is held in place until the runner's first gameplay input
    // (the first-input event's list, WorldEvents.AnyInputNow), so a
    // segmented run's time does not count the wait. On, no setting.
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
        private const string HoldLine = "Waiting for your first move";

        public override bool HoldsPlayerKeepInput { get { return _restartHold.Holding; } }

        private bool InputReaderReady { get { return Ctx.WorldEvents != null && Ctx.WorldEvents.InputReaderReady; } }

        /// After a restart's placement (`why`: "start" or "checkpoint N").
        private void BeginRestartHold(string why)
        {
            if (_timer.Segment == null || _timer.ArmSource != ArmSource.Practice || !Enabled) return;
            if (!_restartHold.Begin(InputReaderReady))
            {
                Ctx.Log.LogInfo("Run '" + _timer.Segment.Id + "': not held after the restart (" + why + ") - the first-input reader is not available.");
                return;
            }
            _holdDeaths = DeathHooks.Deaths;
            _holdId = _timer.Segment.Id;
            _timer.Status = "restarted - the clock and you wait for your first move";
            Ctx.Log.LogInfo("Run '" + _holdId + "': held after the restart (" + why + ") until your first input.");
            Ctx.Notice.Pin(HoldLine);
        }

        // Ticked once a frame: by the clock's dt (the timer's frame asks for it
        // first, so the frame the hold ends is the clock's) or by Tick.
        private int _holdTickFrame = -1;

        private void TickRestartHold()
        {
            if (!_restartHold.Holding) return;
            if (Time.frameCount == _holdTickFrame) return;
            _holdTickFrame = Time.frameCount;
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
            if (!ended) { if (!Ctx.Notice.Active) Ctx.Notice.Pin(HoldLine); return; }
            Ctx.Notice.Clear(HoldLine);
            Ctx.Log.LogInfo("Run '" + _holdId + "': hold ended (" + _restartHold.LastEnd + ").");
            if (_restartHold.LastEnd == RestartHold.EndReason.Input && _timer.Segment != null)
                _timer.Status = _timer.Run.Recorder.State == RunRecorder.RunState.Running ? "running" : "armed: " + _timer.Segment.Name;
        }
    }
}
