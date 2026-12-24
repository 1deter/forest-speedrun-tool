using System;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    /// Data/BodyLagTrack: the drawn body trails the player, and the replay's camera with it (T-1626).
    public class BodyLagTrackTests
    {
        // Unity's SmoothDamp, as ForceLocalPosZero.LateUpdate calls it (0.06 s).
        private static float Damp(float current, float target, ref float speed, float dt)
        {
            float omega = 2f / 0.06f, x = omega * dt;
            float e = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);
            float change = current - target, temp = (speed + omega * change) * dt;
            speed = (speed - omega * temp) * e;
            return target + (change + temp) * e;
        }

        /// A run at `speed` m/s that stops after 2 s: 60 Hz physics, uneven frames, a jump cut to another
        /// place at 3 s if asked. `look` is told each frame's time and where it drew the body.
        private static Attempt Run(float speed, bool cut, Action<float, Vector3> look)
        {
            RunRecorder rec = new RunRecorder { AutoStartOnLeavingRadius = false };
            Vector3 p = new Vector3(100f, 40f, -200f), body = p, v = Vector3.zero;
            rec.BodySource = delegate(out Vector3 at) { at = body; return true; };
            rec.Arm(p, "a");
            rec.ForceStart(p);
            float physics = 0f, t = 0f;
            for (int i = 0; t < 4f; i++)
            {
                float dt = i % 5 == 0 ? 0.013f : 0.007f;
                t += dt;
                if (cut && t > 3f) { p = new Vector3(500f, 40f, 0f); body = p; v = Vector3.zero; cut = false; }
                for (; physics < t; physics += 1f / 60f) if (t < 2f) p.x += speed / 60f;
                rec.Tick(p, speed, dt);
                body.x = Damp(body.x, p.x, ref v.x, dt);
                rec.BodyNow();
                look(rec.Elapsed, body);
            }
            return rec.Finish();
        }

        private static Attempt Saved(Attempt a) { return AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n')); }

        [Theory]
        [InlineData(2.6f, 0.1f)]
        [InlineData(13.5f, 0.6f)]
        public void TheReplaysBodyIsWhereTheRunDrewIt(float speed, float was)
        {
            var frames = new System.Collections.Generic.List<Tuple<float, Vector3>>();
            Attempt a = Saved(Run(speed, false, (t, at) => frames.Add(Tuple.Create(t, at))));
            float off = 0f, before = 0f;
            foreach (var f in frames)
            {
                GhostPose g;
                Assert.True(ReplayCamera.PoseAt(a, f.Item1, 0f, out g));
                if (f.Item1 < 0.05f || f.Item1 > a.Samples[a.Samples.Count - 1].T) continue;
                off = Math.Max(off, (g.Body - f.Item2).magnitude);
                before = Math.Max(before, (g.P - f.Item2).magnitude);
            }
            Assert.True(before > was, "the case itself: " + before);
            Assert.True(off < speed * 0.006f + 0.01f, "off by " + off);
        }

        [Fact]
        public void StandingStillAddsNothing()
        {
            Attempt a = Run(5f, false, (t, at) => { });
            int still = 0;
            for (int i = 0; i < a.BodyLag.Keys.Count; i++) if (a.BodyLag.Keys[i].T > 2.6f) still++;
            Assert.True(still <= 1, still + " keys while standing");
            Assert.True(a.BodyLag.At(3.5f).magnitude < 0.01f);
        }

        [Fact]
        public void AfterATeleportTheBodyIsAtTheNewPlace()
        {
            Attempt a = Saved(Run(0f, true, (t, at) => { }));
            GhostPose g;
            ReplayCamera.PoseAt(a, 3.2f, 0f, out g);
            Assert.True((g.Body - new Vector3(500f, 40f, 0f)).magnitude < 0.02f);
        }

        [Fact]
        public void AStandstillHoldsUntilItEnds()
        {
            BodyLagTrack t = new BodyLagTrack();
            for (int i = 0; i <= 10; i++) t.Add(i, Vector3.zero);
            t.Add(11f, new Vector3(1f, 0f, 0f));
            Assert.Equal(3, t.Keys.Count);
            Assert.Equal(0f, t.At(10f).x);
            Assert.Equal(0.5f, t.At(10.5f).x, 3);
            Assert.Equal(1f, t.At(50f).x);
        }

        [Fact]
        public void ARunFromBeforeIsShownAsItWas()
        {
            Attempt a = new Attempt();
            a.Samples.Add(new RunSample { T = 0f, P = new Vector3(1f, 2f, 3f) });
            a.Samples.Add(new RunSample { T = 1f, P = new Vector3(5f, 2f, 3f) });
            a.Looks.Add(new LookSample { T = 0f, Eye = 2f });
            Assert.DoesNotContain("\nbl|", AttemptFormat.Write(a));
            a = Saved(a);
            Assert.Null(a.BodyLag);
            GhostPose g;
            ReplayCamera.PoseAt(a, 0.5f, 0f, out g);
            Assert.Equal(new Vector3(3f, 2f, 3f), g.Body);
            Assert.Equal(new Vector3(3f, 4f, 3f), ReplayCamera.FirstPerson(g).Position);
        }

        [Fact]
        public void TheEyeHasTheHeightAlready()
        {
            GhostPose g = default(GhostPose);
            g.HasLook = true;
            g.Eye = 2.5f;                          // falling: the camera is 0.5 m further up
            g.Lag = new Vector3(-0.3f, 0.5f, 0.1f);
            Assert.Equal(new Vector3(-0.3f, 2.5f, 0.1f), ReplayCamera.FirstPerson(g).Position);
            GhostPose still = default(GhostPose);
            still.HasLook = true;
            still.Eye = 2f;
            Assert.Equal(ReplayCamera.FigureHeight(still), ReplayCamera.FigureHeight(g), 3);
        }

        [Fact]
        public void BrokenLinesAreSkipped()
        {
            BodyLagTrack t = new BodyLagTrack();
            foreach (string s in new[] { "bl|1|x|0|0", "bl|1|1|2", "bl|NaN|1|2|3", "bl|2|1|2|3", "bl|1|9|9|9" }) t.Read(s.Split('|'));
            Assert.Equal(1, t.Keys.Count);
            Assert.Equal(new Vector3(1f, 2f, 3f), t.At(0f));
        }
    }
}
