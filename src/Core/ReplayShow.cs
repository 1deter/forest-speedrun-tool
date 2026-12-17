namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // What a replay shows besides the world (T-0783; mock
    // docs/mocks/T-0712-modes.html rp / ra): the replay bar's SPLITS /
    // INPUTS / ACTIONS words, each on its key (1 / 2 / 3 by default). The
    // replay (PracticeRunModule, practice file) sets it every frame it plays;
    // the timer panel and the input overlay (Core) read it, so neither names
    // a practice type. Off the replay (On false) it says nothing.
    // ------------------------------------------------------------------
    public sealed class ReplayShow
    {
        /// A replay is playing with its bar (no F2 window over it).
        public bool On;
        /// The timer panel shows the watched run's splits.
        public bool Splits = true;
        /// The input overlay shows the watched run's inputs.
        public bool Inputs = true;
        /// The actions are listed under their split in the timer (and leave the bar's clock line).
        public bool Actions;
        /// How far up from the screen's bottom edge the replay's bar and key row reach, with a
        /// gap (screen pixels; 0 while the bar is hidden): the input overlay sits above it, at
        /// the left (forest-ux I-0215, mock rp .inp).
        public float ClearBottom;

        public bool HidesSplits { get { return On && !Splits; } }
        public bool HidesInputs { get { return On && !Inputs; } }
    }
}
