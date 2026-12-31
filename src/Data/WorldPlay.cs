using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// One thing a run changed, over the whole run (T-1210).
    public sealed class WorldThing
    {
        public string Kind;
        public string Name;
        public Vector3 P;
        /// Its first state; a taken pickup's says which part of a bigger thing it was (WorldMark.GoneAs).
        public string First;
        /// Its latest change at the playhead, an index into the marks; -1 =
        /// not changed yet: as the watcher's world has it.
        public int Now = -1;
    }

    // ------------------------------------------------------------------
    // The world's changes under a replay's playhead (Data/WorldSet): which
    // state each thing has at a time. Going there forwards or backwards,
    // by a frame or by the whole run, ends the same; only the things whose
    // state differs are handed out, so a frame with no change costs two
    // comparisons.
    // ------------------------------------------------------------------
    public sealed class WorldPlay
    {
        public readonly List<WorldThing> Things = new List<WorldThing>();

        private readonly KeyList<WorldMark> _marks;
        private readonly int[] _thing;    // per mark: its thing
        private readonly int[] _before;   // per mark: the same thing's mark before it, -1 = none
        private readonly bool[] _told;    // per thing: already in this Go's list
        private int _done;                // marks at or before the playhead

        public WorldPlay(WorldSet set)
        {
            _marks = set != null ? set.Marks : new KeyList<WorldMark>();
            _thing = new int[_marks.Count];
            _before = new int[_marks.Count];
            Dictionary<string, int> known = new Dictionary<string, int>();
            List<int> last = new List<int>();
            for (int i = 0; i < _marks.Count; i++)
            {
                WorldMark m = _marks[i];
                string key = m.Kind + "|" + m.Name + "|" + PositionKey.Of(m.P.x, m.P.y, m.P.z);
                int at;
                // What was taken is gone for good: two of one kind in one spot are two things.
                if (m.Kind == WorldMark.Pickup || !known.TryGetValue(key, out at))
                {
                    at = Things.Count;
                    known[key] = at;
                    WorldThing n = new WorldThing();
                    n.Kind = m.Kind;
                    n.Name = m.Name;
                    n.P = m.P;
                    n.First = m.Value;
                    Things.Add(n);
                    last.Add(-1);
                }
                _thing[i] = at;
                _before[i] = last[at];
                last[at] = i;
            }
            _told = new bool[Things.Count];
        }

        /// The change a thing's Now names.
        public WorldMark Mark(int i) { return _marks[i]; }

        /// To time t. `changed` (cleared first) gets each thing whose state
        /// is another one now, once.
        public void Go(float t, List<int> changed)
        {
            changed.Clear();
            int due = _done;
            while (due < _marks.Count && _marks[due].T <= t) due++;
            while (due > 0 && _marks[due - 1].T > t) due--;
            if (due == _done) return;
            if (due > _done)
                for (int i = _done; i < due; i++) Set(i, i, changed);
            else
                for (int i = _done - 1; i >= due; i--) Set(i, _before[i], changed);
            _done = due;
            for (int i = 0; i < changed.Count; i++) _told[changed[i]] = false;
        }

        private void Set(int mark, int now, List<int> changed)
        {
            int at = _thing[mark];
            Things[at].Now = now;
            if (_told[at]) return;
            _told[at] = true;
            changed.Add(at);
        }

        /// The state a thing has at the playhead; null = as in the watcher's world.
        public string StateOf(int thing)
        {
            int now = Things[thing].Now;
            return now < 0 ? null : _marks[now].Value;
        }
    }
}
