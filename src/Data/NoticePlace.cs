using System;

namespace ForestOverlay.Data
{
    /// Where the notice stack goes down the screen (Core/NoticeView), in screen pixels.
    public static class NoticePlace
    {
        /// The stack's own place from the top, and the gap to the menu's tabs, at 1080 px high.
        public const float Top = 34f, Gap = 8f;

        /// The notices' scale: never under 85 % of the mock (decisions.md, I-0164).
        public static float Scale(int screenH) { return Math.Max(0.85f, screenH / 1080f); }

        /// The stack's top edge. `tabsTop`: where the open menu's tab names begin (0 = no menu).
        /// Above the tabs with a gap, higher than usual when that needs it; a stack too tall for
        /// that room goes to the bottom of the screen instead (T-1131).
        public static float Y(int screenH, float stackH, float tabsTop)
        {
            float s = Scale(screenH);
            float usual = (float)Math.Round(Top * s);
            if (tabsTop <= 0f) return usual;
            float gap = (float)Math.Round(Gap * s);
            float above = (float)Math.Floor(tabsTop - gap - stackH);
            if (above >= usual) return usual;
            return above >= 0f ? above : (float)Math.Floor(screenH - gap - stackH);
        }

        /// The stack's top edge kept off a box that must stay readable (the run's code: moderators
        /// read it from the video, T-2544): `y` as it is when the stack, `x` .. `x + stackW` wide, does
        /// not meet the box (`boxW` 0 = none); else just under the box with the gap, or just above it
        /// when under would leave the screen. All in screen pixels.
        /// `tabsTop` as in Y: under the box only when that still ends above the tabs with the gap;
        /// else over the box, else at the screen's bottom (as Y does when the tabs leave no room).
        public static float Clear(int screenH, float x, float y, float stackW, float stackH,
                                  float boxX, float boxY, float boxW, float boxH, float tabsTop)
        {
            if (boxW <= 0f || boxH <= 0f) return y;
            bool meets = x < boxX + boxW && boxX < x + stackW && y < boxY + boxH && boxY < y + stackH;
            if (!meets) return y;
            float gap = (float)Math.Round(Gap * Scale(screenH));
            float limit = tabsTop > 0f ? tabsTop - gap : screenH;
            float under = (float)Math.Ceiling(boxY + boxH + gap);
            if (under + stackH <= limit) return under;
            float over = (float)Math.Floor(boxY - gap - stackH);
            if (over >= 0f) return over;
            float bottom = (float)Math.Floor(screenH - gap - stackH);
            // the bottom only if it does not meet the box there too (a box dragged down): else under it
            return bottom >= boxY + boxH || bottom + stackH <= boxY ? bottom : under;
        }
    }
}
