using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class HudGateTests
    {
        // loading is Game/GameLoading.Now: true on a loading screen AND on
        // the whole title screen (Scene.FinishGameLoad is false there).
        [Theory]
        [InlineData(false, false, false)]
        [InlineData(true, false, true)]
        [InlineData(false, true, true)]
        [InlineData(true, true, true)]
        public void HiddenWhileLoadingOrCovered(bool loading, bool cover, bool hidden)
        {
            Assert.Equal(hidden, HudGate.WorldHidden(loading, cover, false));
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public void TheHudEditorShowsTheHudItEdits(bool loading, bool cover)
        {
            Assert.False(HudGate.WorldHidden(loading, cover, true));
        }

        [Fact]
        public void TheTitleLineOnlyStandsInForAHiddenHud()
        {
            Assert.True(HudGate.TitleLine(true, true));
            Assert.False(HudGate.TitleLine(false, true));    // the world, or the HUD editor: the HUD's own title line
            Assert.False(HudGate.TitleLine(true, false));    // the overlay is switched off
        }
    }
}
