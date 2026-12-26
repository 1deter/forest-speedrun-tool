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
            // the mouse words are searched only; the row's own words are its Table words (I-1557: Attack, not FIRE1)
            Assert.Equal("Attack", RemapWords.Row("Fire1", false, false, "Fire1"));
            Assert.Equal("Equip", RemapWords.Row("Equip", false, false, "Equip"));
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

        // I-1557: the list showed FIRE1, ALTFIRE, MOUSE_X + / -, MOUSE_Y + / -
        [Fact]
        public void TheMouseAndAttackActionsHavePlainWords()
        {
            Assert.Equal("Attack", RemapWords.Row("Fire1", false, false, "Fire1"));
            Assert.Equal("Block / alt fire", RemapWords.Row("AltFire", false, false, "AltFire"));
            Assert.Equal("Look right", RemapWords.Row("Mouse X", true, false, "Mouse_X +"));
            Assert.Equal("Look left", RemapWords.Row("Mouse X", true, true, "Mouse_X -"));
            Assert.Equal("Look up", RemapWords.Row("Mouse Y", true, false, "Mouse_Y +"));
            Assert.Equal("Look down", RemapWords.Row("Mouse Y", true, true, "Mouse_Y -"));
            Assert.Contains("fire1", RemapWords.Search("Fire1", false, false, "Fire1"));
            Assert.Contains("mouse click left button", RemapWords.Search("Fire1", false, false, "Fire1"));
        }
    }
}
