namespace ForestOverlay.Data
{
    /// Whether a run's track says "in a cave" when the game does (T-2265). The track's cave marks
    /// come from the game's cave number, which only its own doors and ropes set: a runner put into
    /// a cave another way is in one by the game's flag alone (game-notes, the row `cave-enter-<cave>`), and the
    /// replay showed that cave as lit as the surface. Told of every mark; one is missing once the two
    /// disagree for Wait seconds, as a door sets flag and number at different moments. Pure.
    public sealed class CaveSide
    {
        public const float Wait = 2f;

        public enum Missing { None, Entry, Exit }

        private bool _known, _in;
        private string _cave = "";
        private float _since = -1f;

        /// The cave the track has the runner in; "" for one without a number, or none.
        public string Cave { get { return _cave; } }

        /// The side is known; InCave which one the track has.
        public bool Known { get { return _known; } }
        public bool InCave { get { return _in; } }

        /// A run begins: in whatever the first Look says.
        public void Begin()
        {
            _known = false;
            _since = -1f;
        }

        /// The game says nothing worth hearing now (a load, the lab): the wait starts anew after it.
        public void Skip() { _since = -1f; }

        /// A door walks the runner through: the number is the other side's already, the flag not yet. A run
        /// that begins in it began on the flag's side.
        public void Walks(bool inCave)
        {
            if (!_known) Told(inCave, "");
            _since = -1f;
        }

        /// A mark just written.
        public void Told(bool inCave, string cave)
        {
            _known = true;
            _in = inCave;
            _cave = inCave ? cave ?? "" : "";
            _since = -1f;
        }

        /// The mark the track lacks now; the caller writes it and tells. `cave` "" = no number.
        public Missing Look(bool inCave, string cave, float now)
        {
            if (!_known) Told(inCave, cave);
            bool other = inCave && !string.IsNullOrEmpty(cave) && cave != _cave;
            if (inCave == _in && !other) { _since = -1f; return Missing.None; }
            if (_since < 0f || now < _since) _since = now;
            if (now - _since < Wait) return Missing.None;
            return inCave ? Missing.Entry : Missing.Exit;
        }
    }
}
