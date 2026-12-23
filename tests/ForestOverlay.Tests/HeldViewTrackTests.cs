using System.Linq;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    /// Data/HeldViewTrack: the map's squares, the camcorder's film, the held things' own animations (T-1218).
    public class HeldViewTrackTests
    {
        private static HeldViewSample Sample(string film, params uint[] drawn)
        {
            HeldViewSample s = new HeldViewSample { Film = film, Map = drawn.Length > 0, MapZ = -1708f, MapPlace = new Vector3(0.1f, 0.2f, 0.3f), Drawn = drawn };
            return s;
        }

        private static Attempt Saved(HeldViewTrack v)
        {
            Attempt a = new Attempt { Anim = new AnimTrack(1, new[] { "speed" }) { View = v } };
            a.Samples.Add(new RunSample());
            a.Anim.LayerKeys.Add(new AnimLayerKey { S = new AnimLayerState { Hash = 5, Rate = 1f, Weight = 1f } });
            return AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n'));
        }

        [Fact]
        public void The_map_takes_an_entry_only_when_it_changes()
        {
            HeldViewTrack v = new HeldViewTrack();
            HeldViewSample s = Sample("", 1u, 0u);
            v.Add(1f, s);
            v.Add(1.1f, s);
            s.Drawn[1] = 0x80000001u;      // the reader's own array, written over
            v.Add(2f, s);
            s.MapZ = -1178.557f;
            v.Add(3f, s);
            v.Add(4f, Sample(""));          // put away: nothing to say
            Assert.Equal(new[] { 1f, 2f, 3f }, v.Maps.Select(m => m.T));
            HeldViewTrack back = Saved(v).Anim.View;
            Assert.Equal(3, back.Maps.Count);
            Assert.False(HeldViewTrack.Bit(back.Maps[0].Drawn, 32));
            Assert.True(HeldViewTrack.Bit(back.Maps[1].Drawn, 0));
            Assert.True(HeldViewTrack.Bit(back.Maps[1].Drawn, 32));
            Assert.True(HeldViewTrack.Bit(back.Maps[1].Drawn, 63));
            Assert.False(HeldViewTrack.Bit(back.Maps[1].Drawn, 64));   // past the end
            Assert.Equal(-1178.557f, back.Maps[2].Z);
            Assert.Equal(new[] { 0, 0, 1, 2, 2 }, new[] { 0f, 1.5f, 2f, 3f, 99f }.Select(t => back.MapAt(t)));
            Assert.Equal(-1, new HeldViewTrack().MapAt(1f));
        }

        [Fact]
        public void A_film_is_there_from_its_start_to_its_end()
        {
            HeldViewTrack v = new HeldViewTrack();
            foreach (string film in new[] { "", "Films/a", "Films/a", "Films/back", "Films/a", "", "" }) v.Add(v.Films.Count + 1f, Sample(film));
            HeldViewTrack back = Saved(v).Anim.View;
            Assert.Equal(new[] { "Films/a", "Films/back", "Films/a", "" }, back.Films.Select(f => f.Path));
            Assert.Equal(-1, back.FilmAt(0.5f));
            Assert.Equal(3, back.FilmAt(100f));
        }

        [Fact]
        public void A_thing_taken_out_again_starts_its_animation_afresh()
        {
            HeldViewTrack v = new HeldViewTrack();
            HeldViewSample s = new HeldViewSample();
            for (int i = 0; i <= 30; i++) { s.Clear(); s.Clip("48/a|b", "77", i / 30f, 1f); v.Add(i / 30f, s); }
            Assert.Single(v.Clips[0].Track.Clips);
            for (int i = 0; i <= 5; i++) { s.Clear(); s.Clip("48/a|b", "77", i / 30f, 1f); v.Add(10f + i / 30f, s); }
            HeldViewTrack back = Saved(v).Anim.View;
            Assert.Equal("48/a b", back.Clips[0].Key);
            string state;
            float at;
            Assert.True(back.Clips[0].Track.ClipAt(0.5f, out state, out at));
            Assert.Equal("77", state);
            Assert.Equal(0.5f, at, 2);
            Assert.True(back.Clips[0].Track.ClipAt(10.1f, out state, out at));
            Assert.Equal(0.1f, at, 2);
        }

        [Fact]
        public void A_broken_line_is_skipped()
        {
            HeldViewTrack v = new HeldViewTrack();
            foreach (string l in new[] { "hm|1|2|3|4|5|123", "hm|1|2|3|4|5|xxxxxxxx", "hm|1|2", "hm|a|2|3|4|5|00000000", "ha|1|k|5|x|1", "ha|1", "hv|1" }) v.Read(l.Split('|'));
            Assert.Empty(v.Maps);
            Assert.Empty(v.Clips);
            Assert.Empty(v.Films);
            foreach (string kind in new[] { "ha", "hm", "hv" })
                Assert.False(HeldFxTrack.IsLine(kind) || HeldUpgradeTrack.IsLine(kind) || ActorSet.IsLine(kind) || BodyLookTrack.IsLine(kind));
        }

        [Fact]
        public void The_pin_stands_where_the_game_puts_it()
        {
            Assert.Equal(new Vector3(0.5f, -0.5f, 0f), HeldViewTrack.Pin(new Vector3(-100f, 9f, -200f), -100f, 100f, -200f, 200f));
            Assert.Equal(new Vector3(-0.25f, 0.25f, 0f), HeldViewTrack.Pin(new Vector3(50f, 9f, 100f), -100f, 100f, -200f, 200f));
        }

        [Fact]
        public void A_film_plays_when_run_into_and_stands_when_dragged_into()
        {
            FilmPlay p = new FilmPlay();
            p.Reset();
            Assert.Equal(FilmPlay.Act.None, p.Step(-1, 0f, 9f, false));
            Assert.Equal(FilmPlay.Act.Start, p.Step(0, 9.9f, 10f, false));
            Assert.Equal(FilmPlay.Act.None, p.Step(0, 9.9f, 10.1f, false));
            Assert.Equal(FilmPlay.Act.Pause, p.Step(0, 9.9f, 10.1f, true));
            Assert.Equal(FilmPlay.Act.None, p.Step(0, 9.9f, 10.1f, true));
            Assert.Equal(FilmPlay.Act.GoOn, p.Step(0, 9.9f, 10.2f, false));
            Assert.Equal(FilmPlay.Act.Still, p.Step(0, 9.9f, 30f, false));    // dragged on
            Assert.Equal(FilmPlay.Act.None, p.Step(0, 9.9f, 30.1f, false));
            Assert.Equal(FilmPlay.Act.None, p.Step(0, 9.9f, 20f, true));      // and back: it stands already
            Assert.Equal(FilmPlay.Act.Start, p.Step(0, 9.9f, 10f, true));     // to its start
            Assert.Equal(FilmPlay.Act.Off, p.Step(-1, 0f, 5f, false));
            Assert.Equal(FilmPlay.Act.Start, p.Step(1, 5.1f, 5.2f, false));   // the next film
            Assert.Equal(FilmPlay.Act.Start, p.Step(2, 6f, 6f, false));
        }
    }
}
