using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class SoundGateTests
    {
        private const ReplayPace.Sound On = ReplayPace.Sound.On, Muted = ReplayPace.Sound.Muted, Paused = ReplayPace.Sound.Paused;

        private readonly SoundGate _g = new SoundGate();
        private float _now = 100f;
        private int _frame = 1000;

        private string Go(ReplayPace.Sound want, float step = 0.01f)
        {
            _now += step;
            _frame++;
            bool m = _g.Muted, p = _g.Paused;
            Assert.Equal(_g.Step(want, _now, _frame), m != _g.Muted || p != _g.Paused);
            return (_g.Muted ? "m" : "-") + (_g.Paused ? "p" : "-");
        }

        private void Silence()
        {
            for (int i = 0; i < 20; i++) Go(Paused);
            Assert.True(_g.Muted && _g.Paused);
        }

        [Fact]
        public void A_pause_is_mute_at_once_and_paused_a_moment_later()
        {
            Assert.Equal("--", Go(On));
            Assert.Equal("m-", Go(Paused));
            float at = _now;
            while (Go(Paused) == "m-") Assert.True(_now - at < SoundGate.MuteFirst + 0.02f);
            Assert.True(_now - at >= SoundGate.MuteFirst - 0.001f);
            Assert.True(_g.Muted);
        }

        [Fact]
        public void Play_is_heard_in_the_same_frame()
        {
            Go(Paused);
            Assert.Equal("--", Go(On));   // two quick SPACEs
            Silence();
            Assert.Equal("--", Go(On));
        }

        [Fact]
        public void Settling_in_a_pause_stays_mute_and_is_paused_at_once_after()
        {
            Silence();
            for (int i = 0; i < 50; i++) Assert.Equal("m-", Go(Muted));
            Assert.Equal("mp", Go(Paused));
        }

        [Fact]
        public void After_a_silent_replay_the_game_is_heard_a_moment_later()
        {
            Silence();
            _g.Leave(_frame);
            Assert.True(_g.Step(On, _now, _frame));   // the pause ends in that frame
            Assert.Equal("m-", (_g.Muted ? "m" : "-") + (_g.Paused ? "p" : "-"));
            Assert.Equal("m-", Go(On, 0.4f));          // the restore's long frame doesn't count
            float from = _now;
            int n = 0;
            while (Go(On) == "m-") Assert.True(++n < 30);
            Assert.InRange(_now - from, SoundGate.HushFor - 0.001f, SoundGate.HushFor + 0.02f);
            Assert.Equal("--", Go(On));
        }

        [Fact]
        public void What_the_game_was_not_told_is_said_again()
        {
            Silence();
            Assert.True(_g.Step(On, ++_now, ++_frame));
            _g.Untold(true, true);
            Assert.True(_g.Step(On, ++_now, ++_frame));
            Assert.False(_g.Step(On, ++_now, ++_frame));
            Assert.False(_g.Muted || _g.Paused);
        }

        [Fact]
        public void Slow_frames_are_counted_too()
        {
            Silence();
            _g.Leave(_frame);
            Assert.Equal("m-", Go(On, 0.3f));
            Assert.Equal("m-", Go(On, 0.3f));
            Assert.Equal("--", Go(On, 0.3f));
        }

        [Fact]
        public void A_replay_that_was_heard_leaves_nothing_mute()
        {
            Go(On);
            _g.Leave(_frame);
            Assert.Equal("--", Go(On));
        }

        [Fact]
        public void Watch_again_at_once_ends_heard()
        {
            Silence();
            _g.Leave(_frame);
            Go(Muted);
            int n = 0;
            while (Go(On) != "--") Assert.True(++n < 30);
            Silence();
            _g.Open();
            Assert.False(_g.Muted || _g.Paused);
        }
    }
}
