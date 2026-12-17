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
        private static readonly GUIContent EnterText = new GUIContent("ENTER"), BackText = new GUIContent("BACK");

        /// What a click on BACK runs (the owner's close path, the one ESC takes, so it logs); null: just closes.
        public System.Action OnBack;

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

        /// The box over the tab's `w` x `h`, its top never above `minTop`; the answer is taken here.
        public void Draw(float w, float h, float minTop)
        {
            if (!_ask.Open) return;
            if (_built != _ask.Version)
            {
                _built = _ask.Version;
                _title.text = _ask.Title;
                _what.text = _ask.What;
                _action.text = _ask.Action;
            }
            MenuRows.Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.72f));
            // the mock's 600 x (26 + 24 + 8 + 17 + 26 + 18 + 26) px box at 1080, x 0.74
            float bw = Mathf.Min(444f, w - 20f), padX = 22f, padY = 19f, iw = bw - padX * 2f;
            float whatH = _what.text.Length == 0 ? 0f : WinPx.CalcHeight(MenuRows.Wrap(13), _what, iw);
            float bh = padY + 22f + 6f + whatH + 19f + 18f + padY;
            Rect box = new Rect(Mathf.Floor((w - bw) * 0.5f), Mathf.Floor(Mathf.Max(minTop, (h - bh) * 0.4f)), bw, bh);
            MenuRows.Fill(box, MenuRows.BoxBg);
            MenuRows.Frame(box, MenuRows.BoxEdge);
            float x = box.x + padX, y = box.y + padY;
            MenuRows.Text(new Rect(x, y, iw, 22f), _title, 18, TextAnchor.MiddleLeft, MenuRows.White, false);
            y += 22f + 6f;
            if (whatH > 0f)
            {
                Color dim = MenuRows.Grey;
                Color was = GUI.color;
                GUI.color = new Color(dim.r, dim.g, dim.b, dim.a * was.a);
                WinPx.Label(new Rect(x, y, iw, whatH), _what, MenuRows.Wrap(13));
                GUI.color = was;
            }
            y += whatH + 19f;

            if (MenuRows.EscWord(x, y + 9f, BackText, 13)) { if (OnBack != null) OnBack(); else _ask.Back(); return; }
            float ew = MenuRows.Width(EnterText, MenuRows.CapSize, false) + 12f, aw = MenuRows.Width(_action, 13, false);
            Rect yes = new Rect(x + iw - ew - 10f - aw - 2f, y, ew + 10f + aw + 2f, 18f);
            Color t = MenuRows.Hot(yes) ? MenuRows.Hover : MenuRows.Yellow;
            MenuRows.KeyCap(yes.x, y + 9f, EnterText, t, MenuRows.CapSize);
            MenuRows.Text(new Rect(yes.x + ew + 10f, y, aw + 2f, 18f), _action, 13, TextAnchor.MiddleLeft, t, false);
            if (MenuRows.Click(yes)) { _ask.Yes(); return; }
            // a click in the box that hits nothing is the box's
            Event e = Event.current;
            if (e != null && e.type == EventType.MouseDown && box.Contains(WinPx.Mouse)) e.Use();
        }
    }
}
