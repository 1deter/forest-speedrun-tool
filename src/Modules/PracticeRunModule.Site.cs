using System.Collections;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Other runners' PBs as comparisons (v0.24.155; website Next 1): the
    // site's board for the armed segment + route (Data/SiteBoard) adds each
    // other runner's best to "Compare to". Picked, their .run is fetched
    // once and becomes the reference - table, delta, ghost and lines race
    // it as they race your own PB.
    //
    // The runner's own row on that board is their PB when it beats the runs
    // saved on this PC (T-1320: after a reinstall there are none, and a 41 s
    // finish read PERSONAL BEST over a 7.93 online): it joins the timer's
    // stats, and its run is what Compare to Best races.
    //
    // Kept apart (author, 2026-09-27): their runs never join _timer.Attempts, so
    // your PB, golds and sum of best stay your own. Only the same route
    // compares - the board is asked for by route fingerprint.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private const float BoardMaxAge = 120f;   // re-read on an arm after this

        private readonly List<BoardEntry> _others = new List<BoardEntry>();   // the website's + local, merged
        private readonly List<BoardEntry> _siteOthers = new List<BoardEntry>();
        // Other runners' bests from imported .foseg files (v0.24.190):
        // offline, RunId negative, their run already here.
        private List<BoardEntry> _localOthers = new List<BoardEntry>();
        private readonly List<Attempt> _localRuns = new List<Attempt>();
        private long _ownRunFailed;                // its run's file could not be read
        private BoardEntry _siteOwn;               // the runner's own best there, null for none / not read
        private string _boardKey = "";            // segment|route the list is for
        private string _boardFetching;            // key of the request in flight
        private float _boardFetchedAt = -999f;
        private string _boardState = "";
        private bool _boardFailed;                // the last read failed

        private int _runnerPick = -1;              // index into _others
        private string _runnerPickId;              // kept across a re-read
        private string _runnerPickName;            // shown (grey) while the runner is not on the board
        private readonly Dictionary<long, Attempt> _runnerRuns = new Dictionary<long, Attempt>();
        private long _runnerRunFetching = -1;

        private readonly GUIContent _boardText = new GUIContent("");
        // The other runners as one dropdown (T-0512): "#rank NAME", the time (and FILE for an imported one) in grey.
        private DropdownItem[] _runnerItems = new DropdownItem[0];

        /// Overlay features > Online (T-0786): off, no board is read and no other runner is offered (I-0461).
        private bool OnlineOn { get { return Host.FeatureShown(ForestOverlay.Data.Feature.Online); } }
        private bool _onlineWas = true;

        /// The tick changed: the runners leave Compare to, or are read again. Not during a run,
        /// whose comparison must not change under it: once it is over.
        private void TickOnlineSwitch()
        {
            bool on = OnlineOn;
            if (on == _onlineWas || _timer == null) return;
            if (_timer.Run.Recorder.State == RunRecorder.RunState.Running) return;
            _onlineWas = on;
            _boardState = "";
            MergeOthers();
            if (on) MaybeFetchBoard();
        }

        private const string BoardNotAsked = "Other runners: not checked yet.";
        private string SiteUrl { get { return _upload != null ? _upload.SiteUrl : null; } }

        /// The Runs tab came into view (T-0254: no Refresh button): the board
        /// is read again once BoardMaxAge has passed - never during a run,
        /// whose comparison must not change under it - and the run
        /// categories are checked.
        private void RunsTabOpened()
        {
            if (_timer.Run.Recorder.State == RunRecorder.RunState.Running || !Ctx.Network.Refresh.Value) return;
            if (_boardFailed) FetchBoard();
            else MaybeFetchBoard();
        }

        /// On every arm and when the Runs tab opens: a new segment / route
        /// reads the board at once, the same one again after BoardMaxAge
        /// (new PBs by others).
        private void MaybeFetchBoard()
        {
            if (_timer.Segment == null) return;
            string key = _timer.Segment.Id + "|" + _timer.ArmedRoute;
            if (key != _boardKey) ClearBoard(key);
            else if (Time.unscaledTime < _boardFetchedAt + BoardMaxAge) return;
            if (!OnlineOn) { _boardFetchedAt = -999f; return; }   // read when it is ticked again
            // Automatic refresh off (Settings > Network, T-0326): the Runs
            // tab's Check now asks instead.
            if (!Ctx.Network.Refresh.Value)
            {
                if (_siteOthers.Count == 0) _boardState = BoardNotAsked;
                return;
            }
            FetchBoard();
        }

        private void FetchBoard()
        {
            if (!OnlineOn || _timer.Segment == null || _boardFetching == _boardKey) return;
            if (string.IsNullOrEmpty(SiteUrl)) { _boardState = "No website address."; return; }
            _boardFetching = _boardKey;
            _boardFetchedAt = Time.unscaledTime;
            if (_others.Count == 0) _boardState = "";   // the Compare to list fills when it lands; only a failure or none is said (T-1068)
            Ctx.Runner.StartCoroutine(FetchBoardRoutine(_boardKey, SiteBoard.Url(SiteUrl, _timer.Segment.Id, _timer.ArmedRoute, _timer.SiteRunnerIdNow()), _timer.SplitRows));
        }

        private IEnumerator FetchBoardRoutine(string key, string url, int rows)
        {
            long code = 0;
            string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", url, null, null, null, 20f,
                delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            if (_boardFetching == key) _boardFetching = null;
            if (key != _boardKey) yield break;   // moved on meanwhile

            List<BoardEntry> board = code == 200 ? SiteBoard.Parse(body) : null;
            if (board == null)
            {
                string why = code == 0 ? (error ?? "no answer") : "answer " + code;
                _boardState = "Other runners not loaded (" + why + ").";
                _boardFailed = true;   // the next Runs tab asks again (no Refresh, T-0254); an arm waits BoardMaxAge
                Ctx.Log.LogWarning("Site board '" + key + "': " + why + ".");
                yield break;
            }

            _boardFailed = false;
            _siteOthers.Clear();
            _siteOthers.AddRange(SiteBoard.Others(board, _timer.SiteRunnerIdNow(), rows));
            _siteOwn = SiteBoard.Own(board, _timer.SiteRunnerIdNow());
            _ownRunFailed = 0;
            Ctx.Log.LogInfo("Site board '" + key + "': " + board.Count + " runner(s), " + _siteOthers.Count + " to compare with" +
                            (_siteOwn != null ? ", own best there " + Format(_siteOwn.Duration) : "") + ".");
            JoinSiteOwn();
            // with runners the Compare to list names them (T-1068)
            _boardState = "";   // none yet: the list has only the local picks, which says it
            MergeOthers();
        }

        /// Imported runners for the segment just loaded (LoadAttemptsFor).
        private void SetLocalOthers(List<Attempt> others, int checkpoints)
        {
            _localOthers = AttemptOwners.OthersBest(others, checkpoints, _localRuns);
            MergeOthers();
        }

        /// _others = the website's list + the imported ones; the picked
        /// runner kept through it.
        private void MergeOthers()
        {
            _others.Clear();
            _others.AddRange(SiteBoard.Offered(OnlineOn, _siteOthers, _localOthers));
            for (int i = 0; i < _localOthers.Count && i < _localRuns.Count; i++) _runnerRuns[_localOthers[i].RunId] = _localRuns[i];

            _runnerPick = -1;
            for (int i = 0; i < _others.Count; i++)
                if (_others[i].RunnerId == _runnerPickId) _runnerPick = i;
            if (_timer.ReferenceKind == Reference.Runner && _runnerPick < 0) _timer.ReferenceKind = Reference.Best;
            _runnerItems = new DropdownItem[_others.Count];
            for (int i = 0; i < _others.Count; i++)
            {
                BoardEntry e = _others[i];
                _runnerItems[i] = DropdownItem.Option("#" + (i + 1) + "  " + e.Name, Format(e.Duration) + (e.RunId < 0 ? "  file" : ""));
            }
            RefreshRunnerPickText();
            _timer.SelectReference();
            _timer.MarkSplitsDirty();
            _xOthersDirty = true;
            _xDirty = true;
        }

        /// The runner's own best on the board of the armed spot and route, else null: a new spot's
        /// stats can be built before its board is asked for, with the last spot's still here.
        private BoardEntry SiteOwnNow()
        {
            return OnlineOn && _siteOwn != null && _timer.Segment != null && _boardKey == _timer.Segment.Id + "|" + _timer.ArmedRoute ? _siteOwn : null;
        }

        /// The board landed with the stats already built: they take the own best now, unless a
        /// finished run is on screen (it was judged; the next start builds them again).
        private void JoinSiteOwn()
        {
            float[] times = _timer.Times;
            if (_timer.Stats == null || times.Length != _timer.Stats.Rows || !float.IsNaN(times[times.Length - 1])) return;
            if (!SiteBoard.ApplyOwn(_timer.Stats, SiteOwnNow())) return;
            _timer.MarkPbChanceDirty();
            _timer.MarkSplitsDirty();
        }

        private bool SiteBestIsFaster(Attempt localBest, out Attempt run)
        {
            run = null;
            BoardEntry own = SiteOwnNow();
            if (!SiteBoard.OwnIsFaster(own, localBest != null ? localBest.Duration : float.NaN)) return false;
            // a failed file is asked for again with the board, not at each look (four a second with extra lines on)
            if (!_runnerRuns.TryGetValue(own.RunId, out run) && own.RunId != _ownRunFailed) FetchRunnerRun(own);
            return true;
        }

        /// The runner took the spot off the website: its board, their own best with it, is no more.
        private void SiteSpotGone(string id)
        {
            if (!_boardKey.StartsWith(id + "|", System.StringComparison.OrdinalIgnoreCase)) return;
            ClearBoard(_boardKey);
            _boardFetchedAt = -999f;
        }

        private void ClearBoard(string key)
        {
            _siteOwn = null;
            _ownRunFailed = 0;
            _boardKey = key;
            _boardFailed = false;
            _siteOthers.Clear();
            _runnerRuns.Clear();
            _boardState = "";
            MergeOthers();   // the imported runners stay
        }

        private BoardEntry PickedRunner
        {
            get { return _runnerPick >= 0 && _runnerPick < _others.Count ? _others[_runnerPick] : null; }
        }

        /// The picked runner's run, or null while it downloads.
        private Attempt RunnerReference()
        {
            BoardEntry e = PickedRunner;
            if (e == null) return null;
            Attempt a;
            if (_runnerRuns.TryGetValue(e.RunId, out a)) return a;
            FetchRunnerRun(e);
            return null;
        }

        private void FetchRunnerRun(BoardEntry e)
        {
            if (!OnlineOn || e.RunId <= 0 || _runnerRunFetching == e.RunId || string.IsNullOrEmpty(SiteUrl)) return;
            _runnerRunFetching = e.RunId;
            Ctx.Runner.StartCoroutine(FetchRunRoutine(_boardKey, e));
        }

        private IEnumerator FetchRunRoutine(string key, BoardEntry e)
        {
            Attempt a = null;
            string why = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.GetRun(SiteBoard.RunFileUrl(SiteUrl, e.RunId), 30f, false,
                delegate(long c, Attempt run, string err) { a = run; why = err; }));
            if (_runnerRunFetching == e.RunId) _runnerRunFetching = -1;
            if (key != _boardKey) yield break;

            if (a == null)
            {
                if (_siteOwn != null && _siteOwn.RunId == e.RunId) _ownRunFailed = e.RunId;
                _boardState = e.Name + "'s run not downloaded (" + why + "): splits only, no ghost.";
                Ctx.Log.LogWarning("Site run " + e.RunId + " (" + e.Name + "): " + why + ".");
                yield break;
            }

            _runnerRuns[e.RunId] = a;
            Ctx.Log.LogInfo("Site run " + e.RunId + " (" + e.Name + ", " + Format(a.Duration) + "): " + a.Samples.Count +
                            " samples - the reference for '" + key + "'.");
            if (ReferenceEquals(_siteOwn, e) || (ReferenceEquals(PickedRunner, e) && _timer.ReferenceKind == Reference.Runner)) _timer.SelectReference();
        }

        // --- watching an online top time (T-0878): the website's run file, then the local WatchAttempt ---
        private readonly Dictionary<long, Attempt> _onlineRuns = new Dictionary<long, Attempt>();   // fetched run files, by run id
        private readonly List<long> _onlineOrder = new List<long>();   // the cache's run ids, oldest first
        private long _onlineFetching;

        /// Takes the words to show for a watch ("" clears them).
        public delegate void Say(string text);

        /// A top time's run file is on its way.
        public bool OnlineFetching { get { return _onlineFetching != 0; } }

        /// The fetched run `id` is the one being watched.
        public bool WatchingOnline(long id)
        {
            Attempt a;
            return _onlineRuns.TryGetValue(id, out a) && Watching(a);
        }

        /// WATCH / STOP on an online top time: the run's file is fetched once, then played by the replay
        /// camera like a saved attempt. `say` takes the words to show ("" clears them); `stillPicked` says whether the
        /// run is still the one picked when the fetch lands (else it is only cached). `spot` is the one here
        /// (null: none), `site` the website's copy: the run plays on the version it was made on (T-2662).
        public void WatchOnlineRun(long id, string runner, Segment spot, Segment site, Say say, System.Func<bool> stillPicked)
        {
            Attempt a;
            if (_onlineRuns.TryGetValue(id, out a) && (Watching(a) || WatchLoading || !StartMissing(OnlineRunFile.SpotOf(a, spot, site), spot)))
            {
                say(WatchOnlineNow(id, runner, a, spot, site));
                return;
            }
            if (_onlineFetching != 0) return;
            if (string.IsNullOrEmpty(SiteUrl)) { say("No website address."); return; }
            _onlineFetching = id;
            _runAtFetch = GoingRun;
            say(a == null ? "Fetching the run..." : FetchingStart);
            Ctx.Runner.StartCoroutine(WatchOnlineRoutine(id, runner, a, spot, site, say, stillPicked));
        }

        private IEnumerator WatchOnlineRoutine(long id, string runner, Attempt a, Segment spot, Segment site, Say say, System.Func<bool> stillPicked)
        {
            try
            {
                IEnumerator inner = WatchOnlineBody(id, runner, a, spot, site, say, stillPicked);
                while (inner.MoveNext()) yield return inner.Current;
            }
            finally { _onlineFetching = 0; }
        }

        private IEnumerator WatchOnlineBody(long id, string runner, Attempt a, Segment spot, Segment site, Say say, System.Func<bool> stillPicked)
        {
            if (a == null)
            {
                string error = null, why;
                yield return Ctx.Runner.StartCoroutine(WebRequest.GetRun(SiteBoard.RunFileUrl(SiteUrl, id), WatchQuiet, true,
                    delegate(long c, Attempt run, string err) { a = run; error = err; }));
                a = OnlineRunFile.Watchable(a, error, runner, out why);
                if (a == null)
                {
                    say(why);
                    Ctx.Log.LogWarning("Site run " + id + " (" + runner + "): " + why);
                    yield break;
                }
                OnlineRunFile.Remember(_onlineRuns, _onlineOrder, id, a);
                Ctx.Log.LogInfo("Site run " + id + " (" + runner + ", " + Format(a.Duration) + "): " + a.Samples.Count + " samples - to watch.");
            }
            if (stillPicked != null && !stillPicked()) { say(""); yield break; }   // let go or another picked meanwhile: cached only
            Segment on = OnlineRunFile.SpotOf(a, spot, site);
            if (StartMissing(on, spot))
            {
                say(FetchingStart);
                yield return Ctx.Runner.StartCoroutine(FetchStart(on));
                if (stillPicked != null && !stillPicked()) { say(""); yield break; }
            }
            // The overlay was closed meanwhile, or a run began: he plays, and a WATCH now would end his run
            // and take the screen from him (T-1361). It is cached: the next WATCH plays at once.
            if (!Host.AnyPanelOpen() || (GoingRun != null && !ReferenceEquals(GoingRun, _runAtFetch)))
            {
                say("Fetched. Click WATCH.");
                Ctx.Log.LogInfo("Site run " + id + ": not played, the overlay was closed or a run began while it was fetched.");
                yield break;
            }
            say(WatchOnlineNow(id, runner, a, spot, site));
        }

        private Segment _siteSpot;   // the website's copy an online run was last watched on: no spot of the library

        /// The replay plays on the website's copy of a spot: splits and names, but no spot to arm or go to.
        private bool WatchSpotFromSite { get { return _siteSpot != null && ReferenceEquals(_watchSpot, _siteSpot); } }

        private string WatchOnlineNow(long id, string runner, Attempt a, Segment spot, Segment site)
        {
            Segment on = OnlineRunFile.SpotOf(a, spot, site);
            // not on a STOP, nor on a WATCH refused because another still loads: the one on keeps its spot
            if (on != null && !ReferenceEquals(on, spot) && !Watching(a) && !WatchLoading)
            {
                _siteSpot = on;
                Ctx.Log.LogInfo("Site run " + id + ": shown on the website's version of '" + on.Id + "' - " + (spot == null ? "the spot is not here" : "the one here is another version") + ".");
            }
            bool noStart = !Watching(a) && !WatchLoading && StartNotHere(on, spot);   // not fetched now, or not asked for again yet
            string why = WatchAttempt(a, SiteName(id, runner), on);
            if (noStart && (Watching(a) || WatchLoading))
                Ctx.Notice.Show(NoticeKind.NotDone, "SPOT'S START NOT FETCHED", NoticeRules.Grey("The replay plays without it."));
            return why;
        }

        // --- the start of a spot, or of a version of it, that is not here (T-2663) ---
        private const string FetchingStart = "Fetching the spot's start...";
        // seconds a WATCH waits for a site that sends nothing (a longer wait was taken for a hang); while it sends, longer
        private const float WatchQuiet = 5f, StartRetryAfter = 300f;
        private string _noStartFor = "";   // the start the website did not give
        private float _noStartUntil;

        /// WATCH has to ask the website for `on`'s start: not here, and not refused a moment ago.
        private bool StartMissing(Segment on, Segment here)
        {
            return StartNotHere(on, here) && (on.StartState != _noStartFor || Time.unscaledTime >= _noStartUntil);
        }

        /// `on` names a start that is neither this PC's nor lent before.
        private bool StartNotHere(Segment on, Segment here)
        {
            SavestateModule states = Host.Find<SavestateModule>();
            return states != null && OnlineRunFile.NeedsStart(on, here, here != null && states.HasStartState(here)) && !states.LentStartFits(on);
        }

        /// Without it (no answer, another version there by now) the replay plays in the world as it is, or
        /// from the start of the version here.
        private IEnumerator FetchStart(Segment on)
        {
            long code = 0;
            string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.GetWhileComing(SiteSpots.FileUrl(SiteUrl, on.Id, on.StartState), WatchQuiet,
                delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            string why = null;
            SegmentBundle bundle = code == 200 && body != null ? SegmentBundle.Parse(body, out why, null) : null;
            if (bundle != null) why = Host.Find<SavestateModule>().LendStart(on, bundle.StartState);
            else why = why ?? error ?? "answer " + code;
            if (why == null)
            {
                _noStartFor = "";
                Ctx.Log.LogInfo("Site spot '" + on.Id + "': its start fetched for the replay (" + (bundle.StartState.Length / 1024) + " KB).");
                yield break;
            }
            _noStartFor = on.StartState;
            _noStartUntil = Time.unscaledTime + StartRetryAfter;
            Ctx.Log.LogWarning("Site spot '" + on.Id + "': no start for the replay - " + why + ".");
        }

        private Attempt _runAtFetch;
        private Attempt GoingRun { get { return _timer.Run.Recorder.State == RunRecorder.RunState.Running ? _timer.Run.Recorder.Current : null; } }

        private static string SiteName(long id, string runner) { return "site run " + id + " (" + runner + ")"; }

        private void PickRunner(int index)
        {
            if (_others.Count == 0) return;
            _runnerPick = (index % _others.Count + _others.Count) % _others.Count;
            _runnerPickId = _others[_runnerPick].RunnerId;
            _runnerPickName = _others[_runnerPick].Name;
            _timer.ReferenceKind = Reference.Runner;
            RefreshRunnerPickText();
            _timer.SelectReference();
            _timer.MarkSplitsDirty();
        }

        private void RefreshRunnerPickText()
        {
            _boardText.text = _boardState;
        }

    }
}
