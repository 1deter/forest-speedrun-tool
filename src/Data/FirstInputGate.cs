namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // When `first-input` fires (Game/WorldEvents reads the inputs; this is
    // the edge logic, pure and tested - T-0536 slice 1).
    //
    // The rule: the first gameplay input after 0.25 s with none - a rising
    // edge, so an input held through a pause does not fire twice. A reading
    // that is not the game's (a cursor on screen, a placement this frame)
    // and the title screen / a load (Forget) leave it fired: the next event
    // needs a release, the still time and a new press.
    //
    // That edge alone has a hole at a run's start (proved live, T-0536
    // notes 2 A): a key held through the load walks the player with no
    // event, so the clock never starts. Rearm() is run mode's answer when
    // it arms the clock at control: the next reading that is the game's
    // fires if an input is down, whatever was held before; with nothing
    // held, the first press does.
    // ------------------------------------------------------------------
    public sealed class FirstInputGate
    {
        /// No input for this long before the event can fire again.
        public const float StillTime = 0.25f;

        private float _idleSince = -1f;
        private bool _fired = true;
        private bool _rearmed;

        /// The event has fired and waits for the still time (or nothing
        /// was read since a load).
        public bool Fired { get { return _fired; } }

        /// Rearm() was called and no reading of the game's has come since.
        public bool Rearmed { get { return _rearmed; } }

        /// The title screen / a load: the next reading is a baseline.
        public void Forget()
        {
            _fired = true;
            _rearmed = false;
            _idleSince = -1f;
        }

        /// A run's clock was armed at control: an input that is down on the
        /// next reading of the game's fires. Readings that are not the
        /// game's (`blocked`) keep it waiting; Forget drops it.
        public void Rearm()
        {
            _rearmed = true;
            _idleSince = -1f;
        }

        /// One reading. `active`: a gameplay input is down; `blocked`: the
        /// reading is not the game's (a cursor on screen, a placement this
        /// frame); `now` in seconds. True when the event fires.
        public bool Update(bool active, bool blocked, float now)
        {
            if (blocked)
            {
                if (!_rearmed) _fired = true;
                _idleSince = -1f;
                return false;
            }
            if (_rearmed) { _rearmed = false; _fired = false; }

            if (!active)
            {
                if (_idleSince < 0f) _idleSince = now;
                if (now - _idleSince >= StillTime) _fired = false;
                return false;
            }
            _idleSince = -1f;
            if (_fired) return false;
            _fired = true;
            return true;
        }
    }
}
