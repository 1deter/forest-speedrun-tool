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
        private int _mouseSlider = -1;                // the slider the mouse picked: the key focus is on it too
        private static readonly Color BarBack = new Color(0.467f, 0.467f, 0.467f, 1f);
        private float _titleW = -1f, _titleVerW, _titleK = -1f;

        /// The game's option menu is up in the overlay's form, so this module draws the tool's
        /// title where the overlay menu has it and the HUD's own title line stands down for the
        /// frame (T-0801: two titles, one a line lower). Read by Plugin before the HUD draws.
        public static bool OwnsTitle { get { return OptionRows.MenuOwnsTitle(OptionMenus.MenuOpen, OptionMenus.OverlayWindow); } }
        private static readonly Color ListBack = new Color(0.031f, 0.031f, 0.031f, 1f);

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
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
        }

        public override void DrawScreenAlways()
        {
            OptionMenus.Heartbeat();
            if (!OptionMenus.MenuOpen || OptionMenus.Count == 0 && !OptionMenus.PendingOpen)
            {
                if (_dd.IsOpen) { Dropdown.CloseAll(); _row = -1; }
                if (!OptionMenus.MenuOpen) return;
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
                if (e.type == EventType.Repaint) DrawTitle();
                if (!OptionMenus.NguiPopupOpen()) DrawRows(k, e);
            }
            finally { WinPx.K = 1f; }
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
            // the row the keys / pad are on is lit as the pointer lights one: the hover yellow, no outline (I-0208)
            int keyRow = repaint && !listOpen ? OptionMenus.KeyRow() : -1;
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
                bool hover = !listOpen && (r.Contains(m) || i == keyRow);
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
            if (!listOpen || _row < 0) return;
            Rect op;
            if (!OptionMenus.RowOf(_row, out op)) return;
            Rect row = new Rect(op.x / k, op.y / k, op.width / k, op.height / k);
            // the game's rows below cannot move down: the list lies over them on the menu's black; one
            // that would run off the screen's bottom opens upward over the rows above (I-0207)
            _dd.CoverBottom = Screen.height / k;
            float lh = _dd.ListHeight;
            if (repaint && lh > 0f) MenuRows.Fill(new Rect(row.x - 8f, _dd.ListTop(row), row.width + 8f, lh), ListBack);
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
                _sOwner = new object[n]; _sText = new string[n]; _sFor = new float[n];
                for (int j = 0; j < n; j++) _sOwner[j] = new object();
            }
            bool repaint = e.type == EventType.Repaint;
            bool shut = OptionMenus.ShutOut;
            Vector2 m = WinPx.Mouse;
            // the slider the keys / pad are on has its thumb lit, as a < > row its value (I-0208); one the
            // mouse has picked is not: its thumb is lit under the pointer only
            int key = -1;
            if (repaint)
            {
                // read every time, a list open or not: a pick is forgotten only when the focus moved on
                key = OptionMenus.KeySlider();
                if (key != _mouseSlider) _mouseSlider = -1;
                if (key >= 0 && (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))) _mouseSlider = key;
                if (key == _mouseSlider) key = -1;
            }
            for (int i = 0; i < n; i++)
            {
                if (!OptionMenus.SliderShown(i)) continue;
                bool typingHere = MenuRows.TypingText(_sOwner[i]) != null;
                if (shut && !repaint && !typingHere) continue;   // the press flies the freecam (I-0576)
                if (!repaint && !typingHere && e.type != EventType.MouseDown && e.type != EventType.MouseUp) continue;
                Rect bar;
                if (!OptionMenus.SliderBar(i, out bar)) continue;
                if (repaint) { OptionMenus.HideSlider(i); OptionMenus.WidenGrip(i); }
                Rect grip;
                bool onGrip = OptionMenus.SliderGrip(i, out grip) && new Rect(grip.x / k, grip.y / k, grip.width / k, grip.height / k).Contains(m);
                GameSliders.Spec spec = OptionMenus.SliderSpec(i);
                Rect b = new Rect(bar.x / k, bar.y / k, bar.width / k, bar.height / k);
                float v = OptionMenus.SliderValue(i);
                float cy = b.y + b.height * 0.5f;
                if (repaint)
                {
                    bool hot = !listOpen && !shut && (onGrip || i == key);
                    float px = MenuRows.Px;
                    MenuRows.Fill(new Rect(b.x, cy, b.width, Mathf.Max(px, 1f)), BarBack);
                    MenuRows.Fill(new Rect(b.x + b.width * v - 1f, cy - 5.5f, 2f, 11f), hot ? MenuRows.Hover : MenuRows.White);
                    if (GameSliders.ShowDefaultMark)
                    {
                        float d = OptionMenus.SliderDefault(i);
                        if (!float.IsNaN(d)) MenuRows.Fill(new Rect(b.x + b.width * d - 0.5f, cy + 7f, 1f, 5f), BarBack);
                    }
                }
                if (!GameSliders.ShowNumber) continue;
                // the number right of the bar, at the row's right edge (the bar's own end when the box is narrow)
                Rect box;
                float right = OptionMenus.SliderBox(i, out box) ? box.xMax / k - Dropdown.Edge : b.xMax + 60f;
                float left = b.xMax + 8f;
                if (right < left + 36f) right = left + 36f;
                Rect nr = new Rect(right - 44f, b.y, 44f, b.height);
                if (_sFor[i] != v || _sText[i] == null) { _sFor[i] = v; _sText[i] = GameSliders.Text(spec, v); }
                string kept;
                bool bad = typingHere && SliderNumber.Bad(MenuRows.TypingText(_sOwner[i]), spec.Min, spec.Max);
                if (MenuRows.TypedValue(nr, _sOwner[i], _sText[i], ValueSize, listOpen, false, bad, out kept))
                {
                    float nv;
                    // a press on its own bar has just set the slider: that wins over the number half typed (T-1294)
                    if (MenuRows.Pressed && onGrip && !shut) continue;
                    if (GameSliders.Changed(_sText[i], kept) && GameSliders.TryValue(spec, kept, out nv)) OptionMenus.SetSlider(i, nv, "typed");
                }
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
