using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // The splits panel on screen (split from RunTimerModule.Splits.cs, T-1023):
    // its styles, the clock, the panel, the Edit HUD sample, drag and resize,
    // docked rows. The table's state and text: RunTimerModule.Splits.cs.
    public sealed partial class RunTimerModule
    {
        // --- drawing ---------------------------------------------------------------
        //
        // The timer as in the mock (T-0742, docs/mocks/T-0712-timer.html rev
        // 3c): the category as the title with the comparison under it, the
        // splits (names in capitals, the current one on a band, the ones to
        // come faded), the clock under them, then the summary lines the
        // runner ticked. Three looks (TimerLook): the panel, a compact
        // right-aligned list, the clock alone. Every text has the HUD's dark
        // outline (CrispText), so it reads over sky with no backdrop.

        // The mock's sizes at 1920x1080 (rev 3c CSS), where a HUD pixel is a screen pixel.
        private const float RowH = 34f, TimerH = 56f, PadX = 17f, PadTop = 10f;
        private const float TitleH = 30f, VsH = 18f, HeadingH = 20f, LineH = 23f;
        private const float RightMargin = 40f;   // a panel against the right edge (mock: right 40)
        private const float MinPanelW = 160f, MaxPanelW = 900f;
        private const int MinPanelRows = 2, MaxPanelRows = 40;
        private const float EdgeGrab = 6f;

        private TimerLook Look { get { return TimerLayout.ParseLook(_lookCfg != null ? _lookCfg.Value : null); } }

        // The timer's own sizes (the shared Styles stay the replay bar's and
        // the line marks'): rebuilt when the colours change.
        private GUIStyle _tTitle, _tTitleR, _tVsR, _tAbortedR, _tVs, _tAborted, _tCount, _tName, _tNameDim, _tCell, _tCellDim, _tHeading, _tHeadingL, _tLineLabel, _tLineValue, _tLinePrevious;
        private GUIStyle[] _tColour, _tColourDim;
        private int _tStylesFor = -1;
        private static readonly Color AbortRed = new Color(1f, 0.3f, 0.25f, 1f);
        private static readonly Color StoppedGrey = new Color(0.62f, 0.62f, 0.62f, 1f);
        // Rows to come: 0.8 white, solid so the outline holds over foliage
        // (half alpha measured 1.6:1 there, ux runs 25-28 finding 2; the
        // mock's #b9b9b9 = .73 measured 2.3:1 over a lit panel at 1366, run 30).
        private const float FadeShade = 0.8f;

        private void EnsureTimerStyles()
        {
            Styles.Ensure();
            if (_tStylesFor == Styles.ColourVersion && _tTitle != null) return;
            _tStylesFor = Styles.ColourVersion;
            _tTitle = UiKit.Style(Styles.Name);
            _tTitle.fontSize = 24;
            _tVs = UiKit.Style(Styles.Name);
            _tVs.fontSize = 14;
            _tVs.normal.textColor = UiKit.HudDim;
            _tAborted = UiKit.Style(_tVs);
            _tAborted.fontStyle = FontStyle.Bold;
            _tAborted.normal.textColor = AbortRed;
            _tTitleR = Right(_tTitle);
            _tVsR = Right(_tVs);
            _tAbortedR = Right(_tAborted);
            _tCount = UiKit.Style(_tVs);
            _tCount.alignment = TextAnchor.MiddleRight;
            _tName = UiKit.Style(Styles.Name);
            _tName.fontSize = 17;
            _tNameDim = Faded(_tName);
            _tCell = UiKit.Style(Styles.Cell);
            _tCell.fontSize = 17;
            _tCellDim = Faded(_tCell);
            _tHeading = UiKit.Style(_tCount);
            _tHeading.fontSize = 12;
            _tHeadingL = UiKit.Style(_tHeading);
            _tHeadingL.alignment = TextAnchor.MiddleLeft;
            _tLineLabel = UiKit.Style(_tVs);
            _tLineValue = UiKit.Style(Styles.Cell);
            _tLineValue.fontSize = 14;
            _tLinePrevious = UiKit.Style(_tLineValue);
            _tColour = new GUIStyle[Styles.Colour.Length];
            _tColourDim = new GUIStyle[Styles.Colour.Length];
            for (int i = 0; i < _tColour.Length; i++)
            {
                _tColour[i] = UiKit.Style(_tCell);
                _tColour[i].normal.textColor = Styles.Colour[i].normal.textColor;
                _tColourDim[i] = Faded(_tColour[i]);
            }
            _timerStyle = null;   // the clock's colours too
        }

        private static GUIStyle Right(GUIStyle s)
        {
            GUIStyle r = UiKit.Style(s);
            r.alignment = TextAnchor.MiddleRight;
            return r;
        }

        private static GUIStyle Faded(GUIStyle s)
        {
            GUIStyle f = UiKit.Style(s);
            Color c = s.normal.textColor;
            f.normal.textColor = new Color(c.r * FadeShade, c.g * FadeShade, c.b * FadeShade, c.a);
            return f;
        }

        // The runner's colours, read again only when a setting changed.
        private string _aheadSeen, _behindSeen, _goldSeen;

        private void RefreshColours()
        {
            if (_aheadCfg == null) return;
            string a = _aheadCfg.Value, b = _behindCfg.Value, g = _goldCfg.Value;
            if (ReferenceEquals(a, _aheadSeen) && ReferenceEquals(b, _behindSeen) && ReferenceEquals(g, _goldSeen)) return;
            _aheadSeen = a;
            _behindSeen = b;
            _goldSeen = g;
            Styles.SetColours(SplitColours.Palette(HudTrend.ParseOr(a, SplitColours.DefaultAhead),
                HudTrend.ParseOr(b, SplitColours.DefaultBehind), HudTrend.ParseOr(g, SplitColours.DefaultGold)));
        }

        // --- the timer (T-0336) ------------------------------------------------------------
        //
        // LiveSplit's Timer component, in the panel by default (author,
        // 2026-10-14: built around what LiveSplit users know) or popped out:
        // then it is the HUD's Run timer value, placed on its own. Drawn every
        // frame from TimerText's characters, one cached GUIContent each, so
        // the hundredths run smoothly and nothing allocates.

        /// The clock is drawn in the splits panel (else the HUD's Run timer shows it).
        public bool TimerInPanel
        {
            get { return _splitsPanel != null && _splitsPanel.Value && (_timerInPanel.Value || !TimerLayout.ClockOnItsOwnOffered || Look == TimerLook.ClockOnly); }
        }

        private SplitColour _timerColour;
        private GUIStyle[] _timerColours;
        private readonly char[] _timerChars = new char[TimerText.MaxLength];
        private static readonly GUIContent[] TimerGlyphs = MakeTimerGlyphs();
        private const string ClockGlyphs = "0123456789:.";
        private GUIStyle _timerStyle, _timerGrey;
        private float _timerMeasuredAt = -1f, _digitW, _colonW, _dotW;

        // After the runner's abort (or a reload on death) the timer stays as
        // it was, undimmed, until the next run starts: ABORTED in red under
        // the category and the clock stopped, grey, at the abort (author,
        // 2026-12-13, mock rev 3c).
        private bool _aborted;
        private float _abortedAt;

        private void MarkAborted(bool wasRunning, float at)
        {
            if (!wasRunning) return;
            _aborted = true;
            _abortedAt = at;
            _splitsDirty = true;
        }

        private static GUIContent[] MakeTimerGlyphs()
        {
            GUIContent[] g = new GUIContent[128];
            for (int i = 0; i < ClockGlyphs.Length; i++) g[ClockGlyphs[i]] = new GUIContent(ClockGlyphs[i].ToString());
            return g;
        }

        /// What the timer shows: the running clock; between runs the time
        /// of the run whose splits the panel still shows (it finished, or
        /// was aborted), as LiveSplit keeps it until a reset; else 0.
        public float TimerSeconds(bool running)
        {
            if (_l.WatchedRun != null) return _l.WatchClock;   // watching a replay: its time (author, 2026-10-16)
            if (running) return Run.Recorder.Elapsed;
            if (_aborted) return _abortedAt;
            int n = Times.Length;
            return n > 0 && !float.IsNaN(Times[n - 1]) ? Times[n - 1] : 0f;
        }

        private void EnsureClockStyle()
        {
            if (_timerStyle != null) return;
            _timerStyle = UiKit.Style(Styles.Cell);
            _timerStyle.fontSize = 44;
            _timerStyle.fontStyle = FontStyle.Bold;
            _timerStyle.alignment = TextAnchor.MiddleCenter;
            _timerStyle.padding = new RectOffset(0, 0, 0, 0);
            _timerStyle.normal.textColor = Color.white;
            _timerColours = new GUIStyle[Styles.Colour.Length];
            for (int i = 0; i < _timerColours.Length; i++)
            {
                _timerColours[i] = UiKit.Style(_timerStyle);
                _timerColours[i].normal.textColor = Styles.Colour[i].normal.textColor;
            }
            _timerGrey = UiKit.Style(_timerStyle);
            _timerGrey.normal.textColor = StoppedGrey;
            _timerMeasuredAt = -1f;
        }

        /// The clock's width now (digits in equal cells).
        private float ClockWidth()
        {
            bool running = Run.Recorder.State == RunRecorder.RunState.Running;
            return ClockWidth(TimerSeconds(running));
        }

        private float ClockWidth(float seconds)
        {
            MeasureClock();
            int n = TimerText.Write(_timerChars, seconds, TimeDecimals.Value);
            float total = 0f;
            for (int i = 0; i < n; i++) total += CharW(_timerChars[i]);
            return total;
        }

        private void MeasureClock()
        {
            EnsureClockStyle();
            float f = GUI.matrix.m00;
            if (f == _timerMeasuredAt) return;
            _timerMeasuredAt = f;
            _digitW = 0f;
            for (char c = '0'; c <= '9'; c++) _digitW = Mathf.Max(_digitW, CrispText.CalcSize(_timerStyle, TimerGlyphs[c]).x);
            _colonW = CrispText.CalcSize(_timerStyle, TimerGlyphs[':']).x;
            _dotW = CrispText.CalcSize(_timerStyle, TimerGlyphs['.']).x;
        }

        /// The timer right-aligned in (x, y, w): digits in equal cells so
        /// they never shift while it runs.
        private void DrawTimer(float x, float y, float w)
        {
            MeasureClock();
            bool running = Run.Recorder.State == RunRecorder.RunState.Running;
            // White as in the mock (the deltas carry ahead / behind); grey once aborted.
            GUIStyle st = TimerLayout.ClockStopped(_aborted, running, _l.WatchedRun != null) ? _timerGrey
                : _clockColourCfg.Value && TimerLayout.ClockColouredOffered ? _timerColours[(int)_timerColour] : _timerStyle;
            DrawClock(x, y, w, TimerSeconds(running), st);
        }

        /// `seconds` right-aligned in (x, y, w) in `st`, digits in equal cells.
        private void DrawClock(float x, float y, float w, float seconds, GUIStyle st)
        {
            MeasureClock();
            // Every digit kept in the font's texture at this size (gotcha 107).
            CrispText.Keep(_timerStyle, ClockGlyphs);
            int n = TimerText.Write(_timerChars, seconds, TimeDecimals.Value);
            float total = 0f;
            for (int i = 0; i < n; i++) total += CharW(_timerChars[i]);
            float cx = x + Mathf.Max(0f, w - total);
            for (int i = 0; i < n; i++)
            {
                char c = _timerChars[i];
                float cw = CharW(c);
                CrispText.Label(new Rect(cx, y, cw, TimerH), TimerGlyphs[c], st);
                cx += cw;
            }
        }

        private float CharW(char c)
        {
            return c == ':' ? _colonW : c == '.' ? _dotW : _digitW;
        }

        public bool PanelShowing
        {
            get { return _splitsPanel != null && _splitsPanel.Value && Timing && (Segment != null || ViewSpot != null) && _shownRows > 0 && !_sample; }
        }

        // The panel's name as an Edit HUD piece (snapping, T-0020).
        private const string SplitsPiece = "splits";

        /// Edit HUD mode (Core/HudWidgets): the panels show even with nothing
        /// in them, with an outline and their resize edges.
        private bool HudEditing
        {
            get { return Host != null && Host.Hud.Widgets != null && Host.Hud.Widgets.Editing; }
        }

        // The size while a resize is under way, else the setting.
        private float PanelWidthNow { get { return _resizeMode != 0 ? _liveW : _panelWidth.Value; } }
        private int PanelRowsNow { get { return _resizeMode != 0 ? _liveRows : _panelRows.Value; } }

        // The panels are drawn in the scaled screen (T-0318); the replay labels
        // sit at world positions in real screen pixels, so they stay outside.
        private UiScale HudUi { get { return Host.Hud.Settings.Scale(); } }

        // Over a loading screen and on the title screen too, in a run (HudGate, T-0779).
        public override HudPiece ScreenPiece { get { return HudPiece.Timer; } }

        public override void DrawScreen()
        {
            Matrix4x4 outer = Host.Hud.Settings.BeginScaled();
            try { DrawPanels(); }
            finally { GUI.matrix = outer; }
        }

        private void DrawPanels()
        {
            bool editing = HudEditing;
            if (!editing && _resizeMode != 0) EndResize();   // the edit ended mid-gesture
            // A replay's SPLITS off hides the panel (T-0783, Core/ReplayShow).
            if (!editing && Ctx.Replay != null && Ctx.Replay.HidesSplits) { if (_dragging) EndDrag(); return; }

            // The results panel has the splits in it and used to be drawn
            // over this panel (author, 2026-10-05): this one steps aside
            // until the next run starts - except while the runner lays the
            // HUD out, when both show.
            bool real = PanelShowing && (editing || !ResultsShowing);
            if (!real && !editing && Free.Shown && !AutoTiming)
            {
                if (_dragging) EndDrag();
                DrawFreePanel();
                return;
            }
            // Switched off, it is not drawn in edit mode either: the tick in
            // the Edit HUD list is how it comes back.
            if (!real && !(editing && _splitsPanel.Value))
            {
                if (_dragging) EndDrag();   // hidden mid-drag (the edit ended)
                if (_sample) EndSample();
                return;
            }
            EnsureTimerStyles();
            // Docked HUD values show here while the panel does (T-0338).
            if (Host.Hud.Widgets != null) Host.Hud.Widgets.DockHostFrame = Time.frameCount;
            // Edit HUD with no run: the splits of the loaded segment, or sample
            // numbers that say SAMPLE (T-0743; the mock: drawn as it will look).
            if (!real && (_shownRows == 0 || _sample)) FillSample();
            RefreshClockOrder();

            TimerLook look = Look;
            float w = Mathf.Clamp(PanelWidthNow, MinPanelW, HudUi.VW);
            int rows = PanelRowsNow;
            float h = TimerBody(0f, 0f, w, rows, look, false);
            float x, y;
            if (_resizeMode != 0) { x = _resizeX; y = _resizeY; }
            else
            {
                float px = _dragging ? _dragX : HudUi.PosX(_panelX.Value, w);
                float py = _dragging ? _dragY : HudUi.PosY(_panelY.Value);
                // PanelX < 0 means "against the right edge" - but only as a
                // saved setting: a drag past the left edge must stop at 0, not
                // read as that and jump right (author, v0.24.151, windowed).
                x = px < 0f && !_dragging ? HudUi.VW - w - RightMargin : Mathf.Clamp(px, 0f, Mathf.Max(0f, HudUi.VW - w));
                y = Mathf.Clamp(py, 0f, Mathf.Max(0f, HudUi.VH - h));
            }
            Rect panel = new Rect(x, y, w, h);
            _panelDrawn = panel;
            _panelDrawnFrame = Time.frameCount;
            if (editing) Host.Hud.Widgets.ReportPiece(SplitsPiece, panel);   // the others snap to it (T-0020)

            if (editing) HandleResize(panel);
            if (_resizeMode == 0) HandleDrag(panel);

            TimerBody(x, y, w, rows, look, true);

            // The picked timer has a dashed frame, sized from any edge or
            // corner; the others have none (T-0743, mock rev 3b).
            bool picked = editing && Host.Hud.Widgets.IsPicked(this);
            if (picked || _dragging) EditRows.DashedFrame(panel);
            if (editing && _sample) DrawSampleTag(panel);
            // The size while it changes, under the panel.
            if (editing && _resizeMode != 0) CrispText.Label(new Rect(x, panel.yMax + 6f, w, RowH), _panelSizeText, Styles.Title);
        }

        // --- sample numbers (Edit HUD with no run, T-0743) ------------------------------

        private bool _sample;
        private int _samplePlaces = -1;   // the Decimals the sample was written at
        private static readonly string[] SampleNames = { "PLANE", "CAVE 2", "KEYCARD", "SINKHOLE", "END" };
        // in seconds, written at the timer's Decimals as a run's are (I-1558: at 3 the sample kept two); NaN = no delta
        private static readonly float[] SampleTimes = { 40.10f, 185.10f, 401.00f, 539.40f, 680.90f };
        private static readonly float[] SampleDeltas = { -1.20f, 1.90f, -5.60f, float.NaN, float.NaN };
        private static readonly float[] SampleSegments = { 40.10f, 145.00f, 215.90f, 138.40f, 141.50f };
        // the lines' times (Previous segment a delta), then the words of Attempts, PB chance, Total playtime
        private static readonly float[] SampleLineTimes = { -1.20f, 641.20f, 652.31f, 674.30f, 11.40f, 680.90f };
        private static readonly SplitColour[] SampleColours = { SplitColour.AheadGaining, SplitColour.BehindLosing, SplitColour.Gold, SplitColour.None, SplitColour.None };
        private static readonly string[] SampleLines = { "-1.20", "10:41.20", "10:52.31", "11:14.30", "0:11.40", "11:20.90", "4 (2 finished)", "38%", "2:14:05" };
        private static readonly GUIContent SampleText = new GUIContent("SAMPLE");
        private static readonly GUIContent SampleTitle = new GUIContent("Any%");
        private static readonly GUIContent SampleVs = new GUIContent("VS PB");

        /// Five made-up splits, the current one the fourth, in the fields the
        /// timer draws from (nothing real is there: no table). A run's first
        /// refresh writes over them (RefreshSplits clears _sample).
        private void FillSample()
        {
            int places = TimeDecimals.Value * 10 + DeltaPlaces;
            if (_sample && _samplePlaces == places) return;
            _sample = true;
            _samplePlaces = places;
            int td = TimeDecimals.Value, dd = DeltaPlaces;
            int rows = SampleNames.Length;
            if (_rowColours.Length != rows)
            {
                _rowColours = new SplitColour[rows];
                _rowCurrent = new bool[rows];
                _rowReached = new bool[rows];
                _rowNameFrom = new string[rows];
            }
            while (_rowNames.Count < rows) _rowNames.Add(new GUIContent(""));
            while (_cells.Count < rows * ColCount) _cells.Add(new GUIContent(""));
            for (int r = 0; r < rows; r++)
            {
                _rowNameFrom[r] = null;   // the next real table names its rows afresh
                _rowNames[r].text = SampleNames[r];
                _rowColours[r] = SampleColours[r];
                _rowCurrent[r] = r == 3;
                _rowReached[r] = r < 3;
                int c0 = r * ColCount;
                for (int c = 0; c < ColCount; c++) _cells[c0 + c].text = "";
                _cells[c0 + (int)Col.Delta].text = _cellText.Delta(c0 + (int)Col.Delta, SampleDeltas[r], dd);
                _cells[c0 + (int)Col.SplitTime].text = _cellText.Time(c0 + (int)Col.SplitTime, SampleTimes[r], td);
                _cells[c0 + (int)Col.SegmentTime].text = _cellText.Time(c0 + (int)Col.SegmentTime, SampleSegments[r], td);
                _cells[c0 + (int)Col.BestSegment].text = _cellText.Time(c0 + (int)Col.BestSegment, SampleSegments[r], td);
                _cells[c0 + (int)Col.SegmentDelta].text = _cellText.Delta(c0 + (int)Col.SegmentDelta, SampleDeltas[r], dd);
            }
            for (int i = 0; i < LineCount && i < SampleLines.Length; i++) _lineValues[i].text = SampleLines[i];
            _lineValues[(int)Line.Previous].text = _lineText.Delta(0, SampleLineTimes[0], dd);
            for (int i = 1; i < SampleLineTimes.Length && i < LineCount; i++) _lineValues[i].text = _lineText.Time(i, SampleLineTimes[i], td);
            _lineLabels[(int)Line.Previous].text = "PREVIOUS SEGMENT";
            _catTitle.text = SampleTitle.text;
            _vsText.text = SampleVs.text;
            _titleFor = null;
            _focusRow = 3;
            _countText.text = "4 / " + rows;
            _countFocus = -1;
            _shownRows = rows;
        }

        /// Edit HUD closed (or the timer off): the sample goes, the next refresh builds the real table.
        private void EndSample()
        {
            _sample = false;
            _shownRows = 0;
            _catTitle.text = "";
            _titleFor = null;
            _previousFor = null;
            _attemptsLineStarted = -1;
            _playtimeShown = -1;
            _splitsDirty = true;
        }

        private GUIStyle _tSample;

        /// SAMPLE on a dark tab over the element's top right corner.
        private void DrawSampleTag(Rect panel)
        {
            if (_tSample == null)
            {
                _tSample = UiKit.Style(_tVs);
                _tSample.fontStyle = FontStyle.Bold;
                _tSample.alignment = TextAnchor.MiddleCenter;
                _tSample.normal.textColor = UiKit.TextColour;
            }
            float tw = CrispText.CalcSize(_tSample, SampleText).x + 12f;
            Rect r = new Rect(panel.xMax - tw, panel.y - 22f, tw, 16f);
            Band(r, DarkBand);
            CrispText.Label(r, SampleText, _tSample);
        }

        /// The backdrop at `alpha` (opacity on the background only: the text stays solid).
        private void DrawBackdrop(Rect r, float alpha)
        {
            // Flat black at the opacity, as the mock's rgba(0,0,0,.62).
            if (alpha <= 0.004f) return;
            Band(r, new Color(0f, 0f, 0f, Mathf.Clamp01(alpha)));
        }

        /// A flat band (the current split, separators) in `c`.
        private static void Band(Rect r, Color c)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            Color before = GUI.color;
            GUI.color = c;
            WinPx.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = before;
        }
        private void HandleDrag(Rect panel)
        {
            Event e = Event.current;
            if (e == null) return;
            MainWindowModule main = Host != null ? Host.Find<MainWindowModule>() : null;

            // Edit HUD only: the F2 window alone is not a drag mode (author, 2026-10-11, T-0317).
            if (!HudEditing || main == null)
            {
                if (_dragging) EndDrag();
                return;
            }

            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button != 0 || !panel.Contains(e.mousePosition) || Host.Hud.Settings.Virtual(main.ScreenRect).Contains(e.mousePosition)) return;
                    _dragging = true;
                    _dragOffset = e.mousePosition - new Vector2(panel.x, panel.y);
                    _dragX = panel.x;
                    _dragY = panel.y;
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (!_dragging) return;
                    _dragX = Mathf.Max(0f, e.mousePosition.x - _dragOffset.x);
                    _dragY = Mathf.Max(0f, e.mousePosition.y - _dragOffset.y);
                    if (HudEditing)
                    {
                        Vector2 at = Host.Hud.Widgets.SnapDrag(SplitsPiece, new Rect(_dragX, _dragY, panel.width, panel.height));
                        _dragX = at.x;
                        _dragY = at.y;
                    }
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (!_dragging) return;
                    EndDrag();
                    e.Use();
                    break;
            }
        }

        private void EndDrag()
        {
            _dragging = false;
            if (HudEditing) Host.Hud.Widgets.EndSnap();
            float w = Mathf.Clamp(_panelWidth.Value, MinPanelW, HudUi.VW);
            _panelX.Value = HudUi.ToRefX(Mathf.Clamp(_dragX, 0f, Mathf.Max(0f, HudUi.VW - w)), w);   // saved in reference pixels
            _panelY.Value = HudUi.ToRefY(Mathf.Max(0f, _dragY));
            Ctx.Log.LogInfo("Splits panel moved to (" + Mathf.RoundToInt(_panelX.Value) + ", " + Mathf.RoundToInt(_panelY.Value) + ").");
        }

        /// Edit HUD mode: the right edge sets the width, the bottom edge the
        /// rows, the corner both (author, 2026-10-09: by dragging, as modern
        /// apps do - not +/- buttons). Written once, on release.
        private void HandleResize(Rect panel)
        {
            Event e = Event.current;
            if (e == null) return;
            Vector2 m = e.mousePosition;
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button != 0 || _resizeMode != 0 || _dragging) return;
                    // Only the picked timer has its frame to size it by (T-0743, mock rev 3b).
                    if (!Host.Hud.Widgets.IsPicked(this)) return;
                    MainWindowModule main = Host != null ? Host.Find<MainWindowModule>() : null;
                    if (main != null && Host.Hud.Settings.Virtual(main.ScreenRect).Contains(m)) return;
                    // 1 right edge, 4 left edge (a panel against the right edge
                    // widens from there), 2 bottom, 8 top (the rows); a corner is two.
                    int mode = EditRows.FrameEdges(panel, m, EdgeGrab);
                    if (mode == 0) return;
                    _resizeMode = mode;
                    _resizeStart = m;
                    _resizeX = _resizeStartX = panel.x;
                    _resizeY = _resizeStartY = panel.y;
                    _resizeDocked = _panelX.Value < 0f;
                    _liveW = _resizeStartW = panel.width;
                    _liveRows = _resizeStartRows = Mathf.Clamp(_panelRows.Value, MinPanelRows, MaxPanelRows);
                    _splitsDirty = true;
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (_resizeMode == 0) return;
                    if ((_resizeMode & 1) != 0)
                        _liveW = Mathf.Clamp(Mathf.Round(_resizeStartW + m.x - _resizeStart.x), MinPanelW,
                                             Mathf.Max(MinPanelW, Mathf.Min(MaxPanelW, HudUi.VW - _resizeX)));
                    if ((_resizeMode & 4) != 0)
                    {
                        // The right edge stays put.
                        float rightEdge = _resizeStartX + _resizeStartW;
                        _liveW = Mathf.Clamp(Mathf.Round(_resizeStartW - (m.x - _resizeStart.x)), MinPanelW,
                                             Mathf.Max(MinPanelW, Mathf.Min(MaxPanelW, rightEdge)));
                        _resizeX = rightEdge - _liveW;
                    }
                    if ((_resizeMode & 2) != 0)
                        _liveRows = Mathf.Clamp(_resizeStartRows + Mathf.RoundToInt((m.y - _resizeStart.y) / RowH), MinPanelRows, MaxPanelRows);
                    if ((_resizeMode & 8) != 0)
                    {
                        // The bottom edge stays put.
                        _liveRows = Mathf.Clamp(_resizeStartRows - Mathf.RoundToInt((m.y - _resizeStart.y) / RowH), MinPanelRows, MaxPanelRows);
                        _resizeY = Mathf.Max(0f, _resizeStartY - (_liveRows - _resizeStartRows) * RowH);
                    }
                    _splitsDirty = true;
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (_resizeMode == 0) return;
                    EndResize();
                    e.Use();
                    break;
            }
        }

        // One file write for the four values (each entry would save the
        // whole file: 86 ms, bridge 2026-09-27).
        private void EndResize()
        {
            ConfigFile c = Ctx.Config;
            bool saveEach = c.SaveOnConfigSet;
            c.SaveOnConfigSet = false;
            // A panel against the right edge stays there unless its right
            // edge was the one dragged.
            _panelX.Value = _resizeDocked && (_resizeMode & 1) == 0 ? -1f : Mathf.Round(HudUi.ToRefX(_resizeX, Mathf.Clamp(_liveW, MinPanelW, HudUi.VW)));
            _panelY.Value = Mathf.Round(HudUi.ToRefY(_resizeY));
            _panelWidth.Value = _liveW;
            _panelRows.Value = _liveRows;
            c.SaveOnConfigSet = saveEach;
            c.Save();
            _resizeMode = 0;
            _splitsDirty = true;
            Ctx.Log.LogInfo("Splits panel resized to " + Mathf.RoundToInt(_liveW) + " px, " + _liveRows + " rows.");
        }

        /// How many rows HUD value `li` (docked in the panel, T-0338) shows now.
        private int DockedSlots(int li)
        {
            HudBuilder hud = Host.Hud;
            HudWidgets widgets = hud.Widgets;
            if (widgets == null || !widgets.IsDocked(li)) return 0;
            int n = 0;
            for (int j = 0; j < hud.Count; j++) if (hud.LineIndex(j) == li) n++;
            return n;
        }

        /// HUD value `li`'s rows at (x, y): its label left, its value right.
        private void DrawDockedRow(int li, float x, float y, float w)
        {
            HudBuilder hud = Host.Hud;
            for (int j = 0; j < hud.Count; j++)
            {
                if (hud.LineIndex(j) != li) continue;
                GUIContent label = hud.LabelAt(j);
                GUIContent value = hud.ValueAt(j);
                // The value keeps what it needs (never over the label); the
                // label gets the rest, clipped (CalcSize does not allocate).
                float valueW = Mathf.Min(w, CrispText.CalcSize(Styles.Cell, value).x + 4f);
                if (HudLines.All[li].Label != null && !HudLines.IsItemSlot(li) && !string.IsNullOrEmpty(label.text) && w - valueW > 14f)
                    CrispText.Label(new Rect(x, y, w - valueW - 4f, RowH), label, Styles.Name);
                int trend = hud.TrendAt(j);
                RollingNumber roll = hud.RollAt(j);
                if (roll != null) RollDraw.DrawLine(new Rect(x + w - valueW, y, valueW, RowH), hud.PrefixAt(j), roll, hud.SuffixAt(j), Styles.Cell, Time.unscaledTime, false);
                else if (trend >= 0)
                {
                    // The colour only: the glyphs (and the font's texture) stay.
                    Color normal = Styles.Cell.normal.textColor;
                    Styles.Cell.normal.textColor = Host.Hud.Settings.TrendColour((TrendState)trend);
                    CrispText.Label(new Rect(x + w - valueW, y, valueW, RowH), value, Styles.Cell);
                    Styles.Cell.normal.textColor = normal;
                }
                else CrispText.Label(new Rect(x + w - valueW, y, valueW, RowH), value, Styles.Cell);
                y += RowH;
            }
        }
    }
}
