using System;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // The replay's third person (author, 2026-12-22): the ghost moves the camera, only the viewer turns or zooms it.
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
        public void ANewReplayOpensBehindTheRunnerAndKeepsTheZoom()
        {
            OrbitView o = new OrbitView();
            o.Around(Ghost(0f, 0f, 0f, 10f));
            o.Turn(40f, 5f); o.Zoom(-2f);
            float zoom = o.Distance;
            o.Forget();
            Assert.Equal(-60f, o.Around(Ghost(0f, 0f, 0f, -60f)).Yaw, 3);
            Assert.Equal(zoom, o.Distance);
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
