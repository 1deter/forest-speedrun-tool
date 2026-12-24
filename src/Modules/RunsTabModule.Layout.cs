using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The run file's Runs tab, drawn as mocked in docs/mocks/T-0545.html
    // (T-0545 slice 2, part B): the run strip on top, the board and the
    // picked run under it (side by side, or stacked on a narrow window),
    // the two switches at the bottom. Everything it shows comes from part
    // A's API (RunModeModule's strip, CategoryBoardClient, OwnRuns,
    // CompareToBoardRun, the switches) and Data/RunsBoard's numbers.
    //
    // Draw path: no LINQ, no per-frame string building - the board's rows
    // and the picked run's breakdown are built into arrays when their
    // inputs change (a new answer, another pick, the delta decimals).
    // Only the run file's DrawTab comes here: the practice file has no
    // Runs tab (cut, T-0762).
    // ------------------------------------------------------------------
    public sealed partial class RunsTabModule
    {
        private const float RowH = 24f;       // a board row
        private const float Gap = 24f;        // between the board and the picked run
        private const float StripRowH = 38f;  // a row of the run strip
        private const float MsgRowH = 20f;    // a message's reserved row: it never changes the page's height

        // colours of St(): the indexes
        private const int CWhite = 0, CGrey = 1, CDim = 2, CHover = 3, CAccent = 4, CGreen = 5, CRed = 6, CGold = 7, CSilver = 8, CBronze = 9, CAct = 10;

        private readonly Dropdown _ddDiff = new Dropdown(), _ddSpawn = new Dropdown(), _ddCmp = new Dropdown();

        private string _view = CategoryBoard.Top;
        private string _pickedId = "";
        private Vector2 _listScroll;
        private string _lastBoardKey = "";

        // ------------------------------------------------------------------
        // styles and small drawing helpers
        // ------------------------------------------------------------------

        private static readonly Dictionary<int, GUIStyle> Styles = new Dictionary<int, GUIStyle>();
        private static object _stylesFor;
        private static GUIStyle _flat;
        private static Texture2D _white;

        private static Color Col(int i)
        {
            switch (i)
            {
                case CGrey: return new Color(1f, 1f, 1f, 0.45f);
                case CDim: return UiKit.DimColour;
                case CHover: return MenuRows.Hover;
                case CAct: return MenuRows.White;   // an action at rest, as every tab's (docs/ux.md check 49)
                case CAccent: return UiKit.Accent;
                case CGreen: return new Color(0.31f, 0.86f, 0.43f, 1f);
                case CRed: return new Color(0.94f, 0.31f, 0.27f, 1f);
                case CGold: return new Color(1f, 0.8f, 0.2f, 1f);
                case CSilver: return new Color(0.78f, 0.8f, 0.84f, 1f);
                case CBronze: return new Color(0.8f, 0.53f, 0.31f, 1f);
                default: return UiKit.TextColour;
            }
        }

        // A plain label style of this size / alignment / colour, made once.
        private static GUIStyle St(int size, TextAnchor anchor, int colour)
        {
            if (!ReferenceEquals(_stylesFor, UiKit.Palette) || _flat == null)
            {
                _stylesFor = UiKit.Palette;
                Styles.Clear();
                if (_white == null)
                {
                    _white = new Texture2D(1, 1);
                    _white.SetPixel(0, 0, Color.white);
                    _white.Apply();
                }
                _flat = UiKit.Style(GUI.skin.button);
                _flat.normal.background = null; _flat.hover.background = null; _flat.active.background = null;
                _flat.onNormal.background = null; _flat.onHover.background = null; _flat.onActive.background = null;
                _flat.focused.background = null; _flat.onFocused.background = null;
            }
            int key = (size * 16 + (int)anchor) * 16 + colour;
            GUIStyle s;
            if (Styles.TryGetValue(key, out s)) return s;
            s = UiKit.Style(GUI.skin.label);
            s.fontSize = size;
            s.alignment = anchor;
            s.wordWrap = false;
            s.clipping = TextClipping.Clip;
            s.padding = new RectOffset(0, 0, 0, 0);
            Color c = Col(colour);
            s.normal.background = null; s.hover.background = null; s.active.background = null;
            s.normal.textColor = c; s.hover.textColor = c; s.active.textColor = c;
            Styles[key] = s;
            return s;
        }

        private static void T(float x, float y, float w, float h, string text, int size, TextAnchor a, int colour)
        {
            if (string.IsNullOrEmpty(text)) return;
            WinPx.Label(new Rect(x, y, w, h), text, St(size, a, colour));
        }

        private static void Fill(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            WinPx.DrawTexture(r, _white);
            GUI.color = was;
        }

        private static void FrameLines(Rect r, float line, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            WinPx.Frame(r, line, _white);
            GUI.color = was;
        }

        private static readonly Color Faint = new Color(1f, 1f, 1f, 0.12f);

        // Nothing under an open dropdown menu reacts to the pointer (I-0021).
        private static bool Hover(Rect r) { return GUI.enabled && !Dropdown.AnyOpen && r.Contains(WinPx.Mouse); }

        private static bool Click(Rect r) { return WinPx.Button(r, GUIContent.none, _flat); }

        private static bool Repaint { get { Event e = Event.current; return e != null && e.type == EventType.Repaint; } }

        private static readonly GUIContent Measure = new GUIContent();

        private static float DimText(float x, float y, float w, string text) { return UiText.DrawDim(x, y, w, ScratchText(text)); }
        private static float DimText(float x, float y, float w, GUIContent c) { return UiText.DrawDim(x, y, w, c); }

        private static readonly GUIContent Scratch = new GUIContent();
        private static GUIContent ScratchText(string s) { Scratch.text = s ?? ""; return Scratch; }

        private static float WidthOf(string text, GUIStyle s)
        {
            Measure.text = text;
            return WinPx.CalcSize(s, Measure).x;
        }

        // An action: white, gold under the mouse; a grey one cannot act now and stays grey.
        private static bool Link(float x, float y, float w, float h, string text, int size, TextAnchor a, int colour)
        {
            Rect r = new Rect(x, y, w, h);
            T(x, y, w, h, text, size, a, colour != CGrey && Hover(r) ? CHover : colour);
            return Click(r);
        }

        // ------------------------------------------------------------------
        // the tab
        // ------------------------------------------------------------------

        // The old window's layout, drawn by nothing since T-2190 (I-1250); the fullscreen menu's is RunsTabModule.Menu.
        private void DrawTabLegacy(Rect area)
        {
            _ddDiff.Configure(false); _ddSpawn.Configure(false); _ddCmp.Configure(false);
            SyncOwnName();
            float w = area.width, h = area.height;
            bool scrolls = _pageH > h;
            float cw = scrolls ? w - 20f : w;
            _pageW = cw;
            _scroll = WinPx.BeginScrollView(new Rect(0, 0, w, h), _scroll, new Rect(0, 0, cw, Mathf.Max(_pageH, h)));
            Dropdown.BeginFrame();
            St(14, TextAnchor.MiddleLeft, CWhite);   // (re)builds the styles
            float y = 2f;
            bool guiWas = GUI.enabled;
            if (_nav.WarnOpen) GUI.enabled = false;   // PLAY's warning box is up: the page under it takes no click
            if (_runMode != null) y = DrawStrip(y, cw);
            y = DrawBoardAndRun(y, cw, h);
            _pageH = y + 8f;
            if (_scrollPending > 0)
            {
                _scrollPending--;
                if (SideBySide) _scrollPending = 0;
                else
                {
                    // the picked run's breakdown opens below the board: show it (its bottom, or at least its top)
                    float want = Mathf.Min(_pickBottom + 8f - h, _pickTop - 8f);
                    if (want > _scroll.y) _scroll.y = want;
                }
            }
            DrawMenus(_scroll.y, _scroll.y + h);
            WinPx.EndScrollView();
            GUI.enabled = guiWas;
            if (_nav.WarnOpen && _runMode != null) DrawWarnPanel(w, h);   // the same box as the menu's (T-0740)
        }

        // The spawn map beside the open spawn list (T-0605), over the page. The lists open in
        // place under their fields (T-0774): StripList.
        private void DrawMenus(float top, float bottom)
        {
            DrawSpawnMap(top, bottom, _pageW);
        }

        // The height an open list adds under its row of fields: the next row (or what is
        // under the fields) moves down by it.
        private float _ddExtra;

        // A setup field's list: the row from its label to its value's right; the list opens under it.
        private int StripList(Dropdown dd, Rect row, int selected)
        {
            int p = dd.Draw(row, selected, "");
            if (dd.IsOpen) _ddExtra = Mathf.Max(_ddExtra, dd.ListHeight);
            return p;
        }

        // ------------------------------------------------------------------
        // the run strip
        // ------------------------------------------------------------------

        private GUIContent[] _catText = new GUIContent[0];
        private string[] _catNames = new string[0];
        private float[] _catW = new float[0];
        private float _catK = -1f;

        private RunCategory _diffFor;
        private string[] _diffChoices;
        private DropdownItem[] _diffItems;

        private static string[] SpawnMarkers;
        private static DropdownItem[] _spawnItems;
        private static string _spawnSuggested;

        private DropdownItem[] _cmpItems;
        private BoardComparison _cmpItemsFor;

        private static readonly GUIContent LabDiff = new GUIContent("DIFFICULTY"), LabSpawn = new GUIContent("PLANE SPAWN"), LabCmp = new GUIContent("COMPARE TO");
        private float _labDiffW = -1f, _labSpawnW, _labCmpW, _labK = -1f;

        private string _cmpMsg = "";
        private float _cmpMsgUntil;
        private readonly GUIContent _statusText = new GUIContent("");
        private GUIContent[] _bad = new GUIContent[0];
        private float _badAt = -1f;

        private float DrawStrip(float y, float w)
        {
            RunModeModule rm = _runMode;
            bool editable = rm.StripEditable;
            RunCategory cat = rm.PickedCategory;
            bool newGame = rm.StripNewGame;

            // --- the category tabs ---
            List<RunCategory> cats = rm.Categories;
            SyncCategoryText(cats);
            if (cats.Count == 0)
                y += DimText(0, y, w, "No run categories yet.") + 4f;
            float x = 0f;
            bool guiWas = GUI.enabled;
            for (int i = 0; i < cats.Count; i++)
            {
                bool sel = cats[i] == cat;
                float tw = _catW[i];
                if (x > 0f && x + tw > w) { x = 0f; y += 30f; }
                Rect r = new Rect(x, y, tw, 26f);
                bool hot = Hover(r) && editable;
                GUI.enabled = guiWas && editable;
                WinPx.Label(r, _catText[i], St(18, TextAnchor.MiddleLeft, sel ? CWhite : hot ? CHover : CGrey));
                if (sel && Repaint) Fill(new Rect(x, y + 26f, tw, 2f), UiKit.Accent);
                if (Click(r) && !sel) rm.PickCategory(cats[i]);
                GUI.enabled = guiWas;
                x += tw + 20f;
            }
            y += 34f;

            // --- difficulty, plane spawn, compare to, start run ---
            const float startW = 170f, startH = 34f;
            if (newGame)
            {
                if (!ReferenceEquals(_diffFor, cat)) BuildDifficulty(cat);
                if (_spawnItems == null || _spawnSuggested != rm.SuggestedSpawn) BuildSpawns(rm.SuggestedSpawn);
            }
            BuildCompareItems();
            MeasureLabels();

            bool cmpLocked = _timer != null && _timer.ComparisonLocked;
            float rowY = y;
            x = 0f;
            float cmpX = 0f;
            bool wasEnabled = GUI.enabled;

            _ddExtra = 0f;
            if (newGame && _diffChoices != null && _diffChoices.Length > 1)
            {
                _ddDiff.SetItems(_diffItems);
                float fw = _labDiffW + 8f + _ddDiff.Width;
                float at = Field(ref x, ref rowY, w, fw, LabDiff, _labDiffW, _ddDiff);
                GUI.enabled = wasEnabled && editable;
                int p = StripList(_ddDiff, new Rect(at, rowY + 7f, fw, 24f), Array.IndexOf(_diffChoices, rm.Difficulty));
                if (p >= 0 && p < _diffChoices.Length) rm.SetDifficulty(_diffChoices[p]);
                GUI.enabled = wasEnabled;
            }
            if (newGame)
            {
                _ddSpawn.SetItems(_spawnItems);
                float fw = _labSpawnW + 8f + _ddSpawn.Width;
                float at = Field(ref x, ref rowY, w, fw, LabSpawn, _labSpawnW, _ddSpawn);
                GUI.enabled = wasEnabled && editable;
                int p = StripList(_ddSpawn, new Rect(at, rowY + 7f, fw, 24f), IndexOfMarker(rm.Spawn));
                if (p >= 0 && p < SpawnMarkers.Length) rm.SetSpawn(SpawnMarkers[p]);
                GUI.enabled = wasEnabled;
            }
            if (_timer != null)
            {
                _ddCmp.SetItems(_cmpItems);
                float fw = _labCmpW + 8f + _ddCmp.Width;
                cmpX = Field(ref x, ref rowY, w, fw, LabCmp, _labCmpW, _ddCmp);
                GUI.enabled = wasEnabled && !cmpLocked;
                int p = StripList(_ddCmp, new Rect(cmpX, rowY + 7f, fw, 24f), CompareIndex());
                if (p >= 0) PickCompare(p);
                GUI.enabled = wasEnabled;
            }

            float startX = w - startW;
            if (x - 10f > startX) { rowY += StripRowH + _ddExtra; _ddExtra = 0f; }
            DrawStart(startX, rowY + 2f, startW, startH, rm);
            float dropBottom = rowY + StripRowH + _ddExtra;

            // --- messages, each under its control ---
            // The row is always there (one line tall): a message appearing, changing or
            // going moves nothing. The Compare to note wraps in that row (a second line grows it);
            // the start note (a state, not a flash) may be taller and then the row is.
            float my = dropBottom;
            float lineEnd = my + MsgRowH;
            float sx = Mathf.Max(0f, startX - 130f);
            string startNote = StartNote(rm);
            if (startNote.Length > 0) lineEnd = Mathf.Max(lineEnd, my + DimText(sx, my, w - sx, startNote));
            if (_timer != null)
            {
                string note = cmpLocked ? "Compare and Watch: after this run."
                            : Time.unscaledTime < _cmpMsgUntil ? _cmpMsg
                            : _timer.BoardComparisonNote ?? "";
                if (note.Length > 0)
                {
                    float nx = cmpX, room = (startNote.Length > 0 ? sx - 8f : w) - nx;
                    if (room < 200f) { nx = 0f; room = (startNote.Length > 0 ? sx - 8f : w); }
                    // wrapped: a board's reason is any length (T-1068); one line stays inside the reserved row
                    float nh = DimText(nx, my, Mathf.Max(60f, room), note);
                    if (nh > MsgRowH + 4f) lineEnd = Mathf.Max(lineEnd, my + nh);
                }
            }
            y = lineEnd + 4f;

            // --- run mode, the categories' status, the last report's NOT OK ---
            y = DrawRunLines(y, w, rm);
            if (Repaint) Fill(new Rect(0, y + 2f, w, MenuRows.Px), Faint);
            return y + 12f;
        }

        // x / rowY: where the next field goes; draws its label, wraps when it would overflow.
        private float Field(ref float x, ref float rowY, float w, float fw, GUIContent label, float labelW, Dropdown dd)
        {
            if (x > 0f && x + fw > w) { x = 0f; rowY += StripRowH + _ddExtra; _ddExtra = 0f; }
            WinPx.Label(new Rect(x, rowY + 7f, labelW, 24f), label, LabelStyle(dd.IsOpen));
            float at = x;
            x += fw + 26f;
            return at;
        }

        // A field's label is bold like the list it opens (author, 2026-12-20, card on QA #45, T-1013:
        // the regular-weight PLANE SPAWN over the bold list read as two fonts).
        private GUIStyle _labBold, _labBoldOn, _labBoldFrom, _labBoldOnFrom;
        private GUIStyle LabelStyle(bool open)
        {
            GUIStyle from = St(11, TextAnchor.MiddleLeft, CGrey), fromOn = St(11, TextAnchor.MiddleLeft, CAccent);
            if (!ReferenceEquals(from, _labBoldFrom)) { _labBoldFrom = from; _labBold = new GUIStyle(from); _labBold.fontStyle = FontStyle.Bold; }
            if (!ReferenceEquals(fromOn, _labBoldOnFrom)) { _labBoldOnFrom = fromOn; _labBoldOn = new GUIStyle(fromOn); _labBoldOn.fontStyle = FontStyle.Bold; }
            return open ? _labBoldOn : _labBold;
        }

        private void MeasureLabels()
        {
            if (_labK == WinPx.K && _labDiffW >= 0f) return;
            _labK = WinPx.K;
            GUIStyle s = LabelStyle(false);
            _labDiffW = WinPx.CalcSize(s, LabDiff).x;
            _labSpawnW = WinPx.CalcSize(s, LabSpawn).x;
            _labCmpW = WinPx.CalcSize(s, LabCmp).x;
        }

        private void SyncCategoryText(List<RunCategory> cats)
        {
            bool same = _catNames.Length == cats.Count && _catK == WinPx.K;
            for (int i = 0; same && i < cats.Count; i++)
                if (!string.Equals(_catNames[i], cats[i].Name)) same = false;
            if (same) return;
            _catK = WinPx.K;
            _catNames = new string[cats.Count];
            _catText = new GUIContent[cats.Count];
            _catW = new float[cats.Count];
            GUIStyle s = St(18, TextAnchor.MiddleLeft, CWhite);
            for (int i = 0; i < cats.Count; i++)
            {
                _catNames[i] = cats[i].Name;
                _catText[i] = new GUIContent((cats[i].Name ?? "").ToUpperInvariant());
                _catW[i] = WinPx.CalcSize(s, _catText[i]).x + 2f;
            }
        }

        private void BuildDifficulty(RunCategory cat)
        {
            _diffFor = cat;
            _diffChoices = _runMode.DifficultyChoices;
            _diffItems = new DropdownItem[_diffChoices.Length];
            for (int i = 0; i < _diffItems.Length; i++) _diffItems[i] = DropdownItem.Option(RunsBoard.DifficultyName(_diffChoices[i]));
        }

        private static void BuildSpawns(string suggested)
        {
            int[] order = PlaneSites.ByName();
            SpawnMarkers = new string[order.Length];
            _spawnItems = new DropdownItem[order.Length];
            for (int i = 0; i < order.Length; i++)
            {
                PlaneSites.Site s = PlaneSites.All[order[i]];
                SpawnMarkers[i] = s.Marker;
                _spawnItems[i] = DropdownItem.Option(s.Name, s.Marker == suggested ? "SUGGESTED" : "");
            }
            _spawnSuggested = suggested;
        }

        private static int IndexOfMarker(string marker)
        {
            if (SpawnMarkers == null) return -1;
            for (int i = 0; i < SpawnMarkers.Length; i++) if (SpawnMarkers[i] == marker) return i;
            return -1;
        }

        private static readonly string[] OwnNames = { "Best", "Last", "Average", "Best segments" };

        private void BuildCompareItems()
        {
            BoardComparison bc = _timer != null ? _timer.BoardComparisonNow : null;
            if (_cmpItems != null && ReferenceEquals(_cmpItemsFor, bc)) return;
            _cmpItemsFor = bc;
            int n = 4 + (bc != null ? 2 : 0);
            _cmpItems = new DropdownItem[n];
            for (int i = 0; i < 4; i++) _cmpItems[i] = DropdownItem.Option(OwnNames[i]);
            if (bc != null)
            {
                _cmpItems[4] = DropdownItem.Group("From the board");
                _cmpItems[5] = DropdownItem.Option(bc.Name + " " + RunsBoard.Time(bc.TotalMs));
            }
        }

        private int CompareIndex()
        {
            if (_timer == null) return 0;
            switch (_timer.ReferenceKind)
            {
                case Reference.Last: return 1;
                case Reference.Average: return 2;
                case Reference.BestSegments: return 3;
                case Reference.Board: return _timer.BoardComparisonNow != null ? 5 : 0;
                default: return 0;
            }
        }

        private void PickCompare(int p)
        {
            if (_timer == null) return;
            if (p == 5)
            {
                return;   // the board run is the current pick already; the list shows it (T-1068)
            }
            if (p < 0 || p > 3) return;
            Reference kind = p == 1 ? Reference.Last : p == 2 ? Reference.Average : p == 3 ? Reference.BestSegments : Reference.Best;
            // the list shows the new pick; only a refusal is said (T-1068)
            if (!CompareToOwn(kind)) SayCompare("Compare and Watch: after this run.");
        }

        // The comparison's name as the tab words it: "last", or the board runner as the board shows it.
        private string CmpWord(Reference kind, BoardComparison bc)
        {
            if (kind == Reference.Board) return RunsBoard.CompareName(kind, bc != null ? bc.Name.ToUpperInvariant() : null);
            if ((int)kind <= (int)Reference.BestSegments) return RunsBoard.CompareName(kind, null);
            return (_timer != null ? _timer.ComparisonName() : "Personal best").ToLowerInvariant();
        }

        private void SayCompare(string msg) { _cmpMsg = msg; _cmpMsgUntil = Time.unscaledTime + 4f; }

        private void DrawStart(float x, float y, float w, float h, RunModeModule rm)
        {
            bool open = rm.AttemptOpen, busy = rm.StartBusy;
            string why = rm.StartBlockedReason;
            bool enabled = !busy && why.Length == 0;
            string label = busy ? "STARTING..." : open ? "RESTART RUN" : "START RUN";
            Rect r = new Rect(x, y, w, h);
            bool hot = enabled && Hover(r);
            if (Repaint)
            {
                Color c = enabled ? (hot ? UiKit.AccentHover : Col(CWhite)) : Col(CGrey);
                FrameLines(r, 1f, c);   // no corner drawn twice (T-0962)
                if (hot) Fill(r, new Color(0.89f, 0.76f, 0f, 0.12f));
            }
            T(x, y, w, h, label, 16, TextAnchor.MiddleCenter, enabled ? (hot ? CHover : CAct) : CGrey);
            if (Click(r) && enabled) PlayNow(label);   // through PLAY's warning box (T-0740)
        }

        private string StartNote(RunModeModule rm)
        {
            if (rm.StartBusy) return "Loading the new game...";
            return rm.StartBlockedReason;
        }

        private float DrawRunLines(float y, float w, RunModeModule rm)
        {
            {
                float lineTop = y;
                string status = rm.CategoryProblem ? rm.CategoryStatus ?? "" : "";
                bool fetching = rm.CategoriesFetching;
                if (status.Length > 0 || rm.CheckNowOffered)
                {
                    float tx = 0f;
                    if (status.Length > 0)
                    {
                        if (!string.Equals(_statusText.text, status)) _statusText.text = status;
                        float cw = rm.CheckNowOffered ? w - 100f : w;
                        y += DimText(0, y, Mathf.Max(100f, cw), _statusText);
                        tx = 0f;
                    }
                    if (rm.CheckNowOffered)
                    {
                        string c = fetching ? "CHECKING..." : "CHECK NOW";
                        if (Link(tx, y, 100f, 20f, c, 12, TextAnchor.MiddleLeft, fetching ? CGrey : CAct) && !fetching) rm.CheckCategoriesNow();
                        y += 22f;
                    }
                    y += 2f;
                }
                // the status line arrives after a check: its row is there before it
                if (y < lineTop + MsgRowH + 2f) y = lineTop + MsgRowH + 2f;
            }
            RefreshBad(rm);
            for (int i = 0; i < _bad.Length; i++)
                y += UiText.Draw(0, y, w, _bad[i], St12Red()) + 2f;
            return y;
        }

        private static GUIStyle _wrapRed;
        private static object _wrapRedFor;

        private static GUIStyle St12Red()
        {
            if (_wrapRed == null || !ReferenceEquals(_wrapRedFor, UiKit.Palette))
            {
                _wrapRedFor = UiKit.Palette;
                _wrapRed = UiKit.Style(UiText.Plain);
                _wrapRed.fontSize = 12;
                _wrapRed.normal.textColor = Col(CRed);
            }
            return _wrapRed;
        }

        // The last report's NOT OK findings, read twice a second (the list is built fresh each call).
        private void RefreshBad(RunModeModule rm)
        {
            if (Time.unscaledTime < _badAt) return;
            _badAt = Time.unscaledTime + 0.5f;
            List<string> f = rm.NotOkFindings();
            bool same = f.Count == _bad.Length;
            for (int i = 0; same && i < f.Count; i++) if (!string.Equals(_bad[i].text, f[i])) same = false;
            if (same) return;
            _bad = new GUIContent[f.Count];
            for (int i = 0; i < f.Count; i++) _bad[i] = new GUIContent(f[i]);
        }

        // ------------------------------------------------------------------
        // the board and the picked run
        // ------------------------------------------------------------------

        private BoardState _board;
        private CategoryRun _pickedRun;
        private int _scrollPending;                 // frames left to scroll the picked run into view (stacked layout)
        private float _pickTop, _pickBottom;

        // The runner's own run on the board (the site's `you` line, or - Upload
        // off, no id sent - their fastest listed run by the runner id), cached per answer.
        private BoardState _youFor;
        private int _youVer = -1;
        private CategoryRun _you;
        private string _ownId = "";

        private CategoryRun YouOf(BoardState b)
        {
            if (!ReferenceEquals(_youFor, b) || _youVer != b.Version)
            {
                _youFor = b; _youVer = b.Version;
                _ownId = _timer != null ? _timer.SiteRunnerIdNow() ?? "" : "";
                _you = RunsBoard.FindYou(b.Data, _ownId);
            }
            return _you;
        }

        private void ForgetYou() { _youFor = null; }

        private float DrawBoardAndRun(float y, float w, float viewH)
        {
            RunCategory cat = _runMode != null ? _runMode.PickedCategory : null;
            if (cat == null || Boards == null) return y;
            string diff = _runMode.StripNewGame ? RunsBoard.BoardDifficulty(cat, _runMode.Difficulty) : "";
            BoardState b = Boards.Get(cat.Id, diff, _view);
            _board = b;
            if (!string.Equals(b.Key, _lastBoardKey)) { _lastBoardKey = b.Key; _listScroll = Vector2.zero; }
            YouOf(b);
            _pickedRun = PickedRunOf(b);

            bool side = SideBySide;
            if (side != _heldSide) { _heldSide = side; _boardHeldH = 0f; _pickHeldH = 0f; }
            if (side)
            {
                float lw = Mathf.Floor((w - Gap) * 0.5f);
                float yl = Held(ref _boardHeldH, y, DrawBoard(0f, y, lw, viewH, b, cat, diff));
                float yr = Held(ref _pickHeldH, y, DrawPicked(lw + Gap, y, w - lw - Gap, b, cat));
                return Mathf.Max(yl, yr) + 8f;
            }
            float y1 = Held(ref _boardHeldH, y, DrawBoard(0f, y, w, viewH, b, cat, diff)) + 10f;
            _pickTop = y1;
            _pickBottom = Held(ref _pickHeldH, y1, DrawPicked(0f, y1, w, b, cat)) + 8f;
            return _pickBottom;
        }

        // The board and the picked run keep the tallest height they have had
        // since the tab opened (I-0028): a board loading or a shorter one
        // never pulls what is under it up and back down, and the page's
        // scroll bar does not come and go.
        private float _boardHeldH, _pickHeldH;
        private bool _heldSide;

        private static float Held(ref float held, float top, float bottom)
        {
            float h = bottom - top;
            if (h > held) held = h;
            return top + held;
        }

        /// The tab opened again: heights start over.
        private void ForgetHeldHeights() { _boardHeldH = 0f; _pickHeldH = 0f; }

        private CategoryRun PickedRunOf(BoardState b)
        {
            if (b.Data == null) return null;
            List<CategoryRun> runs = b.Data.Runs;
            for (int i = 0; i < runs.Count; i++)
                if (runs[i].AttemptId == _pickedId) return runs[i];
            CategoryRun you = YouOf(b);
            if (you != null && you.AttemptId == _pickedId) return you;
            return runs.Count > 0 ? runs[0] : null;
        }

        private bool IsOwn(BoardState b, CategoryRun r)
        {
            if (r == null) return false;
            if (b.View == CategoryBoard.Mine) return true;
            return RunsBoard.IsOwnRun(YouOf(b), r, _ownId);
        }

        // --- the board's cached row text ---

        private BoardState _rowsFor;
        private int _rowsVersion = -1, _rowsDec = -1;
        private double _rowsYou;          // the time the deltas were made against: the local best can come or change after the board
        private string[] _rankS = new string[0], _nameS = new string[0], _timeS = new string[0], _deltaS = new string[0];
        private int[] _deltaCol = new int[0];
        private int _yourIdx = -1;
        private string _asideS = "", _linkS = "";
        private float _linkW = -1f, _filterK = -1f;
        private readonly float[] _filterW = new float[3];
        // The third filter lists the runner's own runs: it is named by the runner name (decisions.md
        // *The UI never says "your" or "mine"*: name the thing), OWN RUNS while no name is known.
        private const string OwnRunsWord = "OWN RUNS";
        private readonly string[] FilterNames = { "TOP TIMES", "RECENT", OwnRunsWord };
        private readonly GUIContent[] FilterWords = { new GUIContent("TOP TIMES"), new GUIContent("RECENT"), new GUIContent(OwnRunsWord) };
        private static readonly string[] FilterViews = { CategoryBoard.Top, CategoryBoard.Recent, CategoryBoard.Mine };
        private string _ownNameFor, _ownNameUpper = "";
        private float _ownNameAt;

        // The runner name, read once a second (it changes in Settings > General); the filter and the
        // runner's own board row take it in capitals.
        private void SyncOwnName()
        {
            if (Time.unscaledTime < _ownNameAt) return;
            _ownNameAt = Time.unscaledTime + 1f;
            string n = _timer != null ? _timer.RunnerNameNow() ?? "" : "";
            if (string.Equals(n, _ownNameFor)) return;
            _ownNameFor = n;
            _ownNameUpper = n.ToUpperInvariant();
            string word = _ownNameUpper.Length > 0 ? _ownNameUpper : OwnRunsWord;
            FilterNames[2] = word;
            FilterWords[2].text = word;
            _filterK = -1f; _mHeadK = -1f;
            _rowsFor = null; _mRowsFor = null;   // the own row's name
        }

        // The runner's own row on a board: its name as the board has it, else the runner name.
        private string OwnRowName(CategoryRun r)
        {
            string n = r != null && !string.IsNullOrEmpty(r.Name) ? r.Name.ToUpperInvariant() : _ownNameUpper;
            return n.Length > 0 ? n : "LOCAL";
        }
        private int _ageMin = -1;
        private string _ageS = "";

        private int Decimals { get { return _timer != null ? _timer.DeltaPlaces : 2; } }

        private void SyncRows(BoardState b)
        {
            int dec = Decimals;
            double you = YourSeconds(b);
            if (ReferenceEquals(_rowsFor, b) && _rowsVersion == b.Version && _rowsDec == dec && _rowsYou.Equals(you)) return;   // Equals: NaN is NaN
            _rowsFor = b; _rowsVersion = b.Version; _rowsDec = dec; _rowsYou = you;
            CategoryBoardData d = b.Data;
            int n = d != null ? d.Runs.Count : 0;
            _rankS = new string[n]; _nameS = new string[n]; _timeS = new string[n]; _deltaS = new string[n]; _deltaCol = new int[n];
            _yourIdx = -1;
            CategoryRun youRun = YouOf(b);
            for (int i = 0; i < n; i++)
            {
                CategoryRun r = d.Runs[i];
                bool isYou = RunsBoard.IsOwnRun(youRun, r, _ownId);
                if (isYou && _yourIdx < 0) _yourIdx = i;
                _rankS[i] = b.View == CategoryBoard.Mine ? "" : r.Rank > 0 ? r.Rank.ToString() : "";
                _nameS[i] = b.View == CategoryBoard.Mine ? OwnRowName(r) + " · " + (r.SetDay.Length >= 10 ? r.SetDay.Substring(5) : r.SetDay) : isYou ? OwnRowName(r) : (r.Name ?? "").ToUpperInvariant();
                _timeS[i] = RunsBoard.Time(r.TimerMs);
                if (isYou || double.IsNaN(you)) { _deltaS[i] = ""; _deltaCol[i] = CGrey; }
                else
                {
                    double dl = r.TimerMs / 1000.0 - you;
                    _deltaS[i] = RunsBoard.Delta(dl, dec);
                    int sg = RunsBoard.Sign(dl, dec);
                    _deltaCol[i] = sg < 0 ? CGreen : sg > 0 ? CRed : CGrey;
                }
            }
            _asideS = youRun != null ? OwnRowName(youRun) + " " + (youRun.Rank > 0 ? "#" + youRun.Rank + " · " : "") + RunsBoard.Time(youRun.TimerMs) : "";
            _linkS = d != null && d.Runners > 0 ? RunsBoard.LinkText(b.View, d.Runners) : "";
            _linkW = -1f;
        }

        // Your best on THIS board, seconds (RunsBoard.YourSeconds): your run on it; the local best
        // only on a board of every difficulty (local attempts do not record one); NaN when neither.
        private double YourSeconds(BoardState b)
        {
            double local = double.NaN;
            OwnRunData own = OwnRuns(b.CategoryId);
            if (own != null && own.Any && !float.IsNaN(own.Best)) local = own.Best;
            return RunsBoard.YourSeconds(YouOf(b), b.Difficulty, local);
        }

        private float DrawBoard(float x, float y, float w, float viewH, BoardState b, RunCategory cat, string diff)
        {
            SyncRows(b);
            WinPx.BeginGroup(new Rect(x, 0f, w, 100000f));   // local x: the rest draws from 0

            T(0, y, 90f, 30f, "BOARD", 20, TextAnchor.MiddleLeft, CAccent);
            if (_asideS.Length > 0) T(96f, y, w - 96f, 30f, _asideS, 13, TextAnchor.MiddleLeft, CGrey);
            y += 34f;

            // filters, and at the right the board's website link
            if (_filterK != WinPx.K)
            {
                _filterK = WinPx.K;
                for (int i = 0; i < 3; i++) _filterW[i] = WidthOf(FilterNames[i], St(13, TextAnchor.MiddleLeft, CWhite)) + 2f;
                _linkW = -1f;
            }
            float fx = 0f;
            for (int i = 0; i < 3; i++)
            {
                bool sel = _view == FilterViews[i];
                Rect r = new Rect(fx, y, _filterW[i], 22f);
                T(fx, y, _filterW[i], 20f, FilterNames[i], 13, TextAnchor.MiddleLeft, sel ? CWhite : Hover(r) ? CHover : CGrey);
                if (sel && Repaint) Fill(new Rect(fx, y + 20f, _filterW[i], 2f), UiKit.Accent);
                if (Click(r) && !sel) SetView(FilterViews[i], cat);
                fx += _filterW[i] + 20f;
            }
            float filtersEnd = fx;
            if (_linkS.Length > 0)
            {
                if (_linkW < 0f) _linkW = WidthOf(_linkS, St(12, TextAnchor.MiddleRight, CDim)) + 2f;
                float total = _linkW + 16f;   // the text, then the arrow drawn from pixels (the font's glyph is a speck)
                float lx = w - total;
                float ly = y;
                if (lx < filtersEnd) { lx = Mathf.Max(0f, w - total); ly = y + 24f; }
                Rect lr = new Rect(lx, ly, total, 20f);
                bool lhot = Hover(lr);
                // the link stays: the browser opening is the answer (T-1068)
                T(lx, ly, _linkW, 20f, _linkS, 12, TextAnchor.MiddleRight, lhot ? CHover : CAct);
                if (Repaint) ArrowUpRight(lx + _linkW + 5f, ly + 5f, Col(lhot ? CHover : CAct));
                if (Click(lr)) OpenBoardPage(b, cat, diff);
                if (ly > y) y += 24f;
            }
            y += 28f;

            CategoryBoardData d = b.Data;
            int n = d != null ? d.Runs.Count : 0;
            if (n > 0)
            {
                T(0, y, 46f, 20f, "#", 11, TextAnchor.MiddleLeft, CGrey);
                T(46f, y, w - 46f - 200f, 20f, "RUNNER", 11, TextAnchor.MiddleLeft, CGrey);
                T(w - 200f, y, 110f, 20f, "TIME", 11, TextAnchor.MiddleRight, CGrey);
                T(w - 90f, y, 90f, 20f, "VS PB", 11, TextAnchor.MiddleRight, CGrey);
                y += 22f;

                float listH = Mathf.Clamp(viewH - y - 120f, 160f, 420f);
                float contentH = n * RowH;
                if (contentH < listH) listH = contentH;
                bool listScrolls = contentH > listH;
                float rw = listScrolls ? w - 18f : w;
                if (Repaint) Fill(new Rect(0, y, w, MenuRows.Px), Faint);
                _listScroll = WinPx.BeginScrollView(new Rect(0, y, w, listH), _listScroll, new Rect(0, 0, rw, contentH));
                int first = Mathf.Max(0, (int)(_listScroll.y / RowH));
                int last = Mathf.Min(n - 1, (int)((_listScroll.y + listH) / RowH));
                for (int i = first; i <= last; i++)
                    DrawRow(0f, i * RowH, rw, i, d.Runs[i], b);
                WinPx.EndScrollView();
                if (Repaint) Fill(new Rect(0, y + listH, w, MenuRows.Px), Faint);
                y += listH;

                CategoryRun youRun = YouOf(b);
                bool pin = b.View == CategoryBoard.Top && RunsBoard.Pinned(_yourIdx, youRun != null, first, last);
                if (pin && youRun != null)
                {
                    DrawPinned(0f, y + 2f, w, youRun, b);
                    y += RowH + 4f;
                }
            }
            y += 6f;
            y = DrawBoardStatus(y, w, b, d);
            WinPx.EndGroup();
            return y;
        }

        // A 9-unit arrow pointing up and right, at the text's cap height.
        private static void ArrowUpRight(float x, float y, Color c)
        {
            Icons.Draw(IconKind.ArrowUpRight, x + 4.5f, y + 4.5f, 10f, c);   // rasterised at device pixels (T-0593)
        }

        private void DrawRow(float x, float y, float w, int i, CategoryRun r, BoardState b)
        {
            bool sel = r == _pickedRun;
            bool own = IsYouRow(b, r);
            Rect row = new Rect(x, y, w, RowH);
            bool hot = Hover(row);
            if (Repaint)
            {
                if (own) Fill(row, new Color(0.89f, 0.76f, 0f, 0.10f));
                if (sel) { Fill(row, new Color(1f, 1f, 1f, 0.09f)); Fill(new Rect(x, y + 2f, 3f, RowH - 4f), UiKit.Accent); }
            }
            int rc = r.Rank == 1 ? CGold : r.Rank == 2 ? CSilver : r.Rank == 3 ? CBronze : CGrey;
            T(x + 8f, y, 38f, RowH, _rankS[i], 14, TextAnchor.MiddleLeft, rc);
            T(x + 46f, y, w - 46f - 200f, RowH, _nameS[i], 14, TextAnchor.MiddleLeft, hot ? CHover : CWhite);
            if (r.Src) DrawSrcTag(x + 46f + Mathf.Min(WidthOf(_nameS[i], St(14, TextAnchor.MiddleLeft, CWhite)), w - 46f - 200f - SrcTagW() - SrcTagGap) + SrcTagGap, y, RowH);
            T(x + w - 200f, y, 110f, RowH, _timeS[i], 14, TextAnchor.MiddleRight, hot ? CHover : CWhite);
            T(x + w - 90f, y, 82f, RowH, _deltaS[i], 13, TextAnchor.MiddleRight, _deltaCol[i]);
            if (Click(row)) ClickRun(r, sel, b);
        }

        private bool IsYouRow(BoardState b, CategoryRun r)
        {
            return RunsBoard.IsOwnRun(YouOf(b), r, _ownId);
        }

        private string _pinTime = "", _pinFor = "", _pinName = "";

        private void DrawPinned(float x, float y, float w, CategoryRun you, BoardState b)
        {
            Rect row = new Rect(x, y, w, RowH);
            bool sel = you == _pickedRun;
            bool hot = Hover(row);
            if (Repaint)
            {
                Fill(row, new Color(0.89f, 0.76f, 0f, 0.10f));
                if (sel) Fill(new Rect(x, y + 2f, 3f, RowH - 4f), UiKit.Accent);
            }
            if (_pinFor != you.AttemptId) { _pinFor = you.AttemptId; _pinTime = RunsBoard.Time(you.TimerMs); _pinName = OwnRowName(you); }
            T(x + 8f, y, 38f, RowH, you.Rank > 0 ? you.Rank.ToString() : "", 14, TextAnchor.MiddleLeft, CGrey);
            T(x + 46f, y, w - 46f - 200f, RowH, _pinName, 14, TextAnchor.MiddleLeft, hot ? CHover : CWhite);
            T(x + w - 200f, y, 110f, RowH, _pinTime, 14, TextAnchor.MiddleRight, hot ? CHover : CWhite);
            if (Click(row)) ClickRun(you, sel, b);
        }

        // The run the runner opened themselves since the tab came into view: a click on its row (also on the row that is
        // picked already), a notice's key, its own action. Only that ends a rejected run's notice (T-1034): the tab picks
        // a run by itself too, and shows by itself after Edit HUD.
        private string _openedId = "";

        private void ClickRun(CategoryRun r, bool picked, BoardState b)
        {
            _openedId = r.AttemptId;
            if (!picked) PickRun(r, b);
        }

        private void PickRun(CategoryRun r, BoardState b)
        {
            _pickedId = r.AttemptId;
            _pickMsg = "";
            _showTool = false;
            if (!SideBySide) _scrollPending = 3;
            Ctx.Log.LogInfo("Runs tab: board run picked - " + (r.Name ?? "") + ", " + RunsBoard.Time(r.TimerMs) + " (" + b.CategoryId + ").");
        }

        private void SetView(string view, RunCategory cat)
        {
            _view = view;
            _pickedId = "";
            _soughtSent = null;
            _pickMsg = "";
            _showTool = false;
            Ctx.Log.LogInfo("Runs tab: board filter - " + view + " (" + cat.Id + ").");
        }

        private void OpenBoardPage(BoardState b, RunCategory cat, string diff)
        {
            string site = _upload != null ? _upload.SiteUrl : null;
            if (string.IsNullOrEmpty(site)) return;
            string url = CategoryBoard.PageUrl(site, cat.Id, diff);
            Ctx.Log.LogInfo("Runs tab: website board opened - " + url + ".");
            try { Application.OpenURL(url); }
            catch (Exception ex) { Ctx.Log.LogWarning("Runs tab: website board not opened - " + ex.Message); }
        }

        private float DrawBoardStatus(float y, float w, BoardState b, CategoryBoardData d)
        {
            return DrawBoardStatus(y, w, b, d, false);
        }

        // emptyShown: the menu already says NO RUNS YET. up in the list, so it is not said again
        private float DrawBoardStatus(float y, float w, BoardState b, CategoryBoardData d, bool emptyShown)
        {
            string msg = null;
            int col = CGrey;
            bool offerCheck = false;
            if (b.NoSite) msg = "No website address.";
            else if (b.NeedsUploads) msg = "Needs sending on (Settings > GENERAL).";
            else if (d == null && b.Asking) msg = "Loading the board...";
            else if (d == null && b.Error.Length > 0) { msg = "BOARD NOT LOADED: " + b.Error + "."; col = CRed; offerCheck = true; }
            else if (d == null && b.NotAsked) { msg = "The board has not been checked yet."; offerCheck = true; }
            else if (d == null) msg = "Loading the board...";
            else if (b.Error.Length > 0) { msg = CheckFailed(b.Error, d.Runs.Count == 0 && !emptyShown); col = CRed; offerCheck = true; }
            else if (d.Runs.Count == 0) { msg = emptyShown ? null : "NO RUNS YET."; offerCheck = !_ctxRefresh(); }
            else if (!_ctxRefresh()) offerCheck = true;
            if (msg != null)
            {
                float h = UiText.Height(w, MsgContent(msg), UiText.Plain);
                if (col == CRed) UiText.Draw(0, y, w, MsgContent(msg), St12Red()); else DimText(0, y, w, MsgContent(msg));
                y += h + 2f;
            }
            if (offerCheck)
            {
                string t = b.Asking ? "CHECKING..." : "CHECK NOW";
                if (Link(0, y, 110f, 20f, t, 12, TextAnchor.MiddleLeft, b.Asking ? CGrey : CAct) && !b.Asking) Boards.CheckNow(b);
                if (d != null && !b.Asking)
                {
                    int mins = (int)((Time.unscaledTime - b.FetchedAt) / 60f);
                    if (mins != _ageMin) { _ageMin = mins; _ageS = mins <= 0 ? "checked a moment ago" : "checked " + mins + " min ago"; }
                    T(116f, y, w - 116f, 20f, _ageS, 11, TextAnchor.MiddleLeft, CGrey);
                }
                y += CheckRowH;
            }
            else if (d == null) y += CheckRowH;   // the Check now row's place: it comes and goes with the board's state, nothing moves
            return y;
        }

        // The board stays as last read, so its age under this line is that read's.
        private string _failedS = "", _failedFor;
        private bool _failedEmpty;
        private string CheckFailed(string error, bool sayEmpty)
        {
            if (!ReferenceEquals(error, _failedFor) || sayEmpty != _failedEmpty)
            {
                _failedFor = error; _failedEmpty = sayEmpty;
                _failedS = RunsBoard.CheckFailed(error, sayEmpty);
            }
            return _failedS;
        }

        private bool _ctxRefresh() { return Ctx.Network.Refresh.Value; }

        private readonly GUIContent _msg = new GUIContent("");
        private GUIContent MsgContent(string s) { if (!string.Equals(_msg.text, s)) _msg.text = s; return _msg; }

        // ------------------------------------------------------------------
        // the picked run
        // ------------------------------------------------------------------

        private sealed class PickedView
        {
            public BoardState Board; public int Version, Dec; public string RunId;
            public Reference Kind; public BoardComparison Cmp; public OwnRunData Own;
            public bool IsOwn, Best, ForSrc;
            public string Head, Aside, Big, Meta1, Meta2, Meta3, Vs;
            public int Meta2Col;
            public string[] ColHead;
            public string[] Name;
            public string[][] Cell;
            public int[][] CellCol;
            public float[] Bar;
            public bool HasSplitRows;
            public float M1W = -1f, M2W = -1f, MK = -1f;
            public float[] ColW;
        }

        private PickedView _pv;
        private string _pickMsg = "";
        private string _raceFor = "", _raceNote = "";

        private float DrawPicked(float x, float y, float w, BoardState b, RunCategory cat)
        {
            WinPx.BeginGroup(new Rect(x, 0f, w, 100000f));
            CategoryRun run = _pickedRun;
            if (run == null)
            {
                T(0, y, w, 30f, "PICKED RUN", 20, TextAnchor.MiddleLeft, CAccent);
                y += 34f;
                string t = b.Data == null ? "The runs appear here once the board loads." : "No run to show yet. Pick a run on the board.";
                y += DimText(0, y, w, t);
                WinPx.EndGroup();
                return y;
            }
            CategoryRun ranked = null;   // a speedrun.com row whose tool run is shown (SHOW TOOL RUN)
            if (run.Src)
            {
                if (!_showTool || run.Tool == null) { y = DrawSrcPickedLegacy(y, w, run); WinPx.EndGroup(); return y; }
                ranked = run;
                run = run.Tool;
            }
            OwnRunData own = OwnRuns(cat.Id);
            PickedView v = BuildPicked(b, run, own, ranked != null);
            if (ranked != null) { v.Head = "RUN"; v.Aside = ToolRunTitle; }
            if (v.MK != WinPx.K)
            {
                v.MK = WinPx.K;
                v.M1W = v.Meta1.Length > 0 ? WidthOf(v.Meta1, St(13, TextAnchor.MiddleLeft, CWhite)) : 0f;
                v.M2W = v.Meta2.Length > 0 ? WidthOf(v.Meta2, St(13, TextAnchor.MiddleLeft, CWhite)) : 0f;
                // each numeric column as wide as its head needs (a head is never cut)
                GUIStyle hs = St(11, TextAnchor.MiddleRight, CGrey);
                float baseW = v.IsOwn ? 82f : 84f;
                v.ColW = new float[v.ColHead.Length - 1];
                for (int c = 0; c < v.ColW.Length; c++)
                    v.ColW[c] = Mathf.Max(baseW, Mathf.Min(160f, WidthOf(v.ColHead[c + 1], hs)) + 8f);
            }

            float hw = WidthOf(v.Head, St(20, TextAnchor.MiddleLeft, CAccent));
            T(0, y, hw + 4f, 30f, v.Head, 20, TextAnchor.MiddleLeft, CAccent);
            if (v.Aside.Length > 0) T(hw + 14f, y, Mathf.Max(0f, w - hw - 14f), 30f, v.Aside, 13, TextAnchor.MiddleLeft, CGrey);
            y += 34f;
            T(0, y, w, 34f, v.Big, 26, TextAnchor.MiddleLeft, CWhite);
            y += 36f;
            float mx = 0f;
            if (v.Meta1.Length > 0) { T(0, y, v.M1W + 2f, 20f, v.Meta1, 13, TextAnchor.MiddleLeft, CWhite); mx = v.M1W + 6f; }
            if (v.Meta2.Length > 0) { T(mx, y, v.M2W + 2f, 20f, v.Meta2, 13, TextAnchor.MiddleLeft, v.Meta2Col); mx += v.M2W + 2f; }
            T(mx, y, Mathf.Max(0f, w - mx), 20f, v.Meta3, 13, TextAnchor.MiddleLeft, CGrey);
            y += 28f;

            y = DrawTable(y, w, v);
            y += 10f;

            // Compare / Watch
            bool cmpLocked = _timer != null && _timer.ComparisonLocked;
            bool comparing = _timer != null && _timer.BoardComparisonNow != null && _timer.BoardComparisonNow.AttemptId == run.AttemptId;
            float ax = 0f;
            if (!v.IsOwn)
            {
                string cl = comparing ? "COMPARING" : "COMPARE";
                float cwid = WidthOf(cl, St(15, TextAnchor.MiddleLeft, CWhite)) + 4f;
                bool was = GUI.enabled;
                GUI.enabled = was && !cmpLocked;
                if (Link(ax, y, cwid, 24f, cl, 15, TextAnchor.MiddleLeft, cmpLocked ? CGrey : CAct)) ToggleCompare(run, comparing);
                GUI.enabled = was;
                ax += cwid + 26f;
            }
            float ww = WidthOf("WATCH", St(15, TextAnchor.MiddleLeft, CWhite)) + 4f;
            bool wasW = GUI.enabled;
            GUI.enabled = wasW && !cmpLocked;
            bool watch = Link(ax, y, ww, 24f, "WATCH", 15, TextAnchor.MiddleLeft, CGrey);
            GUI.enabled = wasW;
            if (watch)
            {
                _pickMsg = "Watch is not in this version yet.";
                Ctx.Log.LogInfo("Runs tab: Watch clicked - not available yet.");
            }
            ax += ww + 26f;
            if (ranked != null) SrcAction(ref ax, y, 15, ShowRankedLabel, ranked, false);
            else if (run.SrcUrl.Length > 0) SrcAction(ref ax, y, 15, SrcLinkLabel, run, true);
            y += 28f;
            string note = _pickMsg;   // the locked note stands once, under Compare to
            if (note.Length == 0 && comparing && !cmpLocked)
            {
                if (_raceFor != run.AttemptId) { _raceFor = run.AttemptId; _raceNote = "The next run races " + (run.Name ?? "").ToUpperInvariant() + "."; }
                note = _raceNote;
            }
            // one reserved row: a note appearing, changing or going moves nothing
            float noteH = note.Length > 0 ? DimText(0, y, w, note) + 2f : 0f;
            y += Mathf.Max(MsgRowH, noteH);
            WinPx.EndGroup();
            return y;
        }

        // The old window's picked speedrun.com row: as the menu's (DrawMenuSrcPicked), in this layout's lines.
        private float DrawSrcPickedLegacy(float y, float w, CategoryRun run)
        {
            SrcPane p = SrcPaneOf(run);
            if (p.K != WinPx.K)
            {
                p.K = WinPx.K;
                p.H1W = WidthOf(p.Head1.Length > 0 ? p.Head1 : "RUN", St(20, TextAnchor.MiddleLeft, CAccent));
                p.TimeW = WidthOf(p.Time, St(13, TextAnchor.MiddleLeft, CWhite));
                p.ToolLabelW = WidthOf(BestWithToolLabel, St(13, TextAnchor.MiddleLeft, CGrey));
            }
            T(0, y, p.H1W + 4f, 30f, p.Head1.Length > 0 ? p.Head1 : "RUN", 20, TextAnchor.MiddleLeft, CAccent);
            T(p.H1W + 14f, y, Mathf.Max(0f, w - p.H1W - 14f), 30f, p.Aside, 13, TextAnchor.MiddleLeft, CGrey);
            y += 34f;
            T(0, y, w, 34f, p.Name, 26, TextAnchor.MiddleLeft, CWhite);
            y += 36f;
            T(0, y, p.TimeW + 2f, 20f, p.Time, 13, TextAnchor.MiddleLeft, CWhite);
            T(p.TimeW + 10f, y, Mathf.Max(0f, w - p.TimeW - 10f), 20f, FinalTimeOnly, 11, TextAnchor.MiddleLeft, CGrey);
            y += 28f;
            if (p.ToolTime.Length > 0)
            {
                T(0, y, p.ToolLabelW + 4f, 20f, BestWithToolLabel, 13, TextAnchor.MiddleLeft, CGrey);
                T(p.ToolLabelW + 12f, y, Mathf.Max(0f, w - p.ToolLabelW - 12f), 20f, p.ToolTime, 13, TextAnchor.MiddleLeft, CWhite);
                y += 28f;
            }
            float ax = 0f;
            SrcAction(ref ax, y, 15, OpenSrcLabel, run, true);
            if (run.Tool != null) SrcAction(ref ax, y, 15, ShowToolLabel, run, false);
            y += 28f;
            float noteH = _pickMsg.Length > 0 ? DimText(0, y, w, _pickMsg) + 2f : 0f;
            return y + Mathf.Max(MsgRowH, noteH);
        }

        private void ToggleCompare(CategoryRun run, bool comparing)
        {
            // Compare to is the one truth: COMPARING only while it is this run; a click on it goes back to your own pick.
            if (comparing)
            {
                Reference back = _timer.PreviousOwnKind;
                if (!CompareToOwn(back)) _pickMsg = "Compare and Watch: after this run.";
                return;
            }
            _pickMsg = "";
            if (!CompareToBoardRun(run)) _pickMsg = "Compare and Watch: after this run.";
        }

        private static double[] ToCum(float[] a, int rows)
        {
            double[] c = new double[rows];
            for (int i = 0; i < rows; i++)
                c[i] = a != null && i < a.Length && !float.IsNaN(a[i]) && a[i] > 0f ? a[i] : double.NaN;
            return c;
        }

        private static int Sgn(double d) { return double.IsNaN(d) ? 0 : d < 0 ? -1 : d > 0 ? 1 : 0; }

        private static string Tm(double s)
        {
            return double.IsNaN(s) ? "-" : RunsBoard.Time(s);
        }

        private string SplitLabel(int i)
        {
            if (_timer != null && _timer.Segment != null && _timer.LoadedSegmentId == OwnRunData.SegmentId(_board.CategoryId)) return _timer.Segment.SplitName(i).ToUpperInvariant();
            return "SPLIT " + (i + 1);
        }

        private PickedView BuildPicked(BoardState b, CategoryRun run, OwnRunData own, bool forSrc)
        {
            int dec = Decimals;
            Reference kind = _timer != null ? _timer.ReferenceKind : Reference.Best;
            BoardComparison bc = _timer != null ? _timer.BoardComparisonNow : null;
            PickedView v = _pv;
            if (v != null && ReferenceEquals(v.Board, b) && v.Version == b.Version && v.Dec == dec && v.RunId == run.AttemptId
                && v.Kind == kind && ReferenceEquals(v.Cmp, bc) && ReferenceEquals(v.Own, own) && v.ForSrc == forSrc) return v;

            v = new PickedView { Board = b, Version = b.Version, Dec = dec, RunId = run.AttemptId, Kind = kind, Cmp = bc, Own = own, ForSrc = forSrc };
            _pv = v;
            bool isOwn = IsOwn(b, run);
            v.IsOwn = isOwn;
            int rows = own != null ? Math.Max(1, own.Rows) : 1;
            double[] cum = RunsBoard.Cumulative(run.SplitsMs, run.TimerMs, rows);
            double[] seg = RunsBoard.Segments(cum);
            string day = run.SetDay;
            int last = rows - 1;
            v.HasSplitRows = rows > 1;
            int nrows = rows;   // rows 0..rows-2 are splits, the last is TOTAL
            v.Name = new string[nrows];
            v.Cell = new string[nrows][];
            v.CellCol = new int[nrows][];
            v.Bar = new float[nrows];
            for (int i = 0; i < nrows; i++) v.Name[i] = i == last ? "TOTAL" : SplitLabel(i);

            if (!isOwn)
            {
                // against YOUR splits on THIS board: your run on it; the local best only on a board
                // of every difficulty (the attempts record none); else none - never another difficulty's
                double[] you;
                CategoryRun yr = YouOf(b);
                if (yr != null) you = RunsBoard.Cumulative(yr.SplitsMs, yr.TimerMs, rows);
                else if (b.Difficulty.Length == 0 && own != null && own.Any) you = RunsBoard.Cumulative(own.BestSplits, own.Best, rows);
                else { you = new double[rows]; for (int i = 0; i < rows; i++) you[i] = double.NaN; }
                double[] ys = RunsBoard.Segments(you);
                double[] deltas = new double[rows];
                for (int i = 0; i < rows; i++) deltas[i] = i == last && rows > 1 ? cum[last] - you[last] : seg[i] - ys[i];
                double scale = RunsBoard.BarScale(deltas);
                v.ColHead = new[] { "SPLIT", "PB", "THEM", "SEGMENT" };
                for (int i = 0; i < rows; i++)
                {
                    v.Cell[i] = new[] { Tm(you[i]), Tm(cum[i]), RunsBoard.Delta(deltas[i], dec) };
                    int sg = RunsBoard.Sign(deltas[i], dec);
                    v.CellCol[i] = new[] { CWhite, CWhite, double.IsNaN(deltas[i]) ? CGrey : sg < 0 ? CGreen : sg > 0 ? CRed : CGrey };
                    v.Bar[i] = i == last && rows > 1 ? 0f : (float)(Sgn(deltas[i]) * RunsBoard.Bar(deltas[i], scale));
                }
                double meTotal = you[last];
                v.Head = run.Rank > 0 ? "#" + run.Rank : "RUN";
                v.Aside = day + (run.RankWhenSet > 0 ? " · " + RunsBoard.RankWhenSet(0, run.RankWhenSet).ToUpperInvariant() : "");
                v.Big = (run.Name ?? "").ToUpperInvariant();
                v.Meta1 = RunsBoard.Time(run.TimerMs);
                if (!double.IsNaN(meTotal))
                {
                    double dl = run.TimerMs / 1000.0 - meTotal;
                    v.Meta2 = " · " + RunsBoard.Delta(dl, dec);
                    v.Meta2Col = RunsBoard.Sign(dl, dec) < 0 ? CGreen : RunsBoard.Sign(dl, dec) > 0 ? CRed : CGrey;
                    v.Meta3 = " vs PB";
                }
                else { v.Meta2 = ""; v.Meta3 = " · no PB here yet"; }
                return v;
            }

            // your own run, against the Compare to pick
            double[] cmp = CompareCumulative(own, bc, kind, rows);
            double[] cs = RunsBoard.Segments(cmp);
            double[] bs = own != null ? RunsBoard.Segments(ToCum(own.BestSegmentSplits, rows)) : RunsBoard.Segments(ToCum(null, rows));
            double[] dd = new double[rows];
            for (int i = 0; i < rows; i++) dd[i] = i == last && rows > 1 ? cum[last] - cmp[last] : seg[i] - cs[i];
            double sc2 = RunsBoard.BarScale(dd);
            string cname = CmpWord(kind, bc);
            v.Vs = kind == Reference.Board ? "VS " + cname : RunsBoard.CompareHead(kind, null);
            v.ColHead = new[] { "SPLIT", "TIME", "SEGMENT", "BEST SEG", v.Vs };
            double sob = own != null && !float.IsNaN(own.SumOfBest) ? own.SumOfBest : double.NaN;
            for (int i = 0; i < rows; i++)
            {
                bool tot = i == last;
                bool gold = !tot && !double.IsNaN(seg[i]) && !double.IsNaN(bs[i]) && Math.Abs(seg[i] - bs[i]) < 0.0005;
                int sg = RunsBoard.Sign(dd[i], dec);
                v.Cell[i] = new[] { Tm(cum[i]), tot && rows > 1 ? "" : Tm(seg[i]), tot ? Tm(sob) : Tm(bs[i]), RunsBoard.Delta(dd[i], dec) };
                v.CellCol[i] = new[] { CWhite, gold ? CGold : CWhite, CGrey, double.IsNaN(dd[i]) ? CGrey : sg < 0 ? CGreen : sg > 0 ? CRed : CGrey };
                v.Bar[i] = tot && rows > 1 ? 0f : (float)(Sgn(dd[i]) * RunsBoard.Bar(dd[i], sc2));
            }
            CategoryRun yb = YouOf(b);
            bool best = yb != null && run.AttemptId == yb.AttemptId;
            v.Best = best;
            v.Head = best ? "PB" : "THIS RUN";
            v.Aside = day + (best ? " · " + RunsBoard.RankWhenSet(run.Rank, run.RankWhenSet).ToUpperInvariant() : "");
            v.Big = RunsBoard.Time(run.TimerMs);
            v.Meta1 = "";
            double dt = cum[last] - cmp[last];
            if (double.IsNaN(dt)) { v.Meta2 = ""; v.Meta3 = best ? "personal best" : ""; }
            else
            {
                v.Meta2 = RunsBoard.Delta(dt, dec);
                v.Meta2Col = RunsBoard.Sign(dt, dec) < 0 ? CGreen : RunsBoard.Sign(dt, dec) > 0 ? CRed : CGrey;
                v.Meta3 = " vs " + cname + (best ? " · personal best" : "");
            }
            return v;
        }

        private double[] CompareCumulative(OwnRunData own, BoardComparison bc, Reference kind, int rows)
        {
            float[] a = null;
            if (kind == Reference.Board && bc != null) a = bc.Splits(rows);
            else if (own != null)
            {
                switch (kind)
                {
                    case Reference.Last: a = own.LastSplits; break;
                    case Reference.Average: a = own.AverageSplits; break;
                    case Reference.BestSegments: a = own.BestSegmentSplits; break;
                    default: a = own.BestSplits; break;
                }
            }
            return ToCum(a, rows);
        }

        // The table: names on the left, the numbers right-aligned, the bar last; TOTAL under a line.
        private float DrawTable(float y, float w, PickedView v)
        {
            int nc = v.ColHead.Length - 1;      // numeric columns
            float[] cw = v.ColW;
            float numTotal = 0f;
            for (int c = 0; c < nc; c++) numTotal += cw[c];
            float barW = v.IsOwn ? 70f : 84f;
            float nameW = Mathf.Max(70f, w - numTotal - barW);
            string[] heads = v.ColHead;
            T(0, y, nameW, 20f, heads[0], 11, TextAnchor.MiddleLeft, CGrey);
            float cx = nameW;
            for (int c = 0; c < nc; c++) { T(cx, y, cw[c] - 6f, 20f, heads[c + 1], 11, TextAnchor.MiddleRight, CGrey); cx += cw[c]; }
            y += 24f;
            int n = v.Name.Length;
            for (int i = 0; i < n; i++)
            {
                bool tot = i == n - 1;
                if (tot && Repaint) Fill(new Rect(0, y, w, MenuRows.Px), Faint);
                T(0, y, nameW, 26f, v.Name[i], 14, TextAnchor.MiddleLeft, CWhite);
                cx = nameW;
                for (int c = 0; c < nc; c++) { T(cx, y, cw[c] - 6f, 26f, v.Cell[i][c], 14, TextAnchor.MiddleRight, v.CellCol[i][c]); cx += cw[c]; }
                float bx = nameW + numTotal + 12f, bw = barW - 16f;
                if (Repaint && bw > 10f && !(tot && n > 1))
                {
                    Fill(new Rect(bx + bw * 0.5f, y + 4f, MenuRows.Px, 18f), Faint);
                    float s = v.Bar[i];
                    if (s != 0f)
                    {
                        float half = bw * 0.5f * Mathf.Abs(s);
                        Fill(s < 0f ? new Rect(bx + bw * 0.5f - half, y + 8f, half, 10f) : new Rect(bx + bw * 0.5f, y + 8f, half, 10f),
                             Col(s < 0f ? CGreen : CRed));
                    }
                }
                y += 28f;
            }
            // its own row, always there: "Reading the saved runs..." / the read failing come and go in it
            string own = OwnLoading ? "Reading the saved runs..." : OwnFailed(_board.CategoryId) ? "Saved runs not loaded." : "";
            if (own.Length > 0) T(0, y, w, MsgRowH, own, 12, TextAnchor.MiddleLeft, OwnLoading ? CDim : CRed);
            return y + MsgRowH;
        }

        // The send switches and the held problem reports are Settings > GENERAL's (T-0748, T-0782).

        // ------------------------------------------------------------------
        // speedrun.com rows (T-0639, docs/mocks/T-0639.html rev 3; decisions.md
        // *speedrun.com rows on a board*): a grey SRC tag after the name on the
        // board, the final time only when picked, the runner's tool run one
        // click away. Each fact once and short (docs/ux.md 23b).
        // ------------------------------------------------------------------

        private const string SrcTag = "SRC", FinalTimeOnly = "FINAL TIME ONLY", BestWithToolLabel = "BEST WITH THE TOOL";
        private const string OpenSrcLabel = "OPEN ON SPEEDRUN.COM", SrcLinkLabel = "SPEEDRUN.COM";
        private const string ShowToolLabel = "SHOW TOOL RUN", ShowRankedLabel = "SHOW RANKED RUN";
        private const string ToolRunTitle = "BEST WITH THE TOOL · NOT THE RANKED TIME";
        private const float SrcTagGap = 8f;

        /// The picked speedrun.com row shows its runner's tool run (SHOW TOOL RUN) instead of the ranked time.
        private bool _showTool;

        private float _srcTagW = -1f, _srcTagK = -1f;
        private float SrcTagW()
        {
            if (_srcTagK != WinPx.K) { _srcTagK = WinPx.K; _srcTagW = WidthOf(SrcTag, St(11, TextAnchor.MiddleLeft, CGrey)) + 2f; }
            return _srcTagW;
        }

        private void DrawSrcTag(float x, float y, float h)
        {
            T(x, y + 1f, SrcTagW() + 2f, h, SrcTag, 11, TextAnchor.MiddleLeft, CGrey);
        }

        private sealed class SrcPane
        {
            public CategoryRun Run;
            public string Head1 = "", Name = "", Aside = "", Time = "", ToolTime = "";
            public float K = -1f, H1W, NameW, TimeW, ToolLabelW;
            public readonly GUIContent Band = new GUIContent(""), BandAside = new GUIContent("");
        }

        private SrcPane _srcPane;

        private SrcPane SrcPaneOf(CategoryRun run)
        {
            if (_srcPane != null && ReferenceEquals(_srcPane.Run, run)) return _srcPane;
            _srcPane = new SrcPane
            {
                Run = run,
                Head1 = run.Rank > 0 ? "#" + run.Rank : "",
                Name = (run.Name ?? "").ToUpperInvariant(),
                Aside = run.SrcDay,
                Time = RunsBoard.Time(run.TimerMs),
                ToolTime = run.Tool != null ? RunsBoard.Time(run.Tool.TimerMs) : "",
            };
            return _srcPane;
        }

        // One action of a speedrun.com row: open its page (with the up-right arrow), or swap the pane
        // between the ranked run and the tool run.
        private void SrcAction(ref float ax, float ay, int size, string label, CategoryRun run, bool open)
        {
            GUIStyle st = St(size, TextAnchor.MiddleLeft, CWhite);
            float lw = WidthOf(label, st) + 4f;
            float total = open ? lw + 14f : lw;
            Rect r = new Rect(ax, ay, total, 24f);
            bool hot = Hover(r);
            T(ax, ay, lw, 24f, label, size, TextAnchor.MiddleLeft, hot ? CHover : CAct);
            if (open && Repaint) ArrowUpRight(ax + lw + 2f, ay + 7f, hot ? Col(CHover) : Col(CAct));
            if (Click(r))
            {
                if (open) OpenSrc(run);
                else
                {
                    _showTool = !_showTool;
                    _pickMsg = "";
                    Ctx.Log.LogInfo("Runs tab: " + (_showTool ? "tool run" : "ranked run") + " shown - " + (run.Name ?? "") + ".");
                }
            }
            ax += total + 26f;
        }

        private void OpenSrc(CategoryRun run)
        {
            string url = run.SrcUrl ?? "";
            // only speedrun.com's own pages, whatever the board text says
            if (!CategoryBoard.IsSpeedrunCom(url))
            {
                _pickMsg = "No speedrun.com page for this run.";
                Ctx.Log.LogWarning("Runs tab: speedrun.com link refused - " + url + ".");
                return;
            }
            Ctx.Log.LogInfo("Runs tab: speedrun.com run opened - " + url + ".");
            _pickMsg = "";   // the browser opening is the answer (T-1068)
            try { Application.OpenURL(url); }
            catch (Exception ex) { Ctx.Log.LogWarning("Runs tab: speedrun.com run not opened - " + ex.Message); }
        }
    }
}
