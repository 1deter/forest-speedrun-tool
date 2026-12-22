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
    // runner is put back where they stood, and armed again if they were. A
    // run with no spot, or a spot with no start state, plays in the world as
    // it is, as before. Refused while a timed run is going.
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
        private bool _ownRestore;         // the restart starting now is this module's own
        private bool _watchPending;
        private float _watchPendingUntil;
        private int _watchSeq;
        private bool _worldFollows;       // the start was restored: the run's caves and lab follow
        private bool _labAsked;
        private CaveState _startCave, _appliedCave;
        private readonly ReplayWorld _world = new ReplayWorld();
        private Segment _armedBefore;     // the spot that was armed at WATCH, else null
        private ArmSource _armSourceBefore;
        private int _quietUntil = -1;     // SuspendTriggers until this frame (the put-back's cave switch)

        private bool WatchLoading { get { return _watchPending && Time.realtimeSinceStartup < _watchPendingUntil; } }

        /// WATCH: restores `spot`'s start first when it has one, then the camera. True when it is on,
        /// or on its way.
        private bool RequestReplay(bool take, Segment spot, string logName)
        {
            _camAskedTake = take;
            if (WatchLoading) { SetCamStatus("Still loading the spot's start."); return true; }
            if (_watchPending) { _watchPending = false; _placeKept = false; }   // that load never finished: its place is stale

            string why = _practice == null ? "no spot" : _practice.NoReplayStart(spot);
            if (why == null && PlayerRef.AtTitleScreen) why = "at the title screen";
            if (why != null)
            {
                PutRunnerBack();   // another replay's place, when this one followed it
                if (spot != null) Ctx.Log.LogInfo("Replay camera: playing in the world as it is - " + why + ".");
                StartReplayCamera(take);
                if (_camOn) LogWatching(logName);
                return _camOn;
            }

            if (!CanRestoreFor(take)) { PutRunnerBack(); return false; }
            if (!_placeKept)
            {
                _before = _practice.HerePlace("a replay");
                _armedBefore = _timer.Run.Recorder.State == RunRecorder.RunState.Armed ? _timer.Segment : null;
                _armSourceBefore = _timer.ArmSource;
                _placeKept = true;
            }
            Attempt compared = take ? null : _timer.ReferenceAttempt;
            int seq = ++_watchSeq;
            _watchPending = true;
            _watchPendingUntil = Time.realtimeSinceStartup + WatchLoadTimeout;
            SetCamStatus("Loading the spot's start...");
            Ctx.Log.LogInfo("Replay camera: restoring the start state of '" + spot.Id + "' before playing, from " + _before.Cave.Describe() + ".");
            _ownRestore = true;
            try
            {
                _practice.RestoreForReplay(spot, delegate(string error) { StartAfterRestore(seq, take, compared, logName, error); });
            }
            finally { _ownRestore = false; }
            return _camOn || _watchPending;
        }

        /// Everything that can refuse, asked before the world is touched.
        private bool CanRestoreFor(bool take)
        {
            if (Ctx.Run.Refuse("replaycam", "the replay camera")) { SetCamStatus(Ctx.Run.RefusedText("The replay camera")); return false; }
            if (_take.State == RunRecorder.RunState.Running) { SetCamStatus("Recording - press Done first."); return false; }
            if (_timer.Run.Recorder.State == RunRecorder.RunState.Running) { CamRefused("A run is going - finish or abort it first.", "a run is going, finish or abort it first"); return false; }
            if (take)
            {
                if (_watchRun == null || _watchRun.Samples.Count < 2) { SetCamStatus("That recording has no path to play."); return false; }
            }
            else
            {
                // It would end at once ("practice mode off") with the world already reloaded.
                if (!Enabled) { CamRefused("Practice mode is off.", "practice mode is off"); return false; }
                if (_timer.Segment == null) { CamRefused("No timed segment - Go to one in the Practice tab first.", "no timed spot, go to one first"); return false; }
                if (_timer.ReferenceAttempt == null || _timer.ReferenceAttempt.Samples.Count < 2) { CamRefused("No comparison run to watch - finish a run of this segment first (or pick another Compare to).", "no comparison run yet"); return false; }
            }
            if (!Ctx.Player.Found || Camera.main == null) { SetCamStatus("No player yet."); return false; }
            if (DrawTarget.FreeCam != null) { SetCamStatus("Switch the freecam off first."); return false; }
            if (_practice.ReplayStartBusy) { SetCamStatus("A savestate action is still running."); return false; }
            return true;
        }

        private void StartAfterRestore(int seq, bool take, Attempt compared, string logName, string error)
        {
            if (seq != _watchSeq || !_watchPending) return;   // a restart or a Go since
            _watchPending = false;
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
                Ctx.Log.LogInfo("Replay camera: start restored, " + _startCave.Describe() + ".");
            }
            // A Full load leaves the level, and the timer lets its spot go: the compared run plays on its own.
            if (!take && _timer.Segment == null) { take = true; _watchRun = compared; }
            StartReplayCamera(take);
            if (_camOn) LogWatching(logName);
            else
            {
                Ctx.Log.LogWarning("Replay camera: did not start after the restore.");
                _worldFollows = false;
                PutRunnerBack();
            }
        }

        private void LogWatching(string logName)
        {
            if (logName != null) Ctx.Log.LogInfo("Recording: watching " + logName + ".");
        }

        /// Every frame of the replay: the caves and the lab as the run had them at this time.
        private void FollowWorld(Attempt src)
        {
            // Not while the playhead is dragged: each switch is a long frame, so one when it is let go.
            if (!_worldFollows || _barScrub) return;

            CaveState want = _world.At(src.Events, _clock.T, _startCave);
            if (!want.Same(_appliedCave))
            {
                _appliedCave = want;
                Ctx.Log.LogInfo("Replay camera: cave switch at " + _clock.T.ToString("0.00") + " s to " + want.Describe() + " - " +
                                _practice.SwitchCave(want) + ".");
            }
            if (!_labAsked && _world.LabNeeded)
            {
                _labAsked = true;
                string note = EndgameLoader.EnsureLoaded(ReplayWorld.LabAreas);
                Ctx.Log.LogInfo("Replay camera: endgame at " + _clock.T.ToString("0.00") + " s - " +
                                (note.Length > 0 ? note : "the lab is loaded") + ".");
            }
        }

        private void PutRunnerBack()
        {
            if (!_placeKept) return;
            _placeKept = false;
            if (!Ctx.Player.Found || PlayerRef.AtTitleScreen || Ctx.Run.Active)
            {
                Ctx.Log.LogInfo("Replay camera: not put back - " + (Ctx.Run.Active ? "run mode" : "no player") + ".");
                return;
            }
            // The cave switch below is read next frame, with the camera already
            // off: the timer drops events a little longer.
            _quietUntil = Time.frameCount + 2;
            Ctx.Log.LogInfo("Replay camera: put back " + _practice.PutBack(_before) + ".");
            ArmAgain();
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
            if (s == null) return;
            if (_timer.PlaceAtSpot(s, _armSourceBefore, "replay ended")) BeginRestartHold("start", false);
        }

        /// A restart, a Go or a run start moves the runner itself: the replay ends where it is and a
        /// load on its way is dropped.
        private void LeaveReplayToTheRunner(string why)
        {
            if (_ownRestore) return;
            _watchSeq++;
            _watchPending = false;
            EndReplayCamera(why, ReplayEnd.Stay);
            _placeKept = false;
        }

        private void OnRestartDuringReplay() { LeaveReplayToTheRunner("a restart"); }
    }
}
