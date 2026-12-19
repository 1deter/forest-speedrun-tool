using System;

namespace ForestOverlay.Data
{
    /// The one rule for a registry page's two columns (T-0964, replacing T-0960's fixed sides;
    /// author 2026-12-19: the split "should be automatic ... distribute left/right evenly so it
    /// reduces as much vertical space as possible"). The groups keep their Order (their priority):
    /// the first k go in the left column, the rest in the right, and k is the one that leaves the
    /// taller column shortest; on a tie the left takes more. A split already shown holds until
    /// another is shorter by more than `hold`, so a note appearing does not move a group across.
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
        /// there are fewer than two. `held` is the split shown last (0: none).
        public static int Left(float[] h, int n, int held, float hold)
        {
            if (n < 2) return n;
            float total = 0f;
            for (int i = 0; i < n; i++) total += h[i];
            int best = 1;
            float bestTall = float.MaxValue, left = 0f;
            for (int k = 1; k < n; k++)
            {
                left += h[k - 1];
                float tall = Math.Max(left, total - left);
                if (tall <= bestTall + 0.01f) { best = k; bestTall = Math.Min(tall, bestTall); }
            }
            if (held >= 1 && held < n && held != best)
            {
                float heldLeft = 0f;
                for (int i = 0; i < held; i++) heldLeft += h[i];
                if (Math.Max(heldLeft, total - heldLeft) <= bestTall + hold) return held;
            }
            return best;
        }
    }
}
