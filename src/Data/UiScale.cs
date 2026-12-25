using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // How the placed HUD pieces follow the screen (T-0318, author
    // 2026-10-11). Every saved position and size (HUD column, free values,
    // splits panel, results panel, run code box) is in REFERENCE pixels:
    // the pixels of the screen the layout was made at. That is why an old
    // config needs no migration of its numbers - the first load simply
    // records the current screen as the reference (SetReference), and the
    // numbers mean exactly what they did.
    //
    // At another screen the pieces are drawn in a VIRTUAL screen (VW x VH):
    //   - sizes follow (default): the GUI is scaled by F = screenH / RefH,
    //     so the look is the same at every resolution; VW = screenW / F,
    //     VH = screenH / F (VH = RefH);
    //   - sizes in pixels (option): F = 1, VW x VH is the screen itself.
    // A position keeps its place relative to the frame either way:
    // PosX(r) = r * VW / RefW (and Y), ToRefX / ToRefY go back for saving.
    // The finish screen, the timer panel, the input overlay and the placed values
    // go by the room beside them instead, so the middle and the right side hold on
    // a screen of another shape: PosX(r, w), ToRefX(v, w) (T-1615, T-1619). Save x
    // last, with the width it will be read back with.
    // A negative value is a sentinel (-1: centred / docked) and stays as is.
    // Pure and allocation free; linked into the tests.
    // ------------------------------------------------------------------
    public sealed class UiScale
    {
        public const float MinFactor = 0.25f, MaxFactor = 4f;

        public int RefW, RefH;
        /// True: sizes follow the screen height. False: sizes stay pixels.
        public bool SizesFollow = true;

        /// The screen the default look was drawn at (the HUD mock, 1080 high).
        public const int DefaultRefH = 1080;

        /// The reference of a new install (T-1652): the defaults are 1080p pixels, so they are kept as made
        /// on a 1080-high screen of this one's shape. An install that was there keeps the screen's own size.
        public static int NewInstallRefW(int sw, int sh)
        {
            return sw < 1 || sh < 1 ? 1920 : Math.Max(1, (int)Math.Round((double)sw * DefaultRefH / sh));
        }

        /// The GUI scale (1 when sizes are pixels or no reference yet).
        public float F = 1f;
        /// The screen the pieces are drawn in (screen / F).
        public float VW, VH;

        private int _sw, _sh, _refW, _refH;
        private bool _follow, _have;

        public bool HasReference { get { return RefW > 0 && RefH > 0; } }

        public void SetReference(int w, int h)
        {
            RefW = w;
            RefH = h;
            _have = false;
        }

        /// Recomputes for this frame's screen; true when the result changed
        /// (a resolution change, or the option flipped). Cheap enough for
        /// every OnGUI pass.
        public bool Update(int sw, int sh)
        {
            if (sw < 1) sw = 1;
            if (sh < 1) sh = 1;
            if (_have && sw == _sw && sh == _sh && _refW == RefW && _refH == RefH && _follow == SizesFollow) return false;
            _have = true;
            _sw = sw; _sh = sh; _refW = RefW; _refH = RefH; _follow = SizesFollow;
            F = HasReference && SizesFollow ? Clamp((float)sh / RefH) : 1f;
            VW = sw / F;
            VH = sh / F;
            return true;
        }

        /// The settings window (T-0324, author 2026-10-15) is laid out in
        /// pixels of a 768-high screen and scaled by the screen's height
        /// above that, so its text reads the same at every resolution (body
        /// ~18 px at 1080p, XAG 101). Never below 1: 1366 x 768 is the
        /// smallest supported screen. Not tied to SizesFollow (the HUD's).
        public const int WindowRefH = 768;

        public static float WindowFactor(int screenH)
        {
            return screenH <= WindowRefH ? 1f : Clamp((float)screenH / WindowRefH);
        }

        /// A window length in screen pixels, on a whole pixel (T-0360: the
        /// window draws at identity, its rects' corners snapped so text and
        /// edges land on pixels).
        public static float WindowPx(float units, float k)
        {
            return (float)Math.Floor(units * k + 0.5f);
        }

        /// A window font size in pixels (T-0360): rounded DOWN, so text is
        /// never wider than the stretched 768p text it replaces - a fixed
        /// one-line label that fit at v0.24.300 still fits (nothing clipped).
        /// The 0.01 keeps an exact product (13 x 2 = 26) from flooring to 25.
        public static int WindowFontPx(int size, float k)
        {
            if (k == 1f || size <= 0) return size;
            int px = (int)Math.Floor(size * k + 0.01f);
            return px < 1 ? 1 : px;
        }

        /// The least size whose WindowFontPx is `minPx` or more: a key hint's floor (docs/ux.md check 50,
        /// never under 11 px), `size` itself where that already holds.
        public static int AtLeastPx(int size, float k, int minPx)
        {
            int s = size;
            while (WindowFontPx(s, k) < minPx && s < size * 4) s++;
            return s;
        }

        private static float Clamp(float f)
        {
            return f < MinFactor ? MinFactor : f > MaxFactor ? MaxFactor : f;
        }

        /// A saved (reference) x in the virtual screen; negative stays.
        public float PosX(float r)
        {
            return r < 0f || !HasReference ? r : r * VW / RefW;
        }

        public float PosY(float r)
        {
            return r < 0f || !HasReference ? r : r * VH / RefH;
        }

        /// As PosX for a piece `w` wide, by the room it can move in, not its left edge: in the middle
        /// at the reference it is in the middle on a screen of any shape, against a side it stays there.
        public float PosX(float r, float w)
        {
            if (r < 0f || !HasReference || RefW - w < 1f) return PosX(r);
            return VW > w ? r * (VW - w) / (RefW - w) : 0f;
        }

        /// The value to save for a piece `w` wide at `v` (PosX(r, w) backwards).
        public float ToRefX(float v, float w)
        {
            return !HasReference || RefW - w < 1f || VW - w < 1f ? ToRefX(v) : v * (RefW - w) / (VW - w);
        }

        /// A virtual-screen x as the value to save.
        public float ToRefX(float v)
        {
            return !HasReference ? v : v * RefW / VW;
        }

        public float ToRefY(float v)
        {
            return !HasReference ? v : v * RefH / VH;
        }

        /// The one line logged when the screen changes: "1920x1080, GUI x1".
        public string Describe()
        {
            return _sw + "x" + _sh + " (reference " + RefW + "x" + RefH + "), " +
                   (SizesFollow ? "sizes follow the screen, GUI x" + Math.Round(F, 2).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)
                                : "sizes in pixels");
        }
    }
}
