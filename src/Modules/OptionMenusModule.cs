using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The game's option menus' < > settings as dropdowns (T-0588;
    // decisions.md *Game menu < > settings become dropdowns*,
    // docs/mocks/T-0588.html rev 3). Game/OptionMenus finds the rows and
    // opens one on a press; this draws each row's dark box with its value
    // centred and a caret where the right arrow was, and the open list
    // over the box (Core/Dropdown, the fullscreen menu's look, a filter
    // line above 6 choices). A pick sets the game's own value, exactly as
    // an arrow would. Sets nothing the arrows could not: Core, both files.
    // ------------------------------------------------------------------
    public sealed class OptionMenusModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }
        public override string Id { get { return "optionmenus"; } }
        public override string DisplayName { get { return "Option menus"; } }

        private readonly Dropdown _dd = new Dropdown();
        private int _row = -1;                 // the row whose list is open
        private int _openFrame = -100;
        private string[] _openChoices;         // the game's choices when the list opened
        private DropdownItem[] _items;
        private GUIContent[] _text = new GUIContent[0];
        private string[] _textFor = new string[0];
        private float[] _roomFor = new float[0];
        private readonly GUIContent _probe = new GUIContent();
        private GUIStyle _value;
        private static Texture2D _white;
        private static readonly Color Dark = new Color(0.047f, 0.047f, 0.047f, 1f);
        private static readonly Color Hover = new Color(1f, 0.93f, 0.55f, 1f);

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _dd.Configure(true);
            _dd.FitScreen = true;
            OptionMenus.ListIsOpen = ListIsOpen;
            OptionMenus.Install(ctx.Log, OverlayPlugin.PluginGuid);
        }

        public override void Shutdown()
        {
            OptionMenus.ListIsOpen = null;
            OptionMenus.Uninstall();
        }

        private bool ListIsOpen() { return _dd.IsOpen || OptionMenus.PendingOpen; }

        public override void Tick()
        {
            if (OptionMenus.TakeEsc() && _dd.IsOpen) { Dropdown.CloseAll(); _row = -1; }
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
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && _dd.IsOpen)
                {
                    Dropdown.CloseAll(); _row = -1; OptionMenus.NoteEscClosed(); e.Use();
                    return;
                }
                if (_dd.IsOpen) Dropdown.BeginFrame();
                if (e.type == EventType.Repaint && !OptionMenus.NguiPopupOpen()) DrawBoxes(k);
                if (_dd.IsOpen) PlaceOpen(k);
                if (_dd.IsOpen)
                {
                    int picked = _dd.DrawMenu(0f, Screen.height / k);
                    if (picked >= 0) Picked(picked);
                }
            }
            finally { WinPx.K = 1f; }
        }

        private void OpenRow(int row, float k)
        {
            if (row < 0) return;
            System.Collections.Generic.List<string> choices = OptionMenus.Items(row);
            if (choices == null) return;
            _row = row;
            _items = OptionRows.Items(OptionMenus.Name(row), choices, OptionMenus.Swatch(row) ? OptionMenus.TintColours() : null);
            _openChoices = new string[choices.Count];
            choices.CopyTo(_openChoices);
            _dd.SetItems(_items);
            _openFrame = Time.frameCount;
            PlaceOpen(k);
            _dd.Open();
        }

        private void PlaceOpen(float k)
        {
            Rect px;
            if (_row < 0 || !OptionMenus.BoxOf(_row, out px)) return;
            // the list's pick row sits over the box: as high as the panel's own row
            float rowH = DropdownMath.OverRowH;
            float cy = (px.y + px.height * 0.5f) / k;
            _dd.Place(new Rect(px.x / k, cy - rowH * 0.5f + 1f, px.width / k, rowH), OptionMenus.Index(_row));
        }

        private void Picked(int index)
        {
            int row = _row;
            _row = -1;
            OptionMenus.Set(row, index, "list");
        }

        // --- each row's box: the game's dark box, its value centred, a caret where the right arrow was ---

        private void DrawBoxes(float k)
        {
            Styles();
            if (OptionMenus.Count > _text.Length) { _text = new GUIContent[OptionMenus.Count]; _textFor = new string[OptionMenus.Count]; _roomFor = new float[OptionMenus.Count]; }
            Vector2 m = WinPx.Mouse;
            bool listOpen = _dd.IsOpen;
            for (int i = 0; i < OptionMenus.Count; i++)
            {
                Rect px;
                if (!OptionMenus.BoxOf(i, out px)) continue;
                Rect r = new Rect(px.x / k, px.y / k, px.width / k, px.height / k);
                if (listOpen && i == _row) continue;   // the open list covers its own box
                OptionMenus.KeepTitle(i);
                bool hover = !listOpen && r.Contains(m);
                int[] tints = OptionMenus.Swatch(i) ? OptionMenus.TintColours() : null;
                int ti = OptionMenus.Index(i);
                if (tints != null && ti >= 0 && ti < tints.Length)
                {
                    // the game's swatch draws its tint about ten times darker (game-notes): our box covers the row
                    // and shows the tint's own colour as a wide chip, the chevron where every row has it (T-0710)
                    Fill(r, Dark);
                    // the game's < > sprites may reach past the box: cover them too (whole pixels, as below)
                    Rect tb, tf;
                    if (OptionMenus.ArrowsOf(i, out tb, out tf)) { Fill(Cover(tb, k), Dark); Fill(Cover(tf, k), Dark); }
                    float cw = Mathf.Clamp(r.width - 96f, r.width * 0.4f, 120f), ch = Mathf.Max(6f, r.height - 18f);
                    Fill(new Rect(Mathf.Round(r.center.x - cw * 0.5f), Mathf.Round(r.center.y - ch * 0.5f), Mathf.Round(cw), Mathf.Round(ch)), Rgb(tints[ti]));
                    Chevron.InBox(r, 28f, hover ? Hover : new Color(1f, 1f, 1f, 0.7f), ChevronDir.Down);
                    continue;
                }
                if (OptionMenus.Swatch(i))
                {
                    // the colour swatch sits between the game's own < > arrows: our dark box covers only those two
                    // sprites' rects (measured), a chevron in the right one; the swatch is left untouched (T-0701)
                    Rect bw, fw;
                    if (!OptionMenus.ArrowsOf(i, out bw, out fw)) continue;
                    // whole device pixels, 2 px wider each way: the sprites' anti-aliased edges left white dashes
                    Rect bk = Cover(bw, k), fk = Cover(fw, k);
                    Fill(bk, Dark);
                    // the chevron sits where every other row's does (28 units in from the box's right edge), so the
                    // > cover reaches that slot too
                    float sx = Mathf.Min(fk.x, r.xMax - 28f);
                    Fill(new Rect(sx, fk.y, Mathf.Max(fk.xMax, r.xMax) - sx, fk.height), Dark);
                    Chevron.InBox(r, 28f, hover ? Hover : new Color(1f, 1f, 1f, 0.7f), ChevronDir.Down);
                    continue;
                }
                Fill(r, Dark);   // the game's own dark box, no outline of ours
                string v = OptionMenus.Value(i);
                float room = r.width - 48f;
                if (!ReferenceEquals(v, _textFor[i]) || _roomFor[i] != room)
                {
                    // measured once per value change: a long value ends in "..." inside its box
                    _textFor[i] = v;
                    _roomFor[i] = room;
                    if (_text[i] == null) _text[i] = new GUIContent();
                    _text[i].text = TextCut.Ellipsis(OptionRows.DisplayText(OptionMenus.Name(i), OptionMenus.Index(i), v), room, Measure);
                }
                _value.normal.textColor = hover ? Hover : Color.white;
                WinPx.Label(new Rect(r.x + 24f, r.y, r.width - 48f, r.height), _text[i], _value);
                // a two-choice row is a button: it flips on a click, no chevron
                if (OptionRows.HasCaret(OptionMenus.ChoiceCount(i))) Chevron.InBox(r, 28f, hover ? Hover : new Color(1f, 1f, 1f, 0.7f), ChevronDir.Down);
            }
        }

        private float Measure(string t)
        {
            _probe.text = t;
            return WinPx.CalcSize(_value, _probe).x;
        }

        private void Styles()
        {
            if (_white == null)
            {
                _white = new Texture2D(1, 1);
                _white.SetPixel(0, 0, Color.white);
                _white.Apply();
            }
            if (_value != null) return;
            _value = UiKit.Style(GUI.skin.label);
            _value.fontSize = 14;
            _value.alignment = TextAnchor.MiddleCenter;
            _value.wordWrap = false;
            _value.richText = false;
            _value.clipping = TextClipping.Clip;
            _value.padding = new RectOffset(0, 0, 0, 0);
            _value.normal.background = null; _value.hover.background = null; _value.active.background = null;
        }

        // A sprite's measured screen rect (device pixels) widened to whole pixels plus 2 each side, in IMGUI units.
        private static Rect Cover(Rect px, float k)
        {
            float x0 = Mathf.Floor(px.x) - 2f, y0 = Mathf.Floor(px.y) - 2f;
            float x1 = Mathf.Ceil(px.xMax) + 2f, y1 = Mathf.Ceil(px.yMax) + 2f;
            return new Rect(x0 / k, y0 / k, (x1 - x0) / k, (y1 - y0) / k);
        }

        private static Color Rgb(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }

        private static void Fill(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            WinPx.DrawTexture(r, _white);
            GUI.color = was;
        }
    }
}
