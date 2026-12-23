using System;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    /// Data/SignTrack: the game's icons over buildings, for a replay (T-1551).
    public class SignTrackTests
    {
        private static SignPiece[] House(uint door)
        {
            return new[]
            {
                new SignPiece { Texture = "Home_Outer", X = -29f / 1080f, Y = -29f / 1080f, W = 58f / 1080f, H = 58f / 1080f, Color = 0xffffff32u },
                new SignPiece { Texture = "Home_Inner", X = -29f / 1080f, Y = -29f / 1080f, W = 58f / 1080f, H = 58f / 1080f, Color = door },
            };
        }

        private static SignSet Back(SignSet set, out string file)
        {
            Attempt a = new Attempt { AnchorLabel = "x", Signs = set };
            a.Samples.Add(new RunSample());
            file = AttemptFormat.Write(a);
            return AttemptFormat.Parse(file.Split('\n')).Signs;
        }

        [Fact]
        public void AHouseIsTheSameFromTheFile()
        {
            SignSet set = new SignSet();
            int yellow = set.Look(House(0xffd02a66u)), red = set.Look(House(0xff000066u));
            Assert.Equal(yellow, set.Look(House(0xffd02a66u)));
            Assert.Equal(1, red);
            SignTrack one = set.Add(1f, yellow, new Vector3(10.004f, 20f, -30f));
            set.Move(one, 1.5f, new Vector3(10.01f, 20f, -30f), 9f);     // no step
            set.Move(one, 3f, new Vector3(10f, 25f, -30f), 9f);
            set.Gone(one, 4f);
            SignTrack two = set.Add(4f, red, new Vector3(1f, 2f, 3f));

            string file;
            SignSet r = Back(set, out file);
            Assert.Equal(2, r.Signs.Count);
            Assert.Equal(2, r.Looks.Count);
            Assert.Equal("Home_Inner", r.Looks[0][1].Texture);
            Assert.Equal(0xffd02a66u, r.Looks[0][1].Color);
            Assert.Equal(58f / 1080f, r.Looks[0][0].W, 4);
            int[] on = new int[8];
            Assert.Equal(0, r.ShownAt(0.9f, on));
            Assert.Equal(1, r.ShownAt(2f, on));
            Assert.Equal(0, on[0]);
            Assert.Equal(20f, r.Signs[0].At(1.5f).y, 3);      // it stood until the last look before the step
            Assert.Equal(22.5f, r.Signs[0].At(2.25f).y, 3);
            Assert.Equal(25f, r.Signs[0].At(3.9f).y, 3);
            Assert.Equal(1, r.ShownAt(4f, on));                // the one that came as the other went
            Assert.Equal(1, on[0]);
            Assert.True(r.Signs[1].ShownAt(99999f));
            Assert.Equal(file, AttemptFormat.Write(AttemptFormat.Parse(file.Split('\n'))));
            Assert.Equal(float.MaxValue, two.Until);
        }

        [Fact]
        public void ARunThatSawNoneSaysSo()
        {
            string file;
            SignSet r = Back(new SignSet(), out file);
            Assert.NotNull(r);                                  // its replay shows none, not the watcher's own
            Assert.Empty(r.Signs);
            Attempt before = new Attempt { AnchorLabel = "x" };
            before.Samples.Add(new RunSample());
            Assert.Null(AttemptFormat.Parse(AttemptFormat.Write(before).Split('\n')).Signs);
            Assert.Equal(AttemptFormat.Write(before), ActorSet.StripActors(file));
        }

        [Theory]
        [InlineData(0.5f, 0.5f, 40f)]
        [InlineData(0.1f, 0.93f, 9f)]
        [InlineData(1.8f, -0.4f, 400f)]
        public void APlaceOnTheScreenIsTakenBackIntoTheWorld(float x, float y, float z)
        {
            float m11 = 1f / (float)Math.Tan(75f * 0.5f * Math.PI / 180f), m00 = m11 / (16f / 9f);
            Vector3 p = SignSet.Before(new Vector3(x, y, z), m00, 0.01f, m11, -0.02f);
            // Unity's projection: x' = (m00 x + m02 zv) / z with zv = -z, then 0 to 1.
            Assert.Equal(x, ((m00 * p.x - 0.01f * p.z) / p.z + 1f) * 0.5f, 4);
            Assert.Equal(y, ((m11 * p.y + 0.02f * p.z) / p.z + 1f) * 0.5f, 4);
            Assert.Equal(z, p.z);
        }

        [Fact]
        public void AStepNoPixelShowsIsNotKept()
        {
            SignSet set = new SignSet();
            SignTrack s = set.Add(0f, set.Look(House(1u)), Vector3.zero);
            set.Move(s, 1f, new Vector3(0.5f, 0f, 0f), 400f);
            Assert.Equal(0, set.WayCount);
            set.Move(s, 2f, new Vector3(0.5f, 0f, 0f), 20f);
            Assert.Equal(2, set.WayCount);
        }

        [Fact]
        public void BrokenLinesAreSkipped()
        {
            SignSet s = new SignSet();
            foreach (string l in new[]
            {
                "mk|0|1|0|1|2|3", "ml|1|a,0,0,1,1,ffffffff", "ml|0|a,0,0,1,1", "ml|0|a,0,0,1,1,ffffffff", "ml|0|b,0,0,1,1,ffffffff",
                "mk|0|x|0|1|2|3", "mk|0|1|1|1|2|3", "mk|0|1|0|1|2", "mk|0|5|0|1|2|3", "mk|1|4|0|1|2|3", "mp|0|4|1|2|3", "mp|1|6|1|2|3", "mp|0|6|NaN|2|3",
                "mp|0|7|1|2|4", "mp|0|6|1|2|5", "me|0|4", "me|3|9", "me|0|", "mv"
            }) s.Parse(l.Split('|'));
            Assert.Single(s.Looks);
            Assert.Single(s.Signs);
            Assert.Equal(1, s.WayCount);
            Assert.Equal(float.MaxValue, s.Signs[0].Until);
            Assert.Equal(4f, s.Signs[0].At(8f).z);
        }

        [Fact]
        public void ItsLinesAreNobodyElses()
        {
            foreach (string n in new[] { "mk", "mp", "me", "ml", "mv" })
            {
                Assert.True(SignSet.IsLine(n));
                Assert.False(ActorSet.IsLine(n) || PropSet.IsLine(n) || SoundSet.IsLine(n) || BodySet.IsLine(n) || PromptSet.IsLine(n) || MenuTrack.IsLine(n) || BagTrack.IsLine(n) ||
                             UiTrack.IsLine(n) || WorldSet.IsLine(n) || PartSet.IsLine(n) || SceneSet.IsLine(n));
            }
        }
    }
}
