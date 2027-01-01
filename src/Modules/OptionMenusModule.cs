using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The game's option menus in the overlay's form (T-0588, T-0780;
    // decisions.md *Game menu < > settings become dropdowns*, docs/ui-pass.md
    // *The closing review* rounds 9-12, docs/mocks/T-0588.html rev 6).
    // Game/OptionMenus finds the rows, switches off the game's box, value
    // text and arrows of each row this draws, and opens one on a press.
    // This draws:
    //   - FOREST OVERLAY and the version top left, where the overlay menu has
    //     them;
    //   - each < > row with no box: a two-choice row as its two words in the
    //     arrows' order, the pick white and underlined in yellow (a click
    //     flips it); a longer list as its value and one thin chevron; values
    //     and chevrons 8 units off the row's right edge;
    //   - the open list in place under its row (Core/Dropdown.Draw, the one
    //     list form: 8 rows, typing on the value (not on the tint list, T-0997), one row per wheel step, the
    //     flat bar); the game's rows cannot move down, so the list lies over
    //     them on the menu's black; a list that would run off the screen's
    //     bottom opens upward (Dropdown.CoverBottom, I-0207);
    //   - a row lit in the hover yellow under the pointer or the keys / pad
    //     (I-0208); a click anywhere on the lit row acts.
    //   - the game's 11 slider rows (T-0996) in our slider style: the game's
    //     slider stays the input; its track, fill, ticks, number and box are
    //     off, ours is a grey hairline, a thumb and the typed
    //     number (no unit) over the game's bar; a small default mark on the
    //     two brightness rows and Contrast (GameSliders.ShowDefaultMark).
    //   - one MOUSE SENSITIVITY row for the game's X and Y (T-2841; author,
    //     2026-12-31, docs/mocks/mouse-sensitivity.html): Y follows X and a
    //     SEPARATE X AND Y tick row stands in Y's place; ticked (or X and Y
    //     differing when the page comes up) the two rows show and the tick
    //     row stands under them, the rows below moved down
    //     (Game/OptionMenus.Sensitivity). The tick row is the pointer's only:
    //     the keys and a pad step past it. Under it a SENSITIVITY UNIT row
    //     (GAME, CM, IN) and, with a distance picked, a MOUSE DPI row: the
    //     sensitivity rows then read and take the mouse's travel for a full
    //     turn (T-2842, Data/MouseSensitivity); the stored value is the game's.
    // A pick sets the game's own value, exactly as an arrow would. Sets
    // nothing the arrows could not: Core, both files.
    // ------------------------------------------------------------------
    public sealed class OptionMenusModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }
        public override string Id { get { return "optionmenus"; } }
        public override string DisplayName { get { return "Option menus"; } }

        private const int ValueSize = 14;
        private const float ListRowShare = 30f / 37f;   // the mock's choice row (30) to the game's row (37)

        private readonly Dropdown _dd = new Dropdown();
        private int _row = -1;                 // the row whose list is open
        private int _openFrame = -100;
        private string[] _openChoices;         // the game's choices when the list opened
        private DropdownItem[] _items;
        private GUIContent[] _text = new GUIContent[0];
        private string[] _textFor = new string[0];
        private float[] _roomFor = new float[0];
        private GUIContent[][] _words = new GUIContent[0][];   // a two-choice row's words, by game index
        private string[][] _wordsFor = new string[0][];
        private readonly GUIContent _probe = new GUIContent();
        private static readonly GUIContent TitleWord = new GUIContent(Watermark.Word);
        private static readonly GUIContent TitleVersion = new GUIContent("V" + OverlayPlugin.PluginVersion);
        private static readonly GUIContent TitlePractice = new GUIContent(Watermark.Practice);
        private object[] _sOwner = new object[0];     // a slider row's typing identity
        private string[] _sText = new string[0];
        private float[] _sFor = new float[0];
        private int[] _sReads = new int[0];           // what the text was built as (MouseSensitivity.Reads); 0 = the game's number
        private readonly FocusLight _light = new FocusLight();
        private int _lit = FocusLight.Pointer;          // the row or slider the keys / a pad stepped to; else the pointer's
        private static readonly Color BarBack = new Color(0.467f, 0.467f, 0.467f, 1f);
        private float _titleW = -1f, _titleVerW, _titleK = -1f;

        /// The game's option menu is up in the overlay's form, so this module draws the tool's
        /// title where the overlay menu has it and the HUD's own title line stands down for the
        /// frame (T-0801: two titles, one a line lower). Read by Plugin before the HUD draws.
        public static bool OwnsTitle { get { return OptionRows.MenuOwnsTitle(OptionMenus.MenuOpen, OptionMenus.OverlayWindow); } }
        private static readonly Color ListBack = new Color(0.031f, 0.031f, 0.031f, 1f);

        // One mouse sensitivity (T-2841): the tick, and whether the page shows one row now. Decided when the
        // CONTROLS page comes up (values that differ always show apart) and by the tick; while joined, Y follows X.
        private BepInEx.Configuration.ConfigEntry<bool> _separateXY;
        private bool _sensJoined, _sensShown;
        // The sensitivity rows' unit and the mouse's DPI (T-2842): MouseSensitivity.Game / Cm / In; 0 = no DPI typed.
        private BepInEx.Configuration.ConfigEntry<int> _unit, _dpi;
        private static readonly GUIContent UnitLabel = new GUIContent("SENSITIVITY UNIT"), DpiLabel = new GUIContent("MOUSE DPI");
        private static readonly GUIContent[] UnitWords = { new GUIContent("GAME"), new GUIContent("CM"), new GUIContent("IN") };
        private const string DpiUnset = "NONE";
        private readonly object _dpiOwner = new object();
        private string _dpiText = DpiUnset;
        private int _dpiFor = -1;
        private static readonly GUIContent SeparateLabel = new GUIContent("SEPARATE X AND Y");
        // The overlay's row names beside the game's own. Two game tests at 1080: 12 bold stood a little
        // larger and bolder than the game's names, 11 plain a pixel lower (10 against 11) and clearly
        // thinner. So: 11, bold, and a darker white (0.88, a tester's match by eye: the game's text is
        // soft and reads 243 to 244 at most, the same white on our sharp text looks brighter). Fields,
        // not constants, so a tester can try other values live over the bridge.
        private static int NameSize = 11;
        private static bool NameBold = true;
        private static Color NameWhite = new Color(0.88f, 0.88f, 0.88f, 1f);

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _separateXY = ctx.Config.Bind("Controls", "SeparateMouseXY", false,
                "The game's CONTROLS page shows X and Y mouse sensitivity as two rows (ticked there as SEPARATE X AND Y). " +
                "Off: one MOUSE SENSITIVITY row sets both. Two values that differ are always shown apart.");
            _unit = ctx.Config.Bind("Controls", "SensitivityUnit", MouseSensitivity.Game,
                "How CONTROLS shows mouse sensitivity: 0 the game's own number, 1 centimetres of mouse travel for a full turn, " +
                "2 inches (picked there as SENSITIVITY UNIT). The stored sensitivity is the game's either way.");
            _dpi = ctx.Config.Bind("Controls", "MouseDpi", 0,
                "The mouse's DPI, typed on CONTROLS as MOUSE DPI while a distance unit is picked; 0 = not set. " +
                "Only used to show and take the sensitivity as a distance.");
            _dd.Look(ValueSize, 30f);
            OptionMenus.ListIsOpen = ListIsOpen;
            OptionMenus.NumberTyping = SliderTyping;
            OptionMenus.Install(ctx.Log, OverlayPlugin.PluginGuid);
        }

        public override void Shutdown()
        {
            OptionMenus.ListIsOpen = null;
            OptionMenus.NumberTyping = null;
            OptionMenus.Uninstall();
        }

        private bool ListIsOpen() { return _dd.IsOpen || OptionMenus.PendingOpen; }

        // A slider's number is typed now on a shown row of the open menu (T-1038; a typing left behind
        // when F2's window covered the menu does not count, so the window's Esc stays its own).
        private bool SliderTyping()
        {
            if (!OptionMenus.MenuOpen || OptionMenus.OverlayWindow) return false;
            for (int i = 0; i < _sOwner.Length; i++)
                if (_sOwner[i] != null && OptionMenus.SliderShown(i) && MenuRows.TypingText(_sOwner[i]) != null) return true;
            if (_sensShown && MenuRows.TypingText(_dpiOwner) != null) return true;
            return false;
        }

        public override void Tick()
        {
            if (OptionMenus.TakeEsc())
            {
                if (_dd.IsOpen) { Dropdown.CloseAll(); _row = -1; }
                else if (SliderTyping()) MenuRows.CancelTyping();   // the pad's Back (Esc's key event cancels it in OnGUI first)
            }
            // the gamepad on an open list (T-0700); with none, A opens a row in OptionMenus.PressBeforeUi. B is the game's Back (TakeEsc)
            if (OptionMenus.MenuOpen && !OptionMenus.OverlayWindow)
            {
                PadInput.Poll(Ctx.Log);
                PadKey pad = PadInput.Peek;
                if (_dd.IsOpen && pad != PadKey.None && pad != PadKey.Back && Dropdown.PadStep(pad)) PadInput.Take();
            }
            // the menu closed (BACK, a scene change) or the row went: the list goes with it
            if (_dd.IsOpen && (!OptionMenus.MenuOpen || !OptionMenus.Shown(_row) || !OptionRows.SameChoices(OptionMenus.Items(_row), _openChoices))) { Dropdown.CloseAll(); _row = -1; }
            // this page is not the overlay's window, which would hold them: a letter typed in a list or a number fires no hotkey (T-2881)
            if (_dd.IsOpen || SliderTyping()) Host.Hotkeys.HoldTyping();
        }

        public override void DrawScreenAlways()
        {
            OptionMenus.Heartbeat();
            if (!OptionMenus.MenuOpen || OptionMenus.Count == 0 && !OptionMenus.PendingOpen)
            {
                if (_dd.IsOpen) { Dropdown.CloseAll(); _row = -1; }
                if (!OptionMenus.MenuOpen) { _sensShown = false; _sensStill = 0; _dpiOpen = false; return; }   // the next open decides one row or two afresh
            }
            if (OptionMenus.OverlayWindow) return;   // the overlay's own menu is over it

            Event e = Event.current;
            if (e == null) return;
            float k = MenuFrame.Scale(Screen.height);
            WinPx.K = k;
            try
            {
                // the pending row opens on this frame's first event (no Layout comes while the overlay
                // skips its layout pass, T-0698); the pending open also lapses by itself in a frame or two; the press / Enter that asked for it
                // is also an event of this frame, and is not the list's
                if (OptionMenus.PendingOpen) OpenRow(OptionMenus.TakePending(), k);
                bool opening = Time.frameCount == _openFrame;
                if (opening && (e.type == EventType.MouseDown || e.type == EventType.KeyDown)) { e.Use(); return; }
                // Esc ends a typed number (TypedValue reverts it below); the game reads the same Esc a frame later
                // and must not take it as BACK out of Options (T-1038)
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && !_dd.IsOpen && SliderTyping()) OptionMenus.NoteEscClosed();
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && _dd.IsOpen)
                {
                    Dropdown.CloseAll(); _row = -1; OptionMenus.NoteEscClosed(); e.Use();
                    return;
                }
                // the list's clicks, wheel and keys (not on the frame it opened: it has not drawn yet)
                if (_dd.IsOpen && !opening) Dropdown.BeginFrame();
                if (e.type == EventType.Repaint) { DrawTitle(); DrawTape.Begin(); }   // the rows are noted for a run's replay (T-2256); there the title is the watcher's
                if (!OptionMenus.NguiPopupOpen()) DrawRows(k, e);
            }
            finally { DrawTape.End(); WinPx.K = 1f; }
        }

        private void OpenRow(int row, float k)
        {
            if (row < 0) return;
            List<string> choices = OptionMenus.Items(row);
            if (choices == null) return;
            _row = row;
            // the tint list shows the game's own cube per tint, rendered now (T-1030); the words when that fails
            _items = OptionRows.Items(OptionMenus.Name(row), choices, OptionMenus.Swatch(row) ? OptionMenus.TintArt(row) : null);
            _dd.NoFilter = OptionMenus.Swatch(row);   // the tint list is a plain pick list, no typing (author QA #41); other lists keep theirs
            _openChoices = new string[choices.Count];
            choices.CopyTo(_openChoices);
            _dd.SetItems(_items);
            Rect px;
            if (OptionMenus.RowOf(row, out px)) _dd.Look(ValueSize, Mathf.Round(px.height / k * ListRowShare));
            _openFrame = Time.frameCount;
            _dd.Open(OptionMenus.Index(row));   // the row's own pick, not the last row drawn
        }

        private void Picked(int index)
        {
            int row = _row;
            _row = -1;
            OptionMenus.Set(row, index, "list");
        }

        // --- the title, as the overlay menu has it ---

        private void DrawTitle()
        {
            if (_titleW < 0f || _titleK != WinPx.K)
            {
                _titleK = WinPx.K;
                _titleW = MenuRows.Width(TitleWord, 15, false);
                _titleVerW = MenuRows.Width(TitleVersion, 13, false);
            }
            float x = MenuFrame.Margin, y = MenuFrame.TitleTop;
            MenuRows.Text(new Rect(x, y, _titleW + 4f, 18f), TitleWord, 15, TextAnchor.MiddleLeft, MenuRows.White, false);
            MenuRows.Text(new Rect(x + _titleW + 12f, y + 1f, _titleVerW + 4f, 18f), TitleVersion, 13, TextAnchor.MiddleLeft, MenuRows.Grey, false);
            // the HUD's title line stands down here, so the practice file's marker is drawn with this one (rule 12)
            if (PracticePack.Loaded)
                MenuRows.Text(new Rect(x + _titleW + 12f + _titleVerW + 12f, y, 120f, 18f), TitlePractice, 15, TextAnchor.MiddleLeft, MenuRows.Yellow, false);
        }

        // --- the rows: no box, the value at the right ---

        private void DrawRows(float k, Event e)
        {
            int n = OptionMenus.Count;
            if (n > _text.Length)
            {
                _text = new GUIContent[n]; _textFor = new string[n]; _roomFor = new float[n];
                _words = new GUIContent[n][]; _wordsFor = new string[n][];
            }
            bool repaint = e.type == EventType.Repaint;
            bool listOpen = _dd.IsOpen;
            Vector2 m = WinPx.Mouse;
            // the row the keys / a pad stepped to is lit as the pointer lights one, and alone: the hover yellow, no
            // outline (I-0208, T-1970). Read every repaint, a list open or not, so closing one is no step
            if (repaint) _lit = _light.Step(OptionMenus.KeyTarget(), Input.mousePosition.x, Input.mousePosition.y, OptionMenus.PadSteers(), Time.unscaledTime);
            bool pointer = _lit == FocusLight.Pointer;
            for (int i = 0; repaint && i < n; i++)
            {
                Rect px;
                if (!OptionMenus.RowOf(i, out px)) continue;
                OptionMenus.HideGamePieces(i);
                OptionMenus.KeepTitle(i);
                if (listOpen && i == _row) continue;   // drawn last, over the rows below
                Rect r = new Rect(px.x / k, px.y / k, px.width / k, px.height / k);
                Rect box;
                if (!OptionMenus.BoxOf(i, out box)) continue;
                float boxW = box.width / k;
                bool hover = !listOpen && (pointer ? r.Contains(m) : i == _lit);
                int count = OptionMenus.ChoiceCount(i);
                if (OptionMenus.Swatch(i))
                {
                    // the game's cubes stay where they are, their tint raised (T-0710); the chevron at the right
                    OptionMenus.BoostSwatch(i);
                    float side = Dropdown.ChevronFor(r.height);
                    Chevron.Draw(r.xMax - Dropdown.Edge - side * 0.5f, r.y + r.height * 0.5f, side, hover ? MenuRows.Hover : MenuRows.Grey, ChevronDir.Down);
                    continue;
                }
                if (OptionRows.IsFlip(count)) DrawWords(i, r, hover);
                else DrawValue(i, r, boxW, hover, OptionRows.HasCaret(count));
            }
            DrawSliders(k, e, listOpen);
            DrawSensitivityUnit(k, e, listOpen);   // before the tick: a click there moves these rows
            DrawSensitivityTick(k, e, listOpen);
            if (!listOpen || _row < 0) return;
            Rect op;
            if (!OptionMenus.RowOf(_row, out op)) return;
            Rect row = new Rect(op.x / k, op.y / k, op.width / k, op.height / k);
            // the game's rows below cannot move down: the list lies over them on the menu's black; one
            // that would run off the screen's bottom opens upward over the rows above (I-0207)
            _dd.CoverBottom = Screen.height / k;
            float lh = _dd.ListHeight;
            if (repaint && lh > 0f)
            {
                // the list's rows are 30 px to the page's 37, so its edge lands in the middle of a page row: the
                // black reaches that row's own edge, a list row or a slider row (I-1612)
                float lt = _dd.ListTop(row), top = lt, bottom = lt + lh;
                for (int i = 0; i < n; i++)
                {
                    Rect px;
                    if (i == _row || !OptionMenus.RowOf(i, out px)) continue;
                    OptionRows.CoverWhole(px.y / k, px.yMax / k, lt, lt + lh, ref top, ref bottom);
                }
                for (int i = 0; i < OptionMenus.SliderCount; i++)
                {
                    Rect bar, box;
                    if (!OptionMenus.SliderShown(i) || !OptionMenus.SliderBar(i, out bar)) continue;
                    float y0 = bar.y, y1 = bar.yMax;   // the bar is thin: the box (the row's height) when there is one
                    if (OptionMenus.SliderBox(i, out box)) { y0 = Mathf.Min(y0, box.y); y1 = Mathf.Max(y1, box.yMax); }
                    OptionRows.CoverWhole(y0 / k, y1 / k, lt, lt + lh, ref top, ref bottom);
                }
                MenuRows.Fill(new Rect(row.x - 8f, top, row.width + 8f, bottom - top), ListBack);
            }
            int picked = _dd.Draw(row, OptionMenus.Index(_row), "");
            if (picked >= 0) Picked(picked);
            else if (!_dd.IsOpen) _row = -1;
        }

        // The game's slider rows, the menu's own slider (the mock's: no fill, T-0789): our track, thumb, default mark and typed number over the game's bar.
        private void DrawSliders(float k, Event e, bool listOpen)
        {
            int n = OptionMenus.SliderCount;
            if (n > _sOwner.Length)
            {
                _sOwner = new object[n]; _sText = new string[n]; _sFor = new float[n]; _sReads = new int[n];
                for (int j = 0; j < n; j++) _sOwner[j] = new object();
            }
            bool repaint = e.type == EventType.Repaint;
            bool shut = OptionMenus.ShutOut;
            Vector2 m = WinPx.Mouse;
            bool pointer = _lit == FocusLight.Pointer;   // DrawRows read it just before
            // its page went, a list came over it, or the button came up where IMGUI did not see it
            if (_drag >= 0 && (shut || listOpen || !OptionMenus.SliderShown(_drag) || (repaint && !Input.GetMouseButton(0)))) _drag = -1;
            if (repaint || e.isMouse) ReadRows(k);   // a typed number's key events need no places
            int sensX, sensY;
            bool pair = OptionMenus.SensitivityPair(out sensX, out sensY) && OptionMenus.SliderShown(sensX) && OptionMenus.SliderShown(sensY);
            if (repaint) LayOutSensitivity(pair, sensX, sensY);
            for (int i = 0; i < n; i++)
            {
                if (!OptionMenus.SliderShown(i)) continue;
                if (pair && _sensShown && _sensJoined && i == sensY) continue;   // Y follows X; its place is the tick row's
                bool typingHere = MenuRows.TypingText(_sOwner[i]) != null;
                if (shut && !repaint && !typingHere) continue;   // the press flies the freecam (I-0576)
                bool dragging = _drag == i;
                if (!repaint && !typingHere && !dragging && e.type != EventType.MouseDown && e.type != EventType.MouseUp) continue;
                Rect bar;
                if (!OptionMenus.SliderBar(i, out bar)) continue;
                Rect b = new Rect(bar.x / k, bar.y / k, bar.width / k, bar.height / k);
                // the number ends at the column's values' edge, our track before it (I-1534); the box's edge (the bar's
                // own end when the box is narrow) where the column has no other row or the track would be too short
                Rect box;
                bool hasBox = OptionMenus.SliderBox(i, out box);
                float trackR, right;
                GameSliders.Fit(b.x, b.xMax, ValuesRight(b, k), hasBox ? box.xMax / k - Dropdown.Edge : b.xMax + 60f, out trackR, out right);
                bool ours = trackR < b.xMax - 0.5f;   // shorter than the game's bar: the presses are ours
                if (repaint) { OptionMenus.HideSlider(i); if (ours) OptionMenus.ShutGrip(i); else OptionMenus.WidenGrip(i); }
                Rect grip;
                bool onGrip;
                if (ours)
                {
                    float x0, x1, y0, y1;
                    Rect bx = hasBox ? new Rect(box.x / k, box.y / k, box.width / k, box.height / k) : b;
                    GameSliders.Grip(b.x, trackR, b.y, b.yMax, bx.y, bx.yMax, out x0, out x1, out y0, out y1);
                    onGrip = new Rect(x0, y0, x1 - x0, y1 - y0).Contains(m);
                }
                else onGrip = OptionMenus.SliderGrip(i, out grip) && new Rect(grip.x / k, grip.y / k, grip.width / k, grip.height / k).Contains(m);
                GameSliders.Spec spec = OptionMenus.SliderSpec(i);
                Rect t = new Rect(b.x, b.y, trackR - b.x, b.height);   // the track as drawn
                float v = OptionMenus.SliderValue(i);
                float cy = b.y + b.height * 0.5f;
                if (repaint)
                {
                    bool hot = !listOpen && !shut && (dragging || (pointer ? onGrip : i == _lit - OptionMenus.SliderTarget));
                    float px = MenuRows.Px;
                    MenuRows.Fill(new Rect(t.x, cy, t.width, Mathf.Max(px, 1f)), BarBack);
                    MenuRows.Fill(new Rect(t.x + t.width * v - 1f, cy - 5.5f, 2f, 11f), hot ? MenuRows.Hover : MenuRows.White);
                    if (GameSliders.ShowDefaultMark)
                    {
                        float d = OptionMenus.SliderDefault(i);
                        if (!float.IsNaN(d)) MenuRows.Fill(new Rect(t.x + t.width * d - 0.5f, cy + 7f, 1f, 5f), BarBack);
                    }
                }
                // the shorter track's press, after the typed number has seen it (a press ends the typing, T-1294)
                if (!GameSliders.ShowNumber) { if (ours && !repaint) PressSlider(i, e, onGrip && !listOpen && !shut, GameSliders.At(m.x, b.x, trackR)); continue; }
                Rect nr = new Rect(right - GameSliders.NumberW, b.y, GameSliders.NumberW, b.height);
                // the two sensitivity rows read as a distance per turn while a unit and a DPI are picked (T-2842)
                // (not while the unit row has no place: there would be no way back to the game's number)
                float turn = !pair || !_sensShown || !OptionMenus.SensitivityMoved || !MouseSensitivity.AsDistance(_unit.Value, _dpi.Value) ? 0f
                    : i == sensX ? MouseSensitivity.YawSpeed : i == sensY ? MouseSensitivity.PitchSpeed : 0f;
                int reads = MouseSensitivity.Reads(_unit.Value, _dpi.Value, turn);
                // A number being typed was begun as what the row read then. Once the row reads something else
                // (the page decided a few draws after it opened, I-1305), that text is given up: kept, it
                // would be stored as a distance though it was the game's number, with nothing typed.
                if (MouseSensitivity.TypedAsAnother(typingHere, _sText[i] != null, _sReads[i], reads))
                {
                    MenuRows.CancelTyping();
                    typingHere = false;
                    Ctx.Log.LogInfo("OptionMenus: " + spec.Key + " - the number being typed is given up, the row now reads another unit.");
                }
                if (_sFor[i] != v || _sReads[i] != reads || _sText[i] == null)
                {
                    _sFor[i] = v;
                    _sReads[i] = reads;   // the unit, the DPI or the page's decision changed what the number is
                    _sText[i] = turn > 0f ? MouseSensitivity.DistanceText(_unit.Value, _dpi.Value, v, turn) : GameSliders.Text(spec, v);
                }
                string kept;
                float typedTo;
                bool bad = typingHere && (turn > 0f ? !string.IsNullOrEmpty(MenuRows.TypingText(_sOwner[i])) && !MouseSensitivity.TryTyped(_unit.Value, _dpi.Value, turn, MenuRows.TypingText(_sOwner[i]), out typedTo)
                                                    : SliderNumber.Bad(MenuRows.TypingText(_sOwner[i]), spec.Min, spec.Max));
                if (MenuRows.TypedValue(nr, _sOwner[i], _sText[i], ValueSize, listOpen, false, bad, out kept))
                {
                    float nv;
                    // a press on its own bar has just set the slider: that wins over the number half typed (T-1294)
                    if (!(MenuRows.Pressed && onGrip && !shut) && GameSliders.Changed(_sText[i], kept)
                        && (turn > 0f ? MouseSensitivity.TryTyped(_unit.Value, _dpi.Value, turn, kept, out nv) : GameSliders.TryValue(spec, kept, out nv)))
                    {
                        // a typed distance is set exactly: near the slow end 0.1 cm is less than SetSlider's step
                        if (turn <= 0f) OptionMenus.SetSlider(i, nv, "typed");
                        else if (OptionMenus.FollowSlider(i, nv)) Ctx.Log.LogInfo("OptionMenus: " + spec.Key + " -> " + MouseSensitivity.DistanceText(_unit.Value, _dpi.Value, nv, turn) + " " + UnitWords[MouseSensitivity.Unit(_unit.Value)].text + " a full turn at " + _dpi.Value + " DPI, the game's " + GameSliders.Text(spec, nv) + " (typed)");
                    }
                }
                if (ours && !repaint) PressSlider(i, e, onGrip && !listOpen && !shut, GameSliders.At(m.x, b.x, trackR));
            }
        }

        // One row or two (T-2841), each repaint while the page shows.
        private void LayOutSensitivity(bool pair, int x, int y)
        {
            if (!pair) { _sensShown = false; _sensStill = 0; return; }
            float vx = OptionMenus.SliderValue(x), vy = OptionMenus.SliderValue(y);
            if (!_sensShown)
            {
                // the game fills its sliders at the end of the menu's first frame: nothing is decided, hidden or
                // written until both values have stood still for a few draws, else a Y that differs would be
                // read as equal and then follow X when the real values arrive
                _sensStill = MouseSensitivity.Still(_sensStill, _sensX, vx, _sensY, vy);
                _sensX = vx; _sensY = vy;
                if (_sensStill < MouseSensitivity.StillDraws) return;
                // the page came up: values that differ are never hidden behind one row
                _sensShown = true;
                _sensJoined = !MouseSensitivity.Separate(_separateXY.Value, vx, vy);
                _sensX = vx;
            }
            OptionMenus.LayOutSensitivity(_sensJoined, MouseSensitivity.ExtraRows(_unit.Value));
            if (!_sensJoined && !OptionMenus.SensitivityMoved && !MouseSensitivity.Differ(vx, vy))
            {
                // the rows below could not be moved, so the tick row has no place apart: one row stays (the
                // game side has logged why), else the tick would be gone with no way back
                _sensJoined = true;
                if (_separateXY.Value) _separateXY.Value = false;
                OptionMenus.LayOutSensitivity(true, MouseSensitivity.ExtraRows(_unit.Value));
            }
            // Y follows a change of X, whoever made it (a drag, a typed number, the keys); looking at the page
            // writes nothing, so a Y a hair off X (inside MouseSensitivity.Same) keeps its value
            if (_sensJoined && MouseSensitivity.Follows(_sensX, vx)) OptionMenus.FollowSlider(y, vx);
            _sensX = vx;
        }

        private float _sensX, _sensY;   // the values at the last draw
        private int _sensStill;         // draws in a row both stood still, while the page waits to be decided

        // The SENSITIVITY UNIT row (GAME, CM, IN: three words, the pick underlined; author, 2026-12-31) and, while
        // a distance unit is picked, the MOUSE DPI row (T-2842). Under the tick row; label left, value right.
        private void DrawSensitivityUnit(float k, Event e, bool listOpen)
        {
            int x, y;
            Rect px, dpx;
            if (!_sensShown || !OptionMenus.SensitivityPair(out x, out y) || !OptionMenus.SensitivityRow(1, out px)) return;
            Rect r = new Rect(px.x / k, px.y / k, px.width / k, px.height / k);
            bool can = !listOpen && !OptionMenus.ShutOut;
            bool pointer = _lit == FocusLight.Pointer;
            Vector2 m = WinPx.Mouse;
            bool repaint = e.type == EventType.Repaint;
            bool press = e.type == EventType.MouseDown && e.button == 0 && can;
            int unit = MouseSensitivity.Unit(_unit.Value);

            // the DPI row first: a press on a unit word then keeps a DPI half typed, as a click anywhere else does
            if (unit != MouseSensitivity.Game && OptionMenus.SensitivityRow(2, out dpx))
            {
                Rect d = new Rect(dpx.x / k, dpx.y / k, dpx.width / k, dpx.height / k);
                Rect box = new Rect(d.xMax - Dropdown.Edge - DpiW, d.y, DpiW, d.height);
                bool dHover = can && pointer && d.Contains(m);
                if (repaint) MenuRows.Text(new Rect(d.x, d.y, d.width * 0.5f, d.height), DpiLabel, NameSize, TextAnchor.MiddleLeft, dHover ? MenuRows.Hover : NameWhite, NameBold);
                if (_dpiFor != _dpi.Value) { _dpiFor = _dpi.Value; _dpiText = _dpiFor > 0 ? _dpiFor.ToString() : DpiUnset; }
                string typing = MenuRows.TypingText(_dpiOwner), kept;
                int typed;
                // red only for text that is no number: 8 on the way to 800 is not wrong yet
                bool bad = !string.IsNullOrEmpty(typing) && typing != _dpiText && !MouseSensitivity.IsNumber(typing);
                // The whole row starts the typing. Not in the press's own event: TypedValue reads any press
                // as a click elsewhere and would end at once what it had just begun (I-1705), so the
                // press is remembered and the typing begins with the next event that is no press.
                bool onRow = press && d.Contains(m) && !box.Contains(m) && typing == null;
                if (onRow) _dpiOpen = true;
                bool open = _dpiOpen && !MenuRows.Pressed;
                if (open) _dpiOpen = false;
                if (MenuRows.TypedValue(box, _dpiOwner, _dpiText, ValueSize, listOpen || OptionMenus.ShutOut, open, bad, out kept) && GameSliders.Changed(_dpiText, kept))
                {
                    if (MouseSensitivity.TryDpi(kept, out typed))
                    {
                        _dpi.Value = typed;
                        Ctx.Log.LogInfo("OptionMenus: MOUSE DPI -> " + typed + ".");
                    }
                    else if (MouseSensitivity.SaysWhyNot(kept))
                    {
                        Ctx.Notice.Show(NoticeKind.NotDone, "MOUSE DPI NOT SET", DpiRange);
                        Ctx.Log.LogInfo("OptionMenus: MOUSE DPI not set - '" + kept + "' is no DPI (" + DpiRange + ").");
                    }
                }
                if (onRow) { e.Use(); return; }
            }

            // the unit's words: only a word takes the press, so only a word lights
            if (repaint) MenuRows.Text(new Rect(r.x, r.y, r.width * 0.5f, r.height), UnitLabel, NameSize, TextAnchor.MiddleLeft, NameWhite, NameBold);
            float gap = Mathf.Round(ValueSize * 1.2f), right = r.xMax - Dropdown.Edge;
            for (int w = UnitWords.Length - 1; w >= 0; w--)
            {
                float ww = MenuRows.Width(UnitWords[w], ValueSize, true);
                Rect wr = new Rect(right - ww, r.y, ww, r.height);
                Rect hit = new Rect(wr.x - gap * 0.5f, r.y, ww + gap, r.height);
                bool on = w == unit;
                if (repaint)
                {
                    MenuRows.Text(wr, UnitWords[w], ValueSize, TextAnchor.MiddleCenter, on ? MenuRows.White : can && pointer && hit.Contains(m) ? MenuRows.Hover : MenuRows.Grey, true);
                    if (on) MenuRows.Fill(new Rect(wr.x, r.y + r.height * 0.5f + ValueSize * 0.75f, ww, 2f), MenuRows.Yellow);
                }
                else if (press && !on && hit.Contains(m))
                {
                    e.Use();
                    _unit.Value = w;
                    Ctx.Log.LogInfo("OptionMenus: SENSITIVITY UNIT -> " + UnitWords[w].text + (w != MouseSensitivity.Game && !MouseSensitivity.AsDistance(w, _dpi.Value) ? " (no MOUSE DPI typed yet: the game's number stays)" : "") + ".");
                    return;
                }
                right -= ww + gap;
            }
        }

        private bool _dpiOpen;   // a press on the DPI row beside its number waits for the next event
        private static readonly string DpiRange = MouseSensitivity.MinDpi + " to " + MouseSensitivity.MaxDpi;

        private const float DpiW = 70f;

        // The SEPARATE X AND Y row: in Y's place while joined, under Y while apart. Label left, tick right.
        private void DrawSensitivityTick(float k, Event e, bool listOpen)
        {
            int x, y;
            Rect px;
            if (!_sensShown || !OptionMenus.SensitivityPair(out x, out y) || !OptionMenus.SensitivityRow(0, out px)) return;
            Rect r = new Rect(px.x / k, px.y / k, px.width / k, px.height / k);
            bool can = !listOpen && !OptionMenus.ShutOut;
            bool hover = can && _lit == FocusLight.Pointer && r.Contains(WinPx.Mouse);
            if (e.type == EventType.Repaint)
            {
                MenuRows.Text(new Rect(r.x, r.y, r.width - 40f, r.height), SeparateLabel, NameSize, TextAnchor.MiddleLeft, hover ? MenuRows.Hover : NameWhite, NameBold);
                MenuRows.Tick(r.xMax - Dropdown.Edge, r.y + r.height * 0.5f, !_sensJoined, hover);
                return;
            }
            if (e.type != EventType.MouseDown || e.button != 0 || !can || !r.Contains(WinPx.Mouse)) return;
            e.Use();
            if (_sensJoined)
            {
                _sensJoined = false;
                _separateXY.Value = true;
                Ctx.Log.LogInfo("OptionMenus: SEPARATE X AND Y ticked - X and Y sensitivity are two rows.");
            }
            else
            {
                float vx = OptionMenus.SliderValue(x), was = OptionMenus.SliderValue(y);
                GameSliders.Spec spec = OptionMenus.SliderSpec(x);
                OptionMenus.FollowSlider(y, vx);   // while Y's row still shows: stored at once
                _sensJoined = true;
                _sensX = vx;
                _separateXY.Value = false;
                Ctx.Log.LogInfo("OptionMenus: SEPARATE X AND Y unticked - one MOUSE SENSITIVITY row, Y set to X's " + GameSliders.Text(spec, vx) + " (it was " + GameSliders.Text(spec, was) + ").");
            }
        }

        private int _drag = -1;   // the slider row a press on our shorter track holds (I-1534); -1 none

        // A press and drag on a shorter track set the game's slider as its own bar would; true when the event was ours.
        private bool PressSlider(int i, Event e, bool can, float at)
        {
            // rawType: a number being typed may have used the press already (it ends the typing on it)
            if (e.rawType == EventType.MouseDown && e.button == 0 && can && _drag < 0)
            {
                _drag = i;
                OptionMenus.SetSlider(i, at, "pressed", false);
                e.Use();
                return true;
            }
            if (_drag != i) return false;
            if (e.rawType == EventType.MouseDrag) { OptionMenus.SetSlider(i, at, "dragged", false); e.Use(); return true; }
            if (e.rawType == EventType.MouseUp)
            {
                _drag = -1;
                OptionMenus.SetSlider(i, at, "pressed", false);
                GameSliders.Spec spec = OptionMenus.SliderSpec(i);
                if (spec != null) Ctx.Log.LogInfo("OptionMenus: " + spec.Key + " -> " + GameSliders.Text(spec, OptionMenus.SliderValue(i)) + " (pressed on the overlay's track)");
                e.Use();
                return true;
            }
            return false;
        }

        // The values' right edge of the column a slider's bar stands in: the nearest list row (by height) whose
        // box spans the bar's middle, 8 units off its edge as DrawValue / DrawWords end; NaN when there is none.
        private float ValuesRight(Rect bar, float k)
        {
            float mid = bar.x + bar.width * 0.5f, best = float.MaxValue, right = float.NaN;
            for (int j = 0; j < _rowsN; j++)
            {
                if (mid < _rowX0[j] || mid > _rowX1[j]) continue;
                float dy = Mathf.Abs(_rowY[j] - bar.y);
                if (dy < best) { best = dy; right = _rowX1[j] - Dropdown.Edge; }
            }
            return right;
        }

        // The shown list rows' left, right and top in units, read once a draw for ValuesRight.
        private float[] _rowX0 = new float[0], _rowX1 = new float[0], _rowY = new float[0];
        private int _rowsN;

        private void ReadRows(float k)
        {
            int n = OptionMenus.Count;
            if (_rowX0.Length < n) { _rowX0 = new float[n]; _rowX1 = new float[n]; _rowY = new float[n]; }
            _rowsN = 0;
            for (int j = 0; j < n; j++)
            {
                Rect px;
                if (!OptionMenus.RowOf(j, out px)) continue;
                _rowX0[_rowsN] = px.x / k; _rowX1[_rowsN] = px.xMax / k; _rowY[_rowsN] = px.y / k; _rowsN++;
            }
        }

        // A list row: the value right-aligned 8 units off the edge, a thin chevron after it.
        private void DrawValue(int i, Rect r, float boxW, bool hover, bool chevron)
        {
            float side = chevron ? Dropdown.ChevronFor(r.height) : -Dropdown.ChevronGap;
            float right = r.xMax - Dropdown.Edge;
            float valueR = right - side - Dropdown.ChevronGap;
            string v = OptionMenus.Value(i);
            float room = OptionRows.ValueRoom(Mathf.Max(0f, boxW - Dropdown.Edge - side - Dropdown.ChevronGap), r.width, Dropdown.Edge + side + Dropdown.ChevronGap);   // T-0879
            if (!ReferenceEquals(v, _textFor[i]) || _roomFor[i] != room)
            {
                // measured once per value change: a long value ends in "..." inside the old box's width
                _textFor[i] = v;
                _roomFor[i] = room;
                if (_text[i] == null) _text[i] = new GUIContent();
                _text[i].text = TextCut.Ellipsis(OptionRows.DisplayText(OptionMenus.Name(i), OptionMenus.Index(i), v), room, Measure);
            }
            MenuRows.Text(new Rect(valueR - room, r.y, room, r.height), _text[i], ValueSize, TextAnchor.MiddleRight, hover ? MenuRows.Hover : MenuRows.White, true);
            if (chevron) Chevron.Draw(right - side * 0.5f, r.y + r.height * 0.5f, side, hover ? MenuRows.Hover : MenuRows.Grey, ChevronDir.Down);
        }

        // A two-choice row: both words at the right in the arrows' order, the pick white and underlined
        // in yellow, the other grey (lit on hover: a click anywhere on the row flips to it).
        private void DrawWords(int i, Rect r, bool hover)
        {
            List<string> items = OptionMenus.Items(i);
            if (items == null || items.Count != 2) return;
            if (_words[i] == null) { _words[i] = new[] { new GUIContent(), new GUIContent() }; _wordsFor[i] = new string[2]; }
            string name = OptionMenus.Name(i);
            for (int w = 0; w < 2; w++)
            {
                if (ReferenceEquals(items[w], _wordsFor[i][w])) continue;
                _wordsFor[i][w] = items[w];
                _words[i][w].text = OptionRows.DisplayText(name, w, items[w]);
            }
            int picked = OptionMenus.Index(i);
            int first = OptionMenus.FirstWord(i);
            float gap = Mathf.Round(ValueSize * 1.2f);
            float right = r.xMax - Dropdown.Edge;
            for (int s = 1; s >= 0; s--)
            {
                int w = s == 0 ? first : 1 - first;
                GUIContent c = _words[i][w];
                float ww = MenuRows.Width(c, ValueSize, true);
                Rect wr = new Rect(right - ww, r.y, ww, r.height);
                bool on = w == picked;
                MenuRows.Text(wr, c, ValueSize, TextAnchor.MiddleCenter, on ? MenuRows.White : hover ? MenuRows.Hover : MenuRows.Grey, true);
                if (on) MenuRows.Fill(new Rect(wr.x, r.y + r.height * 0.5f + ValueSize * 0.75f, ww, 2f), MenuRows.Yellow);
                right -= ww + gap;
            }
        }

        private float Measure(string t)
        {
            _probe.text = t;
            return MenuRows.Width(_probe, ValueSize, true);
        }
    }
}
