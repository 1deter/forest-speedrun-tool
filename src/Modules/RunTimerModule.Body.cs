using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // The panel's body (split from RunTimerModule.Splits.cs, T-1023): the
    // order under the clock, the split rows, their clicks and the 100% lines.
    public sealed partial class RunTimerModule
    {
        // --- the order under the clock (T-0743) ------------------------------------------

        private static readonly string[] LineKeys = { "Previous", "SumOfBest", "BestPossible", "Pace", "Save", "Pb", "Attempts", "PbChance", "Playtime" };
        // >= 0: a summary line (Line); < 0: -(HudLines index + 1), a docked value.
        private readonly List<int> _orderItems = new List<int>();
        private List<string> _orderEntries = new List<string>();
        private string _orderFrom;
        private int _orderDockVersion = -1;
        private readonly List<string> _dockedKeysNow = new List<string>();

        /// The merged order, rebuilt only when the saved text or the docked values changed.
        private void RefreshClockOrder()
        {
            HudWidgets widgets = Host.Hud.Widgets;
            if (widgets == null || _clockOrderCfg == null) return;
            string saved = _clockOrderCfg.Value;
            if (ReferenceEquals(saved, _orderFrom) && widgets.TextVersion == _orderDockVersion && _orderItems.Count > 0) return;
            _orderFrom = saved;
            _orderDockVersion = widgets.TextVersion;
            _dockedKeysNow.Clear();
            List<int> docked = widgets.DockedLines;
            for (int i = 0; i < docked.Count; i++) if (HudLines.Offered(docked[i])) _dockedKeysNow.Add(HudLines.All[docked[i]].ConfigKey);   // a value with no row (cut to the mock) is not in the order (T-0920)
            _orderEntries = EditHudLayout.ClockOrder(saved, LineKeys, _dockedKeysNow);
            _orderItems.Clear();
            for (int i = 0; i < _orderEntries.Count; i++)
            {
                string key = EditHudLayout.KeyOf(_orderEntries[i]);
                if (EditHudLayout.IsLine(_orderEntries[i])) _orderItems.Add(System.Array.IndexOf(LineKeys, key));
                else _orderItems.Add(-(HudLines.IndexOfKey(key) + 1));
            }
        }

        /// Lays the timer out at (x, y), `w` wide, and returns its height;
        /// draws only when `draw` (a first pass measures it for the backdrop).
        private float TimerBody(float x, float y0, float w, int maxRows, TimerLook look, bool draw)
        {
            if (look == TimerLook.ClockOnly)
            {
                // The clock alone, in a box as wide as it needs at the panel's right.
                float bw = Mathf.Min(w, ClockWidth() + 2f * PadX), bh = TimerH + 8f;
                if (draw)
                {
                    Rect box = new Rect(x + w - bw, y0, bw, bh);
                    DrawBackdrop(box, Opacity);
                    DrawTimer(box.x + PadX, y0 + 4f, bw - 2f * PadX);
                }
                return bh;
            }
            bool compact = look == TimerLook.Compact;
            if (draw)
            {
                float full = TimerBody(x, y0, w, maxRows, look, false);
                if (look == TimerLook.Panel) DrawBackdrop(new Rect(x, y0, w, full), Opacity);
                float under = look == TimerLook.Panel ? Mathf.Clamp01(Opacity) : 0f;
                _deltaPad = new Color(0f, 0f, 0f, under >= DeltaPadTotal ? 0f : 1f - (1f - DeltaPadTotal) / (1f - under));
            }
            float ix = x + PadX, iw = w - 2f * PadX;
            float y = y0 + PadTop;
            int total = _shownRows;
            int shown = TimerLayout.Shown(maxRows, total);
            bool windowed = shown < total;

            // A replay's timer (T-0783, mock T-0712-modes.html rp): no title, no VS line and
            // no big clock; the comparison heads the name column, the column headings always on.
            bool replay = ReplayForm;
            // The category, the comparison (or ABORTED) under it, n / total while cut.
            if (replay) { }
            else if (draw)
            {
                CrispText.Label(new Rect(ix, y, iw, TitleH), _catTitle, compact ? _tTitleR : _tTitle);
                if (windowed && !compact) CrispText.Label(new Rect(ix, y, iw, TitleH), _countText, _tCount);
            }
            if (!replay) y += TitleH;
            if (draw && !replay)
            {
                GUIStyle vs = _aborted ? (compact ? _tAbortedR : _tAborted) : (compact ? _tVsR : _tVs);
                CrispText.Label(new Rect(ix, y, iw, VsH), _aborted ? AbortedText : _vsText, vs);
                if (windowed && compact) CrispText.Label(new Rect(ix, y, iw, VsH), _countText, _tVs);
            }
            if (!replay)
            {
                y += VsH + 6f;
                if (draw && !compact) Band(new Rect(x, y - 3f, w, 1f), SeparatorColour);
            }

            int cols = 0;
            for (int c = 0; c < ColCount; c++) if (ColShown(c)) cols++;
            float colW = 76f + 12f * Mathf.Max(TimeDecimals.Value, DeltaPlaces);   // the mock's 100 at 2 decimals
            // Many columns on a narrow panel: they share what the names leave (at least 90 px).
            if (cols > 0 && cols * colW > iw - 90f) colW = Mathf.Max(40f, (iw - 90f) / cols);
            float nameW = Mathf.Max(40f, iw - cols * colW);
            float cellsX = ix + iw - cols * colW;

            if ((_headingsCfg.Value || replay) && cols > 0)
            {
                if (draw)
                {
                    if (replay) CrispText.Label(new Rect(ix, y, nameW, HeadingH), _vsText, _tHeadingL);
                    float cx = cellsX;
                    for (int c = 0; c < ColCount; c++)
                    {
                        if (!ColShown(c)) continue;
                        CrispText.Label(new Rect(cx, y, colW, HeadingH), _colTitles[c], _tHeading);
                        cx += colW;
                    }
                }
                y += HeadingH;
            }

            int start = TimerLayout.WindowStart(_focusRow, shown, total);
            for (int k = 0; k < shown; k++)
            {
                int r = TimerLayout.RowAt(k, start, shown, total);
                if (windowed && k == shown - 1)
                {
                    // The last split, pinned under a line.
                    if (draw && !compact) Band(new Rect(x, y + 1f, w, 1f), SeparatorColour);
                    y += 3f;
                }
                if (draw && r >= 0 && r < total) DrawTimerRow(r, x, w, ix, iw, y, nameW, cellsX, colW, look);
                if (draw && replay && r >= 0 && r < total) SplitRowClick(r, total, new Rect(x, y, w, RowH));
                y += RowH;
                if (replay && Ctx.Replay.Actions && r >= 0 && r < total) y = ActionLines(r, total, ix, iw, y, draw);
            }
            // Edit mode: the rows the setting has room for but this run does
            // not fill stay empty, so the bottom edge shows the setting.
            if (HudEditing && maxRows > shown) y += (maxRows - shown) * RowH;

            // LiveSplit's order: the splits, the timer, then the summary lines.
            if (TimerInPanel && !replay)
            {
                if (draw) DrawTimer(ix, y, iw);
                y += TimerH;
            }

            // Under the clock: the summary lines and the values placed in the
            // timer, one list in the runner's order (T-0743).
            bool any = false;
            for (int k = 0; k < _orderItems.Count; k++)
            {
                int item = _orderItems[k];
                if (item >= 0)
                {
                    if (!_lines2[item].Value) continue;
                    if (!any)
                    {
                        y += 6f;
                        if (draw && !compact) Band(new Rect(x, y - 3f, w, 1f), SeparatorColour);
                        any = true;
                    }
                    if (draw)
                    {
                        CrispText.Label(new Rect(ix, y, iw - 90f, LineH), _lineLabels[item], _tLineLabel);
                        GUIStyle st = _tLineValue;
                        if (item == (int)Line.Previous)
                        {
                            // The line's own size in the delta's colour (set, nothing allocated).
                            st = _tLinePrevious;
                            st.normal.textColor = Styles.Colour[(int)SplitTable.ColourOf(_summary.PreviousSegment, _summary.PreviousSegment, float.NaN, float.NaN)].normal.textColor;
                        }
                        // The whole row, right-aligned: a long value ("100% (Congrats!)")
                        // is cut only when it meets its label, not at a fixed column.
                        CrispText.Label(new Rect(ix, y, iw, LineH), _lineValues[item], st);
                    }
                    y += LineH;
                }
                else
                {
                    // A HUD value placed in the timer (T-0338): a name left, its value right.
                    int li = -item - 1;
                    int slots = DockedSlots(li);
                    if (slots == 0) continue;
                    if (!any)
                    {
                        y += 6f;
                        if (draw && !compact) Band(new Rect(x, y - 3f, w, 1f), SeparatorColour);
                        any = true;
                    }
                    if (draw) DrawDockedRow(li, ix, y, iw);
                    y += slots * RowH;
                }
            }

            // The 100% lines (T-0752): "FOUND 120 / 195", a block or a group; the number rolls.
            CollectiblesModule hundred = Hundred;
            if (hundred != null)
            {
                IList<HundredTimerLine> hl = hundred.TimerLines;
                for (int k = 0; k < hl.Count; k++)
                {
                    if (!any)
                    {
                        y += 6f;
                        if (draw && !compact) Band(new Rect(x, y - 3f, w, 1f), SeparatorColour);
                        any = true;
                    }
                    if (draw) DrawHundredLine(hl[k], ix, y, iw);
                    y += LineH;
                }
            }
            return y + 6f - y0;
        }

        // A replay's actions under their split (T-0783, mock ra): the watched run's merged
        // actions up to its clock, at most ActionsPerSplit a split, the latest kept; the
        // name left, its time right, in the summary lines' look.
        private const int ActionsPerSplit = 4;
        private readonly List<ReplayActions.Group> _rActions = new List<ReplayActions.Group>();
        private Attempt _rActionsFor;
        private int _rActionsCount = -1;
        private readonly GUIContent _rActionName = new GUIContent(""), _rActionTime = new GUIContent("");

        private float ActionLines(int r, int rows, float ix, float iw, float y, bool draw)
        {
            Attempt a = ReferenceAttempt;
            if (a == null) return y;
            int count = a.Events != null ? a.Events.Count : 0;
            if (!ReferenceEquals(a, _rActionsFor) || count != _rActionsCount)
            {
                _rActionsFor = a;
                _rActionsCount = count;
                ReplayActions.Merge(a.Events, _rActions);
            }
            int first;
            int n = ReplayActions.OfSplit(_rActions, a.Splits, rows, r, _l.WatchClock, ActionsPerSplit, out first);
            for (int i = 0; i < n; i++)
            {
                if (draw)
                {
                    ReplayActions.Group g = _rActions[first + i];
                    _rActionName.text = g.Plain;      // strings kept in the group: nothing allocated
                    _rActionTime.text = g.TimeText;
                    CrispText.Label(new Rect(ix + 12f, y, iw - 102f, LineH), _rActionName, _tLineLabel);
                    CrispText.Label(new Rect(ix, y, iw, LineH), _rActionTime, _tLineValue);
                }
                y += LineH;
            }
            return y;
        }

        // A replay with its cursor freed (mock rc): a click on a split row jumps to where
        // that split's stretch starts (the split before's time; the run's start for the first).
        private void SplitRowClick(int r, int rows, Rect row)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.MouseDown || e.button != 0 || !Cursor.visible || !row.Contains(e.mousePosition)) return;
            Attempt a = ReferenceAttempt;
            if (a == null) return;
            float t = 0f;
            if (r > 0)
            {
                if (a.Splits == null || a.Splits.Length != rows - 1 || float.IsNaN(a.Splits[r - 1])) return;
                t = a.Splits[r - 1];
            }
            e.Use();
            _l.SeekWatch(t);
        }

        /// The timer as a replay shows it (T-0783): watching the comparison, not laying the HUD out.
        private bool ReplayForm
        {
            get { return Ctx.Replay != null && Ctx.Replay.On && _l.WatchingComparison && !HudEditing; }
        }

        private CollectiblesModule _hundred;
        private CollectiblesModule Hundred
        {
            get
            {
                if (_hundred == null) _hundred = Host.Find<CollectiblesModule>();
                return _hundred;
            }
        }

        /// One 100% line: its name left, the number right (green when complete); the found number rolls.
        private void DrawHundredLine(HundredTimerLine line, float x, float y, float w)
        {
            GUIStyle st = line.Complete ? _tColour[(int)SplitColour.AheadGaining] : _tCell;
            CrispText.Label(new Rect(x, y, w - 90f, LineH), line.LabelText, _tLineLabel);
            CrispText.Label(new Rect(x, y, w, LineH), line.Suffix, st);
            float sw = CrispText.CalcSize(st, line.Suffix).x;
            RollDraw.Draw(new Rect(x, y, w - sw, LineH), line.Roll, st, Time.unscaledTime);
        }

        private readonly Dictionary<string, GUIContent> _hundredLabels = new Dictionary<string, GUIContent>();

        /// Edit HUD: tick the 100% total, a block or a group as a line under the clock.
        private float DrawHundredPicks(float y, float w)
        {
            CollectiblesModule hundred = Hundred;
            if (hundred == null) return y;
            IList<HundredChoice> choices = hundred.TimerChoices();
            for (int i = 0; i < choices.Count; i++)
            {
                GUIContent label;
                if (!_hundredLabels.TryGetValue(choices[i].Key, out label))
                {
                    label = new GUIContent((choices[i].Indented ? "    " : " ") + choices[i].Label);
                    _hundredLabels[choices[i].Key] = label;
                }
                bool on = hundred.TimerLineOn(choices[i].Key);
                bool v = EditRows.Tick(ref y, w, on, label);
                if (v != on) hundred.ToggleTimerLine(choices[i].Key);
            }
            return y;
        }

        private static readonly GUIContent AbortedText = new GUIContent("ABORTED");
        private static readonly Color SeparatorColour = new Color(1f, 1f, 1f, 0.12f);
        private static readonly Color DarkBand = new Color(0f, 0f, 0f, 0.55f);

        // A dark pad behind a coloured delta: red over a sunlit patch
        // measured 2.6-3.2:1 through the panel (tester run 32). Panel and pad
        // together reach .85 black (about 5:1 for #FF5C5C over white), so
        // the pad is lighter over a darker panel and darkest with none
        // (transparent / compact looks).
        private const float DeltaPadH = 24f;
        private const float DeltaPadTotal = 0.85f;
        private Color _deltaPad;

        /// One split: the current one on a band with the accent bar, the ones
        /// to come faded. The compact list is right-aligned and its band ends
        /// at the split's name.
        private void DrawTimerRow(int r, float x, float w, float ix, float iw, float y, float nameW, float cellsX, float colW, TimerLook look)
        {
            bool cur = _rowCurrent[r];
            bool future = !cur && !_rowReached[r];
            GUIStyle nameSt = future ? _tNameDim : _tName;
            if (look == TimerLook.Compact)
            {
                GUIContent shown = RowName(r, cellsX - ix - 8f);
                float nw = CrispText.CalcSize(_tName, shown).x;
                float nx = Mathf.Max(ix, cellsX - nw - 8f);
                if (cur)
                {
                    Band(new Rect(nx - 6f, y, x + w - (nx - 6f), RowH), DarkBand);
                    Band(new Rect(x + w - 3f, y, 3f, RowH), UiKit.Accent);
                }
                CrispText.Label(new Rect(nx, y, cellsX - nx, RowH), shown, nameSt);
            }
            else
            {
                if (cur)
                {
                    Color band = look == TimerLook.Panel ? new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0.22f) : DarkBand;
                    Band(new Rect(x, y, w, RowH), band);
                    Band(new Rect(x, y, 3f, RowH), UiKit.Accent);
                }
                CrispText.Label(new Rect(ix, y, nameW, RowH), RowName(r, nameW - 8f), nameSt);
            }
            float cx = cellsX;
            for (int c = 0; c < ColCount; c++)
            {
                if (!ColShown(c)) continue;
                GUIStyle st = future ? _tCellDim : _tCell;
                GUIContent cell = _cells[r * ColCount + c];
                if (c == (int)Col.Delta || c == (int)Col.SegmentDelta)
                {
                    st = (future ? _tColourDim : _tColour)[(int)_rowColours[r]];
                    if (cell.text.Length > 0 && _deltaPad.a > 0f)
                    {
                        float tw = Mathf.Min(colW, CrispText.CalcSize(st, cell).x + 8f);
                        Band(new Rect(cx + colW - tw + 1f, y + (RowH - DeltaPadH) * 0.5f, tw, DeltaPadH), _deltaPad);
                    }
                }
                CrispText.Label(new Rect(cx, y, colW, RowH), cell, st);
                cx += colW;
            }
        }

        /// Row r's name as drawn: cut with "..." to `room` (the gap before the
        /// numbers kept), measured only when the name, the room or the size moved.
        private GUIContent RowName(int r, float room)
        {
            while (_rowShown.Count <= r) { _rowShown.Add(new GUIContent("")); _rowCuts.Add(new CutMemo()); }
            if (_nameWidth == null) _nameWidth = NameWidth;
            if (_rowCuts[r].Update(_rowNames[r].text, Mathf.Floor(room), _tName.fontSize, _nameWidth))
                _rowShown[r].text = _rowCuts[r].Text;
            return _rowShown[r];
        }

        private float NameWidth(string s)
        {
            _nameMeasure.text = s;
            return CrispText.CalcSize(_tName, _nameMeasure).x;
        }
    }
}
