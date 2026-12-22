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
    //
    // A practice spot that starts on the first input has the same hole at
    // every restart (author, 2026-12-22, T-1286: a movement key held through
    // it moved him freely with no clock), and more ways into it: a press
    // within the still time, a placement or a cursor in the frame of the
    // press. Rearm(true) stays primed until the event has fired.
    // ------------------------------------------------------------------
    public sealed class FirstInputGate
    {
        /// No input for this long before the event can fire again.
        public const float StillTime = 0.25f;

        private float _idleSince = -1f;
        private bool _fired = true;
        private bool _rearmed;
        private bool _untilFired;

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
            _untilFired = false;
            _idleSince = -1f;
        }

        /// A run's clock was armed at control: an input that is down on the
        /// next reading of the game's fires. Readings that are not the
        /// game's (`blocked`) keep it waiting; Forget drops it. `untilFired`
        /// (a practice spot): a reading with nothing down keeps it too, so
        /// nothing that blocks a reading later can lose the first input.
        public void Rearm(bool untilFired = false)
        {
            _rearmed = true;
            _untilFired = untilFired;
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
            if (_rearmed) { _rearmed = _untilFired && !active; _fired = false; }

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

    // ------------------------------------------------------------------
    // What must not count as a practice spot's first input (T-1286): the
    // press that made the restart, still down when the wait begins (Restart
    // bound to R, a key of the game's), and whatever was pressed in a menu
    // and is still down when it closes (the click on GO, Enter in the
    // search). While one of those is down only movement counts: movement
    // moves the player, so the clock must run whatever else is held.
    // Pure; Game/WorldEvents feeds it once a frame.
    // ------------------------------------------------------------------
    public sealed class InputGuard
    {
        private bool _launch, _menu;

        /// Only a movement input counts as the first input now.
        public bool MovementOnly { get { return _launch || _menu; } }

        /// A spot was placed; `launchDown`: the key that did it is still down.
        public void Placed(bool launchDown)
        {
            _launch = launchDown;
        }

        /// `cursor`: a cursor is on screen; `anyDown`: a key or button is
        /// down; `newPress`: one went down this frame (a press made in the
        /// game is the game's, whatever is still held from a menu);
        /// `launchDown`: the key that placed the spot is down.
        public void Update(bool cursor, bool anyDown, bool newPress, bool launchDown)
        {
            if (!launchDown) _launch = false;
            if (cursor) _menu = anyDown;
            else if (!anyDown || newPress) _menu = false;
        }

        public void Forget()
        {
            _launch = false;
            _menu = false;
        }
    }
}
