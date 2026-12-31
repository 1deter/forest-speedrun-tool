using System.Collections.Generic;

namespace ForestOverlay.Data
{
    /// One thing's breaks in order, and what each left (0, 1, ...): which of those lay there at a capture
    /// (Game/CrateKeeper, heads on stakes). Pure.
    public sealed class BreakSpans
    {
        private readonly List<int> _from = new List<int>(), _to = new List<int>(), _left = new List<int>();
        private int _breaks;

        /// A new break.
        public void Broke(int at)
        {
            Lies(_breaks++, at);
        }

        /// A restore of the capture with this mark, broken at it: from now on what lay there then lies there
        /// again, also when it was broken by a later break until now.
        public void BrokenAgain(int mark, int now)
        {
            int left = At(mark), last = _to.Count - 1;
            if (left < 0 || (_to[last] == int.MaxValue && _left[last] == left)) return;
            if (_to[last] == int.MaxValue) _to[last] = now;
            Lies(left, now);
        }

        private void Lies(int left, int from)
        {
            _from.Add(from);
            _to.Add(int.MaxValue);
            _left.Add(left);
        }

        /// A restore put it back whole. Returns what lay there until now if no capture has it (`captured`: the newest
        /// one's mark), so that nothing can ask for it again; else -1.
        public int Whole(int now, int captured)
        {
            int last = _to.Count - 1;
            if (last < 0) return -1;
            _to[last] = now;
            return captured < _from[last] && _left.IndexOf(_left[last]) == last ? _left[last] : -1;
        }

        /// What lay there at the capture with this mark; -1 when it stood whole
        /// (so in a capture of another world, mark -1, and for a break whose own number was not read).
        public int At(int mark)
        {
            if (mark < 0) return -1;
            for (int i = 0; i < _from.Count; i++)
                if (_from[i] >= 0 && _from[i] <= mark && mark < _to[i]) return _left[i];
            return -1;
        }
    }

    /// Whether a crate broken now stood whole at a capture (Game/CrateKeeper). Pure.
    public static class CrateRule
    {
        /// `mark`: the capture's (Data/TakenSpans), -1 for one of another world or an older file: a crate is not in the
        /// save, so every world is loaded with it whole. `gone`: its earlier breaks that a restore undid, or null.
        public static bool WholeAt(int mark, int broke, TakenSpans gone)
        {
            if (mark < 0 || broke < 0) return true;
            return mark < broke && (gone == null || !gone.Covers(mark));
        }
    }
}
