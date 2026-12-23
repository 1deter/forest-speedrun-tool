using System;
using System.Collections.Generic;
using System.Threading;
using ForestOverlay.Core;
using ForestOverlay.Data;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The runner's own numbers for a category's new-game runs (T-0545
    // slice 2; Data/OwnRunData): best, last, average, best segments, from
    // the local attempts of `newgame-<categoryId>`. When the run timer has
    // that segment loaded its SplitStats are used (no disk); otherwise the
    // attempt files are read on a worker thread - they can be large - and
    // the Runs tab shows "loading" until it answers. Cached per category;
    // read again after a finished run (FinishedRuns changed) or Invalidate.
    // Not a module: the Runs tab owns one.
    // ------------------------------------------------------------------
    public sealed class OwnRunsReader
    {
        private readonly AttemptStore _store;
        private readonly Func<string> _runnerId, _previousId;
        private readonly Func<string, OwnRunData> _loaded;   // the timer's own stats when that segment is loaded, else null
        private readonly Func<int> _finishedRuns;
        private readonly Action<string> _log;     // main thread only (TakeResult), never the worker

        // One entry a category: the category list asks for all of them, over and over.
        private sealed class Entry
        {
            public OwnRunData Data;
            public int Finished;             // FinishedRuns when it was read (-2: read again)
            public bool Failed;
        }

        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>();
        private bool _reading;
        private OwnRunData _result;          // the worker's answer, under _gate
        private string _resultFor = "";
        private int _resultFinished;
        private string _resultError = "";
        private readonly object _gate = new object();

        /// `previousId`: the runner's id before the move (T-0478), or null.
        public OwnRunsReader(AttemptStore store, Func<string> runnerId, Func<string> previousId, Func<string, OwnRunData> loaded, Func<int> finishedRuns, Action<string> log)
        {
            _log = log;
            _store = store;
            _runnerId = runnerId;
            _previousId = previousId;
            _loaded = loaded;
            _finishedRuns = finishedRuns;
        }

        /// A worker is reading the files.
        public bool Loading { get { return _reading; } }

        /// The last read of this category's attempt files failed: its numbers
        /// are empty because they could not be read, not because there are none.
        public bool Failed(string categoryId)
        {
            Entry e;
            return categoryId != null && _entries.TryGetValue(categoryId, out e) && e.Failed;
        }

        /// Take the worker's answer. Call it once per frame, from Tick: the
        /// answer then never lands between a frame's Layout and Repaint
        /// passes (the page would be laid out twice differently).
        public void Poll() { TakeResult(); }

        /// The numbers for the category: null until the first read is back
        /// (Loading says so). Call it every frame the tab shows them; it
        /// starts a read only when they are not cached.
        public OwnRunData Get(string categoryId)
        {
            if (string.IsNullOrEmpty(categoryId)) return null;
            int finished = _finishedRuns != null ? _finishedRuns() : 0;

            OwnRunData own = _loaded != null ? _loaded(categoryId) : null;
            Entry e;
            _entries.TryGetValue(categoryId, out e);
            if (own != null)
            {
                if (e == null) { e = new Entry(); _entries[categoryId] = e; }
                e.Data = own; e.Finished = finished; e.Failed = false;
                return own;
            }
            if (e != null && e.Finished == finished) return e.Data;
            if (!_reading)
            {
                _reading = true;
                int at = finished;
                string runner = _runnerId != null ? _runnerId() : "";
                string previous = _previousId != null ? _previousId() : null;
                ThreadPool.QueueUserWorkItem(delegate { Read(categoryId, runner, previous, at); });
            }
            return e != null ? e.Data : null;   // this category's last numbers until the new ones are in
        }

        /// Read again at the next Get (the tab opened, a run was deleted).
        public void Invalidate()
        {
            foreach (KeyValuePair<string, Entry> e in _entries) e.Value.Finished = -2;
        }

        private void TakeResult()
        {
            OwnRunData r;
            string forId, error;
            int finished;
            lock (_gate) { r = _result; forId = _resultFor; finished = _resultFinished; error = _resultError; _result = null; }
            if (r == null) return;
            _reading = false;
            if (error.Length > 0 && _log != null) _log(forId + " - " + error);
            _entries[forId] = new Entry { Data = r, Finished = finished, Failed = error.Length > 0 };
        }

        private void Read(string categoryId, string runner, string previous, int finished)
        {
            OwnRunData data;
            string error = "";
            try
            {
                List<Attempt> all = _store.LoadAll(OwnRunData.SegmentId(categoryId), false);
                List<Attempt> own = new List<Attempt>();
                for (int i = 0; i < all.Count; i++)
                    if (AttemptOwners.IsOwn(all[i].RunnerId, runner, previous)) own.Add(all[i]);
                data = OwnRunData.Build(own);
            }
            catch (Exception ex)
            {
                data = new OwnRunData();
                error = ex.Message;
                if (error.Length == 0) error = ex.GetType().Name;
            }
            lock (_gate) { _result = data; _resultFor = categoryId; _resultFinished = finished; _resultError = error; }
        }
    }
}
