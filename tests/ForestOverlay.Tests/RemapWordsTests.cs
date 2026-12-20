using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-1007 (author QA 2026-12-19 #19): KEY REMAPS lists plain words, finds use / interact, leaves out menus and chat.
    public class RemapWordsTests
    {
        [Fact]
        public void AxisSidesReadAsMoves_NotTheGameName()
        {
            Assert.Equal("Move left", RemapWords.Row("Horizontal", true, true, "Left"));
            Assert.Equal("Move right", RemapWords.Row("Horizontal", true, false, "Right"));
            Assert.Equal("Move forward", RemapWords.Row("Vertical", true, false, "Forward"));
            Assert.Equal("Move back", RemapWords.Row("Vertical", true, true, "Back"));
        }

        [Fact]
        public void TakeIsFoundByUseAndInteract()
        {
            Assert.Equal("Take / use", RemapWords.Row("Take", false, false, "Take"));
            string s = RemapWords.Search("Take", false, false, "Take");
            Assert.Contains("interact", s);
            Assert.Contains("use", s);
            Assert.Equal(s, s.ToLowerInvariant());
        }

        [Theory]
        [InlineData("Fire1", "mouse")]
        [InlineData("Fire1", "click")]
        [InlineData("AltFire", "click")]
        [InlineData("Equip", "mouse")]
        [InlineData("Combine", "right button")]
        [InlineData("Mouse X", "mouse")]
        public void MouseWordsFindTheDefaultMouseActions(string name, string word)
        {
            Assert.Contains(word, RemapWords.Search(name, false, false, name));
        }

        [Fact]
        public void AKeyActionIsNotFoundByMouse_AndTheRowKeepsItsWords()
        {
            Assert.DoesNotContain("mouse", RemapWords.Search("Jump", false, false, "Jump"));
            Assert.Equal("Fire1", RemapWords.Row("Fire1", false, false, "Fire1"));
        }

        [Fact]
        public void TheWaitingLineNamesKeyMouseAndWheel()
        {
            Assert.Equal("PRESS A KEY, MOUSE BUTTON OR WHEEL", RemapWords.WaitingText);
        }

        [Fact]
        public void AnActionWithNoRowKeepsTheGameLabel()
        {
            Assert.Equal("Jump", RemapWords.Row("Jump", false, false, "Jump"));
            Assert.Equal("Crouch", RemapWords.Row("Crouch", false, false, null));
            Assert.Contains("jump", RemapWords.Search("Jump", false, false, "Jump"));
        }

        [Fact]
        public void MenusChatAndChaptersAreLeftOut()
        {
            Assert.True(RemapWords.Hidden(1, "Previous page"));
            Assert.True(RemapWords.Hidden(7, "Chat"));
            Assert.True(RemapWords.Hidden(4, "Next Chapter"));
            Assert.False(RemapWords.Hidden(6, "Jump"));
            Assert.False(RemapWords.Hidden(-1, "Jump"));   // category unread: kept
        }
    }
}
