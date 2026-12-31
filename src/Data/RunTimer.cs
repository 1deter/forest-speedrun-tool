using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The timer of record's state machine (T-0467).
    //
    // One armed segment, run through: Armed (waiting for the start
    // trigger to be crossed) -> Running (checkpoints split in order, the
    // end finishes) -> Idle. It composes the pieces that already had their
    // own tests - RunRecorder (the clock, the samples), TriggerEvaluator
    // (the start), SplitSequence (checkpoints, then the end),
    // OccurrenceGate (one occurrence under several event names moves the
    // run once), AutoSplitWatch (an imported LiveSplit's autosplits) - and
    // is the order they are driven in each frame: the wiring that lived in
    // PracticeRunModule with no test.
    //
    // Pure: it knows nothing of the game. What the frame needs from the
    // game comes in as parameters (position, speed, dt, loading, the
    // inventory, the event feed); what the module does about a start, a
    // split or a finish goes out through ITimerSink, called synchronously
    // in the order the old module did it (a split's elapsed time is read
    // before the recorder ticks, a replay event is recorded before the
    // occurrence gate).
    // ------------------------------------------------------------------

    /// The game's events as the timer reads them (Game/GameEvents).
    public interface ITimerEvents
    {
        int Count { get; }
        string NameAt(int index);
        /// The event is another name for the occurrence before it.
        bool CompanionAt(int index);
    }

    /// What the owner does about what the timer found.
    public interface ITimerSink
    {
        /// Item triggers are in use: make the inventory fresh before the
        /// baseline is captured.
        void RefreshInventory();
        /// A new event, before the occurrence gate (the companion carries
        /// the detail).
        void EventSeen(int index, Vector3 position);
        /// The start trigger was crossed; the clock runs.
        void Started();
        /// A checkpoint fired: `row` (0-based) at `t`.
        void Split(int row, float t);
        /// The end fired with a checkpoint outstanding; `next` is its index.
        void EndBlocked(int next, Trigger outstanding);
        /// The end fired with every checkpoint done; call Finish().
        void Finished();
        /// An autosplit matched (once per frame at most), before its split.
        void AutoSplit(string why);
        /// The frame's dt as the clock may take it (a restart hold stands
        /// the clock).
        float ClockDt(float dt);
    }

    /// What F12 did. Refused: an official run (run mode's, the run file
    /// alone) starts and ends by its category's rule, never by hand.
    public enum ManualStep { None, Started, Split, Finish, Refused }

    /// What the splits, the delta, the ghost and the lines compare against.
    /// The first four are the runner's own attempts; Runner and LiveSplit are
    /// another runner's times and a LiveSplit file's (the practice file);
    /// Board is a run picked from a category's board in the run file's Runs
    /// tab (T-0545), times only like LiveSplit.
    public enum Reference { Best, Last, Average, BestSegments, Runner, LiveSplit, Board }

    public sealed class RunTimer
    {
        public readonly RunRecorder Recorder = new RunRecorder();
        public readonly SplitSequence Sequence = new SplitSequence();
        public readonly AutoSplitWatch Auto = new AutoSplitWatch();
        public readonly ItemSnapshot Baseline = new ItemSnapshot();
        public readonly List<int> ReferencedItemIds = new List<int>();
        /// Elapsed at each checkpoint that fired (or was skipped by hand).
        public readonly List<float> Splits = new List<float>();

        private readonly OccurrenceGate _occurrence = new OccurrenceGate();
        private TriggerState _startState;
        private int _eventsSeen;
        private int _autoFrame = -1;
        private bool _skipDt;
        private bool _clockRan;
        private int _controlFrame = -1;
        private int _resumedFrom = -1;

        /// The segment armed (set by Arm).
        public Segment Segment { get; private set; }

        /// The checkpoint a resumed run began after, -1 for a full run.
        public int ResumedFrom { get { return _resumedFrom; } }

        public RunRecorder.RunState State { get { return Recorder.State; } }
        public float Elapsed { get { return Recorder.Elapsed; } }
        public float Lrt { get { return Recorder.Lrt; } }
        public int Next { get { return Sequence.Next; } }
        public bool OnlyEndLeft { get { return Sequence.OnlyEndLeft; } }

        // --- who times it (Data/RunTiming's rules, applied) -----------------------

        /// Who armed the run: practice mode, or a run spot's run start in run mode,
        /// which times it whatever practice mode says.
        public ArmSource Source { get; private set; }

        /// The timer works: practice mode on, or a run mode run while run mode is on.
        public bool Timing(bool practiceOn, bool runModeActive)
        {
            return RunTiming.TimingOn(practiceOn, Source, runModeActive);
        }

        /// An official run: armed by run mode with the practice file not
        /// loaded. F12 never starts or finishes it (T-0536).
        public bool Official(bool practiceOn)
        {
            return RunTiming.Official(practiceOn, Source);
        }

        private ArmSource OwnSource(bool practiceOn)
        {
            return practiceOn ? ArmSource.Practice : ArmSource.None;
        }

        /// The player was placed at a spot: a timed one is armed for `source`
        /// (decided from practice mode and whether it is a run spot's run start); a plain
        /// one is a teleport, not a run - the source falls back to practice mode's.
        public void Placed(bool timed, ArmSource source, bool practiceOn)
        {
            Source = timed ? source : OwnSource(practiceOn);
            _clockRan = false;   // a new placement (a new-game start, a run spot's restart): a new run
        }

        /// The clock has started since the run was placed (Placed) - it may
        /// be running, aborted or finished by now. An arming does not clear
        /// it: that is what keeps an official run from being armed twice.
        public bool ClockRan { get { return _clockRan; } }

        /// May the segment be armed (again)? Not an official run whose clock
        /// already ran (RunTiming.RearmAfterAbort, T-0536): the next official
        /// run only comes from a new placement - a new-game start, a run spot's restart.
        public bool CanArm(bool practiceOn)
        {
            return RunTiming.RearmAfterAbort(Official(practiceOn), _clockRan);
        }

        /// The runner's abort ([): the run stops. Rearm when the caller is to
        /// arm the segment again (practice; an official run that has not
        /// started); for an official run whose clock ran, however often it
        /// is pressed, Ended when this press stopped its running clock and
        /// Over when nothing was running (finished, or aborted before:
        /// T-0647).
        public AbortOutcome AbortByRunner(bool practiceOn)
        {
            bool running = Recorder.State == RunRecorder.RunState.Running;
            Recorder.Abort();
            return RunTiming.AfterAbort(CanArm(practiceOn), running);
        }

        /// Run mode ended: true when it timed the run and practice mode is off
        /// (the run file alone), so the run must be dropped. The source goes
        /// back to practice mode's either way.
        public bool RunModeEnded(bool practiceOn)
        {
            bool drop = RunTiming.DropOnRunModeEnd(practiceOn, Source);
            Source = OwnSource(practiceOn);
            _clockRan = false;
            return drop;
        }

        /// The run was dropped (left the level, the spot deleted): a run mode
        /// run's timing went with it; the next run start arms again.
        public void Released(bool practiceOn)
        {
            if (Source == ArmSource.RunMode) Source = OwnSource(practiceOn);
            _clockRan = false;
        }

        // --- what run mode reads (IRunTimer) ------------------------------------------

        /// The running timer in ms, -1 when none.
        public long TimerMs()
        {
            return Recorder.State == RunRecorder.RunState.Running ? (long)Math.Round(Recorder.Elapsed * 1000.0) : -1;
        }

        /// Every ms of load the timer has counted, ever (run mode's `load`
        /// lines take the difference over one load).
        public long TimedLoadMs()
        {
            return (long)Math.Round(Recorder.LoadClock.Ever * 1000.0);
        }

        // --- arming -----------------------------------------------------------

        /// A fresh attempt on `s`. The start trigger is primed on its first
        /// evaluation (standing in the start zone after a teleport does not
        /// start the run); events that fired before now are not ours.
        public void Arm(Segment s, string route, Vector3 anchor, IItemCounts live, int eventCount, ITimerSink sink)
        {
            Segment = s;
            _settleTail = _bagTail = 0;
            TriggerEvaluator.Reset(ref _startState);
            _resumedFrom = -1;   // a full run unless Resume says otherwise
            _skipDt = false;
            _controlFrame = -1;
            Splits.Clear();
            _eventsSeen = eventCount;

            CollectReferencedItemIds(s);
            if (ReferencedItemIds.Count > 0 && sink != null) sink.RefreshInventory();
            Baseline.Capture(live, ReferencedItemIds);

            Recorder.Route = route;
            Recorder.Arm(anchor, s.Id);
        }

        /// Run mode armed this run in the frame control arrived (a new-game
        /// start, T-0536; call right after Arm, `frameCount` = that frame).
        /// The arming runs before the event readers and the timer's Frame
        /// of the same frame, so:
        ///  - the start trigger is primed here, with no event: a start
        ///    event in this very frame (a key held when control arrives)
        ///    is then a rising edge and starts the clock in this frame,
        ///    not a first look that only primes;
        ///  - `startNow` (the category's clock starts at control) starts
        ///    the clock here instead, with no start event;
        ///  - this frame's dt is not the run's: it is the length of the
        ///    frame before control. A clock started in this frame reads 0
        ///    at its end.
        public void ArmedAtControl(PlayerBody body, IItemCounts live, int frameCount, bool startNow)
        {
            if (Recorder.State != RunRecorder.RunState.Armed || Segment == null) return;
            _controlFrame = frameCount;
            if (startNow) StartNow(body.At, live);
            else TriggerEvaluator.Crossed(Segment.Start, ref _startState, body, live, null, Baseline);
        }

        /// The feed was reset or nothing is armed: events up to now are not
        /// ours to act on later.
        public void SyncEvents(int count)
        {
            _eventsSeen = count;
        }

        private void CollectReferencedItemIds(Segment s)
        {
            ReferencedItemIds.Clear();

            AddItemId(s.Start);
            AddItemId(s.End);
            for (int i = 0; i < s.Checkpoints.Count; i++) AddItemId(s.Checkpoints[i]);

            // Autosplit items are read every frame like item triggers.
            Auto.Configure(s.AutoSplit);
            for (int i = 0; i < Auto.ItemIds.Count; i++)
                if (!ReferencedItemIds.Contains(Auto.ItemIds[i])) ReferencedItemIds.Add(Auto.ItemIds[i]);
        }

        private void AddItemId(Trigger t)
        {
            if (t.Kind != TriggerKind.Item) return;
            if (ReferencedItemIds.Contains(t.ItemId)) return;
            ReferencedItemIds.Add(t.ItemId);
        }

        // --- the frame ----------------------------------------------------------

        /// Set by the owner before each Frame: a restore is still putting the
        /// captured items back in the hands, so an item count that moves now is
        /// no change of the runner's (ItemSnapshot.Track; T-1340).
        public bool ItemsSettling;

        /// Frames the settling goes on after the owner last said so. The owner
        /// reads it in Update, and the equips land in coroutines after Update: the
        /// last one can end its restore in the same step, so the count it moved is
        /// first seen a frame after the flag went off. Two frames cover it.
        public const int SettleTail = 2;
        private int _settleTail;
        private bool Settling { get { return ItemsSettling || _settleTail > 0; } }

        /// Set with ItemsSettling: the end of a replay is putting the watcher's own bag back
        /// (T-1350), after the spot was armed again with the loaded start's bag in place. Until it
        /// is there no item trigger is judged or primed (nor in the tail, as above); then what the
        /// bag holds is the start count (T-1349).
        public bool BagReturning;
        private int _bagTail;

        /// The bag is coming back in a frame that is not timed (another replay is on): the start
        /// count is still owed when the frames go on.
        public void BagReturningUnseen()
        {
            _bagTail = _settleTail = SettleTail + 1;
        }

        /// One frame of an armed or running segment: the triggers, then the
        /// clock. Once with no event, or once per event that fired since the
        /// last frame - so two cutscenes starting in one frame both count.
        /// Events are instants: satisfied only in the pass that carries
        /// them, which gives the rising edge by itself.
        public void Frame(PlayerBody body, float speed, float dt, bool loading, IItemCounts live,
                          ITimerEvents events, int frameCount, ITimerSink sink)
        {
            int count = events.Count;
            if (_eventsSeen > count) _eventsSeen = count;
            if (BagReturning) _bagTail = SettleTail + 1;
            if (_bagTail > 0 && --_bagTail == 0) Baseline.Retake(live, ReferencedItemIds);
            if (ItemsSettling) _settleTail = SettleTail + 1;
            if (_settleTail > 0) _settleTail--;
            if (ReferencedItemIds.Count > 0) Baseline.Track(live, ReferencedItemIds, Settling);

            if (_eventsSeen == count) Evaluate(body, null, live, sink);
            while (_eventsSeen < count)
            {
                // One occurrence under several names (cave-enter-cave06 +
                // cave-enter, crafted-bomb-timed + crafted) moves the run
                // on once (OccurrenceGate).
                int at = _eventsSeen++;
                string fired = events.NameAt(at);
                sink.EventSeen(at, body.At);   // before the gate: the companion carries the detail
                if (!_occurrence.Evaluate(events.CompanionAt(at))) continue;
                RunRecorder.RunState stateBefore = Recorder.State;
                int splitsBefore = Splits.Count;
                Evaluate(body, fired, live, sink);
                if (Auto.Any && Recorder.State == RunRecorder.RunState.Running && Auto.OnEvent(fired))
                    AutoSplit(body, fired, live, frameCount, sink);
                if (Recorder.State != stateBefore || Splits.Count != splitsBefore) _occurrence.Moved();
            }
            if (Auto.ItemIds.Count > 0 && Recorder.State == RunRecorder.RunState.Running)
            {
                if (Settling) Auto.Absorb(live);   // the restore's hands coming back split nothing
                else if (Auto.OnItems(live)) AutoSplit(body, "an item", live, frameCount, sink);
            }

            // The first frame after a checkpoint resume holds the restore.
            // Nor does the frame control arrived in count (ArmedAtControl).
            float d = _skipDt || frameCount == _controlFrame ? 0f : dt;
            _skipDt = false;
            d = sink.ClockDt(d);
            // Load-removed time: the game's load state this frame.
            Recorder.LoadingNow = loading;
            Recorder.Tick(body.At, speed, d, null);
        }

        private void Evaluate(PlayerBody body, string firedEvent, IItemCounts live, ITimerSink sink)
        {
            IItemCounts items = _bagTail > 0 ? null : live;   // null: not the runner's bag yet
            if (Recorder.State == RunRecorder.RunState.Armed)
            {
                // Crossing, not entering: the spawn usually sits inside
                // the start zone, so the run begins when you leave it.
                if (TriggerEvaluator.Crossed(Segment.Start, ref _startState, body, items, firedEvent, Baseline))
                {
                    StartNow(body.At, live);
                    Sequence.PrimeZone(body, Segment.Start, !_startState.InitialValue);
                    sink.Started();
                }
            }
            else if (Recorder.State == RunRecorder.RunState.Running)
            {
                switch (Sequence.Evaluate(body, items, firedEvent, Baseline))
                {
                    case SplitEvent.Split:
                        Splits.Add(Recorder.Elapsed);
                        sink.Split(Splits.Count - 1, Recorder.Elapsed);
                        break;

                    case SplitEvent.EndBlocked:
                        sink.EndBlocked(Sequence.Next, Sequence.Current);
                        break;

                    case SplitEvent.Finished:
                        sink.Finished();
                        break;
                }
            }
        }

        /// The ASL splits once per update, whatever else also matched.
        private void AutoSplit(PlayerBody body, string why, IItemCounts live, int frameCount, ITimerSink sink)
        {
            if (frameCount == _autoFrame) return;
            _autoFrame = frameCount;
            sink.AutoSplit(why);
            Evaluate(body, Segment.AutoSplitEvent, live, sink);
        }

        // --- starting, advancing, ending ------------------------------------------

        /// The clock starts now (the start fired, or F12 while armed). What
        /// is held now is the autosplitter's baseline.
        public void StartNow(Vector3 pos, IItemCounts live)
        {
            Baseline.MarkAll(live, ReferencedItemIds);   // item-change splits count from here (T-1340)
            Auto.Begin(live);
            Recorder.ForceStart(pos);
            Sequence.Begin(Segment.Checkpoints, Segment.End);
            if (Recorder.State == RunRecorder.RunState.Running) _clockRan = true;
        }

        /// F12: start when armed; split (and skip the checkpoint) while
        /// checkpoints are left; finish when only the end is. None when
        /// nothing is armed. A Finish is the caller's to carry out.
        /// `official` (a run armed by run mode, the run file alone -
        /// T-0536): the clock starts and ends by the category's rule, so
        /// F12 never starts or finishes it and never skips a checkpoint an
        /// event fires - it only moves a runner's own manual split.
        /// Refused otherwise.
        public ManualStep Advance(Vector3 pos, IItemCounts live, bool official)
        {
            if (Recorder.State == RunRecorder.RunState.Armed)
            {
                if (Segment == null) return ManualStep.None;
                if (official) return ManualStep.Refused;
                StartNow(pos, live);
                return ManualStep.Started;
            }
            if (Recorder.State != RunRecorder.RunState.Running) return ManualStep.None;

            if (official && (Segment == null || Sequence.OnlyEndLeft || Sequence.Current.Kind != TriggerKind.Manual))
                return ManualStep.Refused;

            if (Segment != null && !Sequence.OnlyEndLeft)
            {
                Splits.Add(Recorder.Elapsed);
                Sequence.SkipCheckpoint();
                return ManualStep.Split;
            }
            return ManualStep.Finish;
        }

        /// The attempt, finished; null when none was running.
        public Attempt Finish()
        {
            return Recorder.Finish();
        }

        public void Abort()
        {
            Recorder.Abort();
        }

        /// A run from a checkpoint state (Data/CheckpointStates): the clock
        /// at `resumeAt`, the splits and item baseline of the run that
        /// captured it (`marks`: its item-change marks at that checkpoint, T-1340),
        /// the first `index + 1` checkpoints done. Call after
        /// Arm. The first frame after adds no time (the restore holds it).
        public void Resume(int index, float resumeAt, float[] splits, IList<KeyValuePair<int, int>> baseline,
                           IList<KeyValuePair<int, int>> marks, IList<int> moved, Vector3 pos, IItemCounts live)
        {
            Baseline.Load(baseline);
            Baseline.LoadMarks(marks, moved);
            Splits.Clear();
            if (splits != null) Splits.AddRange(splits);
            Auto.Begin(live);
            Recorder.Resume(pos, resumeAt);
            Sequence.Resume(Segment.Checkpoints, Segment.End, index + 1);
            if (Recorder.State == RunRecorder.RunState.Running) _clockRan = true;
            _resumedFrom = index;
            _skipDt = true;
        }

        /// A resumed run ended: the next arming is a full one anyway.
        public void ClearResumed()
        {
            _resumedFrom = -1;
        }
    }
}
