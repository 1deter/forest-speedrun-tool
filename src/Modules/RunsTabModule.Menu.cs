using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The Runs tab in the fullscreen menu (T-0622; the okayed mock rev 10,
    // docs/mocks/T-0622.html; decisions.md *The Runs tab in the fullscreen
    // menu*). Units are the game's menu units (800 high).
    //
    // Run setup in two rows (the categories on START RUN's centre line,
    // DIFFICULTY / PLANE SPAWN / COMPARE TO under them); then the board on
    // the left and the picked run on the right. Row lines: solid #1f1f1f,
    // one pixel; every row draws only its top line, headings none, each
    // list's frame one bottom line, TOTAL only its bottom line; lists move
    // a whole row (Data/RowScroll), so no line ever doubles. The runner's own
    // row (named by the runner name, not YOU: T-0773) is one row of the board
    // list (sticky to the bottom edge while below the view, in place at its
    // rank, sticky to the top once passed). Every column is left-aligned;
    // every delta reads from the runner's side (+ red = time lost).
    // T-0773 (the closing review): BOARD and the picked run are heading
    // bands, the filters underlined words in BOARD's band.
    // ------------------------------------------------------------------
    public sealed partial class RunsTabModule
    {
        private static readonly Color Rule = new Color(0.122f, 0.122f, 0.122f, 1f);
        private static readonly Color YouBg = new Color(0.09f, 0.078f, 0f, 1f);
        private static readonly Color SelBg = new Color(0.09f, 0.09f, 0.09f, 1f);
        private const float MRow = 30f, MGut = 8f;
        private const float CheckRowH = 22f;   // DrawBoardStatus's CHECK NOW row

        private int _boardFirst, _splitFirst;
        private string _splitFor = "";
        private Reference _splitKind;

        public override void DrawTab(Rect area) { DrawMenuTab(area); }

        private static float Ln { get { return 1f / WinPx.K; } }

        // ------------------------------------------------------------------
        // the tab
        // ------------------------------------------------------------------

        private void DrawMenuTab(Rect area)
        {
            float w = area.width, h = area.height;
            _pageW = w;
            SyncOwnName();
            St(14, TextAnchor.MiddleLeft, CWhite);   // (re)builds the styles
            _ddDiff.Configure(true); _ddSpawn.Configure(true); _ddCmp.Configure(true);
            if (_runMode == null) return;
            bool narrow = MenuFrame.Narrow(w);
            RunCategory cat = _runMode.PickedCategory;
            if (cat == null) _nav.OnList = true;   // nothing to open a page for

            // the held problem reports are one notice and one row on Settings > GENERAL (T-0782)
            const float extraH = 0f;

            MenuKeys();
            bool guiWas = GUI.enabled;
            if (_nav.BoxOpen) { Dropdown.CloseAll(); GUI.enabled = false; }   // the page under the panel takes no click and no hover

            if (_nav.OnList) DrawCategoryList(w, h - extraH - 4f);
            else
            {
                float y = DrawPageHeader(w);
                float colTop = y + 12f, colH = h - extraH - 4f - colTop;
                if (Boards != null && colH > 200f)
                {
                    string diff = _runMode.StripNewGame ? RunsBoard.BoardDifficulty(cat, _runMode.Difficulty) : "";
                    BoardState b = Boards.Get(cat.Id, diff, _view);
                    // the status under the list is one line; the Upload hint may wrap onto a second (4:3), so it keeps room above BACK;
                    // and the CHECK NOW row under it (22, DrawBoardStatus) - it was cut in half by BACK (audit r3 I-0260)
                    int rows = RunsBoard.MenuRows(colH, MRow, CheckRowH, b.NeedsUploads);
                    _board = b;
                    if (!string.Equals(b.Key, _lastBoardKey)) { _lastBoardKey = b.Key; _boardFirst = 0; }
                    YouOf(b);
                    _pickedRun = PickedRunOf(b);
                    SaySoughtSent(b);
                    float lw = narrow ? Mathf.Round(w * 0.47f) : Mathf.Round((w - 40f) / 2f);
                    float rw = w - lw - 40f;
                    DrawMenuBoard(lw, colTop, rows, narrow, b, cat, diff);
                    DrawMenuPicked(lw + 40f, rw, colTop, rows, narrow, b, cat);
                    // the divider meets the setup's line above it as a T
                    if (Repaint) Fill(new Rect(lw + 20f, y, Ln, colTop + colH - y), Faint);
                }
            }
            GUI.enabled = guiWas;

            DrawMenus(0f, h);
            if (_nav.RulesOpen) DrawRulesPanel(w, h);   // over everything of the tab
            else if (_nav.WarnOpen) DrawWarnPanel(w, h);
        }


        // The menu field label: bold like the list it opens (author, 2026-12-20, T-1013).
        private GUIStyle _mlabBold, _mlabBoldOn, _mlabBoldFrom, _mlabBoldOnFrom;
        private GUIStyle MLabelStyle(bool open)
        {
            GUIStyle from = St(13, TextAnchor.MiddleLeft, CGrey), fromOn = St(13, TextAnchor.MiddleLeft, CAccent);
            if (!ReferenceEquals(from, _mlabBoldFrom)) { _mlabBoldFrom = from; _mlabBold = new GUIStyle(from); _mlabBold.fontStyle = FontStyle.Bold; }
            if (!ReferenceEquals(fromOn, _mlabBoldOnFrom)) { _mlabBoldOnFrom = fromOn; _mlabBoldOn = new GUIStyle(fromOn); _mlabBoldOn.fontStyle = FontStyle.Bold; }
            return open ? _mlabBoldOn : _mlabBold;
        }

        // A field's label and place; wraps to a new row when it would overflow (the boxes are 32 high, 12 apart).
        private float MField(ref float x, ref float y, float w, float fw, GUIContent label, float labelW, Dropdown dd)
        {
            if (x > 0f && x + fw > w) { x = 0f; y += DropdownMath.BoxH + 12f + _ddExtra; _ddExtra = 0f; }
            WinPx.Label(new Rect(x, y, labelW, DropdownMath.BoxH), label, MLabelStyle(dd.IsOpen));
            float at = x;
            x += fw + 30f;
            return at;
        }

        // ------------------------------------------------------------------
        // the board
        // ------------------------------------------------------------------

        private BoardState _mRowsFor;
        private int _mRowsVersion = -1, _mRowsDec = -1;
        private double _mRowsYou;         // as _rowsYou
        private bool _mRowsNarrow;
        private string[] _mRank = new string[0], _mName = new string[0], _mTime = new string[0], _mDelta = new string[0];
        private int[] _mDeltaCol = new int[0];
        private CategoryRun[] _mRun = new CategoryRun[0];
        private float[] _mShownW = new float[0];   // the shown name's width: a speedrun.com row's SRC tag follows it
        private int _mCount, _mYou = -1;
        private string _mLink = "";
        private float _mLinkW = -1f, _mHeadK = -1f;
        private static readonly GUIContent BoardHead = new GUIContent("BOARD"), PickedHead = new GUIContent("PICKED RUN");
        // the runner-name filter word, cut to its room in the BOARD band
        private readonly CutMemo _ownCut = new CutMemo();
        private readonly GUIContent _ownMeasureC = new GUIContent("");
        private Func<string, float> _ownMeasure;
        private float _ownRoomW = -1f, _ownRoom;

        private float OwnWordWidth(string s)
        {
            _ownMeasureC.text = s;
            return MenuRows.Width(_ownMeasureC, MenuRows.BandSize, true);
        }
        // the heading bands sit over the column headings (y 32), level on both sides
        private const float HeadBandY = 32f - MenuRows.BandH - 5f;

        private void SyncMenuRows(BoardState b, bool narrow)
        {
            int dec = Decimals;
            double you = YourSeconds(b);
            if (ReferenceEquals(_mRowsFor, b) && _mRowsVersion == b.Version && _mRowsDec == dec && _mRowsNarrow == narrow && _mRowsYou.Equals(you)) return;
            _mRowsFor = b; _mRowsVersion = b.Version; _mRowsDec = dec; _mRowsNarrow = narrow; _mRowsYou = you;
            CategoryBoardData d = b.Data;
            int n = d != null ? d.Runs.Count : 0;
            CategoryRun youRun = YouOf(b);
            bool extra = false;
            _mYou = -1;
            bool mine = b.View == CategoryBoard.Mine;
            for (int i = 0; i < n; i++)
            {
                // MY RUNS lists only your runs: the best one is YOU, the others read against it
                bool hit = mine ? youRun != null && d.Runs[i].AttemptId == youRun.AttemptId : RunsBoard.IsOwnRun(youRun, d.Runs[i], _ownId);
                if (hit) { _mYou = i; break; }
            }
            if (_mYou < 0 && youRun != null && b.View == CategoryBoard.Top) { extra = true; _mYou = n; }   // not among the 50: the row below the list's last
            int m = n + (extra ? 1 : 0);
            _mCount = m;
            _mRank = new string[m]; _mName = new string[m]; _mTime = new string[m]; _mDelta = new string[m];
            _mDeltaCol = new int[m]; _mRun = new CategoryRun[m];
            for (int i = 0; i < m; i++)
            {
                CategoryRun r = extra && i == n ? youRun : d.Runs[i];
                bool isYou = i == _mYou;
                _mRun[i] = r;
                _mRank[i] = b.View == CategoryBoard.Mine ? "" : r.Rank > 0 ? r.Rank.ToString() : "";
                _mName[i] = b.View == CategoryBoard.Mine ? OwnRowName(r) + " · " + (r.SetDay.Length >= 10 ? r.SetDay.Substring(5) : r.SetDay)
                          : isYou ? OwnRowName(r) : (r.Name ?? "").ToUpperInvariant();
                _mTime[i] = RunsBoard.Time(r.TimerMs);
                if (isYou || double.IsNaN(you)) { _mDelta[i] = ""; _mDeltaCol[i] = CGrey; }
                else
                {
                    // from your side: + (red) = you are slower than them
                    double dl = MenuColumns.YourSide(r.TimerMs / 1000.0, you);
                    int sg = RunsBoard.Sign(dl, dec);
                    // MY RUNS: the best row (even to the decimals) is the one the others read against: blank
                    _mDelta[i] = mine && sg == 0 ? "" : RunsBoard.Delta(dl, dec);
                    _mDeltaCol[i] = sg > 0 ? CRed : sg < 0 ? CGreen : CGrey;
                }
            }
            int runners = d != null ? d.Runners : 0;
            if (runners <= 0) _mLink = "";
            else if (!narrow) _mLink = RunsBoard.LinkText(b.View, runners).ToUpperInvariant();
            else _mLink = b.View == CategoryBoard.Mine ? "ON THE WEBSITE" : "ALL " + runners + " ON THE WEBSITE";
            _mLinkW = -1f;
            _mCutW = -1f;
            _mRowsStamp++;
        }

        // The board's columns by the one rule (Data/TableColumns): # / TIME / DELTA are each as wide as their
        // longest text, heading included, plus the gap; RUNNER takes the rest. Measured when the rows or the
        // scale change, never per frame.
        private int _mRowsStamp, _mColStamp = -1;
        private float _mColK = -1f;
        private readonly float[] _mCols = new float[3];

        private float[] BoardColumns()
        {
            if (_mColStamp == _mRowsStamp && _mColK == WinPx.K) return _mCols;
            _mColStamp = _mRowsStamp; _mColK = WinPx.K;
            GUIStyle cell = St(14, TextAnchor.MiddleLeft, CWhite), head = St(11, TextAnchor.MiddleLeft, CGrey);
            float rank = WidthOf("#", head), time = WidthOf("TIME", head), delta = WidthOf("DELTA", head);
            for (int i = 0; i < _mCount; i++)
            {
                rank = Math.Max(rank, WidthOf(_mRank[i], cell));
                time = Math.Max(time, WidthOf(_mTime[i], cell));
                delta = Math.Max(delta, WidthOf(_mDelta[i], cell));
            }
            _mCols[0] = TableColumns.Column(rank); _mCols[1] = TableColumns.Column(time); _mCols[2] = TableColumns.Column(delta);
            return _mCols;
        }

        // A long runner name ends in "..." before the TIME column, with a gap (T-0624).
        private string[] _mShown = new string[0];
        private float _mCutW = -1f, _mCutK = -1f;

        private GUIStyle _nameStyle;
        private Func<string, float> _nameMeasure;
        private float NameWidth(string t) { return WidthOf(t, _nameStyle); }

        private void CutNames(float nameW)
        {
            if (_mCutW == nameW && _mCutK == WinPx.K && _mShown.Length == _mCount) return;
            _mCutW = nameW; _mCutK = WinPx.K;
            _mShown = new string[_mCount];
            _mShownW = new float[_mCount];
            _nameStyle = St(14, TextAnchor.MiddleLeft, CWhite);
            if (_nameMeasure == null) _nameMeasure = NameWidth;
            float room = nameW - TableColumns.Gap;
            float tag = SrcTagW() + SrcTagGap;
            for (int i = 0; i < _mCount; i++)
            {
                bool src = _mRun[i] != null && _mRun[i].Src;
                _mShown[i] = TextCut.Ellipsis(_mName[i], src ? Mathf.Max(20f, room - tag) : room, _nameMeasure);
                _mShownW[i] = src ? WidthOf(_mShown[i], _nameStyle) : 0f;
            }
        }

        private void DrawMenuBoard(float lw, float top, int rows, bool narrow, BoardState b, RunCategory cat, string diff)
        {
            SyncMenuRows(b, narrow);
            WinPx.BeginGroup(new Rect(0f, top, lw, 100000f));
            if (_mHeadK != WinPx.K) { _mHeadK = WinPx.K; _mLinkW = -1f; _ownRoomW = -1f; }
            float ln = Ln;

            // BOARD is a band (the closing review: every heading a band); the filters are its
            // underlined words at the right (TOP TIMES / RECENT / the runner's name)
            Rect band = new Rect(0f, HeadBandY, lw, MenuRows.BandH);
            MenuRows.PaintBand(band, BoardHead, -1, false);
            int picked = Array.IndexOf(FilterViews, _view);
            // the runner's name is cut with "..." to the room the band leaves it, never over BOARD;
            // a room smaller than a letter and its ellipsis falls back to OWN RUNS (T-0781)
            if (_ownRoomW != lw) { _ownRoomW = lw; _ownRoom = Mathf.Floor(MenuRows.BandWordRoom(band, BoardHead, FilterWords, 2)); }
            if (_ownMeasure == null) _ownMeasure = OwnWordWidth;
            _ownCut.Update(FilterNames[2], _ownRoom, Mathf.RoundToInt(WinPx.K * 100f), _ownMeasure, OwnRunsWord);
            FilterWords[2].text = _ownCut.Text;
            int fi = MenuRows.BandWords(band, FilterWords, picked);
            if (fi >= 0 && fi != picked) SetView(FilterViews[fi], cat);

            // an empty board (loaded, no runs): no column headings and no bottom line, only NO RUNS YET.
            // level with the picked run's sentence at the right
            bool empty = b.Data != null && b.Data.Runs.Count == 0;

            // the heading row: no line of its own (the first row's top line is the line under it)
            float[] fixedW = BoardColumns();
            float nameW = TableColumns.NameWidth(lw - MGut - 14f, fixedW, 60f);
            CutNames(nameW);
            float xRank = TableInset, xName = xRank + fixedW[0], xTime = xName + nameW, xDelta = xTime + fixedW[1];
            if (empty) DimText(0, 40f, lw, "NO RUNS YET.");
            else
            {
                T(xRank, 32f, fixedW[0], 30f, "#", 11, TextAnchor.MiddleLeft, CGrey);
                T(xName, 32f, nameW, 30f, "RUNNER", 11, TextAnchor.MiddleLeft, CGrey);
                T(xTime, 32f, fixedW[1], 30f, "TIME", 11, TextAnchor.MiddleLeft, CGrey);
                T(xDelta, 32f, fixedW[2], 30f, "DELTA", 11, TextAnchor.MiddleLeft, CGrey);
            }

            float listTop = 62f;
            int vis = rows + 1;
            int m = _mCount;
            _boardFirst = RowScroll.Clamp(_boardFirst, m, vis);
            if (m > 0)
            {
                float rowW = lw - MGut;
                int eff = Math.Min(vis, m);
                StickyPlace place;
                int slot = RowScroll.StickySlot(_mYou, _boardFirst, eff, out place);
                for (int s = 0; s < eff && _boardFirst + s < m; s++)
                {
                    if (s == slot) continue;
                    DrawMenuRow(rowW, listTop + s * MRow, _boardFirst + s, b, xRank, fixedW[0], xName, nameW, xTime, fixedW[1], xDelta, fixedW[2]);
                }
                if (slot >= 0)
                {
                    if (place != StickyPlace.InPlace && Repaint) Fill(new Rect(0f, listTop + slot * MRow, rowW, MRow), Color.black);   // covers the row it sticks over
                    DrawMenuRow(rowW, listTop + slot * MRow, _mYou, b, xRank, fixedW[0], xName, nameW, xTime, fixedW[1], xDelta, fixedW[2]);
                }
                _boardFirst = FlatBar.Draw(1, new Rect(lw - MGut, listTop, MGut, vis * MRow), new Rect(0f, listTop, lw, vis * MRow), m, vis, _boardFirst);
            }
            float listBottom = listTop + vis * MRow;
            if (Repaint && !empty) Fill(new Rect(0f, listBottom, lw, ln), Rule);   // the frame's one bottom line

            // under the list: the website link at the right, level with COMPARE / WATCH
            float ay = listBottom + ln + 14f;
            CategoryBoardData d = b.Data;
            if (_mLink.Length > 0)
            {
                if (_mLinkW < 0f) _mLinkW = WidthOf(_mLink, St(14, TextAnchor.MiddleRight, CDim)) + 2f;
                float total = _mLinkW + 16f;
                float lx = lw - total;
                Rect lr = new Rect(lx, ay, total, 24f);
                bool lhot = Hover(lr);
                // the link stays: the browser opening is the answer (T-1068)
                T(lx, ay, _mLinkW, 24f, _mLink, 14, TextAnchor.MiddleRight, lhot ? CHover : CAct);
                if (Repaint) ArrowUpRight(lx + _mLinkW + 5f, ay + 7f, lhot ? Col(CHover) : Col(CAct));
                if (Click(lr)) OpenBoardPage(b, cat, diff);
            }
            DrawBoardStatus(ay + 24f + 4f, lw, b, d, empty);
            WinPx.EndGroup();
        }

        private void DrawMenuRow(float w, float y, int idx, BoardState b, float xRank, float wRank, float xName, float wName, float xTime, float wTime, float xDelta, float wDelta)
        {
            CategoryRun r = _mRun[idx];
            bool sel = r == _pickedRun;
            bool own = idx == _mYou;
            Rect row = new Rect(0f, y, w, MRow);
            bool hot = Hover(row);
            float ln = Ln;
            if (Repaint)
            {
                // a row's colour stops at its own top line, so every line looks the same over every row
                if (own) Fill(new Rect(0f, y + ln, w, MRow - ln), YouBg);
                if (sel) { Fill(new Rect(0f, y + ln, w, MRow - ln), SelBg); Fill(new Rect(0f, y + ln, 3f, MRow - ln), UiKit.Accent); }
                Fill(new Rect(0f, y, w, ln), Rule);
            }
            int rc = r.Rank == 1 ? CGold : r.Rank == 2 ? CSilver : r.Rank == 3 ? CBronze : CGrey;
            T(xRank, y, wRank, MRow, _mRank[idx], 14, TextAnchor.MiddleLeft, rc);
            T(xName, y, wName, MRow, _mShown[idx], 14, TextAnchor.MiddleLeft, hot ? CHover : CWhite);
            if (r.Src) DrawSrcTag(xName + _mShownW[idx] + SrcTagGap, y, MRow);
            T(xTime, y, wTime, MRow, _mTime[idx], 14, TextAnchor.MiddleLeft, hot ? CHover : CWhite);
            T(xDelta, y, wDelta, MRow, _mDelta[idx], 14, TextAnchor.MiddleLeft, _mDeltaCol[idx]);
            if (Click(row)) ClickRun(r, sel, b);
        }

        // ------------------------------------------------------------------
        // the picked run
        // ------------------------------------------------------------------

        private sealed class MenuPick
        {
            public BoardState Board; public int Version, Dec; public string RunId;
            public Reference Kind; public BoardComparison Cmp; public OwnRunData Own; public bool Narrow, IsOwn, ForSrc;
            public string Head1 = "", Name = "", Aside = "";
            public readonly GUIContent Band = new GUIContent(""), BandAside = new GUIContent("");
            public string[] Heads, Names;
            public string[][] Cell;
            public int[][] Col;
            public float[] Fixed;
            public int Rows;           // every row, TOTAL last
            public float HeadK = -1f, HeadW, H1W, MeasK = -1f, MeasW;
            public GUIContent HeadState;
            public string PickHead;    // the Compare to column's heading, uncut
        }

        // The picked run's columns by the one rule: each is its longest text (heading included) + the gap.
        // The Compare to column's heading can name a whole co-op team: a runner's name is cut, so the
        // split names keep the room they need (SplitRoom at most). The other headings are never cut.
        private const float SplitRoom = 120f;
        private static readonly Func<string, float> _headWidth = HeadWidth;
        private static float HeadWidth(string s) { return WidthOf(s, St(11, TextAnchor.MiddleLeft, CGrey)); }

        private void MeasurePick(MenuPick v, float tw)
        {
            v.MeasK = WinPx.K; v.MeasW = tw;
            int pick = v.IsOwn ? v.Heads.Length - 1 : 2;
            if (v.PickHead == null) v.PickHead = v.Heads[pick];
            v.Heads[pick] = v.PickHead;
            float others = 0f, pickCells = 0f;
            GUIStyle cell = St(14, TextAnchor.MiddleLeft, CWhite), head = St(11, TextAnchor.MiddleLeft, CGrey);
            for (int c = 0; c < v.Fixed.Length; c++)
            {
                float m = c + 1 == pick ? 0f : WidthOf(v.Heads[c + 1], head);
                for (int i = 0; i < v.Rows; i++) m = Math.Max(m, WidthOf(v.Cell[i][c], cell));
                if (c + 1 == pick) { pickCells = m; continue; }
                v.Fixed[c] = TableColumns.Column(m);
                others += v.Fixed[c];
            }
            float named = Math.Max(pickCells, WidthOf(v.PickHead, head));
            if (v.Kind != Reference.Board) { v.Fixed[pick - 1] = TableColumns.Column(named); return; }
            float split = 0f;
            for (int i = 0; i < v.Rows; i++) split = Math.Max(split, WidthOf(v.Names[i], cell));
            split = Math.Min(SplitRoom, TableInset + split + TableColumns.Gap);
            v.Fixed[pick - 1] = TableColumns.CappedColumn(named, pickCells, tw, others, split);
            v.Heads[pick] = TableColumns.Cut(v.PickHead, v.Fixed[pick - 1], _headWidth);
        }

        private MenuPick _mp;

        // forSrc: run is a speedrun.com row's tool run, shown by SHOW TOOL RUN (not the ranked time)
        private MenuPick BuildMenuPick(BoardState b, CategoryRun run, OwnRunData own, bool narrow, bool forSrc)
        {
            int dec = Decimals;
            Reference kind = _timer != null ? _timer.ReferenceKind : Reference.Best;
            BoardComparison bc = _timer != null ? _timer.BoardComparisonNow : null;
            MenuPick v = _mp;
            if (v != null && ReferenceEquals(v.Board, b) && v.Version == b.Version && v.Dec == dec && v.RunId == run.AttemptId
                && v.Kind == kind && ReferenceEquals(v.Cmp, bc) && ReferenceEquals(v.Own, own) && v.Narrow == narrow && v.ForSrc == forSrc) return v;

            v = new MenuPick { Board = b, Version = b.Version, Dec = dec, RunId = run.AttemptId, Kind = kind, Cmp = bc, Own = own, Narrow = narrow, ForSrc = forSrc };
            _mp = v;
            bool isOwn = IsOwn(b, run);
            v.IsOwn = isOwn;
            // No own runs in the category, or none with splits: the board run's own splits, the pick column "-" (T-0625)
            int rows = RunsBoard.PickedRows(own != null ? own.Rows : 1, run.SplitsMs, run.TimerMs);
            int last = rows - 1;
            v.Rows = rows;
            double[] cum = RunsBoard.Cumulative(run.SplitsMs, run.TimerMs, rows);
            double[] seg = RunsBoard.Segments(cum);
            double[] cmp = CompareCumulative(own, bc, kind, rows);      // the Compare to pick drives both tables
            double[] cs = RunsBoard.Segments(cmp);
            v.Names = new string[rows];
            v.Cell = new string[rows][];
            v.Col = new int[rows][];
            for (int i = 0; i < rows; i++) v.Names[i] = i == last ? "TOTAL" : SplitLabel(i);
            string pickName = RunsBoard.CompareName(kind, bc != null ? bc.Name : null).ToUpperInvariant();
            string day = run.SetDay;

            if (!isOwn)
            {
                // SPLIT | THEM | <pick> | SEGMENT; the segment delta is yours minus theirs
                v.Fixed = MenuColumns.Them(narrow);
                v.Heads = new[] { "SPLIT", "THEM", pickName, "SEGMENT" };
                for (int i = 0; i < rows; i++)
                {
                    bool tot = i == last && rows > 1;
                    double dl = tot ? MenuColumns.YourSide(cum[last], cmp[last]) : MenuColumns.YourSide(seg[i], cs[i]);
                    int sg = RunsBoard.Sign(dl, dec);
                    v.Cell[i] = new[] { Tm(cum[i]), Tm(cmp[i]), RunsBoard.Delta(dl, dec) };
                    v.Col[i] = new[] { CWhite, CWhite, double.IsNaN(dl) ? CGrey : sg > 0 ? CRed : sg < 0 ? CGreen : CGrey };
                }
                v.Head1 = run.Rank > 0 ? "#" + run.Rank : "RUN";
                v.Name = (run.Name ?? "").ToUpperInvariant();
                v.Aside = day + (run.RankWhenSet > 0 ? " · #" + run.RankWhenSet + " WHEN SET" : "");
                if (forSrc) { v.Head1 = ""; v.Aside = ToolRunTitle; }
                return v;
            }

            // your own run against the pick: SPLIT | TIME | SEGMENT | [BEST SEGMENT] | VS ...
            double[] bs = own != null ? RunsBoard.Segments(RunsBoard.InRows(own.BestSegmentSplits, rows)) : RunsBoard.Segments(RunsBoard.InRows(null, rows));
            double sob = own != null && !float.IsNaN(own.SumOfBest) ? own.SumOfBest : double.NaN;
            bool showBest = MenuColumns.ShowBestSegment(narrow);
            v.Fixed = MenuColumns.Own(narrow);
            v.Heads = showBest ? new[] { "SPLIT", "TIME", "SEGMENT", "BEST SEGMENT", MenuColumns.VsHead(pickName) }
                               : new[] { "SPLIT", "TIME", "SEGMENT", MenuColumns.VsHead(pickName) };
            for (int i = 0; i < rows; i++)
            {
                bool tot = i == last;
                bool gold = !tot && !double.IsNaN(seg[i]) && !double.IsNaN(bs[i]) && Math.Abs(seg[i] - bs[i]) < 0.0005;
                double dl = tot && rows > 1 ? cum[last] - cmp[last] : seg[i] - cs[i];
                int sg = RunsBoard.Sign(dl, dec);
                int dcol = double.IsNaN(dl) ? CGrey : sg > 0 ? CRed : sg < 0 ? CGreen : CGrey;
                string segT = tot && rows > 1 ? "" : Tm(seg[i]);
                string bestT = tot ? Tm(sob) : Tm(bs[i]);
                if (showBest)
                {
                    v.Cell[i] = new[] { Tm(cum[i]), segT, bestT, RunsBoard.Delta(dl, dec) };
                    v.Col[i] = new[] { CWhite, gold ? CGold : CWhite, CGrey, dcol };
                }
                else
                {
                    v.Cell[i] = new[] { Tm(cum[i]), segT, RunsBoard.Delta(dl, dec) };
                    v.Col[i] = new[] { CWhite, gold ? CGold : CWhite, dcol };
                }
            }
            CategoryRun yb = YouOf(b);
            bool best = yb != null && run.AttemptId == yb.AttemptId;
            v.Head1 = best ? "PB" : "THIS RUN";   // no your / my (T-0773)
            v.Aside = day + (best ? " · " + RunsBoard.RankWhenSet(run.Rank, run.RankWhenSet).ToUpperInvariant() : "");
            if (forSrc) v.Aside = ToolRunTitle;
            return v;
        }

        private void DrawMenuPicked(float x0, float rw, float top, int rows, bool narrow, BoardState b, RunCategory cat)
        {
            WinPx.BeginGroup(new Rect(x0, top, rw, 100000f));
            CategoryRun run = _pickedRun;
            if (run == null)
            {
                MenuRows.PaintBand(new Rect(0f, HeadBandY, rw, MenuRows.BandH), PickedHead, -1, false);
                float after = 40f + DimText(0, 40f, rw, b.Data == null ? "The runs appear here once the board loads." : "NO RUN TO SHOW.");
                if (_pickMsg.Length > 0) DimText(0, after + 6f, rw, _pickMsg);   // a rejected run the notice named (T-1034)
                else if (b.Data != null && !OwnLoading && cat != null && OwnFailed(cat.Id)) DimText(0, after + 6f, rw, NotAllRead);   // as the list's NOT READ (I-1249)
                else if (cat != null && OlderOnlyFor(cat.Id)) DimText(0, after + 6f, rw, OlderNote);   // as the list's OLDER VERSION (T-2554)
                WinPx.EndGroup();
                return;
            }
            CategoryRun ranked = null;   // a speedrun.com row whose tool run is shown (SHOW TOOL RUN)
            if (run.Src)
            {
                if (!_showTool || run.Tool == null) { DrawMenuSrcPicked(rw, rows, run); WinPx.EndGroup(); return; }
                ranked = run;
                run = run.Tool;
            }
            OwnRunData own = OwnRuns(cat.Id);
            MenuPick v = BuildMenuPick(b, run, own, narrow, ranked != null);
            if (v.MeasK != WinPx.K || v.MeasW != rw - MGut) MeasurePick(v, rw - MGut);
            float ln = Ln;

            // one band: #rank NAME, the date (and the rank when set) grey at its right; a sent run's state beside it (T-1010)
            SentRun sent = ranked == null && v.IsOwn && _src != null ? _src.SentOf(run.AttemptId) : null;
            if (sent != null) { _src.WantStatus(run.AttemptId); if (run.AttemptId == _openedId) _src.Opened(sent); }
            GUIContent state = sent == null || run.SrcUrl.Length > 0 ? null : sent.Status == SrcSend.Rejected ? RejectedWord
                             : sent.Status == SrcSend.Waiting ? AwaitingWord : null;
            if (v.HeadK != WinPx.K || v.HeadW != rw || !ReferenceEquals(v.HeadState, state))
            {
                v.HeadK = WinPx.K; v.HeadW = rw; v.HeadState = state;
                v.BandAside.text = v.Aside.ToUpperInvariant();
                v.H1W = MenuRows.Width(v.BandAside, MenuRows.BandSize, true);
                string head = v.Head1.Length > 0 && v.Name.Length > 0 ? v.Head1 + "  " + v.Name : v.Head1 + v.Name;
                v.Band.text = TextCut.Ellipsis(head, PickBandRoom(rw, v.BandAside, v.H1W, state), _bandWidth);   // a team's names (T-2806)
            }
            DrawPickBand(rw, v.Band, v.BandAside, v.H1W, state, state == RejectedWord ? MenuRows.Red : MenuRows.Yellow);

            // columns: the first takes what the others leave; the gutter's room is kept on the right
            float tw = rw - MGut;
            float sum = 0f;
            for (int c = 0; c < v.Fixed.Length; c++) sum += v.Fixed[c];
            float firstW = Mathf.Max(70f, tw - sum);
            for (int c = 0; c < v.Heads.Length; c++)
            {
                float cx = c == 0 ? TableInset : firstW + SumTo(v.Fixed, c - 1);
                float cwid = c == 0 ? firstW - TableInset - TableColumns.Gap : v.Fixed[c - 1];
                T(cx, 32f, cwid, 30f, v.Heads[c], 11, TextAnchor.MiddleLeft, CGrey);
            }

            int n = v.Rows > 1 ? v.Rows - 1 : 0;       // the splits; TOTAL is under the list
            if (!string.Equals(_splitFor, v.RunId) || _splitKind != v.Kind) { _splitFor = v.RunId; _splitKind = v.Kind; _splitFirst = 0; }
            _splitFirst = RowScroll.Clamp(_splitFirst, n, rows);
            float listTop = 62f;
            for (int s = 0; s < rows && _splitFirst + s < n; s++)
                DrawMenuSplit(tw, listTop + s * MRow, _splitFirst + s, v, firstW, true);
            _splitFirst = FlatBar.Draw(2, new Rect(rw - MGut, listTop, MGut, rows * MRow), new Rect(0f, listTop, rw, rows * MRow), n, rows, _splitFirst);
            float listBottom = listTop + rows * MRow;
            if (Repaint) Fill(new Rect(0f, listBottom, rw, ln), Rule);
            // TOTAL: only its bottom line
            float totalTop = listBottom + ln;
            DrawMenuSplit(tw, totalTop, v.Rows - 1, v, firstW, false);
            if (Repaint) Fill(new Rect(0f, totalTop + MRow - ln, rw, ln), Rule);

            // COMPARE / WATCH under the table
            float ay = totalTop + MRow + 14f;
            bool cmpLocked = _timer != null && _timer.ComparisonLocked;
            BoardComparison bcNow = _timer != null ? _timer.BoardComparisonNow : null;
            bool comparing = bcNow != null && bcNow.AttemptId == run.AttemptId;
            float ax = 0f;
            if (!v.IsOwn)
            {
                string cl = comparing ? "COMPARING" : "COMPARE";
                float cwid = WidthOf(cl, St(14, TextAnchor.MiddleLeft, CWhite)) + 4f;
                bool was = GUI.enabled;
                GUI.enabled = was && !cmpLocked;
                if (Link(ax, ay, cwid, 24f, cl, 14, TextAnchor.MiddleLeft, cmpLocked ? CGrey : CAct)) ToggleCompare(run, comparing);
                GUI.enabled = was;
                ax += cwid + 26f;
            }
            float ww = WidthOf("WATCH", St(14, TextAnchor.MiddleLeft, CWhite)) + 4f;
            // not built yet (a board run's replay, T-2524): grey, no hover, no click - a feature
            // that is not there must not look available (decisions.md, PR 144)
            T(ax, ay, ww, 24f, "WATCH", 14, TextAnchor.MiddleLeft, CGrey);
            ax += ww + 26f;
            // the speedrun.com row's ranked run back, or this tool run's own speedrun.com page
            if (ranked != null) SrcAction(ref ax, ay, 14, ShowRankedLabel, ranked, false);
            else if (run.SrcUrl.Length > 0) SrcAction(ref ax, ay, 14, SrcLinkLabel, run, true);
            else if (v.IsOwn) SendAction(ref ax, ay, run, cat, sent);

            // the status row: a note, or the own runs' read state
            // "Compare and Watch: after this run." stands once, beside Compare to (check 23b), not here again
            string note = _pickMsg;
            if (note.Length == 0 && comparing && !cmpLocked)   // locked: this run is already racing it
            {
                if (_raceFor != run.AttemptId) { _raceFor = run.AttemptId; _raceNote = "THE NEXT RUN RACES " + (run.Name ?? "").ToUpperInvariant() + "."; }
                note = _raceNote;
            }
            if (note.Length == 0 && state == RejectedWord) note = _sendOffNote ? OffNote(sent.Reason) : sent.Reason;   // the moderator's reason (T-1010)
            if (note.Length == 0) note = OwnLoading ? "Reading the saved runs..." : OwnFailed(_board.CategoryId) ? NotAllRead : OlderOnlyFor(_board.CategoryId) ? OlderNote : "";
            if (note.Length > 0) DimText(0, ay + 30f, rw, note);
            WinPx.EndGroup();
        }

        // A speedrun.com row picked (T-0639, mock rev 3): the final time only - no splits, COMPARE or WATCH.
        // The heading is the rank, the name and the date (the board's SRC tag already says where it is from);
        // OPEN ON SPEEDRUN.COM, and SHOW TOOL RUN when the runner has a (slower) tool run, at COMPARE's place.
        private void DrawMenuSrcPicked(float rw, int rows, CategoryRun run)
        {
            SrcPane p = SrcPaneOf(run);
            if (p.K != WinPx.K || p.HeadW != rw)
            {
                p.K = WinPx.K; p.HeadW = rw;
                p.BandAside.text = p.Aside.ToUpperInvariant();
                p.H1W = MenuRows.Width(p.BandAside, MenuRows.BandSize, true);
                p.Band.text = TextCut.Ellipsis(p.Head1.Length > 0 ? p.Head1 + "  " + p.Name : p.Name, PickBandRoom(rw, p.BandAside, p.H1W, null), _bandWidth);
                p.TimeW = WidthOf(p.Time, St(26, TextAnchor.MiddleLeft, CWhite));
                p.ToolLabelW = WidthOf(BestWithToolLabel, St(13, TextAnchor.MiddleLeft, CGrey));
            }
            DrawPickBand(rw, p.Band, p.BandAside, p.H1W);

            float y = 62f + 6f;
            T(0, y, p.TimeW + 4f, 36f, p.Time, 26, TextAnchor.MiddleLeft, CWhite);
            T(p.TimeW + 14f, y + 3f, Mathf.Max(0f, rw - p.TimeW - 14f), 36f, FinalTimeOnly, 11, TextAnchor.MiddleLeft, CGrey);
            if (p.ToolTime.Length > 0)
            {
                y += 48f;
                T(0, y, p.ToolLabelW + 4f, 24f, BestWithToolLabel, 13, TextAnchor.MiddleLeft, CGrey);
                T(p.ToolLabelW + 12f, y, Mathf.Max(0f, rw - p.ToolLabelW - 12f), 24f, p.ToolTime, 14, TextAnchor.MiddleLeft, CWhite);
            }
            // the actions where COMPARE / WATCH stand for a tool run: nothing moves when the pick changes
            float ay = 62f + rows * MRow + Ln + MRow + 14f;
            float ax = 0f;
            SrcAction(ref ax, ay, 14, OpenSrcLabel, run, true);
            if (run.Tool != null) SrcAction(ref ax, ay, 14, ShowToolLabel, run, false);
            if (_pickMsg.Length > 0) DimText(0, ay + 30f, rw, _pickMsg);
        }

        // The picked run's heading band: #rank NAME at the left, the date (and the rank when set) grey at the right.
        private static readonly Func<string, float> _bandWidth = BandWidth;
        private static float BandWidth(string s) { return MenuRows.Width(ScratchText(s), MenuRows.BandSize, true); }

        /// What DrawPickBand leaves its heading beside the date and a sent run's state.
        private static float PickBandRoom(float rw, GUIContent aside, float asideW, GUIContent state)
        {
            float room = rw - MenuRows.BandPad * 2f - (aside.text.Length > 0 ? asideW + 14f : 0f);
            if (state != null) room -= MenuRows.Width(state, MenuRows.BandSize, true) + 2f + 14f;
            return Mathf.Max(0f, room);
        }

        private static void DrawPickBand(float rw, GUIContent head, GUIContent aside, float asideW)
        {
            DrawPickBand(rw, head, aside, asideW, null, MenuRows.Grey);
        }

        // `state`: a sent run's state on speedrun.com in its colour, before the date (T-1010, mock WAITING / REJECTED).
        private static void DrawPickBand(float rw, GUIContent head, GUIContent aside, float asideW, GUIContent state, Color stateColour)
        {
            Rect band = new Rect(0f, HeadBandY, rw, MenuRows.BandH);
            MenuRows.Fill(band, MenuRows.BandFill);
            float aw = aside.text.Length > 0 ? asideW + 14f : 0f;
            float right = band.xMax - MenuRows.BandPad;
            if (state != null)
            {
                // the mock's order: the name, the date, then the state at the end
                float sw = MenuRows.Width(state, MenuRows.BandSize, true) + 2f;
                MenuRows.Text(new Rect(right - sw, band.y, sw, band.height), state, MenuRows.BandSize, TextAnchor.MiddleRight, stateColour, true);
                right -= sw + 14f;
                aw += sw + 14f;
            }
            MenuRows.Text(new Rect(band.x + MenuRows.BandPad, band.y, Mathf.Max(0f, band.width - MenuRows.BandPad * 2f - aw), band.height), head,
                          MenuRows.BandSize, TextAnchor.MiddleLeft, MenuRows.White, true);
            if (aside.text.Length > 0)
                MenuRows.Text(new Rect(right - asideW - 2f, band.y, asideW + 2f, band.height), aside,
                              MenuRows.BandSize, TextAnchor.MiddleRight, MenuRows.Grey, true);
        }

        // --- the speedrun.com send of an own run (T-1010; mock T-1010.html rev 2, LATER, RUNS TAB) ---

        private SrcSendModule _src;
        private static readonly GUIContent AwaitingWord = new GUIContent("AWAITING VERIFICATION"), RejectedWord = new GUIContent("REJECTED");
        private const string SendSrcLabel = "SEND TO SPEEDRUN.COM", SendAgainLabel = "SEND AGAIN", EditSrcLabel = "EDIT";
        private SrcSendModule.RunToSend _sendRun;
        private bool _sendOffNote;
        private const string SendOffTail = " - SEND AGAIN: Settings > General, speedrun.com.";
        private string _offNoteFor, _offNote = "";

        // the reason and where the send is switched on, built when the reason changes (no string per draw)
        private string OffNote(string reason)
        {
            if (!ReferenceEquals(reason, _offNoteFor)) { _offNoteFor = reason; _offNote = (reason ?? "") + SendOffTail; }
            return _offNote;
        }

        // A run not sent yet: SEND TO SPEEDRUN.COM; waiting: its page and EDIT; rejected: SEND AGAIN (both the sent box, T-1033).
        private void SendAction(ref float ax, float ay, CategoryRun run, RunCategory cat, SentRun sent)
        {
            _sendOffNote = false;
            if (_src == null || cat == null) return;
            bool valid = run.Verdict.Length == 0 || run.Verdict == "green" || run.Verdict == "approved";
            if (sent != null && sent.Status != SrcSend.Rejected)
            {
                string url = SrcSend.RunPage(sent.SrcRunId, sent.Weblink);
                if (LinkOut(ref ax, ay, OpenSrcLabel))
                {
                    Ctx.Log.LogInfo("Runs tab: the sent run opened on speedrun.com - " + url + ".");
                    try { Application.OpenURL(url); }
                    catch (Exception ex) { Ctx.Log.LogWarning("Runs tab: the sent run not opened - " + ex.Message); }
                }
                if (_src.CanEdit(cat.Source, valid, sent)) BoxAction(ref ax, ay, EditSrcLabel, run, cat);
                return;
            }
            if (!_src.Offers(cat.Source, valid))
            {
                // a rejected run with the send off: say why SEND AGAIN is missing (ux T-1010 #3)
                if (sent != null && _pickMsg.Length == 0) _sendOffNote = true;
                return;
            }
            BoxAction(ref ax, ay, sent != null ? SendAgainLabel : SendSrcLabel, run, cat);
        }

        // An action that opens the speedrun.com box on this run.
        private void BoxAction(ref float ax, float ay, string label, CategoryRun run, RunCategory cat)
        {
            float lw = WidthOf(label, St(14, TextAnchor.MiddleLeft, CWhite)) + 4f;
            if (Link(ax, ay, lw, 24f, label, 14, TextAnchor.MiddleLeft, CAct))
            {
                _openedId = run.AttemptId;
                if (_sendRun == null || _sendRun.AttemptId != run.AttemptId)
                    _sendRun = new SrcSendModule.RunToSend
                    {
                        AttemptId = run.AttemptId,
                        Source = cat.Source ?? "",
                        CategoryId = cat.Id ?? "",
                        Category = cat.Name ?? "",
                        Difficulty = RunReportFiles.DifficultyWord(cat.Difficulty, (cat.Difficulty == "any" || cat.Difficulty == RunCategory.NormalOrHard) && _runMode != null ? _runMode.ReportOf(run.AttemptId, run.SetMs) : null),
                        TimerMs = run.TimerMs,
                        Time = RunsBoard.Time(run.TimerMs),
                        Day = run.SetDay,
                    };
                _src.Open(_sendRun, false);
            }
            ax += lw + 26f;
        }

        // An action with the up-right arrow (it opens a page in the browser); true on a click.
        private bool LinkOut(ref float ax, float ay, string label)
        {
            GUIStyle st = St(14, TextAnchor.MiddleLeft, CWhite);
            float lw = WidthOf(label, st) + 4f;
            Rect r = new Rect(ax, ay, lw + 14f, 24f);
            bool hot = Hover(r);
            T(ax, ay, lw, 24f, label, 14, TextAnchor.MiddleLeft, hot ? CHover : CAct);
            if (Repaint) ArrowUpRight(ax + lw + 2f, ay + 7f, hot ? Col(CHover) : Col(CAct));
            ax += lw + 14f + 26f;
            return Click(r);
        }

        private static float SumTo(float[] a, int upTo)
        {
            float s = 0f;
            for (int i = 0; i < upTo && i < a.Length; i++) s += a[i];
            return s;
        }

        // the board's # and the splits' SPLIT start this far in from their band's left, as in the
        // mock (T-0594 .head / .shead: 14 px); the band's own text sits at MenuRows.BandPad
        private const float TableInset = 14f;

        private void DrawMenuSplit(float w, float y, int i, MenuPick v, float firstW, bool topLine)
        {
            float ln = Ln;
            if (topLine && Repaint) Fill(new Rect(0f, y, w, ln), Rule);
            bool tot = i == v.Rows - 1;
            T(TableInset, y, firstW - TableInset - TableColumns.Gap, MRow, v.Names[i], 14, TextAnchor.MiddleLeft, CWhite);
            float cx = firstW;
            for (int c = 0; c < v.Fixed.Length; c++)
            {
                T(cx, y, v.Fixed[c], MRow, v.Cell[i][c], 14, TextAnchor.MiddleLeft, v.Col[i][c]);
                cx += v.Fixed[c];
            }
        }

        // ------------------------------------------------------------------
        // (the runner name and the two send switches moved to Settings > General, T-0748)
        // ------------------------------------------------------------------
    }
}
