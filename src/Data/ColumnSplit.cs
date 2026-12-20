using System;

namespace ForestOverlay.Data
{
    /// The one rule for a registry page's two columns (T-0964, replacing T-0960's fixed sides;
    /// author 2026-12-19: the split "should be automatic ... distribute left/right evenly so it
    /// reduces as much vertical space as possible"). The groups keep their Order (their priority):
    /// the first k go in the left column, the rest in the right, and k is the one that leaves the
    /// taller column shortest; on a tie the left takes more. A split already shown holds until
    /// another is shorter by more than `hold`. The page decides its split when it opens and keeps
    /// it while the runner is on it (Opened / Decides): a cap added, a list opened, a note shown
    /// move nothing; the next open splits afresh. Each column has `gap` of ground over every band
    /// but its first.
    /// No Unity types: tested.
    public static class ColumnSplit
    {
        /// True when a page `w` wide has room for two columns of `colW` and the `gap`, and has
        /// two or more groups to show.
        public static bool Fits(float w, float colW, float gap, int groups)
        {
            return groups >= 2 && w >= colW * 2f + gap;
        }

        /// How many of the `n` groups (heights `h[0..n)`, in Order) go left: 1..n-1, or n when
        /// there are fewer than two. `held` is the split shown last (0: none); `gap` the ground
        /// between two groups in one column.
        public static int Left(float[] h, int n, int held, float hold, float gap)
        {
            if (n < 2) return n;
            int best = 1;
            float bestTall = float.MaxValue;
            for (int k = 1; k < n; k++)
            {
                float tall = Tall(h, n, k, gap);
                if (tall <= bestTall + 0.01f) { best = k; bestTall = Math.Min(tall, bestTall); }
            }
            if (held >= 1 && held < n && held != best && Tall(h, n, held, gap) <= bestTall + hold) return held;
            return best;
        }

        /// Frames after a page opens in which its split is still decided: its first draw uses
        /// estimated heights, the next ones measured ones.
        public const int SettleFrames = 3;

        /// True when a page last drawn at frame `lastDrawn` and drawn now at `frame` has just been
        /// opened (not drawn in the frame before).
        public static bool Opened(int lastDrawn, int frame)
        {
            return lastDrawn == int.MinValue || frame - lastDrawn > 1;
        }

        /// True when the split is decided now: within SettleFrames of the page opening, or when
        /// the number of groups showing changed (the split held no longer means the same groups).
        public static bool Decides(int framesOpen, int heldGroups, int groups)
        {
            return framesOpen < SettleFrames || heldGroups != groups;
        }

        /// The taller column's height with the first k groups on the left.
        public static float Tall(float[] h, int n, int k, float gap)
        {
            float left = 0f, right = 0f;
            for (int i = 0; i < k; i++) left += h[i];
            for (int i = k; i < n; i++) right += h[i];
            left += gap * (k - 1);
            right += gap * (n - k - 1);
            return Math.Max(left, right);
        }
    }
}
