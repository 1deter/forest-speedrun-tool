using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Edit HUD's list (T-0743; mock docs/mocks/T-0712-edithud.html rev 1b;
    // decisions.md *Edit HUD is a list beside the live element*). The F2
    // window becomes a narrow list at the side of the screen, the game not
    // darkened: Timer, Finish screen, Values, Inputs, each with its on /
    // off tick; the profile row; Done. A row opens that element's options
    // as one flat page while the element is live where it sits, in a
    // dashed accent frame sized from any edge or corner (the others have
    // no frame; mock rev 3b) - with sample numbers, marked SAMPLE, when it
    // has nothing to show.
    //
    // - Values: a ticked value lands in the column (T-0018) and has its
    //   own page: its place (the column, free, or a row in the timer,
    //   T-0338), the text before / after it, its size when free, its trend
    //   colour with the practice file (T-0023).
    // - The profile row opens in place into the other profiles (T-0774);
    //   NEW / DUPLICATE / RENAME / RESET / DELETE sit apart under it as bare
    //   capitals (SURE? on DELETE and RESET; HudWidgets.Profiles).
    // - The list moves to the other side when the picked element is under
    //   it (MainWindowModule reads PickedRect; EditHudLayout.ListOnRight).
    // ------------------------------------------------------------------
    public sealed partial class HudWidgets
    {
        private enum Page { List, Element, Values, Value }

        private Page _page = Page.List;
        private IHudElement _picked;
        private int _valueLine = -1;
        private readonly List<IHudElement> _elements = new List<IHudElement>();

        /// A module's element joins the list (in Initialise).
        public void AddElement(IHudElement element)
        {
            if (element == null || _elements.Contains(element)) return;
            int at = _elements.Count;
            while (at > 0 && _elements[at - 1].ElementOrder > element.ElementOrder) at--;
            _elements.Insert(at, element);
        }

        /// The left edge, in HUD units, of the left-most element drawn now
        /// in the right half of the screen and reaching into its top 60 %
        /// (the timer at the top right), or -1: what a panel drawn from the
        /// left must stay clear of (T-0752 F5). An element at the bottom
        /// right (the input overlay) does not narrow it.
        public float RightElementLeft(float hudWidth, float hudHeight)
        {
            float left = -1f;
            for (int i = 0; i < _elements.Count; i++)
            {
                IHudElement e = _elements[i];
                if (!e.ElementOn) continue;
                Rect r = e.ElementRect;
                if (r.y > hudHeight * 0.6f) continue;
                left = PanelRoom.Fold(left, hudWidth, r.x, r.width, r.height);
            }
            return left;
        }

        /// Whether `element`'s page is open (the module marks it on screen
        /// and draws it with sample numbers when it has nothing to show).
        public bool IsPicked(IHudElement element)
        {
            return Editing && element != null && _page == Page.Element && ReferenceEquals(_picked, element);
        }

        /// Whether the values' pages are open (the column and the placed values are marked).
        public bool ValuesPicked { get { return Editing && (_page == Page.Values || _page == Page.Value); } }

        /// The picked element's rect in the HUD's virtual pixels (width 0: none).
        public Rect PickedRect
        {
            get
            {
                if (!Editing) return new Rect();
                if (_page == Page.Element && _picked != null) return _picked.ElementRect;
                if (_page == Page.Values) return ColumnRect;
                if (_page == Page.Value && _valueLine >= 0)
                {
                    for (int i = 0; i < _layout.Widgets.Count && i < _rects.Length; i++)
                        if (_widgetLine[i] == _valueLine && _layout.Widgets[i].Free) return _rects[i];
                    return IsDocked(_valueLine) ? new Rect() : ColumnRect;
                }
                return new Rect();
            }
        }

        /// The list's height as last laid out (the window fits it).
        public float EditorContentHeight { get; private set; }

        private void ResetPages()
        {
            _page = Page.List;
            _picked = null;
            _valueLine = -1;
            _orderDrag = -1;
            CloseAdd();
        }

        private void GoTo(Page page)
        {
            if (_page == Page.Value && page != Page.Value) CloseText();
            if (_page == Page.Values && page != Page.Values) CloseAdd();
            _page = page;
            _frame.S.First = 0;
            GUI.FocusControl("");
        }

        // --- words ---------------------------------------------------------------

        private static readonly GUIContent EditHudTitle = new GUIContent("Edit HUD");
        private static readonly GUIContent ValuesRowText = new GUIContent("Values");
        private readonly GUIContent _valuesCount = new GUIContent("");
        private int _valuesCountFor = -1;
        private static readonly GUIContent ProfileRowText = new GUIContent("Profile");
        private static readonly GUIContent TheColumnHead = new GUIContent("THE COLUMN");
        private static readonly GUIContent CornerText = new GUIContent("Corner");
        private static readonly GUIContent[] CornerChoices = { new GUIContent("TOP LEFT"), new GUIContent("TOP RIGHT") };
        private static readonly GUIContent TextSizeText = new GUIContent("Text size");
        private readonly GUIContent _textSizeShown = new GUIContent("");
        private int _textSizeFor = -2;
        private static readonly GUIContent DefaultSizeText = new GUIContent("Auto");
        private static readonly GUIContent PlaceText = new GUIContent("Place");
        private static readonly GUIContent[] PlaceChoices = { new GUIContent("COLUMN"), new GUIContent("FREE"), new GUIContent("IN THE TIMER") };
        private static readonly GUIContent FreeWord = new GUIContent("FREE"), TimerWord = new GUIContent("TIMER"), NoWord = new GUIContent("");
        private static readonly GUIContent TextBeforeText = new GUIContent("Text before");
        private static readonly GUIContent TextAfterText = new GUIContent("Text after");
        private static readonly GUIContent SizeText = new GUIContent("Size");
        private static readonly GUIContent TrendRowText = new GUIContent(" Trend colour");
        private static readonly GUIContent ProfilesHead = new GUIContent("PROFILES");
        private GUIContent[] _toggleNames;
        private GUIContent[] _descriptions;
        private readonly GUIContent[] _scaleTexts = new GUIContent[(int)(HudLayout.MaxScale * 4f) + 1];
        // A page taller than the window scrolls by whole rows, its headings sticking (Core/BlockFrame, T-0775).
        private readonly BlockFrame _frame = new BlockFrame();
        private const int EditBarId = 0x5e80;

        // Edit HUD's mouse and keys (T-0586): a short key list under Done.
        private static readonly KeyList EditKeys = new KeyList(
            "Drag", "move", "Drag edge", "size", "Drag grip", "move the column", "Right-click", "back to the column", "Alt", "no snapping");

        // --- the list ---------------------------------------------------------------

        /// The list in the window's body; true when Done was pressed.
        public bool DrawEditor(Rect area, HudSettings settings, ModuleHost host)
        {
            if (_toggleNames == null)
            {
                _toggleNames = new GUIContent[HudLines.All.Length];
                for (int i = 0; i < _toggleNames.Length; i++) _toggleNames[i] = new GUIContent(" " + HudLines.All[i].Name);
            }
            // The tips name the runner's keys (T-0262).
            _descriptions = HudLineTips.Get(host != null ? host.Hotkeys : null);
            if (_page == Page.Element && _picked == null) _page = Page.List;

            float cw = _frame.Begin(EditBarId, new Rect(0f, 0f, area.width, area.height), UiKit.PanelBg);
            bool done = false;
            float y = 0f;
            try
            {
                switch (_page)
                {
                    case Page.Element: y = DrawElement(y, cw); break;
                    case Page.Values: y = DrawValues(y, cw, settings, host); break;
                    case Page.Value: y = DrawValue(y, cw, settings, host); break;
                    default: y = DrawList(y, cw, settings, out done); break;
                }
            }
            finally
            {
                _frame.End(y + 4f);
            }
            EditorContentHeight = y + 4f;
            return done;
        }

        private float DrawList(float y, float w, HudSettings settings, out bool done)
        {
            done = false;
            EditRows.Title(ref y, w, EditHudTitle, false);
            bool valuesDrawn = false;
            for (int i = 0; i <= _elements.Count; i++)
            {
                IHudElement el = i < _elements.Count ? _elements[i] : null;
                if (!valuesDrawn && (el == null || el.ElementOrder > 2))
                {
                    valuesDrawn = true;
                    y = DrawValuesRow(y, w, settings);
                }
                if (el == null) break;
                bool on = el.ElementOn, ticked;
                if (EditRows.Link(ref y, w, on ? 1 : 0, el.ElementName, el.ElementSummary, false, out ticked)) { _picked = el; GoTo(Page.Element); }
                if (ticked != on)
                {
                    el.SetElementOn(ticked);
                    if (_log != null) _log.LogInfo("Edit HUD: " + el.ElementName.text + " " + (ticked ? "on" : "off") + ".");
                }
            }

            // The profile, then Done (profiles are the practice file's: T-0482, rule 12).
            y += 8f;
            if (PracticePack.Loaded)
            {
                if (!_scannedForEdit) { _scannedForEdit = true; ScanNames(); }
                y = DrawProfileRow(y, w);
            }
            else if (Time.unscaledTime <= _resetDoneUntil) y += UiText.Draw(0f, y, w, _resetDoneNote, UiKit.HintStyle) + 2f;
            y += 6f;
            if (UiKit.PrimaryButton(new Rect(w - 100f, y, 100f, 28f), DoneText)) done = true;
            y += 36f;
            y += EditKeys.Draw(0f, y, w);
            return y;
        }

        private ConfigEntry<string> _valuesOffCfg;
        private readonly List<string> _keptKeys = new List<string>();

        // A value the Values tick switches: offered, not locked, not another module's.
        private static bool Toggled(HudSettings settings, int i)
        {
            if (HudLines.IsItemSlot(i)) return settings.ItemName(i - HudLines.ItemFirst).Length > 0;
            return !HudLines.All[i].Locked && HudLines.Offered(i) && HudLines.All[i].ConfigKey != null;
        }

        private float DrawValuesRow(float y, float w, HudSettings settings)
        {
            // A tick for the values: on while any is ticked; off hides them
            // all, on brings the title line back (the lean default).
            int n = 0;
            for (int i = 0; i < HudLines.All.Length; i++)
                if (Toggled(settings, i) && settings.Shows(i)) n++;
            if (n != _valuesCountFor)
            {
                _valuesCountFor = n;
                _valuesCount.text = n > 0 ? n.ToString() : "";
            }
            // A value on again by hand: the turned-off set is history.
            if (n > 0 && !string.IsNullOrEmpty(_valuesOffCfg.Value)) _valuesOffCfg.Value = "";
            bool ticked;
            if (EditRows.Link(ref y, w, n > 0 ? 1 : 0, ValuesRowText, _valuesCount, false, out ticked)) GoTo(Page.Values);
            if (ticked != n > 0)
            {
                // Off keeps the set the runner had (in the profile, so it
                // survives a restart); on brings it back, or the title line
                // when there is none.
                string kept = _valuesOffCfg.Value ?? "";
                bool any = false;
                if (!ticked)
                {
                    _keptKeys.Clear();
                    for (int i = 0; i < HudLines.All.Length; i++)
                        if (Toggled(settings, i) && settings.Shows(i)) _keptKeys.Add(HudLines.All[i].ConfigKey);
                    kept = EditHudLayout.FormatKept(_keptKeys);
                }
                else
                {
                    for (int i = 0; i < HudLines.All.Length; i++)
                        if (Toggled(settings, i) && EditHudLayout.KeptHas(kept, HudLines.All[i].ConfigKey)) any = true;
                }
                for (int i = 0; i < HudLines.All.Length; i++)
                {
                    if (!Toggled(settings, i)) continue;
                    bool on = ticked && (any ? EditHudLayout.KeptHas(kept, HudLines.All[i].ConfigKey) : HudLines.All[i].ConfigKey == "ShowTitle");
                    if (settings.Shows(i) != on) settings.SetShows(i, on);
                }
                _valuesOffCfg.Value = ticked ? "" : kept;
                if (_log != null) _log.LogInfo("Edit HUD: values " + (ticked ? (any ? "on again (the ones shown before)" : "on (the title line)") : "off") + ".");
            }
            return y;
        }

        // --- an element's page --------------------------------------------------------

        private float DrawElement(float y, float w)
        {
            if (EditRows.Title(ref y, w, _picked.ElementName, true)) { GoTo(Page.List); _picked = null; return y; }
            // Its tick again here: an element that is off shows nothing to tune.
            bool on = _picked.ElementOn;
            if (EditRows.Tick(ref y, w, on, ShowText) != on)
            {
                _picked.SetElementOn(!on);
                if (_log != null) _log.LogInfo("Edit HUD: " + _picked.ElementName.text + " " + (!on ? "on" : "off") + ".");
            }
            if (!_picked.ElementOn) return y;
            try { return _picked.DrawElementPage(y, w); }
            catch (Exception ex)
            {
                if (_log != null) _log.LogWarning("Edit HUD: the " + _picked.ElementName.text + " page failed (" + ex.Message + ") - back to the list.");
                GoTo(Page.List);
                _picked = null;
                return y;
            }
        }

        // --- the values ---------------------------------------------------------------

        private float DrawValues(float y, float w, HudSettings settings, ModuleHost host)
        {
            if (EditRows.Title(ref y, w, ValuesRowText, true)) { GoTo(Page.List); return y; }
            for (int i = 0; i < HudLines.All.Length; i++)
            {
                HudLine l = HudLines.All[i];
                if (l.Locked || !HudLines.Offered(i)) continue;   // Dev-only lines in a Release build (T-0557)
                string heading = HudLines.HeadingAt(i);
                if (heading != null) EditRows.Heading(ref y, w, HeadingContent(heading));
                bool shown = settings.Shows(i);
                bool ticked;
                float rowY = y;
                GUIContent where = IsFree(i) ? FreeWord : IsDocked(i) ? TimerWord : NoWord;
                bool open = EditRows.Link(ref y, w, shown ? 1 : 0, _toggleNames[i], where, false, out ticked);
                UiKit.Hint(new Rect(0f, rowY, w, EditRows.LinkH - 4f), _descriptions[i]);
                if (ticked != shown) settings.SetShows(i, ticked);
                if (open)
                {
                    _valueLine = i;
                    OpenText(i);
                    GoTo(Page.Value);
                }
            }
            y = DrawItemRows(y, w, settings, host);
            EditRows.Heading(ref y, w, TheColumnHead);
            int corner = settings.CornerNow;
            int pick = EditRows.Choice(ref y, w, CornerText, CornerChoices, corner == 2 ? 1 : corner == 1 ? 0 : -1);
            if (pick == 0 && corner != 1) settings.CornerRequest = 1;
            if (pick == 1 && corner != 2) settings.CornerRequest = 2;
            int size = settings.TextSize;
            if (size != _textSizeFor)
            {
                _textSizeFor = size;
                _textSizeShown.text = size <= 0 ? DefaultSizeText.text : size.ToString();
            }
            int step = EditRows.Stepper(ref y, w, TextSizeText, _textSizeShown, size > 0, size < HudLines.TextSizes[HudLines.TextSizes.Length - 1]);
            if (step != 0)
            {
                settings.TextSize = HudLines.StepTextSize(size, step);
                if (_log != null) _log.LogInfo("Edit HUD: text size " + (settings.TextSize <= 0 ? "auto" : settings.TextSize + " px") + ".");
            }
            return y;
        }

        private readonly Dictionary<string, GUIContent> _headings = new Dictionary<string, GUIContent>();

        private GUIContent HeadingContent(string heading)
        {
            GUIContent c;
            if (!_headings.TryGetValue(heading, out c))
            {
                c = new GUIContent(heading.ToUpperInvariant());
                _headings[heading] = c;
            }
            return c;
        }

        private float DrawValue(float y, float w, HudSettings settings, ModuleHost host)
        {
            int i = _valueLine;
            if (i < 0 || i >= HudLines.All.Length) { GoTo(Page.Values); return y; }
            HudLine l = HudLines.All[i];
            bool item = HudLines.IsItemSlot(i);
            if (item && settings.ItemName(i - HudLines.ItemFirst).Length == 0) { GoTo(Page.Values); return y; }   // removed
            if (EditRows.Title(ref y, w, item ? ItemContent(settings, i - HudLines.ItemFirst) : NameOf(i), true)) { GoTo(Page.Values); return y; }

            bool shown = settings.Shows(i);
            bool now = EditRows.Tick(ref y, w, shown, ShowText);
            if (now != shown) settings.SetShows(i, now);

            if (l.ConfigKey != null)
            {
                int place = IsFree(i) ? 1 : IsDocked(i) ? 2 : 0;
                int want = EditRows.Choice(ref y, w, PlaceText, PlaceChoices, place);
                if (want != place) SetPlace(i, want);
                HudWidgetLayout wl = WidgetOf(i);
                if (wl != null && wl.Free)
                {
                    int s = EditRows.Stepper(ref y, w, SizeText, ScaleText(wl.Scale), wl.Scale > HudLayout.MinScale, wl.Scale < HudLayout.MaxScale);
                    if (s != 0) SetScale(wl, wl.Scale + 0.25f * s);
                }
            }

            // The text around it: written once per edit (CloseText), never per keystroke.
            if (_textLine != i) OpenText(i);
            // The label column is what the longer label needs; the fields end
            // inside the page's right edge (run 41 F4: they ran to it, the border cut).
            float lw = Mathf.Min(Mathf.Max(WinPx.CalcSize(EditRows.Label, TextBeforeText).x, WinPx.CalcSize(EditRows.Label, TextAfterText).x) + 12f, w * 0.5f);
            float fw = Mathf.Max(20f, w - lw - 6f);
            WinPx.Label(new Rect(0f, y, lw, EditRows.RowH - 4f), TextBeforeText, EditRows.Label);
            string b = WinPx.TextField(new Rect(lw, y, fw, EditRows.RowH - 4f), _beforeEdit, HudLayout.MaxText);
            y += EditRows.RowH;
            WinPx.Label(new Rect(0f, y, lw, EditRows.RowH - 4f), TextAfterText, EditRows.Label);
            GUI.SetNextControlName(AfterControl);
            string a = WinPx.TextField(new Rect(lw, y, fw, EditRows.RowH - 4f), _afterEdit, HudLayout.MaxText);
            // An item's empty text after shows a dash (T-0752).
            if (item && a.Length == 0 && GUI.GetNameOfFocusedControl() != AfterControl)
                WinPx.Label(new Rect(lw + 4f, y, 24f, EditRows.RowH - 4f), DashText, EditRows.Label);
            y += EditRows.RowH;
            if (!string.Equals(b, _beforeEdit) || !string.Equals(a, _afterEdit))
            {
                _beforeEdit = b;
                _afterEdit = a;
                ApplyText();
            }

            if (item) return DrawItemExtras(y, w, settings, i);

            if (PracticePack.Loaded && l.Trend)
            {
                bool on = _trendOn[i];
                if (EditRows.Tick(ref y, w, on, TrendRowText) != on) SetTrend(i, !on);
            }

            // Ticked but blank right now: why (T-0322).
            if (host != null && shown)
            {
                GUIContent idle = host.HudLineIdle(l.Module, l.Label);
                if (idle != null) y += UiText.Draw(0f, y + 4f, w, idle, UiKit.HintStyle) + 6f;
            }
            return y;
        }

        private const string AfterControl = "foTextAfter";
        private static readonly GUIContent ShowText = new GUIContent(" Show");
        private readonly Dictionary<int, GUIContent> _lineNames = new Dictionary<int, GUIContent>();

        private GUIContent NameOf(int line)
        {
            GUIContent c;
            if (!_lineNames.TryGetValue(line, out c))
            {
                c = new GUIContent(HudLines.All[line].Name);
                _lineNames[line] = c;
            }
            return c;
        }

        /// The value's place: 0 the column, 1 free (beside the column), 2 a row in the timer.
        private void SetPlace(int line, int place)
        {
            if (place == 0) { Attach(line); return; }
            if (place == 2)
            {
                if (IsFree(line)) Attach(line);
                Dock(line);
                return;
            }
            if (IsDocked(line)) Attach(line);
            UiScale ui = _settings.Ui;
            Rect c = ColumnRect;
            float x = c.width > 0f ? c.xMax + 24f : 200f;
            float y = c.width > 0f ? c.y : 60f;
            if (x > ui.VW - 120f) x = Mathf.Max(0f, c.x - 160f);
            Detach(line, Mathf.Round(ui.ToRefX(x)), Mathf.Round(ui.ToRefY(y)));
        }

        private void SetScale(HudWidgetLayout wl, float scale)
        {
            float s = HudLayout.ClampScale(scale);
            if (s == wl.Scale) return;
            wl.Scale = s;
            Save();
        }

        private GUIContent ScaleText(float scale)
        {
            int k = Mathf.Clamp(Mathf.RoundToInt(scale * 4f), 0, _scaleTexts.Length - 1);
            if (_scaleTexts[k] == null) _scaleTexts[k] = new GUIContent((k / 4f).ToString("0.##") + "x");
            return _scaleTexts[k];
        }

        // --- the profile ----------------------------------------------------------------

        // The profile row (T-0774; mock T-0712-edithud.html profile): the row opens in place
        // into the other profiles, picking one switches; what is done to a profile sits apart
        // under it as bare capitals (DELETE grey while one profile is left; DELETE and RESET
        // ask SURE? first). RENAME types the new name in that row's place.
        private float DrawProfileRow(float y, float w)
        {
            const float h = EditRows.LinkH - 4f;
            Color was = GUI.color;
            Color lt = _profileDd.LabelTint(was);
            GUI.color = new Color(lt.r, lt.g, lt.b, was.a);
            WinPx.Label(new Rect(6f, y, w * 0.4f, h), ProfileRowText, EditRows.Label);
            GUI.color = was;
            int active = _names.IndexOf(_activeCfg.Value);
            _profileDd.Configure(false);
            _profileDd.SetItems(_profileItems);
            _profileDd.MaxWidth = w * 0.55f;
            if (_renaming) _profileDd.Close();
            int p = _profileDd.Draw(new Rect(6f, y, w - 6f, h), active, _activeCfg.Value);
            if (p >= 0 && p < _names.Count && p != active) SwitchTo(_names[p]);
            y += _profileDd.Height + 4f;

            if (_renaming)
            {
                Event e = Event.current;
                if (e != null && e.type == EventType.KeyDown && GUI.GetNameOfFocusedControl() == RenameControl)
                {
                    if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { ConfirmRename(); e.Use(); }
                    else if (e.keyCode == KeyCode.Escape) { _renaming = false; e.Use(); }
                }
            }
            if (_renaming)
            {
                const float bw = 64f;
                GUI.SetNextControlName(RenameControl);
                _renameText = WinPx.TextField(new Rect(6f, y, w - 6f, 24f), _renameText, HudProfileNames.MaxLength);
                if (_focusRename) { _focusRename = false; GUI.FocusControl(RenameControl); }
                y += 28f;
                if (UiKit.PrimaryButton(new Rect(w - bw * 2f - 4f, y, bw, 24f), OkText)) ConfirmRename();
                if (WinPx.Button(new Rect(w - bw, y, bw, 24f), CancelText)) _renaming = false;
                y += 30f;
                if (_renameProblem != null) y += UiText.Draw(0f, y, w, _renameProblemText, UiKit.HintStyle) + 4f;
                return y;
            }

            // the actions, bare capitals in a row (wrapping on a narrow list)
            bool delArmed = Time.unscaledTime <= _deleteArmedUntil;
            bool resetArmed = Time.unscaledTime <= _resetArmedUntil;
            float x = 6f;
            if (Act(ref x, ref y, w, NewText, NewTip, true)) NewProfile();
            if (Act(ref x, ref y, w, DuplicateText, DuplicateTip, true)) DuplicateProfile();
            if (Act(ref x, ref y, w, RenameText, null, true)) OpenRename();
            if (Act(ref x, ref y, w, resetArmed ? ResetSureText : ResetWord, ResetTip, true)) ResetProfile();
            if (Act(ref x, ref y, w, delArmed ? DeleteSureText : DeleteText, DeleteTip, _names.Count > 1)) DeleteProfile();
            y += ActH + 4f;
            if (resetArmed) y += UiText.Draw(0f, y, w, ResetArmedNote, UiKit.HintStyle) + 2f;
            else if (Time.unscaledTime <= _resetDoneUntil) y += UiText.Draw(0f, y, w, _resetDoneNote, UiKit.HintStyle) + 2f;
            if (_profileStatus.Length > 0) y += UiText.Draw(0f, y, w, _profileStatusText, UiKit.HintStyle) + 4f;
            return y;
        }

        private const float ActH = 22f, ActGap = 18f;
        private const int ActSize = 11;
        private static readonly GUIContent ResetWord = new GUIContent("RESET");

        // One bare capital: white, the hover colour under the mouse, grey when it cannot act.
        private static bool Act(ref float x, ref float y, float w, GUIContent text, GUIContent tip, bool enabled)
        {
            float tw = MenuRows.Width(text, ActSize, true);
            if (x > 6f && x + tw > w) { x = 6f; y += ActH; }
            Rect r = new Rect(x, y, tw, ActH);
            x += tw + ActGap;
            bool hot = enabled && MenuRows.Hot(r);
            MenuRows.Text(r, text, ActSize, TextAnchor.MiddleLeft, !enabled ? MenuRows.Faint : hot ? MenuRows.Hover : MenuRows.White, true);
            if (tip != null && !Dropdown.AnyOpen) UiKit.Hint(r, tip);
            bool was = GUI.enabled;
            GUI.enabled = was && enabled && !Dropdown.AnyOpen;
            bool hit = MenuRows.Click(r);
            GUI.enabled = was;
            return hit;
        }

        // --- the timer's order list (a module's page draws it through these) ------------

        private int _orderDrag = -1;
        private float _orderDragY;

        /// A list the runner orders by its rows' grips (the lines under the
        /// timer's clock): draws `labels[i]` with its tick `on[i]` from `y`,
        /// a row being dragged follows the mouse and a line shows where it
        /// lands. `ticked` comes back -1 or the row whose tick was clicked;
        /// `moved` the (from, to) slot pair of a drop, from -1 when none.
        public float OrderList(float y, float w, IList<GUIContent> labels, IList<bool> on, out int ticked, out int movedFrom, out int movedTo)
        {
            ticked = -1;
            movedFrom = -1;
            movedTo = -1;
            Event e = Event.current;
            float top = y;
            int n = labels.Count;
            if (_orderDrag >= n) _orderDrag = -1;
            for (int i = 0; i < n; i++)
            {
                Rect grip;
                bool now = EditRows.GripRow(y, w, on[i], labels[i], out grip);
                if (now != on[i]) ticked = i;
                // The mouse in window units (the F2 window draws at its scale: WinPx).
                if (e != null && e.type == EventType.MouseDown && e.button == 0 && _orderDrag < 0 && grip.Contains(WinPx.Mouse))
                {
                    _orderDrag = i;
                    _orderDragY = WinPx.Mouse.y;
                    e.Use();
                }
                if (i == _orderDrag && e != null && e.type == EventType.Repaint)
                {
                    Color keep = GUI.color;
                    GUI.color = new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0.18f);
                    WinPx.DrawTexture(new Rect(0f, y - 2f, w, EditRows.RowH), Texture2D.whiteTexture);
                    GUI.color = keep;
                }
                y += EditRows.RowH;
            }
            if (_orderDrag >= 0 && e != null)
            {
                if (e.type == EventType.MouseDrag) { _orderDragY = WinPx.Mouse.y; e.Use(); }
                int slot = EditHudLayout.SlotAt(_orderDragY - EditRows.RowH * 0.5f, top, EditRows.RowH, n);
                if (e.type == EventType.Repaint && slot != _orderDrag && slot != _orderDrag + 1) EditRows.DropLine(top + slot * EditRows.RowH - 2f, w);
                // Released anywhere, inside the window or not, the row lands.
                if (e.type == EventType.MouseUp || (e.type == EventType.Repaint && !Input.GetMouseButton(0)))
                {
                    movedFrom = _orderDrag;
                    movedTo = slot;
                    _orderDrag = -1;
                    if (e.type == EventType.MouseUp) e.Use();
                }
            }
            return y;
        }
    }
}
