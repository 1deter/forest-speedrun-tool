namespace ForestOverlay.Data
{
    /// A step that runs once per load, whichever caller asks first (T-0471:
    /// the subscriber prune, asked by GameFixesModule's own load watcher and
    /// by SavestateModule's, which poll at different moments). Re-armed only
    /// when a load starts (the in-load flag rises), not while it lasts.
    public sealed class OncePerLoad
    {
        private bool _taken;
        private bool _wasInLoad;

        /// Feed the watcher's in-load flag each tick.
        public void Observe(bool inLoad)
        {
            if (inLoad && !_wasInLoad) _taken = false;
            _wasInLoad = inLoad;
        }

        /// True for the first ask since the last load started.
        public bool TryTake()
        {
            if (_taken) return false;
            _taken = true;
            return true;
        }
    }
}
