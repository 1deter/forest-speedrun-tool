using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The finish screen, or results panel, after a run (maks's idea;
    // docs/backlog.md *Run mode and anti-splicing*; its look since T-0742:
    // docs/mocks/T-0712-timer.html rev 3c, decisions.md *The timer is lean
    // by default*). When a timed run finishes - a practice segment or a
    // run mode attempt - it shows:
    //
    // - a header: the category, and what the deltas compare against under
    //   it (VS PREVIOUS PB), apart from the time and its tag
    //   (PERSONAL BEST, or NOT VALID with every reason, T-0740);
    // - the splits with the columns the runner ticked (split time and
    //   delta by default; segment, best segment, saved / lost), at most
    //   [Splits] ResultsRows at once (10), scrolled with the up / down
    //   arrows (held to keep scrolling) with a position bar - no cursor;
    // - the lines the runner ticked (best possible time and attempts by
    //   default; PB chance, total playtime, golds), the load-removed time
    //   after a run with loads, and in run mode the code and the receipt.
    //
    // No delta beside the time (the END row has it) and no run number:
    // each fact once. One key hides it and shows it again until the next
    // run starts; one opens the run's page on the website; with the
    // practice file one restarts the spot and one watches the run (T-1295).
    // Built once at the finish (Data/RunResults); only the receipt line is
    // rebuilt, in Tick, when the upload's state moves on. Dragged and
    // sized in Edit HUD only (T-0317).
    // ------------------------------------------------------------------
    public sealed class RunResultsModule : OverlayModule, IHudElement
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }
        public override string Id { get { return "runresults"; } }
        public override string DisplayName { get { return "Results panel"; } }

        private RunTimerModule _timer;
        private RunUploadModule _upload;

        // The results panel's name as an Edit HUD piece (snapping, T-0020).
        private const string ResultsPiece = "results";
        private const float EdgeGrab = 6f;   // its frame's resize grab

        private UiScale HudUi { get { return Host.Hud.Settings.Scale(); } }

        private bool HudEditing
        {
            get { return Host != null && Host.Hud.Widgets != null && Host.Hud.Widgets.Editing; }
        }

        // Columns: split time, delta, segment, best segment, saved / lost.
        private const int ResCols = 5;
        private const int ColSplit = 0, ColDelta = 1, ColSegment = 2, ColBest = 3, ColSavedLost = 4;
        private static readonly string[] ResColKeys = { "SplitTime", "Delta", "Segment", "BestSegment", "SavedLost" };
        private static readonly string[] ResColNames = { "Split time", "Delta", "Segment time", "Best segment", "Saved / lost" };
        // A heading wider than its column (every column on, a narrow panel)
        // takes the short word instead of running into the next (tester run 30).
        private static readonly string[] ResColShort = { "TIME", "DELTA", "SEG", "BEST", "+/-" };
        // The heading over the split names (author's round 4, 2026-12-16; mock T-0712-timer.html .hd).
        private static readonly GUIContent NamesHead = new GUIContent("SPLIT");
        private readonly GUIContent[] _resColShort = new GUIContent[ResCols];
        // Lines: best possible time, attempts, PB chance, total playtime, golds.
        private const int ResLines = 5;
        private const int LineGolds = TimerLayout.ResultGoldsLine, LinePbChance = 2;
        private static readonly string[] ResLineKeys = { "BestPossible", "Attempts", "PbChance", "Playtime", "Golds" };
        private static readonly string[] ResLineNames = { "Best possible time", "Attempts", "PB chance (next run)", "Total playtime", "Golds" };

        // The mock's sizes at 1920x1080 (rev 3c CSS), where a HUD pixel is a screen pixel.
        private const float ResRowH = 32f, PadX = 30f, PadY = 24f, LineH = 24f;

        private ConfigEntry<bool> _resultsCfg, _resLoadAlways;
        private ConfigEntry<float> _resX, _resY, _resWidth;
        private ConfigEntry<int> _resDecimals, _resRowsCfg;
        private ConfigEntry<float> _resOpacity;
        private float _resOpNow = -1f, _resOpWriteAt;
        private bool _resOpPending;
        private float ResOpacity { get { return _resOpNow >= 0f ? _resOpNow : _resOpacity.Value; } }
        private readonly ConfigEntry<bool>[] _resColCfg = new ConfigEntry<bool>[ResCols];
        private readonly ConfigEntry<bool>[] _resLineCfg = new ConfigEntry<bool>[ResLines];
        private int _resShownDecimals = 3;   // the open panel's, for its column width
        private bool _resShownLoad;          // Load-removed time as the open panel was written with

        // What the open panel's texts are made from, kept so that Decimals and Load-removed time,
        // set in Edit HUD with a finished run up, show at once (T-2521).
        private sealed class Source
        {
            public SplitStats Before;
            public float[] Compare, Times;
            public bool CompareIsPb;
            public string CompareName;
            public string[] Names;
            public int ResumedFrom, Loads;
            public float Duration, LoadTime;
        }
        private Source _resFrom;

        private bool _resultsOpen, _resHidden;
        private RunResult _result;
        private RunModeOutcome _resOutcome;
        private bool _resPractice;
        private int _resUploadVersion = -1;
        private int _resRows, _resScroll;
        private readonly HoldRepeat _upRepeat = new HoldRepeat(), _downRepeat = new HoldRepeat();

        private readonly GUIContent _resTitle = new GUIContent("");
        private readonly GUIContent _resVs = new GUIContent("");
        private readonly GUIContent _resHeadline = new GUIContent("");
        private readonly GUIContent _resTag = new GUIContent("");
        private readonly GUIContent _resLoadLabel = new GUIContent("LOAD-REMOVED TIME");
        private readonly GUIContent _resLoadValue = new GUIContent("");
        private readonly GUIContent _resRunMode = new GUIContent("");
        private readonly GUIContent[] _resLineLabels = new GUIContent[ResLines];
        private readonly GUIContent[] _resLineValues = new GUIContent[ResLines];
        private readonly GUIContent[] _resColTitles = new GUIContent[ResCols];
        private readonly List<GUIContent> _resNames = new List<GUIContent>();
        // What each row draws: its name, cut with "..." to its column (T-0779),
        // cut again only when the name, the column or the text size changes.
        private readonly List<GUIContent> _resShown = new List<GUIContent>();
        private readonly List<CutMemo> _resCuts = new List<CutMemo>();
        private System.Func<string, float> _resNameWidth;
        private readonly GUIContent _resNameMeasure = new GUIContent("");
        private readonly List<GUIContent> _resCells = new List<GUIContent>();
        private SplitColour[] _resDeltaColour = new SplitColour[0];
        private int[] _resSavedLost = new int[0];   // -1 saved, 1 lost, 0 neither
        private bool[] _resGold = new bool[0];
        private string _resLink = "";

        // The footer: a key cap and its words each (rebuilt when a key is rebound).
        private readonly GUIContent _restartKey = new GUIContent(""), _watchKey = new GUIContent(""), _hideKey = new GUIContent(""), _upKey = new GUIContent(""), _downKey = new GUIContent(""), _webKey = new GUIContent("");
        private static readonly GUIContent HideText = new GUIContent("HIDE"), RestartText = new GUIContent("RESTART"), WatchText = new GUIContent("WATCH");
        private static readonly GUIContent ScrollText = new GUIContent("SCROLL");
        private static readonly GUIContent WebText = new GUIContent("VIEW ON THE WEBSITE");
        // T-1010 (mock T-1010.html rev 2, FINISHED / FINISHED: SENT): the send key at the right, a grey word once sent
        private static readonly GUIContent SrcText = new GUIContent("SEND TO SRC"), SrcSentText = new GUIContent("SENT TO SRC");
        private readonly GUIContent _srcKey = new GUIContent("");
        private string _srcFor;
        /// The speedrun.com send (set by SrcSendModule): the finish key's binding and whether this run can go.
        public SrcSendModule Src;
        private SrcSendModule.RunToSend _srcRun;
        private GUIStyle _resSentStyle;
        private string _hideFor, _upFor, _downFor, _webFor, _restartFor, _watchFor;   // the binds' names the caps show (by reference)
        private HotkeyMap.Binding _hideBinding, _upBinding, _downBinding, _webBinding, _restartBinding, _watchBinding, _replayBinding;   // restart, watch, the replay's own: the practice file's (looked up late)

        private GUIStyle _resNamesHeading;
        private GUIStyle _resTitleStyle, _resVsStyle, _resHeadStyle, _resTagGold, _resTagBad, _resTagPlain, _resHeading,
                         _resLabel, _resLineValue, _resWhen, _resBad, _resCap, _resKeyWords, _rName, _rCell;
        private GUIStyle[] _rColour;
        private int _rStylesFor = -1;

        // The rows' styles at the mock's 16 px, with the runner's colours (rebuilt when they change).
        private void EnsureRowStyles()
        {
            SplitStyles s = _timer.Styles;
            if (_rName != null && _rStylesFor == s.ColourVersion) return;
            _rStylesFor = s.ColourVersion;
            _rName = UiKit.Style(s.Name);
            _rName.fontSize = 16;
            _rCell = UiKit.Style(s.Cell);
            _rCell.fontSize = 16;
            _rColour = new GUIStyle[s.Colour.Length];
            for (int i = 0; i < _rColour.Length; i++)
            {
                _rColour[i] = UiKit.Style(_rCell);
                _rColour[i].normal.textColor = s.Colour[i].normal.textColor;
            }
        }
        // A run not valid (T-0740): NOT VALID as the tag, then each reason and when it came.
        private static readonly GUIContent NotValidText = new GUIContent(NotValidWords.NotValid);
        private static readonly GUIContent PbTag = new GUIContent("PERSONAL BEST");
        private static readonly GUIContent TiedTag = new GUIContent("TIED PERSONAL BEST");
        private readonly List<GUIContent> _resReasons = new List<GUIContent>();
        private readonly List<GUIContent> _resReasonsWhen = new List<GUIContent>();
        private static readonly Color ResBadRed = new Color(1f, 0.3f, 0.25f, 1f);
        private static readonly Color Separator = new Color(1f, 1f, 1f, 0.12f);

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
            Font.textureRebuilt += OnFontRebuilt;
            ConfigFile c = ctx.Config;
            _resultsCfg = c.Bind("Splits", "ResultsPanel", true, "Show a results panel when a timed run finishes (practice or run mode).");
            _resX = c.Bind("Splits", "ResultsX", -1f, "Results panel position from the left, in pixels (-1 = centred).");
            _resY = c.Bind("Splits", "ResultsY", 150f, "Results panel position from the top, in pixels.");
            _resWidth = c.Bind("Splits", "ResultsWidth", 640f, "Results panel width in pixels.");
            HudWidgets profiles = Host.Hud.Widgets;   // the HUD profile (T-0019)
            profiles.RegisterProfileEntry(_resultsCfg, null);
            profiles.RegisterProfileX(_resX, _resWidth, 360f);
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
            // T-0742: every column and line its own setting, lean by default; the rows it shows before it scrolls.
            for (int i = 0; i < ResCols; i++)
            {
                _resColCfg[i] = c.Bind("Splits", "ResultsColumn" + ResColKeys[i], TimerLayout.ResultColumnDefaults[i],
                    "Results panel column: " + ResColNames[i] + ".");
                profiles.RegisterProfileEntry(_resColCfg[i], null);
                _resColTitles[i] = new GUIContent(ResColNames[i].ToUpperInvariant());
                _resColShort[i] = new GUIContent(ResColShort[i]);
            }
            for (int i = 0; i < ResLines; i++)
            {
                _resLineCfg[i] = c.Bind("Splits", "ResultsShow" + ResLineKeys[i], TimerLayout.ResultLineDefaults[i],
                    "Results panel line: " + ResLineNames[i] + ".");
                profiles.RegisterProfileEntry(_resLineCfg[i], null);
                _resLineLabels[i] = new GUIContent(ResLineNames[i].ToUpperInvariant());
                _resLineValues[i] = new GUIContent("");
            }
            _resRowsCfg = c.Bind("Splits", "ResultsRows", TimerLayout.DefaultResultRows,
                "Results panel: splits shown at once; a longer run scrolls on the up / down keys.");
            profiles.RegisterProfileEntry(_resRowsCfg, null);
            // T-0743: its own backdrop (it followed the timer's, at least 85%).
            _resOpacity = c.Bind("Splits", "ResultsOpacity", TimerLayout.DefaultResultOpacity,
                "Results panel: opacity of its background, 0 (none) to 1 (solid). The text stays solid.");
            profiles.RegisterProfileEntry(_resOpacity, delegate (object v) { _resOpPending = false; _resOpNow = -1f; _resOpacity.Value = (float)v; });
            profiles.AddElement(this);
            DeclareEditRows(Ctx.Settings);
        }

        /// It closes a timed run, so it is Timing's: off, no panel, no keys, no row in Edit HUD (T-1253).
        public override Feature Feature { get { return Feature.Timing; } }

        public override void FeatureTurnedOff(Feature f)
        {
            if (f == Feature.Timing) CloseResults();
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            // F3 / F4 are free in the game (docs/game-notes.md *The default
            // bindings*: no F-key in its maps) and in ours (no F-key of ours on F3 / F4);
            // the game's maps bind no arrow key either.
            map.Add("run.resultsToggle", KeyCode.F3, "Hide / show the finish screen", ToggleKey);
            map.Add("run.resultsWebsite", KeyCode.F4, "View the run on the website", WebsiteKey);
            map.Add("run.resultsUp", KeyCode.UpArrow, "Finish screen: scroll up", ScrollUpKey);
            map.Add("run.resultsDown", KeyCode.DownArrow, "Finish screen: scroll down", ScrollDownKey);
            // what the keys leave unsaid (the command line's `do`)
            System.Func<string> none = delegate { return Finished ? null : "no finished run on screen"; };
            map.ForLine("run.resultsToggle", none, null);
            map.ForLine("run.resultsWebsite", none, null);
            _hideBinding = map.Find("run.resultsToggle");
            _webBinding = map.Find("run.resultsWebsite");
            _upBinding = map.Find("run.resultsUp");
            _downBinding = map.Find("run.resultsDown");
        }

        public bool Open { get { return _resultsOpen; } }

        public void Close() { CloseResults(); }

        private void CloseResults()
        {
            _resultsOpen = false;
            _resHidden = false;
            _resDragging = false;
            _resRun = null;
        }

        // The panel is up (or hidden by its key) for a finished run.
        private bool Finished { get { return _resultsOpen && !_timer.ReplayCameraOn && _timer.Timing && _timer.Segment != null && _result != null; } }

        // Not while the replay camera plays: the panel shows the watched run then.
        public bool Showing { get { return Finished && !_resHidden; } }

        /// Showing, and not waiting under the game's own Options page (title or pause menu): the card would sit
        /// over its rows, so it waits there, as the free widgets do, and its arrow keys (the page's own) leave
        /// its scroll alone (T-1270, T-0711).
        private bool OnScreen { get { return Showing && !ForestOverlay.Game.OptionMenus.MenuOpen; } }

        private void ToggleKey()
        {
            if (!Finished) return;
            _resHidden = !_resHidden;
            Ctx.Log.LogInfo("Results panel: " + (_resHidden ? "hidden" : "shown again") + " (key).");
        }

        private void ScrollUpKey() { if (OnScreen) ScrollBy(-1); }

        private void ScrollDownKey() { if (OnScreen) ScrollBy(1); }

        private void ScrollBy(int d)
        {
            _resScroll = TimerLayout.ClampScroll(_resScroll + d, _resRows, _resRowsCfg.Value);
        }

        private void WebsiteKey()
        {
            if (!Finished) return;
            OpenWebsite();
        }

        // The run's page in the browser; when it has none, why (on screen).
        private void OpenWebsite()
        {
            if (_resLink.Length == 0)
            {
                string why = _resOutcome == null ? "A practice run has no page on the website."
                    : !_resOutcome.SendOn ? "Sending runs to the website is off (Settings)."
                    : "This run is not on the website yet.";
                // sending off: the key opens Settings on GENERAL, the Runs row lit (T-0784)
                if (_resOutcome != null && !_resOutcome.SendOn)
                    Ctx.Notice.ShowAt(NoticeKind.NotDone, "RUN PAGE NOT OPENED", NoticeRules.Grey(why.Replace(" (Settings)", "")), SettingsModule.TabId, "Settings",
                                      SettingRows.PageOf(SettingRows.Runs), SettingRows.Runs);
                else Ctx.Notice.Show(NoticeKind.NotDone, "RUN PAGE NOT OPENED", NoticeRules.Grey(why.Replace(" (Settings)", "")));
                Ctx.Log.LogInfo("Results panel: no page to open - " + why);
                return;
            }
            try
            {
                Application.OpenURL(_resLink);
                Ctx.Log.LogInfo("Results panel: opened the run's page on the website.");
            }
            catch (System.Exception ex)
            {
                Ctx.Notice.Show(NoticeKind.NotDone, "RUN PAGE NOT OPENED", "the browser did not open");
                Ctx.Log.LogWarning("Results panel: the run's page not opened - " + ex.Message);
            }
        }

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
            bool practice = resumedFrom >= 0;
            _resPractice = practice;
            string compareName = _timer.ComparisonName();
            // Copies: the timer writes the next run's splits over its own. Its Stats are shared: they are
            // built anew, not written over, and JoinSiteOwn, which does write, skips a finished run.
            _resFrom = new Source
            {
                Before = _timer.Stats, Compare = compare != null ? (float[])compare.Clone() : null, Times = (float[])_timer.Times.Clone(),
                CompareIsPb = compareIsPb, CompareName = compareName, Names = names, ResumedFrom = resumedFrom,
                Loads = done.Loads, Duration = done.Duration, LoadTime = done.LoadTime,
            };
            BuildResult();
            _resOutcome = outcome;
            _resRun = practice ? null : done;
            _resSample = false;
            _srcRun = practice || outcome == null ? null : new SrcSendModule.RunToSend
            {
                AttemptId = outcome.AttemptId ?? "",
                Source = outcome.Source ?? "",
                CategoryId = outcome.CategoryId ?? "",
                Category = outcome.Label ?? "",
                Difficulty = outcome.Difficulty ?? "",
                TimerMs = (long)System.Math.Round(_result.Final * 1000.0),
                Time = _result.Headline ?? "",
                Day = SrcSend.Day((long)(System.DateTime.UtcNow - new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc)).TotalMilliseconds),
            };
            _resReasons.Clear();
            _resReasonsWhen.Clear();
            if (outcome != null)
                for (int i = 0; i < outcome.Reasons.Count; i++)
                {
                    _resReasons.Add(new GUIContent(outcome.Reasons[i]));   // as written, sentence case (timer mock nv; I-0262): a mod's name stays readable
                    _resReasonsWhen.Add(new GUIContent(i < outcome.ReasonsWhen.Count ? outcome.ReasonsWhen[i] : ""));
                }

            // The header: the category, what the deltas compare against.
            _resTitle.text = _timer.Segment.Name;
            // VS PREVIOUS PB only when this run is the new PB (the mock's slower run reads VS PB).
            // Nothing to compare against (a first run): no VS line, no delta
            // column (ux run 25-28, finding 5); one split and no delta: the
            // row would only repeat the big time (finding 6).
            _resHasCompare = false;
            for (int r = 0; r < _result.Rows.Length; r++)
                if (!string.IsNullOrEmpty(_result.Rows[r].Delta)) { _resHasCompare = true; break; }
            _resVs.text = (practice ? "FROM CHECKPOINT " + (resumedFrom + 1) + (_resHasCompare ? ", " : "") : "")
                          + (_resHasCompare ? TimerLayout.VsLine(compareName, _result.NewPb) : "");
            _resTag.text = _resReasons.Count > 0 ? NotValidText.text : _result.NewPb ? PbTag.text : _result.Tied ? TiedTag.text : "";

            // The table's cells: copied once, drawn every frame. A practice
            // run's are only the rows it ran.
            int shown = _result.Rows.Length;
            _resRows = shown;
            _resOneSplit = !practice && shown == 1;
            _resScroll = 0;
            while (_resNames.Count < shown) _resNames.Add(new GUIContent(""));
            while (_resCells.Count < shown * ResCols) _resCells.Add(new GUIContent(""));
            if (_resDeltaColour.Length != shown)
            {
                _resDeltaColour = new SplitColour[shown];
                _resSavedLost = new int[shown];
                _resGold = new bool[shown];
            }
            FillResultTexts();
            for (int r = 0; r < shown; r++)
            {
                ResultRow row = _result.Rows[r];
                _resNames[r].text = row.Name != null ? row.Name.ToUpperInvariant() : "";
                _resDeltaColour[r] = row.Colour;
                _resSavedLost[r] = row.Saved ? -1 : row.Lost ? 1 : 0;
                _resGold[r] = row.Gold;
            }

            // PB chance for the NEXT run (this one's is decided): this run in
            // the history, its time the PB if it beat it - a practice run
            // never is.
            float pb = practice ? _timer.Stats.Pb : float.IsNaN(_timer.Stats.Pb) ? done.Duration : Mathf.Min(_timer.Stats.Pb, done.Duration);
            _resLineValues[1].text = _timer.AttemptsValue().ToUpperInvariant();
            _resLineValues[2].text = _timer.PbChanceText(rows, pb);
            _resLineValues[3].text = _timer.PlaytimeText();
            _resLineValues[LineGolds].text = _result.Golds.ToString();
            _timer.MarkPbChanceDirty();   // the splits panel rebuilds its own

            _resLink = "";
            _resUploadVersion = -1;
            RefreshResultsRunMode();
            _resultsOpen = true;
            _resHidden = false;
            Ctx.Log.LogInfo("Results panel: " + _result.Headline + " - " + _result.Verdict +
                            (_result.CompareLine.Length > 0 ? " " + _result.CompareLine : "") +
                            (_result.Golds > 0 ? " " + _result.Golds + " gold(s)." : "") +
                            (_result.LoadLine.Length > 0 ? " " + _result.LoadLine : "") +
                            (outcome != null ? " Run mode attempt " + outcome.Attempt + " (" + outcome.AttemptId + ")." : ""));
        }

        // --- Tick ---------------------------------------------------------------------

        public override void Tick()
        {
            // The backdrop slider is written once, half a second after it stops (a config write saves the file).
            if (_resOpPending && Time.unscaledTime >= _resOpWriteAt)
            {
                _resOpPending = false;
                _resOpacity.Value = _resOpNow;
                _resOpNow = -1f;
                Ctx.Log.LogInfo("Results panel: backdrop " + Mathf.RoundToInt(_resOpacity.Value * 100f) + "%.");
            }
            if (!_resultsOpen) return;
            RefreshResultsRunMode();
            RefreshKeyCaps();
            // Held arrows keep scrolling (the press itself is the hotkey's).
            // Not while the window is open: its own keys only (HotkeyGate).
            MainWindowModule main = Host != null ? Host.Find<MainWindowModule>() : null;
            bool keysFree = OnScreen && !(main != null && main.PanelOpen);
            float dt = Time.unscaledDeltaTime;
            int up = _upRepeat.Step(keysFree && Held(_upBinding), dt);
            int down = _downRepeat.Step(keysFree && Held(_downBinding), dt);
            if (up > 0) ScrollBy(-up);
            if (down > 0) ScrollBy(down);
        }

        // A pair only with its held key (T-0777).
        private bool Held(HotkeyMap.Binding b)
        {
            return Host.Hotkeys.IsHeld(b);
        }

        // The footer's key caps, as runners say the keys (rebuilt on a rebind).
        private void RefreshKeyCaps()
        {
            if (_restartBinding == null) _restartBinding = Host.Hotkeys.Find("practice.goToSpot");   // registered by the practice file, after us
            if (_watchBinding == null) _watchBinding = Host.Hotkeys.Find("run.resultsWatch");
            if (_replayBinding == null) _replayBinding = Host.Hotkeys.Find("replay.pause");
            Cap(_restartBinding, _restartKey, ref _restartFor);
            Cap(_watchBinding, _watchKey, ref _watchFor);
            Cap(_hideBinding, _hideKey, ref _hideFor);
            Cap(_upBinding, _upKey, ref _upFor);
            Cap(_downBinding, _downKey, ref _downFor);
            Cap(_webBinding, _webKey, ref _webFor);
            if (Src != null) Cap(Src.FinishBinding, _srcKey, ref _srcFor);
        }

        private Attempt _resRun;   // the run on the panel, null for one from a checkpoint (never saved, so never watched)

        // Only where a replay has its own keys: with their feature ticked off it could be started but not
        // steered (T-0786). The sample shows every key.
        private bool WatchOffered
        {
            get
            {
                return (_resSample || _resRun != null && _resRun.Samples.Count >= 2) && !Ctx.Run.Locks("replaycam")
                       && _replayBinding != null && Host.Hotkeys.Shown(_replayBinding);
            }
        }

        /// The run the WATCH key plays (T-1295): the one on the panel while the panel shows, else null.
        public Attempt RunToWatch { get { return Host.UiVisible && Showing && !_resSample && WatchOffered && !OptionMenus.MenuOpen ? _resRun : null; } }

        /// The run on the panel when it can be sent to speedrun.com (a valid official run of a speedrun.com
        /// category, the send on, a key saved), else null (T-1010).
        public SrcSendModule.RunToSend FinishedForSrc()
        {
            if (Src == null || !Showing || _resPractice || _resSample || _resOutcome == null || _srcRun == null) return null;
            return Src.Offers(_srcRun.Source, _resOutcome.Reasons.Count == 0) ? _srcRun : null;
        }

        // 0: no send words; 1: the key and SEND TO SRC; 2: SENT TO SRC in grey.
        private int SrcFooter()
        {
            if (FinishedForSrc() == null) return 0;
            return Src.SentOf(_srcRun.AttemptId) != null ? 2 : _srcKey.text.Length > 0 ? 1 : 0;
        }

        // A pair is one cap with its plus: "SHIFT + F3" (T-0777).
        private static void Cap(HotkeyMap.Binding b, GUIContent c, ref string shownFor)
        {
            string k = b != null ? b.Name : "";
            if (ReferenceEquals(k, shownFor)) return;
            shownFor = k;
            c.text = k.ToUpperInvariant();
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
            _resRunMode.text = string.Join("\n", RunResults.RunModeLines(_resOutcome, words, _resLink, true).ToArray());
        }

        // --- drawing ---------------------------------------------------------------

        private void EnsureResultStyles()
        {
            if (_resHeadStyle != null) return;
            SplitStyles s = _timer.Styles;
            _resTitleStyle = UiKit.Style(s.Name);
            _resTitleStyle.fontSize = 24;
            _resVsStyle = UiKit.Style(s.Name);
            _resVsStyle.fontSize = 13;
            _resVsStyle.normal.textColor = UiKit.HudDim;
            _resHeadStyle = UiKit.Style(GUI.skin.label);
            _resHeadStyle.fontSize = 56;   // the biggest thing on it (mock: 56 px, the timer's clock 44)
            _resHeadStyle.fontStyle = FontStyle.Bold;
            _resHeadStyle.alignment = TextAnchor.MiddleLeft;
            _resHeadStyle.wordWrap = false;
            _resHeadStyle.clipping = TextClipping.Clip;
            _resTagPlain = UiKit.Style(_resVsStyle);
            _resTagPlain.fontStyle = FontStyle.Bold;
            _resTagPlain.normal.textColor = UiKit.TextColour;
            _resTagGold = UiKit.Style(_resTagPlain);
            _resTagGold.normal.textColor = UiKit.Accent;
            _resTagBad = UiKit.Style(_resTagPlain);
            _resTagBad.normal.textColor = ResBadRed;
            _resHeading = UiKit.Style(_resVsStyle);
            _resHeading.fontSize = 12;
            _resHeading.alignment = TextAnchor.MiddleRight;
            _resNamesHeading = UiKit.Style(_resHeading);
            _resNamesHeading.alignment = TextAnchor.MiddleLeft;
            _resLabel = UiKit.Style(_resVsStyle);
            _resLabel.fontSize = 14;
            _resLineValue = UiKit.Style(s.Cell);
            _resLineValue.fontSize = 14;
            _resBad = UiKit.Style(UiText.Plain);
            _resBad.normal.textColor = ResBadRed;
            _resWhen = UiKit.Style(UiText.Dim);
            _resWhen.wordWrap = false;
            _resWhen.alignment = TextAnchor.UpperRight;
            _resCap = UiKit.Style(_resVsStyle);
            _resCap.fontSize = 11;
            _resCap.alignment = TextAnchor.MiddleCenter;
            _resCap.normal.textColor = UiKit.TextColour;
            _resKeyWords = UiKit.Style(s.Name);
            _resKeyWords.fontSize = 16;
        }

        // The mock's 130 (split time) and 110 (delta) at 3 decimals.
        private float ResColW { get { return 92f + 6f * _resShownDecimals; } }
        private float _colFit = 1f;   // < 1 when every column does not fit (ResultsBody)
        private bool _resHasCompare;
        private bool ColOn(int c) { return _resColCfg[c].Value && (c != ColDelta || _resHasCompare); }
        // One split (a spot with no checkpoints): no table and no best possible time - each only
        // repeated the big time; the delta is a DELTA line over the others (author's pick B, T-1274).
        private bool TableShown { get { return !_resOneSplit && (_resRows > 1 || _resHasCompare); } }
        private bool _resOneSplit;   // a whole run of one split (not a practice run resumed at the last checkpoint)
        private const int LineBestPossible = 0;
        private static readonly GUIContent DeltaLabel = new GUIContent("DELTA");
        private GUIStyle[] _resLineColour;
        private int _resLineColourFor = -1;
        private float ColWidth(int c) { return _colFit * (c == ColSavedLost ? ResColW + 40f : c == ColDelta ? ResColW : ResColW + 20f); }

        /// The ticked columns' full width and the scroll bar's (0 while the list fits):
        /// the panel widens to hold them and a name's room (T-0861).
        private float ResColumnsW(out float barW)
        {
            float keep = _colFit, colsW = 0f;
            _colFit = 1f;
            bool table = TableShown;
            for (int c = 0; c < ResCols; c++) if (table && ColOn(c)) colsW += ColWidth(c);
            _colFit = keep;
            barW = table && TimerLayout.MaxScroll(_resRows, ResRowsNow) > 0 ? FlatBar.Width + 6f : 0f;
            return colsW;
        }

        /// The panel's width this frame: the saved (or live, while sizing) width,
        /// widened to its columns, within the screen.
        private float ResPanelW(float set, float min)
        {
            float barW, cols = ResColumnsW(out barW);
            float maxW = Mathf.Max(min, HudUi.VW - 16f);
            return Mathf.Clamp(TimerLayout.ResultWidth(set, cols, barW, PadX, maxW), min, maxW);
        }

        /// Lays the panel out at (x, y), `w` wide, and returns its height;
        /// draws only when `draw` (the first pass measures for the background).
        private float ResultsBody(float x, float y, float w, bool draw)
        {
            float y0 = y;
            // The header: the category, the comparison under it, a line.
            if (draw) CrispText.Label(new Rect(x, y, w, 30f), _resTitle, _resTitleStyle);
            y += 30f;
            if (_resVs.text.Length > 0)
            {
                if (draw) CrispText.Label(new Rect(x, y, w, 18f), _resVs, _resVsStyle);
                y += 32f;
            }
            else y += 14f;
            if (draw) Band(new Rect(x, y - 6f, w, 1f), Separator);
            y += 8f;

            // The time and its tag, apart from the header.
            if (draw) CrispText.Label(new Rect(x, y, w, 66f), _resHeadline, _resHeadStyle);
            y += 66f;
            if (_resTag.text.Length > 0)
            {
                GUIStyle tag = _resReasons.Count > 0 ? _resTagBad : _result.NewPb ? _resTagGold : _resTagPlain;
                if (draw) CrispText.Label(new Rect(x, y, w, 18f), _resTag, tag);
                y += 20f;
            }
            // Not valid (T-0740): every reason with when it came.
            for (int i = 0; i < _resReasons.Count; i++)
            {
                float whenW = CrispText.CalcSize(_resWhen, _resReasonsWhen[i]).x + 12f;
                float rw = Mathf.Max(40f, w - whenW);
                float rh = draw ? UiText.Draw(x, y, rw, _resReasons[i]) : UiText.Height(rw, _resReasons[i], UiText.Plain);
                if (draw) CrispText.Label(new Rect(x + rw, y, whenW, rh), _resReasonsWhen[i], _resWhen);
                y += rh;
            }
            y += 10f;

            // The splits, with the columns ticked; headings over them.
            int cols = 0;
            float colsW = 0f;
            _colFit = 1f;
            bool table = TableShown;
            for (int c = 0; c < ResCols; c++) if (table && ColOn(c)) { cols++; colsW += ColWidth(c); }
            // the flat bar (8) and its gap, while the list scrolls (T-0775: every scrolling frame's bar)
            float barW = table && TimerLayout.MaxScroll(_resRows, ResRowsNow) > 0 ? FlatBar.Width + 6f : 0f;
            // Every column on: they share what the names leave (at least 120 px).
            if (colsW > w - barW - 120f && colsW > 0f)
            {
                _colFit = Mathf.Max(0.4f, (w - barW - 120f) / colsW);
                colsW *= _colFit;
            }
            float cellsX = x + w - barW - colsW;
            float nameW = Mathf.Max(40f, cellsX - x);
            if (cols > 0)
            {
                if (draw)
                {
                    CrispText.Label(new Rect(x, y, nameW, 20f), NamesHead, _resNamesHeading);
                    float cx = cellsX;
                    for (int c = 0; c < ResCols; c++)
                    {
                        if (!ColOn(c)) continue;
                        GUIContent head = CrispText.CalcSize(_resHeading, _resColTitles[c]).x > ColWidth(c) - 8f ? _resColShort[c] : _resColTitles[c];
                        CrispText.Label(new Rect(cx, y, ColWidth(c), 20f), head, _resHeading);
                        cx += ColWidth(c);
                    }
                }
                y += 24f;
            }
            int visible = table ? TimerLayout.ResultRowsShown(_resRows, ResRowsNow) : 0;
            int first = TimerLayout.ClampScroll(_resScroll, _resRows, ResRowsNow);
            float rowsTop = y;
            for (int k = 0; k < visible; k++)
            {
                int r = first + k;
                if (draw)
                {
                    Band(new Rect(x, y, w - barW, 1f), Separator);
                    // The name stays white: the delta carries the colour (mock).
                    CrispText.Label(new Rect(x, y, nameW, ResRowH), ResName(r, nameW - 8f), _rName);
                    float cx = cellsX;
                    for (int c = 0; c < ResCols; c++)
                    {
                        if (!ColOn(c)) continue;
                        GUIStyle cs = _rCell;
                        if (c == ColDelta) cs = _rColour[(int)_resDeltaColour[r]];
                        else if ((c == ColSegment || c == ColBest) && _resGold[r]) cs = _rColour[(int)SplitColour.Gold];
                        else if (c == ColSavedLost && _resSavedLost[r] != 0)
                            cs = _rColour[_resSavedLost[r] < 0 ? (int)SplitColour.AheadGaining : (int)SplitColour.BehindLosing];
                        CrispText.Label(new Rect(cx, y, ColWidth(c), ResRowH), _resCells[r * ResCols + c], cs);
                        cx += ColWidth(c);
                    }
                }
                y += ResRowH;
            }
            // The position bar at the right while the list scrolls.
            if (draw && barW > 0f)
            {
                float top, th;
                TimerLayout.ScrollBar(y - rowsTop, _resRows, ResRowsNow, first, out top, out th);
                FlatBar.PaintAt(new Rect(x + w - FlatBar.Width, rowsTop, FlatBar.Width, y - rowsTop), top, th);
            }
            // The rule closing the table, over the summary lines (mock .lns: its top border, 10 px under it).
            if (draw && visible > 0) Band(new Rect(x, y, w - barW, 1f), Separator);
            y += visible > 0 ? 10f : 8f;

            // One split: its delta as the first line, in its colour (T-1274).
            if (_resOneSplit && ColOn(ColDelta) && _resCells[ColDelta].text.Length > 0)
            {
                if (draw) DrawDeltaLine(x, y, w);
                y += LineH;
            }
            // The lines ticked, and the load-removed time after a run with loads.
            for (int k = 0; k < ResLines; k++)
            {
                int i = PageLineOrder[k];   // the Finish page's order, the mock's (T-0849)
                if (!_resLineCfg[i].Value || !TimerLayout.ResultLineOffered(i)) continue;   // Golds cut to the mock (T-0849)
                if (i == LineGolds && _resRows <= 1) continue;   // one row: its gold is the PB
                if (i == LineBestPossible && _resOneSplit) continue;   // one row: it is the PB, shown above (T-1274)
                if (draw) DrawLine(x, y, w, _resLineLabels[i], _resLineValues[i]);
                y += LineH;
            }
            if (_resLoadValue.text.Length > 0)
            {
                if (draw) DrawLine(x, y, w, _resLoadLabel, _resLoadValue);
                y += LineH;
            }

            if (_resRunMode.text.Length > 0)
            {
                y += 4f;
                y += draw ? UiText.DrawDim(x, y, w, _resRunMode) : UiText.Height(w, _resRunMode, UiText.Dim);
            }

            y += 10f;
            y = DrawKeys(x, y, w, barW > 0f, draw);
            return y - y0;
        }

        private const float KeyRowH = 26f, KeyGap = 22f, RightKeyGap = 34f;

        /// The keys, as the mock has them: a finished spot's RESTART first (author's note, 2026-12-21), WATCH
        /// (T-1295), HIDE, SCROLL while it scrolls; at the right VIEW ON THE WEBSITE when the run has a page, then
        /// the send. Caps with the cursor free too: they work in the pause menu (author, 2026-12-22). A row
        /// too long for the panel shrinks to stay one row (T-0923); one that cannot goes on at its full size
        /// on the next row. Returns the new y; draws only when `draw`.
        private float DrawKeys(float x, float y, float w, bool scrolls, bool draw)
        {
            int size = KeyWordsFit(w, scrolls);
            _resKeyWords.fontSize = size;
            try { return DrawKeysAt(x, y, w, scrolls, draw, size / (float)KeyWordPx); }
            finally { _resKeyWords.fontSize = KeyWordPx; }
        }

        /// The key words' size, and the least they shrink to: 12, and never under 11 px on the screen.
        private const int KeyWordPx = 16, KeyWordMin = 12, KeyScreenMin = 11;
        private const float RightKeyRoom = 16f;   // the least between the left keys and the right ones

        private int _keyFit = KeyWordPx, _keyFitSig;
        private RunResult _keyFitFor;
        private float _keyFitW = -1f, _keyFitF = -1f;

        // The largest size at which every key is on one row of `w`; the full size when none is. Measured
        // again only when a key, its word or the width changes.
        private int KeyWordsFit(float w, bool scrolls)
        {
            int src = SrcFooter();
            bool web = _resLink.Length > 0 && _webKey.text.Length > 0;
            int sig = (_timer.CanRestartSpot ? 1 : 0) + (WatchOffered ? 2 : 0) + (scrolls ? 4 : 0) + (web ? 8 : 0) + src * 16;
            sig = sig * 31 + _restartKey.text.GetHashCode();
            sig = sig * 31 + _watchKey.text.GetHashCode();
            sig = sig * 31 + _hideKey.text.GetHashCode();
            sig = sig * 31 + _upKey.text.GetHashCode();
            sig = sig * 31 + _downKey.text.GetHashCode();
            sig = sig * 31 + _webKey.text.GetHashCode();
            sig = sig * 31 + _srcKey.text.GetHashCode();
            float f = HudUi.F;
            bool same = ReferenceEquals(_result, _keyFitFor) && w == _keyFitW && f == _keyFitF;
            if (same && sig == _keyFitSig) return _keyFit;
            // on one finish the keys only get smaller: a link that arrives or SEND turned SENT makes no jump back
            int from = same ? _keyFit : KeyWordPx;
            _keyFitFor = _result; _keyFitSig = sig; _keyFitW = w; _keyFitF = f;
            _keyFit = KeyWordPx;
            for (int size = from; size >= KeyWordMin && size * f >= KeyScreenMin; size--)
            {
                _resKeyWords.fontSize = size;
                bool fits = KeysWidth(scrolls, src, web, size / (float)KeyWordPx) <= w;
                _resKeyWords.fontSize = KeyWordPx;
                if (fits) { _keyFit = size; break; }
            }
            return _keyFit;
        }

        private float KeysWidth(bool scrolls, int src, bool web, float k)
        {
            float gap = Mathf.Round(KeyGap * k), w = 0f;
            if (_timer.CanRestartSpot && _restartKey.text.Length > 0) w += KeyHintWidth(_restartKey, null, RestartText) + gap;
            if (WatchOffered && _watchKey.text.Length > 0) w += KeyHintWidth(_watchKey, null, WatchText) + gap;
            if (_hideKey.text.Length > 0) w += KeyHintWidth(_hideKey, null, HideText) + gap;
            if (scrolls && _upKey.text.Length > 0) w += KeyHintWidth(_upKey, _downKey, ScrollText) + gap;
            if (w > 0f) w -= gap;
            float right = src == 1 ? KeyHintWidth(_srcKey, null, SrcText) : src == 2 ? CrispText.CalcSize(SentStyle(), SrcSentText).x + 4f : 0f;
            if (web) right += KeyHintWidth(_webKey, null, WebText) + (right > 0f ? Mathf.Round(RightKeyGap * k) : 0f);
            return right > 0f ? w + (w > 0f ? RightKeyRoom : 0f) + right : w;
        }

        private GUIStyle SentStyle()
        {
            if (_resSentStyle != null) return _resSentStyle;
            _resSentStyle = UiKit.Style(_resKeyWords);
            _resSentStyle.fontSize = 13;
            _resSentStyle.normal.textColor = new Color(1f, 1f, 1f, 0.6f);
            return _resSentStyle;
        }

        // `k`: the keys' size against the full one; their gaps shrink with the words.
        private float DrawKeysAt(float x, float y, float w, bool scrolls, bool draw, float k)
        {
            float fx = x, gap = Mathf.Round(KeyGap * k), rightGap = Mathf.Round(RightKeyGap * k);
            if (_timer.CanRestartSpot) LeftKey(ref fx, ref y, x, w, gap, _restartKey, null, RestartText, draw);
            if (WatchOffered) LeftKey(ref fx, ref y, x, w, gap, _watchKey, null, WatchText, draw);
            LeftKey(ref fx, ref y, x, w, gap, _hideKey, null, HideText, draw);
            if (scrolls) LeftKey(ref fx, ref y, x, w, gap, _upKey, _downKey, ScrollText, draw);

            // the right-hand keys (mock T-1010 FINISHED: 34 px apart)
            int src = SrcFooter();
            float srcW = src == 1 ? KeyHintWidth(_srcKey, null, SrcText) : src == 2 ? CrispText.CalcSize(SentStyle(), SrcSentText).x + 4f : 0f;
            bool web = _resLink.Length > 0 && _webKey.text.Length > 0;
            float webW = web ? KeyHintWidth(_webKey, null, WebText) : 0f;
            float rightW = srcW + webW + (srcW > 0f && webW > 0f ? rightGap : 0f);
            if (rightW > 0f && fx > x && fx - gap + RightKeyRoom + rightW > x + w + 0.5f) { fx = x; y += KeyRowH; }
            if (draw && rightW > 0f)
            {
                float rx = Mathf.Max(x, x + w - rightW);
                if (web)
                {
                    KeyHint(rx, y, _webKey, null, WebText);
                    rx += webW + rightGap;
                }
                if (src == 1) KeyHint(rx, y, _srcKey, null, SrcText);
                else if (src == 2) CrispText.Label(new Rect(rx, y, srcW, 24f), SrcSentText, SentStyle());
            }
            return y + KeyRowH;
        }

        // One key at the left, on the next row when this one is full; an unbound key has none.
        private void LeftKey(ref float fx, ref float y, float x, float w, float gap, GUIContent key, GUIContent key2, GUIContent words, bool draw)
        {
            if (key.text.Length == 0) return;
            float kw = KeyHintWidth(key, key2, words);
            if (fx > x && fx + kw > x + w + 0.5f) { fx = x; y += KeyRowH; }
            if (draw) KeyHint(fx, y, key, key2, words);
            fx += kw + gap;
        }

        private void DrawDeltaLine(float x, float y, float w)
        {
            SplitStyles s = _timer.Styles;
            if (_resLineColour == null || _resLineColourFor != s.ColourVersion)
            {
                _resLineColourFor = s.ColourVersion;
                _resLineColour = new GUIStyle[s.Colour.Length];
                for (int i = 0; i < _resLineColour.Length; i++)
                {
                    _resLineColour[i] = UiKit.Style(_resLineValue);
                    _resLineColour[i].normal.textColor = s.Colour[i].normal.textColor;
                }
            }
            CrispText.Label(new Rect(x, y, w - 90f, LineH), DeltaLabel, _resLabel);
            CrispText.Label(new Rect(x, y, w, LineH), _resCells[ColDelta], _resLineColour[(int)_resDeltaColour[0]]);
        }

        private void DrawLine(float x, float y, float w, GUIContent label, GUIContent value)
        {
            CrispText.Label(new Rect(x, y, w - 90f, LineH), label, _resLabel);
            // The whole row, right-aligned: a long value is cut only where it meets its label.
            CrispText.Label(new Rect(x, y, w, LineH), value, _resLineValue);
        }

        private static void Band(Rect r, Color c)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            Color before = GUI.color;
            GUI.color = c;
            WinPx.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = before;
        }

        // A key cap (an outlined box with the key's name), a second one when
        // given, then the words; returns where the next starts.
        private float KeyHint(float x, float y, GUIContent key, GUIContent key2, GUIContent words)
        {
            x = KeyCapAt(x, y, key);
            if (key2 != null && key2.text.Length > 0) x = KeyCapAt(x + 4f, y, key2);
            float tw = CrispText.CalcSize(_resKeyWords, words).x + 4f;
            CrispText.Label(new Rect(x + 8f, y, tw, 24f), words, _resKeyWords);
            return x + 8f + tw;
        }

        private float KeyHintWidth(GUIContent key, GUIContent key2, GUIContent words)
        {
            float w = CapWidth(key);
            if (key2 != null && key2.text.Length > 0) w += 4f + CapWidth(key2);
            return w + 8f + CrispText.CalcSize(_resKeyWords, words).x + 4f;
        }

        private static readonly Color CapEdge = new Color(1f, 1f, 1f, 0.28f);   // mock T-1010 .key

        private float CapWidth(GUIContent key) { return Mathf.Max(20f, CrispText.CalcSize(_resCap, key).x + 10f); }

        private float KeyCapAt(float x, float y, GUIContent key)
        {
            float cw = CapWidth(key);
            Rect cap = new Rect(x, y + 3f, cw, 18f);
            // the mock's cap: a 1 px light edge (UiKit.Outline is the gold 2 px focus ring: it read as lit, author 2026-12-21)
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                Color old = GUI.color;
                GUI.color = CapEdge;
                WinPx.Frame(cap, 1f, Texture2D.whiteTexture);
                GUI.color = old;
            }
            CrispText.Label(cap, key, _resCap);
            return x + cw;
        }

        /// `editing`: Edit HUD mode - the panel shows while its page is open
        /// (the timer stays on screen; T-0743), with sample numbers when no
        /// run has finished; it moves by its body and sizes by its right edge.
        private void DrawResults(bool editing)
        {
            bool real = OnScreen;
            bool picked = editing && _resultsCfg.Value && Host.Hud.Widgets.IsPicked(this);
            if (!editing && _resResizing != 0) EndResultsResize();
            if (!real && !picked)
            {
                if (_resDragging) EndResultsDrag();   // hidden mid-drag (the edit ended)
                return;
            }
            // Picked with no finished run up (a hidden one shows): the sample.
            if (!real && !Finished) FillResultSample();
            else RefreshResultTexts();
            _timer.Styles.Ensure();
            EnsureResultStyles();
            EnsureRowStyles();
            // The time's digits kept in the font's texture at its size (gotcha 107).
            CrispText.Keep(_resHeadStyle, "0123456789:.");

            float w = ResPanelW(_resResizing != 0 ? _resLiveW : _resWidth.Value, 360f);
            float inner = w - 2f * PadX;
            float h = ResultsBody(0f, 0f, inner, false) + 2f * PadY;
            float x, y;
            if (_resResizing != 0) { x = _resResizeX; y = _resResizeY; }
            else
            {
                float px = _resDragging ? _resDragX : HudUi.PosX(_resX.Value, w);
                float py = _resDragging ? _resDragY : HudUi.PosY(_resY.Value);
                x = px < 0f && !_resDragging ? (HudUi.VW - w) * 0.5f : Mathf.Clamp(px, 0f, Mathf.Max(0f, HudUi.VW - w));
                y = Mathf.Clamp(py, 0f, Mathf.Max(0f, HudUi.VH - h));
            }
            Rect panel = new Rect(x, y, w, h);
            _resDrawn = panel;
            _resDrawnFrame = Time.frameCount;
            if (editing) Host.Hud.Widgets.ReportPiece(ResultsPiece, panel);   // the others snap to it (T-0020)

            MainWindowModule main = Host != null ? Host.Find<MainWindowModule>() : null;
            Event e = Event.current;
            bool overWindow = main != null && e != null && Host.Hud.Settings.Virtual(main.ScreenRect).Contains(e.mousePosition);
            if (editing) HandleResultsResize(panel, overWindow, picked);
            // Edit HUD only: the F2 window or the pause menu alone is not a
            // drag mode (author, 2026-10-11, T-0317).
            if (_resResizing == 0) HandleResultsDrag(panel, overWindow, editing);

            // Flat black, .86 by default (mock): the rows read over a bright forest.
            if (ResOpacity > 0.004f) Band(panel, new Color(0f, 0f, 0f, Mathf.Clamp01(ResOpacity)));
            // The picked finish screen has a dashed frame, sized from any edge
            // or corner; the others have none (T-0743, mock rev 3b).
            if (picked || _resDragging) EditRows.DashedFrame(panel);
            ResultsBody(x + PadX, y + PadY, inner, true);
            if (editing && _resSample) DrawSampleTag(panel);
            // Edit HUD's picked panel (the sample too): the wheel over it scrolls the list one row a step,
            // as the arrows do on the live one (T-0999; the cursor is free there, the arrows are not).
            // (not where the F2 window covers it: its own list takes that wheel; the rows ScrollBy clamps to)
            if (picked && !overWindow && e != null && e.type == EventType.ScrollWheel && e.delta.y != 0f && panel.Contains(e.mousePosition)
                && TimerLayout.MaxScroll(_resRows, _resRowsCfg.Value) > 0)
            {
                ScrollBy(e.delta.y > 0f ? 1 : -1);
                e.Use();
            }
        }

        // --- the finished run's texts, at the panel's Decimals ----------------------------

        private void BuildResult()
        {
            // One precision for the whole panel (author, 2026-10-05: an 11.331 PB
            // "by 0.03 (was 11.37)" read wrong): its own setting (T-0337).
            int p = Mathf.Clamp(_resDecimals.Value, 0, 3);
            Source s = _resFrom;
            _resShownDecimals = p;
            _resShownLoad = _resLoadAlways.Value;
            _result = s.ResumedFrom >= 0
                ? RunResults.BuildPractice(s.Before, s.Compare, s.CompareIsPb, s.CompareName, s.Times, s.Names, s.ResumedFrom, p, p)
                : RunResults.Build(s.Before, s.Compare, s.CompareIsPb, s.CompareName, s.Times, s.Names, p, p);
            _result.LoadLine = RunResults.LoadLine(s.Duration, s.Loads, s.LoadTime, p, _resShownLoad);
        }

        private void FillResultTexts()
        {
            Source s = _resFrom;
            // the big time and the load-removed one keep 2 decimals at least (TimerLayout.HeadlineDecimals)
            _resHeadline.text = _result.Headline;
            _resLoadValue.text = _result.LoadLine.Length > 0
                ? SplitTable.Time(LoadClock.Without(s.Duration, s.Loads > 0 ? s.LoadTime : 0f), TimerLayout.HeadlineDecimals(_resShownDecimals)) : "";
            _resLineValues[0].text = _result.BestPossible;
            for (int r = 0; r < _result.Rows.Length; r++)
            {
                ResultRow row = _result.Rows[r];
                _resCells[r * ResCols + ColSplit].text = row.Time;
                _resCells[r * ResCols + ColDelta].text = row.Delta;
                _resCells[r * ResCols + ColSegment].text = row.Segment;
                _resCells[r * ResCols + ColBest].text = row.BestSegment;
                _resCells[r * ResCols + ColSavedLost].text = row.SavedLost;
            }
        }

        // Decimals or Load-removed time changed with the finished run up: written again (T-2521).
        private void RefreshResultTexts()
        {
            if (_resSample || _resFrom == null) return;
            if (_resShownDecimals == Mathf.Clamp(_resDecimals.Value, 0, 3) && _resShownLoad == _resLoadAlways.Value) return;
            BuildResult();
            FillResultTexts();
        }

        // --- sample numbers (Edit HUD with no finished run, T-0743) ----------------------

        private bool _resSample;
        private int _resSampleDecimals = -1;
        private bool _resSampleLoad;
        private Rect _resDrawn;
        private int _resDrawnFrame = -100;
        private static readonly string[] SampleNames = { "PLANE", "CAVE 2", "KEYCARD", "SINKHOLE", "END" };
        private static readonly string[] SampleSplit = { "0:40.100", "3:05.100", "6:41.000", "8:50.200", "11:08.497" };
        private static readonly string[] SampleDelta = { "-1.200", "+1.900", "-5.600", "-9.200", "-12.403" };
        private static readonly string[] SampleSegment = { "0:40.100", "2:25.000", "3:35.900", "2:09.200", "2:18.297" };
        private static readonly string[] SampleSavedLost = { "1.200", "3.100", "7.500", "3.600", "3.203" };
        private static readonly SplitColour[] SampleColour = { SplitColour.AheadGaining, SplitColour.BehindLosing, SplitColour.Gold, SplitColour.Gold, SplitColour.AheadGaining };
        private static readonly string[] SampleLines = { "10:52.310", "4 (2 FINISHED)", "38%", "2:14:05", "2" };
        private static readonly GUIContent SampleText = new GUIContent("SAMPLE");
        private GUIStyle _resSampleStyle;

        /// Made-up numbers in the fields the panel draws from, while no
        /// finished run is up (a real finish writes over them: Show).
        private void FillResultSample()
        {
            int dec = Mathf.Clamp(_resDecimals.Value, 0, 3);
            bool load = _resLoadAlways.Value;
            if (_resSample && _resSampleDecimals == dec && _resSampleLoad == load) return;   // refilled when Decimals (T-0836) or Load-removed time (T-0859) changes
            _resSample = true;
            _resSampleDecimals = dec;
            _resSampleLoad = load;
            int shown = SampleNames.Length;
            // the headline keeps 2 decimals at least, as the real one (T-0859)
            _result = new RunResult { Headline = TimerLayout.SampleDecimals(SampleSplit[shown - 1], TimerLayout.HeadlineDecimals(dec)), NewPb = true, Golds = 2 };
            _resOutcome = null;
            _resReasons.Clear();
            _resReasonsWhen.Clear();
            _resTitle.text = "Any%";
            _resVs.text = TimerLayout.VsLine("", true);
            _resHeadline.text = _result.Headline;
            _resTag.text = PbTag.text;
            // Load-removed time ticked: its line, as after a run with no loads (T-0859)
            _resLoadValue.text = load ? TimerLayout.SampleDecimals(SampleSplit[shown - 1], TimerLayout.HeadlineDecimals(dec)) : "";
            _resRunMode.text = "";
            _resLink = "";
            _resShownDecimals = dec;
            _resHasCompare = true;   // the sample is compared, so a ticked Delta column draws (T-0836)
            _resRows = shown;
            _resOneSplit = false;   // the sample has its splits
            _resScroll = 0;
            while (_resNames.Count < shown) _resNames.Add(new GUIContent(""));
            while (_resCells.Count < shown * ResCols) _resCells.Add(new GUIContent(""));
            if (_resDeltaColour.Length != shown)
            {
                _resDeltaColour = new SplitColour[shown];
                _resSavedLost = new int[shown];
                _resGold = new bool[shown];
            }
            for (int r = 0; r < shown; r++)
            {
                _resNames[r].text = SampleNames[r];
                _resCells[r * ResCols + ColSplit].text = TimerLayout.SampleDecimals(SampleSplit[r], dec);
                _resCells[r * ResCols + ColDelta].text = TimerLayout.SampleDecimals(SampleDelta[r], dec);
                _resCells[r * ResCols + ColSegment].text = TimerLayout.SampleDecimals(SampleSegment[r], dec);
                _resCells[r * ResCols + ColBest].text = TimerLayout.SampleDecimals(SampleSegment[r], dec);
                _resCells[r * ResCols + ColSavedLost].text = TimerLayout.SampleDecimals(SampleSavedLost[r], dec);
                _resDeltaColour[r] = SampleColour[r];
                _resSavedLost[r] = r == 1 ? 1 : -1;
                _resGold[r] = SampleColour[r] == SplitColour.Gold;
            }
            for (int i = 0; i < ResLines && i < SampleLines.Length; i++) _resLineValues[i].text = TimerLayout.SampleDecimals(SampleLines[i], dec);
        }

        private void DrawSampleTag(Rect panel)
        {
            if (_resSampleStyle == null)
            {
                _resSampleStyle = UiKit.Style(_resVsStyle);
                _resSampleStyle.fontStyle = FontStyle.Bold;
                _resSampleStyle.alignment = TextAnchor.MiddleCenter;
                _resSampleStyle.normal.textColor = UiKit.TextColour;
            }
            float tw = CrispText.CalcSize(_resSampleStyle, SampleText).x + 12f;
            Rect r = new Rect(panel.xMax - tw, panel.y - 22f, tw, 16f);
            Band(r, new Color(0f, 0f, 0f, 0.7f));
            CrispText.Label(r, SampleText, _resSampleStyle);
        }

        // Edit HUD, the picked finish screen (T-0743, mock rev 3b): any edge
        // or corner of its dashed frame sizes it - the sides its width, the
        // top and bottom how many rows show before it scrolls. Written on release.
        private int _resResizing;   // EditRows.FrameEdges: 1 right, 4 left, 2 bottom, 8 top
        private float _resResizeX, _resResizeY, _resLiveW, _resResizeStartW, _resResizeStartX, _resResizeStartY;
        private Vector2 _resResizeStart;
        private int _resLiveRows, _resResizeStartRows;
        private int ResRowsNow { get { return (_resResizing & 10) != 0 ? _resLiveRows : _resRowsCfg.Value; } }

        private void HandleResultsResize(Rect panel, bool overWindow, bool picked)
        {
            Event e = Event.current;
            if (e == null) return;
            Vector2 m = e.mousePosition;
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button != 0 || _resDragging || overWindow || !picked || _resResizing != 0) return;
                    int edges = EditRows.FrameEdges(panel, m, EdgeGrab);
                    if (edges == 0) return;
                    _resResizing = edges;
                    _resResizeStart = m;
                    _resResizeX = _resResizeStartX = panel.x;
                    _resResizeY = _resResizeStartY = panel.y;
                    _resLiveW = _resResizeStartW = panel.width;
                    _resLiveRows = _resResizeStartRows = Mathf.Clamp(_resRowsCfg.Value, MinResRows, MaxResRows);
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (_resResizing == 0) return;
                    float dx = m.x - _resResizeStart.x;
                    float minW = ResPanelW(300f, 300f);   // not under the ticked columns' width (T-0861)
                    if ((_resResizing & 1) != 0)
                        _resLiveW = Mathf.Clamp(Mathf.Round(_resResizeStartW + dx), minW, Mathf.Max(minW, HudUi.VW - _resResizeX));
                    if ((_resResizing & 4) != 0)
                    {
                        float right = _resResizeStartX + _resResizeStartW;   // the right edge stays put
                        _resLiveW = Mathf.Clamp(Mathf.Round(_resResizeStartW - dx), minW, Mathf.Max(minW, right));
                        _resResizeX = right - _resLiveW;
                    }
                    int dr = Mathf.RoundToInt((m.y - _resResizeStart.y) / ResRowH);
                    if ((_resResizing & 2) != 0) _resLiveRows = Mathf.Clamp(_resResizeStartRows + dr, MinResRows, MaxResRows);
                    if ((_resResizing & 8) != 0)
                    {
                        _resLiveRows = Mathf.Clamp(_resResizeStartRows - dr, MinResRows, MaxResRows);
                        _resResizeY = Mathf.Max(0f, _resResizeStartY - (_resLiveRows - _resResizeStartRows) * ResRowH);
                    }
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (_resResizing == 0) return;
                    EndResultsResize();
                    e.Use();
                    break;
            }
        }

        // One file write for the values.
        private void EndResultsResize()
        {
            int edges = _resResizing;
            float columnsMin = ResPanelW(300f, 300f);   // with the live rows, as the drag's floor (before the resize ends)
            _resResizing = 0;
            ConfigFile c = Ctx.Config;
            bool saveEach = c.SaveOnConfigSet;
            c.SaveOnConfigSet = false;
            _resY.Value = Mathf.Round(HudUi.ToRefY(_resResizeY));   // saved in reference pixels (T-0318)
            // the width only when a side moved; at the columns' own width (the panel widened
            // to them, T-0861) the saved width stays, so unticking columns brings it back
            if ((edges & 5) != 0) _resWidth.Value = TimerLayout.ResultWidthSaved(_resWidth.Value, _resLiveW, columnsMin);
            if ((edges & 10) != 0) _resRowsCfg.Value = _resLiveRows;
            // last: the place is read back with the width the saved width and rows give, not the live one (T-1615)
            _resX.Value = HudUi.ToRefX(_resResizeX, ResPanelW(_resWidth.Value, 360f));
            c.SaveOnConfigSet = saveEach;
            c.Save();
            _resScroll = TimerLayout.ClampScroll(_resScroll, _resRows, _resRowsCfg.Value);
            Ctx.Log.LogInfo("Results panel resized to " + Mathf.RoundToInt(_resLiveW) + " px wide (saved " + Mathf.RoundToInt(_resWidth.Value) + "), " + _resRowsCfg.Value + " rows.");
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
            float w = ResPanelW(_resWidth.Value, 360f);   // as drawn
            _resX.Value = HudUi.ToRefX(Mathf.Clamp(_resDragX, 0f, Mathf.Max(0f, HudUi.VW - w)), w);
            _resY.Value = HudUi.ToRefY(Mathf.Max(0f, _resDragY));
            Ctx.Log.LogInfo("Results panel moved to (" + Mathf.RoundToInt(_resX.Value) + ", " + Mathf.RoundToInt(_resY.Value) + ").");
        }

        // Drawn before the practice file's replay bar (registered after this).
        public override void DrawScreen()
        {
            Matrix4x4 outer = Host.Hud.Settings.BeginScaled();
#if DEV
            bool shown = OnScreen && Event.current != null && Event.current.type == EventType.Repaint;
            if (shown) FinishFrame.CardBegins();
#endif
            try { DrawResults(HudEditing); }
            finally
            {
                GUI.matrix = outer;
#if DEV
                if (shown) FinishFrame.CardEnds(Prepared);
#endif
            }
        }

        // --- The card made ready ahead of a finish (T-2650) -------------------------------
        // Its first drawing builds its styles, compiles its code and puts each of its letter sizes into the
        // font's texture, which may be rebuilt for it (gotcha 107: 20 ms once). That was in the frame of the
        // finish, with a player looking. So the sample is drawn below the screen's edge once, at the title screen,
        // and again in the wait for a start when the font lost its letters since. Never while a run is timed.

        private bool _cardDrawn, _cardCold = true, _cardFailed;
        private Font _cardFont;
        private float _cardScale, _cardNext;
        private const float CardEvery = 30f;   // s: a font that keeps losing them is not asked in every frame

        private bool Prepared { get { return _cardDrawn && !_cardCold && _cardScale == HudUi.F; } }

        private void OnFontRebuilt(Font f)
        {
            if (ReferenceEquals(f, _cardFont)) _cardCold = true;
        }

        /// With the overlay's HUD off the screen too (a loading screen, the title): the best time for it.
        public override void DrawScreenAlways()
        {
            if (_cardFailed || Event.current == null || Event.current.type != EventType.Repaint) return;
            if (_resultsOpen || HudEditing || Prepared || !_resultsCfg.Value) return;
            RunRecorder.RunState state = _timer.Run.Recorder.State;
            if (state == RunRecorder.RunState.Running || (_cardDrawn && state != RunRecorder.RunState.Armed)) return;
            float from = Time.realtimeSinceStartup;
            if (from < _cardNext) return;
            _cardNext = from + CardEvery;
            Matrix4x4 outer = Host.Hud.Settings.BeginScaled();
            try
            {
                PrepareCard();
                Ctx.Log.LogInfo("Results panel: made ready ahead of a finish in " + ((Time.realtimeSinceStartup - from) * 1000f).ToString("0.0") + " ms.");
            }
            catch (System.Exception e)
            {
                _cardFailed = true;   // the finish draws it as it would have: from the first style
                _resHeadStyle = null;
                _rName = null;
                Ctx.Log.LogWarning("Results panel: not made ready ahead of a finish: " + e.Message);
            }
            finally { GUI.matrix = outer; }
        }

        private void PrepareCard()
        {
            _timer.Styles.Ensure();
            EnsureResultStyles();
            EnsureRowStyles();
            _cardFont = _resHeadStyle.font != null ? _resHeadStyle.font : GUI.skin.font;
            _cardScale = HudUi.F;
            _cardDrawn = true;
            CrispText.Keep(_resHeadStyle, "0123456789:.");
            GUIStyle[] words = { _resTitleStyle, _resVsStyle, _resTagPlain, _resHeading, _resLabel, _resLineValue, _resCap, _resKeyWords, _rName, _rCell };
            for (int i = 0; i < words.Length; i++) CrispText.Keep(words[i], HudWidgets.KeptGlyphs);
            FillResultSample();
            float w = ResPanelW(_resWidth.Value, 360f) - 2f * PadX, y = HudUi.VH + 50f;
            ResultsBody(0f, y, w, false);
            ResultsBody(0f, y, w, true);
            KeyHint(0f, y, new GUIContent("F3"), null, HideText);   // the keys have their names from a finish on: one of its own here
            _cardCold = false;   // last: its own letters may have rebuilt the texture on the way
        }

        // --- Edit HUD's Finish screen page (T-0743) --------------------------------------

        private static readonly GUIContent ResultsPanelText = new GUIContent("Finish screen");
        private readonly GUIContent _resRowsShown = new GUIContent("");
        private int _resRowsShownFor = -1;
        private static readonly GUIContent[] DecimalChoices = { new GUIContent("0"), new GUIContent("1"), new GUIContent("2"), new GUIContent("3") };
        private readonly GUIContent _resOpText = new GUIContent("");
        private int _resOpShown = -1;
        private const int MinResRows = 3, MaxResRows = 40;
        private static readonly int[] PageLineOrder = { 0, 2, 1, 3, 4 };

        public int ElementOrder { get { return 1; } }
        /// Row r's name as drawn: cut with "..." to `room` (the gap before the
        /// numbers kept), measured only when the name, the room or the size moved.
        private GUIContent ResName(int r, float room)
        {
            while (_resShown.Count <= r) { _resShown.Add(new GUIContent("")); _resCuts.Add(new CutMemo(true)); }
            if (_resNameWidth == null) _resNameWidth = ResNameWidth;
            if (_resCuts[r].Update(_resNames[r].text, Mathf.Floor(room), _rName.fontSize, _resNameWidth))
                _resShown[r].text = _resCuts[r].Text;
            return _resShown[r];
        }

        private float ResNameWidth(string s)
        {
            _resNameMeasure.text = s;
            return CrispText.CalcSize(_rName, _resNameMeasure).x;
        }

        public GUIContent ElementName { get { return ResultsPanelText; } }
        public bool ElementOn { get { return _resultsCfg.Value; } }
        public GUIContent ElementSummary { get { return GUIContent.none; } }
        /// The panel as drawn this frame or the last; empty once it closes,
        /// so the held 100% list does not keep room for it (T-0769).
        public Rect ElementRect { get { return Time.frameCount - _resDrawnFrame <= 2 ? _resDrawn : new Rect(); } }

        public void SetElementOn(bool on)
        {
            if (_resultsCfg.Value == on) return;
            _resultsCfg.Value = on;
            if (!on) CloseResults();
        }

        public float DrawElementPage(float y, float w)
        {
            return Ctx.Settings.DrawPageAt(SettingsPages.EditResults, 0f, y, w);
        }

        // The Finish screen page's rows, declared once (T-0957).
        private GUIContent ResRowsShownNow()
        {
            int rows = _resRowsCfg.Value;
            if (rows != _resRowsShownFor) { _resRowsShownFor = rows; _resRowsShown.text = rows.ToString(); }
            return _resRowsShown;
        }
        private bool CanFewerResRows() { return _resRowsCfg.Value > MinResRows; }
        private bool CanMoreResRows() { return _resRowsCfg.Value < MaxResRows; }
        private void StepResRows(int step)
        {
            _resRowsCfg.Value = Mathf.Clamp(_resRowsCfg.Value + step, MinResRows, MaxResRows);
            _resScroll = TimerLayout.ClampScroll(_resScroll, _resRows, _resRowsCfg.Value);
            Ctx.Log.LogInfo("Results panel: " + _resRowsCfg.Value + " splits shown.");
        }
        private int ResDecimalsNow() { return Mathf.Clamp(_resDecimals.Value, 0, 3); }
        private void SetResDecimals(int rd) { if (rd != _resDecimals.Value) _resDecimals.Value = rd; }
        private float ResOpacityNow() { return ResOpacity; }
        private GUIContent ResOpacityShown()
        {
            int op = Mathf.RoundToInt(ResOpacity * 100f);
            if (op != _resOpShown) { _resOpShown = op; _resOpText.text = op + "%"; }   // the mock reads 62% (T-0895)
            return _resOpText;
        }
        private void SetResOpacity(float v)
        {
            _resOpNow = Mathf.Round(v * 100f) / 100f;
            _resOpPending = true;
            _resOpWriteAt = Time.unscaledTime + 0.5f;
        }

        private void DeclareEditRows(SettingsRegistry s)
        {
            s.PageBands(SettingsPages.EditResults, EditRows.BandGap, EditRows.BandGap);
            s.Stepper(this, SettingGroups.ResultsTop, 10, "edit.results.rows", "Rows before it scrolls", ResRowsShownNow, CanFewerResRows, CanMoreResRows, StepResRows).Rows(MenuRows.SideRow);
            s.Choice(this, SettingGroups.ResultsTop, 20, "edit.results.decimals", "Decimals", DecimalChoices, ResDecimalsNow, SetResDecimals).Rows(MenuRows.SideRow).SetOnLit();
            s.Fraction(this, SettingGroups.ResultsTop, 30, "edit.results.backdrop", "Backdrop", ResOpacityNow, ResOpacityShown, 0f, 100f, SetResOpacity).Rows(MenuRows.SideRow);
            for (int c = 0; c < ResCols; c++)
                s.Tick(this, SettingGroups.ResultsColumns, 10 + c, "edit.results.col" + c, ResColNames[c], _resColCfg[c]).Rows(MenuRows.SideRow).Silent();
            for (int k = 0; k < ResLines; k++)
            {
                int i = PageLineOrder[k];   // the mock's order: Best possible time, PB chance, Attempts, Total playtime
                if (!TimerLayout.ResultLineOffered(i)) continue;   // Golds cut to the mock (T-0849)
                s.Tick(this, SettingGroups.ResultsLines, 10 + k, "edit.results.line" + i, i == LinePbChance ? "PB chance" : ResLineNames[i], _resLineCfg[i]).Rows(MenuRows.SideRow).Silent();
            }
            s.Tick(this, SettingGroups.ResultsLines, 100, "edit.results.load", "Load-removed time, even with no loads", _resLoadAlways).Rows(MenuRows.SideRow).Silent();
        }
    }
}
