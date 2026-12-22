using System;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // The replay's player view: the wheel goes from first to third person and back; in third person (author, 2026-12-22): the ghost moves the camera, only the viewer turns or zooms it.
    public class OrbitViewTests
    {
        private static GhostPose Ghost(float x, float y, float z, float yaw)
        {
            GhostPose g = default(GhostPose);
            g.P = new Vector3(x, y, z);
            g.Yaw = yaw;
            return g;
        }

        [Fact]
        public void OpensBehindTheRunner_WithTheWholeBodyInView()
        {
            GhostPose g = Ghost(10f, 5f, 10f, 90f);
            CamPose c = new OrbitView().Around(g);
            Assert.True(c.Position.x < g.P.x - 3f);
            Assert.True(c.Position.y > g.P.y + 1f);
            Assert.Equal(g.P.z, c.Position.z, 3);
            Assert.Equal(90f, c.Yaw, 2);
            for (int s = -1; s <= 1; s += 2)   // T-0979: head and feet within 30 degrees of the middle
            {
                float pitch = 0f, yaw = 0f;
                ReplayCamera.LookAt(c.Position, g.P + new Vector3(0f, s * GhostBody.FeetBelow, 0f), ref pitch, ref yaw);
                Assert.InRange(pitch - c.Pitch, -29f, 29f);
            }
        }

        [Fact]
        public void TheRunnerTurningOrMovingNeverTurnsOrZoomsIt()
        {
            OrbitView o = new OrbitView();
            GhostPose a = Ghost(0f, 0f, 0f, 0f), b = Ghost(300f, -20f, 50f, 170f);
            CamPose first = o.Around(a), then = o.Around(b);
            Assert.Equal(first.Yaw, then.Yaw);
            Assert.Equal(first.Pitch, then.Pitch);
            Vector3 d = (then.Position - b.P) - (first.Position - a.P);   // the same place around them
            Assert.True(d.magnitude < 0.001f);
        }

        [Fact]
        public void TheViewerTurnsAndZoomsAroundThePlayer()
        {
            OrbitView o = new OrbitView();
            GhostPose g = Ghost(1f, 2f, 3f, 0f);
            o.Around(g);
            o.Turn(120f, -200f);
            o.Zoom(3f);
            CamPose c = o.Around(g);
            Assert.Equal(120f, c.Yaw, 3);
            Assert.Equal(89f, c.Pitch, 3);
            Vector3 centre = g.P + new Vector3(0f, OrbitView.Above, 0f);
            Assert.True(o.Distance < OrbitView.DefaultDistance);
            Assert.Equal(o.Distance, (c.Position - centre).magnitude, 3);
            Vector3 look = c.Position + ReplayCamera.Direction(c.Pitch, c.Yaw) * o.Distance;
            Assert.True((look - centre).magnitude < 0.001f);   // centred
            o.Zoom(1000f); Assert.Equal(OrbitView.MinDistance, o.Distance, 3);
            o.Zoom(-1000f); Assert.Equal(OrbitView.MaxDistance, o.Distance, 3);
        }

        [Fact]
        public void TheWheelMovesBetweenFirstAndThirdPerson()
        {
            OrbitView o = new OrbitView();
            Assert.True(o.Inside);                       // first person first
            Assert.False(o.Wheel(1f));                   // closer than the eye: nothing
            Assert.True(o.Inside);
            Assert.True(o.Wheel(-1f));                   // one notch out: the closest third person, the way he faces
            Assert.False(o.Inside);
            Assert.Equal(OrbitView.MinDistance, o.Distance);
            Assert.Equal(75f, o.Around(Ghost(0f, 0f, 0f, 75f)).Yaw, 3);
            Assert.False(o.Wheel(-2f));
            Assert.True(o.Distance > OrbitView.MinDistance);
            Assert.False(o.Wheel(9f));                   // a flick in stops at the closest
            Assert.False(o.Inside);
            Assert.Equal(OrbitView.MinDistance, o.Distance, 3);
            Assert.True(o.Wheel(1f));                    // the next notch is first person
            Assert.True(o.Inside);
        }

        [Fact]
        public void ASmallScrollAtTheBorderDoesNotFlicker()
        {
            OrbitView o = new OrbitView();
            for (int i = 0; i < 40; i++) Assert.False(o.Wheel(i % 2 == 0 ? -0.3f : 0.3f));
            Assert.True(o.Inside);
            int crossed = 0;
            for (int i = 0; i < 10; i++) if (o.Wheel(-0.1f)) crossed++;   // a touchpad's whole notch
            Assert.Equal(1, crossed);
            Assert.False(o.Inside);
        }

        [Fact]
        public void ANewReplayIsInFirstPerson()
        {
            OrbitView o = new OrbitView();
            o.Wheel(-1f); o.Around(Ghost(0f, 0f, 0f, 10f)); o.Turn(40f, 5f); o.Wheel(-2f);
            o.Forget();
            Assert.True(o.Inside);
            o.Wheel(-1f);
            Assert.Equal(-60f, o.Around(Ghost(0f, 0f, 0f, -60f)).Yaw, 3);
        }

        [Fact]
        public void TheRestartKeysAreTheOnesAReplayHoldsOff()
        {
            Assert.True(HotkeyGate.Restarts("practice.goToSpot"));
            Assert.True(HotkeyGate.Restarts("run.restartCheckpoint"));
            Assert.True(HotkeyGate.Restarts("run.startNewGame"));
            Assert.False(HotkeyGate.Restarts("run.replayCamera"));
            Assert.False(HotkeyGate.Restarts(null));
        }
    }
}
