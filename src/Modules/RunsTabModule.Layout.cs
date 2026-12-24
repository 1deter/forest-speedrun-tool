using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // What the run file's Runs tab is drawn with (the tab itself:
    // RunsTabModule.Menu and .Quick): its text styles and small drawing
    // helpers, the setup lists' items, the board's runs - whose is whose,
    // the pick, the filters, the status line - and the speedrun.com tag
    // and actions.
    //
    // Draw path: no LINQ, no per-frame string building.
    // ------------------------------------------------------------------
    public sealed partial class RunsTabModule
    {
        private const float Gap = 24f;        // between the board and the picked run

        // colours of St(): the indexes
        private const int CWhite = 0, CGrey = 1, CDim = 2, CHover = 3, CAccent = 4, CGreen = 5, CRed = 6, CGold = 7, CSilver = 8, CBronze = 9, CAct = 10;

        private readonly Dropdown _ddDiff = new Dropdown(), _ddSpawn = new Dropdown(), _ddCmp = new Dropdown();

        private string _view = CategoryBoard.Top;
        private string _pickedId = "";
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
        // the run setup's lists
        // ------------------------------------------------------------------

        private RunCategory _diffFor;
        private string[] _diffChoices;
        private DropdownItem[] _diffItems;

        private static string[] SpawnMarkers;
        private static DropdownItem[] _spawnItems;
        private static string _spawnSuggested;

        private DropdownItem[] _cmpItems;
        private BoardComparison _cmpItemsFor;

        private static readonly GUIContent LabDiff = new GUIContent("DIFFICULTY"), LabSpawn = new GUIContent("PLANE SPAWN"), LabCmp = new GUIContent("COMPARE TO");

        private string _cmpMsg = "";
        private float _cmpMsgUntil;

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

        private void SayCompare(string msg) { _cmpMsg = msg; _cmpMsgUntil = Time.unscaledTime + 4f; }

        private string StartNote(RunModeModule rm)
        {
            if (rm.StartBusy) return "Loading the new game...";
            return rm.StartBlockedReason;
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

        // ------------------------------------------------------------------
        // the board and the picked run
        // ------------------------------------------------------------------

        private BoardState _board;
        private CategoryRun _pickedRun;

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
            _mHeadK = -1f;
            _mRowsFor = null;   // the own row's name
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

        // Your best on THIS board, seconds (RunsBoard.YourSeconds): your run on it; the local best
        // only on a board of every difficulty (local attempts do not record one); NaN when neither.
        private double YourSeconds(BoardState b)
        {
            double local = double.NaN;
            OwnRunData own = OwnRuns(b.CategoryId);
            if (own != null && own.Any && !float.IsNaN(own.Best)) local = own.Best;
            return RunsBoard.YourSeconds(YouOf(b), b.Difficulty, local);
        }

        // A 9-unit arrow pointing up and right, at the text's cap height.
        private static void ArrowUpRight(float x, float y, Color c)
        {
            Icons.Draw(IconKind.ArrowUpRight, x + 4.5f, y + 4.5f, 10f, c);   // rasterised at device pixels (T-0593)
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

        private string _pickMsg = "";
        private string _raceFor = "", _raceNote = "";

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

        private static string Tm(double s)
        {
            return double.IsNaN(s) ? "-" : RunsBoard.Time(s);
        }

        private string SplitLabel(int i)
        {
            if (_timer != null && _timer.Segment != null && _timer.LoadedSegmentId == OwnRunData.SegmentId(_board.CategoryId)) return _timer.Segment.SplitName(i).ToUpperInvariant();
            return "SPLIT " + (i + 1);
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
            public float K = -1f, H1W, TimeW, ToolLabelW;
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
