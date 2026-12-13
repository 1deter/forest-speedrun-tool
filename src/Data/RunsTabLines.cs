namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The practice file's Runs tab shows no line twice (T-0583): with a
    // timed segment current its state line (armed / running, with where the
    // start is) already says what "armed: X" and "running" would; the
    // idle "go to a timed segment" line is not shown at all. A status that
    // answers a click (Clear times, a finish, an abort) is. Pure: linked
    // into the tests.
    // ------------------------------------------------------------------
    public static class RunsTabLines
    {
        public const string IdleStatus = "on - go to a timed segment in Practice";

        public static bool ShowStatus(string status, bool hasSegment)
        {
            if (string.IsNullOrEmpty(status) || status == IdleStatus) return false;
            if (!hasSegment) return true;
            return status != "running" && !status.StartsWith("armed", System.StringComparison.Ordinal);
        }
    }
}
