using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The replay bar (T-0369; redrawn in T-0783 to docs/mocks/T-0712-modes.html
    // rp / ra / rc / rf / rn, docs/ui-pass.md *For the builders*, round 5
    // "keyboard first"): while the replay camera plays, with no F2 window
    // open, at the bottom of the screen with no block behind it and no
    // buttons. The timeline (a dark track with a thin edge, the played part
    // white, a yellow tick at each checkpoint the watched run reached, the
    // playhead) with the run's actions as white marks under it, repeats
    // merged with a count (Data/ReplayActions); under it the clock / the
    // run's length and the last action passed, SPEED in the centre, and at
    // the right SPLITS / INPUTS / ACTIONS and the views, each with its key
    // cap, the shown ones white and underlined in yellow. Above the bar the
    // key row (Core/KeyRow): ESC DONE, pause, 5 s, 1 s, a frame, the speed,
    // RIGHT CLICK CURSOR, and FLY's keys in the free view. KEY HINTS >
    // Replay off hides the key row and the bar's caps (mock rn). The clock
    // row is placed from measured widths (Data/ReplayBarLayout): on a narrow
    // screen the caps go, then the right group takes its own row; ACTIONS
    // greys while it cannot list (SPLITS off, a recording) and the clock line
    // keeps the last action; the input overlay keeps its own place, lifted clear
    // of it all (ReplayShow.ClearBottom).
    //
    // The bar and the key row step aside while the run plays (T-1601,
    // Data/ReplayBarTuck; author 2026-12-23: the game's bottom-left lines keep
    // their place): up when the replay is first seen, for a few seconds from
    // any replay key, while the cursor is free and at the run's end, then
    // faded out - paused too. Every key acts while they are away and brings
    // them back. The title stays; the room kept for them (ClearBottom) stays
    // too, so nothing moves as they come and go. Views > REPLAY > Auto-hide
    // bar off keeps them up.
    //
    // The cursor is locked (the free view looks with the mouse) until RIGHT
    // CLICK frees it (rc): then the timeline seeks on a click or drag, a
    // word on the bar is clicked, and an action mark under the pointer names
    // itself. Drawn at identity in screen pixels, sizes the mock's at 1080 p
    // (Core/ModeHud); text built when it changes (RefreshCameraText), never
    // per frame.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private bool _barScrub;
        private bool _cursorFree;

        // The bar steps aside while the run plays (T-1601).
        private readonly ReplayBarTuck _tuck = new ReplayBarTuck();
        private ConfigEntry<bool> _barAutoHideCfg;
        private bool _barSeen, _barAwayLogged;
        private float _barAlpha = 1f;
        private int _barFrame;           // the bar was last drawn

        // SPLITS / INPUTS / ACTIONS, kept between replays.
        private ConfigEntry<bool> _replaySplitsCfg, _replayInputsCfg, _replayActionsCfg;

        // The clock line, set by RefreshCameraText; widths measured when the text changes.
        private readonly GUIContent _barClock = new GUIContent("");
        private readonly GUIContent _barTotal = new GUIContent("");
        private readonly GUIContent _barAction = new GUIContent("");
        private readonly GUIContent _barSpeed = new GUIContent("");
        private static readonly GUIContent SpeedWord = new GUIContent("SPEED");
        private float _clockW, _totalW, _actionW, _speedW, _speedWordW;
        private string _clockFrom, _totalFrom, _actionFrom;
        private int _speedFor = -1;
        private float _barFor = -1f;

        // The watched run's actions, merged (Data/ReplayActions), rebuilt per watched run.
        private readonly List<ReplayActions.Group> _actions = new List<ReplayActions.Group>();
        private Attempt _actionsFor;
        private int _actionsCount = -1;
        private readonly GUIContent _actionCountText = new GUIContent("");
        private readonly GUIContent _hoverText = new GUIContent("");
        private int _hoverFor = -1;
        private float _hoverW;
        // The watched run's chosen values and a recording's keys at the playhead (T-0386, T-0344;
        // drawn in the Dev build only since T-0783).
        private readonly GUIContent _barStats = new GUIContent("");
        private readonly ReplayValues.Cache _valuesCache = new ReplayValues.Cache();
        private readonly GUIContent _barKeys = new GUIContent("");
        private readonly KeyTrack.Cache _keysCache = new KeyTrack.Cache();

        // The words at the right and their caps.
        private readonly GUIContent[] _showWords = MakeWords(ReplayBar.ShowWords);
        private readonly GUIContent[] _viewWords = MakeWords(ReplayBar.ViewWords);
        private readonly GUIContent[] _showCaps = { new GUIContent(""), new GUIContent(""), new GUIContent("") };
        private readonly GUIContent _viewCap = new GUIContent("");
        private readonly string[] _showCapFrom = new string[3];
        private string _viewCapFrom;
        private readonly float[] _showW = new float[ReplayBar.ShowWords.Length], _viewW = new float[ReplayBar.ViewWords.Length], _showCapW = new float[ReplayBar.ShowWords.Length];
        private float _viewCapW;
        private bool _capsDirty = true;

        // The key row above the bar (ESC DONE first).
        private readonly KeyRow _replayRow = new KeyRow(1 + ReplayBar.Items);
        private bool _replayRowWords;
        private string _rFlyF, _rFlyL, _rFlyB, _rFlyR;

        // The bound keys' names as last seen: the bar's caps are rebuilt when one changes.
        private readonly string[] _hintReplay = new string[ReplayBar.KeyCount];

        private static GUIContent[] MakeWords(string[] words)
        {
            GUIContent[] c = new GUIContent[words.Length];
            for (int i = 0; i < words.Length; i++) c[i] = new GUIContent(words[i]);
            return c;
        }

        private void InitReplayBar(ModuleContext ctx)
        {
            _replaySplitsCfg = ctx.Config.Bind("Runs", "ReplaySplits", true, "A replay shows the watched run's splits in the timer (its 1 key, T-0783).");
            _replayInputsCfg = ctx.Config.Bind("Runs", "ReplayInputs", true, "A replay shows the watched run's inputs in the input overlay (its 2 key, T-0783).");
            _replayActionsCfg = ctx.Config.Bind("Runs", "ReplayActions", false, "A replay lists the watched run's actions under their split (its 3 key, T-0783).");
            _barAutoHideCfg = ctx.Config.Bind("Runs", "ReplayBarAutoHide", true, "A replay's bar and key row hide while the run plays; any replay key or the freed cursor brings them back. Off = always shown (T-1601).");
        }

        private void SyncBarHint()
        {
            for (int i = 0; i < ReplayBar.KeyCount; i++)
            {
                string n = _replayKeys.Name(i);
                if (!ReferenceEquals(n, _hintReplay[i])) { _hintReplay[i] = n; _capsDirty = true; }
            }
        }

        /// The bar shows while the replay camera plays and no F2 window is open (the
        /// window owns the screen then); the hide key hides it.
        private bool BarShowing
        {
            get { return _camOn && Watched != null && Host != null && Host.UiVisible && !Host.AnyPanelOpen(); }
        }

        // The dial stands clear of the bar's room for as long as the bar shows, sliding back down
        // as it fades (T-2652). Each frame the replay camera plays, from Update.
        private bool _dialLifts;
        private void LiftDial()
        {
            if (_dialShow == null) { _dialLifts = false; return; }
            float clear = BarShowing && Ctx.Replay != null ? Ctx.Replay.ClearBottom * Mathf.Clamp01(_barAlpha) : 0f;
            try { _dialLifts = _dialShow.Lift(clear); }
            catch (System.Exception e)
            {
                _dialLifts = false;
                _dialShow.Unlift();
                if (!_dialLiftFailed) Ctx.Log.LogWarning("Replay dial: not moved, " + e.GetType().Name + ": " + e.Message);
                _dialLiftFailed = true;
            }
        }
        private bool _dialLiftFailed;

        private bool ReplayHints { get { return KeyHints.Replays(Ctx.KeyHints); } }

        /// A new replay: the bar is up until it is first seen, then for its first seconds.
        private void ResetBarTuck()
        {
            _tuck.Reset();
            _barSeen = false;
            _barAwayLogged = false;
            _barAlpha = 1f;
            _barFrame = Time.frameCount;     // it comes up with the replay
        }

        // How much of the runner's bottom-left lines shows this frame: read in Update, after the last frame's bar.
        private float LinesAlphaNow() { return ReplayBarTuck.Lines(_barAlpha, Time.frameCount - _barFrame <= 1); }

        /// A replay key was pressed: the bar is up again.
        private void TouchBar() { _tuck.Touch(Time.unscaledTime); }

        // How much of the bar shows this frame (1 up, 0 away). The count starts when the bar
        // can first be seen: after the start's load, and again when a window over it closes.
        private float BarAlphaNow()
        {
            float now = Time.unscaledTime;
            bool loading = _savestates != null && (_savestates.Busy || _savestates.Settling);
            if (!loading && !_barSeen) { _barSeen = true; _tuck.Seen(now); }
            bool hold = _cursorFree || _barScrub || _clock.AtEnd;
            float a = _tuck.Alpha(now, _barAutoHideCfg == null || _barAutoHideCfg.Value, hold);
            bool away = a <= 0f;
            if (away != _barAwayLogged)
            {
                _barAwayLogged = away;
                if (away) Ctx.Log.LogInfo("Replay camera: the bar away (auto-hide).");
                else Ctx.Log.LogInfo("Replay camera: the bar up.");
            }
            return a;
        }

        /// Each frame the camera plays: what the replay shows, for the timer and the input overlay.
        private void PublishReplayShow()
        {
            ReplayShow r = Ctx.Replay;
            if (r == null) return;
            r.On = _camOn;
            r.Splits = _replaySplitsCfg == null || _replaySplitsCfg.Value;
            r.Inputs = _replayInputsCfg == null || _replayInputsCfg.Value;
            r.Actions = ActionsListed;
        }

        /// Why ACTIONS cannot list the actions now (SPLITS off, a recording), or null (forest-ux I-0216).
        // Only a free recording (of no spot) has no splits: a WATCHed attempt of a spot lists its actions
        // under its own (T-1284; author 2026-12-22: refused as "a recording" on an online run).
        private string ActionsBlockedNow { get { return ReplayBar.ActionsBlocked(Shown(0), FreeRecording, TimingOn); } }
        private bool FreeRecording { get { return _watchTake && (_watchSpot == null || !_watchSpot.IsTimed); } }

        /// Why SPLITS cannot show (Timing off: no timer to list them), or null (T-1251).
        private string SplitsBlockedNow { get { return ReplayBar.SplitsBlocked(TimingOn); } }

        /// Why INPUTS cannot show (a run saved without its inputs), or null (T-0971).
        private string InputsBlockedNow { get { Attempt a = Watched; return ReplayBar.InputsBlocked(a == null || a.Keys != null); } }

        /// The actions are listed under the splits: ACTIONS on and nothing blocks it.
        private bool ActionsListed { get { return Shown(2) && ActionsBlockedNow == null; } }

        private void ToggleShow(int which)
        {
            ConfigEntry<bool> c = which == 0 ? _replaySplitsCfg : which == 1 ? _replayInputsCfg : _replayActionsCfg;
            if (c == null) return;
            string blocked = which == 2 ? ActionsBlockedNow : which == 1 ? InputsBlockedNow : SplitsBlockedNow;
            if (blocked != null)
            {
                // the word is grey: say why where the runner looks, leave the setting as it is
                Ctx.Notice.Show(blocked, 4f);
                if (which == 1) Ctx.Log.LogInfo("Replay camera: inputs not shown (none recorded).");
                else if (which == 0) Ctx.Log.LogInfo("Replay camera: splits not shown (Timing is off).");
                else Ctx.Log.LogInfo("Replay camera: actions not listed (" + (FreeRecording ? "a recording" : !TimingOn ? "Timing is off" : "splits hidden") + ").");
                return;
            }
            c.Value = !c.Value;
            PublishReplayShow();
            _timer.MarkSplitsDirty();
            Ctx.Log.LogInfo("Replay camera: " + ReplayBar.ShowWords[which].ToLowerInvariant() + " " + (c.Value ? "shown" : "hidden") + ".");
        }

        private bool Shown(int which)
        {
            ConfigEntry<bool> c = which == 0 ? _replaySplitsCfg : which == 1 ? _replayInputsCfg : _replayActionsCfg;
            return c == null ? which < 2 : c.Value;
        }

        private void ToggleCursor()
        {
            _cursorFree = !_cursorFree;
            if (!_cursorFree) _barScrub = false;
            Ctx.Log.LogInfo("Replay camera: cursor " + (_cursorFree ? "free" : "locked") + ".");
        }

        /// The watched run's merged actions: rebuilt when the run or its event count changes.
        private void SyncActions(Attempt src)
        {
            int n = src.Events != null ? src.Events.Count : 0;
            if (ReferenceEquals(src, _actionsFor) && n == _actionsCount) return;
            _actionsFor = src;
            _actionsCount = n;
            ReplayActions.Merge(src.Events, _actions);
            _hoverFor = -1;
        }

        /// The clock line's text (from RefreshCameraText, throttled): the clock, the run's
        /// length, the last action passed, the speed.
        private void RefreshBarText(Attempt src)
        {
            _barClock.text = ClockText.Clock(_clock.T);
            if (_clock.Duration != _barTotalFor || _barTotal.text.Length == 0)
            {
                _barTotalFor = _clock.Duration;
                _barTotal.text = "/ " + ClockText.Clock(_clock.Duration);
            }
            if (_speedFor != _clock.SpeedIndex || _barSpeed.text.Length == 0) { _speedFor = _clock.SpeedIndex; _barSpeed.text = ModeKeyText.Speed(_clock.Speed); }
            string action = "";
            if (src != null)
            {
                SyncActions(src);
                int last = ReplayActions.LastAt(_actions, _clock.T);
                if (last >= 0) action = _actions[last].Upper;
            }
            if (!ReferenceEquals(action, _barAction.text)) _barAction.text = action;
        }

        /// From DrawScreen, at identity in screen pixels.
        private void DrawReplayBar()
        {
            if (!BarShowing)
            {
                _barScrub = false;
                _barSeen = false;   // seen again when the window closes
                if (Ctx.Replay != null) Ctx.Replay.ClearBottom = 0f;
                return;
            }
            Event e = Event.current;
            if (e == null) return;
            Matrix4x4 outer = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            try { DrawBar(e); }
            finally { GUI.matrix = outer; }
        }

        // The mode title (mock rp): the watched run's runner and its spot at the top centre, the
        // spot cut with "..." to the room the title has (I-0219).
        private readonly GUIContent _rTitle = new GUIContent("");
        private readonly ModeTitleDetail _rSpot = new ModeTitleDetail();
        private string _rSpotFull = "";
        private float _rTitleW, _rTitleH = -1f;
        private Attempt _rTitleFor;

        private void DrawReplayTitle(Attempt src)
        {
            if (!ReferenceEquals(src, _rTitleFor) || _rTitleH != Screen.height)
            {
                _rTitleFor = src;
                _rTitleH = Screen.height;
                string runner = src.RunnerName ?? "";
                _rTitle.text = runner.Length > 0 ? runner.ToUpperInvariant() : "REPLAY";
                _rSpotFull = FreeRecording ? "Recording" : _watchTake ? _watchSpot.Name ?? "" : (_timer.Segment != null ? _timer.Segment.Name ?? "" : "");
                _rTitleW = ModeHud.Width(ModeHud.Title, _rTitle);
            }
            _rSpot.Fit(_rSpotFull, _rTitleW);
            ModeHud.DrawTitle(_rTitle, _rTitleW, _rSpot.Shown, _rSpot.W);
        }

        // The clock row's places (Data/ReplayBarLayout), refilled each frame from the measured widths.
        private readonly ReplayBarLayout _layout = new ReplayBarLayout();

        private void DrawBar(Event e)
        {
            ModeHud.Sync();
            float s = ModeHud.S;
            Attempt src = Watched;
            if (e.type == EventType.Repaint) DrawReplayTitle(src);
            // The watcher's own Esc menu has its entries there: away, and up afresh when it closes, as after a window
            // (T-2250). The bar's room stays, so nothing moves.
            bool under = MenuClose.PauseMenuOpen();
            if (under) { _barScrub = false; _barSeen = false; _barAlpha = 1f; }
            else if (e.type == EventType.Layout || e.type == EventType.Repaint) _barAlpha = BarAlphaNow();
            if (e.type == EventType.Repaint) _barFrame = Time.frameCount;
            float alpha = under ? 0f : _barAlpha;
            SyncActions(src);
            SyncBarHint();
            MeasureBar();
            bool hints = ReplayHints;
            bool actionsBlocked = ActionsBlockedNow != null, inputsBlocked = InputsBlockedNow != null, splitsBlocked = SplitsBlockedNow != null;

            float left = Mathf.Round(40f * s), right = Screen.width - left;
            float rowH = Mathf.Round(28f * s), rowGap = Mathf.Round(6f * s);

            // Where the clock row's pieces go: SPEED never meets the right group (I-0214).
            ReplayBarLayout L = _layout;
            L.S = s;
            L.Left = left;
            L.Right = right;
            L.ClockW = _clockW;
            L.TotalW = _totalW;
            L.ActionW = !ActionsListed ? _actionW : 0f;   // the last action beside the clock unless the list shows it
            L.SpeedWordW = _speedWordW;
            L.SpeedW = _speedW;
            L.TakeWords(_showW, _showCapW, _viewW);
            L.ViewCapW = _viewCapW;
            L.Hints = hints;
            L.Place();
            float lift = ReplayBarLayout.CountLift(s, ModeHud.Small.fontSize, CountLine(s), ModeHud.Ring);
            float extra = lift + (L.TwoRows ? rowH + rowGap : 0f);   // the right group's own row lifts the bar

            float trackH = Mathf.Round(8f * s);
            float barTop = Screen.height - Mathf.Round(18f * s) - Mathf.Round(46f * s) - extra;
            float rowY = barTop + trackH + Mathf.Round(10f * s) + lift;
            float clockY = L.TwoRows ? rowY + rowH + rowGap : rowY;

            // The game's dial moves up out of the bar's way while it shows (T-2652, LiftDial). Only
            // where it cannot be moved does what is level with it end before it (T-1609).
            Rect dial = new Rect();
            bool hasDial = !_dialLifts && _dialShow != null && _dialShow.Box(out dial);
            float dialGap = Mathf.Round(ReplayBarLayout.DialGap * s);
            float wordsRight = ReplayBarLayout.RightBefore(left, right, rowY, clockY + rowH, hasDial, dial.xMin, dial.yMin, dial.yMax, dialGap);
            if (wordsRight < right)
            {
                L.Right = wordsRight;
                L.Place();
                extra = lift + (L.TwoRows ? rowH + rowGap : 0f);
                barTop = Screen.height - Mathf.Round(18f * s) - Mathf.Round(46f * s) - extra;
                rowY = barTop + trackH + Mathf.Round(10f * s) + lift;
                clockY = L.TwoRows ? rowY + rowH + rowGap : rowY;
            }
            // the track with its playhead and ticks above, its marks below
            float trackRight = ReplayBarLayout.RightBefore(left, right, barTop - Mathf.Round(8f * s), barTop + trackH + Mathf.Round(16f * s), hasDial, dial.xMin, dial.yMin, dial.yMax, dialGap);
            Rect track = new Rect(left, barTop, trackRight - left, trackH);

            // the key row, above the bar (mock rp .kl.up: 76 px from the edge)
            float keyBottom = Mathf.Round(76f * s) + extra;
            float clear = keyBottom;
            if (!hints && MarksShow) clear = Screen.height - barTop + Mathf.Round(50f * s);   // a mark's label over the timeline, and 10 px (T-1617)
            // The room is the bar's whether it is up or away (T-1601): what sits above never moves.
            if (hints)
            {
                SyncReplayRow();
                _replayRow.Measure();
                // level with the dial (a narrow screen, FREE CAM's long row): it ends before it too (T-1609)
                float rowBottom = Screen.height - keyBottom;
                float rowEnd = ReplayBarLayout.RightBefore(left, right, rowBottom - _replayRow.Height, rowBottom, hasDial, dial.xMin, dial.yMin, dial.yMax, dialGap);
                _replayRow.End = rowEnd < right ? rowEnd : 0f;
                _replayRow.Measure();
                clear = keyBottom + _replayRow.Height + Mathf.Round(10f * s);
                if (MarksShow) clear += Mathf.Round(24f * s);   // and a mark's label over the key row (T-1617)
            }
            if (Ctx.Replay != null) Ctx.Replay.ClearBottom = clear;   // the input overlay keeps above it (I-0215)
            if (alpha <= 0f) return;   // away: the corner is the game's lines'

            Color whole = GUI.color;
            GUI.color = ModeHud.Faded(whole, alpha);
            ModeHud.Fade = alpha;
            try { DrawBarPieces(e, src, L, track, rowY, clockY, rowH, keyBottom, hints, actionsBlocked, inputsBlocked, splitsBlocked); }
            finally { GUI.color = whole; ModeHud.Fade = 1f; }
        }

        private void DrawBarPieces(Event e, Attempt src, ReplayBarLayout L, Rect track, float rowY, float clockY, float rowH, float keyBottom,
                                   bool hints, bool actionsBlocked, bool inputsBlocked, bool splitsBlocked)
        {
            float s = ModeHud.S, left = L.Left;
            float x;
            if (hints) _replayRow.Draw(keyBottom);

            DrawTimeline(track, e, src, hints ? Screen.height - keyBottom - _replayRow.Height : float.NaN);

            // the clock, the run's length, the last action (not while ACTIONS lists them)
            x = left;
            ModeHud.Outlined(new Rect(x, clockY, _clockW + 4f, rowH), _barClock, ModeHud.Bar);
            x += _clockW + Mathf.Round(ReplayBarLayout.ClockGap * s);
            ModeHud.Outlined(new Rect(x, clockY, _totalW + 4f, rowH), _barTotal, ModeHud.BarDetail);
            if (L.Action)
                ModeHud.Outlined(new Rect(Mathf.Round(L.ActionX), clockY, _actionW + 4f, rowH), _barAction, ModeHud.Label);

            // SPEED in the centre (or right of the clock when that reaches it)
            float sx = Mathf.Round(L.SpeedX);
            ModeHud.Outlined(new Rect(sx, clockY, _speedWordW + 4f, rowH), SpeedWord, ModeHud.BarDetail);
            ModeHud.Outlined(new Rect(sx + _speedWordW + Mathf.Round(ReplayBarLayout.SpeedGap * s), clockY, _speedW + 4f, rowH), _barSpeed, ModeHud.Bar);

            // SPLITS / INPUTS / ACTIONS, then the views, from the right edge (on its own row when narrow)
            float capGap = Mathf.Round(ReplayBarLayout.CapGap * s), wordGap = Mathf.Round(ReplayBarLayout.WordGap * s), groupGap = Mathf.Round(ReplayBarLayout.GroupGap * s);
            bool caps = L.Caps;
            x = Mathf.Round(L.RightX);
            for (int i = 0; i < 3; i++)
            {
                if (i > 0) x += wordGap;
                bool blocked = (i == 2 && actionsBlocked) || (i == 1 && inputsBlocked) || (i == 0 && splitsBlocked);
                // a cap and its word are one hint: under the mouse both turn yellow, a click on either acts (check 49)
                float wordX = caps ? x + _showCapW[i] + capGap : x;
                Rect hit = new Rect(x, rowY, wordX + _showW[i] - x, rowH);
                if (caps) BarCap(x, rowY, rowH, _showCapW[i], _showCaps[i], blocked, BarHot(hit, e));
                if (BarWord(new Rect(wordX, rowY, _showW[i], rowH), hit, _showWords[i], Shown(i), blocked, e)) ToggleShow(i);
                x = wordX + _showW[i];
            }
            x += groupGap;
            int shown = CameraNow(), picked = shown, views = _viewWords.Length;
            // The views' cap is the key that goes to the next view: yellow with the word under the
            // mouse; under the mouse itself, with the word it would go to, and a click goes there.
            int capGoes = -1;
            Rect viewCap = new Rect(x, rowY, _viewCapW, rowH);
            if (caps)
            {
                if (BarHot(viewCap, e)) capGoes = ReplayBar.NextWord(shown, views);
                if (_cursorFree && e.type == EventType.MouseDown && e.button == 0 && viewCap.Contains(e.mousePosition))
                {
                    e.Use();
                    picked = ReplayBar.NextWord(shown, views);
                }
                float vx = x + _viewCapW + capGap;
                bool wordHot = false;
                for (int i = 0; i < views; i++)
                {
                    if (i > 0) vx += wordGap;
                    if (BarHot(new Rect(vx, rowY, _viewW[i], rowH), e)) wordHot = true;
                    vx += _viewW[i];
                }
                BarCap(x, rowY, rowH, _viewCapW, _viewCap, false, capGoes >= 0 || wordHot);
                x += _viewCapW + capGap;
            }
            for (int i = 0; i < views; i++)
            {
                if (i > 0) x += wordGap;
                Rect word = new Rect(x, rowY, _viewW[i], rowH);
                if (BarWord(word, capGoes == i ? viewCap : word, _viewWords[i], shown == i, false, e)) picked = i;
                x += _viewW[i];
            }
            if (picked != shown) SetCameraWord(picked);

            // The values and keys lines (T-0344; _barStats / _barKeys, still built each frame) are
            // not drawn: the mock's replay has no status block, in-world modes carry no lines
            // bottom-left (T-0819, mock rp, ui-pass *The closing review*).
        }

        // A cap on the bar, centred on its row.
        // `hot`: its word is under the mouse - yellow with it (check 49); never while it cannot act.
        private static void BarCap(float x, float rowY, float rowH, float w, GUIContent c, bool blocked, bool hot)
        {
            float h = Mathf.Round(22f * ModeHud.S);
            Color old = GUI.color;
            if (blocked) GUI.color = new Color(1f, 1f, 1f, 0.6f * old.a);
            Rect r = new Rect(x, rowY + Mathf.Round((rowH - h) * 0.5f), w, h);
            if (hot && !blocked) ModeHud.DrawCap(r, c, ModeHud.Full, MenuRows.Hover);
            else ModeHud.DrawCap(r, c);
            GUI.color = old;
        }

        // The mouse is on a piece of the bar (the cursor free).
        private bool BarHot(Rect r, Event e) { return _cursorFree && r.Contains(e.mousePosition); }

        // A word on the bar: white and underlined in yellow when on, grey when off, yellow under the mouse, a darker
        // grey with no underline when it cannot show now (ACTIONS, I-0216: a click or its key
        // says why); a click (the cursor free) returns true.
        // `hit`: what takes the mouse for it - the word with its cap.
        private bool BarWord(Rect r, Rect hit, GUIContent c, bool on, bool blocked, Event e)
        {
            if (_cursorFree && e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition))
            {
                e.Use();
                return true;
            }
            if (e.type != EventType.Repaint) return false;
            bool hover = BarHot(hit, e);
            if (blocked)
            {
                ModeHud.Outlined(new Rect(r.x, r.y, r.width + 4f, r.height), c, ModeHud.Bar, ModeHud.Blocked);
                return false;
            }
            ModeHud.Outlined(new Rect(r.x, r.y, r.width + 4f, r.height), c, ModeHud.Bar, hover ? MenuRows.Hover : on ? Color.white : ModeHud.Grey);
            if (on)
            {
                float uy = Mathf.Round(r.y + r.height * 0.5f + 12f * ModeHud.S);
                ModeHud.EdgedBar(new Rect(r.x, uy, r.width, Mathf.Max(2f, Mathf.Round(2f * ModeHud.S))), ModeHud.Yellow);
            }
            return false;
        }

        // The widths of the bar's texts: the fixed words once per screen height, the clock
        // line when its text changes, the caps when a bind changes.
        private void MeasureBar()
        {
            bool screen = _barFor != Screen.height;
            if (screen)
            {
                _barFor = Screen.height;
                _speedWordW = ModeHud.Width(ModeHud.BarDetail, SpeedWord);
                for (int i = 0; i < _showW.Length; i++) _showW[i] = ModeHud.Width(ModeHud.Bar, _showWords[i]);
                for (int i = 0; i < _viewW.Length; i++) _viewW[i] = ModeHud.Width(ModeHud.Bar, _viewWords[i]);
                _capsDirty = true;
                _clockFrom = _totalFrom = _actionFrom = null;
                _speedFromW = null;
                _hoverFor = -1;
            }
            if (!ReferenceEquals(_clockFrom, _barClock.text)) { _clockFrom = _barClock.text; _clockW = ModeHud.Width(ModeHud.Bar, _barClock); }
            if (!ReferenceEquals(_totalFrom, _barTotal.text)) { _totalFrom = _barTotal.text; _totalW = ModeHud.Width(ModeHud.BarDetail, _barTotal); }
            if (!ReferenceEquals(_actionFrom, _barAction.text)) { _actionFrom = _barAction.text; _actionW = ModeHud.Width(ModeHud.Label, _barAction); }
            if (!ReferenceEquals(_speedFromW, _barSpeed.text)) { _speedFromW = _barSpeed.text; _speedW = ModeHud.Width(ModeHud.Bar, _barSpeed); }
            if (!_capsDirty) return;
            _capsDirty = false;
            for (int i = 0; i < 3; i++)
            {
                string n = _replayKeys.Name(ReplayBar.Splits + i);
                if (!ReferenceEquals(n, _showCapFrom[i]) || _showCaps[i].text.Length == 0) { _showCapFrom[i] = n; _showCaps[i].text = ModeKeyText.Cap(n); }
                _showCapW[i] = ModeHud.CapWidth(_showCaps[i]);
            }
            string v = _replayKeys.Name(ReplayBar.View);
            if (!ReferenceEquals(v, _viewCapFrom) || _viewCap.text.Length == 0) { _viewCapFrom = v; _viewCap.text = ModeKeyText.Cap(v); }
            _viewCapW = ModeHud.CapWidth(_viewCap);
        }

        private string _speedFromW;
        private float _barTotalFor = -1f;

        // The key row's caps follow the binds (by reference); PAUSE reads PLAY while paused;
        // CURSOR is grey while the cursor is locked (mock rp / rc); FLY's keys in the free view.
        private void SyncReplayRow()
        {
            KeyRow k = _replayRow;
            if (!_replayRowWords)
            {
                k.Fixed(0, ModeKeyText.EscCap, ModeKeyText.DoneWord);
                for (int i = 0; i < ReplayBar.Items; i++) k.Word(1 + i, ReplayBar.Words[i]);
                k.Fixed(1 + ReplayBar.ItemZoom, ZoneEditorLegend.ScrollCap, ReplayBar.Words[ReplayBar.ItemZoom]);
                _replayRowWords = true;
            }
            k.Word(1 + ReplayBar.ItemPause, _clock.Paused ? ReplayBar.PlayWord : ReplayBar.Words[ReplayBar.ItemPause]);
            k.Bind(1 + ReplayBar.ItemPause, _replayKeys.Name(ReplayBar.Pause));
            k.Pair(1 + ReplayBar.ItemFive, _replayKeys.Name(ReplayBar.Back5), _replayKeys.Name(ReplayBar.Forward5));
            k.Pair(1 + ReplayBar.ItemOne, _replayKeys.Name(ReplayBar.Back), _replayKeys.Name(ReplayBar.Forward));
            k.Pair(1 + ReplayBar.ItemFrame, _replayKeys.Name(ReplayBar.FrameBack), _replayKeys.Name(ReplayBar.FrameForward));
            k.Pair(1 + ReplayBar.ItemSpeed, _replayKeys.Name(ReplayBar.Faster), _replayKeys.Name(ReplayBar.Slower));
            k.Bind(1 + ReplayBar.ItemCursor, _replayKeys.Name(ReplayBar.Cursor));
            k.Dim(1 + ReplayBar.ItemCursor, !_cursorFree);
            bool free = _camView == ReplayView.Free;
            k.Show(1 + ReplayBar.ItemFly, free);
            k.Show(1 + ReplayBar.ItemUpDown, free);
            k.Show(1 + ReplayBar.ItemFast, free);
            k.Show(1 + ReplayBar.ItemZoom, !free);
            if (!free) return;
            string f = _replayFly.Name(FlyKeys.Forward), l = _replayFly.Name(FlyKeys.Left), b = _replayFly.Name(FlyKeys.Back), r = _replayFly.Name(FlyKeys.Right);
            if (!ReferenceEquals(f, _rFlyF) || !ReferenceEquals(l, _rFlyL) || !ReferenceEquals(b, _rFlyB) || !ReferenceEquals(r, _rFlyR))
            {
                _rFlyF = f; _rFlyL = l; _rFlyB = b; _rFlyR = r;
                k.Cap(1 + ReplayBar.ItemFly, ModeKeyText.Fly(f, l, b, r));
            }
            k.Pair(1 + ReplayBar.ItemUpDown, _replayFly.Name(FlyKeys.Down), _replayFly.Name(FlyKeys.Up));
            k.Bind(1 + ReplayBar.ItemFast, _replayFly.Name(FlyKeys.Fast));
        }

        private void BarStep(float seconds)
        {
            _clock.Seek(seconds);
            _camSnap = true;
        }

        private static readonly Color BarTrack = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color BarEdge = new Color(1f, 1f, 1f, 0.35f);

        private bool MarksShow { get { return _replayMarkersCfg == null || _replayMarkersCfg.Value; } }

        // The line a mark's count is drawn in.
        private static float CountLine(float s) { return Mathf.Max(Mathf.Round(12f * s), ModeHud.Small.fontSize + 2f); }

        // `keyTop`: the key row's top; NaN with the hints off.
        private void DrawTimeline(Rect r, Event e, Attempt src, float keyTop)
        {
            float duration = Mathf.Max(0.01f, _clock.Duration);
            float s = ModeHud.S;

            // Input first (the cursor free), so a click lands where the playhead is drawn after.
            Rect hit = new Rect(r.x - 6f, r.y - Mathf.Round(8f * s), r.width + 12f, r.height + Mathf.Round(20f * s));
            if (_cursorFree && e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition))
            {
                _barScrub = true;
                BarSeekTo(e.mousePosition.x, r, duration);
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && _barScrub)
            {
                BarSeekTo(e.mousePosition.x, r, duration);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && _barScrub)
            {
                _barScrub = false;
                Ctx.Log.LogInfo("Replay camera: bar seek to " + _clock.T.ToString("0.00") + " s.");
                e.Use();
            }
            if (e.type != EventType.Repaint) return;

            Texture2D white = Texture2D.whiteTexture;
            Color before = GUI.color;
            GUI.color = ModeHud.Faded(BarTrack, ModeHud.Fade);
            WinPx.DrawTexture(r, white);
            GUI.color = ModeHud.Faded(BarEdge, ModeHud.Fade);   // a thin edge round the track
            WinPx.DrawTexture(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, 1f), white);
            WinPx.DrawTexture(new Rect(r.x - 1f, r.yMax, r.width + 2f, 1f), white);
            WinPx.DrawTexture(new Rect(r.x - 1f, r.y, 1f, r.height), white);
            WinPx.DrawTexture(new Rect(r.xMax, r.y, 1f, r.height), white);
            float head = Mathf.Round(ReplayBar.PixelOf(_clock.T, duration, r.x, r.width));
            GUI.color = before;
            // the played stretch, white with a 1 px black edge so it reads over snow (I-0218)
            if (head > r.x) ModeHud.EdgedBar(new Rect(r.x, r.y, head - r.x, r.height), Color.white);

            // Checkpoints the watched run reached: yellow ticks across the track; a free recording has none (T-1284).
            float[] cps = FreeRecording ? null : ReplayBar.TickTimes(src.Splits, _watchTake ? _watchSpot.Checkpoints.Count + 1 : _timer.SplitRows);
            if (cps != null)
            {
                float th = Mathf.Round(20f * s), tw = Mathf.Max(2f, Mathf.Round(2f * s));
                for (int i = 0; i < cps.Length; i++)
                {
                    float t = cps[i];
                    if (float.IsNaN(t) || t < 0f || t > duration) continue;
                    float col = Mathf.Round(ReplayBar.PixelOf(t, duration, r.x, r.width));
                    ModeHud.EdgedBar(new Rect(col - tw * 0.5f, r.y - Mathf.Round(6f * s), tw, th), ModeHud.Yellow);
                }
            }

            // The actions: a white mark under the track each, a merged one with its count.
            int hover = -1;
            if (MarksShow)
            {
                float my = r.yMax + Mathf.Round(2f * s), mh = Mathf.Round(7f * s);
                float lastCol = float.NaN;
                for (int i = 0; i < _actions.Count; i++)
                {
                    ReplayActions.Group g = _actions[i];
                    float col = Mathf.Round(ReplayBar.PixelOf(g.T, duration, r.x, r.width));
                    if (_cursorFree && Mathf.Abs(e.mousePosition.x - col) <= 3f && e.mousePosition.y >= r.y - 8f && e.mousePosition.y <= my + mh + 8f) hover = i;
                    if (col == lastCol) continue;
                    lastCol = col;
                    ModeHud.EdgedBar(new Rect(col, my, 1f, mh), Color.white);
                    if (g.Count > 1)
                    {
                        _actionCountText.text = g.CountText;   // a string kept in the group: no allocation
                        ModeHud.Outlined(new Rect(col + Mathf.Round(4f * s), my - Mathf.Round(2f * s), Mathf.Max(60f * s, 40f), CountLine(s)), _actionCountText, ModeHud.Small);
                    }
                }
            }

            ModeHud.EdgedBar(new Rect(head - Mathf.Round(2f * s), r.y - Mathf.Round(8f * s), Mathf.Max(3f, Mathf.Round(4f * s)), Mathf.Round(24f * s)), Color.white);

            // The pointer on an action mark names it, above the track (mock rc).
            if (hover >= 0)
            {
                if (hover != _hoverFor)
                {
                    _hoverFor = hover;
                    _hoverText.text = ClockText.Clock(_actions[hover].T) + "   " + _actions[hover].Upper;   // once per mark hovered
                    _hoverW = ModeHud.Width(ModeHud.Label, _hoverText);
                }
                float w = _hoverW;
                float col = Mathf.Round(ReplayBar.PixelOf(_actions[hover].T, duration, r.x, r.width));
                // kept over the track: never past its ends (the dial stands after the right one, T-1609)
                float hx = Mathf.Max(r.x, Mathf.Min(col - w * 0.5f, r.xMax - w));
                float labelH = Mathf.Round(24f * s), ly = r.y - Mathf.Round(40f * s);
                // above the key row where that stands in its place (T-1617)
                if (!float.IsNaN(keyTop) && ReplayBarLayout.LabelMeetsRow(hx, w, _replayRow.Left, _replayRow.Right, Mathf.Round(16f * s))) ly = keyTop - labelH - Mathf.Round(2f * s);
                ModeHud.Outlined(new Rect(Mathf.Round(hx), ly, w + 4f, labelH), _hoverText, ModeHud.Label);
            }
        }

        private void BarSeekTo(float mouseX, Rect r, float duration)
        {
            _clock.T = ReplayBar.TimeAt(mouseX, r.x, r.width, duration);
            _camSnap = true;
        }
    }
}
