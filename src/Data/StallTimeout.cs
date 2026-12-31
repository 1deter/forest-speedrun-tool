namespace ForestOverlay.Data
{
    /// A download's timeout: the seconds with no progress, not the whole
    /// transfer's, so a slow connection still gets its file. Pure.
    public sealed class StallTimeout
    {
        private readonly float _seconds;
        private float _until;
        private float _last;

        public StallTimeout(float seconds, float now)
        {
            _seconds = seconds;
            _until = now + seconds;
        }

        /// True once nothing has come in for the whole wait. `progress`:
        /// 0..1, or the bytes so far; one that never moves (unknown length) is a plain timeout.
        public bool Expired(float now, float progress)
        {
            if (progress != _last)   // down too: a redirect starts the count again
            {
                _last = progress;
                _until = now + _seconds;
                return false;
            }
            return now > _until;
        }
    }
}
