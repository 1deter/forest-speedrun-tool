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
    // menu*). Units are the game's menu units (800 high). The old window's
    // layout (RunsTabModule.Layout: DrawTabLegacy) is kept for the Panels
    // and Search modes' windows.
    //
    // Run setup in two rows (the categories on START RUN's centre line,
    // DIFFICULTY / PLANE SPAWN / COMPARE TO under them); then the board on
    // the left and the picked run on the right. Row lines: solid #1f1f1f,
    // one pixel; every row draws only its top line, headings none, each
    // list's frame one bottom line, TOTAL only its bottom line; lists move
    // a whole row (Data/RowScroll), so no line ever doubles. YOU is one row
    // of the board list (sticky to the bottom edge while below the view, in
    // place at its rank, sticky to the top once passed). Every column is
    // left-aligned; every delta reads from the runner's side (+ red = you
    // lose time).
    // ------------------------------------------------------------------
    public sealed partial class RunsTabModule
    {
        private static readonly Color Rule = new Color(0.122f, 0.122f, 0.122f, 1f);
        private static readonly Color YouBg = new Color(0.09f, 0.078f, 0f, 1f);
        private static readonly Color SelBg = new Color(0.09f, 0.09f, 0.09f, 1f);
        private const float MRow = 30f, MGut = 8f;

        private int _boardFirst, _splitFirst;
        private string _splitFor = "";
        private Reference _splitKind;

        public override void DrawTab(Rect area)
        {
            if (_window != null && _window.FullscreenMenu) DrawMenuTab(area);
            else DrawTabLegacy(area);
        }

        private static float Ln { get { return 1f / WinPx.K; } }

        // ------------------------------------------------------------------
        // the tab
        // ------------------------------------------------------------------

        private void DrawMenuTab(Rect area)
        {
            float w = area.width, h = area.height;
            St(14, TextAnchor.MiddleLeft, CWhite);   // (re)builds the styles
            _ddDiff.Configure(true); _ddSpawn.Configure(true); _ddCmp.Configure(true);
            if (_runMode == null) return;
            bool narrow = MenuFrame.Narrow(w);

            float y = DrawMenuStrip(w);

            ProblemModule();
            bool offer = _problems != null && _problems.OfferOpen;
            float extraH = offer ? 74f : 0f;
            RunCategory cat = _runMode.PickedCategory;
            float colTop = y + 12f, colH = h - extraH - 4f - colTop;
            if (cat != null && Boards != null && colH > 200f)
            {
                string diff = _runMode.StripNewGame ? RunsBoard.BoardDifficulty(cat, _runMode.Difficulty) : "";
                BoardState b = Boards.Get(cat.Id, diff, _view);
                // the status under the list is one line; the Upload hint may wrap onto a second (4:3), so it keeps room above BACK
                int rows = Math.Max(4, (int)Math.Floor((colH - 32f - 30f - 30f - 1f - 34f - 26f - (b.NeedsUploads ? 16f : 0f)) / MRow));
                _board = b;
                if (!string.Equals(b.Key, _lastBoardKey)) { _lastBoardKey = b.Key; _boardFirst = 0; }
                YouOf(b);
                _pickedRun = PickedRunOf(b);
                float lw = narrow ? Mathf.Round(w * 0.47f) : Mathf.Round((w - 40f) / 2f);
                float rw = w - lw - 40f;
                DrawMenuBoard(lw, colTop, rows, narrow, b, cat, diff);
                DrawMenuPicked(lw + 40f, rw, colTop, rows, narrow, b, cat);
                // the divider meets the setup's line above it as a T (it starts at colTop when run lines sit between)
                if (Repaint)
                {
                    float dTop = MenuFrame.DividerTop(_mLineY, y, colTop);
                    Fill(new Rect(lw + 20f, dTop, Ln, colTop + colH - dTop), Faint);
                }
            }

            // The held-reports offer is a consent: it stays, above the tab's bottom edge, only while it is open.
            if (offer) _problems.DrawOffer(h - extraH, w);

            DrawMenus(0f, h);
        }

        // ------------------------------------------------------------------
        // the run setup: two rows
        // ------------------------------------------------------------------

        private float _mlabK = -1f, _mlabDiffW, _mlabSpawnW, _mlabCmpW;
        private float _mLineY;   // the setup's bottom line (the divider's T)
        private string _mNoteFor; private float _mNoteK = -1f, _mNoteW;

        private float DrawMenuStrip(float w)
        {
            RunModeModule rm = _runMode;
            bool editable = rm.StripEditable;
            RunCategory cat = rm.PickedCategory;
            bool newGame = rm.StripNewGame;
            bool guiWas = GUI.enabled;

            // --- row 1: the categories, on START RUN's centre line (y 20), even gaps ---
            List<RunCategory> cats = rm.Categories;
            SyncCategoryText(cats);
            if (cats.Count == 0) T(0, 8f, w, 24f, "No run categories yet.", 14, TextAnchor.MiddleLeft, CDim);
            string startLabel = StartLabel(rm);
            float bw = StartWidth(startLabel);
            CategoryRowLayout row = CategoryRowOf(cats, w - bw - CategoryRowLayout.StartGap);
            for (int i = 0; i < cats.Count; i++)
            {
                bool sel = cats[i] == cat;
                float x = row.X[i], tw = row.W[i], top = row.LineTop(row.Line[i]);
                Rect r = new Rect(x, top + CategoryRowLayout.TextTop, tw, CategoryRowLayout.TextH);
                bool hot = Hover(r) && editable;
                GUI.enabled = guiWas && editable;
                WinPx.Label(r, row.Cut[i] ? _catCut[i] : _catText[i], St(row.Size, TextAnchor.MiddleLeft, sel ? CWhite : hot ? CHover : CGrey));
                if (sel && Repaint) Fill(new Rect(x, top + 34f, tw, 2f), UiKit.Accent);
                if (Click(r) && !sel) rm.PickCategory(cats[i]);
                GUI.enabled = guiWas;
            }
            DrawStartMenu(w, rm, startLabel, bw);

            // --- row 2: difficulty, plane spawn, compare to ---
            if (newGame)
            {
                if (!ReferenceEquals(_diffFor, cat)) BuildDifficulty(cat);
                if (_spawnItems == null || _spawnSuggested != rm.SuggestedSpawn) BuildSpawns(rm.SuggestedSpawn);
            }
            BuildCompareItems();
            if (_mlabK != WinPx.K)
            {
                _mlabK = WinPx.K;
                GUIStyle ls = St(13, TextAnchor.MiddleLeft, CGrey);
                _mlabDiffW = WinPx.CalcSize(ls, LabDiff).x;
                _mlabSpawnW = WinPx.CalcSize(ls, LabSpawn).x;
                _mlabCmpW = WinPx.CalcSize(ls, LabCmp).x;
            }
            bool cmpLocked = _timer != null && _timer.ComparisonLocked;
            float fx = 0f, fy = CategoryRowLayout.DropdownTop(row.Lines, _window.MenuTabSize, row.Size), cmpX = 0f;   // the gap below the last line = the gap above the first
            bool wasEnabled = GUI.enabled;
            if (newGame && _diffChoices != null && _diffChoices.Length > 1)
            {
                _ddDiff.SetItems(_diffItems);
                float at = MField(ref fx, ref fy, w, _mlabDiffW + 10f + _ddDiff.Width, LabDiff, _mlabDiffW);
                GUI.enabled = wasEnabled && editable;
                _ddDiff.Draw(at + _mlabDiffW + 10f, fy, Array.IndexOf(_diffChoices, rm.Difficulty), "");
                GUI.enabled = wasEnabled;
            }
            if (newGame)
            {
                _ddSpawn.SetItems(_spawnItems);
                float at = MField(ref fx, ref fy, w, _mlabSpawnW + 10f + _ddSpawn.Width, LabSpawn, _mlabSpawnW);
                GUI.enabled = wasEnabled && editable;
                _ddSpawn.Draw(at + _mlabSpawnW + 10f, fy, IndexOfMarker(rm.Spawn), "");
                GUI.enabled = wasEnabled;
            }
            if (_timer != null)
            {
                _ddCmp.SetItems(_cmpItems);
                cmpX = MField(ref fx, ref fy, w, _mlabCmpW + 10f + _ddCmp.Width, LabCmp, _mlabCmpW);
                GUI.enabled = wasEnabled && !cmpLocked;
                _ddCmp.Draw(cmpX + _mlabCmpW + 10f, fy, CompareIndex(), "");
                GUI.enabled = wasEnabled;
            }

            // The start note / the Compare to note: in the row's free space at the right.
            string startNote = StartNote(rm);
            string note = startNote.Length > 0 ? startNote
                        : _timer == null ? ""
                        : cmpLocked ? "Compare and Watch: after this run."
                        : Time.unscaledTime < _cmpMsgUntil ? _cmpMsg
                        : _timer.BoardComparisonNote ?? "";
            float bottom = fy + DropdownMath.BoxH + 14f;
            if (note.Length > 0)
            {
                if (_mNoteFor != note || _mNoteK != WinPx.K)
                {
                    _mNoteFor = note; _mNoteK = WinPx.K;
                    _mNoteW = WidthOf(note, St(12, TextAnchor.MiddleRight, CDim));
                }
                if (TextCut.FitsBeside(_mNoteW, w - fx, 12f)) T(fx, fy, w - fx, 32f, note, 12, TextAnchor.MiddleRight, CDim);
                else bottom += DimText(0, fy + DropdownMath.BoxH + 6f, w, note) + 6f;   // the reason never drops out (T-0626); wraps, takes the height it needs
            }
            _mLineY = bottom;
            if (Repaint) Fill(new Rect(0, bottom, w, Ln), Faint);

            // --- run mode, the categories' status, the last report's NOT OK ---
            // Only when there is something to say: run mode on, a failed category check, Check now, a NOT OK finding.
            RefreshBad(rm);
            if (!rm.RunModeOn && !rm.CategoryProblem && !rm.CheckNowOffered && _bad.Length == 0) return bottom;
            return DrawRunLines(bottom + 6f, w, rm);
        }

        // A field's label and place; wraps to a new row when it would overflow (the boxes are 32 high, 12 apart).
        private float MField(ref float x, ref float y, float w, float fw, GUIContent label, float labelW)
        {
            if (x > 0f && x + fw > w) { x = 0f; y += DropdownMath.BoxH + 12f; }
            WinPx.Label(new Rect(x, y, labelW, DropdownMath.BoxH), label, St(13, TextAnchor.MiddleLeft, CGrey));
            float at = x;
            x += fw + 30f;
            return at;
        }

        private string StartLabel(RunModeModule rm)
        {
            bool byHandOn = !rm.StripNewGame && rm.RunModeOn;
            return rm.StartBusy ? "STARTING..." : byHandOn ? "RUN MODE ON" : rm.AttemptOpen ? "RESTART RUN" : "START RUN";
        }

        private string _startW_for; private float _startW_k = -1f, _startW;
        private float StartWidth(string label)
        {
            if (_startW_for != label || _startW_k != WinPx.K)
            {
                _startW_for = label; _startW_k = WinPx.K;
                _startW = WidthOf(label, St(17, TextAnchor.MiddleCenter, CAccent)) + 60f;
            }
            return _startW;
        }

        // The categories' layout (CategoryRowLayout: shrink 18 -> 16 -> 14, else wrap), cached until the names, the
        // scale or the room beside START RUN change; a name wider than the room is cut once, here.
        private CategoryRowLayout _catRow;
        private float _catRowAvail = -1f, _catRowK = -1f;
        private GUIContent[] _catCut = new GUIContent[0];

        private CategoryRowLayout CategoryRowOf(List<RunCategory> cats, float avail)
        {
            if (_catRow != null && _catRowAvail == avail && _catRowK == WinPx.K) return _catRow;
            _catRowAvail = avail; _catRowK = WinPx.K;
            _catRow = CategoryRowLayout.Compute(_catWs, cats.Count, avail);
            _catCut = new GUIContent[cats.Count];
            GUIStyle s = St(_catRow.Size, TextAnchor.MiddleLeft, CWhite);
            for (int i = 0; i < cats.Count; i++)
                if (_catRow.Cut[i])
                    _catCut[i] = new GUIContent(TextCut.Ellipsis(_catText[i].text, avail - 2f, delegate(string t) { return WidthOf(t, s); }));
            return _catRow;
        }

        private void DrawStartMenu(float w, RunModeModule rm, string label, float bw)
        {
            bool busy = rm.StartBusy;
            string why = rm.StartBlockedReason;
            bool byHandOn = !rm.StripNewGame && rm.RunModeOn;
            bool enabled = !busy && why.Length == 0 && !byHandOn;
            Rect r = new Rect(w - bw, 0f, bw, 40f);
            bool hot = enabled && Hover(r);
            if (Repaint)
            {
                Color c = enabled ? (hot ? UiKit.AccentHover : UiKit.Accent) : Col(CGrey);
                float l = Ln;
                Fill(new Rect(r.x, r.y, r.width, l), c);
                Fill(new Rect(r.x, r.yMax - l, r.width, l), c);
                Fill(new Rect(r.x, r.y, l, r.height), c);
                Fill(new Rect(r.xMax - l, r.y, l, r.height), c);
                if (hot) Fill(r, new Color(0.89f, 0.76f, 0f, 0.12f));
            }
            T(r.x, r.y, r.width, r.height, label, 17, TextAnchor.MiddleCenter, enabled ? (hot ? CHover : CAccent) : CGrey);
            if (Click(r) && enabled) rm.StartRun();
        }

        // ------------------------------------------------------------------
        // the board
        // ------------------------------------------------------------------

        private BoardState _mRowsFor;
        private int _mRowsVersion = -1, _mRowsDec = -1;
        private bool _mRowsNarrow;
        private string[] _mRank = new string[0], _mName = new string[0], _mTime = new string[0], _mDelta = new string[0];
        private int[] _mDeltaCol = new int[0];
        private CategoryRun[] _mRun = new CategoryRun[0];
        private int _mCount, _mYou = -1;
        private string _mLink = "";
        private float _mLinkW = -1f, _mBoardW = -1f, _mHeadK = -1f;
        private readonly float[] _mFilterW = new float[3];

        private void SyncMenuRows(BoardState b, bool narrow)
        {
            int dec = Decimals;
            if (ReferenceEquals(_mRowsFor, b) && _mRowsVersion == b.Version && _mRowsDec == dec && _mRowsNarrow == narrow) return;
            _mRowsFor = b; _mRowsVersion = b.Version; _mRowsDec = dec; _mRowsNarrow = narrow;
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
            double you = YourSeconds(b);
            for (int i = 0; i < m; i++)
            {
                CategoryRun r = extra && i == n ? youRun : d.Runs[i];
                bool isYou = i == _mYou;
                _mRun[i] = r;
                _mRank[i] = b.View == CategoryBoard.Mine ? "" : r.Rank > 0 ? r.Rank.ToString() : "";
                _mName[i] = b.View == CategoryBoard.Mine ? "YOU · " + (r.SetDay.Length >= 10 ? r.SetDay.Substring(5) : r.SetDay)
                          : isYou ? "YOU" : (r.Name ?? "").ToUpperInvariant();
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
            _nameStyle = St(14, TextAnchor.MiddleLeft, CWhite);
            if (_nameMeasure == null) _nameMeasure = NameWidth;
            float room = nameW - 14f;
            for (int i = 0; i < _mCount; i++)
            {
                _mShown[i] = TextCut.Ellipsis(_mName[i], room, _nameMeasure);
            }
        }

        private void DrawMenuBoard(float lw, float top, int rows, bool narrow, BoardState b, RunCategory cat, string diff)
        {
            SyncMenuRows(b, narrow);
            WinPx.BeginGroup(new Rect(0f, top, lw, 100000f));
            if (_mHeadK != WinPx.K)
            {
                _mHeadK = WinPx.K;
                _mBoardW = WidthOf("BOARD", St(20, TextAnchor.MiddleLeft, CAccent));
                for (int i = 0; i < 3; i++) _mFilterW[i] = WidthOf(FilterNames[i], St(20, TextAnchor.MiddleLeft, CWhite)) + 2f;
                _mLinkW = -1f;
            }
            float ln = Ln;

            // BOARD, then the filters at BOARD's size
            T(0, 0, _mBoardW + 4f, 32f, "BOARD", 20, TextAnchor.MiddleLeft, CAccent);
            float fx = _mBoardW + 30f;
            for (int i = 0; i < 3; i++)
            {
                bool sel = _view == FilterViews[i];
                Rect r = new Rect(fx, 0f, _mFilterW[i], 32f);
                T(fx, 0f, _mFilterW[i], 32f, FilterNames[i], 20, TextAnchor.MiddleLeft, sel ? CWhite : Hover(r) ? CHover : CGrey);
                if (sel && Repaint) Fill(new Rect(fx, 28f, _mFilterW[i], 2f), UiKit.Accent);
                if (Click(r) && !sel) SetView(FilterViews[i], cat);
                fx += _mFilterW[i] + 22f;
            }

            // an empty board (loaded, no runs): no column headings and no bottom line, only NO RUNS YET.
            // level with the picked run's sentence at the right
            bool empty = b.Data != null && b.Data.Runs.Count == 0;

            // the heading row: no line of its own (the first row's top line is the line under it)
            float[] fixedW = MenuColumns.Board(narrow);
            float innerRight = lw - 14f - MGut;
            float nameW = innerRight - 14f - fixedW[0] - fixedW[1] - fixedW[2];
            CutNames(nameW);
            float xRank = 14f, xName = xRank + fixedW[0], xTime = xName + nameW, xDelta = xTime + fixedW[1];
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
                if (Time.unscaledTime < _linkMsgUntil)
                    T(Mathf.Max(0f, lw - 260f), ay, 260f, 24f, "Opening it in your browser...", 12, TextAnchor.MiddleRight, CGrey);
                else
                {
                    T(lx, ay, _mLinkW, 24f, _mLink, 14, TextAnchor.MiddleRight, lhot ? CHover : CWhite);
                    if (Repaint) ArrowUpRight(lx + _mLinkW + 5f, ay + 7f, lhot ? Col(CHover) : Col(CWhite));
                    if (Click(lr)) OpenBoardPage(b, cat, diff);
                }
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
            T(xTime, y, wTime, MRow, _mTime[idx], 14, TextAnchor.MiddleLeft, hot ? CHover : CWhite);
            T(xDelta, y, wDelta, MRow, _mDelta[idx], 14, TextAnchor.MiddleLeft, _mDeltaCol[idx]);
            if (Click(row) && !sel) PickRun(r, b);
        }

        // ------------------------------------------------------------------
        // the picked run
        // ------------------------------------------------------------------

        private sealed class MenuPick
        {
            public BoardState Board; public int Version, Dec; public string RunId;
            public Reference Kind; public BoardComparison Cmp; public OwnRunData Own; public bool Narrow, IsOwn;
            public string Head1 = "", Name = "", Aside = "";
            public string[] Heads, Names;
            public string[][] Cell;
            public int[][] Col;
            public float[] Fixed;
            public int Rows;           // every row, TOTAL last
            public float HeadK = -1f, H1W, NameW;
        }

        private MenuPick _mp;

        private MenuPick BuildMenuPick(BoardState b, CategoryRun run, OwnRunData own, bool narrow)
        {
            int dec = Decimals;
            Reference kind = _timer != null ? _timer.ReferenceKind : Reference.Best;
            BoardComparison bc = _timer != null ? _timer.BoardComparisonNow : null;
            MenuPick v = _mp;
            if (v != null && ReferenceEquals(v.Board, b) && v.Version == b.Version && v.Dec == dec && v.RunId == run.AttemptId
                && v.Kind == kind && ReferenceEquals(v.Cmp, bc) && ReferenceEquals(v.Own, own) && v.Narrow == narrow) return v;

            v = new MenuPick { Board = b, Version = b.Version, Dec = dec, RunId = run.AttemptId, Kind = kind, Cmp = bc, Own = own, Narrow = narrow };
            _mp = v;
            bool isOwn = IsOwn(b, run);
            v.IsOwn = isOwn;
            int rows = own != null ? Math.Max(1, own.Rows) : 1;
            // No runs of your own in the category: the board run's own splits, the pick column "-" (T-0625)
            if (rows <= 1 && run.SplitsMs != null && run.SplitsMs.Length > 0) rows = run.SplitsMs.Length + 1;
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
                return v;
            }

            // your own run against the pick: SPLIT | TIME | SEGMENT | [BEST SEGMENT] | VS ...
            double[] bs = own != null ? RunsBoard.Segments(ToCum(own.BestSegmentSplits, rows)) : RunsBoard.Segments(ToCum(null, rows));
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
            v.Head1 = best ? "YOUR BEST" : "YOUR RUN";
            v.Aside = day + (best ? " · " + RunsBoard.RankWhenSet(run.Rank, run.RankWhenSet).ToUpperInvariant() : "");
            return v;
        }

        private void DrawMenuPicked(float x0, float rw, float top, int rows, bool narrow, BoardState b, RunCategory cat)
        {
            WinPx.BeginGroup(new Rect(x0, top, rw, 100000f));
            CategoryRun run = _pickedRun;
            if (run == null)
            {
                T(0, 0, rw, 32f, "PICKED RUN", 20, TextAnchor.MiddleLeft, CAccent);
                DimText(0, 40f, rw, b.Data == null ? "The runs appear here once the board loads." : "NO RUN TO SHOW.");
                WinPx.EndGroup();
                return;
            }
            OwnRunData own = OwnRuns(cat.Id);
            MenuPick v = BuildMenuPick(b, run, own, narrow);
            if (v.HeadK != WinPx.K)
            {
                v.HeadK = WinPx.K;
                v.H1W = WidthOf(v.Head1, St(20, TextAnchor.MiddleLeft, CAccent));
                v.NameW = v.Name.Length > 0 ? WidthOf(v.Name, St(20, TextAnchor.MiddleLeft, CWhite)) : 0f;
            }
            float ln = Ln;

            // one line: #rank NAME date (YOUR BEST date for your own)
            T(0, 0, v.H1W + 4f, 32f, v.Head1, 20, TextAnchor.MiddleLeft, CAccent);
            float hx = v.H1W + 14f;
            if (v.Name.Length > 0) { T(hx, 0, Mathf.Min(v.NameW + 4f, Mathf.Max(0f, rw - hx)), 32f, v.Name, 20, TextAnchor.MiddleLeft, CWhite); hx += v.NameW + 14f; }
            T(hx, 1f, Mathf.Max(0f, rw - hx), 32f, v.Aside, 13, TextAnchor.MiddleLeft, CGrey);

            // columns: the first takes what the others leave; the gutter's room is kept on the right
            float tw = rw - MGut;
            float sum = 0f;
            for (int c = 0; c < v.Fixed.Length; c++) sum += v.Fixed[c];
            float firstW = Mathf.Max(70f, tw - sum);
            for (int c = 0; c < v.Heads.Length; c++)
            {
                float cx = c == 0 ? 0f : firstW + SumTo(v.Fixed, c - 1);
                float cwid = c == 0 ? firstW : v.Fixed[c - 1];
                T(cx, 32f, cwid - 4f, 30f, v.Heads[c], 11, TextAnchor.MiddleLeft, CGrey);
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
                string cl = comparing ? "COMPARING ✓" : "COMPARE";
                float cwid = WidthOf(cl, St(14, TextAnchor.MiddleLeft, CWhite)) + 4f;
                bool was = GUI.enabled;
                GUI.enabled = was && !cmpLocked;
                if (Link(ax, ay, cwid, 24f, cl, 14, TextAnchor.MiddleLeft, cmpLocked ? CGrey : CWhite)) ToggleCompare(run, comparing);
                GUI.enabled = was;
                ax += cwid + 26f;
            }
            float ww = WidthOf("WATCH", St(14, TextAnchor.MiddleLeft, CWhite)) + 4f;
            if (Link(ax, ay, ww, 24f, "WATCH", 14, TextAnchor.MiddleLeft, CWhite))
            {
                _pickMsg = "Watch is not in this version yet.";
                Ctx.Log.LogInfo("Runs tab: Watch clicked - not available yet.");
            }

            // the status row: a note, or the own runs' read state
            string note = cmpLocked && !v.IsOwn ? "Compare and Watch: after this run." : _pickMsg;
            if (note.Length == 0 && comparing)
            {
                if (_raceFor != run.AttemptId) { _raceFor = run.AttemptId; _raceNote = "YOUR NEXT RUN RACES " + (run.Name ?? "").ToUpperInvariant() + "."; }
                note = _raceNote;
            }
            if (note.Length == 0) note = OwnLoading ? "Reading your runs..." : OwnFailed(_board.CategoryId) ? "Your own runs could not be read (see the log)." : "";
            if (note.Length > 0) DimText(0, ay + 30f, rw, note);
            WinPx.EndGroup();
        }

        private static float SumTo(float[] a, int upTo)
        {
            float s = 0f;
            for (int i = 0; i < upTo && i < a.Length; i++) s += a[i];
            return s;
        }

        private void DrawMenuSplit(float w, float y, int i, MenuPick v, float firstW, bool topLine)
        {
            float ln = Ln;
            if (topLine && Repaint) Fill(new Rect(0f, y, w, ln), Rule);
            bool tot = i == v.Rows - 1;
            T(0f, y, firstW - 4f, MRow, v.Names[i], 14, TextAnchor.MiddleLeft, CWhite);
            float cx = firstW;
            for (int c = 0; c < v.Fixed.Length; c++)
            {
                T(cx, y, v.Fixed[c] - 4f, MRow, v.Cell[i][c], 14, TextAnchor.MiddleLeft, v.Col[i][c]);
                cx += v.Fixed[c];
            }
        }

        // ------------------------------------------------------------------
        // (the runner name moved to Settings; the "Website: on" line is gone)
        // ------------------------------------------------------------------


        // The two switches on BACK's line, at the right (MainWindowModule calls this under the tab).
        public override void DrawMenuFooter(Rect area)
        {
            St(14, TextAnchor.MiddleLeft, CWhite);
            bool up = UploadsOn;
            ProblemModule();
            bool pr = ProblemsOn;
            GUIStyle ls = St(14, TextAnchor.MiddleLeft, CWhite);
            float x2 = area.xMax - (WidthOf("SEND PROBLEM REPORTS", ls) + 12f + WidthOf(pr ? "ON" : "OFF", ls));
            float x1 = x2 - 48f - (WidthOf("UPLOAD TO THE WEBSITE", ls) + 12f + WidthOf(up ? "ON" : "OFF", ls));
            float y = area.y;
            if (SwitchRow(ref y, x1, area.width, "UPLOAD TO THE WEBSITE", up, TipUploadC, ref _swUpW)) SetUploads(!up);
            y = area.y;
            if (_problems != null && SwitchRow(ref y, x2, area.width, "SEND PROBLEM REPORTS", pr, TipProblemsC, ref _swPrW)) SetProblems(!pr);
        }
    }
}
