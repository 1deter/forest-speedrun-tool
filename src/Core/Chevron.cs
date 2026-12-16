using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The UI's one chevron (T-0701): anti-aliased at the exact device-pixel
    // size it is drawn at (Core/Icons: one texel = one screen pixel, never
    // a bigger image shrunk), tinted by colour. Every caret in the UI goes
    // through here (Dropdown, UiKit sections, the game option menus).
    // ------------------------------------------------------------------
    public static class Chevron
    {
        /// A chevron centred at (cx, cy), `side` units square (window units, WinPx).
        public static void Draw(float cx, float cy, float side, Color c, ChevronDir dir)
        {
            Icons.Draw(Kind(dir), cx, cy, side, c);
        }

        /// A chevron with a thin black outline, for one drawn bare over the world
        /// (no block behind it, T-0778): eight black copies one pixel around it,
        /// then the chevron, as CrispText outlines text. Repaint only; nothing allocates.
        public static void Outlined(float cx, float cy, float side, Color c, ChevronDir dir)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            float px = 1f / WinPx.K;
            Color black = new Color(0f, 0f, 0f, c.a);
            for (int i = 0; i < 8; i++)
                Draw(cx + TextOutline.Dx[i] * px, cy + TextOutline.Dy[i] * px, side, black, dir);
            Draw(cx, cy, side, c, dir);
        }

        /// A chevron in the caret slot at the right end of `box` (the dropdown box's own place).
        public static void InBox(Rect box, float slotW, Color c, ChevronDir dir)
        {
            float side = ChevronImage.Side(box.height * WinPx.K) / WinPx.K;
            Draw(box.xMax - slotW * 0.5f, box.y + box.height * 0.5f, side, c, dir);
        }

        private static IconKind Kind(ChevronDir dir)
        {
            return dir == ChevronDir.Up ? IconKind.ChevronUp : dir == ChevronDir.Right ? IconKind.ChevronRight
                 : dir == ChevronDir.Left ? IconKind.ChevronLeft : IconKind.ChevronDown;
        }
    }
}
