using System;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Dead bodies in a run (Data/BodyTrack, T-1191).
    // ------------------------------------------------------------------
    public class BodyTrackTests
    {
        private static Turn Yaw(float degrees)
        {
            double h = degrees * Math.PI / 360.0;
            return new Turn(0f, (float)Math.Sin(h), 0f, (float)Math.Cos(h));
        }

        private static float YawOf(Turn r) { return (float)(2.0 * Math.Atan2(r.Y, r.W) * 180.0 / Math.PI); }

        private static readonly string[] Three = { "deer_RAGDOLL", "hips", "neck" };

        private static bool Read(BodySet set, BodyTrack b, float t, float x, float hips, float neck)
        {
            return set.Read(b, t, new[] { new Vector3(x, 0f, 0f), new Vector3(0f, 1f, 0f), new Vector3(0f, 0.5f, 0f) },
                            new[] { Turn.None, Yaw(hips), Yaw(neck) });
        }

        private static BodySet Fall()
        {
            BodySet set = new BodySet();
            BodyTrack b = set.Add(10f, "deer_RAGDOLL", Three);
            for (int i = 0; i <= 10; i++) Read(set, b, 10f + i * 0.1f, 5f, i * 6f, 0f);   // the hips turn for a second
            for (int i = 1; i <= 20; i++) Assert.False(Read(set, b, 11f + i * 0.5f, 5f, 60f, 0f));   // it lies for ten
            Read(set, b, 21.5f, 5f, 60f, 40f);   // and is kicked: the neck
            set.Look(b, 10f, "2;1.00;Deer=DeerMat;");
            set.Look(b, 11f, "2;1.00;Deer=DeerMat;");
            set.Look(b, 15.2f, "2;1.00;Deer=DeerSkinned;");
            set.Blood(b, 10f, new Turn(0f, 0f, 0f, 0f));
            set.Blood(b, 12f, new Turn(1f, 0.5f, 0f, 0.251f));
            // It died burning: two of the game's flames came over with it, one burnt out, one was still on when it went.
            Assert.Equal(0, set.Fire(b, 10f, 1, "EnemyFireBody", new Vector3(0f, 0.25f, 0f), Yaw(90f)));
            Assert.Equal(1, set.Fire(b, 10.1f, 2, "EnemyFireBody", Vector3.zero, Turn.None));
            Assert.Equal(-1, set.Fire(b, 10.1f, 9, "EnemyFireBody", Vector3.zero, Turn.None));   // no such bone
            set.FireOut(b, 17.5f, 0);
            set.FireOut(b, 18f, 0);   // once
            set.Gone(b, 60f);
            return set;
        }

        private static void Same(BodyTrack b)
        {
            Vector3 p; Turn r;
            Assert.True(b.BoneAt(1, 10.55f, out p, out r));
            Assert.Equal(33f, YawOf(r), 0);
            Assert.True(b.BoneAt(1, 18f, out p, out r));
            Assert.Equal(60f, YawOf(r), 0);
            // Kicked at the last reading before it moved, not slowly over the ten seconds.
            Assert.True(b.BoneAt(2, 20.9f, out p, out r));
            Assert.Equal(0f, YawOf(r), 0);
            Assert.True(b.BoneAt(2, 21.25f, out p, out r));
            Assert.InRange(YawOf(r), 18f, 22f);
            Assert.Equal(0.5f, p.y);
            Assert.Equal("2;1.00;Deer=DeerMat;", b.LookAt(15f));
            Assert.Equal("2;1.00;Deer=DeerSkinned;", b.LookAt(15.2f));
            Assert.Equal(0f, b.BloodAt(11f).X);
            Assert.Equal(0.25f, b.BloodAt(12f).W, 3);
            Assert.Equal(2, b.Fires.Count);
            Assert.Equal(3, b.FireMarks.Count);
            Assert.Equal(1, b.Fires[0].Bone);
            Assert.Equal("EnemyFireBody", b.Fires[0].Prefab);
            Assert.Equal(0.25f, b.Fires[0].P.y, 3);
            Assert.Equal(90f, YawOf(b.Fires[0].R), 0);
            Assert.False(b.FireAt(0, 9.9f));
            Assert.True(b.FireAt(0, 10f));
            Assert.True(b.FireAt(0, 17.4f));
            Assert.False(b.FireAt(0, 17.5f));
            Assert.False(b.FireAt(1, 10f));
            Assert.True(b.FireAt(1, 59f));
            Assert.False(b.FireAt(1, 60f));   // the body went
            Assert.False(b.FireAt(2, 12f));
            Assert.True(b.ShownAt(10f));
            Assert.False(b.ShownAt(9.9f));
            Assert.False(b.ShownAt(60f));
        }

        [Fact]
        public void ABodyFallsLiesAndIsMoved()
        {
            BodySet set = Fall();
            Same(set.Bodies[0]);
            Assert.Equal(2, set.Bodies[0].Looks.Count);
            Assert.InRange(set.Keys, 12, 16);
        }

        [Fact]
        public void TheLinesComeBackAndOlderReadersLoseNothing()
        {
            Attempt a = new Attempt();
            a.AnchorLabel = "x";
            a.Duration = 70f;
            RunSample s;
            s.T = 0f; s.P = Vector3.zero; s.Speed = 0f;
            a.Samples.Add(s);
            string plain = AttemptFormat.Write(a);
            a.Bodies = Fall();
            string text = AttemptFormat.Write(a);
            Attempt b = AttemptFormat.Parse(text.Split('\n'));
            Assert.Equal(text, AttemptFormat.Write(b));
            Same(b.Bodies.Bodies[0]);
            System.Text.StringBuilder old = new System.Text.StringBuilder();
            foreach (string line in text.Split('\n')) if (line.Length > 0 && !BodySet.IsLine(line.Split('|')[0])) old.Append(line).Append('\n');
            Assert.Equal(plain, old.ToString());
        }

        [Fact]
        public void AFlameBesideTheBodyKeepsItsPlaceInTheWorld()
        {
            Attempt a = new Attempt();
            a.AnchorLabel = "x";
            a.Duration = 70f;
            RunSample s;
            s.T = 0f; s.P = Vector3.zero; s.Speed = 0f;
            a.Samples.Add(s);
            a.Bodies = Fall();
            BodyTrack was = a.Bodies.Bodies[0];
            Assert.Equal(2, a.Bodies.Fire(was, 10.2f, 0, BodyTrack.World + "EnemyCreepyFireBody", new Vector3(645.5f, 96.25f, -697.5f), Turn.None));
            string text = AttemptFormat.Write(a);
            Assert.Contains("|0|@EnemyCreepyFireBody|645.500|96.250|-697.500|", text);
            BodyTrack b = AttemptFormat.Parse(text.Split('\n')).Bodies.Bodies[0];
            Assert.True(b.Fires[2].InWorld);
            Assert.Equal("EnemyCreepyFireBody", b.Fires[2].Prefab);
            Assert.Equal(96.25f, b.Fires[2].P.y, 2);
            Assert.False(b.Fires[0].InWorld);
        }

        [Fact]
        public void BrokenLinesAreSkipped()
        {
            BodySet set = new BodySet();
            foreach (string line in new[] { "c|0|1|deer", "cb|0|1|0=0:0:0:1", "cn|0|a,b", "cb|0|2|7=0:0:0:1|x=1|1=0:0:0:1:1:2:3", "cb|0|1|0=0:0:0:1", "cl|0", "cd|0|3|1", "ce|5|2", "c|7|1|x", "cb|0|3|0=NaN:0:0:1",
                "cf|0|1", "cf|0|1|0", "cf|0|1|3|0|Flame|0|0|0|0|0|0|1", "cf|0|1|0|9|Flame|0|0|0|0|0|0|1", "cf|0|1|0|0|Flame|x|0|0|0|0|0|1" })
                set.Parse(line.Split('|'));
            Assert.Single(set.Bodies);
            Assert.Empty(set.Bodies[0].Fires);
            Vector3 p; Turn r;
            Assert.True(set.Bodies[0].BoneAt(1, 2f, out p, out r));
            Assert.Equal(3f, p.z);
            Assert.False(set.Bodies[0].BoneAt(0, 2f, out p, out r));
        }

        [Fact]
        public void HowManyLieThereAtOnce()
        {
            BodySet set = new BodySet();
            BodyTrack one = set.Add(1f, "k", Three);
            set.Add(2f, "k", Three);
            set.Gone(one, 3f);
            set.Add(3f, "k", Three);
            set.Add(3f, "other", Three);
            Assert.Equal(2, set.Most("k"));
        }
    }
}
