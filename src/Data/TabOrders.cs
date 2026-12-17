namespace ForestOverlay.Data
{
    /// The practice file's tab row, left to right (mocks T-0712, decisions.md *No Map tab in 1.0*):
    /// PRACTICE, VIEWS, 100%, SETTINGS, UPDATES. The run file shows the ones it has (RUNS 30, 100%,
    /// SETTINGS, UPDATES). A module's TabOrder is its number here (T-0889).
    public static class TabOrders
    {
        public const int Practice = 10, Views = 46, Collectibles = 47, Settings = 60, Updates = 70;
    }
}
