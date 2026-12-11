namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A run picked from a category's board as the run file's comparison
    // (T-0545 slice 2): a name and its split times, fitted to the rows the
    // runner's segment has (the last row is its final time). Times only,
    // like a LiveSplit comparison: the delta and the ghost still race the
    // runner's own best attempt (Reference.Board, ReferenceAttempt = Best).
    // It belongs to one category and ends when the category changes.
    // ------------------------------------------------------------------
    public sealed class BoardComparison
    {
        public readonly string CategoryId;
        public readonly string Name;
        public readonly string AttemptId;
        public readonly long TotalMs;
        private readonly long[] _splitsMs;
        private double[] _fit;
        private float[] _fitF;
        private int _fitRows = -1;

        public BoardComparison(string categoryId, string name, string attemptId, long[] splitsMs, long totalMs)
        {
            CategoryId = categoryId ?? "";
            Name = string.IsNullOrEmpty(name) ? "Another runner" : name;
            AttemptId = attemptId ?? "";
            _splitsMs = splitsMs ?? new long[0];
            TotalMs = totalMs;
        }

        public static BoardComparison From(string categoryId, CategoryRun run)
        {
            return run == null ? null : new BoardComparison(categoryId, run.Name, run.AttemptId, run.SplitsMs, run.TimerMs);
        }

        /// The split times (seconds, cumulative) for `rows` rows, the last
        /// the final time; NaN where the run has none (RunsBoard.Cumulative).
        /// The same array again for the same row count.
        public float[] Splits(int rows)
        {
            if (rows < 1) rows = 1;
            if (_fitRows != rows)
            {
                _fit = RunsBoard.Cumulative(_splitsMs, TotalMs, rows);
                _fitF = new float[rows];
                for (int i = 0; i < rows; i++) _fitF[i] = (float)_fit[i];   // NaN stays NaN
                _fitRows = rows;
            }
            return _fitF;
        }
    }
}
