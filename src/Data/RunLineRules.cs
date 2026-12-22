namespace ForestOverlay.Data
{
    // When the run lines draw (T-0393): the pure rules.
    public static class RunLineRules
    {
        /// "Behind scenery" for the run lines: Faint since T-1149 (the lines at
        /// the feet vanished in tall grass when Hidden; the coordinator's call,
        /// 2026-12-22, the author's to overturn). Hidden was the default before.
        public const string BehindDefault = "Faint", BehindOldDefault = "Hidden";

        /// The config value after the one-time move off the old default (as
        /// T-0400 / T-0893): a stored Hidden cannot be told from a pick, so it
        /// moves once; `moved` = done, a Hidden picked later stays.
        public static string MoveOldBehind(string value, bool moved)
        {
            return !moved && string.Equals(value, BehindOldDefault, System.StringComparison.OrdinalIgnoreCase) ? BehindDefault : value;
        }

        /// Whether your own current line is drawn: Run lines must be on, and
        /// then it shows with the setting on, while the replay camera plays,
        /// or when no run is going. Off while running by default.
        public static bool ShowOwn(bool runLines, bool ownLive, bool replayCamera, bool running)
        {
            return runLines && (ownLive || replayCamera || !running);
        }
    }
}
