using System.Collections.Generic;

namespace ForestOverlay.Data
{
    /// When a thing a Quick load can put back (a pickup, a cave panel, a
    /// bush) was gone: from the number of its taking to the number of the
    /// restore that put it back. A capture made in between had it gone, so
    /// going back to that capture takes it again. Numbers rise with time
    /// (a capture's own is its mark). Pure.
    public sealed class TakenSpans
    {
        private readonly List<int> _from = new List<int>();
        private readonly List<int> _to = new List<int>();

        public void Add(int taken, int back)
        {
            if (back <= taken) return;
            _from.Add(taken);
            _to.Add(back);
        }

        /// Whether it was gone at a capture with this mark.
        public bool Covers(int mark)
        {
            return GoneFrom(mark) >= 0;
        }

        /// When it went, for one that was gone at a capture with this mark; -1: it was there.
        public int GoneFrom(int mark)
        {
            for (int i = 0; i < _from.Count; i++)
                if (_from[i] <= mark && mark < _to[i]) return _from[i];
            return -1;
        }

        /// Whether a thing that is gone went after the capture with this mark. `went`: when it was taken,
        /// not when a restore took it away again; -1 for one that never was. No mark (-1): not known, so no.
        public static bool Since(int went, int mark) { return mark >= 0 && went > mark; }

        /// A runtime object's instance id as a rising number (each new one
        /// is lower than the last); -1 for one that is no mark.
        public static int OfInstanceId(int id)
        {
            return id < 0 && id != SpawnMark.Unknown ? -id : -1;
        }
    }
}
