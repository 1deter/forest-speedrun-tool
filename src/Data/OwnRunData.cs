using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The runner's own numbers for a category (T-0545 slice 2, the Runs
    // tab's MY BEST / LAST / AVERAGE / BEST SEGMENTS), from the local
    // attempts of `newgame-<categoryId>`: built from a list of attempts
    // (read on a worker thread) or from the SplitStats the run timer
    // already holds when that segment is the loaded one. Seconds; NaN when
    // there is none. The split arrays are cumulative, `Rows` long, the
    // last row the final time (SplitStats).
    // ------------------------------------------------------------------
    public sealed class OwnRunData
    {
        public int Completed;
        public int Rows = 1;
        public float Best = float.NaN, Last = float.NaN, Average = float.NaN, SumOfBest = float.NaN;
        public float[] BestSplits = SplitStats.Filled(1);
        public float[] LastSplits = SplitStats.Filled(1);
        public float[] AverageSplits = SplitStats.Filled(1);
        public float[] BestSegmentSplits = SplitStats.Filled(1);

        public bool Any { get { return Completed > 0; } }

        /// The segment a category's runs are saved under.
        public static string SegmentId(string categoryId) { return "newgame-" + categoryId; }

        /// From the attempts on file (the caller leaves out other runners'
        /// and other routes'). The rows are the most checkpoints any
        /// finished one saved, plus the end.
        public static OwnRunData Build(IList<Attempt> attempts)
        {
            int rows = 1;
            for (int i = 0; i < attempts.Count; i++)
            {
                Attempt a = attempts[i];
                if (a != null && a.Completed && a.Splits != null) rows = Math.Max(rows, a.Splits.Length + 1);
            }
            return From(SplitStats.Build(attempts, rows - 1));
        }

        public static OwnRunData From(SplitStats st)
        {
            OwnRunData d = new OwnRunData();
            if (st == null) return d;
            int rows = Math.Max(1, st.Rows);
            d.Rows = rows;
            d.Completed = st.Completed;
            d.BestSplits = st.PbSplits;
            d.LastSplits = st.LastSplits;
            d.AverageSplits = st.AverageSplits;
            d.BestSegmentSplits = st.BestSegmentSplits;
            if (st.Completed > 0)
            {
                d.Best = st.Pb;
                d.Last = End(st.LastSplits, rows);
                d.Average = End(st.AverageSplits, rows);
                d.SumOfBest = st.SumOfBest;
            }
            return d;
        }

        private static float End(float[] cumulative, int rows)
        {
            return cumulative != null && cumulative.Length >= rows ? cumulative[rows - 1] : float.NaN;
        }
    }
}
