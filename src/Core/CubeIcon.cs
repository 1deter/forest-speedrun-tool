using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Data/CubeImage rasterised in a tint colour at the exact device-pixel
    // size it is drawn at, cached per (colour, size) (T-0710: the ghost
    // tint list's pictures). Drawn with GUI.DrawTexture, so IMGUI's clip
    // holds; the shading is ours, so the world's lighting never changes it.
    // ------------------------------------------------------------------
    public static class CubeIcon
    {
        private const int MaxCached = 16;
        private static readonly List<Texture2D> _tex = new List<Texture2D>();
        private static readonly List<long> _key = new List<long>();

        /// A cube in `tint` filling `height` window units, its left edge at x, centred on cy; returns its width in units.
        public static float Draw(float x, float cy, float height, Color tint)
        {
            float k = WinPx.K;
            int h = Mathf.Max(4, Mathf.RoundToInt(height * k));
            int w = CubeImage.Width(h);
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
            float[] a = new float[w * h], s = new float[w * h];
            CubeImage.Pixels(w, h, a, s);
            float lift = CubeImage.LiftOf(tint.r, tint.g, tint.b);
            tint = new Color(tint.r * lift, tint.g * lift, tint.b * lift, tint.a);
            Texture2D t = new Texture2D(w, h, TextureFormat.ARGB32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Point;
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    px[(h - 1 - y) * w + x] = new Color32(Byte(tint.r * s[i]), Byte(tint.g * s[i]), Byte(tint.b * s[i]), Byte(a[i]));   // rows run bottom-up
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            _key.Add(key); _tex.Add(t);
            return t;
        }

        private static byte Byte(float v) { return (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255); }
    }
}
