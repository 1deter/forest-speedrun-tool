using System;
using System.Collections.Generic;
using System.IO;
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
        /// The category of an id, null when not known (then its runs are read as a new-game category's, none
        /// left out). Main thread (Get). Its runs are read where run mode saves them (OwnRunData.SegmentFor,
        /// T-2555) and counted on its route now as the timer counts them (OwnRunData.RouteFor / Same, T-2554).
        public Func<string, RunCategory> CategoryOf;
        /// The kept copy of a spot category's run spot (run mode's run-starts file), null for none; read on the
        /// worker for the spot's route. Main thread (Get).
        public Func<RunCategory, string> KeptSpotPath;
        private readonly Action<string> _log;     // main thread only (TakeResult), never the worker

        /// Each read's counts, as a log line (main thread, TakeResult): how many saved runs the
        /// category has, how many are the runner's, how many finished, the best - so a best that
        /// does not show can be told apart (no file, another runner's, not finished, not read).
        public Action<string> Info;

        // One entry a category: the category list asks for all of them, over and over.
        private sealed class Entry
        {
            public OwnRunData Data;
            public int Finished;             // FinishedRuns when it was read (-2: read again)
            public bool Failed;
            public string Route;             // the route the read counted on (OwnRunData.RouteFor), null for none
        }

        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>();
        private bool _reading;
        private OwnRunData _result;          // the worker's answer, under _gate
        private string _resultFor = "";
        private int _resultFinished;
        private string _resultError = "";
        private string _resultInfo = "";
        private string _resultRoute;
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

        /// The route this category's last disk read counted its runs on (null before one, or none known).
        public string RouteRead(string categoryId)
        {
            Entry e;
            return categoryId != null && _entries.TryGetValue(categoryId, out e) ? e.Route : null;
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
                RunCategory cat = CategoryOf != null ? CategoryOf(categoryId) : null;
                string kept = cat != null && KeptSpotPath != null && SpotStart.HasRunSpot(cat) ? KeptSpotPath(cat) : null;
                ThreadPool.QueueUserWorkItem(delegate { Read(categoryId, cat, kept, runner, previous, at); });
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
            string forId, error, info, route;
            int finished;
            lock (_gate) { r = _result; forId = _resultFor; finished = _resultFinished; error = _resultError; info = _resultInfo; route = _resultRoute; _result = null; }
            if (r == null) return;
            _reading = false;
            if (Info != null && info.Length > 0) Info(forId + ": " + info);
            if (error.Length > 0 && _log != null) _log(forId + " - " + error);
            _entries[forId] = new Entry { Data = r, Finished = finished, Failed = error.Length > 0, Route = route };
        }

        private void Read(string categoryId, RunCategory cat, string keptPath, string runner, string previous, int finished)
        {
            OwnRunData data;
            string error = "", info = "", route = null;
            try
            {
                // the kept copy: none = never played in run mode here; only its .bak = Play rewriting it this moment
                string kept = null;
                if (keptPath != null && File.Exists(keptPath)) kept = File.ReadAllText(keptPath);
                else if (keptPath != null && File.Exists(keptPath + SafeFile.BackupSuffix)) throw new IOException("the run spot's kept copy is being written");
                route = OwnRunData.RouteFor(cat, kept);
                int unread;
                List<Attempt> all = _store.LoadAll(cat != null ? OwnRunData.SegmentFor(cat) : OwnRunData.SegmentId(categoryId), false, out unread);
                List<Attempt> own = new List<Attempt>();
                int older = 0;
                for (int i = 0; i < all.Count; i++)
                {
                    if (!AttemptOwners.IsOwn(all[i].RunnerId, runner, previous)) continue;
                    if (OwnRunData.Same(all[i], route)) own.Add(all[i]);
                    else if (route != OwnRunData.NoRoute) older++;   // not this category's at all: no older version
                }
                data = OwnRunData.Build(own);
                data.OlderRoute = older;
                info = (route == OwnRunData.NoRoute ? "never started in run mode here, " : "") +
                       (all.Count + unread) + " saved, " + (own.Count + older) + " the runner's" + (older > 0 ? " (" + older + " on an older route)" : "") +
                       ", " + data.Completed + " finished, best " +
                       (float.IsNaN(data.Best) ? "none" : data.Best.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)) +
                       (unread > 0 ? ", " + unread + " not read" : "");
                // a saved run that cannot be read is not left out unsaid: the category is marked not whole (OwnFailed)
                if (unread > 0) error = unread + (unread == 1 ? " saved run" : " saved runs") + " could not be read";
            }
            catch (Exception ex)
            {
                data = new OwnRunData();
                error = ex.Message;
                if (error.Length == 0) error = ex.GetType().Name;
            }
            lock (_gate) { _result = data; _resultFor = categoryId; _resultFinished = finished; _resultError = error; _resultInfo = info; _resultRoute = route; }
        }
    }
}
