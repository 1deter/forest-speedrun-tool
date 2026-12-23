using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // A mode's compact key list (docs/ux.md check 42; T-0582 the search
    // menu; Edit HUD's keys are a Core/KeyRow since T-0813): each item a key cap (thin white frame, as in
    // docs/mocks/T-0482.html's .keys) and one or two words, shrunk to stay on
    // one row of the width given (T-0923); when even the smallest text is too
    // wide, wrapped at the full size (Data/KeyListLayout). Built once; drawing allocates
    // nothing (widths are measured again only when the font size or the UI scale changes).
    // ------------------------------------------------------------------
    public sealed class KeyList
    {
        private const float CapPadX = 5f, CapGap = 5f, ItemGap = 14f, RowH = 20f;
        private static readonly Color Frame = new Color(1f, 1f, 1f, 0.5f);
        private static Texture2D _white;

        private readonly GUIContent[] _caps, _words;
        private readonly float[] _capW, _itemW, _xs;
        private readonly int[] _rows;
        private GUIStyle _style;
        private int _measuredSize = -1;
        private float _measuredK = -1f;
        private const int FullSize = 12, MinSize = 10, MinScreenPx = 11;
        private float _placedFor = -1f;
        private int _rowCount;

        /// Pairs: key cap, words ("Enter", "do it", "Esc", "back", ...).
        public KeyList(params string[] pairs)
        {
            int n = pairs.Length / 2;
            _caps = new GUIContent[n];
            _words = new GUIContent[n];
            for (int i = 0; i < n; i++)
            {
                _caps[i] = new GUIContent(pairs[i * 2]);
                _words[i] = new GUIContent(pairs[i * 2 + 1]);
            }
            _capW = new float[n];
            _itemW = new float[n];
            _xs = new float[n];
            _rows = new int[n];
        }

        private void Ensure()
        {
            if (_style == null)
            {
                _style = UiKit.Style(GUI.skin.label);
                _style.fontSize = FullSize;
                _style.alignment = TextAnchor.MiddleLeft;
                _style.padding = new RectOffset(0, 0, 0, 0);
                _style.wordWrap = false;
                _style.normal.textColor = new Color(1f, 1f, 1f, 0.86f);
            }
            if (_white == null)
            {
                _white = new Texture2D(1, 1);
                _white.SetPixel(0, 0, Color.white);
                _white.Apply();
            }
            // WinPx.K: the window's UI scale; its rounding changes the measured units.
            if (_measuredSize == _style.fontSize && _measuredK == WinPx.K) return;
            _measuredSize = _style.fontSize;
            _measuredK = WinPx.K;
            _placedFor = -1f;
            for (int i = 0; i < _caps.Length; i++)
            {
                _capW[i] = WinPx.CalcSize(_style, _caps[i]).x + CapPadX * 2f;
                _itemW[i] = _capW[i] + CapGap + WinPx.CalcSize(_style, _words[i]).x;
            }
        }

        /// The height Draw takes at this width.
        public float Height(float w)
        {
            Ensure();
            Place(w);
            return _rowCount * RowH;
        }

        /// Draws at (x, y) within width w; returns the height used.
        public float Draw(float x, float y, float w)
        {
            Ensure();
            Place(w);
            Color c = GUI.color;
            for (int i = 0; i < _caps.Length; i++)
            {
                float ix = x + _xs[i], iy = y + _rows[i] * RowH + 1f;
                Rect cap = new Rect(ix, iy, _capW[i], RowH - 4f);
                GUI.color = Frame;
                WinPx.Frame(cap, 1f, _white);   // no corner drawn twice (T-0962)
                GUI.color = c;
                WinPx.Label(new Rect(cap.x + CapPadX, cap.y, _capW[i], cap.height), _caps[i], _style);
                WinPx.Label(new Rect(cap.xMax + CapGap, cap.y, _itemW[i] - _capW[i], cap.height), _words[i], _style);
            }
            return _rowCount * RowH;
        }

        private void Place(float w)
        {
            if (_placedFor == w) return;
            for (int size = FullSize; ; size--)
            {
                bool least = size < MinSize || size * WinPx.K < MinScreenPx;
                _style.fontSize = least ? FullSize : size;
                Ensure();
                _rowCount = KeyListLayout.Place(_itemW, _itemW.Length, w, ItemGap, _xs, _rows);
                if (_rowCount <= 1 || least) break;
            }
            _placedFor = w;
        }
    }
}
