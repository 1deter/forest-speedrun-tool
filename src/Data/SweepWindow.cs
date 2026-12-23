using System.Collections.Generic;

namespace ForestOverlay.Data
{
    /// The span in which a savestate restore holds the streaming scenes
    /// unloaded (T-0504). A sweep (a streaming loader's DelayedCleanUp) asked
    /// for by an object that was not already sweeping when the window opened
    /// is blocked: it would only free memory the scenes take back a moment
    /// later. Ids are GetInstanceID()s. A window left open (a restore that
    /// failed) stops blocking after MaxOpenSeconds, so a cave's own sweeps
    /// are never held for long. Pure: the caller passes the time.
    public sealed class SweepWindow
    {
        public const float MaxOpenSeconds = 10f;

        private readonly HashSet<int> _preQueued = new HashSet<int>();
        private bool _open;
        private float _openedAt;

        /// Sweeps blocked since the last Open (kept after Close, for the report).
        public int Blocked { get; private set; }

        public bool IsOpen { get { return _open; } }

        /// Open (or reopen: the count and the set start over). preQueued =
        /// the ids already sweeping, which the game asked for and which run.
        public void Open(IEnumerable<int> preQueued, float now)
        {
            _preQueued.Clear();
            if (preQueued != null)
                foreach (int id in preQueued) _preQueued.Add(id);
            Blocked = 0;
            _openedAt = now;
            _open = true;
        }

        /// True (and counted) when this id's sweep must not run now.
        public bool Blocks(int id, float now)
        {
            if (!_open) return false;
            if (now - _openedAt >= MaxOpenSeconds) return false;
            if (_preQueued.Contains(id)) return false;
            Blocked++;
            return true;
        }

        /// A cave entry's sweep (T-1712): asked for by the surface scenes'
        /// unload with the player already in the cave (also one a load or
        /// a restore put there). On the surface it runs as the game made it.
        public static bool SkipsEntry(bool switchedOn, bool inCaves)
        {
            return switchedOn && inCaves;
        }

        /// Whether the id was already sweeping when the window opened.
        public bool WasPreQueued(int id)
        {
            return _preQueued.Contains(id);
        }

        public void Close()
        {
            _open = false;
            _preQueued.Clear();
        }
    }
}
