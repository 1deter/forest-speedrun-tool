using System;
using System.Collections.Generic;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // What the practice file adds to the timer of record (T-0467).
    //
    // RunTimerModule (Core) times a run and shows its splits; it never names
    // a practice type (decisions.md *Two files*). Everything practice does
    // around a run - run lines, replay and the camera, checkpoint states,
    // the restart hold, the comparisons from another
    // runner or a LiveSplit file, a TAS replay - is a listener the practice
    // module sets. With none set (the run file alone) every answer is the
    // plain one: practice mode off, nothing to clear. The results panel is Core
    // (RunResultsModule, T-0526), so the run file shows it too.
    //
    // Every call goes through SafeRunTimerListener: a listener that throws
    // is logged (rate-limited) and answers its default, never able to
    // disable the timer of record.
    // ------------------------------------------------------------------

    /// Why an attempt is being dropped (RunTimerModule.Drop*).
    public enum DropKind
    {
        Rearm,          // a new arming over a running attempt
        Abort,          // the abort key
        SpotDeleted,
        Restart,
        LeftLevel,
        RunModeEnded,
        PlainSpot       // placed at a spot that is not timed
    }

    public interface IRunTimerListener
    {
        // --- questions ---------------------------------------------------------

        /// Practice mode is on (the practice file is loaded).
        bool PracticeOn { get; }
        /// The run being played is a TAS replay's: shown, never the runner's.
        bool NotRunnersRun { get; }
        /// The replay camera plays a run: no triggers are read.
        bool SuspendTriggers { get; }
        /// The run the replay camera plays when the panel shows its splits:
        /// the comparison, or another run of the timer's spot (null when
        /// none is watched); and its clock.
        Attempt WatchedRun { get; }
        /// The spot of a WATCHed attempt (saved or online, or the comparison after a Full load start)
        /// while it plays, whatever spot the timer has; null for the comparison of the timer's own spot
        /// or a free recording (T-1284).
        Segment WatchedSpot { get; }
        /// WatchedSpot is the website's copy, not a spot here (T-2662): the panel shows it also when the
        /// timer has the same spot in another version.
        bool WatchedSpotFromSite { get; }
        float WatchClock { get; }
        /// The replay camera plays a comparison (the results panel hides).
        bool ReplayCameraOn { get; }
        /// The results panel's RESTART key exists (the practice file's F7).
        bool CanRestartSpot { get; }
        /// The Runs tab is on screen.
        bool TabShowing { get; }
        /// The clock's dt this frame (a restart hold stands it).
        float ClockDt(float dt);

        // --- the comparisons from another runner / a LiveSplit file -----------

        Attempt ExternalReference(Reference kind);
        /// The comparison's split times, null = use the personal best's.
        float[] ExternalSplits(Reference kind);
        /// The runner's own best on the website is faster than `localBest`, the best run saved on this
        /// PC (null: none). `run` is then that run, null while its file is not here.
        bool SiteBestIsFaster(Attempt localBest, out Attempt run);
        /// The comparison's name, null = "Personal best".
        string ExternalName(Reference kind);
        /// Picks the next external comparison after `current`; false = none,
        /// the timer goes on to its own four.
        bool NextExternal(Reference current);

        // --- events ----------------------------------------------------------------

        /// About to arm: cancel the restart hold and its notice.
        void Arming();
        /// A split row clicked in a replay's timer (the cursor freed, T-0783): the
        /// replay jumps to `t` seconds into the watched run.
        void SeekWatch(float t);
        /// Armed: the board fetch, the linked file.
        void Armed(string cause);
        /// An attempt is about to be dropped (its line is kept, the
        /// auto-restart stopped); then it was (lines / preview cleared).
        void Dropping(DropKind why);
        void Dropped(DropKind why);
        /// A segment's attempts were loaded; the others' are comparisons
        /// only. Returns how many other runners there were.
        int AttemptsLoaded(Segment s, List<Attempt> others);
        /// The attempts or the reference changed (the Runs tab's list).
        void AttemptsChanged();
        /// The clock started (the replay watch begins).
        void Started();
        /// A checkpoint fired by its trigger (a gold, a checkpoint state).
        void Split(int row);
        /// The stats for a run are built (practice's golds join them).
        void StatsBuilt(SplitStats stats);

        // --- the end --------------------------------------------------------------------

        void RunFinishing(Attempt done);
        void TasFinished(Attempt done);
        void ResumedFinished(Attempt done);
        void RunFinished(Attempt done, bool isPb);
    }

    /// The listener behind a try / catch: a member that throws is warned
    /// about (once a minute at most per member) and answers its safe
    /// default; it is called again next time, so a passing glitch never
    /// disables the answers the timer needs (the timer of record outlives
    /// any practice feature). Null inside = nothing practice is there.
    public sealed class SafeRunTimerListener : IRunTimerListener
    {
        private readonly IRunTimerListener _l;
        private readonly ManualLogSource _log;
        private readonly Dictionary<string, float> _warnedAt = new Dictionary<string, float>();
        private const float WarnEvery = 60f;

        public SafeRunTimerListener(IRunTimerListener inner, ManualLogSource log)
        {
            _l = inner;
            _log = log;
        }

        private void Fail(string what, Exception e)
        {
            if (_log == null) return;
            float now = Time.realtimeSinceStartup, last;
            if (_warnedAt.TryGetValue(what, out last) && now - last < WarnEvery) return;
            _warnedAt[what] = now;
            _log.LogWarning("Run timer: the practice listener failed in " + what + " (its default answer is used; warned once a minute): " + e);
        }

        private bool Off(string what) { return _l == null; }

        public bool PracticeOn { get { if (Off("PracticeOn")) return false; try { return _l.PracticeOn; } catch (Exception e) { Fail("PracticeOn", e); return false; } } }
        public bool NotRunnersRun { get { if (Off("NotRunnersRun")) return false; try { return _l.NotRunnersRun; } catch (Exception e) { Fail("NotRunnersRun", e); return false; } } }
        public bool SuspendTriggers { get { if (Off("SuspendTriggers")) return false; try { return _l.SuspendTriggers; } catch (Exception e) { Fail("SuspendTriggers", e); return false; } } }
        public Attempt WatchedRun { get { if (Off("WatchedRun")) return null; try { return _l.WatchedRun; } catch (Exception e) { Fail("WatchedRun", e); return null; } } }
        public Segment WatchedSpot { get { if (Off("WatchedSpot")) return null; try { return _l.WatchedSpot; } catch (Exception e) { Fail("WatchedSpot", e); return null; } } }
        public bool WatchedSpotFromSite { get { if (Off("WatchedSpotFromSite")) return false; try { return _l.WatchedSpotFromSite; } catch (Exception e) { Fail("WatchedSpotFromSite", e); return false; } } }
        public float WatchClock { get { if (Off("WatchClock")) return 0f; try { return _l.WatchClock; } catch (Exception e) { Fail("WatchClock", e); return 0f; } } }
        public bool ReplayCameraOn { get { if (Off("ReplayCameraOn")) return false; try { return _l.ReplayCameraOn; } catch (Exception e) { Fail("ReplayCameraOn", e); return false; } } }
        public bool CanRestartSpot { get { if (Off("CanRestartSpot")) return false; try { return _l.CanRestartSpot; } catch (Exception e) { Fail("CanRestartSpot", e); return false; } } }
        public bool TabShowing { get { if (Off("TabShowing")) return false; try { return _l.TabShowing; } catch (Exception e) { Fail("TabShowing", e); return false; } } }

        public float ClockDt(float dt) { if (Off("ClockDt")) return dt; try { return _l.ClockDt(dt); } catch (Exception e) { Fail("ClockDt", e); return dt; } }

        public Attempt ExternalReference(Reference kind) { if (Off("ExternalReference")) return null; try { return _l.ExternalReference(kind); } catch (Exception e) { Fail("ExternalReference", e); return null; } }
        public bool SiteBestIsFaster(Attempt localBest, out Attempt run) { run = null; if (Off("SiteBestIsFaster")) return false; try { return _l.SiteBestIsFaster(localBest, out run); } catch (Exception e) { Fail("SiteBestIsFaster", e); run = null; return false; } }
        public float[] ExternalSplits(Reference kind) { if (Off("ExternalSplits")) return null; try { return _l.ExternalSplits(kind); } catch (Exception e) { Fail("ExternalSplits", e); return null; } }
        public string ExternalName(Reference kind) { if (Off("ExternalName")) return null; try { return _l.ExternalName(kind); } catch (Exception e) { Fail("ExternalName", e); return null; } }
        public bool NextExternal(Reference current) { if (Off("NextExternal")) return false; try { return _l.NextExternal(current); } catch (Exception e) { Fail("NextExternal", e); return false; } }

        public void Arming() { if (Off("Arming")) return; try { _l.Arming(); } catch (Exception e) { Fail("Arming", e); } }
        public void SeekWatch(float t) { if (Off("SeekWatch")) return; try { _l.SeekWatch(t); } catch (Exception e) { Fail("SeekWatch", e); } }
        public void Armed(string cause) { if (Off("Armed")) return; try { _l.Armed(cause); } catch (Exception e) { Fail("Armed", e); } }
        public void Dropping(DropKind why) { if (Off("Dropping")) return; try { _l.Dropping(why); } catch (Exception e) { Fail("Dropping", e); } }
        public void Dropped(DropKind why) { if (Off("Dropped")) return; try { _l.Dropped(why); } catch (Exception e) { Fail("Dropped", e); } }
        public int AttemptsLoaded(Segment s, List<Attempt> others) { if (Off("AttemptsLoaded")) return 0; try { return _l.AttemptsLoaded(s, others); } catch (Exception e) { Fail("AttemptsLoaded", e); return 0; } }
        public void AttemptsChanged() { if (Off("AttemptsChanged")) return; try { _l.AttemptsChanged(); } catch (Exception e) { Fail("AttemptsChanged", e); } }
        public void Started() { if (Off("Started")) return; try { _l.Started(); } catch (Exception e) { Fail("Started", e); } }
        public void Split(int row) { if (Off("Split")) return; try { _l.Split(row); } catch (Exception e) { Fail("Split", e); } }
        public void StatsBuilt(SplitStats stats) { if (Off("StatsBuilt")) return; try { _l.StatsBuilt(stats); } catch (Exception e) { Fail("StatsBuilt", e); } }

        public void RunFinishing(Attempt done) { if (Off("RunFinishing")) return; try { _l.RunFinishing(done); } catch (Exception e) { Fail("RunFinishing", e); } }
        public void TasFinished(Attempt done) { if (Off("TasFinished")) return; try { _l.TasFinished(done); } catch (Exception e) { Fail("TasFinished", e); } }
        public void ResumedFinished(Attempt done) { if (Off("ResumedFinished")) return; try { _l.ResumedFinished(done); } catch (Exception e) { Fail("ResumedFinished", e); } }
        public void RunFinished(Attempt done, bool isPb) { if (Off("RunFinished")) return; try { _l.RunFinished(done, isPb); } catch (Exception e) { Fail("RunFinished", e); } }
    }
}
