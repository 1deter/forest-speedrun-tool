using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The live positional delta's matcher (T-0745) on synthetic paths: a
    // comparison recorded at 30 Hz along waypoints, a runner stepped along
    // it (or off it) frame by frame as the timer does.
    // ------------------------------------------------------------------
    public class LiveDeltaTests
    {
        private const float Dt = 1f / 30f;

        /// A comparison through `points` at the given times (seconds),
        /// sampled at 30 Hz with straight lines between the waypoints; a
        /// waypoint's time equal to the one before is a teleport.
        private static List<RunSample> Path(float[] times, Vector3[] points)
        {
            var s = new List<RunSample>();
            float end = times[times.Length - 1];
            int frames = (int)Math.Round(end * 30f);
            for (int f = 0; f <= frames; f++)
            {
                float t = f * Dt;
                RunSample r;
                r.T = t;
                r.P = At(times, points, t);
                r.Speed = 0f;
                s.Add(r);
            }
            return s;
        }

        private static Vector3 At(float[] times, Vector3[] points, float t)
        {
            for (int i = 1; i < times.Length; i++)
            {
                if (t > times[i] && i < times.Length - 1) continue;
                float span = times[i] - times[i - 1];
                if (span <= 0f) return points[i];
                float f = (t - times[i - 1]) / span;
                if (f < 0f) f = 0f; else if (f > 1f) f = 1f;
                return points[i - 1] + (points[i] - points[i - 1]) * f;
            }
            return points[points.Length - 1];
        }

        private static Vector3 V(float x, float z) { return new Vector3(x, 0f, z); }

        /// East along z = 0 at 5 m/s for 20 s (x = 5t).
        private static List<RunSample> Straight()
        {
            return Path(new[] { 0f, 20f }, new[] { V(0, 0), V(100, 0) });
        }

        // --- the basics ----------------------------------------------------

        [Fact]
        public void BehindAndAheadOnAStraightPath()
        {
            var d = new LiveDelta();
            d.Begin(Straight());
            Assert.True(d.Step(V(50, 0), 12f, Dt));      // the comparison was here at 10 s
            Assert.Equal(2f, d.Shown, 3);

            d.Begin(Straight());
            Assert.True(d.Step(V(50, 0), 9f, Dt));
            Assert.Equal(-1f, d.Shown, 3);
        }

        [Fact]
        public void ProjectsBetweenSamples()
        {
            var path = Path(new[] { 0f, 1f }, new[] { V(0, 0), V(30, 0) });   // 1 m a sample
            var d = new LiveDelta();
            d.Begin(path);
            Assert.True(d.Step(V(15.5f, 3f), 0.5f, Dt));
            Assert.Equal(15.5f / 30f, d.MatchTime, 3);
            Assert.Equal(3f, d.Distance, 3);
        }

        [Fact]
        public void ASlowerRunnerFallsBehindSteadily()
        {
            // The runner at 4 m/s on the 5 m/s comparison's line: after t
            // seconds at x = 4t, the comparison was there at 0.8t, so 0.2t behind.
            var d = new LiveDelta();
            d.Begin(Straight());
            float t = 0f;
            for (int f = 0; f < 20 * 30; f++)
            {
                t += Dt;
                Assert.True(d.Step(V(4f * t, 0), t, Dt));
            }
            Assert.InRange(d.Shown, 0.2f * t - 0.2f, 0.2f * t + 0.05f);
        }

        [Fact]
        public void NoPathNoValue()
        {
            var d = new LiveDelta();
            d.Begin(null);
            Assert.False(d.Step(V(0, 0), 1f, Dt));
            Assert.False(d.Has);
            d.Begin(new List<RunSample> { new RunSample { T = 0f, P = V(0, 0) } });
            Assert.False(d.Step(V(0, 0), 1f, Dt));
            Assert.True(float.IsNaN(d.Shown));
        }

        // --- loops and backtracking ----------------------------------------

        [Fact]
        public void ALoopThatCrossesItselfDoesNotJump()
        {
            // Through (25, 0) at 5 s, a 20 m loop back to (25, 0) at 9 s, on
            // east: the same place twice, four seconds apart.
            float[] times = { 0f, 5f, 6f, 7f, 8f, 9f, 14f };
            Vector3[] pts = { V(0, 0), V(25, 0), V(30, 5), V(25, 10), V(20, 5), V(25, 0), V(50, 0) };
            var path = Path(times, pts);
            foreach (float late in new[] { 0f, 1.5f })
            {
                var d = new LiveDelta();
                d.Begin(path);
                float prev = -1f;
                for (int f = 0; f <= 14 * 30; f++)
                {
                    float ct = f * Dt;   // where the comparison was; the runner is there `late` s later
                    Assert.True(d.Step(At(times, pts, ct), ct + late, Dt));
                    Assert.InRange(d.MatchTime, ct - 0.1f, ct + 0.1f);
                    Assert.True(d.MatchTime >= prev - 0.1f, "the match went back at " + ct);
                    prev = d.MatchTime;
                }
                Assert.Equal(late, d.Shown, 1);
            }
        }

        [Fact]
        public void AtACrossingTheNearerProgressWinsOverTheNearerLine()
        {
            // The same loop; at the crossing the runner stands on the loop's
            // way back in (4 s on), 0.4 m off its own line: still its own pass.
            float[] times = { 0f, 5f, 6f, 7f, 8f, 9f, 14f };
            Vector3[] pts = { V(0, 0), V(25, 0), V(30, 5), V(25, 10), V(20, 5), V(25, 0), V(50, 0) };
            var d = new LiveDelta();
            d.Begin(Path(times, pts));
            for (int f = 0; f < 147; f++) d.Step(At(times, pts, f * Dt), f * Dt, Dt);
            Assert.True(d.Step(V(24.6f, 0.4f), 4.93f, Dt));
            Assert.InRange(d.MatchTime, 4.8f, 5f);
        }

        [Fact]
        public void ABacktrackStaysOnItsOwnPass()
        {
            // The comparison goes east on z = 0 to x = 50 (10 s), then back
            // west on z = 6. The runner goes east to x = 30, then turns back
            // west on z = 4 - nearer the return pass than its own line.
            var path = Path(new[] { 0f, 10f, 11.2f, 21.2f }, new[] { V(0, 0), V(50, 0), V(50, 6), V(0, 6) });
            var d = new LiveDelta();
            d.Begin(path);
            float t = 0f;
            for (float x = 0f; x <= 30f; x += 5f * Dt) { t += Dt; d.Step(V(x, 0), t, Dt); }
            Assert.Equal(6f, d.MatchTime, 1);
            for (float x = 30f; x >= 10f; x -= 5f * Dt)
            {
                t += Dt;
                Assert.True(d.Step(V(x, 4), t, Dt));
                Assert.True(d.MatchTime < 10f, "jumped to the return pass at x = " + x);
            }
            Assert.Equal(2f, d.MatchTime, 1);
        }

        [Fact]
        public void AFreshSearchWithNoSectionFindsTheNearestPass()
        {
            // Without the window (a cold start) the return pass is nearer:
            // what the window guards against above.
            var path = Path(new[] { 0f, 10f, 11.2f, 21.2f }, new[] { V(0, 0), V(50, 0), V(50, 6), V(0, 6) });
            var d = new LiveDelta();
            d.Begin(path);
            d.Step(V(30, 4), 6f, Dt);
            Assert.True(d.MatchTime > 10f);
        }

        // --- off the path ---------------------------------------------------

        [Fact]
        public void OffThePathIsBlankAndComesBack()
        {
            var d = new LiveDelta();
            d.Begin(Straight());
            float t = 0f;
            for (int f = 0; f < 60; f++) { t += Dt; Assert.True(d.Step(V(5f * t, 0), t, Dt)); }
            t += Dt;
            Assert.False(d.Step(V(5f * t, LiveDelta.OffPath + 1f), t, Dt));
            Assert.False(d.Has);
            // Between RejoinPath and OffPath: still off (no flicker at the edge).
            t += Dt;
            Assert.False(d.Step(V(5f * t, 9f), t, Dt));
            t += Dt;
            Assert.True(d.Step(V(5f * t, 7f), t, Dt));
            Assert.Equal(0f, d.Shown, 1);
            // Once on, up to OffPath still counts.
            t += Dt;
            Assert.True(d.Step(V(5f * t, 9.5f), t, Dt));
        }

        [Fact]
        public void TheWindowWidensWhileOffThePath()
        {
            // Off the path for 10 s while the comparison would have run 50 m:
            // rejoining 40 m on is still found (8 s ahead, plus 2 s a second off).
            var d = new LiveDelta();
            d.Begin(Straight());
            float t = 0f;
            for (int f = 0; f < 30; f++) { t += Dt; d.Step(V(5f * t, 0), t, Dt); }
            float x0 = 5f * t;
            for (int f = 0; f < 300; f++)
            {
                t += Dt;
                d.Step(V(x0 + f * 0.15f, 20f), t, Dt);   // walking alongside, 20 m off
            }
            Assert.False(d.Has);
            t += Dt;
            Assert.True(d.Step(V(x0 + 45f + 0.15f, 15f - 15f), t, Dt));
            Assert.Equal((x0 + 45.15f) / 5f, d.MatchTime, 1);
        }

        [Fact]
        public void TheComparisonsOwnTeleportIsNotAPath()
        {
            // The comparison runs 50 m, teleports 450 m east (a cave), runs on.
            var path = Path(new[] { 0f, 10f, 10f, 20f }, new[] { V(0, 0), V(50, 0), V(500, 0), V(550, 0) });
            var d = new LiveDelta();
            d.Begin(path);
            Assert.False(d.Step(V(275, 0), 11f, Dt));
            Assert.True(d.Distance > 200f);
        }

        // --- teleports, splits, restores -----------------------------------

        [Fact]
        public void ATeleportSearchesTheSplitsStretchAfresh()
        {
            var path = Path(new[] { 0f, 20f, 20f, 40f }, new[] { V(0, 0), V(100, 0), V(1000, 0), V(1100, 0) });
            var d = new LiveDelta();
            d.Begin(path);
            float t = 0f;
            for (int f = 0; f < 90; f++) { t += Dt; d.Step(V(5f * t, 0), t, Dt); }
            Assert.Equal(3f, d.MatchTime, 1);
            // A cave: the runner is 1000 m on, 30 m into the comparison's
            // other side (it was there at 26 s); only a fresh search finds it.
            d.Section(0f, 40f);
            t += Dt;
            Assert.True(d.Step(V(1030, 0), t, Dt));
            Assert.Equal(26f, d.MatchTime, 1);
            Assert.Equal(LiveDelta.Round1(t - 26f), d.Shown, 3);
        }

        [Fact]
        public void AFreshSearchKeepsToTheCurrentSplit()
        {
            // The same place at 3 s and at 40 s; the current split covers 30 to 50 s.
            var path = Path(new[] { 0f, 3f, 20f, 40f, 50f }, new[] { V(0, 0), V(15, 0), V(15, 85), V(15, 0), V(15, -50) });
            var d = new LiveDelta();
            d.Begin(path);
            d.Section(30f, 50f);
            d.Lose();
            Assert.True(d.Step(V(15, 0), 41f, Dt));
            Assert.Equal(40f, d.MatchTime, 1);
            Assert.Equal(1f, d.Shown, 3);
        }

        [Fact]
        public void ASplitAnchorsTheMatchAndStartsTheValueOver()
        {
            var d = new LiveDelta();
            d.Begin(Straight());
            float t = 0f;
            for (int f = 0; f < 300; f++) { t += Dt; d.Step(V(5f * t, 0), t, Dt); }
            Assert.Equal(0f, d.Shown, 1);
            // The split: the runner reached it at 13 s, the comparison at 10 s.
            d.Anchor(10f);
            d.Section(10f, 20f);
            Assert.False(d.Has);
            Assert.Equal(10f, d.MatchTime, 3);
            Assert.True(d.Step(V(50, 0), 13f, Dt));
            Assert.Equal(3f, d.Shown, 3);   // at once, not eased in from 0
        }

        [Fact]
        public void ACheckpointRestoreAnchorsWhereTheComparisonWas()
        {
            var d = new LiveDelta();
            d.Begin(Straight());
            d.Step(V(0, 0), 0f, Dt);
            d.Anchor(14f);   // resumed where the comparison was at 14 s (x = 70): a move, not a jump
            Assert.True(d.Step(V(70, 0), 14.5f, Dt));
            Assert.Equal(14f, d.MatchTime, 1);
            Assert.Equal(0.5f, d.Shown, 3);
        }

        // --- what is shown ------------------------------------------------------

        [Fact]
        public void ShownFourTimesASecondAtOneDecimal()
        {
            var d = new LiveDelta();
            d.Begin(Straight());
            float t = 0f;
            float last = float.NaN;
            int changes = 0;
            for (int f = 0; f < 10 * 30; f++)
            {
                t += Dt;
                // A runner gaining and losing quickly: the raw delta moves every frame.
                Assert.True(d.Step(V(5f * t - 3f * (float)Math.Sin(t * 3f), 0), t, Dt));
                float s = d.Shown;
                Assert.Equal(Math.Round(s * 10f), s * 10f, 3);
                if (!float.IsNaN(last) && s != last) changes++;
                last = s;
            }
            Assert.InRange(changes, 10, 41);
        }

        [Fact]
        public void SmoothingTakesTheEdgeOffAJitter()
        {
            // The raw delta flips between +1 and -1 each frame: the shown
            // value stays near the middle.
            var d = new LiveDelta();
            d.Begin(Straight());
            float t = 0f;
            for (int f = 0; f < 120; f++)
            {
                t += Dt;
                float x = 5f * (t + (f % 2 == 0 ? 1f : -1f));
                d.Step(V(x, 0), t, Dt);
            }
            Assert.InRange(d.Shown, -0.3f, 0.3f);
        }

        [Fact]
        public void RoundsHalfAwayFromZeroWithNoMinusZero()
        {
            Assert.Equal(0.3f, LiveDelta.Round1(0.25f), 3);
            Assert.Equal(-0.3f, LiveDelta.Round1(-0.25f), 3);
            Assert.Equal(0f, LiveDelta.Round1(-0.04f));
            Assert.False(float.IsNegative(LiveDelta.Round1(-0.04f)));
        }

        [Fact]
        public void OnlyARecordedComparisonGetsTheLiveDelta()
        {
            Assert.True(LiveDelta.Fits(Reference.Best));
            // T-0758: off the path a dash, only where a live delta can be.
            Assert.True(LiveDelta.ShowsNoValue(true, Reference.Best, true, float.NaN));
            Assert.False(LiveDelta.ShowsNoValue(true, Reference.Best, true, 1.2f));
            Assert.False(LiveDelta.ShowsNoValue(false, Reference.Best, true, float.NaN));
            Assert.False(LiveDelta.ShowsNoValue(true, Reference.Best, false, float.NaN));
            Assert.False(LiveDelta.ShowsNoValue(true, Reference.Average, true, float.NaN));
            Assert.Equal("-", LiveDelta.NoValue);
            Assert.True(LiveDelta.Fits(Reference.Last));
            Assert.True(LiveDelta.Fits(Reference.Runner));
            Assert.False(LiveDelta.Fits(Reference.Average));
            Assert.False(LiveDelta.Fits(Reference.BestSegments));
            Assert.False(LiveDelta.Fits(Reference.LiveSplit));
            Assert.False(LiveDelta.Fits(Reference.Board));
        }

        [Fact]
        public void IndexAtFindsTheSampleAtOrBefore()
        {
            var p = Straight();
            Assert.Equal(0, LiveDelta.IndexAt(p, -1f));
            Assert.Equal(30, LiveDelta.IndexAt(p, 1.01f));
            Assert.Equal(p.Count - 1, LiveDelta.IndexAt(p, 99f));
        }

        [Fact]
        public void AStepAllocatesNothing()
        {
            var d = new LiveDelta();
            List<RunSample> path = Straight();
            d.Begin(path);
            float t = 0f;
            for (int f = 0; f < 30; f++) { t += Dt; d.Step(V(4f * t, 0), t, Dt); }
            // The same 500 steps measured three times, the least kept: an
            // allocation of Step's own is in every pass, while the runtime's
            // own work on this thread (likely tiered compilation promoting a method
            // mid-suite: 2480 bytes once in CI, never alone) lands in one.
            long least = long.MaxValue;
            for (int pass = 0; pass < 3; pass++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int f = 0; f < 500; f++)
                {
                    t += Dt;
                    d.Step(V(4f * t, (f / 50) % 2 == 0 ? 0f : 30f), t, Dt);   // on and off the path
                    if (f == 250) { d.Lose(); d.Section(5f, 15f); }
                }
                least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
            }
            Assert.Equal(0L, least);
        }
    }
}
