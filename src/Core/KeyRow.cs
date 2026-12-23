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
    // Too wide for the screen, the row alone shrinks to stay one row (T-0923).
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
        private bool _refit = true;     // the row's size is worked out again (not for a word, a detail or an item that comes and goes: the row would jump in size)
        private ModeHud.KeyLook _look, _full;
        private bool _wraps;            // wrapped once, it stays so until the size is worked out again (PAUSE / PLAY)
        private int _frame = -100;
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

        /// (PAUSE / PLAY: a new word never makes a shrunk row larger again, or it would jump on every press.)
        public void Word(int i, string word) { Quiet(_word[i], word); }

        /// The grey detail after the word ("1 M", "0°"); "" none.
        public void Detail(int i, string detail) { Quiet(_detail[i], detail); }

        private void Quiet(GUIContent c, string text)
        {
            bool refit = _refit;
            Text(c, text);
            _refit = refit;
        }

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
            _dirty = true;   // as a word: the row may get smaller, never larger again while it is used
        }

        /// A greyed item (the replay's RIGHT CLICK CURSOR while the cursor is locked).
        public void Dim(int i, bool on) { _dim[i] = on; }

        private void Text(GUIContent c, string text)
        {
            text = text ?? "";
            if (string.Equals(c.text, text, System.StringComparison.Ordinal)) return;
            c.text = text;
            _dirty = _refit = true;
        }

        /// The block's height in pixels (all its rows), after a Draw or Measure.
        public float Height { get { return KeyRowLayout.Height(_rows, _look != null ? _look.S : ModeHud.S); } }

        private float _end;

        /// Where the row ends, in pixels from the screen's left; 0 (the default) its own
        /// margin from the right edge. The replay's row ends before the game's dial (T-1609).
        public float End
        {
            get { return _end; }
            set
            {
                if (_end == value) return;
                _end = value;
                _dirty = _refit = true;
            }
        }

        /// Measures and places when something changed (no allocation otherwise).
        public void Measure()
        {
            ModeHud.Sync();
            // not on screen for a while: the mode was entered again, so the size starts fresh
            int frame = Time.frameCount;
            bool again = frame - _frame > 30;
            _frame = frame;
            if (again && (_wraps || !ReferenceEquals(_look, _full))) _dirty = _refit = true;
            bool screen = _forH != Screen.height || _forW != Screen.width || !ReferenceEquals(_full, ModeHud.Full);
            if (!_dirty && !screen) return;
            _dirty = false;
            _forH = Screen.height;
            _forW = Screen.width;
            _full = ModeHud.Full;
            if (_refit || screen) { _look = _full; _wraps = false; }
            _refit = false;
            // the row starts at the mode's own left margin at every size
            float left = Mathf.Round(KeyRowLayout.Left * ModeHud.S);
            float end = _end > left ? Mathf.Min(_end, Screen.width - left) : Screen.width - left, room = end - left;
            MeasureItems();
            while (!_wraps && !KeyRowLayout.OneRow(_w, _shown, _n, room, _look.S))
            {
                float less = KeyRowLayout.Smaller(_look.S, ModeHud.MinPx);
                // not one row even at the smallest text that reads: it wraps, at the full size
                bool least = less >= _look.S;
                _look = least ? _full : ModeHud.LookAt(less);
                MeasureItems();
                _wraps = least;
            }
            _rows = KeyRowLayout.Place(_w, _shown, _n, left, end, _look.S, _x, _row);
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

        private void MeasureItems()
        {
            for (int i = 0; i < _n; i++)
            {
                _cw[i] = ModeHud.CapWidth(_cap[i], _look);
                _ww[i] = ModeHud.Width(_look.Word, _word[i]);
                _dw[i] = ModeHud.Width(_look.Detail, _detail[i]);
                _w[i] = KeyRowLayout.ItemWidth(_cw[i], _ww[i], _dw[i], _look.S);
            }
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
            float s = _look.S;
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
                if (_dim[i]) GUI.color = new Color(1f, 1f, 1f, 0.7f * old.a);
                ModeHud.DrawCap(new Rect(x, y + Mathf.Round((rowH - capH) * 0.5f), _cw[i], capH), _cap[i], _look);
                x += _cw[i] + inner;
                if (_ww[i] > 0f)
                {
                    ModeHud.Outlined(new Rect(x, y, _ww[i] + 4f, rowH), _word[i], _look.Word, _dim[i] ? ModeHud.Grey : Color.white);
                    x += _ww[i] + inner;
                }
                if (_dw[i] > 0f) ModeHud.Outlined(new Rect(x, y, _dw[i] + 4f, rowH), _detail[i], _look.Detail);
                GUI.color = old;
            }
            return top;
        }

        /// The bottom distance of the decided 28 px (1080 p).
        public static float BottomPx { get { ModeHud.Sync(); return Mathf.Round(KeyRowLayout.Bottom * ModeHud.S); } }
    }
}
