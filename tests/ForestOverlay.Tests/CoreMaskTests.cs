using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0797: the opt-in core limit keeps the first four physical cores,
    // one logical processor each - the 0x55 measured on the author's CPU.
    public class CoreMaskTests
    {
        // 8 cores with SMT: core n = logical 2n and 2n+1 (the 7800X3D's layout).
        private static readonly ulong[] EightSmt = { 0x3, 0xC, 0x30, 0xC0, 0x300, 0xC00, 0x3000, 0xC000 };

        [Fact]
        public void EightCoresWithSiblingsGiveTheMeasuredMask()
        {
            Assert.Equal(0x55UL, CoreMask.Pick(EightSmt, 0xFFFF, 4));
        }

        [Fact]
        public void CoresWithoutSmtTakeOneEach()
        {
            ulong[] six = { 0x1, 0x2, 0x4, 0x8, 0x10, 0x20 };
            Assert.Equal(0xFUL, CoreMask.Pick(six, 0x3F, 4));
        }

        [Fact]
        public void FourCoresOrFewerHaveNothingToLimit()
        {
            ulong[] four = { 0x3, 0xC, 0x30, 0xC0 };
            Assert.Equal(0UL, CoreMask.Pick(four, 0xFF, 4));
            Assert.Equal(0UL, CoreMask.Pick(new ulong[] { 0x1, 0x2 }, 0x3, 4));
        }

        [Fact]
        public void OnlyCoresTheProcessMayUseCount()
        {
            // started already held to cores 2-7, the upper sibling of each
            Assert.Equal(0xAA0UL, CoreMask.Pick(EightSmt, 0xAAA0, 4));
            Assert.Equal(6, CoreMask.Usable(EightSmt, 0xAAA0));
            Assert.Equal(0UL, CoreMask.Pick(EightSmt, 0x00AA, 4));   // 4 usable: nothing to take away
        }

        [Fact]
        public void NoCoresOrNoWantIsNothing()
        {
            Assert.Equal(0UL, CoreMask.Pick(null, 0xFFFF, 4));
            Assert.Equal(0UL, CoreMask.Pick(EightSmt, 0xFFFF, 0));
            Assert.Equal(0, CoreMask.Usable(null, 0xFFFF));
        }
    }
}
