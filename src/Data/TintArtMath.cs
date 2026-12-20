using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The ghost tint list's pictures (T-1030): pure maths for Game/TintPictures, which renders the game's
    // swatch cube with a camera of ours. Crop: the square piece of the game's view the cube fills, as an
    // off-centre projection (the cube keeps the pose and the field of view the game draws it at, so its
    // shape is the game's). Key: the shader writes no alpha, so a picture is rendered over black and over
    // white and the pixels that stayed background in both are made clear.
    // ------------------------------------------------------------------
    public static class TintArtMath
    {
        /// Free room around the cube in the picture, as a share of its size on each side (the dark rim stays whole).
        public const float Margin = 0.08f;

        /// The crop of a view (vertical field of view `fovDeg`, width / height `aspect`) that holds the points
        /// (`pts`: x, y, z per point in camera space, z forward), square in pixels, as the factors that map the
        /// full view's normalised device coordinates onto it: x' = x * sx + tx, y' = y * sy + ty. False when a
        /// point is not in front of the camera or the input is no use.
        public static bool Crop(float[] pts, float fovDeg, float aspect, out float sx, out float sy, out float tx, out float ty)
        {
            return Crop(pts, fovDeg, aspect, 1f, out sx, out sy, out tx, out ty);
        }

        /// The widest picture: both cubes of the row side by side (author's card, 2026-12-20) are about three
        /// times as wide as tall.
        public const float MaxShape = 4f;

        /// The picture's width / height for the points as the view shows them, with the margin: 1 for one cube,
        /// wider for both cubes side by side (to a quarter step, at most MaxShape); 1 when the input is no use.
        public static float Shape(float[] pts, float fovDeg, float aspect)
        {
            float minX, minY, maxX, maxY;
            if (!Bounds(pts, fovDeg, aspect, out minX, out minY, out maxX, out maxY)) return 1f;
            float w = (maxX - minX) * aspect, h = maxY - minY;
            if (!(h > 1e-5f)) return 1f;
            float r = (float)Math.Round((w + 2f * Margin * Math.Max(w, h)) / (h + 2f * Margin * Math.Max(w, h)) * 4f) / 4f;   // Crop fits any shape: the nearest step
            return r < 1f ? 1f : r > MaxShape ? MaxShape : r;
        }

        private static bool Bounds(float[] pts, float fovDeg, float aspect, out float minX, out float minY, out float maxX, out float maxY)
        {
            minX = minY = float.MaxValue; maxX = maxY = float.MinValue;
            if (pts == null || pts.Length < 3 || pts.Length % 3 != 0 || !(fovDeg > 1f && fovDeg < 170f) || !(aspect > 0.1f)) return false;
            float t = (float)Math.Tan(fovDeg * 0.5f * (float)Math.PI / 180f);
            for (int i = 0; i + 2 < pts.Length; i += 3)
            {
                float z = pts[i + 2];
                if (!(z > 0.01f)) return false;
                float nx = pts[i] / z / (t * aspect), ny = pts[i + 1] / z / t;
                if (nx < minX) minX = nx;
                if (nx > maxX) maxX = nx;
                if (ny < minY) minY = ny;
                if (ny > maxY) maxY = ny;
            }
            return true;
        }

        /// As Crop, for a picture `shape` times as wide as tall (Shape).
        public static bool Crop(float[] pts, float fovDeg, float aspect, float shape, out float sx, out float sy, out float tx, out float ty)
        {
            sx = sy = 1f; tx = ty = 0f;
            if (!(shape >= 1f)) shape = 1f;
            float minX, minY, maxX, maxY;
            if (!Bounds(pts, fovDeg, aspect, out minX, out minY, out maxX, out maxY)) return false;
            float cx = (minX + maxX) * 0.5f, cy = (minY + maxY) * 0.5f;
            float wPx = (maxX - minX) * aspect, hPx = maxY - minY;       // in units of the view's height / 2
            float pad = 2f * Margin * Math.Max(wPx, hPx);
            float side = Math.Max(hPx + pad, (wPx + pad) / shape);   // the picture's height; its width is shape times it
            if (!(side > 1e-5f)) return false;
            float halfY = side * 0.5f, halfX = halfY * shape / aspect;
            sx = 1f / halfX; sy = 1f / halfY;
            tx = -cx / halfX; ty = -cy / halfY;
            return true;
        }

        /// Clears the background of a picture. `onBlack` and `onWhite` are the same render over a black and a white
        /// clear colour (r, g, b, a bytes per pixel): a pixel black in the first and white in the second is
        /// background (written 0, 0, 0, 0); every other pixel is the cube (its colour from `onBlack`, alpha 255;
        /// the dark rim is black in both and stays). Returns the number of cube pixels, -1 when the arrays
        /// differ, are empty or are no whole pixels.
        public static int Key(byte[] onBlack, byte[] onWhite, byte[] result)
        {
            if (onBlack == null || onWhite == null || result == null || onBlack.Length == 0 || onBlack.Length % 4 != 0
                || onBlack.Length != onWhite.Length || result.Length != onBlack.Length) return -1;
            int solid = 0;
            for (int i = 0; i < onBlack.Length; i += 4)
            {
                bool bg = onBlack[i] < 6 && onBlack[i + 1] < 6 && onBlack[i + 2] < 6
                    && onWhite[i] > 249 && onWhite[i + 1] > 249 && onWhite[i + 2] > 249;
                if (bg) { result[i] = 0; result[i + 1] = 0; result[i + 2] = 0; result[i + 3] = 0; continue; }
                result[i] = onBlack[i]; result[i + 1] = onBlack[i + 1]; result[i + 2] = onBlack[i + 2]; result[i + 3] = 255;
                solid++;
            }
            return solid;
        }
    }
}
