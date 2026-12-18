using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class OptionsBackTests
    {
        [Fact]
        public void TheClickIsDoneOnlyWhenTheMainPageIsBack()
        {
            Assert.Equal(OptionsBackStep.Done, OptionsBack.Decide(true, true, 0));
            Assert.Equal(OptionsBackStep.Done, OptionsBack.Decide(true, true, 4));
        }

        [Fact]
        public void ANoEffectClickWaitsThenFallsBack()
        {
            Assert.Equal(OptionsBackStep.Wait, OptionsBack.Decide(true, false, 0));
            Assert.Equal(OptionsBackStep.Wait, OptionsBack.Decide(true, false, OptionsBack.Wait - 1));
            Assert.Equal(OptionsBackStep.Fallback, OptionsBack.Decide(true, false, OptionsBack.Wait));
        }

        [Fact]
        public void NoClickFallsBackAtOnce()
        {
            Assert.Equal(OptionsBackStep.Fallback, OptionsBack.Decide(false, false, 0));
            Assert.Equal(OptionsBackStep.Fallback, OptionsBack.Decide(false, true, 0));
        }
    }
}
