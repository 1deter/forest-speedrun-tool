using System.Text;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // What the held things did in a run (Data/HeldFxTrack, T-1183): the
    // lighter's flame, the flashlight, fire in the hand - changes only,
    // the hp / hs lines, and the states at a time.
    // ------------------------------------------------------------------
    public class HeldFxTrackTests
    {
        private const string Flame = "-3/", Beam = "51/Head/Light";
        private const int On = HeldFxTrack.Active, Lit = HeldFxTrack.Lit;

        private static void Add(HeldFxTrack fx, float t, int flame, int strikes)
        {
            HeldFxSample s = new HeldFxSample();
            s.Add(Flame, flame, -1f);
            s.Add(HeldFxTrack.Strikes, strikes, -1f);
            fx.Add(t, s);
        }

        /// Two failed strikes, lit at 1.5 s, out at 12 s.
        private static HeldFxTrack Lighter()
        {
            HeldFxTrack fx = new HeldFxTrack();
            for (int i = 0; i <= 420; i++)
            {
                float t = i / 30f;
                Add(fx, t, t >= 1.5f && t < 12f ? On : 0, t < 0.5f ? 0 : t < 1f ? 1 : t < 1.5f ? 2 : 0);
            }
            return fx;
        }

        [Fact]
        public void AJumpingLightIsTheSameAtTheSameTime()
        {
            System.Collections.Generic.HashSet<float> seen = new System.Collections.Generic.HashSet<float>();
            for (int i = 0; i < 400; i++)
            {
                float t = i * 0.05f, v = HeldFxTrack.Jump(17.3f, t, 0.1f, 0f, 10f, true);
                Assert.Equal(v, HeldFxTrack.Jump(17.3f, t, 0.1f, 0f, 10f, true));
                Assert.InRange(v, 0f, 9f);
                Assert.Equal((float)System.Math.Floor(v), v);
                if (i % 2 == 0) Assert.Equal(v, HeldFxTrack.Jump(17.3f, t + 0.05f, 0.1f, 0f, 10f, true));   // holds for its step
                seen.Add(v);
            }
            Assert.Equal(10, seen.Count);
            Assert.Equal(HeldFxTrack.Seed("bomb/Point light"), HeldFxTrack.Seed("bomb/Point light"));
            Assert.NotEqual(HeldFxTrack.Seed("bomb/Point light"), HeldFxTrack.Seed("lighter/Point light"));
            Assert.InRange(HeldFxTrack.Seed(new string('z', 300)), 0.3f, 199.4f);
            Assert.InRange(HeldFxTrack.Jump(1f, 3f, 0f, 2f, 4f, false), 2f, 4f);
        }

        [Fact]
        public void OnlyChangesAreKept()
        {
            HeldFxTrack fx = Lighter();
            Assert.Equal(2, fx.Parts.Count);
            Assert.Equal(7, fx.Keys.Count);   // flame: off, on, off; strikes: 0, 1, 2, 0
        }

        [Fact]
        public void TheStatesAtATimeForwardAndBack()
        {
            HeldFxTrack fx = Lighter();
            HeldFxTrack.Cursor c = new HeldFxTrack.Cursor(fx);
            Assert.True(c.MoveTo(0f));
            Assert.Equal(0, c.State[0]);
            Assert.True(c.MoveTo(5f));
            Assert.Equal(On, c.State[0]);
            Assert.False(c.MoveTo(6f));
            Assert.True(c.MoveTo(13f));
            Assert.Equal(0, c.State[0]);
            Assert.True(c.MoveTo(1.2f));   // back on the bar
            Assert.Equal(0, c.State[0]);
            Assert.Equal(2, c.State[1]);
        }

        [Fact]
        public void APartNotReadYetIsUnknownAndOnePutAwayKeepsItsState()
        {
            HeldFxTrack fx = new HeldFxTrack();
            HeldFxSample s = new HeldFxSample();
            Add(fx, 0f, On, 0);
            s.Add(Beam, On | Lit, 0.45f);
            fx.Add(1f, s);
            Add(fx, 2f, On, 0);
            HeldFxTrack.Cursor c = new HeldFxTrack.Cursor(fx);
            c.MoveTo(0.5f);
            Assert.Equal(-1, c.State[2]);
            c.MoveTo(3f);
            Assert.Equal(On | Lit, c.State[2]);
            Assert.Equal(0.45f, c.Level[2], 3);
        }

        [Fact]
        public void ASmallChangeOfBrightnessIsLeftOutButGoingDarkIsNot()
        {
            HeldFxTrack fx = new HeldFxTrack();
            foreach (float level in new[] { 0.35f, 0.33f, 0.38f, 0.31f, 0.2f, 0.04f, 0f })
            {
                HeldFxSample s = new HeldFxSample();
                s.Add(Beam, On | Lit, level);
                fx.Add(fx.Keys.Count, s);
            }
            Assert.Equal(new[] { 0.35f, 0.2f, 0.04f, 0f }, fx.Keys.ConvertAll(k => k.Level).ToArray());
        }

        [Fact]
        public void TheLinesReadBackAsWritten()
        {
            HeldFxTrack fx = Lighter();
            HeldFxSample s = new HeldFxSample();
            s.Add(Beam, On | Lit, 0.45f);
            s.Add("80/Axe|1/Cloth", On | HeldFxTrack.Burning, -1f);
            fx.Add(13.5f, s);

            Attempt a = new Attempt();
            RunSample p; p.T = 0f; p.P = Vector3.zero; p.Speed = 0f;
            a.Samples.Add(p);
            a.Anim = new AnimTrack(1, new string[0]);
            AnimSnapshot snap = new AnimSnapshot();
            snap.Size(1, new string[0]);
            snap.Hash[0] = 111; snap.Rate[0] = 1f;
            a.Anim.AddLayers(0f, snap);
            a.Anim.Fx = fx;

            string text = AttemptFormat.Write(a);
            Assert.Contains("hp|0|-3/\n", text);
            Assert.Contains("hs|13.5|2=5:0.45|3=9\n", text);
            HeldFxTrack back = AttemptFormat.Parse(text.Split('\n')).Anim.Fx;
            Assert.Equal(new[] { Flame, HeldFxTrack.Strikes, Beam, "80/Axe 1/Cloth" }, back.Parts.ToArray());
            Assert.Equal(fx.Keys.Count, back.Keys.Count);
            for (int i = 0; i < fx.Keys.Count; i++)
            {
                Assert.Equal(fx.Keys[i].T, back.Keys[i].T, 3);
                Assert.Equal(fx.Keys[i].Part, back.Keys[i].Part);
                Assert.Equal(fx.Keys[i].State, back.Keys[i].State);
                Assert.Equal(fx.Keys[i].Level, back.Keys[i].Level, 3);
            }
            Assert.Equal(text, AttemptFormat.Write(AttemptFormat.Parse(text.Split('\n'))));
        }

        [Fact]
        public void BrokenLinesAreSkippedAndARunWithoutThemHasNone()
        {
            HeldFxTrack fx = new HeldFxTrack();
            foreach (string line in new[] { "hp|0|-3/", "hp|5|48/x", "hp|1", "hs|1|0=1", "hs|x|0=1", "hs|2|7=1|0=0", "hs|3|0=x|=1|0", "hs|4|0=1:x" })
                fx.Read(line.Split('|'));
            Assert.Single(fx.Parts);
            Assert.Equal(3, fx.Keys.Count);
            Assert.Null(AttemptFormat.Parse("s|0|0|0|0|0\nanim|1\nak|0|0|111|0|1|1|0".Split('\n')).Anim.Fx);
        }

        [Fact]
        public void AnItemsPartIsSplit()
        {
            int id; string path;
            Assert.True(HeldFxTrack.Split("48/Flame/Light", out id, out path));
            Assert.Equal(48, id);
            Assert.Equal("Flame/Light", path);
            Assert.True(HeldFxTrack.Split(Flame, out id, out path));
            Assert.Equal(HeldFxTrack.LighterFlameId, id);
            Assert.Equal("", path);
            Assert.False(HeldFxTrack.Split("/x", out id, out path));
            Assert.False(HeldFxTrack.Split("x", out id, out path));
        }

        [Fact]
        public void TheTrackIsMadeWhenTheReaderHasParts()
        {
            AnimTrack an = new AnimTrack(1, new string[0]);
            AnimSnapshot s = new AnimSnapshot();
            s.Size(1, new string[0]);
            an.AddFloats(0f, s);
            Assert.Null(an.Fx);
            s.Fx = new HeldFxSample();
            s.Fx.Add(Flame, On, -1f);
            an.AddFloats(0.1f, s);
            Assert.Single(an.Fx.Keys);
        }
    }
}
