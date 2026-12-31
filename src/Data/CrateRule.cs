using System.Collections.Generic;

namespace ForestOverlay.Data
{
    /// One thing's breaks in order: which of them lay there at a capture (Game/CrateKeeper, heads on stakes). Pure.
    public sealed class BreakSpans
    {
        private readonly List<int> _from = new List<int>(), _to = new List<int>();

        public void Broke(int at)
        {
            _from.Add(at);
            _to.Add(int.MaxValue);
        }

        /// A restore put it back whole.
        public void Whole(int at)
        {
            if (_to.Count > 0) _to[_to.Count - 1] = at;
        }

        /// The number of the break it lay in at the capture with this mark; -1 when it stood whole
        /// (so in a capture of another world, mark -1, and for a break whose own number was not read).
        public int At(int mark)
        {
            if (mark < 0) return -1;
            for (int i = 0; i < _from.Count; i++)
                if (_from[i] >= 0 && _from[i] <= mark && mark < _to[i]) return i;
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
