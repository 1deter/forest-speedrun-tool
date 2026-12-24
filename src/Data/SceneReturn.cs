namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Waits for a scene we had unloaded to be back for good (T-2299): it goes
    // (or is taken to have, after 3 s), comes back within 10 s, and stays the
    // same load for a second, in which its pickups switch on. One that goes
    // again meanwhile (a cave door's own unload) is waited for anew.
    // Asked every frame with the time and the scene's handle, 0 = not loaded.
    // ------------------------------------------------------------------
    public sealed class SceneReturn
    {
        public enum Is { Waiting, Back, NotBack }

        public const float ToGo = 3f, ToCome = 10f, ToSettle = 1f;

        private float _from;
        private bool _gone;
        private int _handle;

        /// It was seen unloaded at all.
        public bool SawUnload { get; private set; }

        public SceneReturn(float now) { _from = now; }

        public Is Step(float now, int handle)
        {
            if (handle == 0) SawUnload = true;
            if (!_gone)
            {
                // Still loaded before the unload lands.
                if (handle != 0 && now - _from < ToGo) return Is.Waiting;
                _gone = true;
                _from = now;
            }
            if (handle != _handle)
            {
                _handle = handle;
                _from = now;
            }
            if (handle == 0) return now - _from < ToCome ? Is.Waiting : Is.NotBack;
            return now - _from < ToSettle ? Is.Waiting : Is.Back;
        }
    }
}
