namespace ForestOverlay.Data
{
    /// How the overlay shows itself (T-0482; author, 2026-12-09: a runner's
    /// choice). Window: one window with tabs. Panels: a short list, each tab
    /// its own small panel, several open at once. Search: a search menu.
    public enum UiMode { Window, Panels, Search }

    public static class UiModes
    {
        /// The mode after `m`, for the one-button switch.
        public static UiMode Next(UiMode m)
        {
            switch (m)
            {
                case UiMode.Window: return UiMode.Panels;
                case UiMode.Panels: return UiMode.Search;
                default: return UiMode.Window;
            }
        }

        public static string Label(UiMode m)
        {
            switch (m)
            {
                case UiMode.Panels: return "PANELS";
                case UiMode.Search: return "SEARCH MENU";
                default: return "ONE WINDOW";
            }
        }
    }
}
