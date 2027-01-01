using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // How a replay shows props and explosions (Data/PropPlay, T-1190).
    // ------------------------------------------------------------------
    public class PropPlayTests
    {
        [Fact]
        public void A_jump_ends_a_short_sound_and_a_hitch_does_not()
        {
            Assert.True(PropPlay.Jumped(5f, 7f, 0f));          // dragged in a pause
            Assert.True(PropPlay.Jumped(5f, 5.02f, 0f));       // one frame of a slow drag, or a frame step
            Assert.True(PropPlay.Jumped(30f, 0.02f, 0.02f));   // from the end to the start
            Assert.False(PropPlay.Jumped(5f, 5f, 0f));         // stands
            Assert.False(PropPlay.Jumped(5f, 5.016f, 0.016f));
            Assert.False(PropPlay.Jumped(5f, 6.2f, 1.2f));     // a hitch
        }

        [Fact]
        public void It_stands_only_without_a_jump()
        {
            Assert.True(PropPlay.Stands(5f, 5f, 0f));
            Assert.False(PropPlay.Stands(5f, 7f, 0f));       // dragged in a pause
            Assert.False(PropPlay.Stands(5f, 5.01f, 0.01f)); // plays
        }

        [Theory]
        [InlineData(9.0f, 9.1f, false, EffectMove.Off, 0f)]        // before it
        [InlineData(9.95f, 10.05f, false, EffectMove.Jump, 0.05f)] // it starts
        [InlineData(10.5f, 10.6f, true, EffectMove.Advance, 0.1f)] // plays on
        [InlineData(10.6f, 10.6f, true, EffectMove.Hold, 0f)]      // paused
        [InlineData(12f, 10.5f, true, EffectMove.Jump, 0.5f)]      // scrubbed back inside it
        [InlineData(2f, 13f, false, EffectMove.Jump, 3f)]          // scrubbed into it
        [InlineData(16.9f, 17f, true, EffectMove.Off, 0f)]         // over
        [InlineData(12f, 9f, true, EffectMove.Off, 0f)]            // scrubbed to before it
        public void AnEffectFollowsTheReplaysClock(float prev, float now, bool on, EffectMove want, float wantBy)
        {
            float by;
            Assert.Equal(want, PropPlay.Effect(10f, 7f, on, prev, now, now - prev, out by));
            Assert.Equal(wantBy, by, 3);
        }

        [Fact]
        public void AnEffectPausedInTheFrameItIsFirstShownIsStillSet()
        {
            float by;
            Assert.Equal(EffectMove.Jump, PropPlay.Effect(10f, 7f, false, 12f, 12f, 0f, out by));
            Assert.Equal(2f, by, 3);
        }

        [Fact]
        public void ASoundStartsOnceAndNotOnAJump()
        {
            Assert.True(PropPlay.Crossed(10f, 9.98f, 10f, 0.02f));
            Assert.False(PropPlay.Crossed(10f, 10f, 10.02f, 0.02f));   // the next frame
            Assert.False(PropPlay.Crossed(10f, 10f, 10f, 0f));         // paused on it
            Assert.False(PropPlay.Crossed(10f, 2f, 40f, 0.02f));       // jumped past it
            Assert.False(PropPlay.Crossed(10f, 9.98f, 10.03f, 0f));    // a slow drag or a step key over it
            Assert.False(PropPlay.Crossed(10f, 11f, 9f, 0.02f));       // jumped back
        }

        [Fact]
        public void AShortDragInsideAnEffectSetsItAfresh()
        {
            float by;
            Assert.Equal(EffectMove.Jump, PropPlay.Effect(10f, 7f, true, 11f, 11.05f, 0f, out by));
            Assert.Equal(1.05f, by, 3);
        }

        [Fact]
        public void AsManyCopiesAsWereThereAtOnce()
        {
            PropSet set = new PropSet();
            set.Read(1f, 1, "Bomb_Timed", default(UnityEngine.Vector3), Turn.None);
            set.Read(2f, 2, "Bomb_Timed", default(UnityEngine.Vector3), Turn.None);
            set.Read(2f, 3, "Dynamite", default(UnityEngine.Vector3), Turn.None);
            set.Blast(4f, "Bomb_Timed", default(UnityEngine.Vector3), 1);
            set.Read(4f, 4, "Bomb_Timed", default(UnityEngine.Vector3), Turn.None);
            set.End();
            Assert.Equal(2, PropPlay.Most(set.Props, "Bomb_Timed"));
            Assert.Equal(1, PropPlay.Most(set.Props, "Dynamite"));
            Assert.Equal(0, PropPlay.Most(new List<PropTrack>(), "Dynamite"));
        }

        [Fact]
        public void AsManyExplosionsAsWereSeenAtOnce()
        {
            PropSet set = new PropSet();
            foreach (float t in new[] { 1f, 2f, 7.5f, 20f }) set.Blast(t, "Bomb_Timed", default(UnityEngine.Vector3), 0);
            Assert.Equal(3, PropPlay.MostBlasts(set.Blasts, "Bomb_Timed", 7f));
            Assert.Equal(0, PropPlay.MostBlasts(set.Blasts, "Dynamite", 7f));
        }

        [Theory]
        [InlineData("Bomb_Timed(Clone)", "Bomb_Timed")]
        [InlineData("Fire(Clone)001", "Fire")]
        [InlineData("Bomb_Timed(Clone)(Clone)", "Bomb_Timed")]
        [InlineData("MTP_BombTimed", "MTP_BombTimed")]
        [InlineData("a|b(Clone)", "a b")]
        [InlineData(null, "")]
        public void AThingIsNamedByItsPrefab(string live, string kind)
        {
            Assert.Equal(kind, PropSet.KindOf(live));
        }
    }
}
