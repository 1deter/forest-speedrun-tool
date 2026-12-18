using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Hold to restart's ring (T-0516, mock docs/mocks/T-0516.html fill B,
    // okayed 2026-12-12): while a guarded key is held past the attempt's
    // threshold, a ring round the key's name at the screen centre, just
    // under the crosshair (the runner's focus), fills clockwise over the
    // hold; red for Abort run, the accent yellow otherwise. Let go early
    // and it drains away. Nothing shows while no key is held, and a tap
    // past the threshold shows no hint (author).
    //
    // Drawn in screen pixels so it is crisp at every resolution: the mock's
    // 56 units of an 800-high frame. The texture is redrawn only when the
    // fill moves a step (RingPixels into a kept buffer): no allocation per
    // frame once made.
    // ------------------------------------------------------------------
    public sealed class HoldRing
    {
        private const float FrameUnits = 800f;     // the mock's frame height
        private const float BelowCentreUnits = 24f; // the ring's top under the screen centre
        private const float KeyFontUnits = 15f;
        private const int Steps = 240;              // fill steps the texture is redrawn at
        private static readonly Color32 RedFill = new Color32(230, 64, 64, 255);

        private Texture2D _tex;
        private byte[] _buf;
        private int _size;
        private int _step = -1;
        private Color32 _colour;

        private GUIStyle _keyStyle;
        private int _keyFont;
        private readonly GUIContent _keyText = new GUIContent("");
        private KeyCode _keyShown = KeyCode.None;
        private KeyCode _heldShown = KeyCode.None;

        /// Draws the ring of the key being held, if any. In OnGUI.
        public void Draw(HotkeyMap map)
        {
            if (map == null) return;
            HotkeyMap.Binding b = map.ShowingHold;
            if (b == null) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;

            float unit = Screen.height / FrameUnits;
            int size = Mathf.Max(24, Mathf.RoundToInt(RingPixels.BoxUnits * unit));
            Color a = b.Red ? (Color)RedFill : UiKit.Accent;
            Color32 colour = a;
            int step = Mathf.RoundToInt(b.Hold.Progress * Steps);
            Prepare(size, step, colour);

            Matrix4x4 was = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            try
            {
                Rect r = new Rect(Mathf.Round((Screen.width - size) * 0.5f),
                                  Mathf.Round(Screen.height * 0.5f + BelowCentreUnits * unit), size, size);
                WinPx.DrawTexture(r, _tex);
                PrepareKey(b.Held, b.Key, unit);
                CrispText.LabelOutlined(r, _keyText, _keyStyle);
            }
            finally { GUI.matrix = was; }
        }

        private void Prepare(int size, int step, Color32 colour)
        {
            if (_tex == null || size != _size)
            {
                if (_tex != null) Object.Destroy(_tex);
                _tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);   // linear: the bytes are the colour as is (T-0905)
                _tex.hideFlags = HideFlags.HideAndDontSave;
                _tex.filterMode = FilterMode.Bilinear;
                _tex.wrapMode = TextureWrapMode.Clamp;
                _buf = new byte[size * size * 4];
                _size = size;
                _step = -1;
            }
            if (step == _step && colour.r == _colour.r && colour.g == _colour.g && colour.b == _colour.b) return;
            _step = step;
            _colour = colour;
            RingPixels.Fill(_buf, size, step / (float)Steps, colour.r, colour.g, colour.b);
            _tex.LoadRawTextureData(_buf);
            _tex.Apply(false);
        }

        private void PrepareKey(KeyCode held, KeyCode key, float unit)
        {
            int font = Mathf.Max(9, Mathf.RoundToInt(KeyFontUnits * unit));
            if (_keyStyle == null)
            {
                _keyStyle = UiKit.StylePlain(GUI.skin.label);
                _keyStyle.alignment = TextAnchor.MiddleCenter;
                _keyStyle.fontStyle = FontStyle.Bold;
                _keyStyle.wordWrap = false;
                _keyStyle.padding = new RectOffset(0, 0, 0, 0);
                _keyStyle.normal.textColor = Color.white;
            }
            if (font != _keyFont) { _keyFont = font; _keyStyle.fontSize = font; }
            // T-0777: a pair shows both keys ("SHIFT+F7"); built on a change only.
            if (key != _keyShown || held != _heldShown)
            {
                _keyShown = key;
                _heldShown = held;
                _keyText.text = held == KeyCode.None ? ShortName(key) : (KeyChord.IsModifier((int)held) ? KeyChord.HeldName(held.ToString()) : ShortName(held)) + "+" + ShortName(key);
            }
        }

        /// The key's name to fit inside the ring ("[", "F7", "M4").
        public static string ShortName(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.LeftBracket: return "[";
                case KeyCode.RightBracket: return "]";
                case KeyCode.Semicolon: return ";";
                case KeyCode.Quote: return "'";
                case KeyCode.Comma: return ",";
                case KeyCode.Period: return ".";
                case KeyCode.Slash: return "/";
                case KeyCode.Backslash: return "\\";
                case KeyCode.Minus: return "-";
                case KeyCode.Equals: return "=";
                case KeyCode.BackQuote: return "`";
                case KeyCode.Mouse0: return "LMB";
                case KeyCode.Mouse1: return "RMB";
                case KeyCode.Mouse2: return "MMB";
                case KeyCode.Mouse3: return "M4";
                case KeyCode.Mouse4: return "M5";
                case KeyCode.Mouse5: return "M6";
                case KeyCode.Mouse6: return "M7";
            }
            if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) return ((int)(key - KeyCode.Alpha0)).ToString();
            if (key >= KeyCode.Keypad0 && key <= KeyCode.Keypad9) return "N" + (int)(key - KeyCode.Keypad0);
            return HotkeyMap.KeyName(key);
        }
    }
}
