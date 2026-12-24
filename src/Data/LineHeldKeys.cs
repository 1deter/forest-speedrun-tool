namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The command line's Enter, Esc and mouse button while held (T-2199, I-1172).
    // Windows repeats a held key as new presses: here a held one is one press,
    // never the second Enter a wiping command waits for, and once it has closed
    // the line its repeats belong to nobody, or they would answer a box behind.
    // Nor does the release of a click that closed it.
    // Pure; Modules/CommandLineModule holds one.
    // ------------------------------------------------------------------
    public sealed class LineHeldKeys
    {
        private bool _enter, _esc, _mouse;

        /// Before each event: which of the two are down now.
        public void Poll(bool enterDown, bool escDown)
        {
            _enter &= enterDown;
            _esc &= escDown;
        }

        /// A press reached the open line: false for a repeat.
        public bool Enter() { bool first = !_enter; _enter = true; return first; }
        public bool Esc() { bool first = !_esc; _esc = true; return first; }

        /// A mouse press, `taken` by the open line or not; the last one counts.
        public void MousePress(bool taken) { _mouse = taken; }

        /// A mouse release: true when it ends a press the line took.
        public bool MouseRelease() { bool was = _mouse; _mouse = false; return was; }

        /// The line is closed: this press is the repeat of one it took.
        public bool Swallows(bool enter, bool esc) { return (enter && _enter) || (esc && _esc); }
    }
}
