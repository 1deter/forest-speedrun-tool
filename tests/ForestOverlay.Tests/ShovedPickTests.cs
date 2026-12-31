using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ShovedPickTests
    {
        [Theory]
        [InlineData(new float[0], -1)]
        [InlineData(new[] { 3.4f }, 0)]
        [InlineData(new[] { 4.1f }, -1)]                // further than anything was seen pushed
        [InlineData(new[] { 4.36f, 3.42f }, 1)]         // the PC's two yellow ones: the other could not have come so far
        [InlineData(new[] { 3.9f, 0.8f, 7f }, 1)]       // hardly moved
        [InlineData(new[] { 3f, 3.5f }, -1)]            // either could be it
        [InlineData(new[] { 1f, 1.8f }, -1)]
        [InlineData(new[] { 1.8f, 1f }, -1)]
        [InlineData(new[] { 3.5f, 5f, 3f }, -1)]
        public void TheNearestOnlyWhereNoOtherCouldBeIt(float[] away, int want)
        {
            Assert.Equal(want, ShovedPick.Of(away));
        }
    }
}
