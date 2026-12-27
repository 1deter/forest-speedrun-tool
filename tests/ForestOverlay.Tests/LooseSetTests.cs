using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // The loose stones and sticks of a run (Data/LooseSet, T-2612).
    public class LooseSetTests
    {
        private static SceneSet Made()
        {
            SceneSet s = new SceneSet();
            int mesh = s.Mesh("default", 120, new Vector3(0.8f, 0.7f, 1.1f)), look = s.Look(new[] { "RockHiglight" }, 19, 1, true);
            s.Loose.Begin(mesh, look, 0f, new Vector3(1, 2, 3), Turn.None, new Vector3(1, 1, 1));
            s.Loose.Begin(mesh, look, 5f, new Vector3(4, 2, 3), new Turn(0, 0.70710678f, 0, 0.70710678f), new Vector3(0.5f, 0.6f, 0.7f));
            s.Loose.Begin(mesh, look, 3f, new Vector3(7, 2, 3), Turn.None, new Vector3(1, 1, 1));   // told later, there earlier
            s.Loose.End(0, 4f);
            s.Loose.End(2, 6f);
            return s;
        }

        [Fact]
        public void ComesBackAsItWasKept()
        {
            Attempt a = new Attempt { Scene = Made() };
            a.Samples.Add(new RunSample());
            string text = AttemptFormat.Write(a);
            LooseSet s = AttemptFormat.Parse(text.Split('\n')).Scene.Loose;
            Assert.Equal(3, s.Things.Count);
            Assert.Equal(2, s.Ends.Count);
            Assert.Equal(new Vector3(4, 2, 3), s.Things[1].P);
            Assert.Equal(new Vector3(0.5f, 0.6f, 0.7f), s.Things[1].S);
            Assert.Equal(0.707f, s.Things[1].R.Y, 3);
            Assert.Equal(5f, s.Things[1].From);
            Assert.Equal(6f, s.Ends[1].T);
        }

        [Theory]
        [InlineData("ns|0|9|0|0.500|1.000|2.000|3.000|3|0.000|0.000|0.000|1")]     // a mesh that is not there
        [InlineData("ns|0|0|0|0.500|1.000|2.000|3.000|3|0.000|0.000")]
        [InlineData("ns|1|0|0|0.500|1.000|2.000|3.000|3|0.000|0.000|0.000|1")]     // not the next number
        [InlineData("nx|0|1.000")]                                                  // the end of none
        public void ABrokenLineIsLeftOut(string line)
        {
            SceneSet s = new SceneSet();
            s.Parse("nm|0|default|120|1|1|1".Split('|'));
            s.Parse("nl|0|Rock|19|1|1".Split('|'));
            Assert.True(SceneSet.IsLine(line.Split('|')[0]));
            s.Parse(line.Split('|'));
            Assert.True(s.Empty);
            Assert.Empty(s.Loose.Ends);
        }

        [Fact]
        public void EachIsThereFromItsFirstMomentToItsLast()
        {
            LoosePlay p = new LoosePlay(Made().Loose);
            List<int> came = new List<int>(), went = new List<int>();
            p.At(0f, came, went);
            Assert.Equal(new[] { 0 }, came);
            p.At(3.5f, came, went);
            Assert.Equal(new[] { 2 }, came);
            Assert.Empty(went);
            p.At(4f, came, went);
            Assert.Equal(new[] { 0 }, went);
            Assert.Empty(came);
            p.At(8f, came, went);
            Assert.Equal(new[] { 1 }, came);
            Assert.Equal(new[] { 2 }, went);
            p.At(9f, came, went);
            Assert.Empty(came);
            Assert.Empty(went);
        }

        [Fact]
        public void AJumpBackKeepsWhatIsStillThere()
        {
            LoosePlay p = new LoosePlay(Made().Loose);
            List<int> came = new List<int>(), went = new List<int>();
            p.At(5.5f, came, went);
            came.Sort();
            Assert.Equal(new[] { 1, 2 }, came);
            p.At(3.5f, came, went);
            Assert.Equal(new[] { 1 }, went);
            Assert.Equal(new[] { 0 }, came);
            p.At(5.5f, came, went);
            Assert.Equal(new[] { 0 }, went);
            Assert.Equal(new[] { 1 }, came);
        }

        [Theory]
        [InlineData("Rock(Clone)", true)]
        [InlineData("Rock_High(Clone)001", true)]
        [InlineData("SmallRock(Clone)012", true)]
        [InlineData("Stick_Greeble_02(Clone)", true)]
        [InlineData("Rockwall(Clone)", false)]
        [InlineData("Log(Clone)", false)]
        [InlineData("Cash(Clone)", false)]
        public void OnlyStonesAndSticksOfThePools(string name, bool loose) { Assert.Equal(loose, LooseSet.IsLoose(name)); }
    }
}
