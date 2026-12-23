using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // A gamepad's steps in the overlay's menus (T-0700).
    public class PadNavTests
    {
        private static PadKey At(PadNav n, float t, bool up = false, bool down = false, bool a = false, bool b = false, bool fresh = false)
        {
            n.Frame(up, down, a, b, t, fresh);
            return n.Take();
        }

        [Fact]
        public void DownStepsAtOnceThenRepeatsWhileHeld()
        {
            PadNav n = new PadNav();
            At(n, 0f, fresh: true);
            Assert.Equal(PadKey.Down, At(n, 0.02f, down: true));
            Assert.Equal(PadKey.None, At(n, 0.3f, down: true));
            Assert.Equal(PadKey.Down, At(n, 0.43f, down: true));
            Assert.Equal(PadKey.None, At(n, 0.5f, down: true));
            Assert.Equal(PadKey.Down, At(n, 0.54f, down: true));
            Assert.Equal(PadKey.None, At(n, 0.6f));
            Assert.Equal(PadKey.Up, At(n, 0.62f, up: true));
            Assert.Equal(PadKey.None, At(n, 5f, up: true, down: true));   // both: neither
        }

        [Fact]
        public void AAndBActOncePerPress()
        {
            PadNav n = new PadNav();
            At(n, 0f, fresh: true);
            Assert.Equal(PadKey.Accept, At(n, 0.1f, a: true));
            Assert.Equal(PadKey.None, At(n, 5f, a: true));
            At(n, 5.1f);
            Assert.Equal(PadKey.Accept, At(n, 5.2f, a: true));
            Assert.Equal(PadKey.Back, At(n, 5.3f, a: true, b: true));
        }

        [Fact]
        public void WhatWasHeldWhenTheMenuOpenedDoesNotCount()
        {
            PadNav n = new PadNav();
            Assert.Equal(PadKey.None, At(n, 0f, down: true, a: true, fresh: true));
            Assert.Equal(PadKey.None, At(n, 9f, down: true, a: true));
            At(n, 9.1f);
            Assert.Equal(PadKey.Accept, At(n, 9.2f, a: true));
        }

        [Fact]
        public void AStepIsTakenOnce()
        {
            PadNav n = new PadNav();
            n.Frame(false, false, false, false, 0f, true);
            n.Frame(false, false, true, false, 0.1f, false);
            Assert.Equal(PadKey.Accept, n.Peek);
            Assert.Equal(PadKey.Accept, n.Take());
            Assert.Equal(PadKey.None, n.Take());
        }
    }
}
