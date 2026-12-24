using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // The replay's runner in the bushes (Data/BushWalk, T-2153).
    public class BushWalkTests
    {
        private static Vector3 X(float x) { return new Vector3(x, 0f, 0f); }

        // Runs to x = 8 at 4 m/s, then stands.
        private static List<RunSample> Run()
        {
            List<RunSample> s = new List<RunSample>();
            for (int i = 0; i <= 200; i++) s.Add(new RunSample { T = i * 0.05f, P = X(Mathf.Min(8f, i * 0.2f)) });
            return s;
        }

        private static BushWalk In(float t, Vector3 p)
        {
            BushWalk w = new BushWalk();
            w.Reset(0f);
            Assert.Equal(BushWalk.Step.Leave, w.Next(t, p, 0f, 0f));
            Assert.Equal(BushWalk.Step.Stand, w.Next(t, p, 0.02f, 0.02f));
            Assert.Equal(BushWalk.Step.Stand, w.Next(t, p, 0.3f, 0.3f));
            Assert.Equal(BushWalk.Step.Enter, w.Next(t, p, 0.5f, 0.5f));
            Assert.Equal(BushWalk.Step.Follow, w.Next(t, p, 0.52f, 0.52f));
            return w;
        }

        [Fact]
        public void AWalkIsFollowed()
        {
            BushWalk w = In(1f, X(4f));
            for (int i = 1; i < 50; i++) Assert.Equal(BushWalk.Step.Follow, w.Next(1f + i * 0.02f, X(4f + i * 0.1f), 0.52f + i * 0.02f, 0.52f + i * 0.02f));
        }

        [Theory]
        [InlineData(0.5f, 4f)]    // back
        [InlineData(5f, 4f)]      // far on in time
        [InlineData(1.02f, 9f)]   // far off
        public void AJumpLeavesFirstForAStepOfThePhysics(float t, float x)
        {
            BushWalk w = In(1f, X(4f));
            Assert.Equal(BushWalk.Step.Leave, w.Next(t, X(x), 0.54f, 0.54f));
            Assert.Equal(BushWalk.Step.Leave, w.Next(t, X(x), 0.55f, 0.54f));   // paused or between two steps: it waits
            Assert.Equal(BushWalk.Step.Stand, w.Next(t, X(x), 0.57f, 0.56f));
            Assert.Equal(BushWalk.Step.Enter, w.Next(t, X(x), 1f, 1f));
        }

        [Fact]
        public void AJumpWhileItWaitsBeginsTheWaitAnew()
        {
            BushWalk w = In(1f, X(4f));
            w.Next(0.5f, X(2f), 1f, 1f);
            Assert.Equal(BushWalk.Step.Stand, w.Next(0.5f, X(2f), 1.02f, 1.02f));
            w.Next(3f, X(8f), 1.4f, 1.4f);
            Assert.Equal(BushWalk.Step.Stand, w.Next(3f, X(8f), 1.45f, 1.45f));
            Assert.Equal(BushWalk.Step.Stand, w.Next(3f, X(8f), 1.7f, 1.7f));
            Assert.Equal(BushWalk.Step.Enter, w.Next(3f, X(8f), 1.9f, 1.9f));
        }

        [Fact]
        public void OneWhoStandsCameInAsTheyRan()
        {
            Vector3 way;
            float speed;
            Assert.True(BushWalk.CameIn(Run(), 9f, out way, out speed));
            Assert.Equal(1f, way.x, 3);
            Assert.Equal(0.5f, speed, 2);   // 4 of 8 m/s
        }

        [Fact]
        public void OneWhoNeverMovedCameFromNowhere()
        {
            List<RunSample> s = new List<RunSample> { new RunSample { T = 0f, P = X(1f) }, new RunSample { T = 9f, P = X(1f) } };
            Vector3 way;
            float speed;
            Assert.False(BushWalk.CameIn(s, 9f, out way, out speed));
            Assert.Equal(0f, speed);
        }
    }
}
