using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // The ghost as the player's own model (T-0979): the speed floats of a
    // run with no recorded animation, and its fade beside the runner.
    public class GhostBodyTests
    {
        // T-1149: the run lines at the feet stay over beach sand the feet sank into.
        [Theory]
        [InlineData(12.35f, 10f, 12.35f)]          // feet on the ground: as recorded
        [InlineData(12.11f, 10f, 12.35f)]          // sunk 0.24 m (the beach): raised so the line is 0.12 over the sand
        [InlineData(11.86f, 10f, 12.35f)]          // sunk 0.49 m: still raised (SinkMax 0.5)
        [InlineData(5f, 10f, 5f)]                  // terrain far over the feet: a cave under the island
        [InlineData(20f, 10f, 20f)]                // feet over the terrain: a building, a ledge
        public void ALineIsKeptOverTheSandTheFeetSankInto(float centre, float ground, float want)
        {
            Assert.Equal(want, GhostBody.OverGround(centre, ground), 3);
            Assert.Equal(centre, GhostBody.OverGround(centre, float.NaN), 3);   // no terrain known
        }

        [Fact]
        public void ALineBufferRaisesSunkPointsWhenItKeepsThem()
        {
            LineBuffer b = new LineBuffer();
            b.Ground = p => 10f;
            b.Append(new Vector3(0f, 12.11f, 0f), 0f);
            b.Append(new Vector3(5f, 13f, 0f), 1f);
            Assert.Equal(12.35f, b.Points[0].y, 3);
            Assert.Equal(13f, b.Points[1].y, 3);
            LineBuffer plain = new LineBuffer();
            plain.Append(new Vector3(0f, 12.11f, 0f), 0f);
            Assert.Equal(12.11f, plain.Points[0].y, 3);   // no ground: as recorded
        }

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
            foreach (bool was in new[] { true, false })
            {
                Assert.False(GhostBody.NearShown(was, Vector3.zero));
                Assert.False(GhostBody.NearShown(was, new Vector3(0f, 1.96f, 0f)));   // a run's start: the runner's eye in the ghost
                Assert.True(GhostBody.NearShown(was, new Vector3(GhostBody.NearWhole + 0.1f, 0f, 0f)));
                Assert.True(GhostBody.NearShown(was, new Vector3(0f, 30f, 0f)));      // far below
            }
            // Between the two it stays as it was: no flicker.
            Vector3 mid = new Vector3(0f, 0f, (GhostBody.NearGone + GhostBody.NearWhole) * 0.5f);
            Assert.True(GhostBody.NearShown(true, mid));
            Assert.False(GhostBody.NearShown(false, mid));
        }

        [Fact]
        public void LowerOpacityIsAStrongerTint()
        {
            Vector3 whole = GhostBody.Tint(1f), slider = GhostBody.Tint(0.999f), half = GhostBody.Tint(0.5f), least = GhostBody.Tint(0f);
            Assert.Equal(1f, whole.x); Assert.Equal(1f, whole.y); Assert.Equal(1f, whole.z);
            Assert.Equal(1f, slider.x);
            Assert.True(half.x < 0.7f && half.z > 1.3f);
            Assert.True(least.x < half.x && least.x > 0f && least.z > half.z);
        }
    }
}
