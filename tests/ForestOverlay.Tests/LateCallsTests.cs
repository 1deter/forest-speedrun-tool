using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // Food on a fire and a lit effigy under a replay (Data/LateCalls, T-2151),
    // with a clock and a list of set calls as Unity's Invoke has them.
    public class LateCallsTests
    {
        private sealed class World
        {
            public readonly LateCalls Late = new LateCalls();
            public readonly List<KeyValuePair<float, string>> Set = new List<KeyValuePair<float, string>>();
            public readonly List<string> Done = new List<string>();
            public readonly object Steak = new object();
            public float T;

            public void Invoke(string name, float after) { Set.Add(new KeyValuePair<float, string>(T + after, name)); }

            public void Run(float seconds)
            {
                float to = T + seconds;
                while (true)
                {
                    int next = -1;
                    for (int i = 0; i < Set.Count; i++) if (Set[i].Key <= to && (next < 0 || Set[i].Key < Set[next].Key)) next = i;
                    if (next < 0) break;
                    KeyValuePair<float, string> c = Set[next];
                    Set.RemoveAt(next);
                    T = c.Key;
                    float again;
                    if (Late.Comes(Steak, c.Value, T, out again)) Done.Add(c.Value + " " + T.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                    else if (again > 0f) Invoke(c.Value, again);
                }
                T = to;
            }

            public void Replay(float seconds)
            {
                Late.Begin(T);
                Run(seconds);
                foreach (KeyValuePair<float, string> c in Set) Late.Owes(Steak, c.Value, T);
                foreach (LateCalls.Call c in Late.End()) Invoke(c.Name, c.After);
            }
        }

        private static World Cooking()
        {
            World w = new World();
            w.Invoke("CookMe", 25f);
            w.Invoke("OverCooked", 60f);
            w.Run(10f);
            return w;
        }

        [Theory]
        [InlineData(5f)]      // neither comes in it
        [InlineData(30f)]     // the first does
        [InlineData(600f)]    // both do
        public void EachComesAsMuchLaterAsTheReplayTook(float replay)
        {
            World w = Cooking();
            w.Replay(replay);
            Assert.Empty(w.Done);
            w.Run(1000f);
            Assert.Equal(new[] { "CookMe " + (25f + replay), "OverCooked " + (60f + replay) }, w.Done);
        }

        [Fact]
        public void SeveralReplaysAddUp()
        {
            World w = Cooking();
            w.Replay(5f);
            w.Replay(100f);
            w.Run(2f);
            w.Replay(7f);
            w.Run(1000f);
            Assert.Equal(new[] { "CookMe 137", "OverCooked 172" }, w.Done);
        }

        [Fact]
        public void WhatIsSetAnewOwesNothing()
        {
            // Another ingredient in the pot after the replay: the game drops its calls and sets them from now.
            World w = Cooking();
            w.Replay(20f);
            w.Set.Clear();
            w.Late.Forget(w.Steak);
            w.Invoke("CookMe", 30f);
            w.Run(1000f);
            Assert.Equal(new[] { "CookMe 60" }, w.Done);
        }

        [Fact]
        public void OneThatIsGoneOwesNothing()
        {
            World w = Cooking();
            w.Replay(20f);
            w.Late.Prune(on => !ReferenceEquals(on, w.Steak));   // others only
            w.Run(20f);
            Assert.Equal(new[] { "CookMe 45" }, w.Done);
            w.Late.Prune(on => true);
            w.Run(1000f);
            Assert.Equal(new[] { "CookMe 45", "OverCooked 60" }, w.Done);
        }

        [Fact]
        public void ACallThatCameUnderTheReplayWaitsUntilItsEnd()
        {
            LateCalls late = new LateCalls();
            object steak = new object();
            float again;
            late.Begin(10f);
            Assert.False(late.Waits(steak, "CookMe"));
            late.Comes(steak, "CookMe", 12f, out again);
            Assert.True(late.Waits(steak, "CookMe"));
            Assert.False(late.Waits(steak, "OverCooked"));
            Assert.False(late.Waits(new object(), "CookMe"));
            late.End();
            Assert.False(late.Waits(steak, "CookMe"));
        }

        // A dropped stick's timer (T-2606): its first look `first`, then every ten seconds, with one replay from 100 to 200.
        // As StandStill.PutOff and End do it. Returns when the game's own looks are let through, up to 300.
        private static List<float> Looks(float first)
        {
            LateCalls late = new LateCalls();
            object stick = new object();
            List<float> done = new List<float>();
            float next = first, again;   // -1 = the repeats are off
            for (float t = 90f; t <= 300f; t++)
            {
                if (t == 100f) late.Begin(t);
                if (t == 200f)
                {
                    if (next >= 0f) late.Owes(stick, "destroyMe", t);
                    LateCalls.Call[] waited = late.End();
                    Assert.True(waited.Length <= 1);
                    if (waited.Length == 1) { Assert.Equal(10f, waited[0].Every); next = t + waited[0].After; }
                }
                if (next != t) continue;
                if (late.Comes(stick, "destroyMe", t, out again, 10f)) { done.Add(t); next = t + 10f; }
                else next = again > 0f ? t + again : -1f;
            }
            return done;
        }

        [Fact]
        public void ARepeatedCallLosesOnlyTheReplaysTime()
        {
            Assert.Equal(new[] { 204f, 214f }, Looks(104f).GetRange(0, 2));     // came at the beginning of the replay
            Assert.Equal(new[] { 255f, 265f }, Looks(155f).GetRange(0, 2));     // had 55 s left
            Assert.Equal(new[] { 293f }, Looks(293f - 100f));
            Assert.Equal(new[] { 95f, 205f, 215f }, Looks(95f).GetRange(0, 3)); // had looked before it
        }

        [Fact]
        public void ARepeatedCallStillToComeIsSetLater()
        {
            Assert.Empty(Looks(230f));                                          // 130 s left at the beginning: 330
            Assert.Equal(new[] { 299f }, Looks(199f));
        }

        [Fact]
        public void ACallSetAnewUnderAReplayIsNotBroughtBackAtItsEnd()
        {
            LateCalls late = new LateCalls();
            object stick = new object();
            float again;
            late.Begin(100f);
            Assert.False(late.Comes(stick, "destroyMe", 104f, out again, 10f));
            late.Forget(stick);
            Assert.Empty(late.End());
        }

        [Fact]
        public void NothingIsPutOffWithoutAReplay()
        {
            World w = Cooking();
            w.Run(1000f);
            Assert.Equal(new[] { "CookMe 25", "OverCooked 60" }, w.Done);
        }
    }
}
