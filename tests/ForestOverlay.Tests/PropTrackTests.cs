using System;
using System.Text;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Thrown things and explosions in a run (Data/PropTrack, T-1190).
    // ------------------------------------------------------------------
    public class PropTrackTests
    {
        private const float G = 16f;   // the game's gravity (docs/game-notes.md)

        private static Turn Spin(float degrees)
        {
            double h = degrees * Math.PI / 360.0;
            return new Turn(0f, (float)Math.Sin(h), 0f, (float)Math.Cos(h));
        }

        /// Thrown at 12 m/s forward and 6 up from 1.5 m, bouncing at half its speed, 3 s.
        private static Vector3 Throw(float t)
        {
            float y = 1.5f, v = 6f, left = t;
            while (true)
            {
                float hit = (v + (float)Math.Sqrt(v * v + 2f * G * y)) / G;
                if (left < hit || hit < 0.02f) return new Vector3(12f * t, Math.Max(0f, y + v * left - 0.5f * G * left * left), 0f);
                left -= hit;
                v = (G * hit - v) * 0.5f;
                y = 0f;
            }
        }

        private static Attempt Run()
        {
            Attempt a = new Attempt();
            a.AnchorLabel = "x";
            a.Duration = 9f;
            RunSample s;
            s.T = 0f; s.P = Vector3.zero; s.Speed = 0f;
            a.Samples.Add(s);
            return a;
        }

        [Fact]
        public void APieceIsToldByTheThingAndItsWayDown()
        {
            string way;
            string kind = PropSet.PieceKind("Molotov", "SmirBroken/cell_015");
            Assert.Equal("Molotov", PropSet.WholeKind(kind, out way));
            Assert.Equal("SmirBroken/cell_015", way);
            Assert.Equal("Molotov", PropSet.WholeKind("Molotov", out way));
            Assert.Equal("", way);
            Assert.Equal("", PropSet.PieceKind("Molotov", "Added(Clone)/cell"));   // not in the prefab
            Assert.Equal("", PropSet.PieceKind("Molotov", "a|b"));                 // could not be written as it is

            PropSet run = new PropSet();
            run.Read(1f, 7, kind, new Vector3(1f, 2f, 3f), Turn.None);
            run.Leave(2f, 7, PropTrack.Gone);
            PropSet back = new PropSet();
            back.Parse(new[] { "o", "0", "1", run.Props[0].Kind });
            Assert.Equal(kind, back.Props[0].Kind);
        }

        [Fact]
        public void TheSeenPartsAreKeptOnChangeAndComeBack()
        {
            Attempt a = Run();
            PropSet set = a.Props = new PropSet();
            set.State(1f, 5, 3, 1);   // not followed: nothing
            for (int i = 0; i < 40; i++)
            {
                float t = 1f + i * 0.1f;
                Assert.True(set.Read(t, 5, "Molotov", new Vector3(i, 0f, 0f), Turn.None));
                set.State(t, 5, 64, t < 3f ? 0x8000000000000001UL : 6UL);
            }
            set.State(4.95f, 5, 3, 7);   // another count of parts is another thing
            set.Leave(5f, 5, PropTrack.Gone);
            Assert.Equal(2, set.Props[0].States.Count);

            string text = AttemptFormat.Write(a);
            Attempt b = AttemptFormat.Parse(text.Split('\n'));
            PropTrack o = b.Props.Props[0];
            ulong seen;
            Assert.Equal(64, o.Parts);
            Assert.True(o.SeenAt(0f, out seen));
            Assert.Equal(0x8000000000000001UL, seen);
            Assert.True(o.SeenAt(2.9f, out seen));
            Assert.Equal(0x8000000000000001UL, seen);
            Assert.True(o.SeenAt(4.9f, out seen));
            Assert.Equal(6UL, seen);
            Assert.Equal(text, AttemptFormat.Write(b));
            Assert.DoesNotContain("\nos|", ActorSet.StripActors(text));
        }

        [Fact]
        public void APartsAgeCountsFromWhenItCameOn()
        {
            PropSet set = new PropSet();
            set.Read(1f, 5, "Molotov", Vector3.zero, Turn.None);
            set.State(1f, 5, 2, 1);
            set.State(2.6f, 5, 2, 2);
            set.State(4f, 5, 2, 3);
            PropTrack o = set.Props[0];
            Assert.Equal(1f, o.SeenSince(2f, 0));
            Assert.Equal(2.6f, o.SeenSince(2.7f, 1), 3);
            Assert.Equal(2.6f, o.SeenSince(5f, 1), 3);
            Assert.Equal(4f, o.SeenSince(5f, 0));
        }

        [Fact]
        public void TheStatesStopAtTheirCapAndTheKeysAreCounted()
        {
            PropSet set = new PropSet();
            set.Read(0f, 5, "Flare", Vector3.zero, Turn.None);
            for (int i = 0; i < PropSet.MaxStates + 10; i++) set.State(i, 5, 1, (ulong)(i & 1));
            Assert.Equal(PropSet.MaxStates, set.Props[0].States.Count);
            for (int i = 1; i < 60; i++) set.Read(i / 10f, 6, "Arrow", new Vector3(i, (i % 7) * 0.5f, 0f), Turn.None);
            set.LeaveAll(6f);
            Assert.Equal(6f, set.Props[1].Until);
            Assert.Equal(set.Props[0].Path.Keys.Count + set.Props[1].Path.Keys.Count, set.Keys);
        }

        [Fact]
        public void ABrokenStateLineIsSkippedAndARunWithoutStatesSaysSo()
        {
            PropSet set = new PropSet();
            set.Parse("o|0|1.000|Arrow".Split('|'));
            foreach (string l in new[] { "os|0|1|0|1", "os|0|1|65|1", "os|0|1|2|zz", "os|0|x|2|1", "os|0|1|2", "os|7|1|2|1" }) set.Parse(l.Split('|'));
            ulong seen;
            Assert.False(set.Props[0].SeenAt(2f, out seen));
            set.Parse("os|0|2|2|3".Split('|'));
            set.Parse("os|0|1|2|1".Split('|'));   // back in time
            set.Parse("os|0|3|4|1".Split('|'));   // other parts
            Assert.Single(set.Props[0].States);
        }

        [Fact]
        public void AThrowIsKeptWithinTheToleranceInFewKeys()
        {
            PropSet set = new PropSet();
            for (int i = 0; i < 90; i++) Assert.True(set.Read(1f + i / 30f, 5, "Bomb_Timed", Throw(i / 30f), Spin(i * 8f)));
            Assert.True(set.Blast(4f, "Bomb_Timed", Throw(3f), 5));

            PropTrack o = set.Props[0];
            Assert.InRange(o.Path.Keys.Count, 5, 45);
            for (int i = 0; i < 90; i++)
            {
                Vector3 p; Turn r;
                Assert.True(o.Path.At(1f + i / 30f, out p, out r));
                Assert.True((p - Throw(i / 30f)).magnitude < MovePath.PosTol + 0.005f, "at reading " + i + ": " + (p - Throw(i / 30f)).magnitude);
                Assert.True(Math.Abs(Turn.Dot(r, Spin(i * 8f))) > MovePath.TurnTolDot - 0.0005f);
            }
            Assert.False(o.ShownAt(0.99f));
            Assert.True(o.ShownAt(1f));
            Assert.True(o.ShownAt(3.99f));
            Assert.False(o.ShownAt(4f));
            Assert.Equal(PropTrack.Blew, o.How);
            Assert.Equal(0, set.Blasts[0].By);
        }

        [Fact]
        public void OfTwoWaysOfOneThingTheLastKeyTellsWhichMovedItLast()
        {
            // A gate's log: used at 1 s, hit at 5 s, used again at 9 s.
            MovePath used = new MovePath(), hit = new MovePath();
            Assert.Equal(float.MinValue, used.LastKey(1f));
            foreach (float t in new[] { 1f, 2f, 9f, 10f }) used.Keys.Add(new PathKey { T = t, R = Turn.None });
            foreach (float t in new[] { 5f, 5.5f }) hit.Keys.Add(new PathKey { T = t, R = Turn.None });
            Assert.Equal(float.MinValue, used.LastKey(0.99f));
            Assert.True(used.LastKey(3f) > hit.LastKey(3f));
            Assert.True(hit.LastKey(7f) > used.LastKey(7f));
            Assert.True(used.LastKey(9f) > hit.LastKey(9f));
            Assert.Equal(10f, used.LastKey(100f));
        }

        [Fact]
        public void AThingAtRestTakesNoKeysAndStartsAgainWhereItLay()
        {
            PropSet set = new PropSet();
            Vector3 rest = new Vector3(3f, 0f, 0f);
            for (int i = 0; i < 600; i++) set.Read(i / 30f, 1, "k", rest, Turn.None);
            Assert.Single(set.Props[0].Path.Keys);
            for (int i = 600; i <= 630; i++) set.Read(i / 30f, 1, "k", rest + new Vector3((i - 600) * 0.2f, 0f, 0f), Turn.None);
            set.End();
            Vector3 p; Turn r;
            set.Props[0].Path.At(19f, out p, out r);
            Assert.True((p - rest).magnitude < 0.04f, "it left early: " + p.x);
            set.Props[0].Path.At(20.5f, out p, out r);
            Assert.Equal(6f, p.x, 1);
            Assert.True(set.Props[0].ShownAt(9999f));   // there at the end: it stays
        }

        [Fact]
        public void AFullListTakesNoMoreKeysAndTheBlastStillEndsTheProp()
        {
            PropSet set = new PropSet();
            for (int i = 0; i < PropSet.MaxProps; i++) Assert.True(set.Read(1f, i + 1, "k", Vector3.zero, Turn.None));
            Assert.False(set.Read(1f, 99999, "k", Vector3.zero, Turn.None));
            Assert.Equal(PropSet.MaxProps, set.Props.Count);

            set = new PropSet();
            int n = 0;
            for (; n < PropSet.MaxKeys * 3; n++)
                if (!set.Read(n / 30f, 1, "k", new Vector3(n % 2, 0f, 0f), Turn.None)) break;
            Assert.InRange(set.Props[0].Path.Keys.Count, PropSet.MaxKeys, PropSet.MaxKeys + 1);
            set.Blast(n / 30f, "k", Vector3.zero, 1);
            Assert.True(set.Props[0].Until < float.MaxValue);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(144)]
        [InlineData(300)]
        public void TheKeysDoNotGrowWithTheFrameRate(int fps)
        {
            PropSet set = new PropSet();
            for (int i = 0; i < 3 * fps; i++) set.Read(1f + i / (float)fps, 5, "k", Throw(i / (float)fps), Turn.None);
            for (int i = 3 * fps; i < 60 * fps; i++) set.Read(1f + i / (float)fps, 5, "k", Throw(3f), Turn.None);
            set.End();
            Assert.InRange(set.Props[0].Path.Keys.Count, 5, 45);
        }

        [Fact]
        public void TheLinesComeBackAndAnOlderReaderLosesNothing()
        {
            Attempt plain = Run();
            string old = AttemptFormat.Write(plain);

            Attempt a = Run();
            a.Props = new PropSet();
            for (int i = 0; i < 90; i++) a.Props.Read(1f + i / 30f, 5, "Bomb|Timed", Throw(i / 30f), Spin(i * 8f));
            a.Props.Blast(4f, "Bomb_Timed", new Vector3(1f, 2f, 3f), 5);
            a.Props.Read(5f, 6, "other", Vector3.zero, Turn.None);
            a.Props.Leave(6f, 6, PropTrack.Gone);
            a.Props.Blast(7f, "trap", new Vector3(4f, 5f, 6f), 0);
            string text = AttemptFormat.Write(a);

            Attempt b = AttemptFormat.Parse(text.Split('\n'));
            Assert.Equal(text, AttemptFormat.Write(b));
            Assert.Equal("Bomb Timed", b.Props.Props[0].Kind);
            Assert.Equal(PropTrack.Gone, b.Props.Props[1].How);
            Assert.Equal(-1, b.Props.Blasts[1].By);
            Assert.Equal(4f, b.Props.Blasts[1].P.x);

            StringBuilder kept = new StringBuilder();
            foreach (string line in text.Split('\n'))
                if (line.Length > 0 && !PropSet.IsLine(line.Split('|')[0])) kept.Append(line).Append('\n');
            Assert.Equal(old, kept.ToString());
            foreach (string n in new[] { "o", "op", "os", "oe", "ob" })
            {
                Assert.False(ActorSet.IsLine(n));
                Assert.False(PerfSummary.IsPerfLine(n + "|1|2"));
            }
        }

        [Fact]
        public void BrokenLinesAreSkipped()
        {
            string text = AttemptFormat.Write(Run()) +
                          "op|0|1.000|1|2|3|0|0|0|1\n" +       // no such prop
                          "o|3|1.000|k\n" +                    // ids count up from 0
                          "o|0|1.000|k\n" +
                          "op|0|1.000|1|2\n" +                 // too short
                          "op|0|1.000|1|x|3|0|0|0|1\n" +       // not a number
                          "op|0|1.000|1|2|3|0|0|0|0\n" +       // no turn: the identity
                          "op|0|0.500|9|9|9|0|0|0|1\n" +       // back in time
                          "oe|0\n" +
                          "ob|1.000|k|1|2\n" +
                          "ob|NaN|k|1|2|3|0\n";
            Attempt a = AttemptFormat.Parse(text.Split('\n'));
            Assert.Single(a.Props.Props);
            Assert.Single(a.Props.Props[0].Path.Keys);
            Assert.Empty(a.Props.Blasts);
            Vector3 p; Turn r;
            Assert.True(a.Props.Props[0].Path.At(5f, out p, out r));
            Assert.Equal(1f, r.W);
        }

        [Fact]
        public void TheRecorderAsksBesideTheActorsAndKeepsTheRunsProps()
        {
            RunRecorder rec = new RunRecorder();
            Assert.Null(rec.Props());
            int full = 0, asked = 0;
            rec.PropSource = delegate(RunRecorder run, float t, bool f)
            {
                asked++;
                if (!f) return;
                full++;
                run.Props().Read(t, 1, "k", new Vector3(t, 0f, 0f), Turn.None);
            };
            rec.ActorsAtFrameEnd = true;
            rec.Arm(Vector3.zero, "x");
            rec.ForceStart(Vector3.zero);
            for (int i = 0; i < 100; i++) { rec.Tick(Vector3.zero, 0f, 0.01f); rec.ActorsNow(); }
            Attempt done = rec.Finish();
            Assert.Equal(100, asked);
            Assert.InRange(full, 20, 40);
            Assert.Equal(2, done.Props.Props[0].Path.Keys.Count);   // a straight line: its two ends
        }
    }
}
