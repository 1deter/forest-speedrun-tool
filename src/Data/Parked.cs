namespace ForestOverlay.Data
{
    /// A thing of the game's moved far off screen for a while, by its x alone, and put
    /// back (Game/GameHudLines: the bottom-left lines while a replay is on). The game may
    /// place it again meanwhile: that place is then the one to go back to.
    public sealed class Parked
    {
        /// How far left the thing goes.
        public const float Away = 100000f;

        private bool _on;
        private float _home;

        public bool On { get { return _on; } }

        /// The x to set now, `x` being where it is. Call every frame while parked.
        public float Park(float x)
        {
            if (!_on || x > _home - Away * 0.5f) _home = x;
            _on = true;
            return _home - Away;
        }

        /// The x to set on the way out: the place it came from, or `x` when it was not
        /// away (never parked, or the game has placed it again).
        public float Back(float x)
        {
            bool away = _on && x <= _home - Away * 0.5f;
            _on = false;
            return away ? _home : x;
        }

        /// Where it belongs, `x` being where it is.
        public float Home(float x) { return _on && x <= _home - Away * 0.5f ? _home : x; }

        /// The thing is gone (a load): nothing to put back.
        public void Forget() { _on = false; }
    }
}
