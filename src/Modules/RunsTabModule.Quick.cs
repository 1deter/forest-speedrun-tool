using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The quick run start (T-0594; the okayed mock rev 8,
    // docs/mocks/T-0594.html; decisions.md *The quick run start*, *One
    // spacing rule for table columns*, *The category list, additions*):
    // the Runs tab is a category list (each group heads its own table:
    // record, by, the PB with its rank, runs; T-0773: each group's heading
    // is a band, PLAY bare capitals with its ENTER cap, ESC + CLOSE / BACK
    // bottom left in the panels); a click opens the
    // category's page - name, RULES (a panel over the page), PLAY (HOST
    // for co-op; the reason in its place when the category cannot be run
    // yet), the setup dropdowns, then the board and the picked run
    // (RunsTabModule.Menu). The last picked category is remembered and the
    // tab opens on its page. Esc / B steps back one level (the rules
    // panel, then the page); the list takes Up / Down / Enter, a page
    // Enter (play) and Backspace.
    //
    // Table columns: each measured column is its longest text (heading
    // included) + TableColumns.Gap, the last one too; the name column takes
    // the rest. Everything is measured when the data changes, never per
    // frame. Pure parts: Data/CategoryList, Data/TableColumns.
    // ------------------------------------------------------------------
    public sealed partial class RunsTabModule
    {
        private readonly RunsPageNav _nav = new RunsPageNav();

        // Esc / B steps out of the rules panel, then the page (MainWindowModule asks the open tab).
        public override bool MenuLevelOpen { get { return _nav.LevelOpen; } }

        public override void MenuKeysOutsideWindow() { if (_runMode != null) MenuKeys(); }

        public override void LeaveMenuLevel()
        {
            bool rules = _nav.RulesOpen, warn = _nav.WarnOpen;
            if (_nav.BackOnce(RowOfPicked(), Time.frameCount) && Ctx != null)
                Ctx.Log.LogInfo("Runs tab: " + (warn ? "not-valid warning closed, no run" : rules ? "rules closed" : "back to the category list") + " (Esc).");
        }

        private void TabOpenedNav()
        {
            _nav.Opened(_runMode != null && _runMode.PickedCategory != null);
            _lPoll = 0f;
        }

        // A category clicked during a run: the row says why for a few seconds.
        private const string RunIsOn = "A run is on, end it first";
        private RunCategory _runOnCat;
        private float _runOnUntil;

        private void OpenCategory(RunCategory c)
        {
            if (c == null || _runMode == null) return;
            if (!ReferenceEquals(c, _runMode.PickedCategory) && !_runMode.PickCategory(c))
            {
                // Answered on the clicked row, not with a notice (T-0761).
                _runOnCat = c;
                _runOnUntil = Time.unscaledTime + 4f;
                Ctx.Log.LogInfo("Runs tab: " + c.Name + " not opened - a run is on.");
                return;
            }
            _nav.OpenPage();
            _pickedId = "";
            _pickMsg = "";
            Ctx.Log.LogInfo("Runs tab: category page opened - " + c.Name + ".");
        }

        private string _goAttempt;

        /// A notice's key (a rejected run, T-1034): `row` is the attempt; the tab opens on its category, on MINE, with it picked.
        public override void ShowTarget(int page, string row) { if (!string.IsNullOrEmpty(row)) _goAttempt = row; }

        private void GoToSentRun()
        {
            string id = _goAttempt;
            _goAttempt = null;
            SentRun sent = _src != null ? _src.SentOf(id) : null;
            if (sent == null || _runMode == null) return;
            RunCategory cat = CategoryOf(sent);
            if (cat == null || (!ReferenceEquals(cat, _runMode.PickedCategory) && !_runMode.PickCategory(cat)))
            {
                Ctx.Log.LogInfo("Runs tab: the sent run not opened - " + (cat == null ? "its category is not in the list" : "a run is on") + ".");
                return;
            }
            _nav.OpenPage();
            SetView(CategoryBoard.Mine, cat);
            _pickedId = id;
            _openedId = id;
            _soughtSent = sent;
            Ctx.Log.LogInfo("Runs tab: opened on the sent run (" + cat.Name + ").");
        }

        private RunCategory CategoryOf(SentRun sent)
        {
            if (_runMode == null || sent.CategoryId.Length == 0) return null;
            List<RunCategory> all = _runMode.Categories;
            for (int i = 0; i < all.Count; i++) if (all[i].Id == sent.CategoryId) return all[i];
            return null;
        }

        /// A notice's key can open this sent run here: its category is in the list, and MINE has runs (uploads on).
        public bool CanShowSent(SentRun sent) { return _upload != null && _upload.SendOn && CategoryOf(sent) != null; }

        private SentRun _soughtSent;

        // The run a notice opened is not in MINE (the site sends the newest 50): its state is said in words instead
        // of another run standing there without one.
        private void SaySoughtSent(BoardState b)
        {
            if (_soughtSent == null || b.Data == null || b.View != CategoryBoard.Mine) return;
            SentRun s = _soughtSent;
            _soughtSent = null;
            if (_pickedRun != null && _pickedRun.AttemptId == s.AttemptId) return;
            if (s.Status != SrcSend.Rejected) return;
            _pickMsg = SrcAlerts.Name(s) + " was rejected" + (s.Reason.Length > 0 ? ": " + s.Reason : ".");
            _src.Opened(s);
            Ctx.Log.LogInfo("Runs tab: the sent run is not among the runs shown.");
        }

        private void GoToList()
        {
            _nav.OnList = true;
            _nav.RulesOpen = false;
            _nav.Focus = RowOfPicked();
            Ctx.Log.LogInfo("Runs tab: back to the category list.");
        }

        private int RowOfPicked()
        {
            RunCategory p = _runMode != null ? _runMode.PickedCategory : null;
            for (int i = 0; i < _lrows.Length; i++) if (ReferenceEquals(_lrows[i].Cat, p)) return i;
            return -1;
        }

        // Play's button / Enter: whether a click can start the run now.
        private bool CanPlay()
        {
            RunCategory cat = _runMode.PickedCategory;
            return cat != null && CategoryList.NotRunnable(cat).Length == 0 && !_runMode.StartBusy && _runMode.StartBlockedReason.Length == 0;
        }

        private void PlayNow(string how)
        {
            Ctx.Log.LogInfo("Runs tab: " + how + " pressed on " + _runMode.PickedCategory.Name + ".");
            // Something already known would make the run not valid (T-0740):
            // a box says so first; PLAY ANYWAY starts it. PLAY is never locked.
            List<string> warn = _runMode.PlayWarnings();
            if (warn.Count > 0)
            {
                OpenWarn(warn);
                return;
            }
            _runMode.StartRun();
        }

        private void MenuKeys()
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.KeyDown || Dropdown.AnyOpen) return;
            // A named control is a text box (the search box): it keeps its keys. An unnamed one is a
            // stray focus left behind (PR 13 recheck: after the spawn list and Esc, the list's keys did
            // nothing until a click) - the page takes the keys back. The other half: the keys are also
            // read outside the menu's GUI.Window (MenuKeysOutsideWindow), which may not have the focus.
            if (GUIUtility.keyboardControl != 0)
            {
                if (GUI.GetNameOfFocusedControl().Length > 0) return;
                GUIUtility.keyboardControl = 0;
            }
            KeyCode k = e.keyCode;
            bool enter = k == KeyCode.Return || k == KeyCode.KeypadEnter;
            if (k == KeyCode.Backspace) { if (KeyBack()) e.Use(); }
            else if (enter) { if (MenuStep(PadKey.Accept, "Enter")) e.Use(); }
            else if (k == KeyCode.DownArrow || k == KeyCode.UpArrow) { if (MenuStep(k == KeyCode.DownArrow ? PadKey.Down : PadKey.Up, "")) e.Use(); }
        }

        /// The gamepad (T-0700): the keys' own steps. B comes through LeaveMenuLevel, as Esc does.
        public override void MenuPad(PadKey k) { if (_runMode != null && k != PadKey.Back) MenuStep(k, "A"); }

        private bool KeyBack()
        {
            if (_nav.WarnOpen) { _nav.WarnOpen = false; Ctx.Log.LogInfo("Runs tab: not-valid warning closed, no run."); }
            else if (_nav.RulesOpen) { _nav.RulesOpen = false; Ctx.Log.LogInfo("Runs tab: rules closed."); }
            else if (_nav.OnList) return false;
            else GoToList();
            return true;
        }

        // Up / Down / Enter on the box, the list or the page that is up; false when it has no use for it.
        private bool MenuStep(PadKey k, string how)
        {
            bool enter = k == PadKey.Accept;
            if (_nav.WarnOpen) { if (enter && WarnArmed) PlayAnyway(how); return enter; }
            if (_nav.RulesOpen)
            {
                if (enter) { _nav.RulesOpen = false; Ctx.Log.LogInfo("Runs tab: rules closed."); }
                return enter;
            }
            if (_nav.OnList)
            {
                if (!enter)
                {
                    _nav.Step(k == PadKey.Down ? 1 : -1, _lrows.Length);
                    _focusShow = true;
                    return true;
                }
                int lit = _nav.Lit;
                if (lit < 0 || lit >= _lrows.Length) return false;
                OpenCategory(_lrows[lit].Cat);
                return true;
            }
            if (enter && CategoryList.EnterPlays("", _runMode.AttemptOpen) && CanPlay()) PlayNow(how);
            return enter;
        }

        // ------------------------------------------------------------------
        // the page's top: crumb, name + RULES + PLAY, the setup row
        // ------------------------------------------------------------------

        private float _mlabK = -1f, _mlabDiffW, _mlabSpawnW, _mlabCmpW;
        // a field's label to its value, the same for every field and value (ValueAt; denis 2026-12-24)
        private const float FieldGap = 10f;
        // a list row's best when there is none, and when its saved runs did not all read (T-2542)
        private const string NoRunYet = OwnRunData.NoRunYet, NotRead = OwnRunData.NotRead;
        private const string NotAllRead = "Saved runs not all read: the log names them.";
        /// A category whose own saved runs are all of an older version (its start or end changed, T-2554):
        /// left out on purpose (decisions.md *Only the same route compares*), never NO RUN YET.
        private const string OlderOnly = OwnRunData.OlderOnly;
        private const string OlderNote = "Runs from an older version of this category do not count here.";

        // The runner has no best in the category only because their runs are an older version's.
        private bool OlderOnlyFor(string categoryId)
        {
            OwnRunData own = _own != null && !string.IsNullOrEmpty(categoryId) ? _own.Get(categoryId) : null;
            return own != null && !own.Any && own.OlderRoute > 0;
        }
        private string _mNoteFor; private float _mNoteK = -1f, _mNoteW;

        private const float CrumbH = 18f;
        private static readonly string CrumbText = "< CATEGORIES";
        private float _pgK = -1f, _crumbW, _rulesW;
        private RunCategory _pgNameFor;
        private float _pgRoom = -1f, _pgNameW;
        private string _pgName = "";
        private Func<string, float> _w24;

        private float Width24(string t) { return WidthOf(t, St(24, TextAnchor.MiddleLeft, CWhite)); }

        private float DrawPageHeader(float w)
        {
            RunModeModule rm = _runMode;
            bool editable = rm.StripEditable;
            RunCategory cat = rm.PickedCategory;
            bool newGame = rm.StripNewGame;
            if (_pgK != WinPx.K)
            {
                _pgK = WinPx.K; _pgNameFor = null;
                _crumbW = WidthOf(CrumbText, St(13, TextAnchor.MiddleLeft, CWhite)) + 4f;
                _rulesW = WidthOf("RULES", St(24, TextAnchor.MiddleLeft, CWhite)) + 4f;
            }

            // < CATEGORIES
            Rect cr = new Rect(0f, 0f, _crumbW, CrumbH);
            T(cr.x, cr.y, cr.width, cr.height, CrumbText, 13, TextAnchor.MiddleLeft, Hover(cr) ? CHover : CAct);
            if (Click(cr)) GoToList();

            // the name, RULES beside it in the title's font; PLAY is the footer's action, bottom right (T-1015)
            float ny = CrumbH + 13f;
            string reason = CategoryList.NotRunnable(cat);
            float room = w - _rulesW - 28f;
            if (!ReferenceEquals(_pgNameFor, cat) || _pgRoom != room)
            {
                _pgNameFor = cat; _pgRoom = room;
                if (_w24 == null) _w24 = Width24;
                St(24, TextAnchor.MiddleLeft, CWhite);
                _pgName = TextCut.Ellipsis((cat.Name ?? "").ToUpperInvariant(), Math.Max(0f, room), _w24);
                _pgNameW = Width24(_pgName) + 4f;
            }
            T(0f, ny, Math.Max(0f, _pgNameW), 40f, _pgName, 24, TextAnchor.MiddleLeft, CWhite);
            Rect rr = new Rect(_pgNameW + 28f, ny, _rulesW, 40f);
            T(rr.x, rr.y, rr.width, rr.height, "RULES", 24, TextAnchor.MiddleLeft, Hover(rr) ? CHover : CAct);
            if (Click(rr)) { _nav.RulesOpen = true; Ctx.Log.LogInfo("Runs tab: rules opened - " + cat.Name + "."); }

            // the setup row: difficulty, plane spawn, compare to
            bool guiWas = GUI.enabled;
            if (newGame)
            {
                if (!ReferenceEquals(_diffFor, cat)) BuildDifficulty(cat);
                if (_spawnItems == null || _spawnSuggested != rm.SuggestedSpawn) BuildSpawns(rm.SuggestedSpawn);
            }
            BuildCompareItems();
            if (_mlabK != WinPx.K)
            {
                _mlabK = WinPx.K;
                GUIStyle ls = MLabelStyle(false);
                _mlabDiffW = WinPx.CalcSize(ls, LabDiff).x;
                _mlabSpawnW = WinPx.CalcSize(ls, LabSpawn).x;
                _mlabCmpW = WinPx.CalcSize(ls, LabCmp).x;
            }
            bool cmpLocked = _timer != null && _timer.ComparisonLocked;
            float fx = 0f, fy = ny + 40f + 18f, cmpX = 0f;
            bool wasEnabled = GUI.enabled;
            _ddExtra = 0f;
            const float fh = DropdownMath.BoxH;
            if (newGame && _diffChoices != null && _diffChoices.Length > 1)
            {
                _ddDiff.SetItems(_diffItems);
                _ddDiff.ValueAt = _mlabDiffW + FieldGap;
                float fw = _mlabDiffW + FieldGap + _ddDiff.Width;
                float at = MField(ref fx, ref fy, w, fw, LabDiff, _mlabDiffW, _ddDiff);
                GUI.enabled = wasEnabled && editable;
                int p = StripList(_ddDiff, new Rect(at, fy, fw, fh), Array.IndexOf(_diffChoices, rm.Difficulty));
                if (p >= 0 && p < _diffChoices.Length) rm.SetDifficulty(_diffChoices[p]);
                GUI.enabled = wasEnabled;
            }
            if (newGame)
            {
                _ddSpawn.SetItems(_spawnItems);
                _ddSpawn.ValueAt = _mlabSpawnW + FieldGap;
                float fw = _mlabSpawnW + FieldGap + _ddSpawn.Width;
                float at = MField(ref fx, ref fy, w, fw, LabSpawn, _mlabSpawnW, _ddSpawn);
                GUI.enabled = wasEnabled && editable;
                int p = StripList(_ddSpawn, new Rect(at, fy, fw, fh), IndexOfMarker(rm.Spawn));
                if (p >= 0 && p < SpawnMarkers.Length) rm.SetSpawn(SpawnMarkers[p]);
                GUI.enabled = wasEnabled;
            }
            if (_timer != null)
            {
                _ddCmp.SetItems(_cmpItems);
                _ddCmp.ValueAt = _mlabCmpW + FieldGap;
                float fw = _mlabCmpW + FieldGap + _ddCmp.Width;
                cmpX = MField(ref fx, ref fy, w, fw, LabCmp, _mlabCmpW, _ddCmp);
                GUI.enabled = wasEnabled && !cmpLocked;
                int p = StripList(_ddCmp, new Rect(cmpX, fy, fw, fh), CompareIndex());
                if (p >= 0) PickCompare(p);
                GUI.enabled = wasEnabled;
            }

            // The start note / the Compare to note: in the row's free space at the right.
            string startNote = reason.Length > 0 ? "" : StartNote(rm);
            string note = startNote.Length > 0 ? startNote
                        : _timer == null ? ""
                        : cmpLocked ? "Compare and Watch: after this run."
                        : Time.unscaledTime < _cmpMsgUntil ? _cmpMsg
                        : _timer.BoardComparisonNote ?? "";
            float bottom = fy + DropdownMath.BoxH + 15f + _ddExtra;
            if (note.Length > 0 && _timer != null && ReferenceEquals(note, _timer.BoardComparisonNote)) _boardNoteShown = note;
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
            if (Repaint) Fill(new Rect(0, bottom, w, Ln), Faint);
            return bottom;
        }

        // PLAY / RESTART RUN as the window's bottom line action (T-1015, decisions.md: ENTER PLAY bottom
        // right, mirroring ESC BACK bottom left): the ENTER cap dim, the word yellow; the reason in its
        // place (grey, no cap, no click). RESTART RUN is a click only (MenuKeys: Enter never ends an
        // open attempt), so it has no cap (T-1050).
        private string _footFor; private float _footK = -1f, _footRoom = -1f, _footW;
        private readonly GUIContent _footC = new GUIContent("");
        private float _footCapW; private Func<string, float> _footWidth;

        public override void DrawMenuFooter(Rect area)
        {
            RunModeModule rm = _runMode;
            if (rm == null || _nav.OnList || _nav.RulesOpen || _nav.WarnOpen) return;
            RunCategory cat = rm.PickedCategory;
            if (cat == null) return;
            string reason = CategoryList.NotRunnable(cat);
            bool busy = rm.StartBusy;
            string text = reason.Length > 0 ? reason : busy ? "STARTING..." : rm.AttemptOpen ? "RESTART RUN" : CategoryList.PlayWord(cat);
            bool enabled = reason.Length == 0 && !busy && rm.StartBlockedReason.Length == 0;
            bool cap = CategoryList.EnterPlays(reason, rm.AttemptOpen);
            const int Size = 18;
            float capRoom = cap ? MenuRows.CapWidth(EnterCap, MenuRows.CapSize) + 12f : 0f;
            float room = Mathf.Max(0f, area.width * 0.6f - capRoom);
            if (_footK != WinPx.K || _footRoom != room || !string.Equals(_footFor, text))
            {
                _footK = WinPx.K; _footRoom = room; _footFor = text;
                if (_footWidth == null) _footWidth = delegate(string t) { _footC.text = t; return MenuRows.Width(_footC, Size, false); };
                _footC.text = TextCut.Ellipsis(text, room, _footWidth);
                _footW = MenuRows.Width(_footC, Size, false) + 2f;
                _footCapW = MenuRows.CapWidth(EnterCap, MenuRows.CapSize);
            }
            float cy = area.y + 13f;
            float tw = _footW, cw = cap ? _footCapW + 12f : 0f;
            Rect r = new Rect(area.xMax - tw - cw, cy - 13f, tw + cw, 26f);
            bool hot = enabled && MenuRows.Hot(r);
            MenuRows.Text(new Rect(r.xMax - tw, r.y, tw, r.height), _footC, Size, TextAnchor.MiddleLeft, enabled ? MenuRows.Hint(true, hot) : MenuRows.Grey, false);
            if (reason.Length > 0) return;
            if (cap) MenuRows.KeyCap(r.x, cy, EnterCap, enabled ? MenuRows.Hint(true, hot) : MenuRows.Grey, MenuRows.CapSize);
            if (enabled && MenuRows.Click(r)) PlayNow("PLAY");
        }

        // ------------------------------------------------------------------
        // the category list
        // ------------------------------------------------------------------

        private sealed class ListRow
        {
            public RunCategory Cat; public int Group;
            public BoardState B; public OwnRunData Own;
            public string Name = "", Record = "", By = "", Best = "", Rank = "", Runs = "", Tag = "";
            public bool Off;
            public float NameW, BestW, RankW, Top;
        }

        private ListRow[] _lrows = new ListRow[0];
        private List<RunCategory> _lFor;
        private int _lForCount = -1, _lForVersions = -1;
        private float _lPoll, _lK = -1f;
        private int _lSig = int.MinValue, _listFirst;
        private bool _focusShow;
        private readonly float[] _lcols = new float[4];
        private float _lContentH;
        private float _lwRecord, _lwBy, _lwBest, _lwRuns, _lhRecord, _lhBy, _lhBest, _lhRuns;
        private string _lLast = "";
        private const float LRow = 38f, LHead = 40f, LGroupGap = 30f;

        private void BuildListRows(List<RunCategory> cats)
        {
            int versions = 0;
            for (int i = 0; i < cats.Count; i++) versions += cats[i].Version + 1;
            if (ReferenceEquals(_lFor, cats) && _lForCount == cats.Count && _lForVersions == versions) return;
            _lFor = cats; _lForCount = cats.Count; _lForVersions = versions;
            List<ListRow> rows = new List<ListRow>();
            for (int g = 0; g < CategoryList.Groups.Length; g++)
                for (int i = 0; i < cats.Count; i++)
                    if (CategoryList.GroupOf(cats[i]) == g)
                    {
                        ListRow r = new ListRow { Cat = cats[i], Group = g, Name = (cats[i].Name ?? "").ToUpperInvariant() };
                        r.Tag = CategoryList.NotRunnable(cats[i]);
                        r.Off = r.Tag.Length > 0;
                        rows.Add(r);
                    }
            _lrows = rows.ToArray();
            int heads = 0, lastG = -1; float yy = 0f;
            for (int i = 0; i < _lrows.Length; i++)
            {
                if (_lrows[i].Group != lastG) { if (lastG >= 0) yy += LGroupGap; lastG = _lrows[i].Group; heads++; yy += LRow; }
                _lrows[i].Top = yy; yy += LRow;
            }
            _lContentH = CategoryList.ContentHeight(_lrows.Length, heads, LRow, LGroupGap);
            _lPoll = 0f; _lSig = int.MinValue;
        }

        // The boards and own numbers are read twice a second (a board's Get may start a request), not every frame.
        private void PollList()
        {
            if (Time.unscaledTime < _lPoll) return;
            _lPoll = Time.unscaledTime + 0.4f;
            for (int i = 0; i < _lrows.Length; i++)
            {
                if (Boards != null) _lrows[i].B = Boards.Get(_lrows[i].Cat.Id, "", CategoryBoard.Top);
                _lrows[i].Own = OwnRuns(_lrows[i].Cat.Id);
            }
        }

        private static readonly Func<string, float> _byWidth = ByWidth;
        private static float ByWidth(string s) { return WidthOf(s, St(13, TextAnchor.MiddleLeft, CWhite)); }

        private void RebuildListTexts(float room)
        {
            int sig = _lrows.Length * 31 + (int)room;
            string last = _runMode.LastPlayedId;
            sig = sig * 31 + last.GetHashCode();
            for (int i = 0; i < _lrows.Length; i++)
            {
                ListRow r = _lrows[i];
                sig = sig * 31 + (r.B != null ? r.B.Version : -1);
                sig = sig * 31 + (r.Own != null ? (int)(r.Own.Best * 100f) + r.Own.Completed : -2);
                sig = sig * 31 + (OwnFailed(r.Cat.Id) ? 1 : 0);
                sig = sig * 31 + (r.Own != null && r.Own.OlderRoute > 0 ? 1 : 0);   // OLDER VERSION (T-2554)
                sig = sig * 31 + (r.Own != null && r.Own.Unread > 0 ? 1 : 0);       // NOT READ from the timer (T-2556)
            }
            if (sig == _lSig && _lK == WinPx.K) return;
            _lSig = sig; _lK = WinPx.K; _lLast = last;
            GUIStyle nameS = St(16, TextAnchor.MiddleLeft, CDim), cellS = St(13, TextAnchor.MiddleLeft, CWhite), headS = St(11, TextAnchor.MiddleLeft, CGrey);
            float mRec = 0f, mBy = 0f, mBest = 0f, mRuns = 0f, mName = 0f;
            for (int i = 0; i < _lrows.Length; i++)
            {
                ListRow r = _lrows[i];
                CategoryBoardData d = r.B != null ? r.B.Data : null;
                CategoryRun top = d != null && d.Runs.Count > 0 ? d.Runs[0] : null;
                r.Record = top != null ? RunsBoard.Time(top.TimerMs) : "-";
                r.By = top != null ? (top.Name ?? "").ToUpperInvariant() : "";
                r.Best = OwnRunData.BestWord(r.Own, OwnFailed(r.Cat.Id));   // the same words from either side (T-2556)
                bool timed = r.Own != null && CategoryList.BestText(r.Own.Best).Length > 0;   // a rank only beside a time
                r.Rank = timed && d != null && d.You != null ? CategoryList.RankText(d.You.Rank) : "";
                r.Runs = d != null ? d.Runners.ToString() : "";
                // a category whose saved runs did not all read never claims there are none (T-2542)
                if (!r.Off) r.Tag = r.Cat.Id == last ? "LAST PLAYED" : "";
                r.NameW = WidthOf(r.Name, nameS);
                mName = Math.Max(mName, r.NameW + (r.Tag.Length > 0 ? 12f + WidthOf(r.Tag, headS) : 0f));
                r.BestW = WidthOf(r.Best, cellS);
                r.RankW = r.Rank.Length > 0 ? WidthOf(r.Rank, cellS) : 0f;
                mRec = Math.Max(mRec, WidthOf(r.Record, cellS));
                mBy = Math.Max(mBy, WidthOf(r.By, cellS));
                mBest = Math.Max(mBest, r.BestW + (r.RankW > 0f ? 10f + r.RankW : 0f));
                mRuns = Math.Max(mRuns, WidthOf(r.Runs, cellS));
            }
            _lhRecord = WidthOf("RECORD", headS); _lhBy = WidthOf("BY", headS); _lhBest = WidthOf("PB", headS); _lhRuns = WidthOf("RUNS", headS);
            _lwRecord = TableColumns.Column(Math.Max(mRec, _lhRecord));
            _lwBest = TableColumns.Column(Math.Max(mBest, _lhBest));
            _lwRuns = TableColumns.Column(Math.Max(mRuns, _lhRuns));
            // a co-op team's names give way to the category's name and are cut
            _lwBy = TableColumns.CappedColumn(mBy, _lhBy, room, _lwRecord + _lwBest + _lwRuns, MenuRows.BandPad + mName + 12f);
            for (int i = 0; i < _lrows.Length; i++) _lrows[i].By = TableColumns.Cut(_lrows[i].By, _lwBy, _byWidth);
        }

        private void DrawCategoryList(float w, float h)
        {
            RunModeModule rm = _runMode;
            List<RunCategory> cats = rm.Categories;
            if (cats.Count == 0) { T(0, 8f, w, 24f, "No run categories yet.", 14, TextAnchor.MiddleLeft, CDim); return; }
            BuildListRows(cats);
            PollList();
            RebuildListTexts(w - FlatBar.Width);   // the bar's room always left, so the cut does not change with it

            float[] cols = _lcols;
            cols[0] = _lwRecord; cols[1] = _lwBy; cols[2] = _lwBest; cols[3] = _lwRuns;
            // the rows scroll a whole row at a time when they do not fit
            int vis = Math.Max(1, (int)Math.Floor(h / LRow));
            int total = CategoryList.ScrollUnits(_lContentH, LRow);
            bool scrolls = _lContentH > h;
            // the bar's room only while it shows: else the bands end short of the page's edge (denis 2026-12-24)
            float tw = scrolls ? w - FlatBar.Width : w;
            float nameW = TableColumns.NameWidth(tw, cols, 120f);
            float xRec = TableColumns.EdgeOf(nameW, cols, 0), xBy = TableColumns.EdgeOf(nameW, cols, 1),
                  xBest = TableColumns.EdgeOf(nameW, cols, 2), xRuns = TableColumns.EdgeOf(nameW, cols, 3);
            if (!scrolls) _listFirst = 0;
            if (_focusShow && scrolls)
            {
                if (_nav.Focus >= 0 && _nav.Focus < _lrows.Length)
                    _listFirst = CategoryList.FirstToShow(_listFirst, _lrows[_nav.Focus].Top, LRow, h);
            }
            _focusShow = false;
            if (scrolls) _listFirst = RowScroll.Clamp(_listFirst, total, vis);

            WinPx.BeginGroup(new Rect(0f, 0f, w, h));
            float y = -_listFirst * LRow;
            if (Repaint)
            {
                Vector3 mouse = Input.mousePosition;
                _nav.Point(RowUnderPointer(y, tw, h), mouse.x, mouse.y, Time.unscaledTime);
            }
            float ln = Ln;
            int lastGroup = -1;
            for (int i = 0; i < _lrows.Length; i++)
            {
                ListRow r = _lrows[i];
                bool underBand = r.Group != lastGroup;
                if (r.Group != lastGroup)
                {
                    if (lastGroup >= 0)
                    {
                        if (Repaint && y > -LRow && y < h) Fill(new Rect(0f, y, tw, ln), Rule);   // the table's bottom line
                        y += LGroupGap;
                    }
                    lastGroup = r.Group;
                    if (y > -LHead && y < h) DrawListHead(r.Group, y, tw, xRec, xBy, xBest, xRuns);
                    y += LRow;
                }
                if (y > -LRow && y < h) DrawListRow(r, i, y, tw, xRec, xBy, xBest, xRuns, nameW, underBand);
                y += LRow;
            }
            if (Repaint && y > -LRow && y < h) Fill(new Rect(0f, y, tw, ln), Rule);
            if (scrolls) _listFirst = FlatBar.Draw(3, new Rect(w - FlatBar.Width, 0f, FlatBar.Width, h), new Rect(0f, 0f, w, h), total, vis, _listFirst);
            WinPx.EndGroup();
        }

        // The row under the pointer, of those in view (-1 none); `y`: where the content begins.
        private int RowUnderPointer(float y, float tw, float h)
        {
            if (!Hover(new Rect(0f, 0f, tw, h))) return -1;
            for (int i = 0; i < _lrows.Length; i++)
                if (Hover(new Rect(0f, y + _lrows[i].Top, tw, LRow))) return i;
            return -1;
        }

        // A group's heading is a band (the closing review): the group's name, its table's column
        // headings in the band at their columns; no rule under it (its first row draws none either).
        private static GUIContent[] _groupHeads;

        private void DrawListHead(int group, float y, float tw, float xRec, float xBy, float xBest, float xRuns)
        {
            if (_groupHeads == null)
            {
                _groupHeads = new GUIContent[CategoryList.Groups.Length];
                for (int i = 0; i < _groupHeads.Length; i++) _groupHeads[i] = new GUIContent(CategoryList.Groups[i].ToUpperInvariant());
            }
            Rect band = new Rect(0f, y + LRow - MenuRows.BandH, tw, MenuRows.BandH);
            MenuRows.Fill(band, MenuRows.BandFill);
            MenuRows.Text(new Rect(MenuRows.BandPad, band.y, Mathf.Max(0f, xRec - 10f - MenuRows.BandPad), band.height), _groupHeads[group], MenuRows.BandSize, TextAnchor.MiddleLeft, MenuRows.White, true);
            MenuRows.Text(new Rect(xRec, band.y, _lwRecord, band.height), "RECORD", MenuRows.BandSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
            MenuRows.Text(new Rect(xBy, band.y, _lwBy, band.height), "BY", MenuRows.BandSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
            MenuRows.Text(new Rect(xBest, band.y, _lwBest, band.height), "PB", MenuRows.BandSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
            MenuRows.Text(new Rect(xRuns, band.y, _lwRuns, band.height), "RUNS", MenuRows.BandSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
        }

        private void DrawListRow(ListRow r, int idx, float y, float tw, float xRec, float xBy, float xBest, float xRuns, float nameW, bool underBand)
        {
            Rect row = new Rect(0f, y, tw, LRow);
            bool lit = idx == _nav.Lit;
            if (Repaint)
            {
                if (lit) Fill(new Rect(0f, y + Ln, tw, LRow - Ln), new Color(1f, 1f, 1f, 0.06f));
                if (!underBand) Fill(new Rect(0f, y, tw, Ln), Rule);   // none right under the band
            }
            int nameCol = r.Off ? CGrey : lit ? CWhite : CDim;
            // the name starts at the band's left padding, as the group's heading does (T-1012)
            float nx = MenuRows.BandPad, nw = Math.Max(0f, nameW - nx);
            T(nx, y, nw, LRow, r.Name, 16, TextAnchor.MiddleLeft, nameCol);
            if (ReferenceEquals(r.Cat, _runOnCat) && Time.unscaledTime < _runOnUntil)
                T(nx + r.NameW + 12f, y + 1f, Math.Max(0f, nw - r.NameW - 12f), LRow, RunIsOn, 13, TextAnchor.MiddleLeft, CRed);
            else if (r.Tag.Length > 0) T(nx + r.NameW + 12f, y + 1f, Math.Max(0f, nw - r.NameW - 12f), LRow, r.Tag, 11, TextAnchor.MiddleLeft, CGrey);
            T(xRec, y, _lwRecord, LRow, r.Record, 13, TextAnchor.MiddleLeft, r.Off ? CGrey : CDim);
            T(xBy, y, _lwBy, LRow, r.By, 13, TextAnchor.MiddleLeft, r.Off ? CGrey : CDim);
            bool none = ReferenceEquals(r.Best, NoRunYet) || ReferenceEquals(r.Best, NotRead) || ReferenceEquals(r.Best, OlderOnly);   // the constants BestWord returns
            T(xBest, y, r.BestW + 4f, LRow, r.Best, 13, TextAnchor.MiddleLeft, none || r.Off ? CGrey : CWhite);
            if (r.Rank.Length > 0) T(xBest + r.BestW + 10f, y, r.RankW + 4f, LRow, r.Rank, 13, TextAnchor.MiddleLeft, CGrey);
            T(xRuns, y, _lwRuns, LRow, r.Runs, 13, TextAnchor.MiddleLeft, r.Off ? CGrey : CDim);
            if (Click(row)) OpenCategory(r.Cat);
        }

        // ------------------------------------------------------------------
        // the rules panel: over the page, one rule a line, lines only between
        // rules; Esc (MenuLevelOpen), CLOSE and a click outside close it, and
        // no click reaches the page under it (the page is drawn disabled).
        // ------------------------------------------------------------------

        private RunCategory _rulesFor;
        private int _rulesVer = -1;
        private GUIContent[] _rulesC = new GUIContent[0];
        private float[] _rulesH = new float[0];
        private float _rulesIw = -1f, _rulesK = -1f;
        private string _rulesName = "";
        private static readonly GUIContent EscKey = new GUIContent("ESC"), CloseText = new GUIContent("CLOSE"), RulesHead = new GUIContent("RULES");
        private float _escW = -1f, _escK = -1f, _closeW;

        private void DrawRulesPanel(float w, float h)
        {
            RunCategory cat = _runMode.PickedCategory;
            if (cat == null) { _nav.RulesOpen = false; return; }
            float pw = Math.Min(620f, w - 40f), px = Mathf.Round((w - pw) / 2f), py = 64f;
            float pad = 30f, iw = pw - pad * 2f;
            // the words sit inside the band's extent, as a page's rows do (T-1014, author QA 2026-12-19 #46)
            float bx = px + pad + MenuRows.BandPad, bw = iw - MenuRows.BandPad * 2f;
            if (!ReferenceEquals(_rulesFor, cat) || _rulesVer != cat.Version)
            {
                _rulesFor = cat; _rulesVer = cat.Version; _rulesIw = -1f;
                List<string> lines = CategoryList.Rules(cat);
                _rulesC = new GUIContent[lines.Count];
                for (int i = 0; i < lines.Count; i++) _rulesC[i] = new GUIContent(lines[i]);
                _rulesName = (cat.Name ?? "").ToUpperInvariant();
            }
            if (_rulesIw != bw || _rulesK != WinPx.K)
            {
                _rulesIw = bw; _rulesK = WinPx.K;
                _rulesH = new float[_rulesC.Length];
                for (int i = 0; i < _rulesC.Length; i++) _rulesH[i] = UiText.Height(bw, _rulesC[i], UiText.Dim);
            }
            if (_escK != WinPx.K)
            {
                _escK = WinPx.K;
                _escW = MenuRows.CapWidth(EscKey, MenuRows.CapSize);   // as EscWord draws it (CapPx)
                _closeW = WinPx.CalcSize(St(16, TextAnchor.MiddleLeft, CWhite), CloseText).x + 4f;
            }
            float ph = 26f + 28f + 20f + 16f;
            for (int i = 0; i < _rulesH.Length; i++) ph += _rulesH[i] + 18f;
            ph += 20f + 26f + 24f;

            Rect panel = new Rect(px, py, pw, ph);
            Rect close = new Rect(bx, py + ph - 24f - 26f, _escW + 12f + _closeW, 26f);
            // the first control drawn under the pointer takes the click: CLOSE, then the panel (swallows), then everything else (closes)
            bool wasEnabled = GUI.enabled;
            GUI.enabled = true;
            if (Repaint)
            {
                Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.72f));
                Fill(panel, new Color(0.031f, 0.031f, 0.031f, 1f));
                float l = Ln;
                Color edge = new Color(1f, 1f, 1f, 0.28f);
                FrameLines(panel, l, edge);   // no corner drawn twice (T-0962)
            }
            bool closeClick = MenuRows.EscWord(close.x, close.y + 13f, CloseText, 16);   // ESC + CLOSE at the bottom left (the kit)
            Click(panel);   // swallows a click inside the panel
            bool outside = Click(new Rect(0f, 0f, w, h));
            float y = py + 26f;
            MenuRows.PaintBand(new Rect(px + pad, y + 3f, iw, MenuRows.BandH), RulesHead, -1, false);   // the heading is a band
            y += 28f;
            T(bx, y + 2f, bw, 16f, _rulesName, 13, TextAnchor.MiddleLeft, CGrey);
            y += 20f + 16f;
            for (int i = 0; i < _rulesC.Length; i++)
            {
                if (i > 0 && Repaint) Fill(new Rect(bx, y - 9f, bw, Ln), Rule);
                UiText.Draw(bx, y, bw, _rulesC[i], UiText.Dim);
                y += _rulesH[i] + 18f;
            }
            GUI.enabled = wasEnabled;
            if (closeClick || outside) { _nav.RulesOpen = false; Ctx.Log.LogInfo("Runs tab: rules closed."); }
        }

        // ------------------------------------------------------------------
        // PLAY's warning box (author, 2026-12-13, T-0740; mock T-0712-hud
        // rev 3, PLAY WITH A PROBLEM): the run will not be valid, each reason
        // and what fixes it, BACK (Esc) at the left, PLAY ANYWAY at the right.
        // The RULES panel's look; PLAY is never locked.
        // ------------------------------------------------------------------
        private const string WarnTitle = "THIS RUN WILL NOT BE VALID", PlayAnywayText = "PLAY ANYWAY";
        private static readonly GUIContent PlayAnywayC = new GUIContent(PlayAnywayText), EnterCap = new GUIContent("ENTER");
        private static readonly GUIContent BackText = new GUIContent("BACK");
        private GUIContent[] _warnWhy = new GUIContent[0], _warnFix = new GUIContent[0];
        private float[] _warnH = new float[0];
        private float _warnIw = -1f, _warnK = -1f, _warnBackW, _warnPlayW;
        private string _warnName = "";
        private float _warnAt;
        private static GUIStyle _warnFixStyle;

        // Enter plays only once the box has been up a moment: a second press
        // of the Enter that opened it does not skip it.
        private bool WarnArmed { get { return Time.unscaledTime - _warnAt > 0.4f; } }

        private void OpenWarn(List<string> flags)
        {
            _warnWhy = new GUIContent[flags.Count];
            _warnFix = new GUIContent[flags.Count];
            for (int i = 0; i < flags.Count; i++)
            {
                _warnWhy[i] = new GUIContent(NotValidWords.Detail(flags[i]));
                _warnFix[i] = new GUIContent(NotValidWords.Fix(flags[i]));
            }
            RunCategory cat = _runMode.PickedCategory;
            _warnName = cat != null ? (cat.Name ?? "").ToUpperInvariant() : "";
            _warnIw = -1f;
            _warnAt = Time.unscaledTime;
            _nav.WarnOpen = true;
            Ctx.Log.LogInfo("Runs tab: not-valid warning shown - " + string.Join("; ", flags.ToArray()) + ".");
        }

        private void PlayAnyway(string how)
        {
            _nav.WarnOpen = false;
            Ctx.Log.LogInfo("Runs tab: PLAY ANYWAY (" + how + ") - the run starts not valid.");
            _runMode.StartRun();
        }

        private void DrawWarnPanel(float w, float h)
        {
            if (_runMode.PickedCategory == null) { _nav.WarnOpen = false; return; }
            float pw = Math.Min(620f, w - 40f), px = Mathf.Round((w - pw) / 2f), py = 64f;
            // the words sit BandPad inside, on RULES' own edges (T-1052)
            float pad = 30f + MenuRows.BandPad, iw = pw - pad * 2f, half = Mathf.Round(iw * 0.5f);
            if (_warnFixStyle == null)
            {
                _warnFixStyle = UiKit.Style(UiText.Dim);
                _warnFixStyle.alignment = TextAnchor.UpperRight;
            }
            if (_warnIw != iw || _warnK != WinPx.K)
            {
                _warnIw = iw; _warnK = WinPx.K;
                _warnH = new float[_warnWhy.Length];
                for (int i = 0; i < _warnWhy.Length; i++)
                    _warnH[i] = Mathf.Max(UiText.Height(half - 12f, _warnWhy[i], UiText.Plain), UiText.Height(iw - half, _warnFix[i], _warnFixStyle));
                _warnBackW = WinPx.CalcSize(St(16, TextAnchor.MiddleLeft, CWhite), BackText).x + 4f;
                _warnPlayW = MenuRows.CapWidth(EnterCap, MenuRows.CapSize) + 12f + MenuRows.Width(PlayAnywayC, 16, false) + 4f;
            }
            if (_escK != WinPx.K)
            {
                _escK = WinPx.K;
                _escW = MenuRows.CapWidth(EscKey, MenuRows.CapSize);   // as EscWord draws it (CapPx)
                _closeW = WinPx.CalcSize(St(16, TextAnchor.MiddleLeft, CWhite), CloseText).x + 4f;
            }
            float ph = 26f + 28f + 20f + 16f;
            for (int i = 0; i < _warnH.Length; i++) ph += _warnH[i] + 18f;
            ph += 22f + 40f + 24f;

            Rect panel = new Rect(px, py, pw, ph);
            float ay = py + ph - 24f - 40f;
            Rect back = new Rect(px + pad, ay + 7f, _escW + 12f + _warnBackW, 26f);
            Rect play = new Rect(px + pw - pad - _warnPlayW, ay + 7f, _warnPlayW, 26f);
            // As RULES: the first control under the pointer takes the click - BACK, PLAY ANYWAY,
            // then the panel (swallows), then everything else (closes, no run).
            bool wasEnabled = GUI.enabled;
            GUI.enabled = true;
            if (Repaint)
            {
                Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.72f));
                Fill(panel, new Color(0.031f, 0.031f, 0.031f, 1f));
                float l = Ln;
                Color edge = new Color(1f, 1f, 1f, 0.28f);
                FrameLines(panel, l, edge);   // no corner drawn twice (T-0962)
            }
            bool backClick = MenuRows.EscWord(back.x, back.y + 13f, BackText, 16);   // ESC + BACK at the bottom left (the kit)
            // PLAY ANYWAY as the kit's action (T-0773): the ENTER cap and the bare words
            Color pt = MenuRows.Hint(true, Hover(play));
            float pcw = MenuRows.KeyCap(play.x, play.y + 13f, EnterCap, pt, MenuRows.CapSize);
            MenuRows.Text(new Rect(play.x + pcw + 12f, play.y, play.width - pcw - 12f, 26f), PlayAnywayC, 16, TextAnchor.MiddleLeft, pt, false);
            bool playClick = Click(play);
            Click(panel);   // swallows a click inside the panel
            bool outside = Click(new Rect(0f, 0f, w, h));
            float y = py + 26f;
            T(px + pad, y, iw, 28f, WarnTitle, 20, TextAnchor.MiddleLeft, CRed);
            y += 28f;
            T(px + pad, y + 2f, iw, 16f, _warnName, 13, TextAnchor.MiddleLeft, CGrey);
            y += 20f + 16f;
            for (int i = 0; i < _warnWhy.Length; i++)
            {
                if (i > 0 && Repaint) Fill(new Rect(px + pad, y - 9f, iw, Ln), Rule);
                UiText.Draw(px + pad, y, half - 12f, _warnWhy[i], UiText.Plain);
                UiText.Draw(px + pad + half, y, iw - half, _warnFix[i], _warnFixStyle);
                y += _warnH[i] + 18f;
            }
            GUI.enabled = wasEnabled;
            if (playClick) PlayAnyway("click");
            else if (backClick || outside) { _nav.WarnOpen = false; Ctx.Log.LogInfo("Runs tab: not-valid warning closed, no run."); }
        }
    }
}
