using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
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
        bool IRunTimerListener.SuspendTriggers { get { TickCameraOnce(); return _camOn || _wallsWait || KeepingOwn || GivingBack || Time.frameCount <= _quietUntil; } }

        private int _camTickFrame = -1;

        private void TickCameraOnce()
        {
            if (!_camOn || Time.frameCount == _camTickFrame) return;
            _camTickFrame = Time.frameCount;
            // A frame that fails keeps the triggers off (the timer took the failure for "no replay",
            // so an armed spot could start under it); the next frame tries again, and Esc still ends it.
            try { TickReplayCamera(); }
            catch (System.Exception e)
            {
                if (_camOn && ReferenceEquals(_camFailedFor, _camSource)) return;   // ended by it: always said
                _camFailedFor = _camSource;
                Ctx.Log.LogWarning("Replay camera: a frame failed: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
        }

        private Attempt _camFailedFor;   // said once a run
        Attempt IRunTimerListener.WatchedRun { get { return WatchedRun; } }
        Segment IRunTimerListener.WatchedSpot { get { return _camOn && _watchTake ? _watchSpot : null; } }
        bool IRunTimerListener.WatchedSpotFromSite { get { return _camOn && _watchTake && WatchSpotFromSite; } }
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

        bool IRunTimerListener.SiteBestIsFaster(Attempt localBest, out Attempt run) { return SiteBestIsFaster(localBest, out run); }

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
            // A Go too: nothing holds him there, a held key walks him off.
            if (RestartHold.PrimesFirstInput(cause)) AwaitFirstInput();
            MaybeFetchBoard();
            WarmFigureForRun();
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

        void IRunTimerListener.AttemptsChanged() { }


        void IRunTimerListener.Started() { }

        void IRunTimerListener.Split(int row) { OnCheckpointSplit(row); }

        void IRunTimerListener.StatsBuilt(SplitStats stats) { ApplyPracticeGolds(stats); SiteBoard.ApplyOwn(stats, SiteOwnNow()); }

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
            FigureLater();
            ClearRunPreview();
            DropUnkeptRecordings();
            if (_autoRestart.Value && _timer.Segment != null)
            {
                // The results panel shows the time (T-0036); the toast only
                // when the panel is off.
                if (_results == null || !_results.Open) Ctx.Notice.Show(Format(done.Duration) + (isPb ? "   NEW BEST" : ""), 1.2f);
                _autoRestartAt = Time.unscaledTime + AutoRestartDelay;
            }
        }

        private readonly List<bool> _dropPinned = new List<bool>();
        private readonly List<int> _dropOrder = new List<int>(), _dropIdx = new List<int>();
        private readonly HashSet<string> _dropped = new HashSet<string>();   // files already rewritten this session

        /// The kept rule on disk (T-0915): after a saved finish, the spot's own attempts on this route that are
        /// not the best, one of the last five, pinned or the run the comparison races now lose their recording;
        /// their times stay. The copies in memory keep theirs until the spot loads again.
        private void DropUnkeptRecordings()
        {
            Segment s = _timer.Segment;
            if (s == null) return;
            List<Attempt> mine = _timer.Attempts;
            HashSet<string> pins;
            if (!_timer.Store.TryLoadPins(s.Id, out pins)) return;   // a pinned one could be among them: at the next finish
            _dropPinned.Clear();
            int compared = -1;
            for (int i = 0; i < mine.Count; i++)
            {
                _dropPinned.Add(pins.Contains(FileNameOf(mine[i])));
                if (ReferenceEquals(mine[i], _timer.ReferenceAttempt)) compared = i;
            }
            RecordingDrop.Drops(mine, _dropPinned, compared, _dropOrder, _dropIdx);
            int n = 0;
            for (int k = 0; k < _dropIdx.Count; k++)
            {
                Attempt a = mine[_dropIdx[k]];
                string file = _timer.Store.FileFor(a);
                if (_dropped.Contains(file)) continue;
                if (_timer.Store.DropRecording(a)) { _dropped.Add(file); n++; }
            }
            if (n > 0)
                Ctx.Log.LogInfo("Practice recordings: dropped " + n + " of " + s.Id + " (kept: the best, the last five, pinned, the compared run; their times stay).");
        }

        // The timer's time format, as it always was here (TasModule uses it).
        public static string Format(float seconds) { return RunTimerModule.Format(seconds); }

        /// The abort key's function for the bridge's practice setup.
        private void AbortRun() { _timer.AbortRun(); }

        // --- the screen and the Edit HUD ----------------------------------------------------

        private UiScale HudUi { get { return Host.Hud.Settings.Scale(); } }

        /// The game's pause menu or a page of its Options is up: our words and dots at places in the world are
        /// drawn after the game's interface, so they would lie over its rows (T-2878). The lines are drawn before
        /// it and stay, outside a replay. Not while Edit HUD is open over the paused game: it shows play as it looks,
        /// but for an Options page F2 was pressed on, which stays up under it.
        private bool UnderPauseMenu
        {
            get { return MenuClose.PauseMenuOpen() && (OptionMenus.MenuOpen || Host.Hud.Widgets == null || !Host.Hud.Widgets.Editing); }
        }

        // The splits and results panels are Core (drawn before this).
        public override void DrawScreen()
        {
            if (!ViewsOn && !_camOn) return;   // run lines are Views' (T-0786); a replay has its bar without it (T-1251)
            DrawReplayRows();
            if (!UnderPauseMenu)
            {
                FitLabels();
                DrawReplayLabels();
                DrawLineMarkDots();
                DrawLineMarkLabels();
                DrawExtraLineLabels();
            }
            DrawBlackScreen();
            DrawReplayBar();   // at identity, in screen pixels (T-0783)
        }
    }
}
