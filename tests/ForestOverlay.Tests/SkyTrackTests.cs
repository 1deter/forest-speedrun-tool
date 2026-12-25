using System.Text;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class SkyTrackTests
    {
        // T-2519: the game lets the sun trail the clock; a replay that put it at the clock moved every shadow.
        [Fact]
        public void TheSunStandsWhereItWasNotWhereTheClockIs()
        {
            SkyTrack s = new SkyTrack();
            for (int i = 0; i <= 200; i++)
            {
                float t = i * 0.5f, clock = 350f + t * 0.13f;
                s.Read(t, SkyTrack.Clock, clock % 360f);
                s.Read(t, SkyTrack.Sun, (t < 60f ? 350f : clock) % 360f);   // it waits while the runner walks on, then catches up
            }
            s.End();
            SkyTrack r = Reread(s);
            Assert.Equal(350f, r.SunAt(30f), 1);
            Assert.Equal(353.9f, r.At(SkyTrack.Clock, 30f), 1);
            Assert.Equal(350f + 95f * 0.13f, r.SunAt(95f), 1);   // past 360 it goes on
            Assert.True(s.Line(SkyTrack.Sun).Keys.Count < 10);
        }

        [Fact]
        public void AnOlderRunsSunIsItsClock()
        {
            SkyTrack s = new SkyTrack();
            s.Read(0f, SkyTrack.Clock, 40f);
            Assert.Equal(40f, s.SunAt(5f));
            Assert.True(float.IsNaN(new SkyTrack().SunAt(5f)));
        }

        private static SkyTrack Reread(SkyTrack s)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(EveryKind.LinesOf(new Attempt { Sky = s }));
            SkyTrack r = new SkyTrack();
            foreach (string line in sb.ToString().Split('\n'))
            {
                string[] p = line.Split('|');
                if (SkyTrack.IsLine(p[0])) r.Parse(p);
            }
            return r;
        }

        [Theory]
        [InlineData(87f, false)]
        [InlineData(89f, true)]
        [InlineData(268f, true)]
        [InlineData(271f, false)]
        [InlineData(480f, true)]
        public void Night_is_from_dusk_to_dawn(float deg, bool dark) { Assert.Equal(dark, SkyClock.Dark(deg)); }

        [Fact]
        public void The_moon_is_kept_as_it_was()
        {
            SkyTrack s = new SkyTrack();
            for (int i = 0; i < 100; i++) s.Read(i * 0.5f, SkyTrack.Moon, 0.65f + i * 0.003f);
            s.End();
            Assert.InRange(Reread(s).At(SkyTrack.Moon, 25f), 0.785f, 0.815f);
        }

        [Fact]
        public void An_even_clock_takes_a_key_a_minute()
        {
            SkyTrack s = new SkyTrack();
            for (int i = 0; i <= 1200; i++) s.Read(i * 0.5f, SkyTrack.Clock, 40f + i * 0.065f);
            s.End();
            Assert.InRange(s.Line(SkyTrack.Clock).Keys.Count, 10, 13);
            SkyTrack r = Reread(s);
            for (int i = 0; i <= 1200; i += 7) Assert.InRange(r.At(SkyTrack.Clock, i * 0.5f), 40f + i * 0.065f - 0.03f, 40f + i * 0.065f + 0.03f);
        }

        [Fact]
        public void Every_reading_is_met_within_the_tolerance()
        {
            SkyTrack s = new SkyTrack();
            for (int i = 0; i < 4000; i++) s.Read(i * 0.5f, SkyTrack.Wind, Gust(i));
            s.End();
            Assert.True(s.Line(SkyTrack.Wind).Keys.Count < 1000);
            for (int i = 0; i < 4000; i++) Assert.InRange(s.At(SkyTrack.Wind, i * 0.5f), Gust(i) - 0.011f, Gust(i) + 0.011f);
        }

        private static float Gust(int i) { return 0.4f + 0.3f * (float)System.Math.Sin(i * 0.02); }

        [Fact]
        public void The_clock_goes_on_past_a_whole_turn()
        {
            SkyTrack s = new SkyTrack();
            for (int i = 0; i < 40; i++) s.Read(i * 0.5f, SkyTrack.Clock, (355f + i * 0.5f) % 360f);
            s.End();
            Assert.Equal(360f, s.At(SkyTrack.Clock, 5f), 1);
            Assert.Equal(374.5f, s.At(SkyTrack.Clock, 19.5f), 1);
        }

        [Fact]
        public void The_weather_is_kept_as_changes_and_found_at_any_time()
        {
            SkyTrack s = new SkyTrack();
            s.Weather(0f, "Idle", "None");
            s.Weather(5f, "Idle", "None");
            s.Weather(60f, "Raining", "Heavy");
            s.Weather(200f, "Idle", "Heavy");
            Assert.Equal(3, s.Changes.Count);
            SkyTrack r = Reread(s);
            Assert.Equal(0, r.ChangeAt(59f));
            Assert.Equal("Heavy", r.Changes[r.ChangeAt(60f)].Type);
            Assert.Equal(2, r.ChangeAt(900f));
            Assert.Equal(-1, new SkyTrack().ChangeAt(1f));
        }

        [Fact]
        public void An_unknown_value_and_a_broken_line_are_skipped()
        {
            SkyTrack s = new SkyTrack();
            s.Parse("wc|later|1|2".Split('|'));
            s.Parse("wc|clock|x|2".Split('|'));
            s.Parse("wc|clock".Split('|'));
            s.Read(0f, SkyTrack.Fog, float.NaN);
            Assert.True(s.Empty);
            Assert.True(float.IsNaN(s.At(SkyTrack.Clock, 1f)));
        }

        [Fact]
        public void A_run_keeps_its_sky_through_its_file()
        {
            Attempt a = Run();
            a.Sky = new SkyTrack();
            a.Sky.Read(0f, SkyTrack.Clock, 12f);
            a.Sky.Weather(0f, "Idle", "None");
            Attempt b = AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n'));
            Assert.Equal(12f, b.Sky.At(SkyTrack.Clock, 3f));
            Assert.Null(AttemptFormat.Parse(AttemptFormat.Write(Run()).Split('\n')).Sky);
        }

        private static Attempt Run()
        {
            Attempt a = new Attempt();
            for (int i = 0; i < 3; i++)
            {
                RunSample s = new RunSample();
                s.T = i;
                a.Samples.Add(s);
            }
            return a;
        }

        [Theory]
        [InlineData(40f, 60f, 60f)]       // the same day
        [InlineData(300f, 370f, 10f)]     // morning over midnight's turn: still day
        [InlineData(80f, 95f, 87.5f)]     // evening came in the run: the clock waits before it
        [InlineData(200f, 230f, 230f)]
        [InlineData(260f, 268f, 265.5f)]  // the new day is never entered
        [InlineData(260f, 290f, 265.5f)]
        [InlineData(100f, 80f, 88.5f)]
        [InlineData(280f, 262f, 270.5f)]
        [InlineData(268f, 300f, 268f)]
        public void The_clock_never_leaves_the_part_of_the_day_it_began_in(float began, float want, float expected)
        {
            float got = SkyClock.Safe(began, want);
            Assert.Equal(expected, got, 2);
            Assert.Equal(SkyClock.Part(began), SkyClock.Part(got));
        }
    }
}
