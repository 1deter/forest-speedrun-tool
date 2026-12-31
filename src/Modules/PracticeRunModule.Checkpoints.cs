using System.Collections;
using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Checkpoint states and "Restart from checkpoint" ("saveloc", like KSF
    // surf; author, QA Discord 2026-09-26 - full-run practice per category).
    //
    // - Checkpoint states (Practice > EDIT, OFF by default): as a practice run
    //   fires a checkpoint, a Quick-load state is captured for it
    //   (SavestateModule.CaptureCheckpointState: no memory clean-up, the
    //   file written on a worker thread). Still a hitch - the level is
    //   serialized on the main thread - so the option says so. Never in run
    //   mode, never with a menu open, and a capture still running skips the
    //   next one. Newest wins (Data/CheckpointStates says why).
    // - Restart from checkpoint N (a button per checkpoint, and a hotkey,
    //   unbound): Quick-loads the state and resumes the run with the clock
    //   at the moment it was captured, the earlier checkpoints fired
    //   (SplitSequence.Resume) and the split times of the run that captured
    //   it.
    // - A resumed run is practice: never saved as an attempt (no PB, last,
    //   average, PB chance, upload). The segments it runs live are kept as
    //   gold candidates (runs/<id>/checkpoint-segments.txt) and lower the
    //   best segments / sum of best.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private SavestateModule _savestates;
        private ConfigEntry<bool> _cpCapture;

        // The checkpoint restarted from last (the hotkey's).
        private int _cpLast = -1;
        private string _cpLastFor = "";   // the spot it was: the key never takes it to another one
        private int CpLast { get { return _timer.Segment != null && _timer.Segment.Id == _cpLastFor ? _cpLast : -1; } }
        private bool _cpRestoring;
        // Auto-restart after a resumed run: back to its checkpoint.
        private int _autoRestartCheckpoint = -1;

        private List<PracticeSegment> _practiceSegs = new List<PracticeSegment>();

        // The section's text, rebuilt in Tick when dirty.
        private bool _cpDirty = true;
        private float _cpNextRefresh;
        private readonly List<int> _cpUsable = new List<int>();
        private readonly List<GUIContent> _cpButtons = new List<GUIContent>();
        private readonly List<GUIContent> _cpLines = new List<GUIContent>();
        private bool[] _cpRowUsable = new bool[0];
        private int _cpRows;
        private string _cpBuiltFor = "";
        private readonly GUIContent _cpStatus = new GUIContent("");
        private readonly GUIContent _cpHeader = new GUIContent("");

        private void InitCheckpoints(ModuleContext ctx)
        {
            _savestates = Host.Find<SavestateModule>();
            _cpCapture = ctx.Config.Bind("Runs", "CaptureAtCheckpoints", false,
                "Capture a Quick-load savestate as each checkpoint of a practice run fires, for Restart from checkpoint. " +
                "Each capture is a short hitch in that run. Never in run mode.");
        }

        private bool Resumed { get { return _timer.Run.ResumedFrom >= 0; } }

        // --- capture -----------------------------------------------------------

        /// A checkpoint fired by its trigger (not F12) during a running run.
        private void OnCheckpointSplit(int row)
        {
            if (_timer.Segment == null) return;
            RecordPracticeSegment(row);

            if (_cpCapture == null || !_cpCapture.Value || _savestates == null) return;
            if (Ctx.Run.Active) return;   // never in run mode (it locks savestates anyway)
            // A cave's enter / exit split fires as its door takes the player: captured once it lets go.
            if (CaveDoorWalk.On) Ctx.Runner.StartCoroutine(CaptureAfterDoor(row, _timer.Segment, _timer.Run.Splits.Count, _timer.Run.Recorder.Elapsed));
            else CaptureCheckpoint(row);
        }

        /// The clock and the splits are read then, so the state resumes at the moment it holds. Not
        /// when the run has ended, begun again or reached the next checkpoint meanwhile: that one's is newer.
        private IEnumerator CaptureAfterDoor(int row, Segment seg, int splits, float clock)
        {
            while (true)
            {
                if (!ReferenceEquals(_timer.Segment, seg) || _timer.Run.Recorder.State != RunRecorder.RunState.Running ||
                    _timer.Run.Splits.Count != splits || _timer.Run.Recorder.Elapsed < clock) yield break;
                if (!CaveDoorWalk.On) break;
                clock = _timer.Run.Recorder.Elapsed;
                yield return null;
            }
            if (!Ctx.Run.Active) CaptureCheckpoint(row);
        }

        private void CaptureCheckpoint(int row)
        {
            Segment seg = _timer.Segment;
            int index = row;
            float askedElapsed = _timer.Run.Recorder.Elapsed;
            float askedAt = Time.realtimeSinceStartup;
            float[] splits = _timer.Run.Splits.ToArray();
            string route = _timer.ArmedRoute;
            List<KeyValuePair<int, int>> baseline = new List<KeyValuePair<int, int>>(_timer.Run.ReferencedItemIds.Count);
            for (int i = 0; i < _timer.Run.ReferencedItemIds.Count; i++)
                baseline.Add(new KeyValuePair<int, int>(_timer.Run.ReferencedItemIds[i], _timer.Run.Baseline.AmountOf(_timer.Run.ReferencedItemIds[i])));
            // what each item-change split counts from now, this checkpoint's own change counted (T-1340)
            List<KeyValuePair<int, int>> marks = null;
            List<int> moved = null;
            if (HasItemChange(seg))
            {
                marks = new List<KeyValuePair<int, int>>(_timer.Run.ReferencedItemIds.Count);
                moved = new List<int>();
                for (int i = 0; i < _timer.Run.ReferencedItemIds.Count; i++)
                {
                    int id = _timer.Run.ReferencedItemIds[i];
                    marks.Add(new KeyValuePair<int, int>(id, _timer.Run.Baseline.MarkOf(id)));
                    if (_timer.Run.Baseline.Moved(id)) moved.Add(id);
                }
            }

            _savestates.CaptureCheckpointState(seg, index, delegate(SavestateBridge.Result r)
            {
                CheckpointState st = new CheckpointState();
                st.Index = index;
                st.Route = route;
                st.CapturedUtc = System.DateTime.UtcNow;
                // The clock when the level was serialized: the frames the
                // capture took count for the resumed run too.
                float late = r.SerializedAt >= 0f ? r.SerializedAt - askedAt : 0f;
                st.ResumeAt = askedElapsed + Mathf.Max(0f, late);
                st.Splits = splits;
                st.Baseline.AddRange(baseline);
                if (marks != null) st.Marks.AddRange(marks);
                if (moved != null) st.Moved.AddRange(moved);
                return st.Write();
            }, delegate(string error)
            {
                _cpDirty = true;
                if (error == null) return;
                if (error == NoticeRules.InADoor)
                {
                    // Take at a door in the few frames before the level was read: again once it lets go.
                    Ctx.Runner.StartCoroutine(CaptureAfterDoor(row, seg, splits.Length, askedElapsed));
                    return;
                }
                Ctx.Log.LogInfo("Run '" + seg.Id + "': checkpoint " + (index + 1) + " state not captured - " + error + ".");
                _cpStatus.text = "Checkpoint " + (index + 1) + " not captured: " + error + ".";
            });
        }

        /// A segment run live after a resume: a gold candidate.
        private void RecordPracticeSegment(int row)
        {
            if (!Resumed || _timer.Segment == null) return;
            float seconds = PracticeGolds.LiveSegment(_timer.Times, _timer.Run.ResumedFrom, row);
            if (float.IsNaN(seconds)) return;
            PracticeSegment p = new PracticeSegment();
            p.Route = _timer.ArmedRoute;
            p.Utc = System.DateTime.UtcNow;
            p.Row = row;
            p.Seconds = seconds;
            _practiceSegs.Add(p);
            _timer.Store.AddPracticeSegment(_timer.Segment.Id, p);
        }

        private void LoadPracticeSegments(string id)
        {
            _practiceSegs = _timer.Store.LoadPracticeSegments(id);
            _cpDirty = true;
        }

        /// Golds from checkpoint practice and unfinished attempts, merged into freshly built stats.
        private void ApplyPracticeGolds(SplitStats st)
        {
            if (st == null) return;
            if (_practiceSegs.Count > 0) PracticeGolds.Apply(st, _practiceSegs, _timer.ArmedRoute);
            // Segments of attempts reset before the end count too (LiveSplit).
            PracticeGolds.ApplyUnfinished(st, _timer.Unfinished, _timer.ArmedRoute);
        }

        // --- restart from a checkpoint -----------------------------------------

        /// The key's clock for its hold (T-0516): the time played since the
        /// checkpoint it would restore (author 2026-12-12: from the
        /// checkpoint's time, not the run's; short of it, the run's clock). -1 (a tap) when it would not
        /// restore one. Read on a key press only (the state's file).
        private long CheckpointKeyAttemptMs()
        {
            if (_timer == null || _timer.Segment == null || _savestates == null) return -1;
            long timerMs = Ctx.Timer != null ? Ctx.Timer.TimerMs() : -1;
            if (timerMs < 0) return -1;
            if (_cpDirty) RefreshCheckpointRows();
            int pick = CheckpointFiles.PickForHotkey(_cpUsable, CpLast);
            if (pick < 0) return -1;
            string error;
            CheckpointState st = _savestates.ReadCheckpointState(_timer.Segment, pick, out error);
            return st == null ? -1 : HoldGuard.SinceCheckpointMs(timerMs, st.ResumeAt);
        }

        private void RestartFromCheckpointKey()
        {
            if (_cpDirty) RefreshCheckpointRows();
            int pick = CheckpointFiles.PickForHotkey(_cpUsable, CpLast);
            if (pick < 0)
            {
                Ctx.Notice.Show(NoticeKind.NotDone, "NOT RESTARTED", NoticeRules.CheckpointWhy(_timer.Segment != null));
                return;
            }
            RestartFromCheckpoint(pick);
        }

        private void CheckpointMessage(string text)
        {
            _cpStatus.text = text;
            if (!TabShowing) Ctx.Notice.Show(NoticeKind.NotDone, "NOT RESTARTED", NoticeRules.Grey(text));
        }

        private void RestartFromCheckpoint(int index)
        {
            if (Ctx.Run.Refuse("savestates", "restart from checkpoint")) { CheckpointMessage(Ctx.Run.RefusedText("Restart from checkpoint")); return; }
            if (_timer.Segment == null) { CheckpointMessage(NoticeRules.CheckpointWhy(false)); return; }
            if (_savestates == null) { CheckpointMessage("Savestates not available."); return; }
            if (_cpRestoring || _savestates.Busy) { CheckpointMessage("Still busy."); return; }
            // As a restart (T-1139): a Quick load over the game's own loading screen once left it up for good.
            if (GameLoading.UnderWay)
            {
                Ctx.Log.LogInfo("Run '" + _timer.Segment.Id + "': restart from checkpoint " + (index + 1) + " refused, the game's loading screen is still up.");
                CheckpointMessage("Still busy.");
                return;
            }

            string error;
            CheckpointState st = _savestates.ReadCheckpointState(_timer.Segment, index, out error);
            string why = st == null ? error : st.Check(_timer.Segment.RouteFingerprint(), _timer.Segment.Checkpoints.Count);
            if (why != null) { CheckpointMessage(NoticeRules.CheckpointFailed(index, why)); _cpDirty = true; return; }

            // The run in progress ends here, as a restart's does.
            _autoRestartAt = 0f;
            if (_timer.Run.Recorder.State == RunRecorder.RunState.Running)
                Ctx.Log.LogInfo("Run '" + _timer.Segment.Id + "': aborted - restarting from checkpoint " + (index + 1) + ".");
            KeepFailed();
            _timer.RecordUnfinished("restart from checkpoint");
            _timer.Run.Recorder.Abort();
            _timer.HasDelta = false;
            ClearRunPreview();
            _timer.MarkSplitsDirty();

            Segment seg = _timer.Segment;
            _cpRestoring = true;
            _cpLast = index;
            _cpLastFor = seg.Id;
            _cpStatus.text = "";   // the load is on screen; only a failure is said (T-1068)
            Ctx.Log.LogInfo("Run '" + seg.Id + "': restoring checkpoint " + (index + 1) + "/" + seg.Checkpoints.Count + "'s state (captured " +
                            st.CapturedUtc.ToString("yyyy-MM-dd HH:mm:ss") + " UTC, clock " + Format(st.ResumeAt) + ").");
            _savestates.RestoreCheckpointState(seg, index, delegate(string err)
            {
                _cpRestoring = false;
                if (!ReferenceEquals(_timer.Segment, seg) || !Enabled) return;
                if (err != null)
                {
                    Ctx.Log.LogWarning("Run '" + seg.Id + "': checkpoint " + (index + 1) + " not restored - " + err + ".");
                    CheckpointMessage(NoticeRules.CheckpointFailed(index, err));
                    _timer.ArmRun("checkpoint restore failed");
                    return;
                }
                ResumeFrom(st);
            });
        }

        private static bool HasItemChange(Segment s)
        {
            if (s.End.IsItemChange) return true;
            for (int i = 0; i < s.Checkpoints.Count; i++) if (s.Checkpoints[i].IsItemChange) return true;
            return false;
        }

        private void ResumeFrom(CheckpointState st)
        {
            _timer.ArmRun("checkpoint restore");   // a fresh attempt on this segment and route
            WarmFigure();   // it runs from the next line on: no frame between for what a finish left waiting (T-2205)

            // The timer takes the captured clock, splits, baseline and sequence
            // (Data/RunTimer.Resume).
            _timer.Run.Resume(st.Index, st.ResumeAt, st.Splits, st.Baseline, st.Marks.Count > 0 ? st.Marks : null, st.Moved, PlayerPosition(), _timer.Live);
            BuildWatch.RunBegan();
            _timer.ResetSplits();
            for (int i = 0; i < st.Splits.Length && i < _timer.Times.Length; i++) { _timer.Times[i] = st.Splits[i]; _timer.LoadsAt[i] = 0f; }
            // The live delta goes on from where the comparison reached this checkpoint.
            _timer.AnchorDelta(st.Index);
            _ghostHint = 0;

            BeginRestartHold("checkpoint " + (st.Index + 1), true);
            if (!_restartHold.Holding) _timer.Status = "running from checkpoint " + (st.Index + 1) + "/" + _timer.Segment.Checkpoints.Count + " at " + Format(st.ResumeAt);
            _cpStatus.text = "";
            Ctx.Log.LogInfo("Run '" + _timer.Segment.Id + "': resumed from checkpoint " + (st.Index + 1) + "/" + _timer.Segment.Checkpoints.Count +
                            " at " + Format(st.ResumeAt) + " - practice: not saved as a run, its live segments can be golds.");
        }

        /// The end of a resumed run: its last segment may be a gold; the run
        /// itself is not kept.
        private void FinishResumedRun(Attempt done)
        {
            _timer.FinishSplits(done);
            RecordPracticeSegment(_timer.Times.Length - 1);
            int from = _timer.Run.ResumedFrom;
            if (_results != null) _results.Show(done, null, from);   // `_timer.Stats` are still from before it
            _timer.Run.ClearResumed();
            _timer.Status = "finished from checkpoint " + (from + 1) + ": " + Format(done.Duration) + " (practice - not a PB)";
            _timer.SelectReference();
            ClearRunPreview();
            Ctx.Log.LogInfo("Run '" + done.AnchorLabel + "': finished from checkpoint " + (from + 1) + " at " + Format(done.Duration) +
                            " - practice, not saved as a run.");
            if (_autoRestart.Value && _timer.Segment != null)
            {
                if (_results == null || !_results.Open) Ctx.Notice.Show(Format(done.Duration) + "   (from checkpoint " + (from + 1) + ")", 1.2f);
                _autoRestartAt = Time.unscaledTime + AutoRestartDelay;
                _autoRestartCheckpoint = from;
            }
        }

        // --- the Runs tab section ----------------------------------------------

        private void RefreshCheckpointText()
        {
            if (!_cpDirty && !(TabShowing && Time.unscaledTime >= _cpNextRefresh)) return;
            if (!_cpDirty && !TabShowing) return;
            RefreshCheckpointRows();
        }

        private void RefreshCheckpointRows()
        {
            _cpDirty = false;
            _cpNextRefresh = Time.unscaledTime + 5f;   // "today" / files captured by another run
            _cpUsable.Clear();

            Segment s = _timer.Segment;
            int cps = s != null ? s.Checkpoints.Count : 0;
            _cpRows = cps;
            string key = s != null ? s.Id + "|" + _timer.ArmedRoute : "";
            if (key != _cpBuiltFor) { _cpBuiltFor = key; _cpStatus.text = ""; }

            if (s == null) { _cpHeader.text = ""; return; }
            if (cps == 0) { _cpHeader.text = "Checkpoint states: this segment has no checkpoints."; return; }

            List<int> onDisk = _savestates != null ? _savestates.CheckpointStatesOf(s) : new List<int>();
            if (_cpRowUsable.Length != cps) _cpRowUsable = new bool[cps];
            while (_cpButtons.Count < cps) { _cpButtons.Add(new GUIContent("")); _cpLines.Add(new GUIContent("")); }

            string route = s.RouteFingerprint();
            System.DateTime now = System.DateTime.Now;
            for (int i = 0; i < cps; i++)
            {
                _cpButtons[i].text = "Restart from " + (i + 1);
                _cpRowUsable[i] = false;
                string name = s.SplitName(i);
                if (!onDisk.Contains(i)) { _cpLines[i].text = name + ": no state yet"; continue; }

                string error;
                CheckpointState st = _savestates.ReadCheckpointState(s, i, out error);
                string why = st == null ? error : st.Check(route, cps);
                if (why != null) { _cpLines[i].text = name + ": " + why; continue; }

                _cpRowUsable[i] = true;
                _cpUsable.Add(i);
                string when = RunDates.WhenUtc(st.CapturedUtc, now);
                _cpLines[i].text = name + ": " + Format(st.ResumeAt) + (when.Length > 0 ? ", " + when : "") +
                                   (i == CpLast ? "  (the hotkey's)" : "");
            }
            _cpHeader.text = _cpUsable.Count == 0 ? "No states yet." : _cpUsable.Count + " of " + cps + " states";
        }

    }
}
