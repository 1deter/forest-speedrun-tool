using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The option rows of Edit HUD's Values pages, declared once in the
    // settings registry (T-0957; decisions.md *Settings registry*): THE
    // COLUMN's two choices and the picked value's page. The page's scope is
    // the picked value (_valueLine): each row's getter and setter read it,
    // and the page is drawn in Edit HUD's column (SettingsRegistry.DrawPageAt).
    // The Values list's own link rows (a name, a tick, where it sits) are
    // navigation, not options: they stay in Pages.cs. Edit HUD's pages put
    // the same ground over every band (PageBands).
    // ------------------------------------------------------------------
    public sealed partial class HudWidgets
    {
        private SettingsRegistry _registry;
        private ModuleHost _editHost;

        /// The registry Edit HUD's option pages draw from.
        public SettingsRegistry Registry { get { return _registry; } }

        private static readonly GUIContent[] CornerChoices = { new GUIContent("TOP LEFT"), new GUIContent("TOP RIGHT") };
        private static readonly GUIContent[] SizeChoices = { new GUIContent("S"), new GUIContent("M"), new GUIContent("L") };
        private static readonly GUIContent[] PlaceChoices = { new GUIContent("COLUMN"), new GUIContent("FREE"), new GUIContent("IN THE TIMER") };

        /// Declares the pages' rows (the host calls it once, with the context's registry).
        public void Declare(SettingsRegistry r)
        {
            if (r == null || _registry != null) return;
            _registry = r;
            r.PageBands(SettingsPages.EditColumn, EditRows.BandGap, EditRows.BandGap);
            r.Choice(null, SettingGroups.TheColumn, 10, "edit.column.corner", "Corner", CornerChoices, CornerNow, SetCorner).Rows(MenuRows.SideRow);
            r.Choice(null, SettingGroups.TheColumn, 20, "edit.column.size", "Text size", SizeChoices, SizeNow, SetTextSize).Rows(MenuRows.SideRow).SetOnLit();

            // a value's page: one group, no band; the scope is the picked value
            r.Choice(null, SettingGroups.ValueRows, 10, "edit.value.place", "Place", PlaceChoices, PlaceNow, SetPlaceTo).Rows(MenuRows.SideRow).Shown(PlaceShown);
            r.Stepper(null, SettingGroups.ValueRows, 20, "edit.value.scale", "Size", ScaleShownNow, CanScaleDown, CanScaleUp, StepScale).Rows(MenuRows.SideRow).Shown(ScaleShown);
            r.Part(null, SettingGroups.ValueRows, 30, "edit.value.text", DrawValueText);
            r.Tick(null, SettingGroups.ValueRows, 40, "edit.value.hide", "Hide at 0", HideNow, SetHide).Rows(MenuRows.SideRow).Shown(IsItemPage);
            r.Part(null, SettingGroups.ValueRows, 50, "edit.value.remove", DrawItemRemove).Shown(IsItemPage);
            r.Tick(null, SettingGroups.ValueRows, 60, "edit.value.trend", "Trend colour", TrendNow, SetTrendTo).Rows(MenuRows.SideRow).Shown(TrendShown);
            r.Part(null, SettingGroups.ValueRows, 70, "edit.value.idle", DrawIdleNote).Shown(IdleShown);
        }

        // --- THE COLUMN ---

        private int CornerNow()
        {
            int corner = _settings.CornerNow;
            return corner == 2 ? 1 : corner == 1 ? 0 : -1;
        }

        private void SetCorner(int pick)
        {
            int corner = _settings.CornerNow;
            if (pick == 0 && corner != 1) _settings.CornerRequest = 1;
            if (pick == 1 && corner != 2) _settings.CornerRequest = 2;
        }

        private int SizeNow() { return HudLines.SizeChoice(_settings.TextSize); }

        // S / M / L, as the mock (T-0846); a click on the lit word sets it too when the saved size is another
        private void SetTextSize(int pick)
        {
            if (HudLines.ChoiceSizes[pick] == _settings.TextSize) return;
            _settings.TextSize = HudLines.ChoiceSizes[pick];
            if (_log != null) _log.LogInfo("Edit HUD: text size " + (_settings.TextSize <= 0 ? "auto" : _settings.TextSize + " px") + ".");
        }

        // --- the picked value's page ---

        private bool ValueOpen { get { return _valueLine >= 0 && _valueLine < HudLines.All.Length; } }
        private bool IsItemPage() { return ValueOpen && HudLines.IsItemSlot(_valueLine); }
        private bool PlaceShown() { return ValueOpen && HudLines.All[_valueLine].ConfigKey != null; }

        private int PlaceNow() { return IsFree(_valueLine) ? 1 : IsDocked(_valueLine) ? 2 : 0; }
        private void SetPlaceTo(int want) { if (want != PlaceNow()) SetPlace(_valueLine, want); }

        private bool ScaleShown()
        {
            if (!PlaceShown()) return false;
            HudWidgetLayout wl = WidgetOf(_valueLine);
            return wl != null && wl.Free;
        }
        private GUIContent ScaleShownNow() { return ScaleText(WidgetOf(_valueLine).Scale); }
        private bool CanScaleDown() { return WidgetOf(_valueLine).Scale > HudLayout.MinScale; }
        private bool CanScaleUp() { return WidgetOf(_valueLine).Scale < HudLayout.MaxScale; }
        private void StepScale(int s) { HudWidgetLayout wl = WidgetOf(_valueLine); SetScale(wl, wl.Scale + 0.25f * s); }

        private static readonly GUIContent TextBeforeText = new GUIContent("Text before");
        private static readonly GUIContent TextAfterText = new GUIContent("Text after");

        // The text around it, typed on the value (no box: click it, the yellow caret follows;
        // ESC puts it back, Enter keeps it; an empty one is a grey dash). Shown live, written
        // once per edit (CloseText), never per keystroke.
        private float DrawValueText(float x, float y, float w)
        {
            int i = _valueLine;
            bool item = HudLines.IsItemSlot(i);
            if (_textLine != i) OpenText(i);
            TextKeys();
            // On the item page the two values rest as dim capitals, as the mock's ROPE (T-0912); typed, they show as typed.
            // Other value pages keep them as typed and white: a unit such as Speed's "m/s" is drawn as the HUD draws it.
            if (_beforeShown.text != _beforeEdit) { _beforeShown.text = _beforeEdit; _beforeCaps.text = _beforeEdit.ToUpperInvariant(); }
            if (_afterShown.text != _afterEdit) { _afterShown.text = _afterEdit; _afterCaps.text = _afterEdit.ToUpperInvariant(); }
            bool tb = _textEdit.Is(TextBefore), ta = _textEdit.Is(TextAfter);
            if (MenuRows.ValueRow(x, ref y, w, MenuRows.SideRow, TextBeforeText, tb || !item ? _beforeShown : _beforeCaps, tb, false, false, item)) BeginText(TextBefore, _beforeEdit);
            if (MenuRows.ValueRow(x, ref y, w, MenuRows.SideRow, TextAfterText, ta || !item ? _afterShown : _afterCaps, ta, false, false, item)) BeginText(TextAfter, _afterEdit);
            return y;
        }

        private bool HideNow() { return _settings.ItemHidesAtZero(_valueLine - HudLines.ItemFirst); }
        private void SetHide(bool want)
        {
            int slot = _valueLine - HudLines.ItemFirst;
            if (want == _settings.ItemHidesAtZero(slot)) return;
            _settings.SetItemHidesAtZero(slot, want);
            if (_log != null) _log.LogInfo("Edit HUD: item value " + _settings.ItemName(slot) + " hide at 0 " + (want ? "on" : "off") + ".");
        }

        private bool TrendShown() { return ValueOpen && !HudLines.IsItemSlot(_valueLine) && PracticePack.Loaded && HudLines.All[_valueLine].Trend; }
        private bool TrendNow() { return _trendOn[_valueLine]; }
        private void SetTrendTo(bool on) { if (on != _trendOn[_valueLine]) SetTrend(_valueLine, on); }

        // Ticked but blank right now: why (T-0322).
        private bool IdleShown() { return ValueOpen && !HudLines.IsItemSlot(_valueLine) && _editHost != null && _settings.Shows(_valueLine); }
        private float DrawIdleNote(float x, float y, float w)
        {
            HudLine l = HudLines.All[_valueLine];
            GUIContent idle = _editHost.HudLineIdle(l.Module, l.Label);
            if (idle != null) y += UiText.Draw(x, y + 4f, w, idle, UiKit.HintStyle) + 6f;
            return y;
        }
    }
}
