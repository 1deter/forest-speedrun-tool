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
        private string _boardKey = "";            // segment|route the list is for
        private string _boardFetching;            // key of the request in flight
        private float _boardFetchedAt = -999f;
        private string _boardState = "";
        private bool _boardFailed;                // the last read failed

        private int _runnerPick = -1;              // index into _others
        private string _runnerPickId;              // kept across a re-read
        private readonly Dictionary<long, Attempt> _runnerRuns = new Dictionary<long, Attempt>();
        private long _runnerRunFetching = -1;

        private readonly GUIContent _boardText = new GUIContent("");
        // The other runners as one dropdown (T-0512): "#rank NAME", the time (and FILE for an imported one) in grey.
        private readonly Dropdown _runnerDd = new Dropdown();
        private DropdownItem[] _runnerItems = new DropdownItem[0];

        private const string BoardNotAsked = "Other runners: not asked (automatic refresh is off in Settings > Network).";
        private static readonly GUIContent BoardCheckText = new GUIContent("Check now");
        private static readonly GUIContent BoardCheckTip = new GUIContent(
            "Ask the website for other runners' times on this segment now. Settings > Network can refresh them by itself.");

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
            if (_timer.Segment == null || _boardFetching == _boardKey) return;
            if (string.IsNullOrEmpty(SiteUrl)) { _boardState = "Other runners: no website address set."; return; }
            _boardFetching = _boardKey;
            _boardFetchedAt = Time.unscaledTime;
            if (_others.Count == 0) _boardState = "Other runners: asking the website...";
            Ctx.Runner.StartCoroutine(FetchBoardRoutine(_boardKey, SiteBoard.Url(SiteUrl, _timer.Segment.Id, _timer.ArmedRoute), _timer.SplitRows));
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
                _boardState = "Other runners: could not read the website (" + why + ")" +
                              (_others.Count > 0 ? " - showing the last list." : ".");
                _boardFailed = true;   // the next Runs tab asks again (no Refresh, T-0254); an arm waits BoardMaxAge
                Ctx.Log.LogWarning("Site board '" + key + "': " + why + ".");
                yield break;
            }

            _boardFailed = false;
            _siteOthers.Clear();
            _siteOthers.AddRange(SiteBoard.Others(board, _timer.SiteRunnerIdNow(), rows));
            Ctx.Log.LogInfo("Site board '" + key + "': " + board.Count + " runner(s), " + _siteOthers.Count + " to compare with.");
            _boardState = _siteOthers.Count == 0
                ? (board.Count == 0 ? "Other runners: no runs of this version of the spot on the website yet."
                                    : "Other runners: only your own runs of this version so far.")
                : "Other runners: " + _siteOthers.Count + " on this version of the spot.";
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
            _others.AddRange(AttemptOwners.Merge(_siteOthers, _localOthers));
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

        private void ClearBoard(string key)
        {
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
            if (e.RunId > 0 && _runnerRunFetching != e.RunId && !string.IsNullOrEmpty(SiteUrl))
            {
                _runnerRunFetching = e.RunId;
                Ctx.Runner.StartCoroutine(FetchRunRoutine(_boardKey, e));
            }
            return null;
        }

        private IEnumerator FetchRunRoutine(string key, BoardEntry e)
        {
            long code = 0;
            string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", SiteBoard.RunFileUrl(SiteUrl, e.RunId), null, null, null, 30f,
                delegate(long c, string b, string err) { code = c; body = b; error = err; }));
            if (_runnerRunFetching == e.RunId) _runnerRunFetching = -1;
            if (key != _boardKey) yield break;

            Attempt a = code == 200 && body != null ? AttemptFormat.Parse(body.Replace("\r\n", "\n").Split('\n')) : null;
            if (a == null || a.Samples.Count == 0)
            {
                string why = code == 0 ? (error ?? "no answer") : code == 200 ? "not a run file" : "answer " + code;
                _boardState = "Could not fetch " + e.Name + "'s run (" + why + ") - the splits compare, the ghost does not.";
                Ctx.Log.LogWarning("Site run " + e.RunId + " (" + e.Name + "): " + why + ".");
                yield break;
            }

            _runnerRuns[e.RunId] = a;
            Ctx.Log.LogInfo("Site run " + e.RunId + " (" + e.Name + ", " + Format(a.Duration) + "): " + a.Samples.Count +
                            " samples - the reference for '" + key + "'.");
            if (ReferenceEquals(PickedRunner, e) && _timer.ReferenceKind == Reference.Runner) _timer.SelectReference();
        }

        private void PickRunner(int index)
        {
            if (_others.Count == 0) return;
            _runnerPick = (index % _others.Count + _others.Count) % _others.Count;
            _runnerPickId = _others[_runnerPick].RunnerId;
            _timer.ReferenceKind = Reference.Runner;
            RefreshRunnerPickText();
            _timer.SelectReference();
            _timer.MarkSplitsDirty();
        }

        private void RefreshRunnerPickText()
        {
            _boardText.text = _boardState;
        }

        /// The runner list's open panel, drawn last over the page (T-0512).
        private void DrawRunnerMenu(float top, float bottom)
        {
            int p = _runnerDd.DrawMenu(top, bottom);
            if (p >= 0 && p < _others.Count)
            {
                Ctx.Log.LogInfo("Site board: runner picked - " + _others[p].Name + ".");
                PickRunner(p);
            }
        }

        /// The Runs tab's row under "Compare to"; returns the new y.
        private float DrawRunnersSection(float y, float w)
        {
            if (_timer.Segment == null) return y;
            if (!ReferenceEquals(_boardText.text, _boardState)) _boardText.text = _boardState;

            if (_others.Count > 0)
            {
                bool on = UiKit.Toggle(new Rect(0, y, 130, 20), _timer.ReferenceKind == Reference.Runner, " another runner");
                if (on && _timer.ReferenceKind != Reference.Runner) PickRunner(_runnerPick < 0 ? 0 : _runnerPick);
                _runnerDd.Configure(false);
                _runnerDd.SetItems(_runnerItems);
                _runnerDd.MaxWidth = Mathf.Max(60f, w - 134f);
                _runnerDd.Draw(134, y - 2f, _runnerPick < _runnerItems.Length ? _runnerPick : -1, "pick a runner");
                y += Mathf.Max(24f, _runnerDd.Height + 2f);
            }
            // Never during a run: its comparison must not change under it.
            if (!Ctx.Network.Refresh.Value && _timer.Run.Recorder.State != RunRecorder.RunState.Running)
            {
                GUI.enabled = _boardFetching != _boardKey;
                Rect checkR = new Rect(0, y, 90, 20);
                if (WinPx.Button(checkR, BoardCheckText))
                {
                    Ctx.Log.LogInfo("Site board '" + _boardKey + "': Check now.");
                    FetchBoard();
                }
                UiKit.Hint(checkR, BoardCheckTip);
                GUI.enabled = true;
                y += 24f;
            }
            if (_boardState.Length > 0) y += UiText.Draw(0, y, w, _boardText);
            return y;
        }
    }
}
