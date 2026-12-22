using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // The ghost as the player's own model (T-0979): the speed floats of a
    // run with no recorded animation, and its fade beside the runner.
    public class GhostBodyTests
    {
        private static Attempt Path(Vector3 velocity, int n)
        {
            Attempt a = new Attempt();
            for (int i = 0; i < n; i++)
            {
                RunSample s;
                s.T = i / 30f; s.P = velocity * s.T; s.Speed = 0f;
                a.Samples.Add(s);
            }
            a.Duration = (n - 1) / 30f;
            return a;
        }

        [Fact]
        public void GaitReadsTheGamesSpeeds()
        {
            float overall, forward, side;
            Attempt a = Path(new Vector3(6.4f, 0f, 0f), 60);          // walking east
            GhostBody.Gait(a, 1f, 90f, out overall, out forward, out side);
            Assert.Equal(1.12f, overall, 2);
            Assert.Equal(1.12f, forward, 2);
            Assert.Equal(0f, side, 2);
            GhostBody.Gait(a, 1f, -90f, out overall, out forward, out side);   // backwards
            Assert.Equal(1.12f, overall, 2);
            Assert.Equal(-1.12f, forward, 2);
            GhostBody.Gait(a, 1f, 0f, out overall, out forward, out side);     // facing north: to its right
            Assert.Equal(0f, forward, 2);
            Assert.Equal(1.12f, side, 2);
        }

        [Fact]
        public void GaitStandsStillFallingAndAtTheEnds()
        {
            float overall, forward, side;
            GhostBody.Gait(Path(new Vector3(0f, -20f, 0f), 60), 1f, 0f, out overall, out forward, out side);
            Assert.Equal(0f, overall, 3);
            GhostBody.Gait(Path(new Vector3(6.4f, 0f, 0f), 60), 0f, 90f, out overall, out forward, out side);
            Assert.Equal(1.12f, overall, 2);   // half a window is still a speed
            GhostBody.Gait(Path(new Vector3(6.4f, 0f, 0f), 60), 50f, 90f, out overall, out forward, out side);
            Assert.Equal(0f, overall, 3);
            GhostBody.Gait(null, 1f, 0f, out overall, out forward, out side);
            Assert.Equal(0f, overall, 3);
        }

        [Fact]
        public void GaitIsCappedAcrossATeleport()
        {
            float overall, forward, side;
            GhostBody.Gait(Path(new Vector3(500f, 0f, 0f), 60), 1f, 90f, out overall, out forward, out side);
            Assert.Equal(GhostBody.MaxGait, overall, 3);
            Assert.Equal(GhostBody.MaxGait, forward, 3);
        }

        [Fact]
        public void TheGhostIsGoneFromInsideItAndWholeFromAfar()
        {
            Assert.Equal(0f, GhostBody.NearFade(Vector3.zero));
            Assert.Equal(0f, GhostBody.NearFade(new Vector3(0f, 1.96f, 0f)));   // a run's start: the runner's eye in the ghost
            Assert.Equal(1f, GhostBody.NearFade(new Vector3(GhostBody.NearWhole, 0f, 0f)));
            Assert.Equal(1f, GhostBody.NearFade(new Vector3(0f, 30f, 0f)));     // far below
            float mid = GhostBody.NearFade(new Vector3(0f, 0f, (GhostBody.NearGone + GhostBody.NearWhole) * 0.5f));
            Assert.InRange(mid, 0.49f, 0.51f);
        }
    }
}
