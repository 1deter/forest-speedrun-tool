using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ZoneMarksTests
    {
        private static ZoneMarks Zone(string name, float x, params byte[] states)
        {
            ZoneMarks m = new ZoneMarks();
            m.Name = name;
            m.At.X = x; m.At.Y = 250f; m.At.Z = -1663.52f;
            m.At.Seed = 47816;
            m.At.States = states;
            return m;
        }

        [Fact]
        public void ALineReadsBackTheSame()
        {
            ZoneMarks back;
            Assert.True(ZoneMarks.TryParse(Zone("Greeble_Coins (1)", -15.08f, 255, 253, 255).Format(), out back));
            Assert.Equal("Greeble_Coins (1)", back.Name);
            Assert.Equal(47816, back.At.Seed);
            Assert.Equal(new byte[] { 255, 253, 255 }, back.At.States);
            Assert.Equal(2, back.Gone);
            Assert.Equal(0, back.GivenTo);
        }

        [Fact]
        public void ANameCannotBreakTheLineAndIsStillFound()
        {
            List<ZoneMarks> all = ZoneMarks.ParseAll(new[] { Zone("a:b;c", 1f, 255).Format() });
            Assert.Single(all);
            Assert.Same(all[0], ZoneMarks.Of(all, "a:b;c", 1f, 250f, -1663.52f));
        }

        [Fact]
        public void KnownByNameAndPlace()
        {
            List<ZoneMarks> all = new List<ZoneMarks> { Zone("Meds", 1f, 255), Zone("Coins", 1f, 253), Zone("Meds", 9f, 253) };
            Assert.Same(all[1], ZoneMarks.Of(all, "Coins", 1.004f, 250f, -1663.52f));
            Assert.Same(all[2], ZoneMarks.Of(all, "Meds", 9f, 250f, -1663.52f));
            Assert.Null(ZoneMarks.Of(all, "Coins", 9f, 250f, -1663.52f));
            Assert.Null(ZoneMarks.Of(all, "Meds", 5f, 250f, -1663.52f));
        }

        [Fact]
        public void WhatCannotBeReadIsLeftOut()
        {
            Assert.Empty(ZoneMarks.ParseAll(null));
            Assert.Single(ZoneMarks.ParseAll(new[] { "", "Meds", "Meds:1,2", "Meds:1,2,3:x:ff", "Meds:1,2,3:4:ff" }));
        }
    }
}
