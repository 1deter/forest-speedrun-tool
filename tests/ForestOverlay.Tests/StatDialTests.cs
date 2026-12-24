using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class StatDialTests
    {
        private static readonly string[] Names =
            { "Health", "HealthTarget", "HealthResult", "HealthTargetResult", "Fullness", "Thirst", "Starvation", "ArmorVis" };

        private static Attempt Run(bool dial)
        {
            Attempt a = new Attempt();
            string[] own = StatDial.Channels();
            a.Channels = new string[Names.Length + (dial ? own.Length : 0)];
            Names.CopyTo(a.Channels, 0);
            if (dial) own.CopyTo(a.Channels, Names.Length);
            return a;
        }

        private static void Add(Attempt a, float t, params float[] v)
        {
            StateSample s = new StateSample();
            s.T = t;
            s.Values = new float[a.Channels.Length];
            v.CopyTo(s.Values, 0);
            a.States.Add(s);
        }

        private static void Set(Attempt a, int state, string channel, float v) { a.States[state].Values[a.ChannelIndex(channel)] = v; }

        [Fact]
        public void The_bars_glide_between_two_readings_and_stand_across_a_gap()
        {
            Attempt a = Run(false);
            Add(a, 1f, 80f, 100f, 0.9f, 1f, 1f, 0.2f, 0f, 0f);
            Add(a, 1.2f, 60f, 60f, 0.8f, 0.8f, 0.2f, 0.4f, 0f, 0f);
            Add(a, 9f, 20f, 20f, 0.6f, 0.6f, 0.2f, 0.4f, 0f, 0f);
            StatDialPlay p = new StatDialPlay(a);

            Assert.True(p.At(0f));
            Assert.Equal(0.9f, p.Fill[StatDial.Health], 3);
            Assert.True(p.Has(StatDial.HealthTo));
            Assert.Equal(0.81f, p.Fill[StatDial.Stomach], 3);
            Assert.True(p.At(1.1f));
            Assert.Equal(0.85f, p.Fill[StatDial.Health], 3);
            Assert.Equal(0.7f, p.Fill[StatDial.Water], 3);
            Assert.True(p.At(5f));
            Assert.Equal(0.8f, p.Fill[StatDial.Health], 3);
            Assert.Equal(0.21f, p.Fill[StatDial.Stomach], 3);
            Assert.False(p.Has(StatDial.HealthTo));
            Assert.True(p.At(100f));
            Assert.Equal(0.6f, p.Fill[StatDial.Health], 3);
        }

        [Fact]
        public void An_older_run_has_the_bars_and_no_mark()
        {
            Attempt a = Run(false);
            Add(a, 0f, 10f, 10f, 0.55f, 0.55f, 0.1f, 1f, 0.5f, 3f);
            StatDialPlay p = new StatDialPlay(a);
            Assert.True(p.At(0f));
            Assert.True(p.Has(StatDial.Shown));
            Assert.True(p.Has(StatDial.Health));
            Assert.False(p.Has(StatDial.HealthLow));
            Assert.False(p.Has(StatDial.Air));
            Assert.False(p.HasMarks);
        }

        [Fact]
        public void A_run_without_values_shows_nothing()
        {
            StatDialPlay p = new StatDialPlay(new Attempt());
            Assert.False(p.Any);
            Assert.False(p.At(1f));
        }

        [Fact]
        public void What_was_on_is_on_and_a_gauge_does_not_glide_down_as_it_goes()
        {
            Attempt a = Run(true);
            Add(a, 0f);
            Add(a, 0.2f);
            Set(a, 0, StatDial.OnChannel, 1 << StatDial.Shown | 1 << StatDial.Air | 1 << StatDial.EnergyLow);
            Set(a, 0, "DialAir", 0.8f);
            Set(a, 1, StatDial.OnChannel, 1 << StatDial.EnergyLow);
            StatDialPlay p = new StatDialPlay(a);
            p.At(0.1f);
            Assert.True(p.Has(StatDial.Shown) && p.Has(StatDial.Air) && p.Has(StatDial.EnergyLow));
            Assert.Equal(0.8f, p.Fill[StatDial.Air], 3);
            p.At(0.2f);
            Assert.False(p.Has(StatDial.Shown));
            Assert.False(p.Has(StatDial.Air));
        }

        [Fact]
        public void The_armour_kinds_come_back_from_the_file()
        {
            int[] worn = { 1, 2, 4, 8, 9, 0, 1, 1, 2, 31 };
            Attempt a = Run(true);
            Add(a, 0f);
            for (int i = 0; i < StatDial.ArmourChannels.Length; i++) Set(a, 0, StatDial.ArmourChannels[i], StatDial.Pack(worn, i));
            Set(a, 0, StatDial.OnChannel, (1 << StatDial.Read) - 1);
            a.Samples.Add(new RunSample());
            Attempt b = AttemptFormat.Parse(AttemptFormat.Write(a).Replace("\r", "").Split('\n'));
            StatDialPlay p = new StatDialPlay(b);
            Assert.True(p.At(0f));
            Assert.True(p.HasMarks);
            Assert.Equal(worn, p.Kinds);
            for (int i = 0; i < StatDial.Read; i++) Assert.True(p.Has(i));
        }

        [Fact]
        public void The_dials_own_channels_are_not_offered_as_values()
        {
            System.Collections.Generic.List<string> all = ReplayValues.Choices(Run(true).Channels);
            Assert.Contains("ArmorVis", all);
            Assert.DoesNotContain(all, StatDial.IsOwn);
        }

        [Fact]
        public void A_mark_stands_for_a_slot_counted_back_from_the_newest()
        {
            int[] worn = { 1, 2, 4, 0, 0, 0, 0, 0, 0, 0 };
            Assert.Equal(1, StatDial.Mark(worn, 1, 10, 0));
            Assert.Equal(0, StatDial.Mark(worn, 1, 10, 1));
            Assert.Equal(4, StatDial.Mark(worn, 3, 10, 0));
            Assert.Equal(2, StatDial.Mark(worn, 3, 10, 1));
            worn[0] = StatDial.WarmSuit;
            Assert.Equal(StatDial.WarmSuit, StatDial.Mark(worn, 0, 10, 7));
            Assert.Equal(0, StatDial.Mark(worn, 0, 0, 0));
        }
    }
}
