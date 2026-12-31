using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Crisp icons (T-0593, T-0701): each one is rasterised at the exact
    // device-pixel size it is drawn at (Data/IconImage coverage, analytic
    // anti-aliasing) and drawn at a whole pixel position, so one texel is
    // one screen pixel - no minifying or stretching of a bigger image, no
    // 1-px strips on fractional pixels. One texture per (icon, pixel
    // size), cached: a handful (the window scale changes rarely), never
    // one per frame. White with alpha; GUI.color tints it.
    // ------------------------------------------------------------------
    public static class Icons
    {
        private const int MaxCached = 48;
        private static readonly List<Texture2D> _tex = new List<Texture2D>();
        private static readonly List<int> _key = new List<int>();

        /// An icon centred at (cx, cy) window units, `side` window units square.
        public static void Draw(IconKind kind, float cx, float cy, float side, Color c)
        {
            if (DrawTape.On) DrawTape.Icon(kind, cx, cy, side, c);
            float k = WinPx.K;
            int n = IconImage.PixelSide(side, k, 6);
            float x0 = Mathf.Floor(cx * k - n * 0.5f + 0.5f), y0 = Mathf.Floor(cy * k - n * 0.5f + 0.5f);
            Color was = GUI.color;
            GUI.color = c;
            WinPx.DrawTexturePx(new Rect(x0, y0, n, n), Get(kind, n));
            GUI.color = was;
        }

        /// How many textures are cached (the tests and the bridge read it).
        public static int Cached { get { return _tex.Count; } }

        private static Texture2D Get(IconKind kind, int n)
        {
            int key = ((int)kind << 16) | n;
            for (int i = 0; i < _key.Count; i++)
                if (_key[i] == key && _tex[i] != null) return _tex[i];
            if (_tex.Count >= MaxCached)
            {
                for (int i = 0; i < _tex.Count; i++) if (_tex[i] != null) Object.Destroy(_tex[i]);
                _tex.Clear(); _key.Clear();
            }
            byte[] a = IconImage.Alpha(kind, n);
            Texture2D t = new Texture2D(n, n, TextureFormat.ARGB32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[(n - 1 - y) * n + x] = new Color32(255, 255, 255, a[y * n + x]);   // texture rows run bottom-up
            t.SetPixels32(px);
            t.Apply(false, true);
            _key.Add(key); _tex.Add(t);
            return t;
        }
    }
}
