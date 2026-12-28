using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The shared look (docs/ui-redesign.md): one palette, one accent
    // colour, rounded panels drawn from textures generated ONCE, a cloned
    // GUISkin that every panel is drawn with, collapsible sections and a
    // hover tooltip.
    //
    // - Skin: Begin() / End() swap GUI.skin around panel drawing only, so
    //   every existing tab (all plain GUI.Button / Toggle / Label calls)
    //   inherits the look without a change, while the HUD, the notice and
    //   the game's own GUI keep the default skin.
    // - Nothing allocates after the first pass: textures, styles and the
    //   skin are built on first use inside OnGUI (GUI.skin needs it); a
    //   tooltip is a GUIContent the caller keeps.
    // - Only layout-free (Rect) controls are provided: that is how the
    //   whole project draws.
    // ------------------------------------------------------------------
    public static class UiKit
    {
        // --- palette ---------------------------------------------------------
        // Yellow on black (decisions.md *Look: yellow on black*): the colours
        // of one Data/UiPalette variant, set by Apply. A switch repaints the
        // same textures in place (styles copied from the skin keep pointing at
        // them) and recolours every style made with Style(), so it shows at
        // once in every tab.
        public static Color PanelBg { get; private set; }
        public static Color CardBg { get; private set; }
        public static Color CardHover { get; private set; }
        public static Color Border { get; private set; }
        public static Color TextColour { get; private set; }
        public static Color DimColour { get; private set; }
        /// Descriptions (UiText.Dim): between TextColour and DimColour.
        public static Color SoftColour { get; private set; }
        /// The one accent: the loading screen's yellow, rgb(229, 197, 1).
        public static Color Accent { get; private set; }
        public static Color AccentDark { get; private set; }
        public static Color AccentHover { get; private set; }
        public static Color OnAccent { get; private set; }
        public static Color Warn { get; private set; }
        /// The HUD's grey for headings and labels drawn over the scene: about
        /// 4.5:1 on the panel's backdrop over bright foliage, where the
        /// window's dim grey measured 2.7-3.4:1 (ux runs 25-28, finding 1).
        public static readonly Color HudDim = new Color(0.72f, 0.72f, 0.72f, 1f);
        /// The fullscreen menu's yellow (the active tab, PRACTICE) and the
        /// HUD title's PRACTICE: one fixed look no palette re-colours, so
        /// the two stay the same yellow (T-0779, forest-ux I-0187).
        public static readonly Color MenuYellow = MenuRows.Yellow;
        private static Color _buttonBorder, _buttonHoverBorder, _field, _widget, _widgetBorder, _tipBg, _tipBorder;

        public static UiPalette Palette { get; private set; }

        /// Every style copied through Style(): recoloured by a palette switch.
        private static readonly List<GUIStyle> Tracked = new List<GUIStyle>();

        static UiKit() { SetColours(UiPalette.Default); }

        private static Color Col(uint c) { return new Color(UiPalette.R(c), UiPalette.G(c), UiPalette.B(c), UiPalette.A(c)); }

        private static void SetColours(UiPalette p)
        {
            Palette = p;
            PanelBg = Col(p.Panel); CardBg = Col(p.Card); CardHover = Col(p.CardHover); Border = Col(p.Border);
            TextColour = Col(p.Text); DimColour = Col(p.Dim); SoftColour = Col(p.Soft);
            Accent = Col(p.Accent); AccentDark = Col(p.AccentDark); AccentHover = Col(p.AccentHover);
            OnAccent = Col(p.OnAccent); Warn = Col(p.Warn);
            _buttonBorder = Col(p.ButtonBorder); _buttonHoverBorder = Col(p.ButtonHoverBorder); _field = Col(p.Field);
            _widget = Col(p.Widget); _widgetBorder = Col(p.WidgetBorder); _tipBg = Col(p.Tip); _tipBorder = Col(p.TipBorder);
        }

        /// Switches the palette: before the first build it only sets the
        /// colours; after it, the textures are repainted in place and every
        /// style's text colour that was one of the old palette's text colours
        /// becomes the new one (UiPalette keeps them distinct, so the match is
        /// exact; a module's own colours - deltas, warnings - are left alone).
        public static void Apply(UiPalette p)
        {
            if (p == null || p == Palette) return;
            if (!_built || _skin == null) { SetColours(p); return; }
            Color[] from = TextTokens();
            SetColours(p);
            Color[] to = TextTokens();
            BuildTextures();
            GUIStyle[] own = { _skin.window, _skin.button, _skin.toggle, _skin.textField, _skin.textArea, _skin.label, _skin.box,
                               _header, _headerSummary, _card, _widgetCard, _outline, _handle, _tip,
                               _primary, _hint, _title };
            for (int i = 0; i < own.Length; i++) Recolour(own[i], from, to);
            for (int i = 0; i < Tracked.Count; i++) Recolour(Tracked[i], from, to);
        }

        /// Apply by variant id (the bridge's way in: `call static:ForestOverlay.Core.UiKit UseVariant warm`).
        public static void UseVariant(string id)
        {
            Apply(UiPalette.Find(id));
        }

        /// A copy of `src` that follows a palette switch: use it for every
        /// style a module builds (instead of new GUIStyle(src)).
        public static GUIStyle Style(GUIStyle src)
        {
            GUIStyle s = new GUIStyle(src);
            if (UiFont.Font != null) SetFont(s, UiFont.Font);
            Tracked.Add(s);
            return s;
        }

        /// A style that keeps the game's skin font (the HUD column: the
        /// contract changes the window, not the HUD).
        public static GUIStyle StylePlain(GUIStyle src)
        {
            GUIStyle s = new GUIStyle(src);
            Tracked.Add(s);
            PlainStyles.Add(s);
            return s;
        }

        // The skin's body size: 0 (follow the skin) unless the game's dynamic font is on.
        private static int BodySize(GUIStyle s) { return UiFont.Font != null ? CrispText.BaseSize(s) : 0; }

        private static readonly List<GUIStyle> PlainStyles = new List<GUIStyle>();

        // A dynamic font draws a style with fontSize 0 at its own import
        // size (gotcha 107): pin the size the style drew at first.
        private static void SetFont(GUIStyle s, Font f)
        {
            if (s.fontSize <= 0) s.fontSize = CrispText.BaseSize(s);
            s.font = f;
        }

        /// The game's font on every style made so far (UiFont, T-0482).
        public static void ApplyFont(Font f)
        {
            for (int i = 0; i < Tracked.Count; i++)
                if (!PlainStyles.Contains(Tracked[i])) SetFont(Tracked[i], f);
        }

        private static Color[] TextTokens()
        {
            return new[] { TextColour, DimColour, SoftColour, Accent, AccentHover, OnAccent, Warn };
        }

        private static void Recolour(GUIStyle s, Color[] from, Color[] to)
        {
            if (s == null) return;
            Recolour(s.normal, from, to); Recolour(s.hover, from, to); Recolour(s.active, from, to); Recolour(s.focused, from, to);
            Recolour(s.onNormal, from, to); Recolour(s.onHover, from, to); Recolour(s.onActive, from, to); Recolour(s.onFocused, from, to);
        }

        private static void Recolour(GUIStyleState st, Color[] from, Color[] to)
        {
            Color c = st.textColor;
            for (int i = 0; i < from.Length; i++)
                if (c == from[i]) { st.textColor = to[i]; return; }
        }

        public const float Pad = 8f;
        private const int CheckSize = 16;
        /// Where the check box starts inside a toggle's rect: a tab that wants its boxes on the same edge as its text starts toggles at -CheckLeft.
        public const float CheckLeft = 3f;
        public const float HeaderH = 24f;

        private static bool _built;
        private static GUISkin _skin;
        private static GUIStyle _header, _headerSummary, _card, _widgetCard,
                                _outline, _handle, _tip, _primary, _hint, _title;
        private static Texture2D _tAccentFlat;
        private static Texture2D _tPanel, _tCard, _tCardHover, _tWidget, _tButton, _tButtonHover, _tButtonOn,
                                 _tPrimary, _tPrimaryHover, _tField, _tCheckOff, _tCheckOn, _tCheckOffHover,
                                 _tCheckOnHover, _tOutline, _tHandle, _tTip;

        // --- textures ------------------------------------------------------------

        /// A rounded rectangle with an optional border, anti-aliased, for a
        /// 9-slice style (border = radius + 1). size: the texture's side.
        private static Texture2D Rounded(Texture2D reuse, int size, int radius, Color fill, Color border, int borderPx)
        {
            Texture2D t = Tex(reuse, size);
            float half = size * 0.5f;
            float inner = half - radius;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - half) - inner;
                    float qy = Mathf.Abs(y + 0.5f - half) - inner;
                    float sd = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                               + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float cover = Mathf.Clamp01(0.5f - sd);
                    float fillAmt = borderPx > 0 ? Mathf.Clamp01(0.5f - (sd + borderPx)) : 1f;
                    Color c = Color.Lerp(border, fill, fillAmt);
                    c.a *= cover;
                    px[y * size + x] = c;
                }
            }
            t.SetPixels(px);
            t.Apply(false, false);   // kept readable: a palette switch repaints it (all are 32 px or less)
            return t;
        }

        /// `reuse` when it is already this size (a palette switch repaints it,
        /// so styles holding it follow), else a new texture.
        private static Texture2D Tex(Texture2D reuse, int size)
        {
            if (reuse != null && reuse.width == size) return reuse;
            Texture2D t = new Texture2D(size, size, TextureFormat.ARGB32, false, true);   // linear: as sRGB the game darkened them (yellow came out orange, #E28903)
            t.hideFlags = HideFlags.HideAndDontSave;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        private static Texture2D Flat(Texture2D reuse, Color c)
        {
            Texture2D t = Tex(reuse, 1);
            t.SetPixel(0, 0, c);
            t.Apply(false, false);   // kept readable: a palette switch repaints it (all are 32 px or less)
            return t;
        }

        /// The checkbox: a 16x16 square texture, drawn unscaled and centred in
        /// its row by Toggle (T-0021: drawn by the toggle style it was stretched
        /// to the row's 20 / 22 px, so boxes came out wider than tall). An
        /// outline when off, a solid yellow square when on (author, 2026-10-11).
        private static Texture2D Check(Texture2D reuse, bool on, bool hover, int w)
        {
            float sc = w / (float)CheckSize;   // drawn at the device-pixel size (T-0593), the shape scaled with it
            float r = R(3) * sc;
            Texture2D t = Tex(reuse, w);
            Color fill = on ? (hover ? AccentHover : Accent) : (hover ? new Color(1f, 1f, 1f, 0.06f) : new Color(0f, 0f, 0f, 0f));
            Color edge = on ? (hover ? AccentHover : Accent) : (hover ? TextColour : DimColour);
            float inner = w * 0.5f - r;
            Color[] px = new Color[w * w];
            for (int y = 0; y < w; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - w * 0.5f) - inner;
                    float qy = Mathf.Abs(y + 0.5f - w * 0.5f) - inner;
                    float sd = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                               + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                    float cover = Mathf.Clamp01(0.5f - sd);
                    float fa = Mathf.Clamp01(0.5f - (sd + 1.5f * sc));
                    Color c = Color.Lerp(edge, fill, fa);
                    c.a *= cover;
                    px[y * w + x] = c;
                }
            }
            t.SetPixels(px);
            t.Apply(false, false);   // kept readable: a palette switch repaints it (all are 32 px or less)
            return t;
        }

        // --- build ---------------------------------------------------------------

        // The corner radius: none in a square palette (the mockup's look, T-0593).
        private static int R(int radius) { return Palette != null && Palette.Square ? 0 : radius; }

        private static int _checkN = CheckSize;   // the check boxes' side in device pixels now

        // The four check box images at `n` device pixels: one texel is one screen pixel (T-0593).
        private static void BuildChecks(int n)
        {
            if (_tCheckOff != null && _tCheckOff.width != n)
            {
                UnityEngine.Object.Destroy(_tCheckOff); UnityEngine.Object.Destroy(_tCheckOffHover);
                UnityEngine.Object.Destroy(_tCheckOn); UnityEngine.Object.Destroy(_tCheckOnHover);
                _tCheckOff = _tCheckOffHover = _tCheckOn = _tCheckOnHover = null;
            }
            _checkN = n;
            _tCheckOff = Check(_tCheckOff, false, false, n);
            _tCheckOffHover = Check(_tCheckOffHover, false, true, n);
            _tCheckOn = Check(_tCheckOn, true, false, n);
            _tCheckOnHover = Check(_tCheckOnHover, true, true, n);
        }

        /// Paints every texture in the current colours, reusing the ones
        /// already made (Apply calls it again on a switch).
        private static void BuildTextures()
        {
            _tPanel = Rounded(_tPanel, 32, R(8), PanelBg, Border, 1);
            _tCard = Rounded(_tCard, 24, R(5), CardBg, CardBg, 0);
            _tCardHover = Rounded(_tCardHover, 24, R(5), CardHover, CardHover, 0);
            _tWidget = Rounded(_tWidget, 24, R(6), _widget, _widgetBorder, 1);
            _tButton = Rounded(_tButton, 24, R(5), CardBg, _buttonBorder, 1);
            _tButtonHover = Rounded(_tButtonHover, 24, R(5), CardHover, _buttonHoverBorder, 1);
            _tButtonOn = Rounded(_tButtonOn, 24, R(5), AccentDark, Accent, 1);
            _tPrimary = Rounded(_tPrimary, 24, R(5), Accent, Accent, 0);
            _tPrimaryHover = Rounded(_tPrimaryHover, 24, R(5), AccentHover, Accent, 0);
            _tField = Rounded(_tField, 24, R(4), _field, _buttonBorder, 1);
            BuildChecks(_checkN);
            _tOutline = Rounded(_tOutline, 24, R(4), new Color(0f, 0f, 0f, 0f), Accent, 2);
            _tHandle = Rounded(_tHandle, 16, R(4), Accent, Accent, 0);
            _tTip = Rounded(_tTip, 24, R(5), _tipBg, _tipBorder, 1);
            _tAccentFlat = Flat(_tAccentFlat, Accent);
        }

        private static void StyleState(GUIStyleState s, Texture2D bg, Color text)
        {
            s.background = bg;
            s.textColor = text;
        }

        private static Texture2D Solid(Color c)
        {
            Texture2D t = new Texture2D(1, 1, TextureFormat.ARGB32, false, true);   // linear, as Tex (T-0905)
            t.hideFlags = HideFlags.HideAndDontSave;
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        private static void FlatScroll(GUIStyle bar, GUIStyle thumb, GUIStyle less, GUIStyle more, bool vertical)
        {
            Texture2D track = Solid(new Color(1f, 1f, 1f, 0.06f)), block = Solid(new Color(1f, 1f, 1f, 0.40f)), hot = Solid(MenuRows.Hover);
            StyleState(bar.normal, track, TextColour); StyleState(bar.hover, track, TextColour);
            StyleState(bar.active, track, TextColour); StyleState(bar.focused, track, TextColour);
            StyleState(thumb.normal, block, TextColour); StyleState(thumb.hover, hot, TextColour);
            StyleState(thumb.active, hot, TextColour); StyleState(thumb.focused, block, TextColour);
            bar.border = new RectOffset(0, 0, 0, 0); thumb.border = new RectOffset(0, 0, 0, 0);
            bar.margin = new RectOffset(0, 0, 0, 0); thumb.margin = new RectOffset(0, 0, 0, 0);
            bar.padding = new RectOffset(0, 0, 0, 0); thumb.padding = new RectOffset(0, 0, 0, 0);
            bar.overflow = new RectOffset(0, 0, 0, 0); thumb.overflow = new RectOffset(0, 0, 0, 0);
            if (vertical) { bar.fixedWidth = 8f; thumb.fixedWidth = 8f; thumb.fixedHeight = 0f; bar.fixedHeight = 0f; }
            else { bar.fixedHeight = 8f; thumb.fixedHeight = 8f; thumb.fixedWidth = 0f; bar.fixedWidth = 0f; }
            GUIStyle[] ends = { less, more };
            for (int i = 0; i < ends.Length; i++)
            {
                GUIStyle b = ends[i];
                StyleState(b.normal, null, TextColour); StyleState(b.hover, null, TextColour);
                StyleState(b.active, null, TextColour); StyleState(b.focused, null, TextColour);
                b.fixedWidth = 0f; b.fixedHeight = 0f;
                b.border = new RectOffset(0, 0, 0, 0); b.margin = new RectOffset(0, 0, 0, 0);
                b.padding = new RectOffset(0, 0, 0, 0); b.overflow = new RectOffset(0, 0, 0, 0);
            }
        }

        /// Builds the textures, styles and skin once. Call inside OnGUI.
        public static void Ensure()
        {
            if (_built) return;
            _built = true;   // set first: a throw below must not rebuild (and leak) every pass

            BuildTextures();

            GUISkin src = GUI.skin;
            _skin = UnityEngine.Object.Instantiate(src) as GUISkin;
            if (_skin == null) return;
            _skin.hideFlags = HideFlags.HideAndDontSave;

            // Window: rounded, title top-left.
            GUIStyle w = _skin.window;
            StyleState(w.normal, _tPanel, TextColour);
            StyleState(w.onNormal, _tPanel, TextColour);
            StyleState(w.hover, _tPanel, TextColour);
            StyleState(w.onHover, _tPanel, TextColour);
            StyleState(w.active, _tPanel, TextColour);
            StyleState(w.onActive, _tPanel, TextColour);
            StyleState(w.focused, _tPanel, TextColour);
            StyleState(w.onFocused, _tPanel, TextColour);
            w.border = new RectOffset(10, 10, 10, 10);
            w.padding = new RectOffset(10, 10, 28, 10);
            w.alignment = TextAnchor.UpperLeft;
            w.contentOffset = new Vector2(2f, -22f);   // the title draws inside padding.top (28): pull it into the header band, above the tab strip (y 26)
            w.fontStyle = FontStyle.Bold;
            w.fontSize = 13;

            // Button
            GUIStyle b = _skin.button;
            StyleState(b.normal, _tButton, TextColour);
            StyleState(b.hover, _tButtonHover, TextColour);
            StyleState(b.active, _tButtonOn, TextColour);
            StyleState(b.focused, _tButton, TextColour);
            StyleState(b.onNormal, _tButtonOn, TextColour);
            StyleState(b.onHover, _tButtonOn, TextColour);
            StyleState(b.onActive, _tButtonOn, TextColour);
            StyleState(b.onFocused, _tButtonOn, TextColour);
            b.border = new RectOffset(7, 7, 7, 7);
            b.padding = new RectOffset(10, 10, 3, 3);
            b.margin = new RectOffset(0, 0, 0, 0);
            b.alignment = TextAnchor.MiddleCenter;

            // Toggle: our checkbox
            GUIStyle t = _skin.toggle;
            // The label only, centred on the row: Toggle draws the box itself.
            StyleState(t.normal, null, TextColour);
            StyleState(t.hover, null, TextColour);
            StyleState(t.active, null, TextColour);
            StyleState(t.focused, null, TextColour);
            StyleState(t.onNormal, null, TextColour);
            StyleState(t.onHover, null, TextColour);
            StyleState(t.onActive, null, TextColour);
            StyleState(t.onFocused, null, TextColour);
            t.border = new RectOffset(0, 0, 0, 0);
            t.padding = new RectOffset((int)CheckLeft + CheckSize + 5, 0, 0, 0);
            t.overflow = new RectOffset(0, 0, 0, 0);
            t.alignment = TextAnchor.MiddleLeft;
            t.imagePosition = ImagePosition.ImageLeft;

            // Text fields
            GUIStyle f = _skin.textField;
            StyleState(f.normal, _tField, TextColour);
            StyleState(f.hover, _tField, TextColour);
            StyleState(f.focused, _tField, TextColour);
            StyleState(f.active, _tField, TextColour);
            StyleState(f.onNormal, _tField, TextColour);
            StyleState(f.onHover, _tField, TextColour);
            StyleState(f.onFocused, _tField, TextColour);
            StyleState(f.onActive, _tField, TextColour);
            f.border = new RectOffset(6, 6, 6, 6);
            f.padding = new RectOffset(6, 6, 3, 3);
            GUIStyle a = _skin.textArea;
            StyleState(a.normal, _tField, TextColour);
            StyleState(a.hover, _tField, TextColour);
            StyleState(a.focused, _tField, TextColour);
            StyleState(a.active, _tField, TextColour);
            StyleState(a.onNormal, _tField, TextColour);
            StyleState(a.onHover, _tField, TextColour);
            StyleState(a.onFocused, _tField, TextColour);
            StyleState(a.onActive, _tField, TextColour);
            a.border = new RectOffset(6, 6, 6, 6);
            a.padding = new RectOffset(6, 6, 4, 4);

            // Labels and boxes
            _skin.label.normal.textColor = TextColour;
            StyleState(_skin.box.normal, _tCard, TextColour);
            _skin.box.border = new RectOffset(6, 6, 6, 6);

            // Scroll bars: a flat square block on a faint track, no arrows (T-0622, the okayed mock).
            FlatScroll(_skin.verticalScrollbar, _skin.verticalScrollbarThumb, _skin.verticalScrollbarUpButton, _skin.verticalScrollbarDownButton, true);
            FlatScroll(_skin.horizontalScrollbar, _skin.horizontalScrollbarThumb, _skin.horizontalScrollbarLeftButton, _skin.horizontalScrollbarRightButton, false);

            // Sliders: a visible track and a bright block on the black menu (T-0627)
            Texture2D bar = new Texture2D(1, 16);
            bar.hideFlags = HideFlags.HideAndDontSave;
            for (int py = 0; py < 16; py++) bar.SetPixel(0, py, py >= 6 && py < 10 ? new Color(1f, 1f, 1f, 0.45f) : new Color(0f, 0f, 0f, 0f));
            bar.Apply();
            Texture2D knob = Solid(new Color(1f, 1f, 1f, 0.92f)), knobHot = Solid(MenuRows.Yellow);
            GUIStyle hs = _skin.horizontalSlider, ht = _skin.horizontalSliderThumb;
            StyleState(hs.normal, bar, TextColour); StyleState(hs.hover, bar, TextColour); StyleState(hs.active, bar, TextColour); StyleState(hs.focused, bar, TextColour);
            hs.border = new RectOffset(0, 0, 6, 6); hs.padding = new RectOffset(0, 0, 0, 0); hs.margin = new RectOffset(0, 0, 0, 0); hs.fixedHeight = 0f;
            StyleState(ht.normal, knob, TextColour); StyleState(ht.hover, knobHot, TextColour); StyleState(ht.active, knobHot, TextColour); StyleState(ht.focused, knob, TextColour);
            ht.border = new RectOffset(0, 0, 0, 0); ht.padding = new RectOffset(0, 0, 0, 0); ht.overflow = new RectOffset(0, 0, 0, 0);
            ht.fixedWidth = 10f; ht.fixedHeight = 16f;

            // Our own named styles
            _header = new GUIStyle(b);
            StyleState(_header.normal, _tCard, TextColour);
            StyleState(_header.hover, _tCardHover, TextColour);
            StyleState(_header.active, _tCardHover, TextColour);
            _header.alignment = TextAnchor.MiddleLeft;
            _header.padding = new RectOffset(26, 8, 2, 2);
            _header.fontStyle = FontStyle.Bold;

            _headerSummary = new GUIStyle(_skin.label);
            _headerSummary.alignment = TextAnchor.MiddleRight;
            _headerSummary.normal.textColor = DimColour;
            _headerSummary.fontSize = BodySize(_headerSummary);   // body size, as every hint (T-0324)

            _card = new GUIStyle(_skin.box);
            StyleState(_card.normal, _tCard, TextColour);
            _card.border = new RectOffset(6, 6, 6, 6);

            _widgetCard = new GUIStyle(_skin.box);
            StyleState(_widgetCard.normal, _tWidget, TextColour);
            _widgetCard.border = new RectOffset(8, 8, 8, 8);

            _outline = new GUIStyle(_skin.box);
            StyleState(_outline.normal, _tOutline, TextColour);
            _outline.border = new RectOffset(6, 6, 6, 6);

            _handle = new GUIStyle(_skin.box);
            StyleState(_handle.normal, _tHandle, TextColour);
            _handle.border = new RectOffset(5, 5, 5, 5);

            _tip = new GUIStyle(_skin.box);
            StyleState(_tip.normal, _tTip, TextColour);
            _tip.border = new RectOffset(7, 7, 7, 7);
            _tip.padding = new RectOffset(8, 8, 5, 5);
            _tip.wordWrap = true;
            _tip.alignment = TextAnchor.UpperLeft;
            _tip.fontSize = BodySize(_tip);

            _primary = new GUIStyle(b);
            StyleState(_primary.normal, _tPrimary, OnAccent);
            StyleState(_primary.hover, _tPrimaryHover, OnAccent);
            StyleState(_primary.active, _tPrimaryHover, OnAccent);
            _primary.fontStyle = FontStyle.Bold;

            _hint = new GUIStyle(_skin.label);
            _hint.normal.textColor = DimColour;
            _hint.fontSize = BodySize(_hint);   // the body's size: hints and descriptions are read, not skimmed (T-0324, XAG 101)
            _hint.wordWrap = true;

            _title = new GUIStyle(_skin.label);
            _title.fontStyle = FontStyle.Bold;
            _title.fontSize = 13;
        }

        // --- styles --------------------------------------------------------------
        public static GUISkin Skin { get { Ensure(); return _skin; } }
        public static Texture2D AccentTexture { get { Ensure(); return _tAccentFlat; } }
        public static GUIStyle Card { get { Ensure(); return _card; } }
        public static GUIStyle WidgetCard { get { Ensure(); return _widgetCard; } }
        public static GUIStyle Outline { get { Ensure(); return _outline; } }
        public static GUIStyle Handle { get { Ensure(); return _handle; } }
        public static GUIStyle Primary { get { Ensure(); return _primary; } }
        public static GUIStyle HintStyle { get { Ensure(); return _hint; } }
        public static GUIStyle Title { get { Ensure(); return _title; } }

        /// Swaps in the overlay skin; pass the result to End. Never throws.
        public static GUISkin Begin()
        {
            GUISkin prev = GUI.skin;
            try { Ensure(); if (_skin != null) GUI.skin = _skin; }
            catch (Exception) { }
            return prev;
        }

        public static void End(GUISkin previous)
        {
            if (previous != null) GUI.skin = previous;
        }

        // --- controls --------------------------------------------------------------

        private static readonly GUIContent _toggleText = new GUIContent();

        /// A checkbox: every GUI.Toggle in the plugin goes through here (the
        /// skin's toggle style draws only the label). The box is a 16x16 square
        /// centred on the row whatever the row's height. Another style (a
        /// toggle drawn as a button) or the default skin passes straight through.
        public static bool Toggle(Rect r, bool value, string text)
        {
            _toggleText.text = text;
            return Toggle(r, value, _toggleText, GUI.skin.toggle);
        }

        public static bool Toggle(Rect r, bool value, GUIContent content)
        {
            return Toggle(r, value, content, GUI.skin.toggle);
        }

        public static bool Toggle(Rect r, bool value, string text, GUIStyle style)
        {
            _toggleText.text = text;
            return Toggle(r, value, _toggleText, style);
        }

        public static bool Toggle(Rect r, bool value, GUIContent content, GUIStyle style)
        {
            bool now = WinPx.Toggle(r, value, content, style);
            if (!_built || _skin == null || GUI.skin != _skin || style != _skin.toggle) return now;
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return now;
            bool hover = GUI.enabled && r.Contains(WinPx.Mouse);
            int n = IconImage.PixelSide(CheckSize, WinPx.K, 12);
            if (n != _checkN) BuildChecks(n);
            Texture2D box = now ? (hover ? _tCheckOnHover : _tCheckOn) : (hover ? _tCheckOffHover : _tCheckOff);
            Color old = GUI.color;
            if (!GUI.enabled) GUI.color = new Color(old.r, old.g, old.b, old.a * 0.5f);
            float k = WinPx.K;
            WinPx.DrawTexturePx(new Rect(WinPx.PxOf(r.x + CheckLeft), Mathf.Floor((r.y + r.height * 0.5f) * k - n * 0.5f + 0.5f), n, n), box);
            GUI.color = old;
            return now;
        }

        /// The main call to action.
        public static bool PrimaryButton(Rect r, GUIContent c)
        {
            return WinPx.Button(r, c, Primary);
        }

        public static GUIContent C(string text)
        {
            return new GUIContent(text);
        }

        public static GUIContent C(string text, string tip)
        {
            return new GUIContent(text, tip);
        }

        // --- collapsible sections ---------------------------------------------------

        private static readonly Dictionary<string, bool> Open = new Dictionary<string, bool>();

        public static bool IsOpen(string id, bool defaultOpen)
        {
            bool v;
            return Open.TryGetValue(id, out v) ? v : defaultOpen;
        }

        /// A section header at (x, y): a click opens / closes it. Returns
        /// whether it is open; y moves past the header. `summary` (may be
        /// null) is a short dim state on the right ("off", "3 states") and
        /// `tip` (may be null) explains the section on hover.
        public static bool Section(float x, ref float y, float w, string id, GUIContent title,
                                   GUIContent summary, GUIContent tip, bool defaultOpen)
        {
            Ensure();
            bool open = IsOpen(id, defaultOpen);
            Rect r = new Rect(x, y, w, HeaderH);
            // Headers in capitals like the game's menus (the mockup's look, T-0593).
            if (WinPx.Button(r, Capitals(title), _header)) { open = !open; Open[id] = open; }

            // The chevron: accent, drawn by hand (a text glyph may be missing from the font).
            DrawChevron(r.x + 10f, r.y + HeaderH * 0.5f, open);
            if (summary != null && !string.IsNullOrEmpty(summary.text))
                WinPx.Label(new Rect(r.x + 8f, r.y, r.width - 16f, r.height), summary, _headerSummary);
            if (tip != null) Hint(r, tip);
            y += HeaderH + 4f;
            return open;
        }

        // Each header's capital form, made once per header (titles are cached GUIContents).
        private static readonly Dictionary<GUIContent, GUIContent> Caps = new Dictionary<GUIContent, GUIContent>();
        private static readonly Dictionary<GUIContent, string> CapsFor = new Dictionary<GUIContent, string>();

        private static GUIContent Capitals(GUIContent title)
        {
            if (title == null || Palette == null || !Palette.Square) return title;
            GUIContent c;
            string was;
            if (Caps.TryGetValue(title, out c) && CapsFor.TryGetValue(title, out was) && ReferenceEquals(was, title.text)) return c;
            if (c == null) { c = new GUIContent(""); Caps[title] = c; }
            c.text = (title.text ?? "").ToUpperInvariant();
            c.tooltip = title.tooltip;
            CapsFor[title] = title.text;
            return c;
        }

        public static bool Section(float x, ref float y, float w, string id, GUIContent title, bool defaultOpen)
        {
            return Section(x, ref y, w, id, title, null, null, defaultOpen);
        }

        private static void DrawChevron(float cx, float cy, bool open)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            Chevron.Draw(cx, cy, 12f, Accent, open ? ChevronDir.Down : ChevronDir.Right);   // anti-aliased (T-0701)
        }

        // --- hover tooltip ----------------------------------------------------------

        private const float TipDelay = 0.35f;
        private const float TipMaxW = 280f;
        private static GUIContent _tipHover;      // hovered this pass
        private static Vector2 _tipRowTop, _tipRowBottom;   // HintAbove: the hovered row's edges, unclipped
        private static bool _tipByRow;
        private static Vector2 _tipAt;          // the mouse, unclipped (Unclip)
        private static GUIContent _tipShown;      // what the delay is timing
        private static float _tipSince;

        /// Registers a tooltip for `r`: shown near the mouse after a short
        /// delay by DrawTip, which the window calls last. Cheap; no
        /// allocation. Put the tip in a GUIContent the caller keeps.
        public static void Hint(Rect r, GUIContent tip)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint || tip == null || string.IsNullOrEmpty(tip.text)) return;
            if (!r.Contains(WinPx.Mouse)) return;
            _tipHover = tip;
            _tipByRow = false;
            _tipBeside = false;
            _tipAt = Unclip(e.mousePosition);   // GUI space as drawn: pixels in the F2 window (WinPx)
        }

        /// As Hint, for a grey word that says why it cannot act (Data/GreyHint, the one rule; I-1613, T-2643):
        /// the tip stands on the word's own line in the free space from `fromX` (after the line's last word)
        /// to `toX`, wrapped to that width where one line does not fit, and inside the free band from
        /// `bandTop` to `bandBottom` (what the rows over and under the line leave), so it covers no row.
        /// All in the caller's units. Less free width than GreyHint.MinFree: placed as Hint places it.
        public static void HintBeside(Rect r, GUIContent tip, float fromX, float toX, float bandTop, float bandBottom)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint || tip == null || string.IsNullOrEmpty(tip.text)) return;
            if (!r.Contains(WinPx.Mouse)) return;
            _tipHover = tip;
            _tipByRow = false;
            _tipAt = Unclip(e.mousePosition);
            _tipBeside = toX - fromX >= GreyHint.MinFree;
            if (!_tipBeside) return;
            _tipBesideW = MenuRows.Width(tip, TipSize, false) + 2f * TipPadX + GreyHint.Slack;   // a little slack: one line
            float k = WinPx.K;
            _tipRowTop = Unclip(new Vector2(fromX * k, r.y * k));
            _tipRowBottom = Unclip(new Vector2(toX * k, r.yMax * k));   // x: the free space's end
            _tipBand = new Vector2(Unclip(new Vector2(0f, bandTop * k)).y, Unclip(new Vector2(0f, bandBottom * k)).y);
        }
        private static bool _tipBeside;
        private static float _tipBesideW;
        private static Vector2 _tipBand;   // HintBeside: the free band's top and bottom, unclipped

        /// As Hint, for a list row: the tip sits over the rows ABOVE `r`, not under the pointer, so the row the
        /// runner moves to next stays readable (the Values rows, T-0890 faults); below `r` only where there is no room above.
        public static void HintAbove(Rect r, GUIContent tip)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint || tip == null || string.IsNullOrEmpty(tip.text)) return;
            if (!r.Contains(WinPx.Mouse)) return;
            _tipHover = tip;
            _tipAt = Unclip(e.mousePosition);
            // `r` is in window units, Unclip works in pixels as drawn (as e.mousePosition): scale by WinPx.K
            _tipRowTop = Unclip(new Vector2(r.x * WinPx.K, r.y * WinPx.K));
            _tipRowBottom = Unclip(new Vector2(r.x * WinPx.K, r.yMax * WinPx.K));
            _tipByRow = true;
            _tipBeside = false;
        }

        /// A local GUI point as the sum of it and every window / group /
        /// scroll offset above it: the space GUI.matrix scales (T-0324).
        /// GUIToScreenPoint scales the point but not the offsets (seen live
        /// in the scaled F2 window), so the scaled part comes back off. At
        /// scale 1 this is GUIToScreenPoint itself - the F2 window draws at
        /// identity (T-0360), so there it is exact for a point in pixels.
        public static Vector2 Unclip(Vector2 local)
        {
            float k = GUI.matrix.m00;
            Vector2 p = GUIUtility.GUIToScreenPoint(local);
            return k > 0.999f && k < 1.001f ? p : p - (k - 1f) * local;
        }

        /// Hover tip for a control that carries its own GUIContent.tooltip text.
        public static void Hint(Rect r, string tipText, GUIContent cache)
        {
            if (cache == null) return;
            if (!ReferenceEquals(cache.text, tipText)) cache.text = tipText;
            Hint(r, cache);
        }

        /// Draws the pending tip, if any, on top of everything in the
        /// current GUI space; `bounds` keeps it inside the window.
        public static void DrawTip(Rect bounds)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            GUIContent tip = _tipHover;
            _tipHover = null;
            if (tip == null) { _tipShown = null; return; }
            if (!ReferenceEquals(tip, _tipShown)) { _tipShown = tip; _tipSince = Time.unscaledTime; return; }
            if (Time.unscaledTime - _tipSince < TipDelay) return;

            Ensure();
            Vector2 local = (_tipAt - Unclip(Vector2.zero)) / WinPx.K;   // window units in the F2 window
            float w = Mathf.Min(TipMaxW, bounds.width - 12f);
            // The kit's look (T-0814, the closing review's one system): a near-black box with the
            // 1 px grey edge, the kit's font - not the old rounded grey box.
            GUIStyle text = MenuRows.Wrap(TipSize);
            float h = WinPx.CalcHeight(text, tip, w - 2f * TipPadX) + 2f * TipPadY;
            float x = local.x + 14f, y = local.y + 20f;
            if (_tipBeside)
            {
                // on the word's own line after its last word, wrapped to the free width, inside the free band (GreyHint)
                Vector2 origin = Unclip(Vector2.zero);
                float top = (_tipRowTop.y - origin.y) / WinPx.K, bottom = (_tipRowBottom.y - origin.y) / WinPx.K;
                x = (_tipRowTop.x - origin.x) / WinPx.K;
                w = GreyHint.Width(_tipBesideW, (_tipRowBottom.x - origin.x) / WinPx.K - x);
                h = WinPx.CalcHeight(text, tip, w - 2f * TipPadX) + 2f * TipPadY;
                y = GreyHint.Top(top, bottom, h, (_tipBand.x - origin.y) / WinPx.K, (_tipBand.y - origin.y) / WinPx.K);
            }
            else if (_tipByRow)
            {
                Vector2 origin = Unclip(Vector2.zero);
                float top = (_tipRowTop.y - origin.y) / WinPx.K, bottom = (_tipRowBottom.y - origin.y) / WinPx.K;
                y = top - h - 2f;
                if (y < bounds.y + 4f) y = bottom + 2f;   // no room above: under the row
            }
            if (x + w > bounds.xMax - 4f) x = bounds.xMax - 4f - w;
            if (y + h > bounds.yMax - 4f) y = _tipByRow ? bounds.yMax - 4f - h : local.y - h - 6f;
            if (x < bounds.x + 4f) x = bounds.x + 4f;
            if (y < bounds.y + 4f) y = bounds.y + 4f;
            Rect box = new Rect(x, y, w, h);
            MenuRows.Fill(box, MenuRows.BoxBg);
            MenuRows.Frame(box, MenuRows.BoxEdge);
            MenuRows.TextWrapped(new Rect(x + TipPadX, y + TipPadY, w - 2f * TipPadX, h - 2f * TipPadY), tip, TipSize, TipText);
        }

        private const int TipSize = GreyHint.TextSize;
        private const float TipPadX = GreyHint.PadX, TipPadY = GreyHint.PadY;
        private static readonly Color TipText = new Color(1f, 1f, 1f, 0.86f);
    }
}
