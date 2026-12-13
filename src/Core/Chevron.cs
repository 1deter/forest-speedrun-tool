using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The UI's one chevron (T-0699): an anti-aliased 64 px alpha image
    // (Data/ChevronImage) built once, bilinear, no mipmaps, drawn scaled
    // and tinted by GUI.color. No allocation per frame. Every caret in
    // the UI goes through here (Dropdown, the game option menus).
    // ------------------------------------------------------------------
    public static class Chevron
    {
        private const int Size = 64;
        private static readonly Texture2D[] _tex = new Texture2D[4];

        /// A chevron centred at (cx, cy), `side` units square (window units, WinPx).
        public static void Draw(float cx, float cy, float side, Color c, ChevronDir dir)
        {
            Texture2D t = Get(dir);
            Color was = GUI.color;
            GUI.color = c;
            WinPx.DrawTexture(new Rect(cx - side * 0.5f, cy - side * 0.5f, side, side), t);
            GUI.color = was;
        }

        /// A chevron in the caret slot at the right end of `box` (the dropdown box's own place).
        public static void InBox(Rect box, float slotW, Color c, ChevronDir dir)
        {
            float side = ChevronImage.Side(box.height * WinPx.K) / WinPx.K;
            Draw(box.xMax - slotW * 0.5f, box.y + box.height * 0.5f, side, c, dir);
        }

        private static Texture2D Get(ChevronDir dir)
        {
            Texture2D t = _tex[(int)dir];
            if (t != null) return t;
            byte[] a = ChevronImage.Alpha(Size, dir);
            t = new Texture2D(Size, Size, TextureFormat.ARGB32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    px[(Size - 1 - y) * Size + x] = new Color32(255, 255, 255, a[y * Size + x]);   // texture rows run bottom-up
            t.SetPixels32(px);
            t.Apply(false, true);
            _tex[(int)dir] = t;
            return t;
        }
    }
}
