using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The Practice tab, stage 1 of T-0762 (mock docs/mocks/T-0712-practice.html
    // rev 9; docs/ui-pass.md 8.1): the LOCAL / ONLINE page row over the list, each
    // timed spot's best time in its row, and the picked spot's TIMES frame - its
    // splits (BEST, LAST, DELTA against the best before the last attempt) and its
    // attempts under day bands. The EDIT frame is PracticeModule.Edit.cs (stage 2).
    // Built from the spot's saved attempts (own runs on its current route), read
    // when the spot is picked and again when its file count changes: nothing is
    // built per frame.
    //
    // Not here yet (no data or a later stage): ALL / KEPT, the ring and the dot
    // (kept and pinned recordings are not tied to an attempt yet), P and ENTER on
    // an attempt, folding unfinished attempts into one line.
    // ------------------------------------------------------------------
    public sealed partial class PracticeModule
    {
        private enum SpotPage { Local, Online }
        private SpotPage _page = SpotPage.Local;
        private static readonly GUIContent[] PageWords = { new GUIContent("LOCAL"), new GUIContent("ONLINE") };
        private const float PageRowH = 30f;

        // --- the best time in a list row -------------------------------------------
        private sealed class BestEntry
        {
            public int Files = -1;
            public string Route;
            public float NextCheck;
            public readonly GUIContent Text = new GUIContent("");
        }
        private readonly Dictionary<string, BestEntry> _best = new Dictionary<string, BestEntry>();
        private readonly List<Attempt> _scratch = new List<Attempt>();
        private int _bestCursor;
        private const float RecheckSeconds = 3f;

        /// The best finished time of a timed spot ("" with none), as TickTimes last read it: the
        /// draw does no file work.
        private GUIContent BestFor(Segment s)
        {
            BestEntry e;
            return _best.TryGetValue(s.Id, out e) ? e.Text : NoText;
        }
        private static readonly GUIContent NoText = new GUIContent("");

        /// Off the draw (Tick, the tab showing): the picked spot's TIMES, and one listed spot's best
        /// time a frame - its file count and route looked at every few seconds, the files read only
        /// when either changed.
        private void TickTimes()
        {
            if (!TabShowing || _runs == null || _page != SpotPage.Local) return;
            if (_selected != null) RefreshTimes(_selected);
            IList<Segment> all = _library.All;
            if (all.Count == 0) return;
            if (_bestCursor >= all.Count) _bestCursor = 0;
            Segment s = all[_bestCursor++];
            if (!s.IsTimed) return;
            BestEntry e;
            if (!_best.TryGetValue(s.Id, out e)) { e = new BestEntry(); _best[s.Id] = e; }
            if (Time.unscaledTime < e.NextCheck) return;
            e.NextCheck = Time.unscaledTime + RecheckSeconds;
            int n = _attempts.CountFiles(s.Id);
            string route = s.RouteFingerprint();
            if (n == e.Files && route == e.Route) return;
            e.Files = n;
            e.Route = route;
            _runs.OwnAttempts(s, _scratch);
            float best = SpotBest.Best(_scratch);
            e.Text.text = float.IsNaN(best) ? "" : SplitTable.Time(best, 2);
        }

        // --- the page row --------------------------------------------------------------

        /// LOCAL / ONLINE as two words at the list's left, the picked one white and underlined in yellow.
        private void DrawPageRow(float y)
        {
            const int Size = MenuRows.ValueSize;
            float x = 0f;
            for (int i = 0; i < PageWords.Length; i++)
            {
                float aw = MenuRows.ActionWidth(PageWords[i], Size);
                Rect r = new Rect(x, y, aw, PageRowH);
                bool on = (int)_page == i;
                bool hot = !on && MenuRows.Hot(r);
                MenuRows.Text(r, PageWords[i], Size, TextAnchor.MiddleCenter, on ? MenuRows.White : hot ? MenuRows.Hover : MenuRows.Grey, true);
                if (on) MenuRows.Fill(new Rect(r.x, y + PageRowH * 0.5f + Size * 0.75f, aw, 2f), MenuRows.Yellow);
                if (!on && MenuRows.Click(r))
                {
                    _page = (SpotPage)i;
                    _listFirst = 0;
                    _onFirst = 0;
                    // a spot of the other page is not the picked one (LOCAL holds no website copy, ONLINE no own spot)
                    if (_selected != null && SegmentLibrary.IsCommunity(_selected) != (_page == SpotPage.Online)) _selected = null;
                    if (_page == SpotPage.Online && _community != null) _community.ImportViewOpened();
                    RebuildVisible();
                }
                x += aw + 18f;
            }
        }

        // --- the TIMES frame --------------------------------------------------------------
        private sealed class SplitLine
        {
            public readonly GUIContent Name = new GUIContent(""), Best = new GUIContent(""), Last = new GUIContent(""), Delta = new GUIContent("");
            public int Ahead;   // delta: -1 faster, 1 slower, 0 none
        }
        private sealed class AttemptLine
        {
            public bool Band;
            public bool NewBest, Done;
            public readonly GUIContent Time = new GUIContent(""), Delta = new GUIContent("");
        }

        private Segment _timesFor;
        private int _timesFiles = -1;
        private bool _timesGolds;
        private long _timesGoldsStamp = -1;
        private bool _splitsAreGolds;   // no attempts: the SPLITS table shows the golds (T-0844)
        private string _timesRoute;
        private float _timesCheckAt;
        private DateTime _timesDay;
        private readonly List<Attempt> _timesAttempts = new List<Attempt>();
        private readonly List<Attempt> _timesBefore = new List<Attempt>();
        private readonly List<int> _timesOrder = new List<int>();
        private readonly List<SplitLine> _splitLines = new List<SplitLine>();
        private int _splitCount;
        private readonly List<AttemptLine> _attemptLines = new List<AttemptLine>();
        private int _attemptCount;
        private readonly GUIContent _timesName = new GUIContent("");
        private readonly GUIContent _attemptsHead = new GUIContent("ATTEMPTS");
        private int _splitFirst, _attemptFirst;
        private const int SplitBarId = 0x5e80, AttemptBarId = 0x5e81;
        private const float TableRowH = 24f;
        private static readonly Color AheadGreen = new Color(0.36f, 0.80f, 0.40f, 1f);

        private static readonly GUIContent ClearWord = new GUIContent("CLEAR TIMES");
        private static readonly GUIContent SplitsHead = new GUIContent("SPLITS");
        private static readonly GUIContent HeadBest = new GUIContent("BEST"), HeadLast = new GUIContent("LAST"), HeadDelta = new GUIContent("DELTA");
        private static readonly GUIContent NoTimes = new GUIContent("No times yet. Restart the spot and run it.");
        private static readonly GUIContent NoAttempts = new GUIContent("No attempts");
        private static readonly GUIContent HeadGold = new GUIContent("GOLD");
        private static readonly GUIContent TimingOff = new GUIContent("Timing is off. Switch it on in Settings > GENERAL to time spots.");
        private static readonly GUIContent NotTimed = new GUIContent("This spot is not timed. Tick TIMED on the right to time it.");

        /// Read when the spot changes, its file count changes, or the day does.
        private void RefreshTimes(Segment s)
        {
            bool changed = !ReferenceEquals(s, _timesFor);
            if (changed) { _timesFor = s; _timesFiles = -1; _splitFirst = 0; _attemptFirst = 0; _splitCount = 0; _attemptCount = 0; _timesName.text = s.Name; }
            else if (!ReferenceEquals(_timesName.text, s.Name)) _timesName.text = s.Name;
            if (!changed && Time.unscaledTime < _timesCheckAt) return;
            _timesCheckAt = Time.unscaledTime + 1.5f;
            int n = s.IsTimed ? _attempts.CountFiles(s.Id) : 0;
            long golds = s.IsTimed ? _attempts.GoldsStamp(s.Id) : 0;   // read here, off the draw (T-0843)
            _timesGolds = golds > 0;
            string route = s.IsTimed ? s.RouteFingerprint() : "";
            if (!changed && n == _timesFiles && golds == _timesGoldsStamp && route == _timesRoute && DateTime.Now.Date == _timesDay) return;
            _timesFiles = n;
            _timesGoldsStamp = golds;
            _timesRoute = route;
            BuildTimes(s);
        }

        private void BuildTimes(Segment s)
        {
            DateTime now = DateTime.Now;
            _timesDay = now.Date;
            _splitCount = 0;
            _attemptCount = 0;
            _splitsAreGolds = false;
            if (_runs == null || !s.IsTimed) return;
            _runs.OwnAttempts(s, _timesAttempts);
            if (_timesAttempts.Count == 0)
            {
                if (_timesGolds) BuildGolds(s);
                return;
            }
            AttemptDays.NewestFirst(_timesAttempts, _timesOrder);

            // the splits: BEST = the best attempt's, LAST = the newest finished one's, DELTA = LAST
            // against the best that stood before it
            int rows = s.Checkpoints.Count + 1;
            int lastIdx = -1;
            for (int k = 0; k < _timesOrder.Count; k++)
                if (_timesAttempts[_timesOrder[k]].Completed) { lastIdx = _timesOrder[k]; break; }
            if (lastIdx >= 0)
            {
                _timesBefore.Clear();
                for (int i = 0; i < _timesAttempts.Count; i++) if (i != lastIdx) _timesBefore.Add(_timesAttempts[i]);
                SplitStats all = SplitStats.Build(_timesAttempts, s.Checkpoints.Count);
                SplitStats before = SplitStats.Build(_timesBefore, s.Checkpoints.Count);
                Attempt last = _timesAttempts[lastIdx];
                for (int r = 0; r < rows; r++)
                {
                    SplitLine line;
                    if (r < _splitLines.Count) line = _splitLines[r]; else { line = new SplitLine(); _splitLines.Add(line); }
                    float b = r < all.PbSplits.Length ? all.PbSplits[r] : float.NaN;
                    float l = SpotBest.SplitAt(last, r, rows);
                    float prior = before.Completed > 0 && r < before.PbSplits.Length ? before.PbSplits[r] : float.NaN;
                    line.Name.text = s.SplitName(r);
                    line.Best.text = SplitTable.Time(b, 2);
                    line.Last.text = SplitTable.Time(l, 2);
                    float d = l - prior;
                    line.Delta.text = SplitTable.Delta(d, 2);
                    line.Ahead = float.IsNaN(d) ? 0 : d < 0f ? -1 : d > 0f ? 1 : 0;
                }
                _splitCount = rows;
            }

            // the attempts, newest first, a band over each day
            DateTime day = DateTime.MinValue;
            bool first = true;
            for (int k = 0; k < _timesOrder.Count; k++)
            {
                Attempt a = _timesAttempts[_timesOrder[k]];
                DateTime d = AttemptDays.LocalDay(a.RecordedUtc);
                if (first || d != day)
                {
                    first = false;
                    day = d;
                    int count = 0;
                    for (int j = k; j < _timesOrder.Count && AttemptDays.LocalDay(_timesAttempts[_timesOrder[j]].RecordedUtc) == d; j++) count++;
                    AttemptLine band = NextAttemptLine();
                    band.Band = true;
                    band.Time.text = AttemptDays.Band(d, now) + "   " + count;
                }
                AttemptLine line = NextAttemptLine();
                line.Band = false;
                line.Done = a.Completed;
                float prev = SpotBest.BestBefore(_timesAttempts, _timesOrder[k]);
                line.NewBest = a.Completed && (float.IsNaN(prev) || a.Duration < prev);
                line.Time.text = a.Completed ? SplitTable.Time(a.Duration, 2) : "unfinished";
                line.Delta.text = a.Completed && !float.IsNaN(prev) ? SplitTable.Delta(a.Duration - prev, 2) : "";
            }
        }

        /// No attempts, golds kept: the SPLITS table lists the gold segments alone.
        private void BuildGolds(Segment s)
        {
            string route = s.RouteFingerprint();
            float[] golds = SpotBest.Golds(s.Checkpoints.Count, _attempts.LoadPracticeSegments(s.Id), _attempts.LoadUnfinished(s.Id), route);
            bool any = false;
            for (int r = 0; r < golds.Length; r++) if (!float.IsNaN(golds[r])) any = true;
            if (!any) return;   // golds of another route only: "No times yet"
            for (int r = 0; r < golds.Length; r++)
            {
                SplitLine line;
                if (r < _splitLines.Count) line = _splitLines[r]; else { line = new SplitLine(); _splitLines.Add(line); }
                line.Name.text = s.SplitName(r);
                line.Best.text = SplitTable.Time(golds[r], 2);
                line.Last.text = "";
                line.Delta.text = "";
                line.Ahead = 0;
            }
            _splitCount = golds.Length;
            _splitsAreGolds = true;
        }

        private AttemptLine NextAttemptLine()
        {
            AttemptLine l;
            if (_attemptCount < _attemptLines.Count) l = _attemptLines[_attemptCount];
            else { l = new AttemptLine(); _attemptLines.Add(l); }
            _attemptCount++;
            return l;
        }

        /// The frame: the spot's name with CLEAR TIMES, the splits table, the attempts under their days.
        private void DrawTimes(Rect area, Segment s)
        {
            RowLook k = MenuRows.DenseRow;
            float x = area.x, w = area.width, y = area.y;
            if (!ReferenceEquals(s, _timesFor))
            {
                // just picked: Tick reads its times next frame
                MenuRows.Text(new Rect(x, y, w, k.H), s.Name, 17, TextAnchor.MiddleLeft, MenuRows.White, false);
                return;
            }

            // the name, and CLEAR TIMES (it asks first, in the one confirm box)
            float cw = MenuRows.ActionWidth(ClearWord, k.Value);
            MenuRows.Text(new Rect(x, y, w - cw - 14f, k.H), _timesName, MenuRows.FitSize(_timesName, 17, w - cw - 14f), TextAnchor.MiddleLeft, MenuRows.White, false);
            if (MenuRows.Action(new Rect(x + w - cw - MenuRows.Inset, y, cw, k.H), ClearWord, k.Value, s.IsTimed && (_timesAttempts.Count > 0 || _timesGolds), TextAnchor.MiddleRight))
                AskClearTimes(s);
            y += k.H + 6f;

            if (!Host.FeatureShown(ForestOverlay.Data.Feature.Timing)) { UiText.DrawDim(x, y + 4f, w, TimingOff); return; }
            if (!s.IsTimed) { UiText.DrawDim(x, y + 4f, w, NotTimed); return; }
            if (_attemptCount == 0 && !_splitsAreGolds) { UiText.DrawDim(x, y + 4f, w, NoTimes); return; }

            // the splits table: name, then BEST LAST DELTA at fixed columns
            MenuRows.PaintBand(new Rect(x, y, w, MenuRows.BandH), SplitsHead, -1, false);
            y += MenuRows.BandH;
            const float ColW = 64f;
            float dx = x + w - MenuRows.BandPad - ColW, lx = dx - ColW, bx = lx - ColW;
            if (_splitsAreGolds)   // golds alone: one column, at the right (T-0844)
                MenuRows.Text(new Rect(dx, y, ColW, TableRowH), HeadGold, MenuRows.CapSize, TextAnchor.MiddleRight, MenuRows.Grey, true);
            else
            {
                MenuRows.Text(new Rect(bx, y, ColW, TableRowH), HeadBest, MenuRows.CapSize, TextAnchor.MiddleRight, MenuRows.Grey, true);
                MenuRows.Text(new Rect(lx, y, ColW, TableRowH), HeadLast, MenuRows.CapSize, TextAnchor.MiddleRight, MenuRows.Grey, true);
                MenuRows.Text(new Rect(dx, y, ColW, TableRowH), HeadDelta, MenuRows.CapSize, TextAnchor.MiddleRight, MenuRows.Grey, true);
            }
            y += TableRowH;
            if (_splitCount > 0)
            {
                int vis = Mathf.Max(1, Mathf.Min(_splitCount, (int)((area.yMax - y) * 0.4f / TableRowH)));
                bool scrolls = _splitCount > vis;
                _splitFirst = RowScroll.Clamp(_splitFirst, _splitCount, vis);
                if (scrolls)
                    _splitFirst = FlatBar.Draw(SplitBarId, new Rect(area.xMax - FlatBar.Width, y, FlatBar.Width, vis * TableRowH),
                                               new Rect(x, y, w, vis * TableRowH), _splitCount, vis, _splitFirst);
                float shift = scrolls ? FlatBar.Width + 6f : 0f;
                for (int n = 0; n < vis && _splitFirst + n < _splitCount; n++)
                {
                    SplitLine line = _splitLines[_splitFirst + n];
                    float ry = y + n * TableRowH;
                    MenuRows.RowLine(x, ry, w - shift);
                    float nw = (_splitsAreGolds ? dx : bx) - x - 18f - shift;   // golds alone: the name runs to the one column
                    MenuRows.Text(new Rect(x + 10f, ry, nw, TableRowH), line.Name, MenuRows.FitSize(line.Name, 13, nw), TextAnchor.MiddleLeft, MenuRows.White, false);
                    if (_splitsAreGolds)
                    {
                        MenuRows.Text(new Rect(dx - shift, ry, ColW, TableRowH), line.Best, 12, TextAnchor.MiddleRight, MenuRows.White, false);
                        continue;
                    }
                    MenuRows.Text(new Rect(bx - shift, ry, ColW, TableRowH), line.Best, 12, TextAnchor.MiddleRight, MenuRows.White, false);
                    MenuRows.Text(new Rect(lx - shift, ry, ColW, TableRowH), line.Last, 12, TextAnchor.MiddleRight, MenuRows.White, false);
                    MenuRows.Text(new Rect(dx - shift, ry, ColW, TableRowH), line.Delta, 12, TextAnchor.MiddleRight,
                                  line.Ahead < 0 ? AheadGreen : line.Ahead > 0 ? MenuRows.Red : MenuRows.Grey, false);
                }
                y += vis * TableRowH + 8f;
            }

            // the attempts under day bands, whole rows, the wheel one row a step
            MenuRows.PaintBand(new Rect(x, y, w, MenuRows.BandH), _attemptsHead, -1, false);
            y += MenuRows.BandH;
            if (_attemptCount == 0) { UiText.DrawDim(x, y + 4f, w, NoAttempts); return; }   // golds alone (T-0844)
            int avis = Mathf.Max(1, (int)((area.yMax - y) / k.H));
            bool ascroll = _attemptCount > avis;
            _attemptFirst = RowScroll.Clamp(_attemptFirst, _attemptCount, avis);
            if (ascroll)
                _attemptFirst = FlatBar.Draw(AttemptBarId, new Rect(area.xMax - FlatBar.Width, y, FlatBar.Width, avis * k.H),
                                             new Rect(x, y, w, avis * k.H), _attemptCount, avis, _attemptFirst);
            float aw = w - (ascroll ? FlatBar.Width + 6f : 0f);
            for (int n = 0; n < avis && _attemptFirst + n < _attemptCount; n++)
            {
                AttemptLine line = _attemptLines[_attemptFirst + n];
                float ry = y + n * k.H;
                if (line.Band)
                {
                    MenuRows.PaintBand(new Rect(x, ry + MenuRows.DenseGap * 0.5f, aw, k.H - MenuRows.DenseGap * 0.5f), line.Time, -1, false);
                    continue;
                }
                MenuRows.RowLine(x, ry, aw);
                MenuRows.Text(new Rect(x + 10f, ry, aw * 0.5f, k.H), line.Time, k.Label, TextAnchor.MiddleLeft,
                              !line.Done ? MenuRows.Grey : line.NewBest ? MenuRows.Yellow : MenuRows.White, false);
                if (line.Delta.text.Length > 0)
                    MenuRows.Text(new Rect(x + aw * 0.5f, ry, aw * 0.5f - MenuRows.BandPad, k.H), line.Delta, 12, TextAnchor.MiddleRight, MenuRows.Grey, false);
            }
        }

        private void AskClearTimes(Segment s)
        {
            int n = _timesAttempts.Count;
            Segment ask = s;
            Ask("Clear the times?", (n > 0 ? "Deletes this spot's " + n + (n == 1 ? " attempt" : " attempts") + ", their recordings and its golds."
                                           : "Deletes this spot's golds.") + " The spot, its start and its checkpoints stay.", "Delete",
                delegate { ClearTimesNow(ask); });
        }

        private void ClearTimesNow(Segment s)
        {
            int n = _runs != null ? _runs.ClearSavedTimes(s) : 0;
            _timesFiles = -1;   // read again: some files may have gone
            _timesCheckAt = 0f;
            _best.Remove(s.Id);
            if (n < 0)
            {
                Ctx.Log.LogWarning("Practice: could not clear all the times of '" + s.Id + "'.");
                _status = "Some attempts or golds could not be deleted. TIMES shows what is left.";
                return;
            }
            Ctx.Log.LogInfo("Practice: cleared the times of '" + s.Id + "' (" + n + " attempt file(s) removed).");
            _status = "Times cleared.";
        }
    }
}
