using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The Settings tab as pages (T-0748; the accepted mock
    // docs/mocks/T-0712-settings.html rev 5a; decisions.md *Settings is
    // pages, and says it with the design, not with words*).
    //
    // A row of pages under the tab row: KEYS, KEY REMAPS, GENERAL; the
    // practice file adds GAME, PAINT (T-0781). No PERFORMANCE or LOADS page: their
    // switches are on the Dev build's Developer tab (T-0807). No HUD page
    // (Edit HUD holds the HUD) and no theme (no themes in 1.0).
    //
    // Drawn from the kit (Core/MenuRows.Kit, T-0773; the closing review's
    // Settings mock): band headings, sentence-case labels, capital values
    // and actions, 640 px columns.
    // KEYS: two columns of groups, 36 px rows, the key at the right, a line
    // for none; a changed key has a reset mark in its own slot; a
    // clicked row turns yellow and waits for the press (Esc leaves,
    // Backspace clears); two rows on one key both turn red (it still binds).
    // HOLD TO RESTART OR ABORT: a hairline slider and its number, which is
    // clicked and typed (no box, no unit).
    // GENERAL: 44 px rows - the runner, everything that sends to the website
    // (one switch for runs and attempts; Delete the runs behind a typed
    // phrase), updates. Words are few: the state is the colour.
    // ------------------------------------------------------------------
    public sealed partial class SettingsModule
    {
        // The sub-tabs at the mock's y 176, the body at its 250 (x 0.74: the menu is 800 high).
        private const float PageRowH = 30f, SlotW = 24f, KeyEnd = 25.2f;   // KeyEnd: the mock's 34 px slot, in units
        private static readonly float BodyTop = MenuFrame.BodyPaged;   // the mocks' 250 px (T-0881)
        private const float RowH = MenuRows.DenseH, ColGap = MenuRows.ColGap, ColW = MenuRows.ColW;
        private const int PageSize = 16;
        // Two 640 px columns from this content width: 16:10 and wider; 4:3 is one column.
        private const float TwoColumnsFrom = ColW * 2f + ColGap;

        private int _page = SettingsPages.Keys;
        // The page scrolls by whole rows (Data/BlockScroll, T-0775): KEYS records its rows and
        // bands; every other page's rows are what it draws (Core/BlockFrame), its headings
        // sticking; the bar at the frame's right.
        private readonly BlockFrame _frame = new BlockFrame();
        private BlockScroll _blocks { get { return _frame.S; } }
        private float _off;
        private const float BarGap = 16f;
        private const int BarId = 0x5e77;
        private readonly GUIContent[] _pageTitles = new GUIContent[SettingsPages.Titles.Length];
        private readonly float[] _pageW = new float[SettingsPages.Titles.Length];
        private float _pageWK = -1f;
        private readonly bool[] _pageOn = new bool[SettingsPages.Titles.Length];
        private GameControlsModule _controls;
        private RunTimerModule _timer;
        private RunUploadModule _upload;
        private ProblemReportModule _problems;
        private bool _looked;

        private void LookUp()
        {
            if (_looked) return;
            _looked = true;
            _controls = Host.Find<GameControlsModule>();
            _timer = Host.Find<RunTimerModule>();
            _upload = Host.Find<RunUploadModule>();
            if (_upload != null) _upload.DeleteAsked = OpenDelete;   // its DELETE row opens this tab's typed-phrase box
            _problems = Host.Find<ProblemReportModule>();
        }

        // --- in-place typing (the name, a hold number, the delete phrase): no text box, so no focus to leave ---
        // (Data/CaretEdit: ESC puts the value back, Enter keeps it; a number is replaced by what is typed)
        private const int EditNone = 0, EditName = 1, EditHold = 2, EditAfter = 3, EditPhrase = 4;
        private readonly CaretEdit _caret = new CaretEdit();
        private int _edit { get { return _caret.Id; } }
        private string _editText { get { return _caret.Text; } }
        private bool _deleteOpen;

        /// Esc's first level: a capture, the delete box or a typed value (MainWindow asks before it goes back).
        public override bool MenuLevelOpen
        {
            get
            {
                HotkeyMap.Binding a = Host != null ? Host.Hotkeys.AwaitingRebind : null;
                return _deleteOpen || _askOpen || _edit != EditNone || (a != null && ListOf(a.Id) == 0)
                    || (_page == SettingsPages.Controls && _controls != null && _controls.AddOpen);
            }
        }

        public override void LeaveMenuLevel()
        {
            HotkeyMap map = Host.Hotkeys;
            if (_page == SettingsPages.Controls && _controls != null && _controls.AddOpen) { _controls.CancelAdd(); return; }
            if (map.AwaitingRebind != null && ListOf(map.AwaitingRebind.Id) == 0)
            {
                Ctx.Log.LogInfo("Settings: rebind of '" + map.AwaitingRebind.Description + "' cancelled.");
                map.AwaitingRebind = null;
                return;
            }
            if (_deleteOpen) { CloseDelete(); return; }
            if (_askOpen) { CloseAsk(); return; }
            CancelEdit();
        }

        /// The keys of a capture or a typed value, whatever window has the focus.
        public override void MenuKeysOutsideWindow() { PageKeys(); }

        private void PageKeys()
        {
            HotkeyMap map = Host.Hotkeys;
            if (map.AwaitingRebind != null && ListOf(map.AwaitingRebind.Id) == 0) CaptureKey(map, false, false);
            if (_edit != EditNone) TypeKeys();
            if (_askOpen) AskKeys();
        }

        private bool _generalShown;

        private void TickPages()
        {
            // the line under DELETE is for the visit it was clicked on: leaving GENERAL drops it (I-0137)
            bool general = TabShowing && _page == SettingsPages.General;
            if (_generalShown && !general && _upload != null) _upload.ForgetDeleteStatus();
            _generalShown = general;
            if (_edit != EditNone || _deleteOpen || _askOpen)
            {
                if (!TabShowing)
                {
                    // Another tab or the window closed: a click elsewhere, so what was typed is kept (only ESC puts it back).
                    if (_edit != EditNone) CommitEdit();
                    _deleteOpen = false;
                    _caret.Cancel();
                    if (_askOpen) CloseAsk();
                }
                else Host.Hotkeys.HoldTyping();   // no hotkey fires on a typed letter
            }
            if (!TabShowing) return;
            LookUp();
            if (_upload != null) _upload.RefreshText();
            if (_problems != null) _problems.RefreshText();
        }

        private void BeginEdit(int kind, string from)
        {
            if (_edit != EditNone && _edit != kind) CommitEdit();
            // a name adds to what is there; a number and the phrase start empty
            _caret.Begin(kind, from, kind != EditName);
        }

        private void CancelEdit()
        {
            if (_edit == EditName && _timer != null) _timer.SetRunnerName(_caret.From);
            _caret.Cancel();
        }

        private void CommitEdit()
        {
            int kind = _edit;
            if (kind == EditPhrase) return;   // the box keeps typing until it closes
            string text = _caret.Commit();
            HotkeyMap map = Host.Hotkeys;
            float v;
            if (kind == EditName && _timer != null && text != _caret.From)
                Ctx.Log.LogInfo("Settings: runner name typed.");
            else if (kind == EditHold && map.HoldSeconds != null && HoldNumbers.TryParse(text, HoldNumbers.HoldMax, out v))
                SetHold(map.HoldSeconds, v, "hold length");
            else if (kind == EditAfter && map.HoldAfterSeconds != null && HoldNumbers.TryParse(text, HoldNumbers.AfterMax, out v))
                SetHold(map.HoldAfterSeconds, v, "start after");
        }

        private void TypeKeys()
        {
            switch (MenuRows.TypeKeys(_caret))
            {
                case CaretEdit.Result.Commit:
                    if (_edit == EditPhrase) DeleteNow();
                    else CommitEdit();
                    break;
                case CaretEdit.Result.Cancel: LeaveMenuLevel(); break;
                case CaretEdit.Result.Typed: Typed(); break;
            }
        }

        // The name follows each letter (it fills from the right as it is typed).
        private void Typed()
        {
            if (_edit == EditName && _timer != null) _timer.SetRunnerName(_editText);
        }

        // --- the frame: the page row, then the page; a page taller than the area scrolls by the wheel ---

        private void DrawPages(Rect area)
        {
            LookUp();
            HotkeyMap map = Host.Hotkeys;
            float w = area.width, h = area.height;
            // a game-controls capture takes its press before any row below sees it
            if (_page == SettingsPages.Controls && _controls != null) _controls.CaptureEvents();
            PageKeys();

            // a click anywhere else ends a typed value (as Enter)
            Event ev = Event.current;
            if (ev != null && ev.type == EventType.MouseDown && _edit != EditNone && _edit != EditPhrase) CommitEdit();

            PagesOn();
            if (!_pageOn[_page]) _page = SettingsPages.Keys;
            // a notice's key lands on its setting's page (ShowTarget, T-0784; the held problem
            // reports' notice on GENERAL's SEND / DELETE row, T-0782); opened any other way, or
            // already open, the page stays where it was

            bool box = _deleteOpen || _askOpen;
            if (_askOpen && !_deleteOpen) _ask.TakeMouse(w, h, BodyTop);   // modal: before any control under it (T-0848)
            bool was = GUI.enabled;
            if (box) GUI.enabled = false;
            DrawPageRow(w, map);

            Rect body = new Rect(0f, BodyTop, w, h - BodyTop);
            // the bar at the frame's right; the page is laid out clear of it while it scrolls
            float fullW = w;
            bool scrolls = _blocks.Scrolls;
            if (scrolls && !box)
                FlatBar.DrawBlocks(BarId, new Rect(w - FlatBar.Width, BodyTop, FlatBar.Width, body.height), body, _blocks);
            if (scrolls) w -= BarGap;
            _off = _blocks.Offset;
            WinPx.BeginGroup(new Rect(0f, BodyTop, w, _blocks.ClipH));
            bool keys = _page == SettingsPages.Keys;
            if (keys) _blocks.BeginRecord();
            else _frame.Watch(_off, body.height, w, MenuRows.Black);
            float y = -_off;
            switch (_page)
            {
                case SettingsPages.Keys: y = DrawKeysPage(y, w, map); break;
                case SettingsPages.General: y = DrawGeneralPage(y, w); break;
                case SettingsPages.Controls: y = _controls.DrawSettings(0f, y, Mathf.Min(w, ColW)) + 6f; break;
                // GAME, PAINT and DEATHS are their modules' declarations (T-0955); PAINT's PREVIEW, its
                // aside, takes the page's width: a column at the right when there is room
                case SettingsPages.Game: y = Ctx.Settings.DrawPage(_page, y, w) + 6f; break;   // two columns when wide (T-0964)
                case SettingsPages.Paint:
                case SettingsPages.Deaths: y = Ctx.Settings.DrawPageWithAside(_page, y, Mathf.Min(w, ColW), w) + 6f; break;
            }
            // KEYS ends on a whole row; another page keeps its 8 below
            if (keys)
            {
                DrawStuckBands(w);
                _blocks.Commit(y + _off, body.height, RowH);
            }
            else _frame.Unwatch(y + _off + 8f);
            if (_showScroll && _showTop >= 0f) { _showScroll = false; Ctx.Lit.TakeReveal(Ctx.Lit.Row, Time.unscaledTime); _blocks.Reveal(_showTop, RowH, _showX); }
            WinPx.EndGroup();
            GUI.enabled = was;

            if (_deleteOpen) DrawDeleteBox(fullW, h);
            else if (_askOpen) _ask.Draw(fullW, h, BodyTop);
        }

        private static readonly GUIContent ResetAllText = new GUIContent("RESET ALL KEYS");
        private static readonly GUIContent SureText = new GUIContent("SURE?");
        private const float ConfirmSeconds = 3f;
        private float _resetKeysArmedUntil = -1f;

        private void DrawPageRow(float w, HotkeyMap map)
        {
            if (_pageWK != WinPx.K)
            {
                _pageWK = WinPx.K;
                for (int i = 0; i < _pageTitles.Length; i++)
                {
                    if (_pageTitles[i] == null) _pageTitles[i] = new GUIContent(SettingsPages.Titles[i]);
                    _pageW[i] = MenuRows.Width(_pageTitles[i], PageSize, false) + 2f;
                }
            }
            float x = 0f;
            for (int k = 0; k < SettingsPages.Order.Length; k++)
            {
                int i = SettingsPages.Order[k];
                if (!_pageOn[i]) continue;
                Rect r = new Rect(x, 0f, _pageW[i], PageRowH);
                bool on = i == _page, hot = MenuRows.Hot(r);
                MenuRows.Text(r, _pageTitles[i], PageSize, TextAnchor.MiddleLeft, hot ? MenuRows.Hover : on ? MenuRows.White : MenuRows.Grey, false);
                if (on) MenuRows.Fill(new Rect(x, PageRowH - 1f, _pageW[i], 2f), MenuRows.Yellow);
                if (MenuRows.Click(r) && !on)
                {
                    OpenPage(i, map);
                    Ctx.Lit.Clear();   // a light waiting on another page is dropped (I-0221)
                }
                x += _pageW[i] + MenuFrame.SubGap;
            }

            if (_page != SettingsPages.Keys) return;
            bool armed = Time.unscaledTime <= _resetKeysArmedUntil;
            GUIContent label = armed ? SureText : ResetAllText;
            // an action: bare capitals at the row's right (SURE? yellow while armed)
            float bw = MenuRows.ActionWidth(ResetAllText, MenuRows.ValueSize);
            Rect b = new Rect(w - MenuRows.Inset - bw, 0f, bw, PageRowH);
            if (armed) MenuRows.Text(b, label, MenuRows.ValueSize, TextAnchor.MiddleRight, MenuRows.Yellow, true);
            if ((armed && MenuRows.Click(b)) || (!armed && MenuRows.Action(b, label, MenuRows.ValueSize, true, TextAnchor.MiddleRight)))
            {
                if (!armed) _resetKeysArmedUntil = Time.unscaledTime + ConfirmSeconds;
                else
                {
                    _resetKeysArmedUntil = -1f;
                    map.ResetToDefaults();
                    Ctx.Log.LogInfo("Settings: all keys reset to their defaults.");
                }
            }
        }

        // --- KEYS ---

        private HotkeyMap.Binding[] _kBind = new HotkeyMap.Binding[0];
        private int[] _kGroup = new int[0];
        private int[] _kOrder = new int[0];   // the rows' drawing order (KeyPage.RowsInOrder)
        private GUIContent[] _kLabel = new GUIContent[0];
        // Each label cut to the room its key leaves (T-0808), redone only when that room changes.
        private GUIContent[] _kCut = new GUIContent[0];
        private float[] _kCutRoom = new float[0];
        private const float LabelGap = 16f;
        private int[] _kKeys = new int[0];
        private int[] _kModes = new int[0];
        private bool[] _kClash = new bool[0];
        private bool _kPractice;
        private readonly GUIContent[] _kHeads = new GUIContent[KeyPage.Headings.Length];
        private static readonly GUIContent HoldHead = new GUIContent("HOLD TO RESTART OR ABORT");
        private static readonly GUIContent HoldForText = new GUIContent("Seconds to hold");
        private static readonly GUIContent HoldAfterText = new GUIContent("Only once a run is past, seconds");   // the mock's
        // a narrow column (1024x768) says it shorter, so it never meets its slider (I-0134)
        private static readonly GUIContent HoldAfterShort = new GUIContent("Only after, seconds");
        private const float HoldSliderRoom = 200f;   // the slider, its number, the reset slot and the gaps
        private static readonly GUIContent DotsText = new GUIContent("...");

        // The rows by group, labels and clashes: worked out when the bindings or a key change, not per draw.
        private void SyncKeys(HotkeyMap map)
        {
            IList<HotkeyMap.Binding> binds = map.Bindings;
            bool practice = map.Find("practice.goToSpot") != null;
            int fv = Ctx.Features != null ? Ctx.Features.Set.Version : 0;
            if (_kBind.Length != binds.Count || practice != _kPractice || fv != _kFeat || map.Version != _kOwn)
            {
                _kPractice = practice;
                _kFeat = fv;
                _kOwn = map.Version;
                _kBind = new HotkeyMap.Binding[binds.Count];
                _kGroup = new int[binds.Count];
                _kLabel = new GUIContent[binds.Count];
                _kCut = new GUIContent[binds.Count];
                _kCutRoom = new float[binds.Count];
                _kKeys = new int[binds.Count];
                _kModes = new int[binds.Count];
                for (int i = 0; i < binds.Count; i++)
                {
                    _kModes[i] = binds[i].Mode;
                    _kBind[i] = binds[i];
                    _kGroup[i] = !map.Shown(binds[i]) ? KeyPage.None : KeyPage.Of(binds[i].Id, practice, binds[i].Key != KeyCode.None);   // a cut key shows only while bound (T-0782)
                    _kLabel[i] = new GUIContent(KeyPage.Label(binds[i].Id, binds[i].Description));   // sentence case
                    _kKeys[i] = -1;
                }
                string[] ids = new string[binds.Count];
                for (int i = 0; i < binds.Count; i++) ids[i] = binds[i].Id;
                _kOrder = KeyPage.RowsInOrder(ids);   // the mock's order inside a group (I-0264)
                for (int g = 0; g < _kHeads.Length; g++) if (_kHeads[g] == null) _kHeads[g] = new GUIContent(KeyPage.Headings[g]);
            }
            bool changed = false;
            for (int i = 0; i < _kBind.Length; i++)
            {
                int k = _kGroup[i] == KeyPage.None ? 0 : KeyChord.ClashCode((int)_kBind[i].Held, (int)_kBind[i].Key);
                if (k != _kKeys[i]) { _kKeys[i] = k; changed = true; }
            }
            // A mode's key clashes only with keys read at the same time (Data/KeyModes, T-0776).
            if (changed) _kClash = KeyModes.Flags(_kKeys, _kModes);
        }

        private int _kOwn = -1;    // and the command line's own binds (T-1442)
        private int _kFeat = -1;   // the overlay features' version the key rows were built for (T-0786)
        private float _colW, _rightX;

        private float DrawKeysPage(float y, float w, HotkeyMap map)
        {
            _rowsDrawnFrame[0] = Time.frameCount;
            SyncKeys(map);
            bool two = w >= TwoColumnsFrom;
            float colW = Mathf.Min(w, ColW);
            _colW = colW;
            _rightX = two ? colW + ColGap : 0f;
            int[] left = _kPractice ? KeyPage.LeftPractice : KeyPage.LeftRunFile;
            int[] right = _kPractice ? KeyPage.RightPractice : KeyPage.RightRunFile;
            // HOLD TO RESTART OR ABORT closes the left column; with the practice file it sits right under
            // PRACTICE AND RUNS (the keys it guards), so it is on screen without scrolling
            // (tester run 39: under PAINT it fell below the fold at 1080 and 1024).
            float ly = y;
            bool held = false;
            for (int i = 0; i < left.Length; i++)
            {
                ly = DrawKeyGroup(0f, ly, colW, left[i], map);
                if (_kPractice && left[i] == KeyPage.PracticeRuns) { ly = DrawHoldGroup(0f, ly, colW, map); held = true; }
            }
            if (!held) ly = DrawHoldGroup(0f, ly, colW, map);
            float rx = two ? colW + ColGap : 0f, ry = two ? y : ly;
            for (int i = 0; i < right.Length; i++) ry = DrawKeyGroup(rx, ry, colW, right[i], map);
            // the hairline of every split frame (T-0963), from the first band's top (the ground above it is DenseGap)
            if (two) MenuRows.ColumnRule(colW, ColGap, y + MenuRows.DenseGap, Mathf.Max(ly, ry));
            return Mathf.Max(ly, ry);
        }

        // A KEYS group's band: one row (DenseGap of ground, then the kit's band; no gap after a
        // group, the mock's 8 + 28 px), recorded so it sticks at the top of its column while its
        // group is in view (T-0775).
        private float DrawBandHead(float x, float y, float w, GUIContent text, int tag, out int band)
        {
            _blocks.Row(y + _off);
            band = _blocks.MarkBand(x, w, y + _off, RowH, tag, MenuRows.DenseGap);   // the real gap, so a stuck band paints where it drew (T-0895)
            if (_blocks.Shows(y, RowH)) MenuRows.PaintBand(new Rect(x, y + MenuRows.DenseGap, w, MenuRows.BandH), text, -1, false);
            return y + RowH;
        }

        // A KEYS row: recorded; false when it is cut by the frame or under a stuck band (not drawn, no click).
        private bool KeyRowShown(float x, float y)
        {
            _blocks.Row(y + _off);
            return _blocks.Shows(y, RowH) && !_blocks.Covered(x, y, RowH);
        }

        // The stuck bands, over the rows: the ground above opaque, then the same band (T-0773).
        private void DrawStuckBands(float w)
        {
            for (int c = 0; c < 2; c++)
            {
                float x = c == 0 ? 0f : _rightX;
                if (c == 1 && x <= 0f) break;
                int s = _blocks.Stuck(x);
                if (s < 0) continue;
                float by = _blocks.StuckY(s);
                MenuRows.Fill(new Rect(x, by, _colW, Mathf.Max(_blocks.StuckGap(s), _blocks.Cover(s))), MenuRows.Black);   // the ground down to the next row too (T-0887)
                int tag = _blocks.BandTag(s);
                MenuRows.PaintBand(new Rect(x, by + _blocks.StuckGap(s), _colW, MenuRows.BandH), tag < 0 ? HoldHead : _kHeads[tag], -1, false);
            }
        }

        private GUIContent CutLabel(int i, float room)
        {
            if (_kCut[i] != null && Mathf.Abs(_kCutRoom[i] - room) < 0.5f) return _kCut[i];
            _kCutRoom[i] = room;
            // TextCut.Ellipsis's walk, without a closure (old Mono)
            string text = _kLabel[i].text;
            if (MenuRows.Width(_kLabel[i], MenuRows.DenseLabelSize, false) <= room) return _kCut[i] = _kLabel[i];
            GUIContent probe = new GUIContent(text);
            int len = text.Length;
            while (len > 1)
            {
                probe.text = text.Substring(0, len).TrimEnd() + "...";
                if (MenuRows.Width(probe, MenuRows.DenseLabelSize, false) <= room) break;
                len--;
            }
            return _kCut[i] = probe;
        }

        private float DrawKeyGroup(float x, float y, float w, int group, HotkeyMap map)
        {
            bool any = false;
            for (int i = 0; i < _kBind.Length; i++) if (_kGroup[i] == group) { any = true; break; }
            if (!any) return y;
            int band;
            y = DrawBandHead(x, y, w, _kHeads[group], group, out band);
            float bandX = x, bandW = w;   // the rows sit BandPad inside the band's extent (T-0882)
            x += MenuRows.BandPad; w -= MenuRows.BandPad * 2f;
            for (int o = 0; o < _kOrder.Length; o++)
            {
                int i = _kOrder[o];
                if (_kGroup[i] != group) continue;
                HotkeyMap.Binding b = _kBind[i];
                if (_showScroll && Ctx.Lit.RevealWaits(b.Id)) { _showTop = y + _off; _showX = x; }
                if (!KeyRowShown(x, y)) { y += RowH; continue; }
                MenuRows.RowLine(x, y, w);
                bool waiting = map.AwaitingRebind == b;
                bool clash = i < _kClash.Length && _kClash[i];
                bool changed = !b.IsDefault;
                Rect row = new Rect(x, y, w - SlotW, RowH);
                Rect slot = new Rect(x + w - SlotW, y, SlotW, RowH);
                bool hot = MenuRows.Hot(row);
                // A key cap elsewhere opened KEYS at this row (ShowKey): scrolled into view, lit a
                // moment (I-0176) with the menu's one light (Core/LitRow, T-0784).
                LitRow.Band(new Rect(bandX, y, bandW, RowH), Ctx.Lit.Alpha(b.Id, Time.unscaledTime));
                Color label = waiting ? MenuRows.Yellow : clash ? MenuRows.Red : hot ? MenuRows.Hover : MenuRows.White;
                Color key = waiting ? MenuRows.Yellow : clash ? MenuRows.Red : hot ? MenuRows.Hover : MenuRows.White;   // a changed key is told by its reset mark
                // Right-aligned and wide enough for a pair ("Right Ctrl + Keypad Enter", T-0777).
                Rect keyR = new Rect(x + w - KeyEnd - 252f, y, 252f, RowH);   // ends where the mock's 34 px .slot starts (712)
                // The label stops before its key (T-0808): cut with "..." to the room the key leaves.
                float keyW = waiting ? MenuRows.Width(WaitLabel(DotsText), MenuRows.ValueSize, true)
                           : b.Key == KeyCode.None ? 12f : MenuRows.Width(KeyLabel(b), MenuRows.ValueSize, true);
                float room = KeyPage.LabelRoom(w, KeyEnd, keyW, LabelGap);
                MenuRows.Text(new Rect(x, y, room, RowH), CutLabel(i, room), MenuRows.DenseLabelSize, TextAnchor.MiddleLeft, label, false);
                if (waiting) MenuRows.Text(keyR, WaitLabel(DotsText), MenuRows.ValueSize, TextAnchor.MiddleRight, key, true);
                else if (b.Key == KeyCode.None) MenuRows.Fill(new Rect(keyR.xMax - 12f, y + RowH * 0.5f, 12f, MenuRows.Px), MenuRows.Grey);
                else MenuRows.Text(keyR, KeyLabel(b), MenuRows.ValueSize, TextAnchor.MiddleRight, key, true);
                if (changed && !waiting)
                {
                    bool sh = MenuRows.Hot(slot);
                    Icons.Draw(IconKind.Reset, slot.center.x + 2f, slot.center.y, 12f, sh ? MenuRows.Hover : MenuRows.Grey);
                    if (MenuRows.Click(slot))
                    {
                        b.SetDefault();
                        if (map.AwaitingRebind != null) map.AwaitingRebind = null;
                        Ctx.Log.LogInfo("Settings: key '" + b.Description + "' reset to " + DefaultName(b) + ".");
                    }
                }
                // A waiting mode row takes a left / right click on itself as its key (I-0175).
                if (waiting && ClickBindsMouse(map, b, row)) { y += RowH; continue; }
                if (MenuRows.Click(row))
                {
                    if (_edit != EditNone) CommitEdit();
                    map.AwaitingRebind = waiting ? null : b;
                }
                y += RowH;
            }
            _blocks.EndBand(band, y + _off);
            return y;
        }

        // --- a key named on another page (T-0776; ui-pass *Keys are bound in one place*) ---
        // A key is rebound only here. Another page that names a key (PAINT, Freecam on Views)
        // shows it as a cap that follows the bind; clicking the cap opens KEYS at its row.

        private static readonly GUIContent NoKeyCap = new GUIContent("\u2014");
        private bool _showScroll;
        private float _showTop = -1f, _showX;

        /// Opens Settings > KEYS with the row of this bind scrolled into view and lit a moment.
        public void ShowKey(string id)
        {
            HotkeyMap map = Host.Hotkeys;
            if (map.AwaitingRebind != null && ListOf(map.AwaitingRebind.Id) == 0) map.AwaitingRebind = null;
            if (_edit != EditNone) CommitEdit();
            _page = SettingsPages.Keys;
            _showTop = -1f;
            Ctx.Lit.Light(id, Time.unscaledTime);
            _showScroll = true;
            OpenMyTab();
            Ctx.Log.LogInfo("Settings: KEYS opened at '" + id + "' from a key cap.");
        }

        /// Turns to `page` as a click on its name does: its top, a rebind waiting on another page
        /// dropped, a typed value committed.
        private void OpenPage(int page, HotkeyMap map)
        {
            _page = page;
            _blocks.First = 0;
            if (map != null && map.AwaitingRebind != null && ListOf(map.AwaitingRebind.Id) == 0) map.AwaitingRebind = null;
            if (_edit != EditNone) CommitEdit();
        }

        // --- the search menu (T-0958): one row per declared setting on a Settings page -----------

        private sealed class SearchGo
        {
            public SettingsModule M;
            public MainWindowModule W;
            public int Page;
            public string Row;
            public void Go()
            {
                M.ShowTarget(Page, Row);
                if (W != null) W.OpenAt(M);
            }
        }

        /// Which page names show now (a page with no rows, or its feature off, has none).
        private void PagesOn()
        {
            _pageOn[SettingsPages.Keys] = true;
            _pageOn[SettingsPages.Controls] = _controls != null;
            _pageOn[SettingsPages.General] = true;
            _pageOn[SettingsPages.Paint] = Ctx.Settings.HasRows(SettingsPages.Paint) && Host.FeatureShown(Data.Feature.Paint);
            _pageOn[SettingsPages.Deaths] = Ctx.Settings.HasRows(SettingsPages.Deaths);
            _pageOn[SettingsPages.Game] = Ctx.Settings.HasRows(SettingsPages.Game) && Host.FeatureShown(Data.Feature.Game);
        }

        /// True when the search menu lists `st` as its own row: a labelled row its Settings page
        /// draws now (feature, Shown test and page all on), so Enter can light it. Views, Edit HUD
        /// and Practice EDIT rows are not Settings pages: their config entries keep the plain rows.
        public bool OffersSearchRow(Setting st)
        {
            if (!OnSettingsPage(st) || string.IsNullOrEmpty(st.Def.Label)) return false;
            PagesOn();   // the menu is built while Settings may be closed
            return _pageOn[st.Def.Group.Page] && Ctx.Settings.IsShown(st);
        }

        /// True when `st` is a row of a Settings page (KEYS..GAME): its config entries have no
        /// plain search row of their own, shown or not (a hidden row is hidden for a reason).
        public bool OnSettingsPage(Setting st)
        {
            int page = st != null ? st.Def.Group.Page : -1;
            return page >= 0 && page < SettingsPages.Titles.Length && page < _pageOn.Length;
        }

        /// Enter on a setting's row opens its Settings page with the row lit, as a notice's key
        /// does (ShowTarget); its words are the label, the page and the group.
        public override void AddSearchEntries(SearchIndex index)
        {
            SettingsRegistry reg = Ctx.Settings;
            MainWindowModule win = Host.Find<MainWindowModule>();
            for (int i = 0; i < reg.SettingCount; i++)
            {
                Setting st = reg.SettingAt(i);
                if (!OffersSearchRow(st)) continue;
                int page = st.Def.Group.Page;
                string title = SettingsPages.Titles[page];
                string label = st.Def.Kind == SettingKind.Tick ? st.Def.Label + ": " + reg.ValueText(st) : st.Def.Label;
                SearchGo go = new SearchGo { M = this, W = win, Page = page, Row = st.Def.Id };
                // a SETTING row as the config entries' were; Enter runs `go` (MainWindowModule.Act)
                index.Add(label, SearchLabels.SettingWords(title, st.Def.Group.Heading), SearchLabels.KindSetting, (System.Action)go.Go,
                          "Settings > " + title + (st.Def.Group.Heading != null ? " > " + st.Def.Group.Heading : ""));
            }
        }

        /// A notice's key opens Settings at a setting (T-0784): its page, the row lit a moment
        /// and brought into view by the row's own draw (Core/LitRow.Mark).
        public override void ShowTarget(int page, string row)
        {
            if (page < 0) page = Ctx.Settings.PageOf(row);   // a declared setting knows its own page (T-0954)
            if (page < 0 || page >= _pageOn.Length) return;
            OpenPage(page, Host.Hotkeys);   // the page's top, as a click on its name does
            _showScroll = false;
            if (!string.IsNullOrEmpty(row)) Ctx.Lit.Light(row, Time.unscaledTime);
        }

        /// A bind's key as a cap ending at `right`, centred on `cy`: a reference that follows the
        /// bind (a dash when unbound); a click opens KEYS at its row. Returns the cap's width,
        /// 0 when the bind is not loaded.
        /// The width DrawKeyCap takes for `id` (0 when the bind is not loaded): a cap placed from the left.
        public float KeyCapWidth(string id)
        {
            HotkeyMap.Binding b = Host.Hotkeys.Find(id);
            if (b == null) return 0f;
            return MenuRows.Width(b.Key == KeyCode.None ? NoKeyCap : KeyLabel(b), 12, false) + 12f;
        }

        public float DrawKeyCap(float right, float cy, string id) { return DrawKeyCap(right, cy, id, MenuRows.White); }

        /// The cap in `rest` colour (the hover still lights it): a cap that only says a key (grey at the title).
        public float DrawKeyCap(float right, float cy, string id, Color rest)
        {
            HotkeyMap.Binding b = Host.Hotkeys.Find(id);
            if (b == null) return 0f;
            GUIContent key = b.Key == KeyCode.None ? NoKeyCap : KeyLabel(b);
            // The cap's text at the row's size less one (I-0178; mock T-0712-settings: 12 on a row's 13).
            const int CapSize = 12;
            float w = MenuRows.Width(key, CapSize, false) + 12f;
            Rect r = new Rect(right - w, cy - 9f, w, 18f);
            bool hot = MenuRows.Hot(r);
            MenuRows.KeyCap(r.x, cy, key, hot ? MenuRows.Hover : rest, CapSize);
            if (MenuRows.Click(r)) ShowKey(id);
            return w;
        }

        // The hold guard (T-0516): any number; the slider reaches 2 s / 120 s, a typed number goes past.
        // The kit's number row (a hairline slider, the number typed in place, no unit); the slider's
        // drag is the kit's, one write when it is let go.
        private readonly GUIContent[] _numText = { new GUIContent(""), new GUIContent("") };
        private readonly float[] _numFor = { float.NaN, float.NaN };
        private readonly string[] _numTyped = new string[2];

        private float DrawHoldGroup(float x, float y, float w, HotkeyMap map)
        {
            if (map.HoldAfterSeconds == null || map.HoldSeconds == null) return y;
            int band;
            y = DrawBandHead(x, y, w, HoldHead, -1, out band);
            y = KeyRowShown(x, y) ? DrawNumberRow(x, y, w, HoldForText, map.HoldSeconds, EditHold, HoldNumbers.HoldSlider, HoldNumbers.HoldStep, "hold length") : y + RowH;
            y = KeyRowShown(x, y) ? DrawNumberRow(x, y, w, MenuRows.Width(HoldAfterText, MenuRows.DenseLabelSize, false) + HoldSliderRoom <= w ? HoldAfterText : HoldAfterShort, map.HoldAfterSeconds, EditAfter, HoldNumbers.AfterSlider, HoldNumbers.AfterStep, "start after") : y + RowH;
            _blocks.EndBand(band, y + _off);
            return y;
        }

        private float DrawNumberRow(float x, float y, float w, GUIContent label, ConfigEntry<float> entry, int kind, float reach, float step, string what)
        {
            int id = BarId + kind;
            bool dragging = MenuRows.Dragging(id);
            float value = dragging ? HoldNumbers.Snap(MenuRows.DragFraction * reach, step) : entry.Value;
            bool typing = _edit == kind;
            // the text is built when the value (or the typed text) changes, not per draw
            int slotI = kind == EditHold ? 0 : 1;
            GUIContent numC = _numText[slotI];
            if (typing) { if (!ReferenceEquals(_numTyped[slotI], _editText)) { _numTyped[slotI] = _editText; numC.text = _editText; _numFor[slotI] = float.NaN; } }
            else if (_numFor[slotI] != value || _numTyped[slotI] != null) { _numFor[slotI] = value; _numTyped[slotI] = null; numC.text = HoldNumbers.Format(value); }

            float ry = y, at;
            int hit = MenuRows.Number(x, ref ry, w - SlotW, MenuRows.PageDense, id, label, HoldNumbers.Fraction(value, reach), numC, typing, false, typing && HoldNumbers.Bad(_editText), out at);
            if (hit == MenuRows.NumClick) BeginEdit(kind, HoldNumbers.Format(entry.Value));   // what is typed replaces the number; Enter on nothing keeps it
            else if (hit == MenuRows.NumDrag && _edit != EditNone) CommitEdit();
            else if (hit == MenuRows.NumDrop) SetHold(entry, HoldNumbers.Snap(at * reach, step), what);   // one write per drag (gotcha 60)

            // changed from its default: the reset mark in its own slot, as a key's
            float def = entry.DefaultValue is float ? (float)entry.DefaultValue : entry.Value;
            if (entry.Value != def && !dragging && !typing)
            {
                Rect slot = new Rect(x + w - MenuRows.BandPad - SlotW, y, SlotW, RowH);
                Icons.Draw(IconKind.Reset, slot.center.x + 2f, slot.center.y, 12f, MenuRows.Hot(slot) ? MenuRows.Hover : MenuRows.Grey);
                if (MenuRows.Click(slot)) SetHold(entry, def, what);
            }
            return y + RowH;
        }

        private void SetHold(ConfigEntry<float> entry, float v, string what)
        {
            if (entry.Value == v) return;
            entry.Value = v;
            Ctx.Log.LogInfo("Settings: hold to restart " + what + " set to " + HoldGuard.Seconds(v) + ".");
        }

        // --- GENERAL ---

        private static readonly GUIContent NameText = new GUIContent("Name");
        private static readonly GUIContent RunsSiteText = new GUIContent("Runs on the website");
        private static readonly GUIContent OpenText = new GUIContent("OPEN");
        private static readonly GUIContent SrcSourceText = new GUIContent("SPEEDRUN.COM");
        private readonly GUIContent _linkedShown = new GUIContent("");
        private static readonly GUIContent DeleteText = new GUIContent("DELETE");
        private readonly GUIContent _nameShown = new GUIContent("");
        private readonly GUIContent _note = new GUIContent("");

        // GENERAL is the registry's page (T-0954): every group and row is declared by its module
        // (SettingGroups in Data/SettingCatalog.cs for the groups); this module declares RUNNER,
        // which is its own UI, and opens the box of the upload module's DELETE row (LookUp).
        private float DrawGeneralPage(float y, float w)
        {
            return Ctx.Settings.DrawPage(SettingsPages.General, y, w);
        }

        private void DeclareSettings(SettingsRegistry settings)
        {
            settings.Part(this, SettingGroups.Runner, 10, "general.runner", DrawRunner);
        }

        // RUNNER, the mock's GENERAL (T-0750): linked to speedrun.com, the name is that account's, not typed; not
        // linked, the name is typed. OPEN signs the browser in, linked or not (T-1343): a runner's own private runs
        // open on the website only signed in. The link is made by pasting the speedrun.com key in
        // the SPEEDRUN.COM band (T-1010, option B: the website step and its SIGN IN row are gone).
        private float DrawRunner(float x, float y, float cw)
        {
            LookUp();
            string linked = _upload != null ? _upload.LinkedName : "";
            if (_upload != null) _upload.WantLink();
            if (linked.Length > 0)
            {
                if (_edit == EditName) CancelEdit();
                if (_linkedShown.text != linked) _linkedShown.text = linked;
                MenuRows.SourcedRow(x, ref y, cw, MenuRows.PageRow, NameText, SrcSourceText, _linkedShown);
                y = DrawOpenSiteRow(x, y, cw);
            }
            else
            {
                if (_timer != null) y = DrawNameRow(x, y, cw);
                // Only once something was sent: before that the website knows no install to sign in as.
                if (_upload != null && _upload.HasAccount) y = DrawOpenSiteRow(x, y, cw);
            }
            return y;
        }

        private float DrawOpenSiteRow(float x, float y, float w)
        {
            if (MenuRows.ActionRow(x, ref y, w, MenuRows.PageRow, RunsSiteText, OpenText, _upload.CanSignIn)) _upload.SignInOnSite();
            return Note(x, y, w, _upload.SignInStatus);
        }

        // The name at the right with no box, clicked to type in place; the yellow caret follows it.
        private float DrawNameRow(float x, float y, float w)
        {
            bool typing = _edit == EditName;
            string name = typing ? _editText : (_timer.RunnerNameShown ?? "");
            if (_nameShown.text != name) _nameShown.text = name;
            if (MenuRows.ValueRow(x, ref y, w, MenuRows.PageRow, NameText, _nameShown, typing, false, true) && !typing)
                BeginEdit(EditName, _timer.RunnerNameShown ?? "");
            return y;
        }

        // A grey line under a row (a result, a queue), only when there is one.
        private float Note(float x, float y, float w, string text)
        {
            if (string.IsNullOrEmpty(text)) return y;
            if (_note.text != text) _note.text = text;
            return y + UiText.DrawDim(x + MenuRows.BandPad, y + 2f, w - MenuRows.BandPad * 2f, _note) + 6f;   // under a row: the rows' edges (T-0882)
        }

        // --- Delete my runs: a box, the phrase typed before DELETE works ---

        private static readonly GUIContent DeleteTitle = new GUIContent("Delete the runs from the website?");
        private static readonly GUIContent DeleteBody = new GUIContent("All runs and attempts sent from here. No undo.");
        private static readonly GUIContent DeleteType = new GUIContent("Type: " + DeletePhrase.Text);
        private static readonly GUIContent EnterText = new GUIContent("ENTER");
        private static readonly GUIContent BackText = new GUIContent("BACK");
        private readonly GUIContent _phraseShown = new GUIContent("");

        private void OpenDelete()
        {
            if (_edit != EditNone) CommitEdit();
            _deleteOpen = true;
            BeginEdit(EditPhrase, "");
            Ctx.Log.LogInfo("Settings: delete my runs box opened.");
        }

        private void CloseDelete()
        {
            _deleteOpen = false;
            _caret.Cancel();
            Ctx.Log.LogInfo("Settings: delete my runs box closed, nothing deleted.");
        }

        private void DeleteNow()
        {
            if (!DeletePhrase.Matches(_editText) || _upload == null || !_upload.CanDelete) return;
            _deleteOpen = false;
            _caret.Cancel();
            _upload.DeleteMyData();   // logs itself
        }

        private void DrawDeleteBox(float w, float h)
        {
            MenuRows.Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.6f));
            float bw = Mathf.Min(560f, w - 20f), pad = 24f, iw = bw - pad * 2f;
            float textH = WinPx.CalcHeight(MenuRows.Wrap(13), DeleteBody, iw);
            float rh = MenuRows.RowH;
            float bh = pad + 30f + 10f + textH + 16f + rh + 24f + 26f + pad;
            Rect box = new Rect(Mathf.Floor((w - bw) * 0.5f), Mathf.Floor(Mathf.Max(BodyTop, (h - bh) * 0.4f)), bw, bh);
            MenuRows.Fill(box, MenuRows.BoxBg);
            MenuRows.Frame(box, MenuRows.BoxEdge);
            // the box takes every click inside it; outside, nothing under it reacts (GUI.enabled was off)
            float x = box.x + pad, y = box.y + pad;
            MenuRows.Text(new Rect(x, y, iw, 30f), DeleteTitle, 17, TextAnchor.MiddleLeft, MenuRows.White, false);
            y += 40f;
            Color dim = MenuRows.Dim;
            Color was = GUI.color;
            GUI.color = new Color(dim.r, dim.g, dim.b, dim.a * was.a);
            WinPx.Label(new Rect(x, y, iw, textH), DeleteBody, MenuRows.Wrap(13));
            GUI.color = was;
            y += textH + 16f;

            // the phrase is typed on the row's value: no box, the yellow caret after it
            if (_phraseShown.text != _editText) _phraseShown.text = _editText;
            MenuRows.RowLine(x, y, iw);
            MenuRows.Text(new Rect(x, y, iw * 0.5f, rh), DeleteType, MenuRows.LabelSize, TextAnchor.MiddleLeft, MenuRows.Grey, false);
            MenuRows.Value(new Rect(x + iw * 0.5f, y, iw * 0.5f - MenuRows.Inset, rh), _phraseShown, MenuRows.LabelSize, true, false);
            y += rh + 24f;

            // ESC BACK at the left, ENTER DELETE at the right: grey until the phrase is typed, then red
            if (MenuRows.EscWord(x, y + 13f, BackText, 15)) { CloseDelete(); return; }

            bool ready = DeletePhrase.Matches(_editText) && _upload != null && _upload.CanDelete;
            float ew = MenuRows.Width(EnterText, MenuRows.CapSize, false) + 12f, dw = MenuRows.Width(DeleteText, 15, false);
            Rect del = new Rect(x + iw - ew - 12f - dw - 2f, y, ew + 12f + dw + 2f, 26f);
            bool dh = ready && MenuRows.Hot(del);
            Color dt = !ready ? new Color(1f, 1f, 1f, 0.3f) : dh ? MenuRows.Hover : MenuRows.Red;
            MenuRows.KeyCap(del.x, y + 13f, EnterText, dt, MenuRows.CapSize);
            MenuRows.Text(new Rect(del.x + ew + 12f, y, dw + 2f, 26f), DeleteText, 15, TextAnchor.MiddleLeft, dt, false);
            if (ready && MenuRows.Click(del)) { DeleteNow(); return; }
            // a click in the box that hits nothing is the box's
            Event e = Event.current;
            if (e != null && e.type == EventType.MouseDown && box.Contains(WinPx.Mouse)) e.Use();
        }

        // --- a removal asks first: one box for every page (T-0781; mock T-0712-practice-settings
        // clear: "CLEAR asks in the same box as every other removal") ---

        private readonly ConfirmBox _ask = new ConfirmBox();
        private bool _askOpen { get { return _ask.Open; } }

        /// Asks before a removal: the question, what goes (grey), ESC BACK at the left and
        /// ENTER + `action` at the right in yellow; Enter or a click on it calls `yes`.
        public void Ask(string title, string what, string action, System.Action yes)
        {
            if (_ask.Open)
            {
                Ctx.Log.LogInfo("Settings: asked '" + title + "' while '" + _ask.Title + "' is open, ignored.");
                return;
            }
            if (_edit != EditNone) CommitEdit();
            MenuRows.CancelTyping();
            _ask.OnBack = CloseAsk;
            _ask.Show(title, what, action, yes);
            Ctx.Log.LogInfo("Settings: asked '" + title + "' (" + what + ").");
        }

        private void CloseAsk()
        {
            string title = _ask.Title;
            if (_ask.Back()) Ctx.Log.LogInfo("Settings: '" + title + "' answered BACK, nothing removed.");
        }

        private void AskKeys() { _ask.Keys(); }   // ENTER runs `yes`, which logs itself
    }
}
