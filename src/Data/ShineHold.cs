namespace ForestOverlay.Data
{
    /// The shine on pickups under a replay (T-2808). The game gives the shaders a number that rises in real time,
    /// written anew each frame; the replay shows it less what passed while it stood or ran slower. Pure (tested).
    public sealed class ShineHold
    {
        private double _behind;
        private float _last, _shown;
        private bool _begun;

        public void Begin()
        {
            _behind = 0;
            _begun = false;
        }

        /// The number to show for `raw`, the one found in the shaders; `rate` the replay's speed, 0 as it stands.
        /// Found as it was last shown, the game has not written since: it stays.
        public float Show(float raw, float rate)
        {
            if (_begun && raw == _shown) return _shown;
            if (_begun && raw > _last) _behind += (double)(raw - _last) * (1 - rate);
            _begun = true;
            _last = raw;
            return _shown = (float)(raw - _behind);
        }
    }
}
