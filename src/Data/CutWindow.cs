namespace ForestOverlay.Data
{
    // When what the pool takes back goes without its fade (Game/PoolFade):
    // for a time, or inside a call of ours. In seconds of the real clock.
    public sealed class CutWindow
    {
        private float _until;
        private bool _timed;
        private int _inside;

        public bool Open(float now) { return _inside > 0 || _timed && now < _until; }

        /// At least so long; one asked for longer stays.
        public void For(float now, float seconds)
        {
            if (Timed(now) && _until > now + seconds) return;
            Until(now, seconds);
        }

        /// So long and no longer.
        public void Until(float now, float seconds)
        {
            _until = now + seconds;
            _timed = true;
        }

        public void Begin() { _inside++; }
        public void End() { if (_inside > 0) _inside--; }

        public void Close()
        {
            _timed = false;
            _inside = 0;
        }

        private bool Timed(float now) { return _timed && now < _until; }
    }
}
