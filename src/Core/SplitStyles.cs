using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The splits panel's cell, name and title styles and the delta colours
    // by SplitColour - read by the panel (RunTimerModule), the results
    // panel, the replay bar and the checkpoint markers on the run line
    // (T-0371): one table, one set of styles (T-0467).
    // ------------------------------------------------------------------
    public sealed class SplitStyles
    {
        /// The delta colours by SplitColour: the panel's, the results' and
        /// the checkpoint markers' on the run line.
        public static readonly Color[] Palette =
        {
            Color.white,
            new Color(0.25f, 0.85f, 0.35f),   // ahead, gaining
            new Color(0.6f, 0.95f, 0.6f),     // ahead, losing
            new Color(0.95f, 0.6f, 0.6f),     // behind, gaining
            new Color(0.9f, 0.25f, 0.25f),    // behind, losing
            new Color(1f, 0.8f, 0.2f),        // gold
        };

        public GUIStyle Cell, Name, Title, Placeholder, Panel;
        /// One cell style per Palette colour.
        public GUIStyle[] Colour;

        /// Bumped when the runner's colours change (T-0742): styles copied
        /// from Colour (the timer's, the results') take the new ones.
        public int ColourVersion { get; private set; }

        /// The runner's three colours as the palette (Data/SplitColours,
        /// 0xRRGGBBAA by SplitColour): written into Palette, which the line
        /// marks read, and into the built styles.
        public void SetColours(uint[] palette)
        {
            for (int i = 0; i < Palette.Length && i < palette.Length; i++)
            {
                uint c = palette[i];
                Palette[i] = new Color(((c >> 24) & 0xFF) / 255f, ((c >> 16) & 0xFF) / 255f, ((c >> 8) & 0xFF) / 255f, 1f);
                if (Colour != null) Colour[i].normal.textColor = Palette[i];
            }
            ColourVersion++;
        }

        /// Built on first use (inside OnGUI: the skin exists then).
        public void Ensure()
        {
            if (Cell != null) return;
            Cell = UiKit.Style(GUI.skin.label);
            Cell.alignment = TextAnchor.MiddleRight;
            Cell.padding = new RectOffset(0, 2, 0, 0);
            Cell.wordWrap = false;
            Cell.clipping = TextClipping.Clip;
            Name = UiKit.Style(Cell);
            Name.alignment = TextAnchor.MiddleLeft;
            Title = UiKit.Style(Name);
            Title.fontStyle = FontStyle.Bold;
            Placeholder = UiKit.Style(GUI.skin.label);
            Placeholder.wordWrap = true;
            Placeholder.normal.textColor = UiKit.DimColour;

            Colour = new GUIStyle[Palette.Length];
            for (int i = 0; i < Palette.Length; i++)
            {
                Colour[i] = UiKit.Style(Cell);
                Colour[i].normal.textColor = Palette[i];
            }

            // The kit's rounded dark card: the same look as the results panel
            // and the HUD widgets (docs/ui-redesign.md).
            Panel = UiKit.Style(UiKit.WidgetCard);
        }
    }
}
