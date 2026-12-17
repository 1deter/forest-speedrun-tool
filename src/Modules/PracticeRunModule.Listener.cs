using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // What the practice file does around the timer of record (T-0467):
    // this module is RunTimerModule's listener (Core/IRunTimerListener).
    // The timer calls these through a try / catch - a failure here is
    // logged once and skipped, never able to stop the clock.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        // --- questions the timer asks -------------------------------------------

        bool IRunTimerListener.PracticeOn { get { return Enabled; } }
        bool IRunTimerListener.NotRunnersRun { get { return TasRun; } }
        // The camera is ticked before the timer reads this, so the frame it
        // ends is the triggers' (the old order: camera, then the frame).
        bool IRunTimerListener.SuspendTriggers { get { TickCameraOnce(); return _camOn; } }

        private int _camTickFrame = -1;

        private void TickCameraOnce()
        {
            if (!_camOn || Time.frameCount == _camTickFrame) return;
            _camTickFrame = Time.frameCount;
            TickReplayCamera();
        }
        bool IRunTimerListener.WatchingComparison { get { return WatchingComparison; } }
        float IRunTimerListener.WatchClock { get { return _clock.T; } }

        void IRunTimerListener.SeekWatch(float t)
        {
            if (!_camOn) return;
            _clock.T = Mathf.Clamp(t, 0f, _clock.Duration);
            _camSnap = true;
            Ctx.Log.LogInfo("Replay camera: split row seek to " + _clock.T.ToString("0.00") + " s.");
        }
        bool IRunTimerListener.ReplayCameraOn { get { return _camOn; } }
        bool IRunTimerListener.CanRestartSpot { get { return true; } }
        void IRunTimerListener.RestartSpot() { Restart(); }
        bool IRunTimerListener.TabShowing { get { return TabShowing; } }

        /// The clock stands until the first input after a restart (T-0497):
        /// the hold is ticked first, so the frame it ends is the clock's.
        float IRunTimerListener.ClockDt(float dt)
        {
            TickRestartHold();
            return _restartHold.ClockDt(dt);
        }

        // --- the comparisons from another runner / a LiveSplit file -----------

        Attempt IRunTimerListener.ExternalReference(Reference kind)
        {
            return kind == Reference.Runner ? RunnerReference() : null;
        }

        float[] IRunTimerListener.ExternalSplits(Reference kind)
        {
            if (kind == Reference.Runner) return PickedRunner != null ? PickedRunner.Splits : null;
            if (kind == Reference.LiveSplit) return LssSplits();
            return null;
        }

        string IRunTimerListener.ExternalName(Reference kind)
        {
            if (kind == Reference.Runner) return PickedRunner != null ? PickedRunner.Name : null;
            if (kind == Reference.LiveSplit) return LssComparisonName();
            return null;
        }

        bool IRunTimerListener.NextExternal(Reference current)
        {
            // Your own four, then each other runner on the website's board,
            // then each comparison in the linked LiveSplit file.
            if (current == Reference.Runner)
            {
                if (_runnerPick + 1 < _others.Count) { PickRunner(_runnerPick + 1); return true; }
                if (LssAvailable) { PickLss(0); return true; }
                return false;
            }
            if (current == Reference.LiveSplit)
            {
                if (_lssPick + 1 < _lssCompareSplits.Count) { PickLss(_lssPick + 1); return true; }
                return false;
            }
            if (current == Reference.BestSegments && _others.Count > 0) { PickRunner(0); return true; }
            if (current == Reference.BestSegments && LssAvailable) { PickLss(0); return true; }
            return false;
        }

        // --- what happened ----------------------------------------------------------

        void IRunTimerListener.Arming()
        {
            _restartHold.Cancel();   // a new arming is a new attempt (T-0497)
            Ctx.Notice.Clear(HoldLine);
        }

        void IRunTimerListener.Armed(string cause)
        {
            MaybeFetchBoard();
            _lssDirty = true;   // re-read the linked file if it changed
        }

        void IRunTimerListener.Dropping(DropKind why)
        {
            if (why == DropKind.Abort || why == DropKind.Restart || why == DropKind.LeftLevel ||
                why == DropKind.RunModeEnded || why == DropKind.SpotDeleted)
                _autoRestartAt = 0f;
            // Its line stays as the failed one; a spot deleted has none.
            if (why == DropKind.Abort || why == DropKind.Restart || why == DropKind.LeftLevel ||
                why == DropKind.RunModeEnded || why == DropKind.Rearm)
                KeepFailed();
        }

        void IRunTimerListener.Dropped(DropKind why)
        {
            if (why == DropKind.SpotDeleted || why == DropKind.LeftLevel ||
                why == DropKind.RunModeEnded)
                ClearLines();
            ClearRunPreview();
        }

        int IRunTimerListener.AttemptsLoaded(Segment s, System.Collections.Generic.List<Attempt> others)
        {
            _failedLine.Clear();   // another segment's failure is not this one's
            _failedSamples.Clear();
            _doneLine.Clear();
            // Cleared here, not left to UpdateLines: a segment with no
            // attempts has no reference either, and null == null never
            // told UpdateLines the old segment's line had to go.
            _lineSource = null;
            _referenceLine.Clear();
            SetLocalOthers(others, s.Checkpoints.Count);
            LoadPracticeSegments(s.Id);
            return _localOthers.Count;
        }

        void IRunTimerListener.AttemptsChanged() { _rowsDirty = true; }

        void IRunTimerListener.EventSeen(int at, Vector3 position) { RecordReplayEvent(at, position); }

        void IRunTimerListener.Started() { ReplayRunStarted(); }

        void IRunTimerListener.Split(int row) { OnCheckpointSplit(row); }

        void IRunTimerListener.StatsBuilt(SplitStats stats) { ApplyPracticeGolds(stats); }

        // --- the end of a run -----------------------------------------------------------

        void IRunTimerListener.RunFinishing(Attempt done)
        {
            _doneLine.Clear();
            if (done.Samples.Count >= 2) _doneLine.Sync(done.Samples);
            _autoRestartCheckpoint = -1;
        }

        void IRunTimerListener.TasFinished(Attempt done)
        {
#if DEV
            _tas.ReplayRunFinished(done.Duration);
#endif
            ClearRunPreview();
        }

        void IRunTimerListener.ResumedFinished(Attempt done) { FinishResumedRun(done); }

        void IRunTimerListener.RunFinished(Attempt done, bool isPb)
        {
            ClearRunPreview();
            if (_autoRestart.Value && _timer.Segment != null)
            {
                // The results panel shows the time (T-0036); the toast only
                // when the panel is off.
                if (_results == null || !_results.Open) Ctx.Notice.Show(Format(done.Duration) + (isPb ? "   NEW BEST" : ""), 1.2f);
                _autoRestartAt = Time.unscaledTime + AutoRestartDelay;
            }
        }

        // The timer's time format, as it always was here (TasModule uses it).
        public static string Format(float seconds) { return RunTimerModule.Format(seconds); }

        /// The abort key's function for the bridge's practice setup.
        private void AbortRun() { _timer.AbortRun(); }

        // --- the screen and the Edit HUD ----------------------------------------------------

        private UiScale HudUi { get { return Host.Hud.Settings.Scale(); } }

        // The splits and results panels are Core (drawn before this).
        public override void DrawScreen()
        {
            if (!ViewsOn) return;   // run lines, replay markers and bar are Views' (T-0786)
            DrawReplayLabels();
            DrawLineMarkDots();
            DrawLineMarkLabels();
            DrawExtraLineLabels();
            DrawReplayBar();   // at identity, in screen pixels (T-0783)
        }
    }
}
