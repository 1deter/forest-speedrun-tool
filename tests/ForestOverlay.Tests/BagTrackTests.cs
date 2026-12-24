using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // What the inventory showed in a run (Data/BagTrack, T-1291).
    // ------------------------------------------------------------------
    public class BagTrackTests
    {
        private static readonly Vector3 One = new Vector3(1f, 1f, 1f);

        private static Attempt Run(BagTrack set)
        {
            Attempt a = new Attempt();
            a.AnchorLabel = "x";
            a.Duration = 60f;
            RunSample s;
            s.T = 0f; s.P = Vector3.zero; s.Speed = 0f;
            a.Samples.Add(s);
            a.Bag = set;
            return a;
        }

        [Fact]
        public void LooksAndPlacesComeBackAndOlderReadersLoseNothing()
        {
            BagTrack b = new BagTrack();
            int plain = b.Name("stick"), lit = b.Name("stick|selected");
            Assert.Equal(plain, b.Name("stick"));
            BagPart p = b.Add(BagTrack.PathHash("/Items#0/Stick#1"), "stick:120");
            BagPart made = b.Add(0u, "stick:120");
            b.Look(1f, p, plain.ToString());
            b.Look(1.1f, p, plain.ToString());   // no change
            b.Look(2f, p, lit + "," + plain);
            b.Look(3f, p, "");
            b.Look(2f, made, "0");
            b.Place(2f, 2f, made, new Vector3(1f, 2f, 3f), new Turn(0f, 1f, 0f, 1f), One);
            Assert.Equal(5, b.Count);

            string text = AttemptFormat.Write(Run(b));
            BagTrack c = AttemptFormat.Parse(text.Split('\n')).Bag;
            Assert.Equal(new[] { "stick", "stick selected" }, c.Names);
            Assert.Equal(p.Path, c.Parts[0].Path);
            Assert.Equal("stick:120", c.Parts[0].Mesh);
            Assert.Equal("", c.Parts[0].MatsAt(0.9f));
            Assert.Equal("0", c.Parts[0].MatsAt(1.9f));
            Assert.Equal("1,0", c.Parts[0].MatsAt(2.5f));
            Assert.Equal(new[] { 1, 0 }, BagTrack.Mats("1,0"));
            Assert.Equal("", c.Parts[0].MatsAt(3f));
            BagPart.Pose at;
            Assert.False(c.Parts[0].PoseAt(5f, out at));
            Assert.False(c.Parts[1].PoseAt(1.9f, out at));
            Assert.True(c.Parts[1].PoseAt(9f, out at));
            Assert.Equal(3f, at.P.z);
            Assert.Equal(0.707f, at.R.Y, 2);
            Assert.Equal(text, AttemptFormat.Write(AttemptFormat.Parse(text.Split('\n'))));
            Assert.Equal(AttemptFormat.Write(Run(null)), ActorSet.StripActors(text));
            foreach (string n in new[] { "g", "gn", "gm", "gp" })
            {
                Assert.True(BagTrack.IsLine(n));
                Assert.False(ActorSet.IsLine(n) || PropSet.IsLine(n) || SoundSet.IsLine(n) || BodySet.IsLine(n) || PromptSet.IsLine(n) || MenuTrack.IsLine(n));
            }
        }

        [Fact]
        public void AMoveGoesEvenlyAndARestIsKept()
        {
            BagTrack b = new BagTrack();
            BagPart p = b.Add(7u, "axe:9");
            b.Place(1f, 1f, p, Vector3.zero, Turn.None, One);
            // It lies there until 5 s, then moves for 0.2 s.
            b.Place(5.1f, 5f, p, new Vector3(1f, 0f, 0f), Turn.None, One);
            b.Place(5.2f, 5.1f, p, new Vector3(2f, 0f, 0f), Turn.None, One);
            b.Place(5.3f, 5.2f, p, new Vector3(2f, 0f, 0f), Turn.None, One);   // no change
            Assert.Equal(4, p.Poses.Count);
            BagPart.Pose at;
            p.PoseAt(4f, out at);
            Assert.Equal(0f, at.P.x);
            p.PoseAt(5.05f, out at);
            Assert.InRange(at.P.x, 0.48f, 0.52f);
            p.PoseAt(5.15f, out at);
            Assert.InRange(at.P.x, 1.48f, 1.52f);
            p.PoseAt(50f, out at);
            Assert.Equal(2f, at.P.x);
        }

        [Fact]
        public void BrokenLinesAreSkipped()
        {
            BagTrack b = new BagTrack();
            foreach (string l in new[]
            {
                "gm|1|late", "gm|0|a", "gn|1|ff|m", "gn|0|xyz|m", "gn|0|ff|m", "g|1|3|0", "g|x|0|0", "g|2|0|0", "g|1|0|", "g|3|0",
                "gp|1|0|1|2|3|0|0|0|1|1|1", "gp|1|0|1|2|q|0|0|0|1|1|1|1", "gp|2|0|1|2|3|0|0|0|1|1|1|1", "gp|1|0|9|9|9|0|0|0|1|1|1|1"
            }) b.Parse(l.Split('|'));
            Assert.Single(b.Names);
            Assert.Single(b.Parts);
            Assert.Single(b.Parts[0].Looks);
            Assert.Single(b.Parts[0].Poses);
            Assert.Equal(new[] { -1, 2 }, BagTrack.Mats("-1,2"));
        }

        [Fact]
        public void TheCapsHold()
        {
            BagTrack b = new BagTrack();
            BagPart p = b.Add(1u, "m");
            for (int i = 0; i < BagTrack.MaxChanges + 5; i++) b.Look(i, p, (i & 1) == 0 ? "0" : "1");
            Assert.Equal(BagTrack.MaxChanges, p.Looks.Count);
            for (int i = 1; i < BagTrack.MaxParts; i++) Assert.NotNull(b.Add(1u, "m"));
            Assert.Null(b.Add(1u, "m"));
            for (int i = 0; i < BagTrack.MaxNames; i++) b.Name("n" + i);
            Assert.Equal(-1, b.Name("one more"));
        }
    }
}
