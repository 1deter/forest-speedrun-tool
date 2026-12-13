using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The results panel after a run (maks's idea; docs/backlog.md *Run mode
    // and anti-splicing*). When a timed run finishes - a practice segment
    // or a run mode attempt - a panel shows the final time against the
    // previous PB and the chosen comparison, every split with its delta,
    // what it saved or lost and its gold, the best possible time with this
    // run's golds in, PB chance for the next run, the attempt count and
    // total playtime; in run mode also the last code, the report and the
    // receipt (its upload state follows the outbox) with the attempt page.
    //
    // - Built once at the finish (Data/RunResults); only the receipt line
    //   is rebuilt, in Tick, when the upload's state moves on.
    // - Closes with Close, its key (unbound), or when the next run's clock
    //   starts (ResetSplits); F5 hides it with the rest of the UI.
    // - Buttons only while the cursor is the runner's (the F2 window or the
    //   pause menu): with the game's locked cursor a click lands in the
    //   middle of the screen and would hit them. Dragged by its title in
    //   Edit HUD only (T-0317).
    // - [Splits] ResultsPanel turns it off; ResultsLoadTimeAlways shows the
    //   load-removed time after a load-free run too.
    // ------------------------------------------------------------------
    public sealed class RunResultsModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }
        public override string Id { get { return "runresults"; } }
        public override string DisplayName { get { return "Results panel"; } }

        private RunTimerModule _timer;
        private RunUploadModule _upload;

        // The results panel's name as an Edit HUD piece (snapping, T-0020).
        private const string ResultsPiece = "results";
        private const float EdgeGrab = 5f;   // its resize grab

        private UiScale HudUi { get { return Host.Hud.Settings.Scale(); } }

        private bool HudEditing
        {
            get { return Host != null && Host.Hud.Widgets != null && Host.Hud.Widgets.Editing; }
        }

        private const int ResCols = 5;   // name, time, delta, segment, saved / lost
        // Every split shows (author, 2026-10-10, T-0257); only a run with
        // more than the screen holds is cut: its first rows and the end.
        private int _resRowCap = int.MaxValue;
        private int _resMoreFor;
        private const float ResRowH = 18f;

        private ConfigEntry<bool> _resultsCfg, _resLoadAlways;
        private ConfigEntry<float> _resX, _resY, _resWidth;
        private ConfigEntry<int> _resDecimals;
        private int _resShownDecimals = 3;   // the open panel's, for its column width

        private bool _resultsOpen;
        private RunResult _result;
        private RunModeOutcome _resOutcome;
        private int _resUploadVersion = -1;
        private bool _resClickable;
        private float _nextResCheck;
        private int _resRows;

        private readonly GUIContent _resTitle = new GUIContent("");
        private readonly GUIContent _resHeadline = new GUIContent("");
        private readonly GUIContent _resVerdict = new GUIContent("");
        private readonly GUIContent _resCompare = new GUIContent("");
        private readonly GUIContent _resGolds = new GUIContent("");
        private readonly GUIContent _resLoads = new GUIContent("");
        private readonly GUIContent _resMore = new GUIContent("");
        private readonly GUIContent _resRunMode = new GUIContent("");
        private readonly GUIContent _resHint = new GUIContent(
            "ESC (pause menu) or F2 for the buttons. Closes when the next run starts.");
        private readonly GUIContent _resRunModeHint = new GUIContent(
            "ESC (pause menu) or F2 for the buttons. Closes when the next run starts; Restart on the run spot starts the next attempt.");
        private static readonly string[] ResLineLabels = { "Best possible time", "PB chance (next run)", "Attempts", "Total playtime" };
        private readonly GUIContent[] _resLineLabels = new GUIContent[ResLineLabels.Length];
        private readonly GUIContent[] _resLineValues = new GUIContent[ResLineLabels.Length];
        private static readonly GUIContent[] ResColTitles =
        {
            new GUIContent("Split"), new GUIContent("Time"), new GUIContent("Delta"), new GUIContent("Segment"), new GUIContent("Saved / lost")
        };
        private readonly List<GUIContent> _resCells = new List<GUIContent>();
        private SplitColour[] _resDeltaColour = new SplitColour[0];
        private int[] _resSavedLost = new int[0];   // -1 saved, 1 lost, 0 neither
        private bool[] _resGold = new bool[0];
        private string _resLink = "";

        private GUIStyle _resHeadStyle, _resHeadGold, _resGoldWrap, _resBad, _resWhen;
        // A run not valid (T-0740): NOT VALID, then each reason and when it came.
        private static readonly GUIContent NotValidText = new GUIContent(NotValidWords.NotValid);
        private readonly List<GUIContent> _resReasons = new List<GUIContent>();
        private readonly List<GUIContent> _resReasonsWhen = new List<GUIContent>();
        private static readonly Color ResBadRed = new Color(1f, 0.3f, 0.25f, 1f);

        // Dragging by the title in Edit HUD, as the splits panel is dragged.
        private bool _resDragging;
        private Vector2 _resDragOffset;
        private float _resDragX, _resDragY;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _timer = Host.Find<RunTimerModule>();
            if (_timer == null) throw new System.InvalidOperationException("no RunTimerModule (registered before this module)");
            _timer.Results = this;
            _upload = Host.Find<RunUploadModule>();
            ConfigFile c = ctx.Config;
            _resultsCfg = c.Bind("Splits", "ResultsPanel", true, "Show a results panel when a timed run finishes (practice or run mode).");
            _resX = c.Bind("Splits", "ResultsX", -1f, "Results panel position from the left, in pixels (-1 = centred).");
            _resY = c.Bind("Splits", "ResultsY", 120f, "Results panel position from the top, in pixels.");
            _resWidth = c.Bind("Splits", "ResultsWidth", 480f, "Results panel width in pixels.");
            HudWidgets profiles = Host.Hud.Widgets;   // the HUD profile (T-0019)
            profiles.RegisterProfileEntry(_resultsCfg, null);
            profiles.RegisterProfileEntry(_resX, null, ProfileUnit.X);
            profiles.RegisterProfileEntry(_resY, null, ProfileUnit.Y);
            profiles.RegisterProfileEntry(_resWidth, null, ProfileUnit.Size);
            // Its own choice (T-0253); it followed the splits' LRT column
            // before, so it starts from that.
            _resLoadAlways = c.Bind("Splits", "ResultsLoadTimeAlways", _timer.LrtColumnOn,
                "Results panel: show the load-removed time after a run with no loads too (a run with loads always shows it).");
            profiles.RegisterProfileEntry(_resLoadAlways, null);
            // Its own precision (T-0337, author 2026-10-14): 3 by default, as
            // a PB of 11.197 against 11.22 read "0.02 slower" at 2.
            _resDecimals = c.Bind("Splits", "ResultsDecimals", 3,
                "Results panel: decimal places for its times and deltas (0-3). The splits panel has its own.");
            profiles.RegisterProfileEntry(_resDecimals, null);
            for (int i = 0; i < ResLineLabels.Length; i++)
            {
                _resLineLabels[i] = new GUIContent(ResLineLabels[i]);
                _resLineValues[i] = new GUIContent("");
            }
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            map.Add("run.closeResults", KeyCode.None, "Close the results panel", CloseResultsKey);
        }

        public bool Open { get { return _resultsOpen; } }

        public void Close() { CloseResults(); }

        private void CloseResults()
        {
            _resultsOpen = false;
            _resDragging = false;
        }

        private void CloseResultsKey()
        {
            if (_resultsOpen) CloseResults();
        }

        // Not while the replay camera plays: the panel shows the watched run then.
        public bool Showing { get { return _resultsOpen && !_timer.ReplayCameraOn && _timer.Timing && _timer.Segment != null && _result != null; } }

        // --- built once, at the finish -------------------------------------------

        /// After FinishRun has saved the attempt and filled the last split:
        /// `_timer.Stats` are still the ones from before this run. `resumedFrom`:
        /// the checkpoint a practice run was resumed from (-1 = a whole run).
        public void Show(Attempt done, RunModeOutcome outcome, int resumedFrom)
        {
            if (_resultsCfg == null || !_resultsCfg.Value || _timer.Segment == null || _timer.Stats == null) return;
            int rows = _timer.SplitRows;
            if (rows == 0 || _timer.Times.Length != rows || _timer.Stats.Rows != rows) return;

            string[] names = new string[rows];
            for (int r = 0; r < rows; r++) names[r] = _timer.Segment.SplitName(r);
            float[] compare = _timer.ComparisonSplits();
            bool compareIsPb = ReferenceEquals(compare, _timer.Stats.PbSplits);
            // One precision for the whole panel (author, 2026-10-05: an 11.331 PB
            // "by 0.03 (was 11.37)" read wrong): its own setting (T-0337).
            int p = Mathf.Clamp(_resDecimals.Value, 0, 3);
            _resShownDecimals = p;
            bool practice = resumedFrom >= 0;
            _result = practice
                ? RunResults.BuildPractice(_timer.Stats, compare, compareIsPb, _timer.ComparisonName(), _timer.Times, names, resumedFrom, p, p)
                : RunResults.Build(_timer.Stats, compare, compareIsPb, _timer.ComparisonName(), _timer.Times, names, p, p);
            _resOutcome = outcome;
            _resReasons.Clear();
            _resReasonsWhen.Clear();
            if (outcome != null)
                for (int i = 0; i < outcome.Reasons.Count; i++)
                {
                    _resReasons.Add(new GUIContent(outcome.Reasons[i]));
                    _resReasonsWhen.Add(new GUIContent(i < outcome.ReasonsWhen.Count ? outcome.ReasonsWhen[i] : ""));
                }

            _resTitle.text = _timer.Segment.Name + (practice ? "  -  results from checkpoint " + (resumedFrom + 1) : "  -  results");
            _resHeadline.text = _result.Headline + (_result.NewPb ? "   NEW PB" : _result.Tied ? "   TIED PB" : "");
            _resVerdict.text = _result.Verdict;
            _resCompare.text = _result.CompareLine;
            _resGolds.text = _result.GoldLine;
            _result.LoadLine = RunResults.LoadLine(done.Duration, done.Loads, done.LoadTime, p, _resLoadAlways.Value);
            _resLoads.text = _result.LoadLine;

            // The table's cells: copied once, drawn every frame. A practice
            // run's are only the rows it ran.
            int shown = _result.Rows.Length;
            _resRows = shown;
            while (_resCells.Count < shown * ResCols) _resCells.Add(new GUIContent(""));
            if (_resDeltaColour.Length != shown)
            {
                _resDeltaColour = new SplitColour[shown];
                _resSavedLost = new int[shown];
                _resGold = new bool[shown];
            }
            for (int r = 0; r < shown; r++)
            {
                ResultRow row = _result.Rows[r];
                _resCells[r * ResCols + 0].text = row.Name + (row.Gold ? "  (gold)" : "");
                _resCells[r * ResCols + 1].text = row.Time;
                _resCells[r * ResCols + 2].text = row.Delta;
                _resCells[r * ResCols + 3].text = row.Segment;
                _resCells[r * ResCols + 4].text = row.SavedLost;
                _resDeltaColour[r] = row.Colour;
                _resSavedLost[r] = row.Saved ? -1 : row.Lost ? 1 : 0;
                _resGold[r] = row.Gold;
            }
            _resMore.text = "";
            _resMoreFor = 0;

            // PB chance for the NEXT run (this one's is decided): this run in
            // the history, its time the PB if it beat it - a practice run
            // never is.
            float pb = practice ? _timer.Stats.Pb : float.IsNaN(_timer.Stats.Pb) ? done.Duration : Mathf.Min(_timer.Stats.Pb, done.Duration);
            _resLineValues[0].text = _result.BestPossible;
            _resLineValues[1].text = _timer.PbChanceText(rows, pb);
            _resLineValues[2].text = _timer.AttemptsText();
            _resLineValues[3].text = _timer.PlaytimeText();
            _timer.MarkPbChanceDirty();   // the splits panel rebuilds its own

            _resLink = "";
            _resUploadVersion = -1;
            RefreshResultsRunMode();
            _resultsOpen = true;
            Ctx.Log.LogInfo("Results panel: " + _result.Headline + " - " + _result.Verdict +
                            (_result.CompareLine.Length > 0 ? " " + _result.CompareLine : "") +
                            (_result.Golds > 0 ? " " + _result.Golds + " gold(s)." : "") +
                            (_result.LoadLine.Length > 0 ? " " + _result.LoadLine : "") +
                            (outcome != null ? " Run mode attempt " + outcome.Attempt + " (" + outcome.AttemptId + ")." : ""));
        }

        // --- Tick ---------------------------------------------------------------------

        public override void Tick()
        {
            if (!_resultsOpen) return;
            RefreshResultsRunMode();
            if (Time.unscaledTime < _nextResCheck) return;
            _nextResCheck = Time.unscaledTime + 0.1f;
            // The cursor is the runner's: the window, or the pause menu.
            MainWindowModule main = Host != null ? Host.Find<MainWindowModule>() : null;
            _resClickable = (main != null && main.PanelOpen) || MenuClose.PauseMenuOpen();
        }

        // The receipt line follows the outbox (waiting, sent, refused).
        private void RefreshResultsRunMode()
        {
            if (_resOutcome == null) { _resRunMode.text = ""; return; }
            int version = _upload != null ? _upload.AttemptWordsVersion : 0;
            if (version == _resUploadVersion) return;
            _resUploadVersion = version;
            string words = _upload != null ? _upload.AttemptUploadWords(_resOutcome.AttemptId) : "";
            _resLink = _upload != null && _resOutcome.SendOn && _resOutcome.AttemptId.Length > 0 ? _upload.AttemptLink(_resOutcome.AttemptId) : "";
            _resRunMode.text = string.Join("\n", RunResults.RunModeLines(_resOutcome, words, _resLink).ToArray());
        }

        // --- drawing ---------------------------------------------------------------

        private void EnsureResultStyles()
        {
            if (_resHeadStyle != null) return;
            _resHeadStyle = UiKit.Style(GUI.skin.label);
            _resHeadStyle.fontSize = 26;
            _resHeadStyle.fontStyle = FontStyle.Bold;
            _resHeadStyle.alignment = TextAnchor.MiddleLeft;
            _resHeadStyle.wordWrap = false;
            _resHeadStyle.clipping = TextClipping.Clip;
            _resHeadGold = UiKit.Style(_resHeadStyle);
            _resHeadGold.normal.textColor = UiKit.Accent;
            _resGoldWrap = UiKit.Style(UiText.Plain);
            _resGoldWrap.normal.textColor = UiKit.Accent;
            _resBad = UiKit.Style(UiText.Plain);
            _resBad.fontStyle = FontStyle.Bold;
            _resBad.normal.textColor = ResBadRed;
            _resWhen = UiKit.Style(UiText.Dim);
            _resWhen.wordWrap = false;
            _resWhen.alignment = TextAnchor.UpperRight;
        }

        private float ResColW { get { return 52f + 6f * _resShownDecimals; } }

        /// Lays the panel out at (x, y), `w` wide, and returns its height;
        /// draws only when `draw` (the first pass measures for the background).
        private float ResultsBody(float x, float y, float w, bool draw, bool overWindow)
        {
            float y0 = y;
            if (draw) CrispText.Label(new Rect(x, y, w, ResRowH), _resTitle, _timer.Styles.Title);
            y += ResRowH + 2f;
            if (draw) CrispText.Label(new Rect(x, y, w, 34f), _resHeadline, _result.NewPb ? _resHeadGold : _resHeadStyle);
            y += 36f;

            // Not valid (T-0740): under the time, every reason with when it came.
            if (_resReasons.Count > 0)
            {
                y += draw ? UiText.Draw(x, y, w, NotValidText, _resBad) : UiText.Height(w, NotValidText, _resBad);
                for (int i = 0; i < _resReasons.Count; i++)
                {
                    float whenW = CrispText.CalcSize(_resWhen, _resReasonsWhen[i]).x + 12f;
                    float rw = Mathf.Max(40f, w - whenW);
                    float rh = draw ? UiText.Draw(x, y, rw, _resReasons[i]) : UiText.Height(rw, _resReasons[i], UiText.Plain);
                    if (draw) CrispText.Label(new Rect(x + rw, y, whenW, rh), _resReasonsWhen[i], _resWhen);
                    y += rh;
                }
                y += 4f;
            }

            GUIStyle verdictStyle = _result.NewPb ? _resGoldWrap : UiText.Plain;
            y += draw ? UiText.Draw(x, y, w, _resVerdict, verdictStyle) : UiText.Height(w, _resVerdict, verdictStyle);
            y += draw ? UiText.Draw(x, y, w, _resCompare) : UiText.Height(w, _resCompare, UiText.Plain);
            y += draw ? UiText.Draw(x, y, w, _resGolds) : UiText.Height(w, _resGolds, UiText.Plain);
            if (_resLoads.text.Length > 0)
                y += draw ? UiText.Draw(x, y, w, _resLoads) : UiText.Height(w, _resLoads, UiText.Plain);
            y += 4f;

            // The splits: name, time, delta, segment, saved / lost.
            float colW = ResColW, saveW = colW + 34f;
            float nameW = Mathf.Max(60f, w - 3f * colW - saveW);
            if (draw)
            {
                CrispText.Label(new Rect(x, y, nameW, ResRowH), ResColTitles[0], _timer.Styles.Title);
                float cx = x + nameW;
                for (int c = 1; c < ResCols; c++)
                {
                    float cw = c == 4 ? saveW : colW;
                    CrispText.Label(new Rect(cx, y, cw, ResRowH), ResColTitles[c], _timer.Styles.Cell);
                    cx += cw;
                }
            }
            y += ResRowH;
            int visible = Mathf.Min(_resRows, _resRowCap);
            for (int k = 0; k < visible; k++)
            {
                // The first rows, the end always last.
                int r = _resRows > _resRowCap && k == visible - 1 ? _resRows - 1 : k;
                if (draw)
                {
                    CrispText.Label(new Rect(x, y, nameW, ResRowH), _resCells[r * ResCols], _resGold[r] ? GoldName : _timer.Styles.Name);
                    float cx = x + nameW;
                    for (int c = 1; c < ResCols; c++)
                    {
                        float cw = c == 4 ? saveW : colW;
                        GUIStyle st = _timer.Styles.Cell;
                        if (c == 2) st = _timer.Styles.Colour[(int)_resDeltaColour[r]];
                        else if (c == 3 && _resGold[r]) st = _timer.Styles.Colour[(int)SplitColour.Gold];
                        else if (c == 4 && _resSavedLost[r] != 0)
                            st = _timer.Styles.Colour[_resSavedLost[r] < 0 ? (int)SplitColour.AheadGaining : (int)SplitColour.BehindLosing];
                        CrispText.Label(new Rect(cx, y, cw, ResRowH), _resCells[r * ResCols + c], st);
                        cx += cw;
                    }
                }
                y += ResRowH;
            }
            y += draw ? UiText.DrawDim(x, y, w, _resMore) : UiText.Height(w, _resMore, UiText.Dim);
            y += 4f;

            for (int i = 0; i < _resLineLabels.Length; i++)
            {
                if (draw)
                {
                    CrispText.Label(new Rect(x, y, w - 90f, ResRowH), _resLineLabels[i], _timer.Styles.Name);
                    // The whole row, right-aligned: a long value is cut only
                    // where it meets its label.
                    CrispText.Label(new Rect(x, y, w, ResRowH), _resLineValues[i], _timer.Styles.Cell);
                }
                y += ResRowH;
            }

            if (_resRunMode.text.Length > 0)
            {
                y += 4f;
                y += draw ? UiText.Draw(x, y, w, _resRunMode) : UiText.Height(w, _resRunMode, UiText.Plain);
            }

            y += 4f;
            if (_resClickable)
            {
                if (draw)
                {
                    bool before = GUI.enabled;
                    // A click meant for the F2 window over the panel is the window's.
                    GUI.enabled = before && !overWindow;
                    // Restart is the practice file's (F7); the run file alone has none.
                    float bx = x;
                    if (_timer.CanRestartSpot)
                    {
                        if (WinPx.Button(new Rect(bx, y, 110f, 24f), "Restart")) _timer.RestartSpot();
                        bx += 116f;
                    }
                    if (WinPx.Button(new Rect(bx, y, 80f, 24f), "Close")) CloseResults();
                    bx += 86f;
                    if (_resLink.Length > 0 && WinPx.Button(new Rect(bx, y, 110f, 24f), "Copy link"))
                    {
                        GUIUtility.systemCopyBuffer = _resLink;
                        Ctx.Notice.Show("Copied the attempt's link.", 3f);
                    }
                    GUI.enabled = before;
                }
                y += 28f;
            }
            else
            {
                GUIContent hint = _resOutcome != null ? _resRunModeHint : _resHint;
                y += draw ? UiText.DrawDim(x, y, w, hint) : UiText.Height(w, hint, UiText.Dim);
            }
            return y - y0;
        }

        private GUIStyle _goldName;

        private GUIStyle GoldName
        {
            get
            {
                if (_goldName == null)
                {
                    _goldName = UiKit.Style(_timer.Styles.Name);
                    _goldName.normal.textColor = UiKit.Accent;
                }
                return _goldName;
            }
        }

        private static readonly GUIContent ResultsPlaceholder = new GUIContent(
            "Pops up here when a timed run finishes. Drag it to move, its right edge for the width.");

        /// `editing`: Edit HUD mode - the panel shows (a placeholder when no
        /// run has finished), moves by its body and sizes by its right edge.
        private void DrawResults(bool editing)
        {
            bool real = Showing;
            if (!editing && _resResizing) EndResultsResize();
            if (!real && !(editing && _resultsCfg.Value))
            {
                if (_resDragging) EndResultsDrag();   // hidden mid-drag (the edit ended)
                return;
            }
            _timer.Styles.Ensure();
            EnsureResultStyles();

            float w = Mathf.Clamp(_resResizing ? _resLiveW : _resWidth.Value, 300f, Mathf.Max(300f, HudUi.VW - 16f));
            float inner = w - 16f;
            float h;
            if (real)
            {
                _resRowCap = int.MaxValue;
                h = ResultsBody(0f, 0f, inner, false, false) + 12f;
                if (h > HudUi.VH && _resRows > 3)
                {
                    _resRowCap = Mathf.Max(3, _resRows - Mathf.CeilToInt((h - HudUi.VH) / ResRowH) - 1);
                    h = ResultsBody(0f, 0f, inner, false, false) + 12f;
                }
                int hidden = _resRows - Mathf.Min(_resRows, _resRowCap);
                if (hidden != _resMoreFor)   // built only when it changes (a resolution change)
                {
                    _resMoreFor = hidden;
                    _resMore.text = hidden > 0 ? hidden + " more split(s) do not fit on the screen." : "";
                }
            }
            else h = ResRowH + 8f + UiText.Height(inner, ResultsPlaceholder, _timer.Styles.Placeholder) + 10f;
            float x, y;
            if (_resResizing) { x = _resResizeX; y = _resResizeY; }
            else
            {
                float px = _resDragging ? _resDragX : HudUi.PosX(_resX.Value);
                float py = _resDragging ? _resDragY : HudUi.PosY(_resY.Value);
                x = px < 0f && !_resDragging ? (HudUi.VW - w) * 0.5f : Mathf.Clamp(px, 0f, Mathf.Max(0f, HudUi.VW - w));
                y = Mathf.Clamp(py, 0f, Mathf.Max(0f, HudUi.VH - h));
            }
            Rect panel = new Rect(x, y, w, h);
            if (editing) Host.Hud.Widgets.ReportPiece(ResultsPiece, panel);   // the others snap to it (T-0020)

            MainWindowModule main = Host != null ? Host.Find<MainWindowModule>() : null;
            Event e = Event.current;
            bool overWindow = main != null && e != null && Host.Hud.Settings.Virtual(main.ScreenRect).Contains(e.mousePosition);
            if (editing) HandleResultsResize(panel, overWindow);
            // Edit HUD only: the F2 window or the pause menu alone is not a
            // drag mode (author, 2026-10-11, T-0317); the buttons stay live.
            if (!_resResizing) HandleResultsDrag(panel, overWindow, editing);

            Color before = GUI.color;
            GUI.color = new Color(before.r, before.g, before.b, Mathf.Clamp01(Mathf.Max(_timer.Opacity, 0.85f)));
            WinPx.Box(panel, GUIContent.none, _timer.Styles.Panel);
            GUI.color = before;
            if (_resDragging || editing) WinPx.Box(panel, GUIContent.none, UiKit.Outline);
            if (real) ResultsBody(x + 8f, y + 6f, inner, true, overWindow);
            else
            {
                CrispText.Label(new Rect(x + 8f, y + 6f, inner, ResRowH), ResultsPanelText, _timer.Styles.Title);
                UiText.Draw(x + 8f, y + 8f + ResRowH, inner, ResultsPlaceholder, _timer.Styles.Placeholder);
            }
            // The right edge's grip.
            if (editing) WinPx.Box(new Rect(panel.xMax - 5f, panel.y + panel.height * 0.5f - 12f, 5f, 24f), GUIContent.none, UiKit.Handle);
        }

        // Edit HUD mode: the right edge sets the width, written on release.
        private bool _resResizing;
        private float _resResizeX, _resResizeY, _resLiveW, _resResizeStartW, _resResizeStartMouse;

        private void HandleResultsResize(Rect panel, bool overWindow)
        {
            Event e = Event.current;
            if (e == null) return;
            Vector2 m = e.mousePosition;
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button != 0 || _resDragging || overWindow) return;
                    if (m.x < panel.xMax - EdgeGrab || m.x > panel.xMax + EdgeGrab || m.y < panel.y || m.y > panel.yMax) return;
                    _resResizing = true;
                    _resResizeX = panel.x;
                    _resResizeY = panel.y;
                    _resLiveW = _resResizeStartW = panel.width;
                    _resResizeStartMouse = m.x;
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (!_resResizing) return;
                    _resLiveW = Mathf.Clamp(Mathf.Round(_resResizeStartW + m.x - _resResizeStartMouse), 300f,
                                            Mathf.Max(300f, HudUi.VW - _resResizeX));
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (!_resResizing) return;
                    EndResultsResize();
                    e.Use();
                    break;
            }
        }

        // One file write for the three values.
        private void EndResultsResize()
        {
            _resResizing = false;
            ConfigFile c = Ctx.Config;
            bool saveEach = c.SaveOnConfigSet;
            c.SaveOnConfigSet = false;
            _resX.Value = Mathf.Round(HudUi.ToRefX(_resResizeX));   // saved in reference pixels (T-0318)
            _resY.Value = Mathf.Round(HudUi.ToRefY(_resResizeY));
            _resWidth.Value = _resLiveW;
            c.SaveOnConfigSet = saveEach;
            c.Save();
            Ctx.Log.LogInfo("Results panel resized to " + Mathf.RoundToInt(_resLiveW) + " px wide.");
        }

        private void HandleResultsDrag(Rect title, bool overWindow, bool allowed)
        {
            Event e = Event.current;
            if (e == null) return;
            if (!allowed)
            {
                if (_resDragging) EndResultsDrag();
                return;
            }
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button != 0 || overWindow || !title.Contains(e.mousePosition)) return;
                    _resDragging = true;
                    _resDragOffset = e.mousePosition - new Vector2(title.x, title.y);
                    _resDragX = title.x;
                    _resDragY = title.y;
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (!_resDragging) return;
                    _resDragX = Mathf.Max(0f, e.mousePosition.x - _resDragOffset.x);
                    _resDragY = Mathf.Max(0f, e.mousePosition.y - _resDragOffset.y);
                    if (HudEditing)
                    {
                        Vector2 at = Host.Hud.Widgets.SnapDrag(ResultsPiece, new Rect(_resDragX, _resDragY, title.width, title.height));
                        _resDragX = at.x;
                        _resDragY = at.y;
                    }
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (!_resDragging) return;
                    EndResultsDrag();
                    e.Use();
                    break;
            }
        }

        // Written once, on release (a config write saves the whole file).
        private void EndResultsDrag()
        {
            _resDragging = false;
            if (HudEditing) Host.Hud.Widgets.EndSnap();
            float w = Mathf.Clamp(_resWidth.Value, 300f, Mathf.Max(300f, HudUi.VW - 16f));
            _resX.Value = HudUi.ToRefX(Mathf.Clamp(_resDragX, 0f, Mathf.Max(0f, HudUi.VW - w)));
            _resY.Value = HudUi.ToRefY(Mathf.Max(0f, _resDragY));
            Ctx.Log.LogInfo("Results panel moved to (" + Mathf.RoundToInt(_resX.Value) + ", " + Mathf.RoundToInt(_resY.Value) + ").");
        }

        // Drawn before the practice file's replay bar (registered after this).
        public override void DrawScreen()
        {
            Matrix4x4 outer = Host.Hud.Settings.BeginScaled();
            try { DrawResults(HudEditing); }
            finally { GUI.matrix = outer; }
        }

        private static readonly GUIContent ResultsPanelText = new GUIContent("Results panel");
        private static readonly GUIContent ResultsPanelAbout = new GUIContent(
            "Pops up when a timed run finishes: your time against your PB and the comparison, every split's delta, " +
            "your golds and PB chance. It closes when the next run starts. On screen: drag it to move, its right edge for the width.");
        private static readonly GUIContent ResLoadAlwaysText = new GUIContent(" Show load-removed time even when the run had no loads");
        private static readonly GUIContent ResLoadAlwaysTip = new GUIContent(
            "A run with loads always shows its time without them; this adds the line after a load-free run. The LRT column is the splits' own.");
        private static readonly GUIContent ResDecimalsText = new GUIContent("Decimals");
        private static readonly GUIContent ResDecimalsTip = new GUIContent(
            "The results panel's times and deltas, from the next finished run. The splits panel's decimals are its own.");

        public override float DrawHudEditor(float y, float w)
        {
            const float indent = 20f;
            bool results = UiKit.Toggle(new Rect(0f, y, w, 22f), _resultsCfg.Value, ResultsPanelText);
            if (results != _resultsCfg.Value) { _resultsCfg.Value = results; if (!results) CloseResults(); }
            y += 24f;
            y += UiText.Draw(indent, y, w - indent, ResultsPanelAbout, UiKit.HintStyle) + 2f;
            if (_resultsCfg.Value)
            {
                Rect loadR = new Rect(indent, y, w - indent, 22f);
                bool always = UiKit.Toggle(loadR, _resLoadAlways.Value, ResLoadAlwaysText);
                if (always != _resLoadAlways.Value) _resLoadAlways.Value = always;
                UiKit.Hint(loadR, ResLoadAlwaysTip);
                y += 24f;
                const float labelW = 110f;
                float barW = Mathf.Min(160f, w - indent - labelW - 4f);
                Rect decR = new Rect(indent + labelW, y, barW, 22f);
                WinPx.Label(new Rect(indent, y, labelW, 22f), ResDecimalsText);
                int rd = RunTimerModule.DecimalChoice(decR, _resDecimals.Value);
                if (rd != _resDecimals.Value) _resDecimals.Value = rd;
                UiKit.Hint(decR, ResDecimalsTip);
                y += 26f;
            }
            return y + 4f;
        }
    }
}
