namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A notice that has to be read after a load (I-0166: a death reload
    // asked in place that used a load says why). Held while the load runs
    // and given out once when the player is back. Pure: the caller says
    // whether the game is loading or at the title.
    // ------------------------------------------------------------------
    public sealed class AfterLoadNotice
    {
        /// No load seen for this long: the words go out anyway.
        public const float NoLoadSeconds = 10f;

        private string _why;
        private float _askedAt;
        private bool _sawLoad;

        public bool Waiting { get { return _why != null; } }

        public void Set(string why, float now)
        {
            _why = why;
            _askedAt = now;
            _sawLoad = false;
        }

        public void Drop() { _why = null; }

        /// The words, once, when they are due; else null. `away`: loading or at the title.
        public string Due(bool away, float now)
        {
            if (_why == null) return null;
            if (away) { _sawLoad = true; return null; }
            if (!_sawLoad && now - _askedAt < NoLoadSeconds) return null;
            string why = _why;
            _why = null;
            return why;
        }
    }
}
