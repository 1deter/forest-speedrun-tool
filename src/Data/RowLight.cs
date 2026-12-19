namespace ForestOverlay.Data
{
    /// The lit row (T-0784; mock docs/mocks/T-0712-practice-settings.html frame jump): a
    /// notice's key or a key cap opens the menu on a setting, and that row is lit about a
    /// second, then settles. One for the whole menu, so a notice's row and a KEYS row (T-0776)
    /// look and time the same. Pure: times are passed in; Core/LitRow draws it.
    ///
    /// The mock's light is a 3 s loop: full to 35 %, gone at 70 %. Once, that is about a
    /// second lit and about a second fading.
    public sealed class RowLight
    {
        public const float HoldSeconds = 1.05f;
        public const float FadeSeconds = 1.05f;

        private string _row = "";
        private float _start;
        private bool _reveal;

        /// The row lit now ("" = none), whether or not it has faded.
        public string Row { get { return _row; } }

        /// Lights `row` from `now`, and asks for it to be scrolled into view once.
        public void Light(string row, float now)
        {
            _row = row ?? "";
            _start = now;
            _reveal = _row.Length > 0;
        }

        public void Clear()
        {
            _row = "";
            _reveal = false;
        }

        /// How lit `row` is at `now`: 1 for HoldSeconds, then down to 0 over FadeSeconds; 0 for
        /// any other row.
        public float Alpha(string row, float now)
        {
            if (_row.Length == 0 || !string.Equals(row, _row)) return 0f;
            float t = now - _start;
            if (t < 0f) t = 0f;
            if (t < HoldSeconds) return 1f;
            t -= HoldSeconds;
            if (t >= FadeSeconds) return 0f;
            return 1f - t / FadeSeconds;
        }

        /// True while `row` is the lit row and not yet settled.
        public bool Lit(string row, float now) { return Alpha(row, now) > 0f; }

        /// True once for the lit row: the first draw of it brings it into view, and its clock
        /// starts at `now` there, so a slow first frame does not eat the lit second (I-0221).
        public bool TakeReveal(string row, float now)
        {
            if (!_reveal || !string.Equals(row, _row)) return false;
            _reveal = false;
            _start = now;
            return true;
        }

        /// True while the lit row still waits to be brought into view (without taking it).
        public bool RevealWaits(string row) { return _reveal && string.Equals(row, _row); }
    }

    /// The setting rows a notice can name (T-0784): the row's id and its Settings page.
    public static class SettingRows
    {
        /// GENERAL > SENDS TO THE WEBSITE: Runs.
        public const string Runs = "row.general.runs";
        /// GENERAL > SENDS TO THE WEBSITE: Performance data (T-0953).
        public const string Perf = "row.general.perf";
        /// Where the Runs and Performance data rows sit (RunUploadModule declares them from these; a test reads them):
        /// the Sends group's order, and the first-start box's order, the performance row asked beside Runs.
        public const int RunsOrder = 10, PerfOrder = 30, RunsAskOrder = 10, PerfAskOrder = 20;
        /// GENERAL: the held problem reports' SEND / DELETE row.
        public const string HeldProblems = "row.general.heldproblems";
        /// PAINT > MARKS: the picked spot's paint and CLEAR.
        public const string PaintMarks = "row.paint.marks";
        /// GAME > WORLD: Logs in the inventory.
        public const string Logs = "row.game.logs";

        /// The Settings page a row is on (SettingsPages), -1 for a row it does not know.
        public static int PageOf(string row)
        {
            if (row == Runs || row == HeldProblems || row == Perf) return SettingsPages.General;
            if (row == PaintMarks) return SettingsPages.Paint;
            if (row == Logs) return SettingsPages.Game;
            return -1;
        }
    }
}
