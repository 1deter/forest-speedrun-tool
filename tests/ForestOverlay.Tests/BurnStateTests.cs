using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class BurnStateTests
    {
        [Fact]
        public void APlantDarkensEvenlyAndStopsAtTheGamesOwnEnd()
        {
            BurnState s;
            Assert.True(BurnState.TryRead("fire,2,8,1", out s));
            Assert.Equal(0.25f, s.ShareAt(0f));
            Assert.Equal(0.75f, s.ShareAt(4f));
            Assert.Equal(BurnState.Full, s.ShareAt(60f));
            Assert.Equal(0.25f, s.ShareAt(-1f));
        }

        [Fact]
        public void WhileTheGameStandsItGetsNoDarker()
        {
            BurnState s = new BurnState { Used = 3.456f, Whole = 15f, Rate = 0f }, back;
            Assert.Equal("fire,3.46,15,0", s.Write());
            Assert.True(BurnState.TryRead(s.Write(), out back));
            Assert.Equal(back.ShareAt(0f), back.ShareAt(9f));
        }

        [Theory]
        [InlineData("gone")]
        [InlineData(null)]
        [InlineData("fire,1,0,1")]
        [InlineData("fire,1,NaN,1")]
        [InlineData("fire,1,8")]
        [InlineData("smoulder,1,8,1")]
        public void AnythingElseIsNoFire(string text)
        {
            BurnState s;
            Assert.False(BurnState.TryRead(text, out s));
        }

        [Fact]
        public void TheFiresAndTheRestAreToldApartAndKeepTheirOrder()
        {
            Vector3 p = new Vector3(1f, 2f, 3f);
            WorldSet w = new WorldSet();
            w.Add(1f, WorldMark.Burn, p, "a", "fire,0,8,1");
            w.Add(1f, WorldMark.Flame, p, "Fire", WorldMark.Lit);
            w.Add(5f, WorldMark.Bush, p, "a", WorldMark.Gone);
            w.Add(5f, WorldMark.Flame, p, "Fire", WorldMark.Gone);
            w.Add(5f, WorldMark.Burn, p, "a", WorldMark.Gone);
            WorldSet fires = w.Only(true), rest = w.Only(false);
            Assert.Equal(4, fires.Marks.Count);
            Assert.Equal(1, rest.Marks.Count);
            Assert.Equal(WorldMark.Bush, rest.Marks[0].Kind);
            WorldPlay play = new WorldPlay(fires);
            Assert.Equal(2, play.Things.Count);
            System.Collections.Generic.List<int> changed = new System.Collections.Generic.List<int>();
            play.Go(6f, changed);
            play.Go(2f, changed);                     // back into the fire
            Assert.Equal(WorldMark.Lit, play.StateOf(1));
        }
    }
}
