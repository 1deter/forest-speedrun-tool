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
    // practice file adds PERFORMANCE, LOADS, PAINT (its parts). No HUD page
    // (Edit HUD holds the HUD) and no theme (no themes in 1.0).
    //
    // KEYS: two columns of groups, the key at the right, a line for none; a
    // changed key is yellow with a reset mark in its own slot; a clicked row
    // turns yellow and waits for the press (Esc leaves, Backspace clears);
    // two rows on one key both turn red (it still binds). HOLD TO RESTART OR
    // ABORT: a slider and its number, which is clicked and typed.
    // GENERAL: the runner, everything that sends to the website (one switch
    // for runs and attempts; Delete my runs behind a typed phrase), updates.
    // Words are few: the state is the colour.
    // ------------------------------------------------------------------
    public sealed partial class SettingsModule
    {
        private const float PageRowH = 30f, BodyTop = 46f, RowH = 28f, HeadH = 30f, ColGap = 70f, SlotW = 24f;
        private const int RowSize = 13, HeadSize = 10, PageSize = 17;
        // Two columns from this content width (menu units, 800 high): 16:10 and wider (1136+); 4:3 (about 923) is one
        // column, so the hold rows' labels never run under their slider.
        private const float TwoColumnsFrom = 1000f;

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
        private DeathReloadModule _deaths;
        private bool _looked;

        private void LookUp()
        {
            if (_looked) return;
            _looked = true;
            _controls = Host.Find<GameControlsModule>();
            _timer = Host.Find<RunTimerModule>();
            _upload = Host.Find<RunUploadModule>();
            _problems = Host.Find<ProblemReportModule>();
            _deaths = Host.Find<DeathReloadModule>();
        }

        // --- in-place typing (the name, a hold number, the delete phrase): no text box, so no focus to leave ---
        private const int EditNone = 0, EditName = 1, EditHold = 2, EditAfter = 3, EditPhrase = 4;
        private int _edit;
        private string _editText = "", _editFrom = "";
        private bool _deleteOpen;

        /// Esc's first level: a capture, the delete box or a typed value (MainWindow asks before it goes back).
        public override bool MenuLevelOpen
        {
            get
            {
                HotkeyMap.Binding a = Host != null ? Host.Hotkeys.AwaitingRebind : null;
                return _deleteOpen || _edit != EditNone || (a != null && ListOf(a.Id) == 0)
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
            CancelEdit();
        }

        /// The keys of a capture or a typed value, whatever window has the focus.
        public override void MenuKeysOutsideWindow() { PageKeys(); }

        private void PageKeys()
        {
            HotkeyMap map = Host.Hotkeys;
            if (map.AwaitingRebind != null && ListOf(map.AwaitingRebind.Id) == 0) CaptureKey(map, false, false);
            if (_edit != EditNone) TypeKeys();
        }

        private void TickPages()
        {
            if (_edit != EditNone || _deleteOpen)
            {
                if (!TabShowing) { CancelEdit(); _deleteOpen = false; }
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
            _edit = kind;
            _editFrom = from ?? "";
            _editText = _editFrom;
        }

        private void CancelEdit()
        {
            if (_edit == EditName && _timer != null) _timer.SetRunnerName(_editFrom);
            _edit = EditNone;
        }

        private void CommitEdit()
        {
            int kind = _edit;
            _edit = EditNone;
            HotkeyMap map = Host.Hotkeys;
            float v;
            if (kind == EditName && _timer != null && _editText != _editFrom)
                Ctx.Log.LogInfo("Settings: runner name typed.");
            else if (kind == EditHold && map.HoldSeconds != null && HoldNumbers.TryParse(_editText, HoldNumbers.HoldMax, out v))
                SetHold(map.HoldSeconds, v, "hold length");
            else if (kind == EditAfter && map.HoldAfterSeconds != null && HoldNumbers.TryParse(_editText, HoldNumbers.AfterMax, out v))
                SetHold(map.HoldAfterSeconds, v, "start after");
            else if (kind == EditPhrase) _edit = EditPhrase;   // the box keeps typing until it closes
        }

        private void TypeKeys()
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
            {
                e.Use();
                if (_edit == EditPhrase) DeleteNow();
                else CommitEdit();
                return;
            }
            if (e.keyCode == KeyCode.Escape) { e.Use(); LeaveMenuLevel(); return; }
            if (e.keyCode == KeyCode.Backspace)
            {
                if (_editText.Length > 0) _editText = _editText.Substring(0, _editText.Length - 1);
                Typed();
                e.Use();
                return;
            }
            char c = e.character;
            if (c >= ' ' && c != '\u007f' && _editText.Length < 40)
            {
                _editText += c;
                Typed();
                e.Use();
            }
            else if (e.keyCode != KeyCode.None) e.Use();   // a typed value takes the keyboard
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

            _pageOn[SettingsPages.Keys] = true;
            _pageOn[SettingsPages.Controls] = _controls != null;
            _pageOn[SettingsPages.General] = true;
            _pageOn[SettingsPages.Performance] = Ctx.SettingsParts.Get("settings.perf") != null;
            _pageOn[SettingsPages.Loads] = Ctx.SettingsParts.Get("settings.loads") != null;
            _pageOn[SettingsPages.Paint] = Ctx.SettingsParts.Get("settings.paint") != null;
            _pageOn[SettingsPages.Deaths] = _deaths != null;
            if (!_pageOn[_page]) _page = SettingsPages.Keys;

            bool box = _deleteOpen;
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
                case SettingsPages.Controls: y = _controls.DrawSettings(0f, y, Mathf.Min(w, 900f)) + 6f; break;
                case SettingsPages.Performance: y = Ctx.SettingsParts.Get("settings.perf")(y, Mathf.Min(w, 900f)) + 6f; break;
                case SettingsPages.Loads:
                    y = Ctx.SettingsParts.Get("settings.loads")(y, Mathf.Min(w, 900f));
                    if (_fixes != null) y = _fixes.DrawOptions(12f, y, Mathf.Min(w, 900f) - 24f);
                    y += 6f;
                    break;
                case SettingsPages.Paint: y = Ctx.SettingsParts.Get("settings.paint")(y, Mathf.Min(w, 900f)) + 6f; break;
                case SettingsPages.Deaths: y = _deaths.DrawSettingsPage(y, w) + 6f; break;
            }
            // KEYS ends on a whole row; another page keeps its 8 below
            if (keys)
            {
                DrawStuckBands(w);
                _blocks.Commit(y + _off, body.height, RowH);
            }
            else _frame.Unwatch(y + _off + 8f);
            if (_showScroll && _showTop >= 0f) { _showScroll = false; _blocks.Reveal(_showTop, RowH, _showX); }
            WinPx.EndGroup();
            GUI.enabled = was;

            if (box) DrawDeleteBox(fullW, h);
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
                    _page = i;
                    _blocks.First = 0;
                    if (map.AwaitingRebind != null && ListOf(map.AwaitingRebind.Id) == 0) map.AwaitingRebind = null;
                    if (_edit != EditNone) CommitEdit();
                }
                x += _pageW[i] + 26f;
            }

            if (_page != SettingsPages.Keys) return;
            bool armed = Time.unscaledTime <= _resetKeysArmedUntil;
            GUIContent label = armed ? SureText : ResetAllText;
            float bw = MenuRows.Width(ResetAllText, 12, false) + 28f;
            Rect b = new Rect(w - bw, 2f, bw, PageRowH - 4f);
            bool bh = MenuRows.Hot(b);
            Color tint = bh || armed ? MenuRows.Hover : MenuRows.White;
            MenuRows.Frame(b, bh || armed ? MenuRows.Hover : MenuRows.Faint);
            MenuRows.Text(b, label, 12, TextAnchor.MiddleCenter, tint, false);
            if (MenuRows.Click(b))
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
        private GUIContent[] _kLabel = new GUIContent[0];
        private int[] _kKeys = new int[0];
        private int[] _kModes = new int[0];
        private bool[] _kClash = new bool[0];
        private bool _kPractice;
        private readonly GUIContent[] _kHeads = new GUIContent[KeyPage.Headings.Length];
        private static readonly GUIContent HoldHead = new GUIContent("HOLD TO RESTART OR ABORT");
        private static readonly GUIContent HoldForText = new GUIContent("SECONDS TO HOLD");
        private static readonly GUIContent HoldAfterText = new GUIContent("ONLY ONCE A RUN IS PAST, SECONDS");
        private static readonly GUIContent DotsText = new GUIContent("...");

        // The rows by group, labels and clashes: worked out when the bindings or a key change, not per draw.
        private void SyncKeys(HotkeyMap map)
        {
            IList<HotkeyMap.Binding> binds = map.Bindings;
            bool practice = map.Find("practice.goToSpot") != null;
            if (_kBind.Length != binds.Count || practice != _kPractice)
            {
                _kPractice = practice;
                _kBind = new HotkeyMap.Binding[binds.Count];
                _kGroup = new int[binds.Count];
                _kLabel = new GUIContent[binds.Count];
                _kKeys = new int[binds.Count];
                _kModes = new int[binds.Count];
                for (int i = 0; i < binds.Count; i++)
                {
                    _kModes[i] = binds[i].Mode;
                    _kBind[i] = binds[i];
                    _kGroup[i] = KeyPage.Of(binds[i].Id, practice);
                    _kLabel[i] = new GUIContent(KeyPage.Label(binds[i].Id, binds[i].Description).ToUpperInvariant());
                    _kKeys[i] = -1;
                }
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

        private float _colW, _rightX;

        private float DrawKeysPage(float y, float w, HotkeyMap map)
        {
            _rowsDrawnFrame[0] = Time.frameCount;
            SyncKeys(map);
            bool two = w >= TwoColumnsFrom;
            float colW = two ? Mathf.Floor((w - ColGap) * 0.5f) : w;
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
            return Mathf.Max(ly, ry);
        }

        // A KEYS group's band: one row (an 8 gap, then the heading), recorded so it sticks
        // at the top of its column while its group is in view (T-0775).
        private float DrawBandHead(float x, float y, float w, GUIContent text, int tag, out int band)
        {
            band = _blocks.Band(x, w, y + _off, RowH, tag);
            if (_blocks.Shows(y, RowH)) BandText(x, y, w, text);
            return y + RowH;
        }

        private static void BandText(float x, float y, float w, GUIContent text)
        {
            MenuRows.Text(new Rect(x, y + 8f, w, RowH - 8f), text, HeadSize, TextAnchor.MiddleLeft, MenuRows.Grey, false);
        }

        // A KEYS row: recorded; false when it is cut by the frame or under a stuck band (not drawn, no click).
        private bool KeyRowShown(float x, float y)
        {
            _blocks.Row(y + _off);
            return _blocks.Shows(y, RowH) && !_blocks.Covered(x, y, RowH);
        }

        // The stuck bands, over the rows (an opaque band, so the row under it does not show).
        private void DrawStuckBands(float w)
        {
            for (int c = 0; c < 2; c++)
            {
                float x = c == 0 ? 0f : _rightX;
                if (c == 1 && x <= 0f) break;
                int s = _blocks.Stuck(x);
                if (s < 0) continue;
                float by = _blocks.StuckY(s);
                MenuRows.Fill(new Rect(x, by, _colW, RowH), MenuRows.Black);
                int tag = _blocks.BandTag(s);
                BandText(x, by, _colW, tag < 0 ? HoldHead : _kHeads[tag]);
            }
        }

        private float DrawHeading(float x, float y, float w, GUIContent text)
        {
            Rect tr = new Rect(x, y + 8f, w, HeadH - 8f);
            // a band: it sticks at the top of the page while its group is in view (T-0775); stuck,
            // it is a row high (RowH, as KEYS' bands), so it covers the top row and none of the next
            BlockFrame.Band(new Rect(x, y, w, RowH), new Rect(x, y + 8f, w, RowH - 8f), text, MenuRows.St(HeadSize, TextAnchor.MiddleLeft, false), MenuRows.Grey);
            MenuRows.Text(tr, text, HeadSize, TextAnchor.MiddleLeft, MenuRows.Grey, false);
            return y + HeadH;
        }

        private float DrawKeyGroup(float x, float y, float w, int group, HotkeyMap map)
        {
            bool any = false;
            for (int i = 0; i < _kBind.Length; i++) if (_kGroup[i] == group) { any = true; break; }
            if (!any) return y;
            int band;
            y = DrawBandHead(x, y, w, _kHeads[group], group, out band);
            for (int i = 0; i < _kBind.Length; i++)
            {
                if (_kGroup[i] != group) continue;
                HotkeyMap.Binding b = _kBind[i];
                if (_showId != null && _showScroll && string.Equals(b.Id, _showId)) { _showTop = y + _off; _showX = x; }
                if (!KeyRowShown(x, y)) { y += RowH; continue; }
                MenuRows.RowLine(x, y, w);
                bool waiting = map.AwaitingRebind == b;
                bool clash = i < _kClash.Length && _kClash[i];
                bool changed = !b.IsDefault;
                Rect row = new Rect(x, y, w - SlotW, RowH);
                Rect slot = new Rect(x + w - SlotW, y, SlotW, RowH);
                bool hot = MenuRows.Hot(row);
                // A key cap elsewhere opened KEYS at this row (ShowKey): its label lit yellow a
                // moment (I-0176), scrolled into view.
                bool shown = false;
                if (_showId != null && string.Equals(b.Id, _showId)) shown = Time.unscaledTime < _showUntil;
                Color label = waiting || shown ? MenuRows.Yellow : clash ? MenuRows.Red : hot ? MenuRows.Hover : MenuRows.White;
                Color key = waiting ? MenuRows.Yellow : clash ? MenuRows.Red : changed ? MenuRows.Yellow : hot ? MenuRows.Hover : MenuRows.White;
                MenuRows.Text(new Rect(x, y, w - 140f, RowH), _kLabel[i], RowSize, TextAnchor.MiddleLeft, label, false);
                // Right-aligned and wide enough for a pair ("Right Ctrl + Keypad Enter", T-0777).
                Rect keyR = new Rect(x + w - SlotW - 260f, y, 252f, RowH);
                if (waiting) MenuRows.Text(keyR, WaitLabel(DotsText), RowSize, TextAnchor.MiddleRight, key, true);
                else if (b.Key == KeyCode.None) MenuRows.Fill(new Rect(keyR.xMax - 12f, y + RowH * 0.5f, 12f, MenuRows.Px), MenuRows.Grey);
                else MenuRows.Text(keyR, KeyLabel(b), RowSize, TextAnchor.MiddleRight, key, true);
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

        private const float ShowSeconds = 3f;
        private static readonly GUIContent NoKeyCap = new GUIContent("\u2014");
        private string _showId;
        private float _showUntil;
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
            _showId = id;
            _showUntil = Time.unscaledTime + ShowSeconds;
            _showScroll = true;
            OpenMyTab();
            Ctx.Log.LogInfo("Settings: KEYS opened at '" + id + "' from a key cap.");
        }

        /// A bind's key as a cap ending at `right`, centred on `cy`: a reference that follows the
        /// bind (a dash when unbound); a click opens KEYS at its row. Returns the cap's width,
        /// 0 when the bind is not loaded.
        public float DrawKeyCap(float right, float cy, string id)
        {
            HotkeyMap.Binding b = Host.Hotkeys.Find(id);
            if (b == null) return 0f;
            GUIContent key = b.Key == KeyCode.None ? NoKeyCap : KeyLabel(b);
            // The cap's text at the row's size less one (I-0178; mock T-0712-settings: 12 on a row's 13).
            const int CapSize = 12;
            float w = MenuRows.Width(key, CapSize, false) + 12f;
            Rect r = new Rect(right - w, cy - 9f, w, 18f);
            bool hot = MenuRows.Hot(r);
            MenuRows.KeyCap(r.x, cy, key, hot ? MenuRows.Hover : MenuRows.White, CapSize);
            if (MenuRows.Click(r)) ShowKey(id);
            return w;
        }

        // The hold guard (T-0516): any number; the slider reaches 2 s / 120 s, a typed number goes past.
        private int _dragging;   // 0 none, EditHold, EditAfter
        private float _dragValue;
        private readonly GUIContent[] _numText = { new GUIContent(""), new GUIContent("") };
        private readonly float[] _numFor = { float.NaN, float.NaN };
        private readonly string[] _numTyped = new string[2];

        private float DrawHoldGroup(float x, float y, float w, HotkeyMap map)
        {
            if (map.HoldAfterSeconds == null || map.HoldSeconds == null) return y;
            int band;
            y = DrawBandHead(x, y, w, HoldHead, -1, out band);
            y = KeyRowShown(x, y) ? DrawNumberRow(x, y, w, HoldForText, map.HoldSeconds, EditHold, HoldNumbers.HoldSlider, HoldNumbers.HoldStep, "hold length") : y + RowH;
            y = KeyRowShown(x, y) ? DrawNumberRow(x, y, w, HoldAfterText, map.HoldAfterSeconds, EditAfter, HoldNumbers.AfterSlider, HoldNumbers.AfterStep, "start after") : y + RowH;
            _blocks.EndBand(band, y + _off);
            return y;
        }

        private float DrawNumberRow(float x, float y, float w, GUIContent label, ConfigEntry<float> entry, int kind, float reach, float step, string what)
        {
            MenuRows.RowLine(x, y, w);
            float value = _dragging == kind ? _dragValue : entry.Value;

            // the number: clicked, it is typed in place (yellow while typing, the bar is the caret)
            Rect num = new Rect(x + w - SlotW - 64f, y, 64f, RowH);
            bool typing = _edit == kind;
            // the text is built when the value (or the typed text) changes, not per draw
            int slotI = kind == EditHold ? 0 : 1;
            GUIContent numC = _numText[slotI];
            if (typing) { if (!ReferenceEquals(_numTyped[slotI], _editText)) { _numTyped[slotI] = _editText; numC.text = _editText; _numFor[slotI] = float.NaN; } }
            else if (_numFor[slotI] != value || _numTyped[slotI] != null) { _numFor[slotI] = value; _numTyped[slotI] = null; numC.text = HoldNumbers.Format(value); }
            bool nh = MenuRows.Hot(num);
            MenuRows.Text(new Rect(num.x, y, num.width - (typing ? 6f : 0f), RowH), numC, RowSize, TextAnchor.MiddleRight,
                          typing ? MenuRows.Yellow : nh ? MenuRows.Hover : MenuRows.White, true);
            if (typing) MenuRows.Fill(new Rect(num.xMax - 3f, y + 7f, 2f, RowH - 14f), MenuRows.Yellow);
            if (MenuRows.Click(num) && !typing) BeginEdit(kind, "");   // what is typed replaces the number; Enter on nothing keeps it

            // the slider: a grey track, yellow up to the thumb; the label has what is left of the row
            Rect track = new Rect(num.x - 24f - 150f, y, 150f, RowH);
            MenuRows.Text(new Rect(x, y, Mathf.Max(0f, track.x - x - 12f), RowH), label, RowSize, TextAnchor.MiddleLeft, MenuRows.White, false);
            float f = HoldNumbers.Fraction(value, reach);
            float cy = y + RowH * 0.5f;
            MenuRows.Fill(new Rect(track.x, cy - 1f, track.width, 2f), MenuRows.Faint);
            MenuRows.Fill(new Rect(track.x, cy - 1f, track.width * f, 2f), MenuRows.Yellow);
            MenuRows.Fill(new Rect(track.x + track.width * f - 2f, cy - 7f, 4f, 14f), MenuRows.White);
            Event e = Event.current;
            if (e != null && GUI.enabled)
            {
                Vector2 m = WinPx.Mouse;
                if (e.type == EventType.MouseDown && e.button == 0 && track.Contains(m))
                {
                    if (_edit != EditNone) CommitEdit();
                    _dragging = kind;
                    // a click with no drag sets the value where it lands (the down event carries it)
                    _dragValue = HoldNumbers.Snap(Mathf.Clamp01((m.x - track.x) / track.width) * reach, step);
                    e.Use();
                }
                else if (_dragging == kind && e.type == EventType.MouseDrag)
                {
                    _dragValue = HoldNumbers.Snap(Mathf.Clamp01((m.x - track.x) / track.width) * reach, step);
                    e.Use();
                }
                if (_dragging == kind && e.rawType == EventType.MouseUp)
                {
                    _dragging = 0;
                    SetHold(entry, _dragValue, what);   // one write per drag (gotcha 60)
                }
            }
            // changed from its default: the reset mark in its own slot, as a key's
            float def = entry.DefaultValue is float ? (float)entry.DefaultValue : entry.Value;
            if (entry.Value != def && _dragging != kind && !typing)
            {
                Rect slot = new Rect(x + w - SlotW, y, SlotW, RowH);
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

        private static readonly GUIContent RunnerHead = new GUIContent("RUNNER");
        private static readonly GUIContent NameText = new GUIContent("NAME");
        private static readonly GUIContent MyRunsSiteText = new GUIContent("MY RUNS ON THE WEBSITE");
        private static readonly GUIContent OpenText = new GUIContent("OPEN");
        private static readonly GUIContent SendsHead = new GUIContent("SENDS TO THE WEBSITE");
        private static readonly GUIContent MyRunsText = new GUIContent("MY RUNS");
        private static readonly GUIContent ProblemsText = new GUIContent("PROBLEM REPORTS");
        private static readonly GUIContent HoldBackText = new GUIContent("HOLD BACK MY RUNS");
        // T-0736's note, kept short: what holding back does.
        private const string HoldBackNote = "Still sent, kept off the lists and Discord.";
        private static readonly GUIContent PbsText = new GUIContent("MY PERSONAL BESTS TO DISCORD");
        private static readonly GUIContent DeleteRowText = new GUIContent("DELETE MY RUNS FROM THE WEBSITE");
        private static readonly GUIContent DeleteText = new GUIContent("DELETE");
        private static readonly GUIContent UpdatesHead = new GUIContent("UPDATES");
        private static readonly GUIContent AtStartupText = new GUIContent("CHECK FOR UPDATES AT STARTUP");
        private static readonly GUIContent RefreshText = new GUIContent("REFRESH LISTS AUTOMATICALLY");
        private static readonly GUIContent TestVersionsText = new GUIContent("TEST VERSIONS");
        private readonly GUIContent _nameShown = new GUIContent("");
        private readonly GUIContent _note = new GUIContent("");

        private float DrawGeneralPage(float y, float w)
        {
            float cw = w >= TwoColumnsFrom ? Mathf.Floor((w - ColGap) * 0.5f) : w;
            NetworkSwitches net = Ctx.Network;

            y = DrawHeading(0f, y, cw, RunnerHead);
            if (_timer != null) y = DrawNameRow(y, cw);
            if (_upload != null)
            {
                if (ActionRow(ref y, cw, MyRunsSiteText, OpenText, _upload.CanSignIn)) _upload.SignInOnSite();
                y = Note(y, cw, _upload.SignInStatus);
            }
            y += 10f;

            y = DrawHeading(0f, y, cw, SendsHead);
            if (_upload != null)
            {
                bool on = _upload.SendOn;
                if (TickRow(ref y, cw, MyRunsText, on)) _upload.SetUploads(!on);
                if (on)
                {
                    // what is queued or held, only when there is something to say
                    string st = _upload.StatusContent.text;
                    if (!string.Equals(st, "Website: on")) y = Note(y, cw, st);
                    // hold back: on at once, off on a second click that says how many runs it shows
                    _upload.HoldShown();
                    bool confirming = _upload.HoldConfirming;
                    if (TickRow(ref y, cw, confirming ? _upload.HoldConfirmText : HoldBackText, _upload.HoldBackOn, confirming)) _upload.HoldClicked();
                    y = Note(y, cw, HoldBackNote);
                    y = Note(y, cw, _upload.HoldLine.text);
                }
            }
            if (_problems != null)
            {
                bool on = _problems.SendOn;
                if (TickRow(ref y, cw, ProblemsText, on)) _problems.SetSend(!on);
                string st = _problems.StatusContent.text;
                if (!string.Equals(st, "Problem reports: on") && !string.Equals(st, "Problem reports are off.")) y = Note(y, cw, st);
                y = _problems.DrawOffer(y, cw);
            }
            if (_upload != null)
            {
                bool post = _upload.PostPbs;
                if (TickRow(ref y, cw, PbsText, post)) _upload.PostPbs = !post;   // logs itself
                if (ActionRow(ref y, cw, DeleteRowText, DeleteText, _upload.CanDelete)) OpenDelete();
                y = Note(y, cw, _upload.DeleteStatus);
            }
            y += 10f;

            y = DrawHeading(0f, y, cw, UpdatesHead);
            if (TickRow(ref y, cw, AtStartupText, net.AtStartup.Value))
            {
                net.AtStartup.Value = !net.AtStartup.Value;
                Ctx.Log.LogInfo("Settings: check for updates at startup " + (net.AtStartup.Value ? "on" : "off") + ".");
            }
            if (TickRow(ref y, cw, RefreshText, net.Refresh.Value))
            {
                net.Refresh.Value = !net.Refresh.Value;
                Ctx.Log.LogInfo("Settings: refresh lists automatically " + (net.Refresh.Value ? "on" : "off") + ".");
            }
            if (TickRow(ref y, cw, TestVersionsText, net.TestVersions.Value))
            {
                net.TestVersions.Value = !net.TestVersions.Value;
                Ctx.Log.LogInfo("Settings: test versions " + (net.TestVersions.Value ? "on" : "off") + ".");
            }
            return y;
        }

        // The name at the right, clicked to type in place; it fills from the right, the yellow bar is the caret.
        private float DrawNameRow(float y, float w)
        {
            MenuRows.RowLine(0f, y, w);
            MenuRows.Text(new Rect(0f, y, 200f, RowH), NameText, RowSize, TextAnchor.MiddleLeft, MenuRows.White, false);
            bool typing = _edit == EditName;
            string name = typing ? _editText : (_timer.RunnerNameShown ?? "");
            if (_nameShown.text != name) _nameShown.text = name;
            Rect r = new Rect(w - 320f, y, 320f, RowH);
            bool hot = MenuRows.Hot(r);
            MenuRows.Text(new Rect(r.x, y, r.width - (typing ? 6f : 0f), RowH), _nameShown, 14, TextAnchor.MiddleRight,
                          typing ? MenuRows.White : hot ? MenuRows.Hover : MenuRows.White, true);
            if (typing) MenuRows.Fill(new Rect(r.xMax - 3f, y + 6f, 2f, RowH - 12f), MenuRows.Yellow);
            if (MenuRows.Click(r) && !typing) BeginEdit(EditName, _timer.RunnerNameShown ?? "");
            return y + RowH;
        }

        // A row with a tick at the right; the row is the click. `waiting`: yellow, a second click is wanted.
        private bool TickRow(ref float y, float w, GUIContent label, bool on) { return TickRow(ref y, w, label, on, false); }

        private bool TickRow(ref float y, float w, GUIContent label, bool on, bool waiting)
        {
            Rect r = new Rect(0f, y, w, RowH);
            MenuRows.RowLine(0f, y, w);
            bool hot = MenuRows.Hot(r);
            MenuRows.Text(new Rect(0f, y, w - 30f, RowH), label, RowSize, TextAnchor.MiddleLeft, waiting ? MenuRows.Yellow : hot ? MenuRows.Hover : MenuRows.White, false);
            MenuRows.Tick(w, y + RowH * 0.5f, on, hot);
            y += RowH;
            return MenuRows.Click(r);
        }

        // A row with a word at the right that is clicked (grey and dead while it cannot act).
        private bool ActionRow(ref float y, float w, GUIContent label, GUIContent action, bool can)
        {
            MenuRows.RowLine(0f, y, w);
            MenuRows.Text(new Rect(0f, y, w - 100f, RowH), label, RowSize, TextAnchor.MiddleLeft, MenuRows.White, false);
            float aw = MenuRows.Width(action, RowSize, true) + 4f;
            Rect a = new Rect(w - aw, y, aw, RowH);
            bool hot = can && MenuRows.Hot(a);
            MenuRows.Text(a, action, RowSize, TextAnchor.MiddleRight, !can ? MenuRows.Grey : hot ? MenuRows.Hover : MenuRows.White, true);
            y += RowH;
            return can && MenuRows.Click(a);
        }

        // A grey line under a row (a result, a queue), only when there is one.
        private float Note(float y, float w, string text)
        {
            if (string.IsNullOrEmpty(text)) return y;
            if (_note.text != text) _note.text = text;
            return y + UiText.DrawDim(0f, y + 2f, w, _note) + 6f;
        }

        // --- Delete my runs: a box, the phrase typed before DELETE works ---

        private static readonly GUIContent DeleteTitle = new GUIContent("Delete my runs from the website?");
        private static readonly GUIContent DeleteBody = new GUIContent("Every run and attempt of yours on forest.deter.cloud is removed. This cannot be undone.");
        private static readonly GUIContent DeleteType = new GUIContent("TYPE: " + DeletePhrase.Text.ToUpperInvariant());
        private static readonly GUIContent EscText = new GUIContent("ESC");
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
            _edit = EditNone;
            Ctx.Log.LogInfo("Settings: delete my runs box closed, nothing deleted.");
        }

        private void DeleteNow()
        {
            if (!DeletePhrase.Matches(_editText) || _upload == null || !_upload.CanDelete) return;
            _deleteOpen = false;
            _edit = EditNone;
            _upload.DeleteMyData();   // logs itself
        }

        private void DrawDeleteBox(float w, float h)
        {
            MenuRows.Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.6f));
            float bw = Mathf.Min(560f, w - 20f), pad = 24f, iw = bw - pad * 2f;
            float textH = WinPx.CalcHeight(MenuRows.Wrap(13), DeleteBody, iw);
            float bh = pad + 30f + 10f + textH + 16f + RowH + 24f + 26f + pad;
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

            MenuRows.RowLine(x, y, iw);
            MenuRows.Text(new Rect(x, y, iw * 0.5f, RowH), DeleteType, RowSize, TextAnchor.MiddleLeft, MenuRows.Grey, false);
            if (_phraseShown.text != _editText) _phraseShown.text = _editText;
            MenuRows.Text(new Rect(x + iw * 0.5f, y, iw * 0.5f - 6f, RowH), _phraseShown, 14, TextAnchor.MiddleRight, MenuRows.White, true);
            MenuRows.Fill(new Rect(x + iw - 3f, y + 6f, 2f, RowH - 12f), MenuRows.Yellow);
            y += RowH + 24f;

            // ESC BACK at the left, ENTER DELETE at the right: grey until the phrase is typed, then red
            float kw = MenuRows.Width(EscText, 10, false) + 12f, bwid = MenuRows.Width(BackText, 15, false);
            Rect back = new Rect(x, y, kw + 12f + bwid + 2f, 26f);
            bool bh2 = MenuRows.Hot(back);
            Color bt = bh2 ? MenuRows.Hover : MenuRows.White;
            MenuRows.KeyCap(x, y + 13f, EscText, bt);
            MenuRows.Text(new Rect(x + kw + 12f, y, bwid + 2f, 26f), BackText, 15, TextAnchor.MiddleLeft, bt, false);
            if (MenuRows.Click(back)) { CloseDelete(); return; }

            bool ready = DeletePhrase.Matches(_editText) && _upload != null && _upload.CanDelete;
            float ew = MenuRows.Width(EnterText, 10, false) + 12f, dw = MenuRows.Width(DeleteText, 15, false);
            Rect del = new Rect(x + iw - ew - 12f - dw - 2f, y, ew + 12f + dw + 2f, 26f);
            bool dh = ready && MenuRows.Hot(del);
            Color dt = !ready ? new Color(1f, 1f, 1f, 0.3f) : dh ? MenuRows.Hover : MenuRows.Red;
            MenuRows.KeyCap(del.x, y + 13f, EnterText, dt);
            MenuRows.Text(new Rect(del.x + ew + 12f, y, dw + 2f, 26f), DeleteText, 15, TextAnchor.MiddleLeft, dt, false);
            if (ready && MenuRows.Click(del)) { DeleteNow(); return; }
            // a click in the box that hits nothing is the box's
            Event e = Event.current;
            if (e != null && e.type == EventType.MouseDown && box.Contains(WinPx.Mouse)) e.Use();
        }
    }
}
