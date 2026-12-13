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
