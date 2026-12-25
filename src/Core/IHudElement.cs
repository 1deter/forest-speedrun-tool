using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // An element of Edit HUD's list (T-0743; mock
    // docs/mocks/T-0712-edithud.html rev 1b): a thing a module puts on
    // screen (the timer, the finish screen, the input overlay). The list
    // shows its name with an on / off tick; picking it opens its options
    // as one flat page while the element itself is live where it sits,
    // marked, and drawn with sample numbers when it has nothing to show.
    // A module adds itself with HudWidgets.AddElement in Initialise.
    // ------------------------------------------------------------------
    public interface IHudElement
    {
        /// The list's order: the timer 0, the finish screen 1, inputs 3
        /// (the HUD values are 2, HudWidgets' own row).
        int ElementOrder { get; }

        GUIContent ElementName { get; }

        bool ElementOn { get; }

        void SetElementOn(bool on);

        /// A short word after the name in the list (the timer's layout), or "".
        GUIContent ElementSummary { get; }

        /// The element's options from `y` in a page `w` wide (EditRows);
        /// returns the y after them.
        float DrawElementPage(float y, float w);

        /// Where the element was last drawn, in the HUD's virtual pixels
        /// (HudSettings.Scale); width 0 when it was not.
        Rect ElementRect { get; }
    }

    /// An element that can be drawn while its own tick is off (the input overlay in a replay with INPUTS
    /// on) or not drawn while it is on (INPUTS off): where it was really drawn, in the HUD's virtual pixels,
    /// width 0 when it was not drawn this frame or the last. A replay's world labels keep off it.
    public interface IHudDrawn
    {
        Rect DrawnRect { get; }
    }
}
