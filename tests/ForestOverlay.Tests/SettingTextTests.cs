using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0958: the bridge's `setting` command - what its arguments ask for, and how a typed value reads.
    public class SettingTextTests
    {
        private static int Parse(out string id, out string value, params string[] args)
        {
            return SettingText.Parse(new List<string>(args), out id, out value);
        }

        [Fact]
        public void NoArgumentsListsEverySetting()
        {
            string id, value;
            Assert.Equal(SettingText.List, Parse(out id, out value));
            Assert.Equal("", id);
            Assert.Null(value);
            Assert.Equal(SettingText.List, SettingText.Parse(null, out id, out value));
        }

        [Fact]
        public void APrefixListsThoseSettings()
        {
            string id, value;
            Assert.Equal(SettingText.List, Parse(out id, out value, "game."));
            Assert.Equal("game.", id);
            Assert.Equal(SettingText.List, Parse(out id, out value, "views*"));
            Assert.Equal("views", id);
            Assert.True(SettingText.Listed("game.godmode", "game."));
            Assert.True(SettingText.Listed("GAME.godmode", "game."));
            Assert.False(SettingText.Listed("paint.size", "game."));
            Assert.True(SettingText.Listed("paint.size", ""));
        }

        [Fact]
        public void AnIdAloneReadsIt()
        {
            string id, value;
            Assert.Equal(SettingText.Read, Parse(out id, out value, " game.godmode "));
            Assert.Equal("game.godmode", id);
        }

        [Fact]
        public void AnIdAndWordsSetIt_TheWordsJoined()
        {
            string id, value;
            Assert.Equal(SettingText.Set, Parse(out id, out value, "game.enemies", "STAY", "DEAD"));
            Assert.Equal("game.enemies", id);
            Assert.Equal("STAY DEAD", value);
            Assert.Equal(SettingText.Bad, Parse(out id, out value, "game.enemies", " "));
        }

        [Fact]
        public void RestoreAloneIsEveryOne_AfterAnIdIsThatOne()
        {
            string id, value;
            Assert.Equal(SettingText.RestoreAll, Parse(out id, out value, "Restore"));
            Assert.Equal(SettingText.Restore, Parse(out id, out value, "paint.size", "restore"));
            Assert.Equal("paint.size", id);
        }

        [Fact]
        public void AChoiceTakesItsWordInAnyCaseOrItsPlace()
        {
            string[] words = { "RESPAWN", "STAY DEAD" };
            int i;
            Assert.True(SettingText.TryWord("stay dead", words, out i));
            Assert.Equal(1, i);
            Assert.True(SettingText.TryWord("0", words, out i));
            Assert.Equal(0, i);
            Assert.False(SettingText.TryWord("2", words, out i));
            Assert.False(SettingText.TryWord("-1", words, out i));
            Assert.False(SettingText.TryWord("maybe", words, out i));
            Assert.False(SettingText.TryWord(null, words, out i));
        }

        [Fact]
        public void AStepperTakesUpOrDown()
        {
            int s;
            Assert.True(SettingText.TryStep("UP", out s)); Assert.Equal(1, s);
            Assert.True(SettingText.TryStep("+", out s)); Assert.Equal(1, s);
            Assert.True(SettingText.TryStep("down", out s)); Assert.Equal(-1, s);
            Assert.True(SettingText.TryStep("-1", out s)); Assert.Equal(-1, s);
            Assert.False(SettingText.TryStep("3", out s));
            Assert.False(SettingText.TryStep(null, out s));
        }

        [Fact]
        public void AnActionTakesClick()
        {
            Assert.True(SettingText.IsClick(" Click "));
            Assert.True(SettingText.IsClick("run"));
            Assert.False(SettingText.IsClick("on"));
            Assert.False(SettingText.IsClick(null));
        }
    }
}
