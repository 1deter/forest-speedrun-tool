using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class RackStepTests
    {
        [Theory]
        [InlineData(-1, false, 0, 0f, RackStep.Do.ClearAll)]   // empty in the state: what hangs there was put on after it
        [InlineData(0, true, 3, 1f, RackStep.Do.ClearAll)]
        [InlineData(79, false, 0, 0.1f, RackStep.Do.Wait)]     // the old one stays until the new one hangs
        [InlineData(79, true, 0, 0.1f, RackStep.Do.Wait)]
        [InlineData(79, true, RackStep.SettleFrames, 0.2f, RackStep.Do.KeepNew)]
        [InlineData(79, false, 0, RackStep.MostSeconds, RackStep.Do.LeaveIt)]
        public void AWeaponRacksPlaceKeepsTheNewCopyOnly(int id, bool fresh, int frames, float seconds, RackStep.Do expected)
        {
            Assert.Equal(expected, RackStep.Slot(id, fresh, frames, seconds));
        }

        [Fact]
        public void OnlyAPlaceWithAnotherThingIsSwapped()
        {
            Assert.Equal(new[] { 1 }, RackStep.Swapped(new[] { 5, 5, 0, 5, -1 }, new[] { 5, 6, 6, 0, 6 }));
            Assert.Empty(RackStep.Swapped(null, new[] { 1 }));
            Assert.Empty(RackStep.Swapped(new[] { 1 }, new int[0]));
        }

        [Fact]
        public void FilledPlacesCountUpToTheFirstEmptyOne()
        {
            Assert.Equal(2, RackStep.Leading(new[] { 7, 7, 0, 7 }));
            Assert.Equal(0, RackStep.Leading(new[] { -1, 7 }));
            Assert.Equal(0, RackStep.Leading(null));
        }
    }
}
