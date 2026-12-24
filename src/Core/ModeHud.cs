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
    // are the mock's at 1080 p times the screen's height / 1080, never under
    // 11 px (forest-ux I-0217: outlined text over snow and sky at 768 p). A
    // cap's arrows are drawn shapes, not font glyphs (the mock; the game
    // font's arrows are unconfirmed). Drawn at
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
        /// A word that cannot be used now (the replay's ACTIONS with SPLITS off, I-0216).
        public static readonly Color Blocked = new Color(0x80 / 255f, 0x80 / 255f, 0x80 / 255f, 1f);

        /// The smallest text in a mode: 11 px (I-0217, forest-ux's recommended floor; a design call
        /// still open with the author).
        public const int MinPx = 11;

        private static float _forH = -1f, _forW = -1f;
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
            if (Screen.height == _forH && Screen.width == _forW && ReferenceEquals(font, _forFont) && Cap != null) return;
            _forH = Screen.height;
            _forW = Screen.width;
            _forFont = font;
            S = KeyRowLayout.Scale(Screen.height);
            Ring = Mathf.Max(1f, Mathf.Round(S));
            foreach (System.Collections.Generic.KeyValuePair<int, KeyLook> l in _looks) l.Value.Drop();
            _looks.Clear();
            Full = LookAt(S);
            Cap = Full.Cap;
            Word = Full.Word;
            Detail = Full.Detail;
            Title = Make(font, 20, TextAnchor.MiddleLeft, Color.white);
            TitleDetail = Make(font, 18, TextAnchor.MiddleLeft, Grey);
            TitleDetail.fontStyle = FontStyle.Normal;
            Label = Make(font, 16, TextAnchor.MiddleLeft, Color.white);
            Bar = Make(font, 18, TextAnchor.MiddleLeft, Color.white);
            BarDetail = Make(font, 18, TextAnchor.MiddleLeft, Grey);
            BarDetail.fontStyle = FontStyle.Normal;
            Small = Make(font, 12, TextAnchor.MiddleLeft, Color.white);
            if (_dots != null) Object.Destroy(_dots);
            _dots = null;
        }

        // --- key hints at a size of their own (a key row shrinks alone, T-0923) ---------------

        /// A key hint's styles at one scale: the caps, the words, the details, the caps' arrows. Made
        /// once per word size and screen (LookAt).
        public sealed class KeyLook
        {
            public float S;
            public GUIStyle Cap, Word, Detail;
            internal readonly System.Collections.Generic.Dictionary<string, CapParts> Parts = new System.Collections.Generic.Dictionary<string, CapParts>();
            internal readonly Texture2D[] Arrows = new Texture2D[4];

            internal void Drop()
            {
                for (int i = 0; i < Arrows.Length; i++) { if (Arrows[i] != null) Object.Destroy(Arrows[i]); Arrows[i] = null; }
            }
        }

        /// The mode's own size.
        public static KeyLook Full;
        private static readonly System.Collections.Generic.Dictionary<int, KeyLook> _looks = new System.Collections.Generic.Dictionary<int, KeyLook>();

        /// The look at scale `s`, kept by its word size: a row shrinks in whole pixels of its words.
        public static KeyLook LookAt(float s)
        {
            int px = KeyRowLayout.TextPx(KeyRowLayout.WordPx, s, MinPx);
            KeyLook k;
            if (_looks.TryGetValue(px, out k)) return k;
            k = new KeyLook();
            k.S = s;
            k.Cap = Make(_forFont, KeyRowLayout.CapPx, TextAnchor.MiddleCenter, Color.white, s);
            k.Word = Make(_forFont, KeyRowLayout.WordPx, TextAnchor.MiddleLeft, Color.white, s);
            k.Detail = Make(_forFont, KeyRowLayout.WordPx, TextAnchor.MiddleLeft, Grey, s);
            k.Detail.fontStyle = FontStyle.Normal;
            _looks[px] = k;
            return k;
        }

        private static GUIStyle Make(Font font, int px, TextAnchor a, Color c) { return Make(font, px, a, c, S); }

        private static GUIStyle Make(Font font, int px, TextAnchor a, Color c, float s)
        {
            GUIStyle st = new GUIStyle();
            st.font = font;
            st.fontSize = KeyRowLayout.TextPx(px, s, MinPx);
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
        public static float CapWidth(GUIContent c) { return CapWidth(c, Full); }

        public static float CapWidth(GUIContent c, KeyLook k)
        {
            CapParts p = PartsOf(c, k);
            return (p != null ? p.Width : Width(k.Cap, c)) + Mathf.Round(16f * k.S);
        }

        /// A key cap: dark fill, a 1 px light edge, the key's name in white.
        public static void DrawCap(Rect r, GUIContent c) { DrawCap(r, c, Full); }

        public static void DrawCap(Rect r, GUIContent c, KeyLook k) { DrawCap(r, c, k, Color.white); }

        /// The same with its name and edge in `tint`: a cap whose word is under the mouse is
        /// yellow with it (docs/ux.md check 49). White is the cap as it always is.
        public static void DrawCap(Rect r, GUIContent c, KeyLook k, Color tint)
        {
            bool tinted = tint != Color.white;
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            Texture2D white = Texture2D.whiteTexture;
            Color old = GUI.color;
            GUI.color = Faded(CapFill, Fade);
            WinPx.DrawTexture(r, white);
            GUI.color = Faded(tinted ? tint : CapEdge, Fade);
            WinPx.Frame(r, 1f, white);   // each corner once, on the fill's own outline (T-0962)
            GUI.color = tinted ? Faded(tint, old.a) : old;
            try
            {
                CapParts p = PartsOf(c, k);
                if (p == null) { WinPx.Label(r, c, k.Cap); return; }
                // the text runs and the arrows from the left, the whole centred in the cap
                float x = Mathf.Round(r.x + (r.width - p.Width) * 0.5f);
                for (int i = 0; i < p.Count; i++)
                {
                    if (p.Arrow[i] >= 0) DrawArrow(new Rect(x, r.y, p.W[i], r.height), p.Arrow[i], k);
                    else WinPx.Label(new Rect(x, r.y, p.W[i] + 2f, r.height), p.Run[i], k.Cap);
                    x += p.W[i];
                }
            }
            finally { GUI.color = old; }
        }

        // --- a cap's arrows, drawn (ModeKeyText writes them as the arrow characters) -----------

        // A cap's text split into text runs and arrows, made once per distinct cap text and
        // screen size (caps change only when a bind does).
        internal sealed class CapParts
        {
            public int Count;
            public GUIContent[] Run;
            public int[] Arrow;     // -1 a text run, else 0 left, 1 right, 2 up, 3 down
            public float[] W;
            public float Width;
        }

        private static readonly CapParts NoArrows = new CapParts();

        private static int ArrowOf(char ch)
        {
            switch (ch)
            {
                case '\u2190': return 0;
                case '\u2192': return 1;
                case '\u2191': return 2;
                case '\u2193': return 3;
            }
            return -1;
        }

        // Null when the cap has no arrow (then the plain label).
        private static CapParts PartsOf(GUIContent c, KeyLook k)
        {
            if (c == null || string.IsNullOrEmpty(c.text)) return null;
            string t = c.text;
            CapParts p;
            if (!k.Parts.TryGetValue(t, out p))
            {
                p = Split(t, k.Cap);
                if (k.Parts.Count > 256) k.Parts.Clear();   // binds change rarely; never grows unbounded
                k.Parts[t] = p;
            }
            return ReferenceEquals(p, NoArrows) ? null : p;
        }

        private static CapParts Split(string t, GUIStyle cap)
        {
            bool any = false;
            for (int i = 0; i < t.Length; i++) if (ArrowOf(t[i]) >= 0) { any = true; break; }
            if (!any) return NoArrows;
            var runs = new System.Collections.Generic.List<string>();
            var arrows = new System.Collections.Generic.List<int>();
            int start = 0;
            for (int i = 0; i < t.Length; i++)
            {
                int a = ArrowOf(t[i]);
                if (a < 0) continue;
                if (i > start) { runs.Add(t.Substring(start, i - start)); arrows.Add(-1); }
                runs.Add(null);
                arrows.Add(a);
                start = i + 1;
            }
            if (start < t.Length) { runs.Add(t.Substring(start)); arrows.Add(-1); }
            CapParts p = new CapParts();
            p.Count = runs.Count;
            p.Run = new GUIContent[p.Count];
            p.Arrow = arrows.ToArray();
            p.W = new float[p.Count];
            float arrowW = ArrowPx(cap);
            for (int i = 0; i < p.Count; i++)
            {
                if (p.Arrow[i] >= 0) { p.W[i] = arrowW; continue; }
                p.Run[i] = new GUIContent(runs[i]);
                p.W[i] = Mathf.Ceil(cap.CalcSize(p.Run[i]).x);
            }
            for (int i = 0; i < p.Count; i++) p.Width += p.W[i];
            return p;
        }

        // An arrow's box: the cap text's height, about a capital's height.
        private static float ArrowPx(GUIStyle cap) { return Mathf.Max(9f, Mathf.Round(cap.fontSize * 0.95f)); }

        private static void DrawArrow(Rect box, int dir, KeyLook k)
        {
            int px = Mathf.RoundToInt(ArrowPx(k.Cap));
            Texture2D t = ArrowTexture(dir, px, k.Arrows);
            float y = Mathf.Round(box.y + (box.height - px) * 0.5f);
            float x = Mathf.Round(box.x + (box.width - px) * 0.5f);
            // in the cap's own colour (white, or the tint of a cap under the mouse), as its text is
            WinPx.DrawTexture(new Rect(x, y, px, px), t);
        }

        // A white arrow (shaft and head, soft edges) in a px-square texture, one per direction,
        // made once per look (`kept`; a look has one size).
        private static Texture2D ArrowTexture(int dir, int px, Texture2D[] kept)
        {
            if (kept[dir] != null) return kept[dir];
            Texture2D tex = new Texture2D(px, px, TextureFormat.ARGB32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pix = new Color[px * px];
            const int Sub = 4;
            for (int y = 0; y < px; y++)
                for (int x = 0; x < px; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < Sub; sy++)
                        for (int sx = 0; sx < Sub; sx++)
                        {
                            // u along the arrow (0 tail .. 1 tip), v across (-0.5 .. 0.5); y = 0 is the bottom row
                            float fx = (x + (sx + 0.5f) / Sub) / px, fy = (y + (sy + 0.5f) / Sub) / px;
                            float u, v;
                            switch (dir)
                            {
                                case 0: u = 1f - fx; v = fy - 0.5f; break;   // left
                                case 1: u = fx; v = fy - 0.5f; break;        // right
                                case 2: u = fy; v = fx - 0.5f; break;        // up
                                default: u = 1f - fy; v = fx - 0.5f; break;  // down
                            }
                            if (InArrow(u, v)) hit++;
                        }
                    pix[y * px + x] = new Color(1f, 1f, 1f, hit / (float)(Sub * Sub));
                }
            tex.SetPixels(pix);
            tex.Apply(false, false);
            kept[dir] = tex;
            return tex;
        }

        // The arrow's shape in its unit box: a shaft from the tail and a head to the tip.
        private static bool InArrow(float u, float v)
        {
            const float Tail = 0.08f, Tip = 0.94f, Neck = 0.52f, Shaft = 0.075f, Head = 0.36f;
            if (u < Tail || u > Tip) return false;
            if (u < Neck) return Mathf.Abs(v) <= Shaft;
            return Mathf.Abs(v) <= Head * (Tip - u) / (Tip - Neck);
        }

        /// A filled bar with a 1 px black edge (marks, underlines).
        public static void EdgedBar(Rect r, Color c)
        {
            Texture2D white = Texture2D.whiteTexture;
            Color old = GUI.color;
            GUI.color = Faded(Color.black, Fade);
            WinPx.DrawTexture(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), white);
            GUI.color = Faded(c, Fade);
            WinPx.DrawTexture(r, white);
            GUI.color = old;
        }

        /// How much of a block's caps and bars shows while it fades as a whole (the replay bar
        /// stepping aside, T-1601): the block's drawer sets it for its own draw and puts 1 back.
        /// Not GUI.color's alpha: a dimmed key dims its words with that, never its cap.
        public static float Fade = 1f;

        /// `c` at `alpha` of its own alpha.
        public static Color Faded(Color c, float alpha)
        {
            c.a *= alpha;
            return c;
        }

        /// The band of the tool title's line at the top (the mock's 44 px strip).
        public static float TitleBandH { get { return Mathf.Round(44f * S); } }

        /// The mode title at the top centre, on the tool title's line: the word
        /// in white capitals, then a grey detail (may be empty). Widths are the
        /// caller's (measured when the text changes).
        // The tool title's place on screen (Plugin.DrawTitleLine), a frame stamp so it lapses
        // when the title is not drawn.
        private static Rect _tool;
        private static int _toolFrame = -10;

        /// The tool title (FOREST OVERLAY) was drawn here this frame (screen pixels).
        public static void ToolTitleAt(Rect screen)
        {
            _tool = screen;
            _toolFrame = Time.frameCount;
        }

        /// The widest centred mode title that stays clear of the tool title on its line and of
        /// the screen's edges (Data/ModeTitleFit).
        public static float TitleRoom
        {
            get
            {
                bool block = Time.frameCount - _toolFrame <= 2 && _tool.yMin < TitleBandH && _tool.width > 0f;
                return ModeTitleFit.Room(Screen.width, Mathf.Round(40f * S), block, _tool.xMin, _tool.xMax, Mathf.Round(24f * S));
            }
        }

        /// The gap between a mode title's word and its detail.
        public static float TitleGap { get { return Mathf.Round(16f * S); } }

        private static readonly GUIContent MeasureScratch = new GUIContent("");
        /// The title detail's width of a string (for CutMemo; only when the text or room changes).
        public static readonly System.Func<string, float> MeasureTitleDetail = MeasureDetailText;
        private static float MeasureDetailText(string t) { MeasureScratch.text = t; return Width(TitleDetail, MeasureScratch); }

        public static void DrawTitle(GUIContent word, float wordW, GUIContent detail, float detailW)
        {
            float gap = detailW > 0f ? TitleGap : 0f;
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
