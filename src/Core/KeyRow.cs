using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // An in-world mode's key row (T-0783; mock docs/mocks/T-0712-modes.html
    // .kl): one row at the bottom left, 28 px (1080 p) from the edge - ESC
    // DONE first, then the mode's keys, a dark cap, a white outlined word and
    // an optional grey detail each, evenly spaced (Data/KeyRowLayout). The
    // caps name the bound keys: a module sets an item's text when a bind's
    // name changes (by reference), so nothing is built per frame; the widths
    // and places are measured again only when a text or the screen changes.
    // Drawn at identity in screen pixels (Core/ModeHud).
    // ------------------------------------------------------------------
    public sealed class KeyRow
    {
        private readonly int _n;
        private readonly GUIContent[] _cap, _word, _detail;
        private readonly bool[] _shown, _dim;
        private readonly string[] _capFrom;     // the bind name(s) a cap was made from (by reference)
        private readonly string[] _capFrom2;
        private readonly float[] _w, _cw, _ww, _dw, _x;
        private readonly int[] _row;
        private int _rows;
        private bool _dirty = true;
        private float _forH = -1f, _forW = -1f;

        public KeyRow(int count)
        {
            _n = count;
            _cap = new GUIContent[count];
            _word = new GUIContent[count];
            _detail = new GUIContent[count];
            _shown = new bool[count];
            _dim = new bool[count];
            _capFrom = new string[count];
            _capFrom2 = new string[count];
            _w = new float[count];
            _cw = new float[count];
            _ww = new float[count];
            _dw = new float[count];
            _x = new float[count];
            _row = new int[count];
            for (int i = 0; i < count; i++)
            {
                _cap[i] = new GUIContent("");
                _word[i] = new GUIContent("");
                _detail[i] = new GUIContent("");
                _shown[i] = true;
            }
        }

        public int Count { get { return _n; } }

        /// A fixed item (ESC DONE): the cap and word as given.
        public void Fixed(int i, string cap, string word)
        {
            Text(_cap[i], cap);
            Text(_word[i], word);
        }

        public void Word(int i, string word) { Text(_word[i], word); }

        /// The grey detail after the word ("1 M", "0°"); "" none.
        public void Detail(int i, string detail) { Text(_detail[i], detail); }

        /// A cap from one bind's name; the cap text is made only when the name changes.
        public void Bind(int i, string name)
        {
            if (ReferenceEquals(name, _capFrom[i]) && _capFrom2[i] == null && _cap[i].text.Length > 0) return;
            _capFrom[i] = name;
            _capFrom2[i] = null;
            Text(_cap[i], ModeKeyText.Cap(name));
        }

        /// A cap from two binds (back, on): "<- ->", "SHIFT + <- ->".
        public void Pair(int i, string a, string b)
        {
            if (ReferenceEquals(a, _capFrom[i]) && ReferenceEquals(b, _capFrom2[i]) && _cap[i].text.Length > 0) return;
            _capFrom[i] = a;
            _capFrom2[i] = b;
            Text(_cap[i], ModeKeyText.Pair(a, b));
        }

        /// A cap that is not a bind (SCROLL).
        public void Cap(int i, string cap) { Text(_cap[i], cap); }

        public void Show(int i, bool on)
        {
            if (_shown[i] == on) return;
            _shown[i] = on;
            _dirty = true;
        }

        /// A greyed item (the replay's RIGHT CLICK CURSOR while the cursor is locked).
        public void Dim(int i, bool on) { _dim[i] = on; }

        private void Text(GUIContent c, string text)
        {
            text = text ?? "";
            if (string.Equals(c.text, text, System.StringComparison.Ordinal)) return;
            c.text = text;
            _dirty = true;
        }

        /// The block's height in pixels (all its rows), after a Draw or Measure.
        public float Height { get { return KeyRowLayout.Height(_rows, ModeHud.S); } }

        /// Measures and places when something changed (no allocation otherwise).
        public void Measure()
        {
            ModeHud.Sync();
            if (!_dirty && _forH == Screen.height && _forW == Screen.width) return;
            _dirty = false;
            _forH = Screen.height;
            _forW = Screen.width;
            float s = ModeHud.S;
            for (int i = 0; i < _n; i++)
            {
                _cw[i] = ModeHud.CapWidth(_cap[i]);
                _ww[i] = ModeHud.Width(ModeHud.Word, _word[i]);
                _dw[i] = ModeHud.Width(ModeHud.Detail, _detail[i]);
                _w[i] = KeyRowLayout.ItemWidth(_cw[i], _ww[i], _dw[i], s);
            }
            float left = Mathf.Round(KeyRowLayout.Left * s);
            _rows = KeyRowLayout.Place(_w, _shown, _n, left, Screen.width - left, s, _x, _row);
            _left = Screen.width;
            _right = 0f;
            for (int i = 0; i < _n; i++)
            {
                if (_row[i] < 0) continue;
                if (_x[i] < _left) _left = _x[i];
                if (_x[i] + _w[i] > _right) _right = _x[i] + _w[i];
            }
            if (_right <= 0f) _left = 0f;
        }

        private float _left, _right;

        /// The row's left and right ends (pixels), after a Draw or Measure.
        public float Left { get { return _left; } }
        public float Right { get { return _right; } }

        /// Draws the row with its last line `bottom` px above the screen's bottom edge;
        /// returns the block's top (pixels).
        public float Draw(float bottom)
        {
            Measure();
            float s = ModeHud.S;
            float rowH = Mathf.Round(KeyRowLayout.RowH * s), inner = Mathf.Round(KeyRowLayout.InnerGap * s);
            float top = Screen.height - bottom - Height;
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return top;
            float capH = Mathf.Round(22f * s);
            for (int i = 0; i < _n; i++)
            {
                if (_row[i] < 0) continue;
                float y = Mathf.Round(KeyRowLayout.RowTop(_row[i], _rows, Screen.height, bottom, s));
                float x = Mathf.Round(_x[i]);
                Color old = GUI.color;
                if (_dim[i]) GUI.color = new Color(1f, 1f, 1f, 0.7f);
                ModeHud.DrawCap(new Rect(x, y + Mathf.Round((rowH - capH) * 0.5f), _cw[i], capH), _cap[i]);
                x += _cw[i] + inner;
                // the words on the cap's text line: lifted by the cap's own amount, so a rounding
                // step between the two sizes never splits them (Data/CapText, T-0969)
                float wy = y - CapText.LiftPx(ModeHud.Cap.fontSize);
                if (_ww[i] > 0f)
                {
                    ModeHud.Outlined(new Rect(x, wy, _ww[i] + 4f, rowH), _word[i], ModeHud.Word, _dim[i] ? ModeHud.Grey : Color.white);
                    x += _ww[i] + inner;
                }
                if (_dw[i] > 0f) ModeHud.Outlined(new Rect(x, wy, _dw[i] + 4f, rowH), _detail[i], ModeHud.Detail);
                GUI.color = old;
            }
            return top;
        }

        /// The bottom distance of the decided 28 px (1080 p).
        public static float BottomPx { get { ModeHud.Sync(); return Mathf.Round(KeyRowLayout.Bottom * ModeHud.S); } }
    }
}
