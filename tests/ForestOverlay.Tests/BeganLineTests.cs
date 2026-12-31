using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The side of the ground a run's clock started on (T-2267): its line,
    // when the recorder takes it, and what a replay makes of it.
    // ------------------------------------------------------------------
    public class BeganLineTests
    {
        private static Attempt Run(bool known, bool inCave, string cave)
        {
            var a = new Attempt { AnchorLabel = "s-1", Duration = 1f, BeganKnown = known, BeganInCave = inCave, BeganCave = cave };
            RunSample s;
            s.T = 0f; s.P = new Vector3(1, 2, 3); s.Speed = 0f;
            a.Samples.Add(s);
            return a;
        }

        [Theory]
        [InlineData(true, "cave04", "began|cave|cave04")]
        [InlineData(true, "", "began|cave|")]
        [InlineData(false, "", "began|surface")]
        public void RoundTrips(bool inCave, string cave, string line)
        {
            string[] text = AttemptFormat.Write(Run(true, inCave, cave)).Split('\n');
            Assert.Contains(line, text);
            Attempt b = AttemptFormat.Parse(text);
            Assert.True(b.BeganKnown);
            Assert.Equal(inCave, b.BeganInCave);
            Assert.Equal(cave, b.BeganCave);
        }

        [Fact]
        public void NotKnownNoLine()
        {
            string text = AttemptFormat.Write(Run(false, false, ""));
            Assert.DoesNotContain("began|", text);
            Assert.False(AttemptFormat.Parse(text.Split('\n')).BeganKnown);
        }

        [Fact]
        public void OnlyWhatIsToldAtTheStartCounts()
        {
            RunRecorder r = new RunRecorder();
            r.BeganIn(true, "cave04");                 // no run yet
            r.Arm(Vector3.zero, "s-1");
            r.ForceStart(Vector3.zero);
            Assert.False(r.Current.BeganKnown);
            for (int i = 0; i < 5; i++) r.Tick(Vector3.zero, 0f, 0.3f);
            r.BeganIn(true, "cave04");                 // 1.5 s in: a load or the lab was first
            Assert.False(r.Current.BeganKnown);
            r.Abort();
            r.Arm(Vector3.zero, "s-1");
            r.ForceStart(Vector3.zero);
            r.Tick(Vector3.zero, 0f, 0.1f);
            r.BeganIn(true, "cave04");
            Assert.True(r.Current.BeganKnown && r.Current.BeganInCave);
            Assert.Equal("cave04", r.Current.BeganCave);
            r.Abort();
            r.Arm(Vector3.zero, "s-1");
            r.Resume(Vector3.zero, 60f);               // from a checkpoint's state
            r.BeganIn(false, "");
            Assert.True(r.Current.BeganKnown && !r.Current.BeganInCave);
        }

        // World = what the start state left, "-" for the surface; the same for what the run says, null = nothing.
        [Theory]
        [InlineData(null, "-", "-")]
        [InlineData(null, "cave05", "cave05")]
        [InlineData("cave04", "-", "cave04")]     // the clock starts at the rope, the state is outside
        [InlineData("", "-", "")]
        [InlineData("-", "cave05", "-")]          // the state is inside, the start zone out of it
        [InlineData("", "cave05", "cave05")]      // no number of its own
        [InlineData("cave05", "", "cave05")]
        public void WhereAReplayBegins(string run, string world, string expected)
        {
            CaveState at = ReplayWorld.Began(Run(run != null, run != null && run != "-", run == "-" ? "" : run ?? ""), Side(world));
            Assert.True(at.Same(Side(expected)), at.Describe());
        }

        private static CaveState Side(string s) { return s == "-" ? CaveState.Surface : new CaveState(true, s); }
    }
}
