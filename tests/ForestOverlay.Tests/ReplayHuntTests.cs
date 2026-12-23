using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // What the bug hunt in the replays proved (T-1363 to T-1368): each
    // failed before its fix.
    // ------------------------------------------------------------------
    public class ReplayHuntTests
    {
        [Fact]
        public void AReplayUnderTheFirstMoveWaitLeavesTheHealthAsItWas()
        {
            float kept = RestartHold.KeptHealth(-1f, 40f, false);
            for (float h = 40f; h <= 70f; h += 5f) kept = RestartHold.KeptHealth(kept, h, true);   // the replay plays, the game heals
            kept = RestartHold.KeptHealth(kept, 40f, false);                                        // put back as it ends
            Assert.Equal(40f, kept);
            Assert.Equal(40f, RestartHold.KeptHealth(kept, 30f, false));                            // a hit still goes back
        }

        private static AnimTrack Recorded(float firstDt)
        {
            AnimSnapshot s = new AnimSnapshot();
            s.Size(1, new[] { "f" });
            s.Hash[0] = 1;
            s.Held = new[] { 80 };
            AnimTrack made = new AnimTrack(1, new[] { "f" });
            float t = 0f;
            for (int i = 0; i < 60; i++)
            {
                t += i == 0 ? firstDt : 1f / 60f;
                made.AddLayers(t, s);
                made.AddFloats(t, s);
            }
            return made;
        }

        [Theory]
        [InlineData(0.0083f)]
        [InlineData(0.0166f)]
        [InlineData(0.3f)]
        public void TheRunsFirstFrameShowsItsFirstReading(float firstDt)
        {
            AnimTrack a = Recorded(firstDt);
            Assert.Equal(-1, a.HeldIndexAt(0f));   // the fault: nothing in the hands at 0.000
            Assert.Equal(0, a.HeldIndexAt(a.FromFirst(0f)));
            Assert.Equal(0.7f, a.FromFirst(0.7f));
        }

        [Fact]
        public void ATrackThatStartsLateHasNothingBeforeIt()
        {
            Assert.Equal(0f, Recorded(5f).FromFirst(0f));
            Assert.Equal(1f, new AnimTrack(1, new string[0]).FromFirst(1f));
        }

        [Fact]
        public void TheScreenAtTheStartIsTheFirstReadings()
        {
            ScreenFxTrack t = new ScreenFxTrack(), late = new ScreenFxTrack();
            ScreenFxState s = default(ScreenFxState);
            s.Blood = 0.5f;
            t.Add(0.016f, s);
            late.Add(3f, s);
            Assert.Equal(t.At(1f).Blood, t.At(0f).Blood);
            Assert.True(t.At(0f).Blood > 0f);
            Assert.Equal(0f, late.At(0f).Blood);
        }

        [Fact]
        public void AFullInputTrackLetsGoOfTheKeysThatAreDown()
        {
            KeyTrack k = new KeyTrack(new[] { "Vertical+", "Jump" });
            k.Add(0f, 0, true);
            while (k.Changes.Count < KeyTrack.MaxChanges) k.Add(k.Changes.Count, 1, k.Changes.Count % 2 == 1);
            Assert.False(k.Add(1e6f, 1, !Held(k, 1e6f).Contains(1)) && Held(k, 1e6f).Contains(1));   // no new press
            k.Add(1e6f + 1f, 0, false);
            k.Add(1e6f + 1f, 1, false);
            Assert.Empty(Held(k, 2e6f));
            Assert.False(k.Add(1e6f + 2f, 0, false));
            Assert.InRange(k.Changes.Count, KeyTrack.MaxChanges, KeyTrack.MaxChanges + 2);
        }

        private static List<int> Held(KeyTrack k, float t)
        {
            List<int> held = new List<int>();
            k.Apply(0, k.IndexAt(t), held, null);
            return held;
        }

        [Fact]
        public void AFullMenuTrackStillCloses()
        {
            MenuTrack m = new MenuTrack();
            for (int i = 0; m.Count < MenuTrack.MaxChanges - 1; i++) m.Set(i * 0.01f, MenuTrack.Cursor, i.ToString());
            m.Set(5000f, MenuTrack.View, "Book");
            m.Set(5001f, MenuTrack.View, "");
            Assert.Equal("", m.ValueAt(MenuTrack.View, 6000f));
            m.Set(5002f, MenuTrack.View, "Book");
            Assert.Equal("", m.ValueAt(MenuTrack.View, 6000f));
        }
    }
}
