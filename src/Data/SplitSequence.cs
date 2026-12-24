using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    public enum SplitEvent
    {
        None,
        /// The current checkpoint fired; `Next` has moved on.
        Split,
        /// The end fired with every checkpoint done.
        Finished,
        /// The end was reached while a checkpoint was still outstanding.
        /// The run carries on - reported so the runner knows why it did
        /// not finish.
        EndBlocked,
    }

    // ------------------------------------------------------------------
    // The order a running segment's triggers fire in: checkpoints one by
    // one, then the end.
    //
    // Two bugs lived here while this was inline in PracticeRunModule
    // (runner report, v0.22.6: "checkpoints in general are being
    // bypassed"):
    //
    //   * The end was evaluated whether or not the checkpoints had fired,
    //     so a run that missed one simply finished - an incomparable time,
    //     recorded as if it were whole. The end now waits for them.
    //
    //   * A checkpoint was primed only when it became the current one. If
    //     its condition already held then - the keycard already in the
    //     bag, already standing in its zone - the prime read "satisfied",
    //     no rising edge ever came, and every later split was dead. A
    //     trigger that becomes current by an earlier one firing now fires
    //     at once if it already holds.
    //
    // An item-change trigger (T-1340) holds while its item's count differs
    // from the item's mark; the split that counts it moves the mark, so the
    // next checkpoint on the same item waits for another change, and the end
    // watched while a checkpoint is outstanding moves nothing.
    //
    // The one prime kept: a ZONE that is current when the run starts. A
    // loop route's end zone is its start zone, and you are standing at its
    // edge when the clock starts - firing there would finish in 0 s. Item
    // and event triggers have no such geometry and fire if they hold.
    //
    // Pure, so it is unit tested (SplitSequenceTests).
    // ------------------------------------------------------------------
    public sealed class SplitSequence
    {
        private IList<Trigger> _checkpoints;
        private Trigger _end;
        private Trigger _start;
        // He came into the start zone from outside and the middle of his body
        // has not reached it yet (T-1348). _stood: it has been over it (a
        // zone lower than his middle, which that never reaches).
        private bool _entering, _stood;
        // Entering ends in this evaluation: his middle arrived, or he only
        // brushed the start zone and let go of it.
        private bool _arrived, _brushed;
        // The end watched while a checkpoint is outstanding (EndBlocked) waits
        // by itself: a loop's end lies about the start zone, so it is still
        // touched after the next checkpoint's wait is over.
        private bool _endWaits;
        // His middle was in the first zone to watch as the clock started.
        private bool _startedInNext;
        private TriggerState[] _states = new TriggerState[0];
        private TriggerState _endState;
        private TriggerState _endWatch;

        /// Index of the checkpoint that fires next; equal to Count once
        /// only the end remains.
        public int Next { get; private set; }

        public int Count { get { return _checkpoints != null ? _checkpoints.Count : 0; } }

        public bool OnlyEndLeft { get { Sync(); return Next >= Count; } }

        /// The trigger the runner is heading for now.
        public Trigger Current { get { return OnlyEndLeft ? _end : _checkpoints[Next]; } }

        // The list is the spot's live one: a checkpoint can be added or
        // removed while the run is going (T-0501: Add checkpoint here after
        // walking out of a timed spot threw IndexOutOfRange and disabled the
        // practice module). PracticeRunModule re-arms a run whose checkpoints
        // change, so this is only a guard against a throw: every entry point
        // syncs first, so the arrays never fall behind the list and Next
        // never passes Count.
        private void Sync()
        {
            if (_checkpoints == null) return;
            int n = _checkpoints.Count;
            if (_states.Length == n) { if (Next > n) Next = n; return; }

            TriggerState[] grown = new TriggerState[n];
            for (int i = 0; i < n; i++)
            {
                if (i < _states.Length) grown[i] = _states[i];
                else TriggerEvaluator.Reset(ref grown[i]);
            }
            _states = grown;
            if (Next > n) Next = n;
            if (Next >= n) MakeCurrent(_end, ref _endState, false);
            else MakeCurrent(_checkpoints[Next], ref _states[Next], false);
        }

        /// Call when the clock starts.
        public void Begin(IList<Trigger> checkpoints, Trigger end)
        {
            _entering = _endWaits = false;
            _checkpoints = checkpoints;
            _end = end;
            Next = 0;

            if (_states.Length != Count) _states = new TriggerState[Count];
            for (int i = 0; i < _states.Length; i++) TriggerEvaluator.Reset(ref _states[i]);
            TriggerEvaluator.Reset(ref _endState);
            TriggerEvaluator.Reset(ref _endWatch);

            if (Count > 0) MakeCurrent(_checkpoints[0], ref _states[0], true);
            else MakeCurrent(_end, ref _endState, true);
        }

        /// A run resumed from a checkpoint state (Data/CheckpointStates):
        /// the first `fired` checkpoints count as done, and the next one is
        /// watched exactly as if checkpoint `fired` had just fired - armed as
        /// next, so it fires at once if it already holds. That is what the
        /// run that captured the state saw at that moment.
        public void Resume(IList<Trigger> checkpoints, Trigger end, int fired)
        {
            _entering = _endWaits = false;
            _checkpoints = checkpoints;
            _end = end;

            if (_states.Length != Count) _states = new TriggerState[Count];
            for (int i = 0; i < _states.Length; i++) TriggerEvaluator.Reset(ref _states[i]);
            TriggerEvaluator.Reset(ref _endState);
            TriggerEvaluator.Reset(ref _endWatch);

            if (fired < 0) fired = 0;
            if (fired > Count) fired = Count;
            Next = fired;

            if (fired == 0)
            {
                // Nothing fired: a plain start.
                if (Count > 0) MakeCurrent(_checkpoints[0], ref _states[0], true);
                else MakeCurrent(_end, ref _endState, true);
                return;
            }
            if (OnlyEndLeft) MakeCurrent(_end, ref _endState, false);
            else MakeCurrent(_checkpoints[Next], ref _states[Next], false);
        }

        /// The body where a start zone started the clock: a first zone is
        /// primed with it, not with the next frame's place, which may already
        /// be in a zone set close behind the start. `entered`: he came in from
        /// outside (else he left it).
        public void PrimeZone(PlayerBody body, Trigger start, bool entered)
        {
            _start = start;
            _entering = entered && start.Kind == TriggerKind.Zone && !body.MiddleIn(ref start, false);
            _stood = false;
            _endWaits = _entering && _end.Kind == TriggerKind.Zone;
            Trigger next = Next < Count ? _checkpoints[Next] : _end;
            _startedInNext = next.Kind == TriggerKind.Zone && body.MiddleIn(ref next, false);
            if (Next < Count) { if (_checkpoints[Next].Kind == TriggerKind.Zone) TriggerEvaluator.Fired(_checkpoints[Next], ref _states[Next], body, null, null, null); }
            else if (_end.Kind == TriggerKind.Zone) TriggerEvaluator.Fired(_end, ref _endState, body, null, null, null);
        }

        /// One evaluation pass; at most one thing happens per pass, so two
        /// splits due in the same frame land a frame apart.
        public SplitEvent Evaluate(PlayerBody body, IItemCounts items, string firedEvent, IItemCounts baseline)
        {
            if (_checkpoints == null) return SplitEvent.None;
            Sync();
            _arrived = _brushed = false;
            if (_entering) FollowIn(body);

            if (!OnlyEndLeft)
            {
                if (Fires(_checkpoints[Next], ref _states[Next], body, items, firedEvent, baseline))
                {
                    TriggerEvaluator.Counted(_checkpoints[Next], items, baseline);
                    Next++;
                    if (OnlyEndLeft) MakeCurrent(_end, ref _endState, false);
                    else MakeCurrent(_checkpoints[Next], ref _states[Next], false);
                    return SplitEvent.Split;
                }

                // Watched only to say why the run did not finish.
                if (_endWaits) WaitForEnd(body);
                if (Fires(_end, ref _endWatch, body, items, firedEvent, baseline))
                    return SplitEvent.EndBlocked;
                return SplitEvent.None;
            }

            if (!Fires(_end, ref _endState, body, items, firedEvent, baseline)) return SplitEvent.None;
            TriggerEvaluator.Counted(_end, items, baseline);
            return SplitEvent.Finished;
        }

        /// A manual split (F12): skip the current checkpoint.
        public void SkipCheckpoint()
        {
            if (OnlyEndLeft) return;
            Next++;
            if (OnlyEndLeft) MakeCurrent(_end, ref _endState, false);
            else MakeCurrent(_checkpoints[Next], ref _states[Next], false);
        }

        private void FollowIn(PlayerBody body)
        {
            if (body.MiddleIn(ref _start, false)) { _entering = false; _arrived = true; return; }
            if (!body.Touches(ref _start)) { _entering = false; _brushed = !_stood; return; }
            if (TriggerEvaluator.StandsIn(_start, body))
            {
                _stood = true;
                // Clear of the next zone: nothing of it is left to tell apart.
                Trigger next = Next < Count ? _checkpoints[Next] : _end;
                if (next.Kind == TriggerKind.Zone && !body.Touches(ref next)) _entering = false;
            }
            else if (_stood) _entering = false;   // walked out over a low one
        }

        // The end he came into with the start zone is one he must leave first:
        // primed anew while he touches both, until his middle is in the start.
        private void WaitForEnd(PlayerBody body)
        {
            bool arrived = body.MiddleIn(ref _start, false);
            if (arrived || !body.Touches(ref _start) || !body.Touches(ref _end)) _endWaits = false;
            if (arrived || _endWaits) TriggerEvaluator.Reset(ref _endWatch);
        }

        // The clock started at the first touch of the start zone, a moment
        // before his middle is in it. Until it is, the zones after it wait,
        // primed anew each time: a loop's end, about the start zone itself, is
        // then one he is in, and must leave first.
        private bool Fires(Trigger t, ref TriggerState state, PlayerBody body,
                           IItemCounts items, string firedEvent, IItemCounts baseline)
        {
            if (t.Kind == TriggerKind.Zone)
            {
                if (_entering || _arrived) TriggerEvaluator.Reset(ref state);
                // Brushed the start zone on the way into this one.
                else if (_brushed && !_startedInNext && body.MiddleIn(ref t, false)) return true;
            }
            return TriggerEvaluator.Fired(t, ref state, body, items, firedEvent, baseline);
        }

        private void MakeCurrent(Trigger t, ref TriggerState state, bool atRunStart)
        {
            if (atRunStart && t.Kind == TriggerKind.Zone) TriggerEvaluator.Reset(ref state);
            else
            {
                // A checkpoint fired while he came in: what is next now is
                // armed, not primed.
                _entering = _arrived = _brushed = false;
                TriggerEvaluator.ArmAsNext(ref state);
            }
        }
    }

    // ------------------------------------------------------------------
    // One thing that happened, under several names: `cave-enter-cave06` +
    // `cave-enter`, `keycard-door` + `keycard-door-210` + `vault-door`,
    // `crafted-bomb-timed` + `crafted`. Each name is its own evaluation
    // pass, and a checkpoint made current by a split is armed to fire at
    // once if its event comes - so before this, one cave entry could
    // split `cave-enter-cave06` AND then `cave-enter` on the next
    // checkpoint. The later names are flagged as companions of the first
    // (GameEvents.CompanionAt); once the run moved on (started, split,
    // finished) on one name of an occurrence, its companions are skipped.
    // A run waiting for the general name still gets it when the specific
    // one moved nothing.
    //
    // Use: per event in order, Evaluate(companion) says whether to
    // evaluate it; Moved() after an evaluation that moved the run on.
    // ------------------------------------------------------------------
    public sealed class OccurrenceGate
    {
        private bool _moved;

        /// False to skip this event: a companion of an occurrence that
        /// already moved the run on.
        public bool Evaluate(bool companion)
        {
            if (!companion) _moved = false;
            return !_moved;
        }

        /// The event just evaluated started, split or finished the run.
        public void Moved()
        {
            _moved = true;
        }
    }
}
