using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The one confirm box for every removal (T-0781 on Settings; shared by
    // any tab since T-0762 stage 2; mock T-0712-practice-settings clear,
    // T-0712-practice save): a dimmed tab, the question, what goes in grey,
    // ESC BACK at the left and ENTER + the action at the right in yellow.
    // A tab owns one, calls Show on a removal, Keys and Draw from its
    // DrawTab (Draw last, over everything), disables its own controls while
    // Open, and closes it from its Esc level (Back). The state is
    // Data/ConfirmAsk (tested); nothing here allocates per frame.
    // ------------------------------------------------------------------
    public sealed class ConfirmBox
    {
        private readonly ConfirmAsk _ask = new ConfirmAsk();
        private readonly GUIContent _title = new GUIContent(""), _what = new GUIContent(""), _action = new GUIContent("");
        private int _built = -1;
        private static readonly GUIContent EnterText = new GUIContent("ENTER"), BackText = new GUIContent("BACK"), EscCapText = new GUIContent("ESC");

        /// What a click on BACK runs (the owner's close path, the one ESC takes, so it logs); null: just closes.
        public System.Action OnBack;

        // the box's places, from Layout; the press the box took (0 none, 1 the action, 2 BACK)
        private Rect _box, _yes, _back;
        private float _whatH, _btnY;
        private int _pressed;

        public bool Open { get { return _ask.Open; } }
        public string Title { get { return _ask.Title; } }
        public string What { get { return _ask.What; } }

        /// Asks: the question, what goes (grey), the action's word; `yes` runs on ENTER or a click on it.
        /// False, nothing changed, when a box is already open (a second ask never replaces the first).
        public bool Show(string title, string what, string action, System.Action yes) { return _ask.Ask(title, what, action, yes); }

        /// ESC or BACK: closed, nothing runs. False when it was not open.
        public bool Back() { return _ask.Back(); }

        /// ENTER or the action. False when it was not open.
        public bool Yes() { return _ask.Yes(); }

        /// ENTER while open runs the action (the key is used). Call it from the tab's draw and from its keys outside the window.
        public void Keys()
        {
            if (!_ask.Open) return;
            Event e = Event.current;
            if (e == null || e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { e.Use(); _ask.Yes(); }
        }

        /// The box's places over a `w` x `h` tab, its top never above `minTop`.
        private void Layout(float w, float h, float minTop)
        {
            if (_built != _ask.Version)
            {
                _built = _ask.Version;
                _title.text = _ask.Title;
                _what.text = _ask.What;
                _action.text = _ask.Action;
            }
            // the mock's 600 x (26 + 24 + 8 + 17 + 26 + 18 + 26) px box at 1080, x 0.74
            float bw = Mathf.Min(444f, w - 20f), padX = 22f, padY = 19f, iw = bw - padX * 2f;
            _whatH = _what.text.Length == 0 ? 0f : WinPx.CalcHeight(MenuRows.Wrap(13), _what, iw);
            float bh = padY + 22f + 6f + _whatH + 19f + 18f + padY;
            _box = new Rect(Mathf.Floor((w - bw) * 0.5f), Mathf.Floor(Mathf.Max(minTop, (h - bh) * 0.4f)), bw, bh);
            float x = _box.x + padX;
            _btnY = _box.y + padY + 22f + 6f + _whatH + 19f;
            float ew = MenuRows.Width(EnterText, MenuRows.CapSize, false) + 12f, aw = MenuRows.Width(_action, 13, false);
            float yx = x + iw - ew - 10f - aw - 2f;
            // the hit areas run out to the box's own edge, so a click on any part of the word lands (T-0848)
            _yes = new Rect(yx - 6f, _btnY - 6f, _box.xMax - (yx - 6f), 30f);
            float kw = MenuRows.Width(EscCapText, MenuRows.CapSize, false) + 12f, bwd = MenuRows.Width(BackText, 13, false) + 2f;
            _back = new Rect(_box.x, _btnY - 6f, (x - _box.x) + kw + 10f + bwd + 6f, 30f);
        }

        /// Takes every mouse press and release over the tab (its `w` x `h`) while open: the box is modal, so nothing under it sees
        /// the click (T-0848: a control drawn before the box took the press). A press on the action or
        /// BACK answers on its release over the same place. Call it first thing in the tab's draw, with
        /// the arguments Draw gets; Draw calls it too.
        public void TakeMouse(float w, float h, float minTop)
        {
            if (!_ask.Open) { _pressed = 0; return; }
            Event e = Event.current;
            if (e == null || (e.type != EventType.MouseDown && e.type != EventType.MouseUp)) return;
            Layout(w, h, minTop);
            Vector2 m = WinPx.Mouse;
            if (!new Rect(0f, 0f, w, h).Contains(m))
            {
                // only over the tab's shade: the window's own row and footer still work; a release out here ends the press
                if (e.type == EventType.MouseUp) _pressed = 0;
                return;
            }
            if (e.type == EventType.MouseDown)
            {
                _pressed = e.button != 0 ? 0 : _yes.Contains(m) ? 1 : _back.Contains(m) ? 2 : 0;
                e.Use();
                return;
            }
            int p = _pressed;
            _pressed = 0;
            e.Use();
            if (p == 1 && _yes.Contains(m)) _ask.Yes();
            else if (p == 2 && _back.Contains(m)) { if (OnBack != null) OnBack(); else _ask.Back(); }
        }

        /// The box over the tab's `w` x `h`, its top never above `minTop`; the answer is taken here.
        public void Draw(float w, float h, float minTop)
        {
            TakeMouse(w, h, minTop);
            if (!_ask.Open) return;
            Layout(w, h, minTop);
            MenuRows.Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.72f));
            Rect box = _box;
            MenuRows.Fill(box, MenuRows.BoxBg);
            MenuRows.Frame(box, MenuRows.BoxEdge);
            float padX = 22f, padY = 19f, iw = box.width - padX * 2f;
            float x = box.x + padX, y = box.y + padY;
            MenuRows.Text(new Rect(x, y, iw, 22f), _title, 18, TextAnchor.MiddleLeft, MenuRows.White, false);
            y += 22f + 6f;
            if (_whatH > 0f)
            {
                Color dim = MenuRows.Grey;
                Color was = GUI.color;
                GUI.color = new Color(dim.r, dim.g, dim.b, dim.a * was.a);
                WinPx.Label(new Rect(x, y, iw, _whatH), _what, MenuRows.Wrap(13));
                GUI.color = was;
            }
            y = _btnY;

            // ESC BACK at the left, ENTER + the action at the right; the clicks are TakeMouse's
            float kw = MenuRows.Width(EscCapText, MenuRows.CapSize, false) + 12f;
            Color bt = MenuRows.Hot(_back) ? MenuRows.Hover : MenuRows.White;
            MenuRows.KeyCap(x, y + 9f, EscCapText, bt, MenuRows.CapSize);
            MenuRows.Text(new Rect(x + kw + 10f, y - MenuRows.CapLift(MenuRows.CapSize), MenuRows.Width(BackText, 13, false) + 2f, 18f), BackText, 13, TextAnchor.MiddleLeft, bt, false);
            float ew = MenuRows.Width(EnterText, MenuRows.CapSize, false) + 12f, aw = MenuRows.Width(_action, 13, false);
            float yx = x + iw - ew - 10f - aw - 2f;
            Color t = MenuRows.Hot(_yes) ? MenuRows.Hover : MenuRows.Yellow;
            MenuRows.KeyCap(yx, y + 9f, EnterText, t, MenuRows.CapSize);
            MenuRows.Text(new Rect(yx + ew + 10f, y - MenuRows.CapLift(MenuRows.CapSize), aw + 2f, 18f), _action, 13, TextAnchor.MiddleLeft, t, false);
        }
    }
}
