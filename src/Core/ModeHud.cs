using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The in-world modes' one form (T-0783; docs/ui-pass.md *For the
    // builders*, mock docs/mocks/T-0712-modes.html): the zone editor, a
    // replay and freecam draw only the mode title at the top centre, on the
    // tool title's line, and the key row at the bottom (Core/KeyRow). No
    // background blocks: a key cap is dark-filled with a thin light edge, the
    // words white with a 1 px black outline (scaled from 1080 p). The sizes
    // are the mock's at 1080 p times the screen's height / 1080. Drawn at
    // identity in screen pixels (DrawScreenAlways, or with GUI.matrix set to
    // identity around the call). Styles rebuilt only when the screen's height
    // changes; nothing allocates per frame.
    // ------------------------------------------------------------------
    public static class ModeHud
    {
        /// The words' grey detail (the mock's #cfcfcf).
        public static readonly Color Grey = new Color(0xcf / 255f, 0xcf / 255f, 0xcf / 255f, 1f);
        /// A key cap's fill and edge (the mock's .kl span).
        public static readonly Color CapFill = new Color(0f, 0f, 0f, 0.78f);
        public static readonly Color CapEdge = new Color(0x99 / 255f, 0x99 / 255f, 0x99 / 255f, 1f);
        /// The picked word's underline (the menu's yellow).
        public static readonly Color Yellow = new Color(227f / 255f, 195f / 255f, 0f, 1f);
        public static readonly Color Green = new Color(70f / 255f, 200f / 255f, 90f / 255f, 1f);
        public static readonly Color Red = new Color(235f / 255f, 80f / 255f, 60f / 255f, 1f);

        private static float _forH = -1f;
        private static Font _forFont;

        /// The scale from 1080 p, set by Sync.
        public static float S = 1f;
        /// The outline's step in whole pixels (1 at 1080 p).
        public static float Ring = 1f;

        /// Cap 14, key words 15, the title 20 / 18, the crosshair label 16, the bar 18 / 16 (mock sizes).
        public static GUIStyle Cap, Word, Detail, Title, TitleDetail, Label, Bar, BarDetail, Small;

        /// Rebuilds the styles when the screen's height or the font changed.
        public static void Sync()
        {
            Font font = UiFont.Font != null ? UiFont.Font : GUI.skin.font;
            if (Screen.height == _forH && ReferenceEquals(font, _forFont) && Cap != null) return;
            _forH = Screen.height;
            _forFont = font;
            S = KeyRowLayout.Scale(Screen.height);
            Ring = Mathf.Max(1f, Mathf.Round(S));
            Cap = Make(font, 14, TextAnchor.MiddleCenter, Color.white);
            Word = Make(font, 15, TextAnchor.MiddleLeft, Color.white);
            Detail = Make(font, 15, TextAnchor.MiddleLeft, Grey);
            Detail.fontStyle = FontStyle.Normal;
            Title = Make(font, 20, TextAnchor.MiddleLeft, Color.white);
            TitleDetail = Make(font, 18, TextAnchor.MiddleLeft, Grey);
            TitleDetail.fontStyle = FontStyle.Normal;
            Label = Make(font, 16, TextAnchor.MiddleLeft, Color.white);
            Bar = Make(font, 18, TextAnchor.MiddleLeft, Color.white);
            BarDetail = Make(font, 18, TextAnchor.MiddleLeft, Grey);
            BarDetail.fontStyle = FontStyle.Normal;
            Small = Make(font, 12, TextAnchor.MiddleLeft, Color.white);
            _dots = null;
        }

        private static GUIStyle Make(Font font, int px, TextAnchor a, Color c)
        {
            GUIStyle st = new GUIStyle();
            st.font = font;
            st.fontSize = Mathf.Max(8, Mathf.RoundToInt(px * S));
            st.fontStyle = FontStyle.Bold;
            st.alignment = a;
            st.wordWrap = false;
            st.clipping = TextClipping.Overflow;
            st.normal.textColor = c;
            st.padding = new RectOffset(0, 0, 0, 0);
            return st;
        }

        /// A text's width in pixels (measure when the text changes, not per frame).
        public static float Width(GUIStyle s, GUIContent c)
        {
            if (c == null || string.IsNullOrEmpty(c.text)) return 0f;
            return Mathf.Ceil(s.CalcSize(c).x);
        }

        /// White (or the style's colour) words with a 1 px black outline, on Repaint.
        public static void Outlined(Rect r, GUIContent c, GUIStyle s)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint || c == null || string.IsNullOrEmpty(c.text)) return;
            Color keep = s.normal.textColor;
            s.normal.textColor = new Color(0f, 0f, 0f, keep.a);
            for (int i = 0; i < 8; i++)
                WinPx.Label(new Rect(r.x + TextOutline.Dx[i] * Ring, r.y + TextOutline.Dy[i] * Ring, r.width, r.height), c, s);
            s.normal.textColor = keep;
            WinPx.Label(r, c, s);
        }

        /// The same in a colour of its own (a grey word, a picked one).
        public static void Outlined(Rect r, GUIContent c, GUIStyle s, Color colour)
        {
            Color keep = s.normal.textColor;
            s.normal.textColor = colour;
            Outlined(r, c, s);
            s.normal.textColor = keep;
        }

        /// A cap's width for its text: the text plus 8 px each side (the mock's padding).
        public static float CapWidth(GUIContent c) { return Width(Cap, c) + Mathf.Round(16f * S); }

        /// A key cap: dark fill, a 1 px light edge, the key's name in white.
        public static void DrawCap(Rect r, GUIContent c)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            Texture2D white = Texture2D.whiteTexture;
            Color old = GUI.color;
            GUI.color = CapFill;
            WinPx.DrawTexture(r, white);
            GUI.color = CapEdge;
            WinPx.DrawTexture(new Rect(r.x, r.y, r.width, 1f), white);
            WinPx.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), white);
            WinPx.DrawTexture(new Rect(r.x, r.y + 1f, 1f, r.height - 2f), white);
            WinPx.DrawTexture(new Rect(r.xMax - 1f, r.y + 1f, 1f, r.height - 2f), white);
            GUI.color = old;
            WinPx.Label(r, c, Cap);
        }

        /// A filled bar with a 1 px black edge (marks, underlines).
        public static void EdgedBar(Rect r, Color c)
        {
            Texture2D white = Texture2D.whiteTexture;
            Color old = GUI.color;
            GUI.color = Color.black;
            WinPx.DrawTexture(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), white);
            GUI.color = c;
            WinPx.DrawTexture(r, white);
            GUI.color = old;
        }

        /// The band of the tool title's line at the top (the mock's 44 px strip).
        public static float TitleBandH { get { return Mathf.Round(44f * S); } }

        /// The mode title at the top centre, on the tool title's line: the word
        /// in white capitals, then a grey detail (may be empty). Widths are the
        /// caller's (measured when the text changes).
        public static void DrawTitle(GUIContent word, float wordW, GUIContent detail, float detailW)
        {
            float gap = detailW > 0f ? Mathf.Round(16f * S) : 0f;
            float total = wordW + gap + detailW;
            float x = Mathf.Round((Screen.width - total) * 0.5f), h = TitleBandH;
            Outlined(new Rect(x, 0f, wordW + 4f, h), word, Title);
            if (detailW > 0f) Outlined(new Rect(x + wordW + gap, 0f, detailW + 4f, h), detail, TitleDetail);
        }

        /// The label beside the crosshair (FIRST CORNER): 24 px right of the centre.
        public static void CrossLabel(GUIContent c)
        {
            float cx = Mathf.Round(Screen.width * 0.5f), cy = Mathf.Round(Screen.height * 0.5f);
            float h = Mathf.Round(26f * S);
            Outlined(new Rect(cx + Mathf.Round(33f * S), cy - h * 0.5f, 600f * S, h), c, Label);
        }

        // --- the crosshair dot --------------------------------------------------------------

        private static Texture2D _dots;
        private static int _dotPx;

        /// A round dot at the screen's centre with a 1 px black ring (the mock's .xh): 10 px at
        /// 1080 p for the zone editor, 14 for paint. On Repaint.
        public static void Dot(Color c, float px1080)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            int d = Mathf.Max(4, Mathf.RoundToInt(px1080 * S));
            Texture2D t = DotTexture(d + 2);
            float cx = Mathf.Round(Screen.width * 0.5f), cy = Mathf.Round(Screen.height * 0.5f);
            float half = (d + 2) * 0.5f;
            Color old = GUI.color;
            GUI.color = Color.black;
            WinPx.DrawTexture(new Rect(cx - half, cy - half, d + 2, d + 2), t);
            GUI.color = c;
            WinPx.DrawTexture(new Rect(cx - half + 1f, cy - half + 1f, d, d), t);
            GUI.color = old;
        }

        // A white disc with a soft edge, made once per size (the size changes with the screen only).
        private static Texture2D DotTexture(int px)
        {
            if (_dots != null && _dotPx == px) return _dots;
            if (_dots != null) Object.Destroy(_dots);
            _dotPx = px;
            _dots = new Texture2D(px * 4, px * 4, TextureFormat.ARGB32, false);
            _dots.hideFlags = HideFlags.HideAndDontSave;
            _dots.filterMode = FilterMode.Bilinear;
            _dots.wrapMode = TextureWrapMode.Clamp;
            int n = px * 4;
            float r = n * 0.5f;
            Color[] pix = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
                    pix[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            _dots.SetPixels(pix);
            _dots.Apply(false, false);
            return _dots;
        }
    }
}
