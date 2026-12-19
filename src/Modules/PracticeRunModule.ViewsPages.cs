using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Views > RUN LINES and REPLAY on the kit (T-0763 stage 2; mock
    // docs/mocks/T-0712-views.html rev 4, closing review: ui-pass.md 8.6):
    // dark band headings, plain tick rows, hairline sliders with a typed
    // number, underlined words for a choice, bare capitals for an action.
    // A heading's tick off greys what it governs in place (the rows take
    // `off`, nothing moves). Every option and config binding is the old
    // page's; only the look and the place changed, and the PREVIEW frame
    // (Modules/ViewsPreview) reads the same settings.
    //
    // Not built (new behaviour, filed as inbox items): "+ Runner", the checkpoint
    // label's filtered stats / items list. What the mock has no row for is cut in one place,
    // ViewsMock (PracticeTimes.cs); the held review of it is T-0916.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private static readonly string[] BehindWords = { "HIDDEN", "FAINT", "SEE-THROUGH" };
        private static readonly GUIContent TextKeepFail = new GUIContent("Keep after fail");
        private static readonly GUIContent TextColour = new GUIContent("Colour");
        private static readonly GUIContent[] ColourWords = { new GUIContent("ONE"), new GUIContent("BY SPEED") };
        private static readonly GUIContent TextAhead = new GUIContent("Next seconds only");
        private static readonly GUIContent TextCheckpointMode = new GUIContent("Checkpoints");
        private static readonly GUIContent[] MarkWords = { new GUIContent("OFF"), new GUIContent("DOTS"), new GUIContent("LABELS") };
        private static readonly GUIContent TextLabelShows = new GUIContent("Label shows");
        private static readonly GUIContent WordTime = new GUIContent("TIME"), WordDelta = new GUIContent("DELTA"),
            WordSegment = new GUIContent("SEGMENT"), WordSpeed = new GUIContent("SPEED");
        private static readonly GUIContent TextWrapLabel = new GUIContent("One line per group");
        private static readonly GUIContent TextJoinStats = new GUIContent("Stats join the line above");
        private static readonly GUIContent TextJoinItems = new GUIContent("Items join the line above");
        private static readonly GUIContent WordOpen = new GUIContent("OPEN"), WordClose = new GUIContent("CLOSE");

        private static readonly string[] GhostWords = { "MARKER", "FIGURE" };
        private static readonly GUIContent TipBuildings = new GUIContent("Show the buildings the comparison run built, as it built them.");
        private static readonly GUIContent TipEvents = new GUIContent("Mark what the comparison run did: items, fights, progress.");
        private static readonly GUIContent TextWatch = new GUIContent("Comparison run");
        private static readonly GUIContent WordWatch = new GUIContent("WATCH"), WordStop = new GUIContent("STOP");
        private static readonly GUIContent TextTime = new GUIContent("Time");
        private static readonly GUIContent WordPlay = new GUIContent("PLAY"), WordPause = new GUIContent("PAUSE"),
            WordBack = new GUIContent("-1 S"), WordFwd = new GUIContent("+1 S"), WordSlower = new GUIContent("SLOWER"), WordFaster = new GUIContent("FASTER");

        // --- shared pieces ------------------------------------------------------------------

        private static GUIContent[] Words(string[] words)
        {
            GUIContent[] r = new GUIContent[words.Length];
            for (int i = 0; i < words.Length; i++) r[i] = new GUIContent(words[i]);
            return r;
        }

        private static Rect RowRect(float x, float y, float w, RowLook k) { return new Rect(x, y, w, k.H); }

        private void QueueLineWrite() { _lineWriteAt = Time.unscaledTime + 0.5f; }

        /// A tick row that carries its tip.
        private bool TipTick(float x, ref float y, float w, RowLook k, GUIContent label, GUIContent tip, bool on, bool off)
        {
            float ry = y;
            bool hit = MenuRows.TickRow(x, ref y, w, k, label, on, off, false);
            if (tip != null) UiKit.Hint(RowRect(x, ry, w, k), tip);
            return hit;
        }

        /// A number row with its own tick at the right (the slider greys while the tick is off).
        /// Returns true when the slider's number is to be written; `toggled` when the tick was clicked.
        private bool SliderTick(float x, ref float y, float w, RowLook k, GUIContent label, GUIContent tip, float value, float min, float max, float step,
                                bool tickOn, bool off, out float set, out bool toggled)
        {
            float ry = y, slot = MenuRows.TickSide + 12f;   // the tick and the gap before the number (the rows' own edge, T-0882)
            bool hit = MenuRows.SliderRow(x, ref y, w - slot, k, label, value, min, max, max, step, 0, off || !tickOn, out set);
            MenuRows.RowLine(x + w - slot, ry, slot);
            Rect tr = new Rect(x + w - slot, ry, slot, k.H);
            bool hot = !off && MenuRows.Hot(tr);
            MenuRows.Tick(x + w, ry + k.H * 0.5f, tickOn, hot, off);
            toggled = !off && MenuRows.Click(tr);
            if (tip != null) UiKit.Hint(new Rect(x, ry, w - slot, k.H), tip);
            return hit;
        }

        // The mock's strip (tks): the tick, then its word, 6 units (8 mock px) between, 16 (22 px) between items.
        private const float StripWordGap = 6f, StripItemGap = 16f;

        private static float StripWidth(RowLook k, GUIContent word) { return MenuRows.TickSide + StripWordGap + MenuRows.Width(word, k.Value, true); }

        /// One tick with its word in a wrapping strip; true on a click.
        private bool StripTick(ref float cx, ref float y, float x0, float right, RowLook k, GUIContent word, GUIContent tip, bool on, bool off)
        {
            float iw = StripWidth(k, word);
            if (cx > x0 && cx + iw > right + 0.5f) { cx = x0; y += k.H; }   // half a unit of slack: fractional widths must not wrap the right-aligned strip (T-0901)
            Rect r = new Rect(cx, y, iw, k.H);
            bool hot = !off && MenuRows.Hot(r);
            MenuRows.Tick(cx + MenuRows.TickSide, y + k.H * 0.5f, on, hot, off);
            MenuRows.Text(new Rect(cx + MenuRows.TickSide + StripWordGap, y, iw - MenuRows.TickSide - StripWordGap, k.H), word, k.Value, TextAnchor.MiddleLeft, off ? MenuRows.Faint : on ? MenuRows.White : hot ? MenuRows.Hover : MenuRows.Grey, true);
            if (tip != null) UiKit.Hint(r, tip);
            cx += iw + StripItemGap;
            return !off && MenuRows.Click(r);
        }

        private static readonly Color FailRed = new Color(235f / 255f, 80f / 255f, 60f / 255f, 1f);   // the colour a failed run's line is kept in (the mock's red)
        private static readonly GUIContent TipKeepFail = new GUIContent("Keep a failed run's line, drawn in red.");

        /// A tick row with the colour it stands for, a square before the label (the mock's Keep after fail).
        private bool SwatchTick(float x, ref float y, float w, RowLook k, Color c, GUIContent label, GUIContent tip, bool on, bool off)
        {
            const float Sq = MenuRows.SwatchSq, SqGap = MenuRows.SwatchGap;
            float ry = y;
            MenuRows.RowLine(x, y, Sq + SqGap);
            bool hit = MenuRows.TickRow(x + Sq + SqGap, ref y, w - Sq - SqGap, k, label, on, off, false);
            c.a = off ? 0.35f : 1f;
            MenuRows.Fill(new Rect(x, ry + (k.H - Sq) * 0.5f, Sq, Sq), c);
            if (tip != null) UiKit.Hint(RowRect(x, ry, w, k), tip);
            return hit;
        }

        private float NoteBelow(float x, float y, float w, GUIContent text)
        {
            return text.text.Length > 0 ? UiText.DrawDim(x, y, w, text) + 2f : 0f;
        }

        // --- the pages' declarations (T-0956; the registry draws them, Views places the columns) ---

        private void DeclareViews(SettingsRegistry settings)
        {
            // RUN LINES, the left column: LINES (its tick greys the page's rows in place), THIS RUN
            settings.BandTick(this, SettingGroups.Lines, LinesShown, null, ToggleRunLines);
            settings.BandTip(this, SettingGroups.Lines, TipLines);
            settings.Slider(this, SettingGroups.Lines, 10, "views.lines.width", "Width", LineWidthNow, SetLineWidth, 1f, 8f, 8f, 0.5f, 1, null)
                    .Rows(PageLook).Off(LinesOff).Tip(TipLineWidth);
            settings.Slider(this, SettingGroups.Lines, 20, "views.lines.opacity", "Opacity", LineOpacityNow, SetLineOpacity, 10f, 100f, 100f, 1f, 0, null)
                    .Rows(PageLook).Off(LinesOff).Tip(TipLineOpacity);
            settings.Choice(this, SettingGroups.Lines, 30, "views.lines.behind", "Behind scenery", BehindWords, LineBehindNow, SetLineBehind)
                    .Rows(PageLook).Off(LinesOff).Tip(TipLineBehind);
            settings.Tick(this, SettingGroups.ThisRun, 10, "views.thisrun.live", "Live line", OwnLiveNow, SetOwnLive)
                    .Rows(PageLook).Off(LinesOff).Tip(TipOwnLive);
            settings.Tick(this, SettingGroups.ThisRun, 20, "views.thisrun.keepdone", "Keep after finish", KeepDoneNow, SetKeepDone)
                    .Rows(PageLook).Off(LinesOff).Tip(TipKeepDone);
            settings.PartAt(this, SettingGroups.ThisRun, 30, "views.thisrun.keepfail", DrawKeepFailRow);

            // RUN LINES, the right column: COMPARED RUN, MORE LINES
            settings.PartAt(this, SettingGroups.ComparedRun, 10, "views.compared.colour", DrawColourRow);
            settings.PartAt(this, SettingGroups.ComparedRun, 20, "views.compared.ahead", DrawAheadRow);
            // never greyed by LINES: the ghost draws without the lines, so it must stay switchable
            settings.Tick(this, SettingGroups.ComparedRun, 30, "views.compared.ghost", "Ghost", GhostNow, SetGhost)
                    .Rows(PageLook).Tip(TipGhost);
            settings.PartAt(this, SettingGroups.ComparedRun, 40, "views.compared.checkpoints", DrawCheckpointRows);
            settings.PartAt(this, SettingGroups.MoreLines, 10, "views.morelines.rows", DrawMoreLinesPart);

            // REPLAY: no heading (T-0886)
            // the replay bar's words (ReplayBar.ViewWords): one view, one name on the page and on the bar (T-0886)
            settings.Choice(this, SettingGroups.Replay, 10, "views.replay.camera", "Camera", ReplayBar.ViewWords, CameraNow, SetCameraWord).Rows(PageLook);
            settings.Choice(this, SettingGroups.Replay, 20, "views.replay.ghost", "Ghost", GhostWords, GhostLookNow, SetGhostLook).Rows(PageLook);
            settings.Slider(this, SettingGroups.Replay, 30, "views.replay.opacity", "Opacity", ReplayOpacityNow, SetReplayOpacity, 10f, 100f, 100f, 1f, 0, null)
                    .Rows(PageLook).Tip(TipReplayOpacity);
            // what the comparison run holds (or why nothing shows) is no paragraph (T-0886): the Events row's hint holds the run's counts, the Buildings row's the watch status
            settings.Tick(this, SettingGroups.Replay, 40, "views.replay.buildings", "Buildings", BuildingsNow, SetBuildings)
                    .Rows(PageLook).TipWhen(BuildingsTip);
            settings.Tick(this, SettingGroups.Replay, 50, "views.replay.events", "Events", EventsNow, SetEvents)
                    .Rows(PageLook).TipWhen(EventsTip);
            settings.PartAt(this, SettingGroups.Replay, 60, "views.replay.watch", DrawWatchPart);

            settings.Preview(this, SettingsPages.ViewsRunLines, PreviewRunLines);
            settings.Preview(this, SettingsPages.ViewsReplay, PreviewReplay);
        }

        // The pages' rows: the Views mock's 44 px rows with its 120 px track, inside the band.
        private static readonly RowLook PageLook = MenuRows.PageRow.WithSlider(MenuRows.SliderMockW);

        private bool LinesShown() { return _showLines; }
        private bool LinesOff() { return !_showLines; }
        private float LineWidthNow() { return LineWidth; }
        private void SetLineWidth(float v) { _lineWidthNow = v; QueueLineWrite(); }
        private float LineOpacityNow() { return Mathf.Round(LineOpacity * 100f); }
        private void SetLineOpacity(float v) { _lineOpacityNow = v / 100f; QueueLineWrite(); }
        private int LineBehindNow() { return LineBehind; }
        private bool OwnLiveNow() { return _ownLineLiveCfg.Value; }
        private void SetOwnLive(bool on)
        {
            _ownLineLiveCfg.Value = on;
            Ctx.Log.LogInfo("Run lines: your own line while running set to " + (on ? "on" : "off") + ".");
        }
        private bool KeepDoneNow() { return _keepDoneCfg.Value; }
        private void SetKeepDone(bool on)
        {
            _keepDoneCfg.Value = on;
            Ctx.Log.LogInfo("Run lines: keep the finished run's line set to " + (on ? "on" : "off") + ".");
        }
        private bool GhostNow() { return _ghostCfg.Value; }
        private void SetGhost(bool on) { _ghostCfg.Value = on; }

        private int CameraNow() { return (int)_camView; }
        private void SetCameraWord(int view) { SetView((ReplayView)view); }
        private int GhostLookNow() { return FigureLook ? 1 : 0; }
        private void SetGhostLook(int look) { _ghostLookCfg.Value = look == 1 ? GhostFigureLook : GhostMarker; }
        private float ReplayOpacityNow() { return Mathf.Round(ReplayOpacity * 100f); }
        private void SetReplayOpacity(float v) { _replayOpacityNow = v / 100f; QueueLineWrite(); }
        private bool BuildingsNow() { return _replayBuildingsCfg.Value; }
        private void SetBuildings(bool on) { _replayBuildingsCfg.Value = on; }
        private GUIContent BuildingsTip() { return _replayBuildText.text.Length > 0 ? _replayBuildText : TipBuildings; }
        private bool EventsNow() { return _replayMarkersCfg.Value; }
        private void SetEvents(bool on) { _replayMarkersCfg.Value = on; }
        private GUIContent EventsTip() { return _replayText.text.Length > 0 ? _replayText : TipEvents; }

        // `bx`, `bw` below: the column's band extent; its rows sit BandPad inside it (T-0882).

        // Keep after fail: a tick with the red it keeps the line in, a square before the label.
        private float DrawKeepFailRow(float bx, float y, float bw)
        {
            RowLook k = PageLook.Inside();
            float x = bx + MenuRows.BandPad, w = bw - MenuRows.BandPad * 2f;
            if (SwatchTick(x, ref y, w, k, FailRed, TextKeepFail, TipKeepFail, _keepFailedCfg.Value, !_showLines)) _keepFailedCfg.Value = !_keepFailedCfg.Value;
            return y;
        }

        // Colour: ONE / BY SPEED, the speed gradient as a bar left of the words, 70 x 8 mock px, 18 px from them (T-0901)
        private float DrawColourRow(float bx, float y, float bw)
        {
            RowLook k = PageLook.Inside();
            float x = bx + MenuRows.BandPad, w = bw - MenuRows.BandPad * 2f;
            bool off = !_showLines;
            float ry = y;
            int by = MenuRows.Choice(x, ref y, w, k, TextColour, ColourWords, _lineBySpeedCfg.Value ? 1 : 0, off);
            UiKit.Hint(RowRect(x, ry, w, k), TipLineColour);
            if (by >= 0 && (by == 1) != _lineBySpeedCfg.Value) SetLineBySpeed(by == 1);
            float barW = MenuFrame.Units(70f), barH = MenuFrame.Units(8f);
            if (_lineBySpeedCfg.Value)
                DrawSpeedBar(new Rect(MenuRows.WordsLeft(x, w, k, ColourWords) - MenuFrame.Units(18f) - barW, ry + (k.H - barH) * 0.5f, barW, barH), off);
            return y;
        }

        // Next seconds only: a slider with its own tick
        private float DrawAheadRow(float bx, float y, float bw)
        {
            RowLook k = PageLook.Inside();
            float x = bx + MenuRows.BandPad, w = bw - MenuRows.BandPad * 2f;
            float set;
            bool toggled;
            if (SliderTick(x, ref y, w, k, TextAhead, TipAhead, LineAhead, 1f, 60f, 1f, _lineAheadOn.Value, !_showLines, out set, out toggled)) { _lineAheadNow = set; QueueLineWrite(); }
            if (toggled) _lineAheadOn.Value = !_lineAheadOn.Value;
            return y;
        }

        // Checkpoints: off / dots / dots and labels, then what a label holds, then a refused edit's answer
        private float DrawCheckpointRows(float bx, float y, float bw)
        {
            RowLook k = PageLook.Inside(), dk = MenuRows.DenseRow.WithEdge(0f);
            float x = bx + MenuRows.BandPad, w = bw - MenuRows.BandPad * 2f;
            bool off = !_showLines;
            MarkSpec sp = MarkSettings;
            float ry = y;
            int mode = MenuRows.Choice(x, ref y, w, k, TextCheckpointMode, MarkWords, (int)sp.Mode, off);
            RefreshMarkStatus(MarkDrawn);   // the hint speaks of what is drawn, not of cut fields still saved
            UiKit.Hint(RowRect(x, ry, w, k), _markStatus.text.Length > 0 ? _markStatus : TipMarks);   // why nothing (or less) shows: the row's hint (T-0901)
            if (mode >= 0 && mode != (int)sp.Mode) SetMarkMode((MarkSpec.Kind)mode);
            sp = MarkSettings;
            if (sp.Labels) y = DrawLabelOptions(x, y, w, dk, sp, off);
            return NoteBelowStatus(x, y, w);
        }

        private float DrawMoreLinesPart(float bx, float y, float bw)
        {
            RowLook k = PageLook.Inside();
            return DrawMoreLines(bx + MenuRows.BandPad, y, bw - MenuRows.BandPad * 2f, k, !_showLines);
        }

        // Watching the comparison run (one action row under the mock's rows, no band; T-0886)
        private float DrawWatchPart(float bx, float y, float bw)
        {
            RowLook k = PageLook.Inside();
            y = DrawWatch(bx + MenuRows.BandPad, y, bw - MenuRows.BandPad * 2f, k);
#if DEV
            if (ViewsMock.ShowWatchDetails) y = DrawValueChooser(y, bw - MenuRows.BandPad * 2f);   // the mock has no such block (T-0886; kept choice still drives the bar)
#endif
            return y;
        }

        private static readonly GUIContent TipAhead = new GUIContent("Draw only the next few seconds of the comparison line, from where its ghost is.");

        // What a checkpoint's label holds: ticks in a wrapping strip, the items list, the layout.
        private float DrawLabelOptions(float x, float y, float w, RowLook k, MarkSpec sp, bool off)
        {
            RefreshMarkChannels(sp);
            MenuRows.RowLine(x, y, w);
            MenuRows.Text(new Rect(x, y, w, k.H), TextLabelShows, k.Label, TextAnchor.MiddleLeft, off ? MenuRows.Faint : MenuRows.White, false);
            float x0 = x + MenuRows.Width(TextLabelShows, k.Label, false) + 22f, right = x + w, cx = x0;
            // the mock's three ticks end at the row's end, as its other values do; the extras wrap from the label on
            if (!ViewsMock.ShowLabelExtras)
                cx = Mathf.Max(x0, right - StripWidth(k, WordTime) - StripWidth(k, WordDelta) - StripWidth(k, WordSpeed) - StripItemGap * 2f);
            MarkSpec edit = null;
            bool v;
            v = StripTick(ref cx, ref y, x0, right, k, WordTime, TipMarkTime, sp.Time, off);
            if (v) { edit = MarkSpec.Parse(sp.Serialize()); edit.Time = !sp.Time; }
            v = StripTick(ref cx, ref y, x0, right, k, WordDelta, TipMarkDelta, sp.Delta, off);
            if (v) { edit = MarkSpec.Parse(sp.Serialize()); edit.Delta = !sp.Delta; }
            if (ViewsMock.ShowLabelExtras)
            {
                v = StripTick(ref cx, ref y, x0, right, k, WordSegment, TipMarkSegment, sp.Segment, off);
                if (v) { edit = MarkSpec.Parse(sp.Serialize()); edit.Segment = !sp.Segment; }
            }
            v = StripTick(ref cx, ref y, x0, right, k, WordSpeed, TipMarkSpeed, sp.Speed, off);
            if (v) { edit = MarkSpec.Parse(sp.Serialize()); edit.Speed = !sp.Speed; }
            for (int c = 0; ViewsMock.ShowLabelExtras && c < _markChans.Count; c++)
            {
                bool on = sp.HasChannel(_markChans[c]);
                if (StripTick(ref cx, ref y, x0, right, k, _markChanLabels[c], _markChanTips[c], on, off))
                {
                    edit = MarkSpec.Parse(sp.Serialize());
                    edit.SetChannel(_markChans[c], !on);
                }
            }
            y += k.H;
            if (!ViewsMock.ShowLabelExtras) return ApplyLabelEdit(y, edit);

            // Items: folded, a run can hold dozens; none held says so (T-0408). A plain spot's
            // comparison run is another spot's: no Items fold (T-0505).
            Segment cur = _practice != null ? _practice.CurrentSegment : null;
            bool untimed = cur != null && !cur.IsTimed;
            if (untimed) { /* nothing drawn */ }
            else if (_markItems.Count == 0) y += UiText.DrawDim(x, y, w, TipMarkItemsNone) + 2f;
            else
            {
                float ry = y;
                if (MenuRows.ActionRow(x, ref y, w, k, _markItemsFold, _markItemsOpen ? WordClose : WordOpen, !off)) _markItemsOpen = !_markItemsOpen;
                UiKit.Hint(RowRect(x, ry, w, k), TipMarkItems);
                if (_markItemsOpen)
                {
                    // Three rows at most so the rows below stay on screen.
                    float viewH = Mathf.Min(_markItemsH, MarkItemsMaxH);
                    Rect area = new Rect(x, y, w, viewH);
                    float iw = _markItemsFrame.Begin(MarkItemsBarId, area, MenuRows.Black);
                    float iy = 0f, icx = 0f;
                    for (int c = 0; c < _markItems.Count; c++)
                    {
                        bool on = sp.HasItem(_markItems[c]);
                        if (StripTick(ref icx, ref iy, 0f, iw, k, _markItemLabels[c], TipMarkItem, on, off))
                        {
                            edit = MarkSpec.Parse(sp.Serialize());
                            edit.SetItem(_markItems[c], !on);
                        }
                    }
                    _markItemsH = iy + k.H;
                    _markItemsFrame.End(_markItemsH);
                    y += viewH + 4f;
                }
            }

            // Label layout (T-0406): one line, or a line per group; a group can join the one above.
            if (TipTick(x, ref y, w, k, TextWrapLabel, TipMarkWrap, sp.Wrap, off)) { edit = MarkSpec.Parse(sp.Serialize()); edit.Wrap = !sp.Wrap; }
            if (sp.Wrap && sp.Channels.Count > 0 && TipTick(x, ref y, w, k, TextJoinStats, TipMarkJoinStats, sp.JoinStats, off))
            { edit = MarkSpec.Parse(sp.Serialize()); edit.JoinStats = !sp.JoinStats; }
            if (sp.Wrap && sp.Items.Count > 0 && TipTick(x, ref y, w, k, TextJoinItems, TipMarkJoinItems, sp.JoinItems, off))
            { edit = MarkSpec.Parse(sp.Serialize()); edit.JoinItems = !sp.JoinItems; }

            return ApplyLabelEdit(y, edit);
        }

        private float ApplyLabelEdit(float y, MarkSpec edit)
        {
            if (edit != null)
            {
                // At least one field: an empty label is "dots only".
                if (edit.Limited(ViewsMock.ShowLabelExtras).FieldCount == 0) _markNoteText = "Keep at least one field, or choose dots only.";
                else { _markNoteText = ""; SetMarkSpec(edit); }
            }
            return y;
        }

        // Why nothing (or less) shows, in words: the Checkpoints row's hover hint.
        private void RefreshMarkStatus(MarkSpec sp)
        {
            Segment cur = _practice != null ? _practice.CurrentSegment : null;
            bool untimed = cur != null && !cur.IsTimed;
            int splits = _timer.ReferenceAttempt != null && _timer.ReferenceAttempt.Splits != null ? _timer.ReferenceAttempt.Splits.Length : 0;
            if (!ReferenceEquals(_markStatusFor, _timer.ReferenceAttempt) || _markStatusVer != _markSpecVer || _markStatusCount != _markCount ||
                _markStatusUntimed != untimed)
            {
                _markStatusFor = _timer.ReferenceAttempt; _markStatusVer = _markSpecVer; _markStatusCount = _markCount; _markStatusUntimed = untimed;
                _markStatus.text = MarkLabels.Status(sp, _timer.ReferenceAttempt, _markCount, splits, untimed);
            }
        }

        // The answer to a refused edit ("keep at least one field") stays on the page.
        private float NoteBelowStatus(float x, float y, float w)
        {
            float h = 0f;
            if (_markNoteText.Length > 0)
            {
                if (_markNote.text != _markNoteText) _markNote.text = _markNoteText;
                h += UiText.Draw(x, y + h + 4f, w, _markNote) + 6f;
            }
            return y + h;
        }

        // The site's runners and the own runs as lines beside the compared one.
        private float DrawMoreLines(float x, float y, float w, RowLook k, bool off)
        {
            RefreshExtraPicks();
            ExtraTick(x, ref y, w, k, ExtraPicks.Pb, TextXPb, TipXPb, off);
            ExtraTick(x, ref y, w, k, ExtraPicks.Last, TextXLast, TipXLast, off);
            ExtraTick(x, ref y, w, k, ExtraPicks.Best, TextXBest, TipXBest, off);
            for (int i = 0; i < _others.Count && i < _xOtherText.Count; i++)
            {
                if (string.IsNullOrEmpty(_others[i].RunnerId)) continue;
                ExtraTick(x, ref y, w, k, ExtraPicks.RunnerToken(_others[i].RunnerId), _xOtherText[i], TipXSite, off);
            }
            y += NoteBelow(x, y, w, _xStatus);
            if (_xNote.Length > 0)
            {
                if (_xNoteText.text != _xNote) _xNoteText.text = _xNote;
                y += UiText.Draw(x, y, w, _xNoteText) + 2f;
            }
            return y;
        }

        // The picks and the site runners' texts, current (the page can draw before the first tick).
        private void RefreshExtraPicks()
        {
            if (!string.Equals(_extraCfg.Value, _xRaw)) { _xRaw = _extraCfg.Value; _xPicks = ExtraPicks.Parse(_xRaw); }
            if (_xOthersDirty)
            {
                _xOthersDirty = false;
                _xOtherText.Clear();
                for (int i = 0; i < _others.Count; i++)
                    _xOtherText.Add(new GUIContent(_others[i].Name + "  " + Format(_others[i].Duration)));
            }
        }

        private void ExtraTick(float x, ref float y, float w, RowLook k, string token, GUIContent label, GUIContent tip, bool off)
        {
            bool on = ExtraPicks.IndexOf(_xPicks, token) >= 0;
            if (!TipTick(x, ref y, w, k, label, tip, on, off)) return;
            System.Collections.Generic.List<string> next = ExtraPicks.Parse(_extraCfg.Value);
            if (!ExtraPicks.Set(next, token, !on))
            {
                _xNote = "Six extra lines at most - switch one off first.";
                return;
            }
            _xNote = "";
            string value = ExtraPicks.Serialize(next);
            _extraCfg.Value = value;
            Ctx.Log.LogInfo("Run lines: extra line " + token + " " + (!on ? "on" : "off") + " (now '" + value + "').");
        }

        // Watching the comparison run: the camera's switch, its clock and the keys that work.
        private float DrawWatch(float x, float y, float w, RowLook k)
        {
            // one action row under the mock's rows (no band): the comparison run's start (T-0886)
            if (MenuRows.ActionRow(x, ref y, w, k, TextWatch, _camOn ? WordStop : WordWatch, true)) ToggleReplayCamera();
            if (!ViewsMock.ShowWatchDetails)
            {
                if (_camStatusText.text.Length > 0) y += UiText.DrawDim(x, y, w, _camStatusText);   // why it did not start
                return y;
            }
            y += 4f;
            y += UiText.DrawDim(x, y, w, CameraHeading);

            Attempt src = Watched;
            if (src != null && src.Samples.Count >= 2)
            {
                bool recorded = src.Anim != null && src.Anim.HasPose;
                y += UiText.DrawDim(x, y, w, !recorded ? ArmsOlderText : (_armsFailed ? _armsFailText : ArmsRecordedText));
            }

            if (_camOn)
            {
                y += UiText.DrawDim(x, y, w, _camTimeText);
                float set;
                if (MenuRows.SliderRow(x, ref y, w, k, TextTime, _clock.T, 0f, Mathf.Max(0.01f, _clock.Duration), Mathf.Max(0.01f, _clock.Duration), 0.1f, 1, false, out set))
                {
                    _clock.T = set;
                    _camSnap = true;
                }
                // the clock's keys as bare capitals on one line
                MenuRows.RowLine(x, y, w);
                float right = x + w;
                right = ClockAction(right, y, k, WordFaster, 0);
                right = ClockAction(right, y, k, WordSlower, 1);
                right = ClockAction(right, y, k, WordFwd, 2);
                right = ClockAction(right, y, k, WordBack, 3);
                ClockAction(right, y, k, _clock.Paused ? WordPlay : WordPause, 4);
                y += k.H;
            }
            if (_camStatusText.text.Length > 0) y += UiText.DrawDim(x, y, w, _camStatusText);
            SyncBarHint();   // reference checks only: rebuilds the help when a bind changed
            y += UiText.DrawDim(x, y, w, _cameraHelp);
            return y;
        }

        // One clock action at `right`; returns the next one's right edge.
        private float ClockAction(float right, float y, RowLook k, GUIContent word, int which)
        {
            float aw = MenuRows.ActionWidth(word, k.Value);
            if (MenuRows.Action(new Rect(right - aw, y, aw, k.H), word, k.Value, true, TextAnchor.MiddleRight))
            {
                switch (which)
                {
                    case 0: _clock.Faster(); break;
                    case 1: _clock.Slower(); break;
                    case 2: _clock.Seek(1f); _camSnap = true; break;
                    case 3: _clock.Seek(-1f); _camSnap = true; break;
                    default: _clock.TogglePause(); break;
                }
            }
            return right - aw - 16f;
        }

        // --- the PREVIEW frames (SettingsRegistry.Preview; drawn by Views) -------------------

        private readonly RunLinesLook _lineLook = new RunLinesLook();
        private readonly ReplayLook _replayLook = new ReplayLook();
        private readonly System.Collections.Generic.List<string> _previewLabel = new System.Collections.Generic.List<string>();
        private int _previewLabelVer = -1;

        private void PreviewRunLines(Rect frame)
        {
            RunLinesLook l = _lineLook;
            MarkSpec sp = MarkDrawn;
            if (_previewLabelVer != _markSpecVer) { _previewLabelVer = _markSpecVer; ViewsPreviewMath.MarkLines(sp, _previewLabel); }
            RefreshExtraPicks();
            l.Opacity = LineOpacity; l.WidthPx = LineWidth; l.Behind = LineBehind;
            l.LiveLine = _ownLineLiveCfg.Value; l.KeepDone = _keepDoneCfg.Value; l.KeepFailed = _keepFailedCfg.Value;
            l.BySpeed = _lineBySpeedCfg.Value; l.AheadOn = _lineAheadOn.Value; l.AheadSeconds = LineAhead;
            l.Ghost = _ghostCfg.Value; l.Figure = FigureLook; l.Marks = (int)sp.Mode; l.LabelLines = _previewLabel;
            l.Extras = _xPicks.Count; l.On = _showLines;
            ViewsPreview.RunLines(frame, l);
        }

        private void PreviewReplay(Rect frame)
        {
            ReplayLook l = _replayLook;
            l.View = (int)_camView; l.Figure = FigureLook; l.Buildings = _replayBuildingsCfg.Value;
            l.Events = _replayMarkersCfg.Value; l.Opacity = ReplayOpacity;
            ViewsPreview.Replay(frame, l);
        }
    }
}
