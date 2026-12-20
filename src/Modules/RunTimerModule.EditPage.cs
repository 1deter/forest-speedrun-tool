using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // Edit HUD's Timer page and the runner name row in Settings (split from
    // RunTimerModule.Splits.cs, T-1023).
    public sealed partial class RunTimerModule
    {
        // --- Edit HUD's Timer page (T-0743) ---------------------------------------------
        //
        // The timer is switched on and set up where it is shown (author,
        // 2026-10-10, T-0257): picked in Edit HUD's list, its options are one
        // flat page (mock docs/mocks/T-0712-edithud.html rev 1b) while it
        // redraws on screen. A layout hides the options it does not use and
        // never rewrites them (Data/EditHudLayout.Uses).

        private static readonly GUIContent ElementTitle = new GUIContent("Timer");
        private static readonly GUIContent[] LookChoices =
        {
            new GUIContent("PANEL"), new GUIContent("TRANSPARENT"), new GUIContent("COMPACT"), new GUIContent("CLOCK")
        };
        private readonly GUIContent _rowsShown = new GUIContent("");
        private int _rowsShownFor = -1;
        private static readonly GUIContent[] ClockChoices = { new GUIContent("IN THE TIMER"), new GUIContent("ON ITS OWN") };
        private static readonly GUIContent LiveDeltaText = new GUIContent("Live delta");
        private static readonly GUIContent LiveDeltaTip = new GUIContent(
            "Ahead or behind right now, from the player's place on the comparison's path. A dash off it.");
        private static readonly GUIContent LiveDeltaNeedsText = new GUIContent("Needs a recording: PB, last run or a runner");
        private static readonly GUIContent[] DecimalChoices = { new GUIContent("0"), new GUIContent("1"), new GUIContent("2"), new GUIContent("3") };
        private static readonly GUIContent[] ColourNames = { new GUIContent("Ahead"), new GUIContent("Behind"), new GUIContent("Best segment") };
        private readonly List<GUIContent> _orderLabels = new List<GUIContent>();
        private readonly List<bool> _orderOn = new List<bool>();
        private readonly Dictionary<int, GUIContent> _valueLabels = new Dictionary<int, GUIContent>();

        public int ElementOrder { get { return 0; } }
        public GUIContent ElementName { get { return ElementTitle; } }
        public bool ElementOn { get { return _splitsPanel.Value; } }
        /// The panel as drawn this frame or the last; empty once it stops
        /// drawing (a spot cleared, the results showing), so the held 100%
        /// list does not keep room for a panel that is gone (T-0752 F5).
        public Rect ElementRect { get { return Time.frameCount - _panelDrawnFrame <= 2 ? _panelDrawn : new Rect(); } }
        public GUIContent ElementSummary { get { return LookChoices[(int)Look]; } }

        public void SetElementOn(bool on)
        {
            if (_splitsPanel.Value != on) _splitsPanel.Value = on;
        }

        public float DrawElementPage(float y, float w)
        {
            return Ctx.Settings.DrawPageAt(SettingsPages.EditTimer, 0f, y, w);
        }

        // The Timer page's rows, declared once (T-0957): the registry draws them in Edit HUD's column
        // with its bands (the same ground over every band, first included). An option a layout does
        // not use is not shown and never rewritten (Data/EditHudLayout.Uses).
        private sealed class ColumnRow
        {
            public RunTimerModule M;
            public int C;
            public bool Get() { return M._cols[C].Value; }
            public void Set(bool v) { M._cols[C].Value = v; M._splitsDirty = true; }
            public bool Shown() { return EditHudLayout.Uses(M.Look, TimerOption.Columns) && TimerLayout.ColumnOffered(C); }
        }

        private bool UsesSplitsShown() { return EditHudLayout.Uses(Look, TimerOption.SplitsShown); }
        private bool UsesBackdrop() { return EditHudLayout.Uses(Look, TimerOption.Backdrop); }
        private bool UsesColumns() { return EditHudLayout.Uses(Look, TimerOption.Columns); }
        private bool UsesUnderClock() { return EditHudLayout.Uses(Look, TimerOption.UnderTheClock); }
        private bool ClockOnItsOwnShown() { return TimerLayout.ClockOnItsOwnOffered; }
        private bool ClockColouredShown() { return TimerLayout.ClockColouredOffered; }
        private bool DeltaDecimalsShown() { return TimerLayout.DeltaDecimalsOffered; }
        private bool HundredShown() { return UsesUnderClock() && Hundred != null && !HundredTimerLines.ChooserCutToMock; }   // the chooser has no row in any mock; the lines still draw (T-0920)
        private bool LiveDeltaShown() { return UsesColumns() && TimerLayout.ColumnOffered(0); }

        private int LookNow() { return (int)Look; }
        private void SetLook(int pick)
        {
            if (pick == (int)Look) return;
            _lookCfg.Value = TimerLayout.LookNames[pick];
            _splitsDirty = true;
            Ctx.Log.LogInfo("Splits panel: look " + TimerLayout.LookNames[pick] + ".");
        }

        private GUIContent RowsShownNow()
        {
            int rows = _panelRows.Value;
            if (rows != _rowsShownFor) { _rowsShownFor = rows; _rowsShown.text = rows.ToString(); }
            return _rowsShown;
        }
        private bool CanFewerRows() { return _panelRows.Value > MinPanelRows; }
        private bool CanMoreRows() { return _panelRows.Value < MaxPanelRows; }
        private void StepRows(int step)
        {
            _panelRows.Value = Mathf.Clamp(_panelRows.Value + step, MinPanelRows, MaxPanelRows);
            _splitsDirty = true;
            Ctx.Log.LogInfo("Splits panel: " + _panelRows.Value + " splits shown.");
        }

        private int ClockNow() { return _timerInPanel.Value ? 0 : 1; }
        private void SetClock(int clock) { if (clock != ClockNow()) SetTimerInPanel(clock == 0); }
        private bool ClockColourNow() { return _clockColourCfg.Value; }
        private void SetClockColour(bool v) { if (v != _clockColourCfg.Value) _clockColourCfg.Value = v; }
        private int TimeDecimalsNow() { return Mathf.Clamp(TimeDecimals.Value, 0, 3); }
        private void SetTimeDecimals(int td) { if (td != TimeDecimals.Value) { TimeDecimals.Value = td; _splitsDirty = true; } }
        private int DeltaDecimalsNow() { return Mathf.Clamp(DeltaDecimals.Value, 0, 3); }
        private void SetDeltaDecimals(int dd) { if (dd != DeltaDecimals.Value) { DeltaDecimals.Value = dd; _splitsDirty = true; } }
        private float OpacityNow() { return Opacity; }
        private GUIContent OpacityShownNow() { return _opacityText; }
        private void SetOpacity(float op)
        {
            // Written half a second after the last move (FlushSplitSettings).
            _opacityNow = Mathf.Round(op * 100f) / 100f;
            _opacityPending = true;
            _writeAt = Time.unscaledTime + 0.5f;
        }
        private bool HeadingsNow() { return _headingsCfg.Value; }
        private void SetHeadings(bool v) { if (v != _headingsCfg.Value) _headingsCfg.Value = v; }

        private void DeclareEditRows(SettingsRegistry s)
        {
            s.PageBands(SettingsPages.EditTimer, EditRows.BandGap, EditRows.BandGap);
            // Edit HUD lists the Timer whatever Overlay features says, as before: no feature gate on its rows
            s.Choice(this, SettingGroups.TimerLayout, 10, "edit.timer.look", "", LookChoices, LookNow, SetLook).Rows(MenuRows.SideRow).OfFeature(ForestOverlay.Data.Feature.None);
            s.Stepper(this, SettingGroups.TimerLayout, 20, "edit.timer.rows", "Splits shown", RowsShownNow, CanFewerRows, CanMoreRows, StepRows)
                .Rows(MenuRows.SideRow).Shown(UsesSplitsShown).OfFeature(ForestOverlay.Data.Feature.None);
            s.Choice(this, SettingGroups.TimerLayout, 30, "edit.timer.clock", "Clock", ClockChoices, ClockNow, SetClock)
                .Rows(MenuRows.SideRow).Shown(ClockOnItsOwnShown).OfFeature(ForestOverlay.Data.Feature.None);
            s.Tick(this, SettingGroups.TimerLayout, 40, "edit.timer.clockColour", "Clock coloured ahead / behind", ClockColourNow, SetClockColour)
                .Rows(MenuRows.SideRow).Shown(ClockColouredShown).OfFeature(ForestOverlay.Data.Feature.None);
            // one Decimals row as the mock while Delta decimals is cut (T-0849)
            s.Choice(this, SettingGroups.TimerLayout, 50, "edit.timer.decimals", TimerLayout.DeltaDecimalsOffered ? "Time decimals" : "Decimals", DecimalChoices, TimeDecimalsNow, SetTimeDecimals)
                .Rows(MenuRows.SideRow).SetOnLit().OfFeature(ForestOverlay.Data.Feature.None);
            s.Choice(this, SettingGroups.TimerLayout, 60, "edit.timer.deltaDecimals", "Delta decimals", DecimalChoices, DeltaDecimalsNow, SetDeltaDecimals)
                .Rows(MenuRows.SideRow).SetOnLit().Shown(DeltaDecimalsShown).OfFeature(ForestOverlay.Data.Feature.None);
            s.Fraction(this, SettingGroups.TimerLayout, 70, "edit.timer.backdrop", "Backdrop", OpacityNow, OpacityShownNow, 0f, 100f, SetOpacity)
                .Rows(MenuRows.SideRow).Shown(UsesBackdrop).OfFeature(ForestOverlay.Data.Feature.None);

            for (int c = 0; c < ColCount; c++)
            {
                ColumnRow row = new ColumnRow { M = this, C = c };
                s.Tick(this, SettingGroups.TimerColumns, 10 + c * 10, "edit.timer.col" + c, ColOptions[c], row.Get, row.Set).Rows(MenuRows.SideRow).Shown(row.Shown).OfFeature(ForestOverlay.Data.Feature.None);
            }
            // the mock's order: Delta, Live delta (T-0845)
            s.Part(this, SettingGroups.TimerColumns, 15, "edit.timer.liveDelta", DrawLiveDeltaPart).Shown(LiveDeltaShown).OfFeature(ForestOverlay.Data.Feature.None);
            s.Tick(this, SettingGroups.TimerColumns, 1000, "edit.timer.headings", "Headings", HeadingsNow, SetHeadings).Rows(MenuRows.SideRow).Shown(UsesColumns).OfFeature(ForestOverlay.Data.Feature.None);

            s.Part(this, SettingGroups.TimerUnder, 10, "edit.timer.order", DrawClockOrderPart).Shown(UsesUnderClock).OfFeature(ForestOverlay.Data.Feature.None);
            s.Part(this, SettingGroups.TimerHundred, 10, "edit.timer.hundred", DrawHundredPart).Shown(HundredShown).OfFeature(ForestOverlay.Data.Feature.None);
            s.Part(this, SettingGroups.TimerColours, 10, "edit.timer.colours", DrawColourPart).OfFeature(ForestOverlay.Data.Feature.None);
        }

        private float DrawLiveDeltaPart(float x, float y, float w) { return DrawLiveDeltaTick(y, w); }
        private float DrawClockOrderPart(float x, float y, float w) { return DrawClockOrder(y, w); }
        private float DrawHundredPart(float x, float y, float w) { return DrawHundredPicks(y, w); }
        private float DrawColourPart(float x, float y, float w) { return DrawColourChoices(x, y, w); }

        /// Live delta (T-0745), a column of the current split's cell: a
        /// times-only comparison has no path, so the tick is greyed with what
        /// it needs under it.
        private float DrawLiveDeltaTick(float y, float w)
        {
            bool fits = LiveDelta.Fits(ReferenceKind);
            bool wasEnabled = GUI.enabled;
            if (!fits) GUI.enabled = false;
            float ldY = y;
            bool ld = EditRows.Tick(ref y, w, _liveDeltaCfg.Value, LiveDeltaText);
            GUI.enabled = wasEnabled;
            UiKit.Hint(new Rect(0f, ldY, w, y - ldY), LiveDeltaTip);
            if (!fits) y += UiText.Draw(18f, y, w - 18f, LiveDeltaNeedsText) + 4f;
            if (ld != _liveDeltaCfg.Value)
            {
                _liveDeltaCfg.Value = ld;
                _splitsDirty = true;
                Ctx.Log.LogInfo("Splits panel: live delta " + (ld ? "on" : "off") + ".");
            }
            return y;
        }

        /// The lines under the clock and the values placed in the timer, one
        /// list: a tick shows or hides a line or a value (a hidden value keeps
        /// its place in the timer), the grip drags a row to a new place.
        private float DrawClockOrder(float y, float w)
        {
            RefreshClockOrder();
            _orderLabels.Clear();
            _orderOn.Clear();
            for (int k = 0; k < _orderItems.Count; k++)
            {
                int item = _orderItems[k];
                if (item >= 0)
                {
                    _orderLabels.Add(_lineOptionText[item]);
                    _orderOn.Add(_lines2[item].Value);
                }
                else
                {
                    int li = -item - 1;
                    GUIContent label;
                    if (!_valueLabels.TryGetValue(li, out label))
                    {
                        label = new GUIContent(HudLines.All[li].Name);
                        _valueLabels[li] = label;
                    }
                    if (HudLines.IsItemSlot(li))
                    {
                        // A tracked item reads by its name (T-0752).
                        string said = ItemWords.Say(Host.Hud.Settings.ItemName(li - HudLines.ItemFirst));
                        if (label.text.Length != said.Length + 1 || string.CompareOrdinal(label.text, 1, said, 0, said.Length) != 0) label.text = " " + said;
                    }
                    _orderLabels.Add(label);
                    _orderOn.Add(ValueShown(li));
                }
            }
            int ticked, from, to;
            y = Host.Hud.Widgets.OrderList(y, w, _orderLabels, _orderOn, out ticked, out from, out to);
            if (ticked >= 0 && ticked < _orderItems.Count)
            {
                int item = _orderItems[ticked];
                if (item >= 0)
                {
                    _lines2[item].Value = !_lines2[item].Value;
                    _splitsDirty = true;
                    _playtimeShown = -1;
                }
                else
                {
                    // Hidden, still in the timer's list (T-0743, the lean direction): ticked again, it shows there.
                    int li = -item - 1;
                    bool now = !ValueShown(li);
                    Host.Hud.Settings.SetShows(li, now);
                }
            }
            if (from >= 0 && EditHudLayout.Move(_orderEntries, from, to))
            {
                _clockOrderCfg.Value = EditHudLayout.Format(_orderEntries);
                _orderFrom = null;   // rebuilt from the new text
                Ctx.Log.LogInfo("Splits panel: order under the clock " + _clockOrderCfg.Value + ".");
            }
            return y;
        }

        private bool ValueShown(int li)
        {
            HudSettings s = Host.Hud.Settings;
            return s.Shows(li);
        }

        private Rect _panelDrawn;   // the splits panel as last drawn (virtual pixels)
        private int _panelDrawnFrame = -100;

        /// Pops the timer out (the HUD's Run timer value, switched on and placed
        /// under the panel) or puts it back in the panel (the value back in the
        /// column, where it shows nothing while the panel has the timer).
        private void SetTimerInPanel(bool inPanel)
        {
            _timerInPanel.Value = inPanel;
            _splitsDirty = true;
            int line = HudLines.IndexOfKey("ShowRunTimer");
            HudWidgets widgets = Host.Hud.Widgets;
            HudSettings settings = Host.Hud.Settings;
            if (inPanel)
            {
                widgets.Attach(line);
                Ctx.Log.LogInfo("Splits panel: run timer in the panel.");
                return;
            }
            if (!settings.Shows(line)) settings.SetShows(line, true);
            if (!widgets.IsFree(line))
            {
                UiScale ui = HudUi;
                Rect p = _panelDrawn.width > 0f ? _panelDrawn : new Rect(ui.VW - 320f, 140f, 300f, 200f);
                float y = p.yMax + 6f;
                if (y > ui.VH - 60f) y = Mathf.Max(0f, p.y - 60f);
                widgets.Detach(line, ui.ToRefX(p.x), ui.ToRefY(y), 2f);
            }
            Ctx.Log.LogInfo("Splits panel: run timer on its own (the HUD's Run timer value).");
        }

        // The three colours (ahead, behind, a best segment) on the kit (T-0773; mock
        // T-0712-edithud.html COLOURS): a row each, the name at the left, the colour as one
        // square at the right; a click opens the presets in place under it (the list form,
        // T-0774), the current one framed in yellow, a click on one sets it and closes them.
        // Any other colour is typed in the config (#RRGGBB).
        private int _colourOpen = -1;

        private float DrawColourChoices(float x, float y, float w)
        {
            if (_colourEntries == null) _colourEntries = new[] { _aheadCfg, _behindCfg, _goldCfg };
            ConfigEntry<string>[] entries = _colourEntries;
            uint[] defaults = ColourDefaults;
            RowLook k = MenuRows.SideRow;
            const float SwW = 16f, SwH = 10f, Sz = 14f, Step = 20f;
            for (int r = 0; r < entries.Length; r++)
            {
                uint current = HudTrend.ParseOr(entries[r].Value, defaults[r]);
                bool open = _colourOpen == r;
                Rect row = new Rect(x, y, w, k.H);
                MenuRows.RowLine(x, y, w);
                bool hot = MenuRows.Hot(row);
                MenuRows.Text(new Rect(x, y, w - SwW - 20f, k.H), ColourNames[r], k.Label, TextAnchor.MiddleLeft, open ? MenuRows.Yellow : hot ? MenuRows.Hover : MenuRows.White, false);
                MenuRows.Fill(new Rect(x + w - MenuRows.Inset - SwW, y + (k.H - SwH) * 0.5f, SwW, SwH), Rgb(current));
                if (MenuRows.Click(row)) _colourOpen = open ? -1 : r;
                y += k.H;
                if (!open) continue;

                // the presets, in place under the row: the colour's own default first
                float sx = x;
                for (int p = 0; p < ColourPresets.Length; p++)
                {
                    if (sx + Sz > x + w) { sx = x; y += Step; }
                    uint pc = p == 0 ? defaults[r] : ColourPresets[p];
                    Rect sw = new Rect(sx + 3f, y + 3f, Sz, Sz);
                    bool on = pc == current, sh = MenuRows.Hot(sw);
                    if (on || sh) MenuRows.Frame(new Rect(sw.x - 3f, sw.y - 3f, sw.width + 6f, sw.height + 6f), on ? MenuRows.Yellow : MenuRows.Hover);
                    MenuRows.Fill(sw, Rgb(pc));
                    if (MenuRows.Click(sw))
                    {
                        _colourOpen = -1;
                        if (!on)
                        {
                            entries[r].Value = HudTrend.Format(pc);
                            _splitsDirty = true;
                            Ctx.Log.LogInfo("Splits panel: " + ColourNames[r].text.ToLowerInvariant() + " colour " + entries[r].Value + ".");
                        }
                    }
                    sx += Step + 4f;
                }
                y += Step + 6f;
            }
            return y + 4f;
        }

        private static Color Rgb(uint c) { return new Color(UiPalette.R(c), UiPalette.G(c), UiPalette.B(c), 1f); }

        private ConfigEntry<string>[] _colourEntries;
        private static readonly uint[] ColourDefaults = { SplitColours.DefaultAhead, SplitColours.DefaultBehind, SplitColours.DefaultGold };

        // The swatches after each colour's own default (the first).
        private static readonly uint[] ColourPresets =
        {
            0, 0x33DD55FF, 0xFF4444FF, 0x3399FFFF, 0xFFDD33FF, 0xFF9933FF, 0x33DDDDFF, 0xDD55DDFF, 0xFFFFFFFF
        };

        // --- the runner name (Settings) ------------------------

        /// The name your attempts and uploads carry (T-0257: it lived in the
        /// splits options; the site is where it shows). Filled from Tick.
        private GUIStyle _nameLabel, _nameField;
        private object _nameStylesFor;

        public float DrawRunnerName(float y, float w)
        {
            // the tab's font (UiKit.Style), 14 like the Runs tab's other controls
            if (!ReferenceEquals(_nameStylesFor, UiKit.Palette) || _nameLabel == null)
            {
                _nameStylesFor = UiKit.Palette;
                _nameLabel = UiKit.Style(GUI.skin.label);
                _nameLabel.fontSize = 14;
                _nameField = UiKit.Style(GUI.skin.textField);
                _nameField.fontSize = 14;
            }
            WinPx.Label(new Rect(0, y, 110, 24), "Runner name", _nameLabel);
            if (_runnerEdit == null) _runnerFill = true;
            else
            {
                string typed = WinPx.TextField(new Rect(114, y - 2, Mathf.Min(260f, Mathf.Max(80f, w - 124f)), 26), _runnerEdit, _nameField);
                if (typed != _runnerEdit)
                {
                    _runnerEdit = typed;
                    // The Steam name (or nothing) is stored as "", so the
                    // name follows a Steam rename; anything else is kept.
                    string t = typed.Trim();
                    _pendingName = t.Length == 0 || t == _steamName ? "" : t;
                    _writeAt = Time.unscaledTime + 0.5f;
                }
            }
            y += 26f;
            if (_steamName == null && _runnerEdit != null && _runnerEdit.Trim().Length == 0) y += UiText.Draw(0, y, w, _noSteamHint);
            return y + 4f;
        }
    }
}
