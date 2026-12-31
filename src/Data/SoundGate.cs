namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // When the game's sounds are muted and when paused under a replay
    // (Game/WorldPace; T-2816). The mixer needs a moment for a mute, and
    // FMOD for a sound's stop. By the readings of 2026-12-31 (not shown):
    // - muted and paused at once, the mute was not carried out until the
    //   pause ended, and let a blip through then, once after each time it
    //   had played. So the mute comes first and the pause a moment later;
    // - let go in the frame the replay ended in, 0.1 to 0.16 s of what the pause had
    //   held was heard. So after a silent replay the mute stays a moment.
    // Pure: in the tests.
    // ------------------------------------------------------------------
    public sealed class SoundGate
    {
        public const float MuteFirst = 0.08f;   // seconds from the mute to the pause: some blocks of the mixer
        public const float HushFor = 0.2f;      // seconds of mute after the frame a silent replay ended in, which may be a long one
        public const int HushFrames = 3;        // and at least so many frames

        public bool Muted { get; private set; }
        public bool Paused { get; private set; }

        private float _mutedAt, _hushFrom;
        private int _leftIn;
        private bool _hush, _counts;

        /// The replay ends in this frame. One that was heard goes over into the game's sound at once.
        public void Leave(int frame)
        {
            if (!Muted) return;
            _hush = true;
            _counts = false;
            _leftIn = frame;
        }

        /// Every frame, `now` in real seconds. True when Muted or Paused is another than before.
        public bool Step(ReplayPace.Sound want, float now, int frame)
        {
            if (_hush && frame > _leftIn)
            {
                if (!_counts) { _counts = true; _hushFrom = now; }
                else if (frame - _leftIn >= HushFrames && now - _hushFrom >= HushFor) _hush = false;
            }
            bool mute = _hush || want != ReplayPace.Sound.On;
            if (mute && !Muted) _mutedAt = now;
            bool pause = want == ReplayPace.Sound.Paused && now - _mutedAt >= MuteFirst;
            bool other = mute != Muted || pause != Paused;
            Muted = mute;
            Paused = pause;
            return other;
        }

        /// What Step changed could not be told to the game yet: the next Step says it anew.
        public void Untold(bool muted, bool paused)
        {
            Muted = muted;
            Paused = paused;
        }

        /// Nothing is held any more, without a moment's wait.
        public void Open()
        {
            Muted = Paused = _hush = false;
        }
    }
}
