using System.Collections.Generic;
using System.Text;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The runner's own screen (Data/ScreenFxTrack, T-1185): blood, frost,
    // grey, water and the camera's shake - changes only, the sx lines, and
    // the screen at a time.
    // ------------------------------------------------------------------
    public class ScreenFxTrackTests
    {
        private static ScreenFxState Blood(float b) { ScreenFxState s = default(ScreenFxState); s.Blood = b; return s; }

        /// Clear for 10 s, a hit with a 0.3 s shake, the blood gone by 12 s.
        private static ScreenFxTrack Hit()
        {
            ScreenFxTrack t = new ScreenFxTrack();
            for (int i = 0; i <= 600; i++)
            {
                float at = i / 30f;
                ScreenFxState s = Blood(at < 10f ? 0f : Mathf.Max(0f, 0.8f - (at - 10f) * 0.4f));
                if (at >= 10f && at < 10.3f) { s.Roll = i % 2 == 0 ? 4f : -4f; s.Shake = new Vector3(0.05f, 0f, 0f); }
                t.Add(at, s);
            }
            return t;
        }

        [Fact]
        public void AClearScreenWritesNothing()
        {
            ScreenFxTrack t = new ScreenFxTrack();
            for (int i = 0; i < 300; i++)
            {
                ScreenFxState s = default(ScreenFxState);
                s.Roll = i % 2 * 0.05f;
                s.Shake = new Vector3(0f, 0.002f, 0f);
                s.WaterLevel = 40f;      // a surface it is not under
                t.Add(i / 30f, s);
            }
            Assert.Empty(t.Keys);
            Assert.Equal(0f, t.At(3f).Blood);
        }

        [Fact]
        public void AHitStartsWhenItDidAndFadesToNothing()
        {
            ScreenFxTrack t = Hit();
            Assert.InRange(t.Keys.Count, 10, 70);
            Assert.Equal(0f, t.At(5f).Blood);
            Assert.Equal(0f, t.At(9.95f).Blood);
            Assert.InRange(t.At(10.1f).Blood, 0.7f, 0.8f);
            Assert.InRange(t.At(11f).Blood, 0.36f, 0.44f);
            Assert.Equal(0f, t.At(19f).Blood);
            Assert.Equal(4f, t.At(10f).Roll);
            Assert.Equal(0f, t.At(10.5f).Roll);
            Assert.Equal(0f, t.At(10.5f).Shake.x);
        }

        [Fact]
        public void GreyAndWaterSwitchAtTheirTime()
        {
            ScreenFxTrack t = new ScreenFxTrack();
            for (int i = 0; i <= 300; i++)
            {
                ScreenFxState s = default(ScreenFxState);
                s.InWater = i >= 90 && i < 180;
                s.WaterLevel = 41.5f;
                s.Grey = i >= 240;
                t.Add(i / 30f, s);
            }
            Assert.False(t.At(2.98f).InWater);
            Assert.True(t.At(3.01f).InWater);
            Assert.Equal(41.5f, t.At(4f).WaterLevel);
            Assert.False(t.At(6.01f).InWater);
            Assert.False(t.At(7.9f).Grey);
            Assert.True(t.At(9f).Grey);
        }

        /// 95 degrees, a book from 5 s to 9 s at 70, each way in 0.3 s.
        private static ScreenFxTrack Zoom()
        {
            ScreenFxTrack t = new ScreenFxTrack();
            for (int i = 0; i <= 600; i++)
            {
                float at = i / 30f;
                float book = Mathf.Min(1f, Mathf.Max(0f, (at - 5f) / 0.3f)) - Mathf.Min(1f, Mathf.Max(0f, (at - 9f) / 0.3f));
                t.Add(at, new ScreenFxState { View = 95f - 25f * book });
            }
            return t;
        }

        [Fact]
        public void TheFieldOfViewComesBack()
        {
            Attempt a = new Attempt { Screen = Zoom() };
            a.Samples.Add(new RunSample());
            Assert.InRange(a.Screen.Keys.Count, 10, 25);
            ScreenFxTrack r = AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n')).Screen;
            Assert.Equal(95f, r.At(0f).View, 1);
            Assert.Equal(95f, r.At(4.9f).View, 1);
            Assert.Equal(82.5f, r.At(5.15f).View, 0);
            Assert.Equal(70f, r.At(7f).View, 1);
            Assert.Equal(95f, r.At(15f).View, 1);
            Assert.Equal(95f, r.NormalView(20f, null), 1);
            Assert.Equal(0f, Hit().NormalView(20f, null));   // an older run
            Assert.Equal(0f, Hit().At(10f).View);
            r.Add(21f, new ScreenFxState { View = float.NaN });
            Assert.Equal(95f, r.At(21f).View, 1);
        }

        [Fact]
        public void ANormalViewAlone()
        {
            ScreenFxTrack t = new ScreenFxTrack();
            for (int i = 0; i < 90; i++) t.Add(i / 30f, new ScreenFxState { View = 80f });
            Assert.Single(t.Keys);
            Assert.Equal(80f, t.NormalView(3f, null));
        }

        [Fact]
        public void TheBookIsNotTheNormalViewHoweverLong()
        {
            MenuTrack m = new MenuTrack();
            m.Set(5f, MenuTrack.View, "Book");
            m.Set(9f, MenuTrack.View, "");
            Assert.Equal(4f, m.TimeIn("Book", 0f, 20f), 2);
            Assert.Equal(1f, m.TimeIn("Book", 8f, 20f), 2);
            Assert.Equal(0f, m.TimeIn("Book", 10f, 20f), 2);
            ScreenFxTrack t = new ScreenFxTrack();   // 1 s of walking, 4 s of the book, 1 s of walking
            for (int i = 0; i <= 60; i++) t.Add(4f + i / 10f, new ScreenFxState { View = i >= 10 && i < 50 ? 70f : 95f });
            Assert.Equal(70f, t.NormalView(10f, null), 1);
            Assert.Equal(95f, t.NormalView(10f, m), 1);
            ScreenFxTrack all = new ScreenFxTrack();
            MenuTrack open = new MenuTrack();
            open.Set(0f, MenuTrack.View, "Book");
            all.Add(0f, new ScreenFxState { View = 70f });
            Assert.Equal(70f, all.NormalView(5f, open));
        }

        /// The view a watcher with `own` gets over the book of Zoom().
        private static List<float> OverTheBook(ScreenFxTrack t, MenuTrack m, float own, float from, float to)
        {
            List<float> views = new List<float>();
            float normal = t.NormalView(20f, m);
            for (float at = from; at <= to; at += 0.02f) views.Add(ScreenFxTrack.ViewFor(own, normal, t.At(at).View, t.AboutBook(at, normal, m), 0f));
            return views;
        }

        [Theory]
        [InlineData(75f)]
        [InlineData(95f)]
        [InlineData(62f)]
        public void TheWayToTheBookAndBackNeverTurnsRound(float own)
        {
            MenuTrack m = new MenuTrack();
            m.Set(4.7f, MenuTrack.View, "Book");
            m.Set(8.9f, MenuTrack.View, "");
            ScreenFxTrack t = Zoom();
            List<float> there = OverTheBook(t, m, own, 4.5f, 6f), back = OverTheBook(t, m, own, 8.5f, 10f);
            float way = own > 70f ? -1f : 1f;
            for (int i = 1; i < there.Count; i++) Assert.True((there[i] - there[i - 1]) * way > -0.01f, "opening at " + i);
            for (int i = 1; i < back.Count; i++) Assert.True((back[i] - back[i - 1]) * -way > -0.01f, "closing at " + i);
            Assert.Equal(own, there[0], 1);
            Assert.Equal(70f, there[there.Count - 1], 1);
            Assert.Equal(70f, back[0], 1);
            Assert.Equal(own, back[back.Count - 1], 1);
            if (own == 95f) for (int i = 0; i < there.Count; i++) Assert.Equal(t.At(4.5f + i * 0.02f).View, there[i], 0.3f);
        }

        [Fact]
        public void TheBookIsOverOnceTheViewIsBack()
        {
            MenuTrack m = new MenuTrack();
            m.Set(4.7f, MenuTrack.View, "Book");
            m.Set(8.9f, MenuTrack.View, "Inventory");   // the bag out of the book
            m.Set(9.1f, MenuTrack.View, "");
            ScreenFxTrack t = Zoom();
            Assert.False(t.AboutBook(4.6f, 95f, m));
            Assert.True(t.AboutBook(4.8f, 95f, m));
            Assert.True(t.AboutBook(9.15f, 95f, m));
            Assert.False(t.AboutBook(9.5f, 95f, m));
            Assert.False(t.AboutBook(15f, 95f, m));
            Assert.False(t.AboutBook(5f, 95f, null));
        }

        [Fact]
        public void TheWatchersOwnFieldOfViewStays()
        {
            Assert.Equal(80f, ScreenFxTrack.ViewFor(80f, 95f, 95f, false, 0f));       // the runner's normal one
            Assert.Equal(70f, ScreenFxTrack.ViewFor(95f, 95f, 70f, false, 0f), 2);    // the same setting: as it was
            Assert.InRange(ScreenFxTrack.ViewFor(80f, 95f, 70f, false, 0f), 56f, 58f);   // the same zoom
            Assert.Equal(70f, ScreenFxTrack.ViewFor(80f, 95f, 70f, true, 1f), 2);    // the book at the game's own
            Assert.Equal(70f, ScreenFxTrack.ViewFor(95f, 70f, 70f, false, 1f), 2);
            Assert.Equal(0f, ScreenFxTrack.ViewFor(80f, 0f, 0f, false, 1f));
            Assert.Equal(0f, ScreenFxTrack.ViewFor(0f, 95f, 70f, false, 0f));
        }

        [Fact]
        public void BrokenNumbersKeepTheLast()
        {
            ScreenFxTrack t = new ScreenFxTrack();
            t.Add(0f, Blood(0.5f));
            ScreenFxState s = Blood(float.NaN);
            s.Shake = new Vector3(float.NaN, 0f, 0f);
            Assert.False(t.Add(1f, s));
            Assert.Equal(0.5f, t.At(2f).Blood);
        }

        [Fact]
        public void TheFileHoldsIt()
        {
            Attempt a = new Attempt();
            a.Samples.Add(new RunSample());
            a.Samples.Add(new RunSample { T = 20f });
            a.Screen = Hit();
            string text = AttemptFormat.Write(a);
            Attempt back = AttemptFormat.Parse(text.Split('\n'));
            Assert.Equal(a.Screen.Keys.Count, back.Screen.Keys.Count);
            foreach (float at in new[] { 0f, 9.9f, 10f, 10.15f, 11.3f, 15f })
            {
                ScreenFxState x = a.Screen.At(at), y = back.Screen.At(at);
                Assert.Equal(x.Blood, y.Blood, 2);
                Assert.Equal(x.Roll, y.Roll, 1);
                Assert.Equal(x.Shake.x, y.Shake.x, 2);
            }
            Assert.Equal(text, AttemptFormat.Write(back));
        }

        [Fact]
        public void BrokenLinesAreLeftOut()
        {
            ScreenFxTrack t = new ScreenFxTrack();
            t.Read("sx|1|0|0.5".Split('|'));
            t.Read("sx|0.5|0|0.9".Split('|'));     // out of order
            t.Read("sx|2|0|NaN".Split('|'));
            t.Read("sx|3|x|0.1".Split('|'));
            t.Read("sx|4".Split('|'));
            t.Read("sx|5|2|7|0|41".Split('|'));     // more blood than there is
            Assert.Equal(2, t.Keys.Count);
            Assert.Equal(1f, t.At(6f).Blood);
            Assert.True(t.At(6f).InWater);
            StringBuilder sb = new StringBuilder();
            sb.Append(EveryKind.LinesOf(new Attempt { Screen = t }));
            Assert.Equal("sx|1.000|0|0.500\nsx|5.000|2|1.000|0.000|41.000\n", sb.ToString());
        }

        [Fact]
        public void TheLampAndTheFieldOfViewHavePlacesOfTheirOwn()
        {
            ScreenFxState s = Read("sx|1|0|0|0|0|0|0|0|0|0.5|70").At(1f);
            Assert.Equal(0.5f, s.Lamp);
            Assert.Equal(70f, s.View);
            s = Read("sx|1|0|0|0|0|0|0|0|0|0|95").At(1f);
            Assert.Equal(0f, s.Lamp);
            Assert.Equal(95f, s.View);
        }

        [Fact]
        public void TheDiveLampGoesOnAndFades()
        {
            ScreenFxTrack t = new ScreenFxTrack();
            for (int i = 0; i <= 300; i++)
            {
                float at = i / 30f;
                ScreenFxState s = default(ScreenFxState);
                s.Lamp = at < 1f ? 0f : at < 4f ? 1f : Mathf.Max(0f, 1f - (at - 4f) / 5f);
                t.Add(at, s);
            }
            string lines = EveryKind.LinesOf(new Attempt { Screen = t });
            Assert.Contains("sx|1.000|0|0.000|0.000|0.000|0.000|0.000|0.000|0.000|1.000\n", lines);
            ScreenFxTrack back = new ScreenFxTrack();
            foreach (string line in lines.Split('\n')) if (line.Length > 0) back.Read(line.Split('|'));
            foreach (ScreenFxTrack x in new[] { t, back })
            {
                Assert.Equal(0f, x.At(0.9f).Lamp);
                Assert.Equal(1f, x.At(3f).Lamp, 2);
                Assert.InRange(x.At(6.5f).Lamp, 0.46f, 0.54f);
                Assert.Equal(0f, x.At(9.5f).Lamp);
            }
            Assert.Equal(1f, Read("sx|1|0|0|0|0|0|0|0|0|9").At(1f).Lamp);
            // both of the line's last values, one run without the other's
            ScreenFxState both = Read("sx|1|0|0|0|0|0|0|0|0|0.5|80").At(1f);
            Assert.Equal(0.5f, both.Lamp);
            Assert.Equal(80f, both.View);
            ScreenFxTrack dry = new ScreenFxTrack();
            dry.Add(1f, new ScreenFxState { View = 80f });
            ScreenFxState again = Read(EveryKind.LinesOf(new Attempt { Screen = dry }).Trim()).At(1f);
            Assert.Equal(0f, again.Lamp);
            Assert.Equal(80f, again.View);
            ScreenFxTrack worn = new ScreenFxTrack();
            worn.Add(1f, new ScreenFxState { Mouthpiece = true, View = 80f });
            again = Read(EveryKind.LinesOf(new Attempt { Screen = worn }).Trim()).At(1f);
            Assert.True(again.Mouthpiece);
            Assert.False(again.Grey || again.InWater);
            Assert.Equal(80f, again.View);
        }

        [Fact]
        public void TheMouthpieceIsThereBeforeAndAfterTheLamp()
        {
            ScreenFxTrack t = new ScreenFxTrack();
            for (int i = 0; i <= 90; i++)
            {
                ScreenFxState s = default(ScreenFxState);
                s.Mouthpiece = i >= 30 && i < 60;
                s.InWater = i >= 40;
                t.Add(i / 30f, s);
            }
            string lines = EveryKind.LinesOf(new Attempt { Screen = t });
            Assert.Contains("sx|1.000|4\n", lines);
            ScreenFxTrack back = new ScreenFxTrack();
            foreach (string line in lines.Split('\n')) if (line.Length > 0) back.Read(line.Split('|'));
            Assert.False(back.At(0.9f).Mouthpiece);
            Assert.True(back.At(1.2f).Mouthpiece);
            Assert.False(back.At(1.2f).InWater);
            Assert.True(back.At(1.5f).Mouthpiece && back.At(1.5f).InWater);
            Assert.False(back.At(2.5f).Mouthpiece);
        }

        private static ScreenFxTrack Read(string line)
        {
            ScreenFxTrack t = new ScreenFxTrack();
            t.Read(line.Split('|'));
            return t;
        }

        // I-1196: written where the game's effect would come to, or a paused replay kept the red of the moment before
        [Fact]
        public void TheBloodIsDrawnWhereTheGamesOwnValueComesTo()
        {
            Assert.Equal(0f, ScreenFxTrack.BloodDrawn(0f, 0f, 0f, 1f));
            Assert.Equal(0.254f, ScreenFxTrack.BloodDrawn(0.254f, 0f, 0f, 1f), 5);
            Assert.Equal(1f, ScreenFxTrack.BloodDrawn(1.6f, 0f, 0f, 1f));       // two hits: no redder than full
            Assert.Equal(0.6f, ScreenFxTrack.BloodDrawn(0.5f, 0.2f, 0f, 1f), 5);
            Assert.Equal(0.5f, ScreenFxTrack.BloodDrawn(0.5f, 0f, 0.2f, 0.8f), 5);
        }
    }
}
