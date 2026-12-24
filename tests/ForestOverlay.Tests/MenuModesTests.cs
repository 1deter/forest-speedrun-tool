using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0579..T-0586: key names, the corner snaps.
    public class MenuModesTests
    {
        [Theory]
        [InlineData("KeypadMultiply", "Keypad *")]
        [InlineData("LeftBracket", "[")]
        [InlineData("RightBracket", "]")]
        [InlineData("Alpha1", "1")]
        [InlineData("Keypad7", "Keypad 7")]
        [InlineData("F11", "F11")]
        [InlineData("PageUp", "Page Up")]
        [InlineData("Return", "Enter")]
        [InlineData("Escape", "Esc")]
        [InlineData("Mouse0", "Left mouse")]
        [InlineData("Mouse3", "Mouse 4")]
        [InlineData("LeftControl", "Left Ctrl")]
        [InlineData("BackQuote", "`")]
        [InlineData("None", "(unbound)")]
        public void KeysReadAsARunnerSaysThem(string code, string name)
        {
            Assert.Equal(name, KeyNames.Runner(code));
        }

        [Fact]
        public void TheColumnsCornerIsKnown()
        {
            Assert.Equal(1, HudSnap.CornerAt(8f, 8f, float.NaN, float.NaN, 200f, 1920f, 8f));
            Assert.Equal(2, HudSnap.CornerAt(1920f - 200f - 8f, 8f, float.NaN, float.NaN, 200f, 1920f, 8f));
            Assert.Equal(0, HudSnap.CornerAt(400f, 8f, float.NaN, float.NaN, 200f, 1920f, 8f));
            Assert.Equal(0, HudSnap.CornerAt(8f, 300f, float.NaN, float.NaN, 200f, 1920f, 8f));
            Assert.Equal(0, HudSnap.CornerAt(12f, 8f, float.NaN, float.NaN, 200f, 1920f, 8f));
        }

        // The default place (10, 10), on screens of another size and shape than it was made at (T-1971).
        [Theory]
        [InlineData(1920, 1080, 1366, 768)]
        [InlineData(1920, 1080, 2560, 1440)]
        [InlineData(2560, 1664, 1366, 768)]
        [InlineData(1920, 1080, 1440, 1080)]
        [InlineData(1920, 1080, 3440, 1440)]
        [InlineData(1920, 1080, 5120, 1440)]
        [InlineData(1440, 1080, 3440, 1440)]
        [InlineData(1350, 1080, 1920, 1080)]
        [InlineData(1366, 768, 1920, 1080, false)]
        public void TheDefaultPlaceIsTopLeftOnAnyScreen(int rw, int rh, int sw, int sh, bool follow = true)
        {
            UiScale u = new UiScale { SizesFollow = follow };
            u.SetReference(rw, rh);
            u.Update(sw, sh);
            Assert.Equal(1, HudSnap.CornerAt(u.PosX(10f), u.PosY(10f), 10f, 10f, 200f, u.VW, 8f));
        }
    }
}
