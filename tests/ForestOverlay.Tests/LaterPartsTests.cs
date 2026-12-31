using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The figure's set-up put off by a finish (T-2205).
    public class LaterPartsTests
    {
        [Fact]
        public void EveryPartComesOnceInOrder()
        {
            LaterParts p = new LaterParts();
            Assert.False(p.Left);
            Assert.Equal(-1, p.Take());
            p.Begin(3);
            List<int> got = new List<int>();
            while (p.Left) got.Add(p.Take());
            Assert.Equal(new[] { 0, 1, 2 }, got);
            Assert.Equal(-1, p.Take());
        }

        [Fact]
        public void APartNotDoneComesAgainBeforeTheNext()   // the clothes, in pieces (I-1698)
        {
            LaterParts p = new LaterParts();
            p.Again();
            Assert.Equal(-1, p.Take());
            p.Begin(2);
            Assert.Equal(0, p.Take());
            Assert.Equal(1, p.Take());
            Assert.False(p.Left);
            p.Again();
            Assert.True(p.Left);
            Assert.Equal(1, p.Take());
            Assert.False(p.Left);
        }

        [Fact]
        public void ANewComparisonBeginsAnew_AndDropLeavesNothing()
        {
            LaterParts p = new LaterParts();
            p.Begin(5);
            p.Take(); p.Take();
            p.Begin(2);
            Assert.Equal(0, p.Take());
            p.Drop();
            Assert.False(p.Left);
        }

        [Fact]
        public void AFinishPutsItOff_ARestartEndsTheWait()
        {
            LaterParts p = new LaterParts();
            Assert.True(p.Due(10f));                 // no finish: at once
            p.Wait(10f);
            Assert.True(p.Waits);
            Assert.False(p.Due(10f));
            Assert.False(p.Due(10f + LaterParts.After - 0.01f));
            Assert.True(p.Due(10f + LaterParts.After));
            p.Wait(20f);
            p.Now();
            Assert.False(p.Waits);
            Assert.True(p.Due(20f));
        }
    }
}
