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

        /// Whether a module shows (ModuleHost sets it; null: all do): an element or a value of a feature that
        /// is off is not offered, as nothing would draw it (T-1253). Its tick stays as left.
        public Func<string, bool> ModuleShown;

        private bool Offered(IHudElement e)
        {
            OverlayModule m = e as OverlayModule;
            return m == null || ModuleShown == null || ModuleShown(m.Id);
        }

        private bool LineShown(int i) { return ModuleShown == null || ModuleShown(HudLines.All[i].Module); }

        /// Whether the timer panel draws the run's clock now (RunTimerModule sets it): the Run timer value
        /// then draws nothing, so its row is greyed with the reason and it counts as no value.
        public Func<bool> ClockInTimer;

        /// The value at `i` is the Run timer while the timer panel holds the clock. Its tick stays as left.
        public bool HeldByTimer(int i)
        {
            return i >= 0 && i == RunTimerLine && ClockInTimer != null && ClockInTimer();
        }

        private static readonly int RunTimerLine = HudLines.IndexOfKey("ShowRunTimer");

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
                if (!e.ElementOn || !Offered(e)) continue;
                Rect r = e.ElementRect;
                if (r.y > hudHeight * 0.6f) continue;
                left = PanelRoom.Fold(left, hudWidth, r.x, r.width, r.height);
            }
            return left;
        }

        /// The shown elements' boxes and the values' column, in screen pixels (`f`: the HUD's scale,
        /// UiScale.F), into x / y / w / h; returns how many. An IHudDrawn element gives where it was drawn. A replay's world labels keep off them.
        public int ElementBoxes(float[] x, float[] y, float[] w, float[] h, float f)
        {
            int n = 0;
            for (int i = 0; i < _elements.Count && n < x.Length; i++)
            {
                IHudElement e = _elements[i];
                if (!Offered(e)) continue;
                IHudDrawn d = e as IHudDrawn;
                if (d == null && !e.ElementOn) continue;
                Rect r = d != null ? d.DrawnRect : e.ElementRect;   // drawn by a replay's INPUTS, not the runner's tick
                if (r.width <= 0f || r.height <= 0f) continue;
                x[n] = r.x * f; y[n] = r.y * f; w[n] = r.width * f; h[n] = r.height * f; n++;
            }
            Rect c = ColumnRect;
            if (n < x.Length && Time.frameCount - ColumnDrawnFrame <= 1 && c.width > 0f && c.height > 0f) { x[n] = c.x * f; y[n] = c.y * f; w[n] = c.width * f; h[n] = c.height * f; n++; }
            return n;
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
            EndTyping();
            EditRows.CancelTyping();
            if (_page == Page.Value && page != Page.Value) CloseText();
            if (_page == Page.Values && page != Page.Values) CloseAdd();
            _page = page;
            _frame.S.First = 0;
            GUI.FocusControl("");
        }

        // --- words ---------------------------------------------------------------

        private static readonly GUIContent EditHudTitle = new GUIContent("Edit HUD");
        private static readonly GUIContent ValuesRowText = new GUIContent("Values");
        private static readonly GUIContent ClockInTimerText = new GUIContent("Shown in the Timer");
        private readonly GUIContent _valuesCount = new GUIContent("");
        private int _valuesCountFor = -1;
        private static readonly GUIContent ProfileRowText = new GUIContent("Profile");
        private static readonly GUIContent FreeWord = new GUIContent("FREE"), TimerWord = new GUIContent("TIMER"), NoWord = new GUIContent("");
        private GUIContent[] _toggleNames;
        private GUIContent[] _descriptions;
        private readonly GUIContent[] _scaleTexts = new GUIContent[(int)(HudLayout.MaxScale * 4f) + 1];
        // A page taller than the window scrolls by whole rows, its headings sticking (Core/BlockFrame, T-0775).
        private readonly BlockFrame _frame = new BlockFrame();
        private const int EditBarId = 0x5e80;

        // --- the list ---------------------------------------------------------------

        /// The list in the window's body; true when Done was pressed.
        public bool DrawEditor(Rect area, HudSettings settings, ModuleHost host)
        {
            if (_toggleNames == null)
            {
                _toggleNames = new GUIContent[HudLines.All.Length];
                for (int i = 0; i < _toggleNames.Length; i++) _toggleNames[i] = new GUIContent(HudLines.All[i].Name);
            }
            // The tips name the runner's keys (T-0262).
            _descriptions = HudLineTips.Get(host != null ? host.Hotkeys : null);
            if (_page == Page.Element && _picked == null) _page = Page.List;

            // The page scrolls above its foot; ESC DONE / BACK stays at the panel's foot on every page
            // (the mock's .foot, T-0895), one gap under the rows when the page fits.
            Rect view = new Rect(0f, 0f, area.width, Mathf.Max(40f, area.height - FootRoom));
            float cw = _frame.Begin(EditBarId, view, UiKit.PanelBg);
            bool done = false;
            float y = 0f;
            Page was = _page;
            try
            {
                switch (_page)
                {
                    case Page.Element: y = DrawElement(y, cw); break;
                    case Page.Values: y = DrawValues(y, cw, settings, host); break;
                    case Page.Value: y = DrawValue(y, cw, settings, host); break;
                    default: y = DrawList(y, cw, settings); break;
                }
            }
            finally
            {
                _frame.End(y);
            }
            EditorContentHeight = y + FootRoom;
            if (_page == was)
            {
                float fy = view.height + FootGap;
                if (was == Page.List)
                {
                    if (DrawFoot(fy, area.width, _profileOpen ? BackWord : DoneWord))
                    {
                        if (_profileOpen) LeaveLevel();
                        else done = true;
                    }
                }
                else if (DrawFoot(fy, area.width, was == Page.Values ? DoneWord : BackWord)) LeaveLevel();   // the mock's Values foot is ESC DONE (T-0912)
            }
            return done;
        }

        // --- ESC: a level at a time (MainWindowModule asks, T-0773) -----------------------

        private const int FootSize = EditHudLayout.FootSize;
        private static readonly GUIContent DoneWord = new GUIContent("DONE"), BackWord = new GUIContent("BACK");

        /// Something ESC closes before it leaves Edit HUD: a typed value, the rename, an open
        /// list, the add field, or a nested page (ESC BACK; at the root ESC is DONE).
        public bool LevelOpen
        {
            get { return Editing && (_page != Page.List || _textEdit.Active || EditRows.Typing || _renaming || _adding || _profileDd.IsOpen || _profileOpen); }
        }

        /// Steps out of the innermost of those.
        public void LeaveLevel()
        {
            if (_textEdit.Active) { CancelTextEdit(); return; }
            if (EditRows.Typing) { EditRows.CancelTyping(); return; }
            if (_renaming) { _renaming = false; _renameEdit.Cancel(); return; }
            if (_profileDd.IsOpen) { _profileDd.Close(); return; }
            if (_profileOpen) { _profileOpen = false; return; }
            if (_adding) { CloseAdd(); return; }
            switch (_page)
            {
                case Page.Value: GoTo(Page.Values); break;
                case Page.Element: GoTo(Page.List); _picked = null; break;
                case Page.Values: GoTo(Page.List); break;
            }
        }

        // the mock's foot: 20 px under the last row, the line 20 px high (14.2 window units each; 0.711 unit per mock px)
        private const float FootGap = EditHudLayout.FootGap, FootH = EditHudLayout.FootH, FootRoom = FootGap + FootH;

        private float DrawList(float y, float w, HudSettings settings)
        {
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
                if (!Offered(el)) continue;
                bool on = el.ElementOn, ticked;
                if (EditRows.ListLink(ref y, w, on ? 1 : 0, el.ElementName, el.ElementSummary, false, out ticked)) { _picked = el; GoTo(Page.Element); }
                if (ticked != on) SwitchElement(el, ticked);
            }

            // ESC DONE at the bottom left, the profile (the practice file's: T-0482, rule 12) at
            // the footer's right; clicked, the profile opens in place above the footer (mock
            // T-0712-edithud.html list / profile).
            if (PracticePack.Loaded)
            {
                if (!_scannedForEdit) { _scannedForEdit = true; ScanNames(); }
                if (_profileOpen) y = DrawProfileRow(y + FootGap, w) + 6f;
            }
            return y;   // the foot is DrawEditor's (the keys are a row along the screen's bottom, MainWindowModule, T-0813)
        }

        private void SwitchElement(IHudElement el, bool on)
        {
            el.SetElementOn(on);
            if (_log != null) _log.LogInfo("Edit HUD: " + el.ElementName.text + " " + (on ? "on" : "off") + ".");
        }

        // The Values page lists the line: the rest are not this build's, or their module's feature is off.
        private bool ValueListed(int i) { return !HudLines.All[i].Locked && HudLines.Offered(i) && LineShown(i); }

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
            // all, on brings them back (with none kept it opens their page to pick from).
            int n = 0;
            for (int i = 0; i < HudLines.All.Length; i++)
                if (Toggled(settings, i) && LineShown(i) && !HeldByTimer(i) && settings.Shows(i)) n++;   // what is on screen; the tick switches the rest along
            if (n != _valuesCountFor)
            {
                _valuesCountFor = n;
                _valuesCount.text = n > 0 ? n.ToString() : "";
            }
            // A value on again by hand: the turned-off set is history.
            if (n > 0 && !string.IsNullOrEmpty(_valuesOffCfg.Value)) _valuesOffCfg.Value = "";
            bool ticked;
            if (EditRows.ListLink(ref y, w, n > 0 ? 1 : 0, ValuesRowText, _valuesCount, false, out ticked)) GoTo(Page.Values);
            if (ticked != n > 0)
            {
                // Off keeps the set the runner had (in the profile, so it
                // survives a restart); on brings it back.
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
                        if (Toggled(settings, i) && LineShown(i) && !HeldByTimer(i) && EditHudLayout.KeptHas(kept, HudLines.All[i].ConfigKey)) any = true;
                    // nothing kept that would show: a new profile starts with no value (T-0928), so there is nothing to bring back
                    if (!any) { GoTo(Page.Values); return y; }
                }
                for (int i = 0; i < HudLines.All.Length; i++)
                {
                    if (!Toggled(settings, i)) continue;
                    bool on = ticked && EditHudLayout.KeptHas(kept, HudLines.All[i].ConfigKey);
                    if (settings.Shows(i) != on) settings.SetShows(i, on);
                }
                _valuesOffCfg.Value = ticked ? "" : kept;
                if (_log != null) _log.LogInfo("Edit HUD: values " + (ticked ? "on again (the ones shown before)" : "off") + ".");
            }
            return y;
        }

        // --- an element's page --------------------------------------------------------

        private float DrawElement(float y, float w)
        {
            if (EditRows.Title(ref y, w, _picked.ElementName, true)) { GoTo(Page.List); _picked = null; return y; }
            // No Show tick here (mock T-0712-edithud, T-0837): the list row's tick switches it; an
            // element that is off keeps its rows, so it can be tuned before it is shown.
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
                if (!ValueListed(i)) continue;   // Dev-only lines in a Release build (T-0557)
                // plain rows, no group bands (T-0806, mock T-0712-edithud VALUES)
                bool shown = settings.Shows(i);
                bool ticked;
                float rowY = y;
                if (HeldByTimer(i))
                {
                    EditRows.DeadLink(ref y, w, shown ? 1 : 0, _toggleNames[i]);
                    y += EditRows.Note(EditRows.LinkTextX, y, w - EditRows.LinkTextX, ClockInTimerText, false) + 4f;
                    continue;
                }
                GUIContent where = IsFree(i) ? FreeWord : IsDocked(i) ? TimerWord : NoWord;
                bool open = EditRows.Link(ref y, w, shown ? 1 : 0, _toggleNames[i], where, false, out ticked);
                UiKit.HintAbove(new Rect(0f, rowY, w, EditRows.LinkH), _descriptions[i]);
                if (ticked != shown) settings.SetShows(i, ticked);
                if (open)
                {
                    _valueLine = i;
                    OpenText(i);
                    GoTo(Page.Value);
                }
            }
            y = DrawItemRows(y, w, settings, host);
            return Registry != null ? Registry.DrawPageAt(SettingsPages.EditColumn, 0f, y, w) : y;
        }

        private float DrawValue(float y, float w, HudSettings settings, ModuleHost host)
        {
            int i = _valueLine;
            if (i < 0 || i >= HudLines.All.Length) { GoTo(Page.Values); return y; }
            bool item = HudLines.IsItemSlot(i);
            if (item && settings.ItemName(i - HudLines.ItemFirst).Length == 0) { GoTo(Page.Values); return y; }   // removed
            if (HeldByTimer(i)) { GoTo(Page.Values); return y; }   // its row there says why
            if (EditRows.Title(ref y, w, item ? ItemContent(settings, i - HudLines.ItemFirst) : NameOf(i), true)) { GoTo(Page.Values); return y; }

            // no Show tick: the Values list's row tick switches it (mock T-0712-edithud value, T-0837)
            _editHost = host;
            return Registry != null ? Registry.DrawPageAt(SettingsPages.EditValue, 0f, y, w) : y;
        }

        // --- the typed text before / after a value (Data/CaretEdit) ---

        private const int TextBefore = 1, TextAfter = 2;
        private readonly CaretEdit _textEdit = new CaretEdit { Max = HudLayout.MaxText };
        private readonly GUIContent _beforeShown = new GUIContent(""), _afterShown = new GUIContent("");
        private readonly GUIContent _beforeCaps = new GUIContent(""), _afterCaps = new GUIContent("");

        private void BeginText(int which, string from)
        {
            EndTyping();
            _textEdit.Begin(which, from, false);
        }

        // Enter or a click elsewhere keeps the text (it is already applied live).
        private void EndTyping()
        {
            if (_textEdit.Active) _textEdit.Commit();
        }

        private void CancelTextEdit()
        {
            int which = _textEdit.Id;
            string from = _textEdit.Cancel();
            if (which == TextBefore) _beforeEdit = from; else _afterEdit = from;
            ApplyText();
        }

        private void TextKeys()
        {
            if (!_textEdit.Active) return;
            Event e = Event.current;
            if (e != null && e.type == EventType.MouseDown) { EndTyping(); return; }   // a click on a value begins it again
            switch (MenuRows.TypeKeys(_textEdit))
            {
                case CaretEdit.Result.Commit: EndTyping(); break;
                case CaretEdit.Result.Cancel: CancelTextEdit(); break;
                case CaretEdit.Result.Typed:
                    if (_textEdit.Id == TextBefore) _beforeEdit = _textEdit.Text; else _afterEdit = _textEdit.Text;
                    ApplyText();
                    break;
            }
        }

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
            Detach(line, Mathf.Round(ui.ToRefX(x, LeastWidth(1f))), Mathf.Round(ui.ToRefY(y)));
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
            const float h = EditRows.LinkH;
            if (_renaming)
            {
                // RENAME types the new name on the row's value: no box, the yellow caret after it;
                // Enter or a click elsewhere keeps it (a name that cannot be kept stays typing
                // with its reason under it), ESC puts the old name back.
                if (MenuRows.Pressed && _renameEdit.Active && !new Rect(0f, y, w, h).Contains(WinPx.Mouse))
                {
                    ConfirmRename();
                    if (!_renaming) _renameEdit.Commit();
                }
                RenameKeys();
            }
            if (_renaming)
            {
                _profileDd.Close();
                if (_renameShown.text != _renameText) _renameShown.text = _renameText;
                MenuRows.ValueRow(0f, ref y, w, new RowLook(h, 13, 13), ProfileRowText, _renameShown, true, false, false);
                if (_renameProblem != null) y += EditRows.Note(0f, y, w, _renameProblemText, true) + 4f;
                return y + 4f;
            }
            Color lt = _profileDd.LabelTint(MenuRows.White);
            MenuRows.Text(new Rect(0f, y, w * 0.4f, h), ProfileRowText, 13, TextAnchor.MiddleLeft, lt, false);
            int active = _names.IndexOf(_activeCfg.Value);
            _profileDd.Configure(false);
            _profileDd.SetItems(_profileItems);
            _profileDd.MaxWidth = w * 0.55f;
            _profileDd.Beside = _actsAt;   // the actions act with the list open (it opens with the footer's click)
            int p = _profileDd.Draw(new Rect(0f, y, w, h), active, _activeCfg.Value);
            // opened from the footer: the list opens with it (after a draw, so it knows the pick)
            if (_openProfileList && MenuRows.Repaint) { _openProfileList = false; _profileDd.Open(); }
            if (p >= 0 && p < _names.Count && p != active) SwitchTo(_names[p]);
            y += _profileDd.Height + 4f;

            // the actions, bare capitals in a row (wrapping on a narrow list)
            bool delArmed = Time.unscaledTime <= _deleteArmedUntil;
            bool resetArmed = Time.unscaledTime <= _resetArmedUntil;
            float x = 0f, actsTop = y;
            bool own = _profileDd.IsOpen;
            if (Act(ref x, ref y, w, NewText, NewTip, true, own)) { _profileDd.Close(); NewProfile(); }
            if (Act(ref x, ref y, w, DuplicateText, DuplicateTip, true, own)) { _profileDd.Close(); DuplicateProfile(); }
            if (Act(ref x, ref y, w, RenameText, null, true, own)) { _profileDd.Close(); OpenRename(); }
            // the list stays for SURE?: closing it would move the word from under the mouse
            if (Act(ref x, ref y, w, resetArmed ? ResetSureText : ResetWord, ResetTip, true, own)) ResetProfile();
            if (Act(ref x, ref y, w, delArmed ? DeleteSureText : DeleteText, _names.Count > 1 ? DeleteTip : DeleteLastTip, _names.Count > 1, own)) DeleteProfile();
            y += ActH;
            _actsAt = new Rect(0f, actsTop, w, y - actsTop);
            y += EditHudLayout.ActsBelow;
            if (_profileStatus.Length > 0) y += EditRows.Note(0f, y, w, _profileStatusText, true) + 4f;
            return y;
        }

        /// The rename's typing keys from this event. Read outside the window too (MainWindowModule,
        /// before GUI.Window): IMGUI hands a key to a window's function only while it has the focus,
        /// and RENAME / NEW pressed with the profile list open leave it without (PC tester, T-1138).
        /// Only while the rename's row is on screen: the list page with the profile open (a rename
        /// left typing behind another page takes no keys). A key used here is not seen again inside.
        public void RenameKeys()
        {
            if (!_renaming || _page != Page.List || !_profileOpen || !PracticePack.Loaded) return;
            switch (MenuRows.TypeKeys(_renameEdit))
            {
                case CaretEdit.Result.Commit: ConfirmRename(); if (!_renaming) _renameEdit.Commit(); break;
                case CaretEdit.Result.Cancel: _renaming = false; _renameEdit.Cancel(); break;
                case CaretEdit.Result.Typed: _renameText = _renameEdit.Text; break;
            }
        }

        private bool _profileOpen, _openProfileList;
        private Rect _actsAt;   // where the profile's actions were last drawn (Dropdown.Beside)
        private static readonly GUIContent ProfileSmall = new GUIContent("PROFILE");

        // The footer line: ESC and its word at the left, the profile's name at the right (the
        // practice file's; not while the profile is open above). Clicked, the name goes to the
        // root and opens the profile there. Returns true on a click on ESC's word.
        private bool DrawFoot(float y, float w, GUIContent word)
        {
            float cy = y + FootH * 0.5f;
            bool esc = MenuRows.EscWord(0f, cy, word, FootSize, EditHudLayout.FootCapSize, EditHudLayout.FootCapH, EditHudLayout.FootCapPad, EditHudLayout.FootWordGap);   // the mock's cap: it fits the foot (T-0969)
            if (!PracticePack.Loaded || _profileOpen || _renaming) return esc;
            const float ChevW = 14f;
            float nw = MenuRows.Width(_activeText, FootSize, false), sw = MenuRows.Width(ProfileSmall, MenuRows.CapSize, false);
            float right = w - MenuRows.Inset;
            Rect r = new Rect(right - ChevW - nw - 8f - sw, cy - 10f, ChevW + nw + 8f + sw, 20f);
            bool hot = MenuRows.Hot(r);
            MenuRows.Text(new Rect(r.x, r.y, sw, r.height), ProfileSmall, MenuRows.CapSize, TextAnchor.MiddleLeft, hot ? MenuRows.Hover : MenuRows.Grey, false);
            MenuRows.Text(new Rect(r.x + sw + 8f, r.y, nw, r.height), _activeText, FootSize, TextAnchor.MiddleLeft, hot ? MenuRows.Hover : MenuRows.Dim, false);
            if (MenuRows.Repaint) Chevron.Draw(right - ChevW * 0.5f, cy, 7f, hot ? MenuRows.Hover : MenuRows.Grey, ChevronDir.Down);
            if (MenuRows.Click(r))
            {
                if (_page != Page.List) { GoTo(Page.List); _picked = null; }
                _profileOpen = true;
                _openProfileList = true;
            }
            return esc;
        }

        private const float ActH = EditHudLayout.ActH, ActGap = EditHudLayout.ActGap;
        private const int ActSize = EditHudLayout.ActSize;
        private static readonly GUIContent ResetWord = new GUIContent("RESET");

        // One bare capital: white, the hover colour under the mouse, grey when it cannot act. `beside`:
        // it acts while a list is open above it (the profile's own).
        private static bool Act(ref float x, ref float y, float w, GUIContent text, GUIContent tip, bool enabled, bool beside)
        {
            float tw = MenuRows.Width(text, ActSize, true);
            if (x > 0f && x + tw > w) { x = 0f; y += ActH; }
            Rect r = new Rect(x, y, tw, ActH);
            x += tw + ActGap;
            bool hot = enabled && (beside ? GUI.enabled && r.Contains(WinPx.Mouse) : MenuRows.Hot(r));
            MenuRows.Text(r, text, ActSize, TextAnchor.MiddleLeft, !enabled ? MenuRows.Faint : hot ? MenuRows.Hover : MenuRows.White, true);
            // a grey word's hint after it on its line, not over the rows under it (Data/GreyHint, T-2643): the
            // band reaches a little over and under the line, clear of the words above and the gap's end below
            if (tip != null && !Dropdown.AnyOpen)
            {
                if (enabled) UiKit.Hint(r, tip);
                else UiKit.HintBeside(r, tip, r.xMax + ActGap, w, r.y - EditHudLayout.ActsBelow, r.yMax + EditHudLayout.ActsBelow);
            }
            bool was = GUI.enabled;
            GUI.enabled = was && enabled && (beside || !Dropdown.AnyOpen);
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
