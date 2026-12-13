using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Data/CubeImage (the game's flat, tilted swatch cube) rasterised in a tint colour at the exact device-pixel
    // size it is drawn at, cached per (colour, size) (T-0710: the ghost
    // tint list's pictures). Drawn with GUI.DrawTexture, so IMGUI's clip
    // holds; the colour is ours, so the world's lighting never changes it.
    // ------------------------------------------------------------------
    public static class CubeIcon
    {
        private const int MaxCached = 16;
        private static readonly List<Texture2D> _tex = new List<Texture2D>();
        private static readonly List<long> _key = new List<long>();

        /// A cube in `tint` filling `height` window units, its left edge at x, centred on cy; returns its width in units.
        public static float Draw(float x, float cy, float height, Color tint)
        {
            return Draw(x, cy, CubeImage.Width(Mathf.Max(4, Mathf.RoundToInt(height * WinPx.K))) / WinPx.K, height, tint);
        }

        /// A cube `width` x `height` window units (the tile keeps its 45:40 shape inside), left edge at x, centred on cy.
        public static float Draw(float x, float cy, float width, float height, Color tint)
        {
            float k = WinPx.K;
            int h = Mathf.Max(4, Mathf.RoundToInt(height * k));
            int w = Mathf.Max(4, Mathf.RoundToInt(width * k));
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                float x0 = Mathf.Round(WinPx.PxOf(x)), y0 = Mathf.Floor(cy * k - h * 0.5f + 0.5f);
                WinPx.DrawTexturePx(new Rect(x0, y0, w, h), Get(tint, w, h));
            }
            return w / k;
        }

        private static Texture2D Get(Color tint, int w, int h)
        {
            Color32 c = tint;
            long key = ((long)c.r << 40) | ((long)c.g << 32) | ((long)c.b << 24) | ((long)w << 12) | (long)h;
            for (int i = 0; i < _key.Count; i++)
                if (_key[i] == key && _tex[i] != null) return _tex[i];
            if (_tex.Count >= MaxCached)
            {
                for (int i = 0; i < _tex.Count; i++) if (_tex[i] != null) Object.Destroy(_tex[i]);
                _tex.Clear(); _key.Clear();
            }
            float[] a = new float[w * h];
            CubeImage.Pixels(w, h, a);
            tint = new Color(CubeImage.Shade(tint.r), CubeImage.Shade(tint.g), CubeImage.Shade(tint.b), tint.a);   // the row's brightness (T-0735)
            // linear: the texels are the colour as is. As sRGB the game's pipeline squared them (gamma 2.2: Tint 1 180
            // came out 118, blue 89 -> 26; forest-tester run 20, T-0735)
            Texture2D t = new Texture2D(w, h, TextureFormat.ARGB32, false, true);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Point;
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    px[(h - 1 - y) * w + x] = new Color32(Byte(tint.r), Byte(tint.g), Byte(tint.b), Byte(a[i]));   // rows run bottom-up
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            _key.Add(key); _tex.Add(t);
            return t;
        }

        private static byte Byte(float v) { return (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255); }
    }
}
