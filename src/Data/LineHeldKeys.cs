namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The command line's Enter and Esc while they are held (T-2197, I-1172).
    // Windows repeats a held key as new presses: here a held one is one press,
    // never the second Enter a wiping command waits for, and once it has closed
    // the line its repeats belong to nobody, or they would answer a box behind.
    // Pure; Modules/CommandLineModule holds one.
    // ------------------------------------------------------------------
    public sealed class LineHeldKeys
    {
        private bool _enter, _esc;

        /// Before each event: which of the two are down now.
        public void Poll(bool enterDown, bool escDown)
        {
            _enter &= enterDown;
            _esc &= escDown;
        }

        /// A press reached the open line: false for a repeat.
        public bool Enter() { bool first = !_enter; _enter = true; return first; }
        public bool Esc() { bool first = !_esc; _esc = true; return first; }

        /// The line is closed: this press is the repeat of one it took.
        public bool Swallows(bool enter, bool esc) { return (enter && _enter) || (esc && _esc); }
    }
}
