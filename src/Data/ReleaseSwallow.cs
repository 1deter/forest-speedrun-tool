namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The release of a press a frame swallowed (T-0775's stuck bands, fixed
    // in T-0774): a press on a stuck band hits nothing under it, and its
    // release is swallowed too. Kept only while the frame keeps being drawn:
    // a frame not drawn at the release (a tab change, a closed page) never
    // sees it, and the next real click's release was eaten. So a press is
    // dropped when the frame missed a frame, and any new press replaces it.
    // Pure; Core/BlockFrame holds one.
    // ------------------------------------------------------------------
    public sealed class ReleaseSwallow
    {
        private bool _on;
        private int _frame = int.MinValue;

        /// True while a swallowed press waits for its release.
        public bool Waiting { get { return _on; } }

        /// The frame is drawn at `frame` (any event; called every draw): a press kept
        /// from before a frame it was not drawn in is dropped.
        public void Drawn(int frame)
        {
            if (_frame != int.MinValue && frame > _frame + 1) _on = false;
            _frame = frame;
        }

        /// A press reached the frame: `swallowed` when the frame took it (its release goes too).
        public void Press(bool swallowed) { _on = swallowed; }

        /// A release reached the frame: true when it is the swallowed press's (take it).
        public bool Release()
        {
            bool was = _on;
            _on = false;
            return was;
        }
    }
}
