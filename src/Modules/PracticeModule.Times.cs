using System;
using System.Collections.Generic;
using System.Globalization;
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
            public float Best = float.NaN;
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
            if (!TabShowing || _runs == null) return;
            SyncPlaces();
            if (_page == SpotPage.Online)
            {
                Segment online = OnlineTimesSpot();   // ATTEMPTS (T-1321)
                if (online != null) RefreshTimes(online);
                return;
            }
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
            e.Best = SpotBest.Best(_scratch);
            e.Text.text = float.IsNaN(e.Best) ? "" : SpotClock.Time(e.Best, _places);
        }

        // The timer's Decimals setting, followed by every time on this page (author, 2026-12-23, T-0922).
        // A change writes the kept texts again: the list's bests here, the tables on their next look.
        private int _places = 2;
        private RunTimerModule _timer;

        /// The room a list row keeps for its best time: `least`, or as wide as "00:00.000" at these places.
        private float BestRoom(float least)
        {
            if (_roomFor != _places) { _roomFor = _places; _roomText.text = _places > 0 ? "00:00.000".Substring(0, 6 + _places) : "00:00"; }
            return Mathf.Max(least, MenuRows.Width(_roomText, 12, false) + 2f);
        }
        private int _roomFor = -1;
        private readonly GUIContent _roomText = new GUIContent("");

        private void SyncPlaces()
        {
            if (_timer == null) _timer = Host.Find<RunTimerModule>();
            int places = _timer != null ? _timer.TimeDecimals.Value : 2;
            if (places == _places) return;
            _places = places;
            foreach (KeyValuePair<string, BestEntry> b in _best)
                if (!float.IsNaN(b.Value.Best)) b.Value.Text.text = SpotClock.Time(b.Value.Best, places);
            _timesFiles = -1;
            _timesCheckAt = 0f;
            _onBuiltId = null;
            if (_community != null) _community.WebPlaces = places;
        }

        // --- the page row --------------------------------------------------------------

        /// LOCAL / ONLINE as two words at the list's left, the picked one white and underlined in yellow.
        private void DrawPageRow(float y)
        {
            // the mock's .sub: 22 px words (size 16, as Views' page row), 26 px apart, the picked one underlined (T-0929)
            float x = 0f;
            for (int i = 0; i < PageWords.Length; i++)
            {
                float aw = MenuRows.Width(PageWords[i], PracticeMock.PageWordSize, false) + 2f;
                Rect r = new Rect(x, y, aw, PageRowH);
                bool on = (int)_page == i;
                bool hot = !on && MenuRows.Hot(r);
                MenuRows.Text(r, PageWords[i], PracticeMock.PageWordSize, TextAnchor.MiddleLeft, on ? MenuRows.White : hot ? MenuRows.Hover : MenuRows.Grey, false);
                if (on) MenuRows.Fill(new Rect(r.x, y + PageRowH - 1f, aw, 2f), MenuRows.Yellow);
                if (!on && MenuRows.Click(r))
                    ShowPage(i);
                x += aw + MenuFrame.SubGap;
            }
        }

        public override string[] PageNames() { return new[] { "local", "online" }; }

        public override void ShowPage(int page)
        {
            if ((int)_page == page) return;
            _page = (SpotPage)page;
            _listFirst = 0;
            _onFirst = 0;
            // a spot of the other page is not the picked one (LOCAL holds no website copy; ONLINE has its own pick)
            if (_selected != null && SegmentLibrary.IsCommunity(_selected) != (_page == SpotPage.Online)) _selected = null;
            if (_page == SpotPage.Online && _selected == null) _selected = OnlineLocal(_onId);   // still the picked one there
            if (_page == SpotPage.Online && _community != null) _community.ImportViewOpened();
            RebuildVisible();
        }

        // --- the pane: the name row, the rule, the TIMES | EDIT pages (T-0896, mock rev 9) ---------------
        private enum SpotView { Times, Edit }
        private SpotView _view = SpotView.Times;
        private bool _keptView;                 // the attempts' ALL | KEPT
        private DateTime _pickAt = DateTime.MinValue;   // the picked attempt (by its recorded time: a rebuild reads the files again)
        private Attempt _pick;

        // the mock's pixels in units (1080 reference): name row 34 px text, a rule 64 px under the pane's top, the page words
        // 81 px down, the tables from 133 px; th 25 px, td 40 px, a day band 28 px with 8 px of ground over it
        private static readonly float NameRowH = PracticeLayout.NameRowH, RuleDown = PracticeLayout.RuleDown, PageDown = PracticeLayout.PageDown,
            PageH = PracticeLayout.PageH, TablesDown = PracticeLayout.TablesDown, ThH = MenuFrame.Units(25f), TdH = MenuFrame.Units(40f),
            ColGap = MenuFrame.Units(34f), ActGap = MenuFrame.Units(34f), PageGap = PracticeLayout.PageGap, HintH = MenuFrame.Units(38f),
            BandLineH = MenuRows.DenseGap + MenuRows.BandH, DotSide = MenuFrame.Units(11f), BarOut = MenuFrame.Units(18f);
        private static readonly float OnlineTablesDown = MenuFrame.Units(90f);   // ONLINE's tables (no pages row)
        private const float TableRowH = 24f;   // the ONLINE tables' row (their own look, not the TIMES page's)
        private const int NameSize = 25, ActSize = 18, PageSize = PracticeLayout.PageSize, ThSize = 10, TdSize = 14, HintSize = 13;
        private static readonly GUIContent[] ViewWords = { new GUIContent("TIMES"), new GUIContent("EDIT") };
        private static readonly GUIContent[] KeptWords = { new GUIContent("ALL"), new GUIContent("KEPT") };
        private static readonly Color PickedBand = MenuRows.BandFill;

        /// TIMES shows for a timed spot while timing is on; otherwise the pane is EDIT's.
        private bool TimesAvailable(Segment s)
        {
            return s != null && s.IsTimed && Host.FeatureShown(ForestOverlay.Data.Feature.Timing);
        }

        private void DrawSpotPane(Rect right, float ex, float fw, Segment s)
        {
            float x = right.x, w = right.width, y0 = right.y;
            bool times = TimesAvailable(s);
            if (!times) _view = SpotView.Edit;
            bool edit = _view == SpotView.Edit;
            if (!ReferenceEquals(_timesName.text, s.Name)) _timesName.text = s.Name;

            // the name (34 px), the page's actions at the right
            float actW;
            if (edit)
            {
                float dw = MenuRows.ActionWidth(DeleteAct, ActSize), pw = MenuRows.ActionWidth(DuplicateAct, ActSize);
                actW = dw + pw + ActGap;
                float rx = x + w - dw;
                if (MenuRows.Action(new Rect(rx, y0, dw, NameRowH), DeleteAct, ActSize, true, TextAnchor.MiddleRight)) AskDelete(s);
                if (MenuRows.Action(new Rect(rx - ActGap - pw, y0, pw, NameRowH), DuplicateAct, ActSize, true, TextAnchor.MiddleRight)) Duplicate();
            }
            else
            {
                float cw = MenuRows.ActionWidth(ClearWord, ActSize);
                actW = cw;
                if (MenuRows.Action(new Rect(x + w - cw, y0, cw, NameRowH), ClearWord, ActSize, _timesAttempts.Count > 0 || _timesGolds, TextAnchor.MiddleRight))
                    AskClearTimes(s);
            }
            float nameW = Mathf.Max(0f, w - actW - 24f);
            // shrunk a little first, then cut with '...' clear of the page's actions (T-0942)
            int nameSize = MenuRows.FitSize(_timesName, NameSize, nameW);
            CutInto(_titleCut, _titleShown, _timesName.text, nameW, nameSize, false);
            MenuRows.Text(new Rect(x, y0, nameW, NameRowH), _titleShown, nameSize, TextAnchor.MiddleLeft, MenuRows.White, false);

            // the rule, the pages, the rule between the two columns
            float ruleY = y0 + RuleDown;
            MenuRows.Fill(new Rect(x, ruleY, w, MenuRows.Px), MenuRows.Line);
            MenuRows.Fill(new Rect(ex - FrameGap * 0.5f, ruleY + MenuRows.Px, MenuRows.Px, Mathf.Max(0f, right.yMax - ruleY - MenuRows.Px)), MenuRows.Line);
            DrawViewWords(x, y0 + PageDown, times, ex - FrameGap, y0 + NameRowH, y0 + TablesDown);
            float ty = y0 + TablesDown;
            Rect left = new Rect(x, ty, fw, Mathf.Max(0f, right.yMax - ty)), rcol = new Rect(ex, ty, fw, left.height);
            if (edit)
            {
                DrawTimedHead(ex, fw, y0 + PageDown, s);
                DrawEditLeft(left, s);
                DrawEditRight(rcol, s);
                return;
            }
            DrawTimesPage(left, ex, y0 + PageDown, s);
        }

        /// The SPLITS and ATTEMPTS tables of `s` (LOCAL's TIMES, ONLINE's ATTEMPTS): `left` the first
        /// frame, the second as wide at `ex`, ALL | KEPT over it at `wordsY`.
        private void DrawTimesPage(Rect left, float ex, float wordsY, Segment s)
        {
            if (!ReferenceEquals(s, _timesFor)) return;   // just picked: Tick reads its times next frame
            if (_attemptCount == 0 && !_splitsAreGolds) { UiText.DrawDim(left.x, left.y + 4f, left.width, NoTimes); return; }
            DrawKeptWords(ex, wordsY);
            DrawSplits(left);
            DrawAttempts(new Rect(ex, left.y, left.width, left.height), s);
        }

        private static readonly GUIContent TimesHintUntimed = new GUIContent("Not timed - tick TIMED on EDIT"), TimesHintOff = new GUIContent("Timing is off - Settings > GENERAL");

        /// TIMES / EDIT: the picked one white, underlined in yellow; TIMES greyed out for a spot with no times to show.
        /// `toX`: the first frame's end; `bandTop` / `bandBottom`: under the name row, over the first table row.
        private void DrawViewWords(float x, float y, bool timesOn, float toX, float bandTop, float bandBottom)
        {
            Rect deadR = new Rect();
            for (int i = 0; i < ViewWords.Length; i++)
            {
                bool dead = i == 0 && !timesOn;
                float aw = MenuRows.Width(ViewWords[i], PageSize, true);
                bool clicked;
                float wx = x;
                x = DrawPageWord(x, y, ViewWords[i], aw, (int)_view == i, dead, out clicked);
                if (dead) deadR = new Rect(wx, y, aw, PageH);
                if (clicked && (int)_view != i) { _view = (SpotView)i; _pick = null; _pickAt = DateTime.MinValue; }
            }
            // the dead word says why on hover (T-0925): no sentence on the page; the tip on the words' own line,
            // after EDIT, wrapped where the frame is narrow, between the name row and the Name row (I-1613, T-2643)
            if (deadR.width > 0f) UiKit.HintBeside(deadR, Host.FeatureShown(ForestOverlay.Data.Feature.Timing) ? TimesHintUntimed : TimesHintOff, x, toX, bandTop, bandBottom);
        }

        private void DrawKeptWords(float x, float y)
        {
            for (int i = 0; i < KeptWords.Length; i++)
            {
                float aw = MenuRows.Width(KeptWords[i], PageSize, true);
                bool clicked;
                x = DrawPageWord(x, y, KeptWords[i], aw, (_keptView ? 1 : 0) == i, false, out clicked);
                if (clicked && (_keptView ? 1 : 0) != i) { _keptView = i == 1; _attemptFirst = 0; _colsStale = true; }
            }
        }

        /// One page word at x; returns the next word's x.
        private float DrawPageWord(float x, float y, GUIContent word, float aw, bool on, bool dead, out bool clicked)
        {
            Rect r = new Rect(x, y, aw, PageH);
            bool hot = !on && !dead && MenuRows.Hot(r);
            MenuRows.Text(new Rect(x, y, aw, PageH - MenuFrame.Units(5f)), word, PageSize, TextAnchor.MiddleLeft,
                          dead ? MenuRows.Faint : on ? MenuRows.White : hot ? MenuRows.Hover : MenuRows.Grey, true);
            if (on) MenuRows.Fill(new Rect(x, y + PageH - MenuFrame.Units(2f), aw, MenuFrame.Units(2f)), MenuRows.Yellow);
            clicked = !dead && !on && MenuRows.Click(r);
            return x + aw + PageGap;
        }

        /// EDIT's right column's heading: TIMED with its tick (the page words' line).
        private void DrawTimedHead(float x, float w, float y, Segment s)
        {
            if (!Host.FeatureShown(ForestOverlay.Data.Feature.Timing)) return;
            Rect r = new Rect(x, y, w, PageH);
            bool timed = s.IsTimed, hot = MenuRows.Hot(r);
            MenuRows.Text(new Rect(x, y, w - 40f, PageH - MenuFrame.Units(5f)), TimedWord, PageSize, TextAnchor.MiddleLeft, hot ? MenuRows.Hover : MenuRows.White, true);
            MenuRows.Tick(x + w - MenuRows.BandPad, y + (PageH - MenuFrame.Units(5f)) * 0.5f, timed, hot);
            if (MenuRows.Click(r)) TickTimed(s, timed);
        }

        // --- the TIMES page's tables ----------------------------------------------------------------
        private sealed class SplitLine
        {
            public readonly GUIContent NameShown = new GUIContent("");   // Name cut to its column (MeasureColumns)
            public int NameSize;
            public readonly GUIContent Name = new GUIContent(""), Best = new GUIContent(""), Last = new GUIContent(""), Delta = new GUIContent("");
            public int Ahead;   // delta: -1 faster, 1 slower, 0 none
            public bool Gold;   // BEST is the best segment too
        }
        private const int LineBand = 0, LineRow = 1, LineFold = 2;
        private sealed class AttemptLine
        {
            public int Kind;
            public bool NewBest, Done, Kept, Pinned;
            public int Ahead;
            public Attempt Source;
            public readonly GUIContent Label = new GUIContent(""), Time = new GUIContent(""), Delta = new GUIContent(""), Count = new GUIContent("");
        }
        private sealed class LineSet
        {
            public readonly List<AttemptLine> Lines = new List<AttemptLine>();
            public float[] Heights = new float[16];
            public int N;
            public AttemptLine Next(int kind, float h)
            {
                AttemptLine l;
                if (N < Lines.Count) l = Lines[N]; else { l = new AttemptLine(); Lines.Add(l); }
                if (N >= Heights.Length) Array.Resize(ref Heights, Heights.Length * 2);
                Heights[N] = h;
                N++;
                l.Kind = kind; l.NewBest = l.Done = l.Kept = l.Pinned = false; l.Ahead = 0; l.Source = null;
                return l;
            }
        }

        private Segment _timesFor;
        private int _timesFiles = -1;
        private bool _timesGolds;
        private long _timesGoldsStamp = -1;
        private bool _splitsAreGolds;   // no attempts: the SPLITS table shows the golds (T-0844)
        private float _spNameW;   // the SPLIT column's room (ColumnLayout.PlaceFit)
        // the least a split's name keeps (about six letters) and the least gap between the number columns
        private static readonly float NameMin = MenuFrame.Units(84f), GapMin = MenuFrame.Units(16f);
        private string _timesRoute;
        private float _timesCheckAt;
        private DateTime _timesDay;
        private readonly List<Attempt> _timesAttempts = new List<Attempt>();
        private readonly List<Attempt> _timesBefore = new List<Attempt>();
        private readonly List<int> _timesOrder = new List<int>();
        private readonly List<SplitLine> _splitLines = new List<SplitLine>();
        private int _splitCount;
        private readonly LineSet _allSet = new LineSet(), _keptSet = new LineSet();
        private int _attemptCount;
        private int _keptCount, _finishedCount;
        private readonly GUIContent _timesName = new GUIContent(""), _hintAll = new GUIContent(""), _hintKept = new GUIContent("");
        private int _splitFirst, _attemptFirst;
        private const int SplitBarId = 0x5e80, AttemptBarId = 0x5e81;
        private static readonly Color AheadGreen = new Color(0.353f, 0.784f, 0.353f, 1f);   // the mock's rgb(90,200,90)
        private static readonly Color AheadRed = new Color(0.92f, 0.31f, 0.24f, 1f);       // rgb(235,80,60)
        private bool[] _tKept = new bool[0], _tPinned = new bool[0];
        private float[] _tDur = new float[0];
        private int[] _tGroup = new int[0];

        // the column places, measured in the draw when a build or a width changed
        private bool _colsStale = true;
        private float _colsW = -1f;
        private readonly float[] _spW = new float[4], _spGap = { 0f, 0f, 0f, 0f }, _spX = new float[4];
        private readonly float[] _atW = new float[4], _atGap = new float[4], _atX = new float[4];

        private static readonly GUIContent ClearWord = new GUIContent("CLEAR TIMES");
        private static readonly GUIContent HeadSplit = new GUIContent("SPLIT"), HeadAttempt = new GUIContent("ATTEMPT"), HeadTime = new GUIContent("TIME");
        private static readonly GUIContent HeadBest = new GUIContent("BEST"), HeadLast = new GUIContent("LAST"), HeadDelta = new GUIContent("DELTA");
        private static readonly GUIContent NoTimes = new GUIContent("No times yet. Restart the spot and run it.");
        private static readonly GUIContent NoAttempts = new GUIContent("No attempts");
        private static readonly GUIContent NoKept = new GUIContent("No recordings kept");
        private static readonly GUIContent HeadGold = new GUIContent("GOLD");
        private static readonly GUIContent WordUnfinished = new GUIContent("unfinished");
        private static readonly string[] BandNames = { "", "PINNED", "BEST", "LAST FIVE" };

        /// Read when the spot changes, its file count changes, or the day does.
        private void RefreshTimes(Segment s)
        {
            bool changed = !ReferenceEquals(s, _timesFor);
            if (changed)
            {
                _timesFor = s; _timesFiles = -1; _splitFirst = 0; _attemptFirst = 0; _splitCount = 0; _attemptCount = 0; _timesName.text = s.Name;
                _pick = null; _pickAt = DateTime.MinValue; _keptView = false; _colsStale = true;
            }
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
            _allSet.N = 0;
            _keptSet.N = 0;
            _pick = null;
            _splitsAreGolds = false;
            _colsStale = true;
            if (_runs == null || !s.IsTimed) return;
            _runs.OwnAttempts(s, _timesAttempts);
            _runs.OwnUnfinished(s, _timesAttempts);   // folded into grey lines in ALL (T-1345)
            if (_timesAttempts.Count == 0)
            {
                if (_timesGolds) BuildGolds(s);
                return;
            }
            AttemptDays.NewestFirst(_timesAttempts, _timesOrder);
            int total = _timesAttempts.Count;

            // the splits: BEST = the best attempt's, LAST = the newest finished one's, DELTA = LAST
            // against the best that stood before it
            int rows = s.Checkpoints.Count + 1;
            int lastIdx = -1;
            for (int k = 0; k < _timesOrder.Count; k++)
                if (_timesAttempts[_timesOrder[k]].Completed) { lastIdx = _timesOrder[k]; break; }
            if (lastIdx >= 0)
            {
                _timesBefore.Clear();
                for (int i = 0; i < total; i++) if (i != lastIdx) _timesBefore.Add(_timesAttempts[i]);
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
                    line.Best.text = SpotClock.Time(b, _places);
                    line.Last.text = SpotClock.Time(l, _places);
                    float d = SplitTable.Diff(l, prior);
                    line.Delta.text = SpotClock.Delta(d, _places);
                    line.Ahead = SpotClock.Sign(d, _places);
                    line.Gold = SpotBest.IsGold(all.PbSplits, all.BestSegments, r);
                }
                _splitCount = rows;
            }
            // Unfinished runs alone: the SPLITS table shows the golds, as with no attempts (T-0844).
            else if (_timesGolds) BuildGolds(s);

            // what each attempt is: a recording kept (its path is in the file), pinned
            if (_tKept.Length < total) { _tKept = new bool[total]; _tPinned = new bool[total]; _tDur = new float[total]; _tGroup = new int[total]; }
            HashSet<string> pins = _runs.PinsOf(s);
            _keptCount = 0;
            _finishedCount = 0;
            for (int i = 0; i < total; i++)
            {
                Attempt a = _timesAttempts[i];
                _tKept[i] = a.Samples.Count >= 2;
                _tPinned[i] = _tKept[i] && pins.Contains(_runs.FileNameOf(a));
                _tDur[i] = a.Completed ? a.Duration : float.NaN;
                if (a.Completed) _finishedCount++;
                if (_pickAt != DateTime.MinValue && a.RecordedUtc == _pickAt) _pick = a;
            }
            _attemptCount = total;

            // clock times to the minute, to the second when two attempts share a minute
            bool seconds = false;
            for (int k = 1; k < _timesOrder.Count && !seconds; k++)
            {
                DateTime p = _timesAttempts[_timesOrder[k - 1]].RecordedUtc, q = _timesAttempts[_timesOrder[k]].RecordedUtc;
                if (Math.Abs((p - q).TotalSeconds) < 60.0 && p.Year > 2000) seconds = true;
            }

            // ALL: the attempts, newest first, a band over each day, a run of unfinished ones folded into one line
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
                    AttemptLine band = _allSet.Next(LineBand, BandLineH);
                    band.Label.text = AttemptDays.Band(d, now);
                    band.Count.text = count.ToString(CultureInfo.InvariantCulture);
                }
                if (!a.Completed)
                {
                    int run = 1;
                    while (k + run < _timesOrder.Count && !_timesAttempts[_timesOrder[k + run]].Completed
                           && AttemptDays.LocalDay(_timesAttempts[_timesOrder[k + run]].RecordedUtc) == d) run++;
                    if (run > 1)
                    {
                        AttemptLine fold = _allSet.Next(LineFold, TdH);
                        fold.Label.text = run + " unfinished";
                        k += run - 1;
                        continue;
                    }
                }
                AttemptLine line = _allSet.Next(LineRow, TdH);
                FillRow(line, _timesOrder[k], seconds ? "HH:mm:ss" : "HH:mm");
            }

            // KEPT: the pinned, then the best, then the last five recordings
            KeptPick.Pick(_timesOrder, _tKept, _tPinned, _tDur, _tGroup);
            for (int g = KeptPick.Pinned; g <= KeptPick.LastFive; g++)
            {
                int count = 0;
                for (int k = 0; k < _timesOrder.Count; k++) if (_tGroup[_timesOrder[k]] == g) count++;
                if (count == 0) continue;
                AttemptLine band = _keptSet.Next(LineBand, BandLineH);
                band.Label.text = BandNames[g];
                band.Count.text = count.ToString(CultureInfo.InvariantCulture);
                for (int k = 0; k < _timesOrder.Count; k++)
                {
                    int i = _timesOrder[k];
                    if (_tGroup[i] != g) continue;
                    AttemptLine line = _keptSet.Next(LineRow, TdH);
                    FillRow(line, i, null);
                    DateTime d = AttemptDays.LocalDay(_timesAttempts[i].RecordedUtc);
                    line.Label.text = (d == now.Date ? "Today" : d == DateTime.MinValue ? "Earlier" : d.ToString(d.Year == now.Year ? "d MMM" : "d MMM yyyy", CultureInfo.InvariantCulture))
                                      + (d == DateTime.MinValue ? "" : " " + _timesAttempts[i].RecordedUtc.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture));
                }
            }
            _hintAll.text = total.ToString("N0", CultureInfo.InvariantCulture) + (total == 1 ? " attempt, " : " attempts, ") + _finishedCount.ToString("N0", CultureInfo.InvariantCulture) + " finished";
            int listed = 0;
            for (int k = 0; k < _timesOrder.Count; k++) if (_tGroup[_timesOrder[k]] != KeptPick.None) listed++;   // what KEPT lists
            _keptCount = listed;
            _hintKept.text = _keptCount.ToString("N0", CultureInfo.InvariantCulture) + (_keptCount == 1 ? " recording" : " recordings");
        }

        private void FillRow(AttemptLine line, int i, string clockFormat)
        {
            Attempt a = _timesAttempts[i];
            line.Source = a;
            line.Done = a.Completed;
            line.Kept = _tKept[i];
            line.Pinned = _tPinned[i];
            if (clockFormat != null)
                line.Label.text = a.RecordedUtc.Year < 2000 ? "-" : a.RecordedUtc.ToLocalTime().ToString(clockFormat, CultureInfo.InvariantCulture);
            float prev = SpotBest.BestBefore(_timesAttempts, i);
            line.NewBest = a.Completed && (float.IsNaN(prev) || a.Duration < prev);
            line.Time.text = a.Completed ? SpotClock.Time(a.Duration, _places) : WordUnfinished.text;
            float d = a.Completed && !float.IsNaN(prev) ? SplitTable.Diff(a.Duration, prev) : float.NaN;
            line.Delta.text = SpotClock.Delta(d, _places);
            line.Ahead = SpotClock.Sign(d, _places);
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
                line.Best.text = SpotClock.Time(golds[r], _places);
                line.Last.text = "";
                line.Delta.text = "";
                line.Ahead = 0;
                line.Gold = false;
            }
            _splitCount = golds.Length;
            _splitsAreGolds = true;
        }

        private readonly GUIContent _cutScratch = new GUIContent("");
        private int _cutSize;
        private Func<string, float> _cutWidth;
        private float CutWidth(string s) { _cutScratch.text = s; return MenuRows.Width(_cutScratch, _cutSize, false); }

        /// The columns' places for the tables at width `w`: each content's widest text (heading or cell), the
        /// mock's gaps (34 px, the last column's content ends 10 px inside the edge).
        private void MeasureColumns(float w)
        {
            _colsStale = false;
            _colsW = w;
            // SPLITS: name, BEST, LAST, DELTA (golds alone: name, GOLD)
            int sn = _splitsAreGolds ? 2 : 4;
            _spW[0] = 0f;
            if (_splitsAreGolds) _spW[1] = MenuRows.Width(HeadGold, ThSize, true);
            else { _spW[1] = MenuRows.Width(HeadBest, ThSize, true); _spW[2] = MenuRows.Width(HeadLast, ThSize, true); _spW[3] = MenuRows.Width(HeadDelta, ThSize, true); }
            for (int i = 0; i < _splitCount; i++)
            {
                SplitLine l = _splitLines[i];
                if (_splitsAreGolds) { _spW[1] = Mathf.Max(_spW[1], MenuRows.Width(l.Best, TdSize, false)); continue; }
                _spW[1] = Mathf.Max(_spW[1], MenuRows.Width(l.Best, TdSize, false));
                _spW[2] = Mathf.Max(_spW[2], MenuRows.Width(l.Last, TdSize, false));
                _spW[3] = Mathf.Max(_spW[3], MenuRows.Width(l.Delta, TdSize, false));
            }
            _spGap[0] = _spGap[1] = _spGap[2] = ColGap;
            // the names keep room for a few letters at 4:3 (the gaps narrow first), then are cut with "..."
            float nameW = _spNameW = ColumnLayout.PlaceFit(_spW, _spGap, sn, 0f, w, MenuRows.BandPad, _spX, NameMin, GapMin);
            for (int i = 0; i < _splitCount; i++)
            {
                SplitLine l = _splitLines[i];
                string name = l.Name.text ?? "";
                l.NameShown.text = name;
                l.NameSize = MenuRows.FitSize(l.NameShown, TdSize, nameW);
                _cutSize = l.NameSize;
                if (_cutWidth == null) _cutWidth = CutWidth;
                l.NameShown.text = TextCut.NumberedEllipsis(name, nameW, _cutWidth);
            }

            // ATTEMPTS: attempt, TIME, DELTA, the ring / dot
            LineSet set = _keptView ? _keptSet : _allSet;
            _atW[0] = 0f;
            _atW[1] = MenuRows.Width(HeadTime, ThSize, true);
            _atW[2] = MenuRows.Width(HeadDelta, ThSize, true);
            _atW[3] = DotSide;
            for (int i = 0; i < set.N; i++)
            {
                AttemptLine l = set.Lines[i];
                if (l.Kind != LineRow) continue;
                _atW[1] = Mathf.Max(_atW[1], MenuRows.Width(l.Time, TdSize, false));
                _atW[2] = Mathf.Max(_atW[2], MenuRows.Width(l.Delta, TdSize, false));
            }
            _atGap[0] = _atGap[1] = ColGap;
            _atGap[2] = MenuFrame.Units(18f);
            ColumnLayout.Place(_atW, _atGap, 4, 0f, w, MenuRows.BandPad, _atX);
        }

        /// The SPLITS table: SPLIT BEST LAST DELTA, left aligned columns, a rule over every row.
        private void DrawSplits(Rect a)
        {
            if (_splitCount == 0) return;
            if (_colsStale || Mathf.Abs(_colsW - a.width) > 0.5f) MeasureColumns(a.width);
            float x = a.x, y = a.y;
            int cols = _splitsAreGolds ? 2 : 4;
            MenuRows.Text(new Rect(x, y, _spNameW, ThH), HeadSplit, ThSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
            if (_splitsAreGolds) MenuRows.Text(new Rect(x + _spX[1], y, _spW[1] + 4f, ThH), HeadGold, ThSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
            else
            {
                MenuRows.Text(new Rect(x + _spX[1], y, _spW[1] + 4f, ThH), HeadBest, ThSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
                MenuRows.Text(new Rect(x + _spX[2], y, _spW[2] + 4f, ThH), HeadLast, ThSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
                MenuRows.Text(new Rect(x + _spX[3], y, _spW[3] + 4f, ThH), HeadDelta, ThSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
            }
            y += ThH;
            int vis = Mathf.Max(1, Mathf.Min(_splitCount, (int)((a.yMax - y) / TdH)));
            bool scrolls = _splitCount > vis;
            _splitFirst = RowScroll.Clamp(_splitFirst, _splitCount, vis);
            if (scrolls)
                _splitFirst = FlatBar.Draw(SplitBarId, new Rect(a.xMax + MenuFrame.Units(12f), y, FlatBar.Width, vis * TdH),
                                           new Rect(x, y, a.width, vis * TdH), _splitCount, vis, _splitFirst);
            float nameW = _spNameW;
            for (int n = 0; n < vis && _splitFirst + n < _splitCount; n++)
            {
                SplitLine line = _splitLines[_splitFirst + n];
                float ry = y + n * TdH;
                MenuRows.Fill(new Rect(x, ry, a.width, MenuRows.Px), MenuRows.Line);
                MenuRows.Text(new Rect(x, ry, nameW, TdH), line.NameShown, line.NameSize, TextAnchor.MiddleLeft, MenuRows.White, false);
                MenuRows.Text(new Rect(x + _spX[1], ry, _spW[1] + 4f, TdH), line.Best, TdSize, TextAnchor.MiddleLeft, line.Gold ? MenuRows.Yellow : MenuRows.White, false);
                if (cols == 2) continue;
                MenuRows.Text(new Rect(x + _spX[2], ry, _spW[2] + 4f, TdH), line.Last, TdSize, TextAnchor.MiddleLeft, MenuRows.White, false);
                MenuRows.Text(new Rect(x + _spX[3], ry, _spW[3] + 4f, TdH), line.Delta, TdSize, TextAnchor.MiddleLeft,
                              line.Ahead < 0 ? AheadGreen : line.Ahead > 0 ? AheadRed : MenuRows.Grey, false);
            }
        }

        /// The ATTEMPTS table: ATTEMPT TIME DELTA under day bands (or KEPT's three), a ring where a recording is
        /// kept and a yellow dot where it is pinned; a click picks a row (a band over it), the hint at the foot.
        private void DrawAttempts(Rect a, Segment s)
        {
            LineSet set = _keptView ? _keptSet : _allSet;
            if (_colsStale || Mathf.Abs(_colsW - a.width) > 0.5f) MeasureColumns(a.width);
            float x = a.x, y = a.y;
            MenuRows.Text(new Rect(x, y, _atX[1] - ColGap, ThH), HeadAttempt, ThSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
            MenuRows.Text(new Rect(x + _atX[1], y, _atW[1] + 4f, ThH), HeadTime, ThSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
            MenuRows.Text(new Rect(x + _atX[2], y, _atW[2] + 4f, ThH), HeadDelta, ThSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
            y += ThH;
            if (set.N == 0) { UiText.DrawDim(x, y + 4f, a.width, _keptView ? NoKept : NoAttempts); return; }   // golds alone (T-0844)
            float avail = Mathf.Max(TdH, a.yMax - y - HintH);
            int total = set.N;
            _attemptFirst = Mathf.Clamp(_attemptFirst, 0, LineFit.MaxFirst(set.Heights, total, avail));
            int vis = LineFit.Visible(set.Heights, total, _attemptFirst, avail);
            bool scrolls = vis < total;
            if (scrolls)
            {
                float trackH = 0f;
                for (int n = 0; n < vis; n++) trackH += set.Heights[_attemptFirst + n];
                _attemptFirst = FlatBar.Draw(AttemptBarId, new Rect(Mathf.Min(a.xMax + BarOut, _tabW - FlatBar.Width), y, FlatBar.Width, trackH),
                                             new Rect(x - MenuRows.BandPad, y, a.width + MenuRows.BandPad, trackH), total, vis, _attemptFirst);
                _attemptFirst = Mathf.Clamp(_attemptFirst, 0, LineFit.MaxFirst(set.Heights, total, avail));
                vis = LineFit.Visible(set.Heights, total, _attemptFirst, avail);
            }
            float ry = y;
            float bandX = x - MenuRows.BandPad, bandW = a.width + MenuRows.BandPad;
            for (int n = 0; n < vis; n++)
            {
                int idx = _attemptFirst + n;
                AttemptLine line = set.Lines[idx];
                float h = set.Heights[idx];
                if (line.Kind == LineBand)
                {
                    Rect band = new Rect(bandX, ry + MenuRows.DenseGap, bandW, MenuRows.BandH);
                    MenuRows.PaintBand(band, line.Label, -1, false);
                    float cw = MenuRows.Width(line.Count, MenuRows.BandSize, true);
                    MenuRows.Text(new Rect(band.xMax - MenuRows.BandPad - cw - 2f, band.y, cw + 4f, band.height), line.Count, MenuRows.BandSize, TextAnchor.MiddleRight, MenuRows.Grey, true);
                    ry += h;
                    continue;
                }
                Rect row = new Rect(bandX, ry, bandW, h);
                if (line.Kind == LineFold)
                {
                    MenuRows.Fill(new Rect(x, ry, a.width, MenuRows.Px), MenuRows.Line);
                    MenuRows.Text(new Rect(x, ry, a.width, h), line.Label, TdSize, TextAnchor.MiddleLeft, MenuRows.Grey, false);
                    ry += h;
                    continue;
                }
                bool picked = _pick != null && ReferenceEquals(_pick, line.Source);
                bool hot = !picked && MenuRows.Hot(row);
                if (picked) MenuRows.Fill(row, PickedBand);
                else MenuRows.Fill(new Rect(x, ry, a.width, MenuRows.Px), MenuRows.Line);
                MenuRows.Text(new Rect(x, ry, _atX[1] - ColGap, h), line.Label, TdSize, TextAnchor.MiddleLeft, picked ? MenuRows.Yellow : hot ? MenuRows.Hover : MenuRows.White, false);
                MenuRows.Text(new Rect(x + _atX[1], ry, _atW[1] + 4f, h), line.Time, TdSize, TextAnchor.MiddleLeft,
                              !line.Done ? MenuRows.Grey : line.NewBest ? MenuRows.Yellow : MenuRows.White, false);
                if (line.Delta.text.Length > 0)
                    MenuRows.Text(new Rect(x + _atX[2], ry, _atW[2] + 4f, h), line.Delta, TdSize, TextAnchor.MiddleLeft, line.Ahead < 0 ? AheadGreen : line.Ahead > 0 ? AheadRed : MenuRows.Grey, false);
                if (line.Kept) Icons.Draw(line.Pinned ? IconKind.Dot : IconKind.Ring, x + _atX[3] + DotSide * 0.5f, ry + h * 0.5f, DotSide,
                                          line.Pinned ? MenuRows.Yellow : MenuRows.Grey);
                if (Live && MenuRows.Click(row)) PickAttempt(picked ? null : line.Source);
                ry += h;
            }
            GUIContent hint = _keptView ? _hintKept : _hintAll;
            MenuRows.Text(new Rect(x, ry + MenuFrame.Units(16f), a.width, HintSize * 1.5f), hint, HintSize, TextAnchor.UpperLeft, MenuRows.Grey, false);   // 16 px under the last row (the mock)
        }

        // --- picking, pinning and watching an attempt (T-0897) ---------------------------------------
        private void PickAttempt(Attempt a)
        {
            _pick = a;
            _pickAt = a != null ? a.RecordedUtc : DateTime.MinValue;
        }

        /// The spot whose attempts show: the picked one on TIMES, ONLINE's on ATTEMPTS; null for none.
        private Segment TimesSpot { get { return _page == SpotPage.Online ? OnlineTimesSpot() : _view == SpotView.Times ? _selected : null; } }

        /// An attempt of the spot shown is picked (the keys and the bottom line's).
        private bool PickShown { get { return _pick != null && _timesFor != null && ReferenceEquals(_timesFor, TimesSpot); } }

        /// ENTER watches the picked attempt when its recording is kept; the replay camera is the Views tab's.
        private void WatchPicked()
        {
            if (!PickShown || _runs == null) return;
            string why = _runs.WatchAttempt(_pick, _timesFor);
            if (why.Length > 0) Ctx.Notice.Show(why, 4f);
        }

        /// P pins the picked attempt so it is never dropped (a recording that is kept), P again lets it go.
        private void PinPicked()
        {
            if (!PickShown || _runs == null || _pick.Samples.Count < 2) return;
            bool pinned = false;
            for (int i = 0; i < _timesAttempts.Count; i++) if (ReferenceEquals(_timesAttempts[i], _pick)) pinned = _tPinned[i];
            Segment s = _timesFor;
            if (_runs.SetPinned(s, _pick, !pinned))
                Ctx.Log.LogInfo("Practice: " + (pinned ? "unpinned" : "pinned") + " the attempt of " + _pick.RecordedUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " on '" + s.Id + "'.");
            else Ctx.Notice.Show("Pin not saved.", 4f);
            _timesFiles = -1;   // read again: the pin shows
            _timesCheckAt = 0f;
        }

        private bool PickIsPinned()
        {
            for (int i = 0; i < _timesAttempts.Count; i++) if (ReferenceEquals(_timesAttempts[i], _pick)) return _tPinned[i];
            return false;
        }

        private void AskClearTimes(Segment s)
        {
            int n = _timesAttempts.Count;
            Segment ask = s;
            Ask("Clear the times?", n > 0 ? n + (n == 1 ? " attempt, its recording" : " attempts, their recordings") + " and the golds." : "The golds.", "Delete",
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
                _status = "Some times could not be deleted.";
                return;
            }
            Ctx.Log.LogInfo("Practice: cleared the times of '" + s.Id + "' (" + n + " attempt file(s) removed).");
            _status = "";   // the empty list says it (T-1068)
        }
    }
}
