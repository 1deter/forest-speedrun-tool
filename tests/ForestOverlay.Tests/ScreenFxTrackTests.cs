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
    }
}
