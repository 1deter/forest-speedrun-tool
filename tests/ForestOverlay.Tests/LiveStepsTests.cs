using ForestOverlay.BridgeMcp;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The live session's steps panel (T-0499): what deter sends is parsed
    // into steps with answer buttons; what the runner answers goes back as
    // a reply line.
    public class LiveStepsTests
    {
        [Fact]
        public void SetParsesStepsAndDefaultButtons()
        {
            LiveSteps s = new LiveSteps();
            string why;
            Assert.True(s.Set("Walk to the cave | Open the map", out why));
            Assert.Equal(2, s.Count);
            Assert.Equal("Walk to the cave", s[0].Text);
            Assert.Equal(new[] { "Done", "Can't", "Help" }, s[1].Buttons);
            Assert.Equal(0, s.Current);
        }

        [Fact]
        public void SetReadsCustomButtonsAndCapsThem()
        {
            LiveSteps s = new LiveSteps();
            string why;
            Assert.True(s.Set("Pick one ~ Yes, No ,,Not sure", out why));
            Assert.Equal("Pick one", s[0].Text);
            Assert.Equal(new[] { "Yes", "No", "Not sure" }, s[0].Buttons);
        }

        [Theory]
        [InlineData("Press ~ to open the console")]
        [InlineData("Press ~")]
        [InlineData("Press ~ then say what you see")]
        [InlineData("Pick ~ A,B,C,D,E")]
        public void ATildeInTheTextIsTextNotAButtonList(string item)
        {
            LiveSteps s = new LiveSteps();
            string why;
            Assert.True(s.Set(item + " | next", out why));
            Assert.Equal(item, s[0].Text);
            Assert.Equal(new[] { "Done", "Can't", "Help" }, s[0].Buttons);
        }

        [Fact]
        public void OnlyTheTrailingListIsCut()
        {
            LiveSteps s = new LiveSteps();
            string why;
            Assert.True(s.Set("Press ~ and look ~ Done,Can't", out why));
            Assert.Equal("Press ~ and look", s[0].Text);
            Assert.Equal(new[] { "Done", "Can't" }, s[0].Buttons);
        }

        [Fact]
        public void SetRefusesAnEmptyListAndKeepsTheOldOne()
        {
            LiveSteps s = new LiveSteps();
            string why;
            s.Set("one", out why);
            Assert.False(s.Set(" |  | ", out why));
            Assert.NotNull(why);
            Assert.Equal(1, s.Count);
        }

        [Fact]
        public void DoneAdvancesOtherAnswersStay()
        {
            LiveSteps s = new LiveSteps();
            string why;
            s.Set("a | b", out why);
            Assert.Equal("reply step 1 \"a\": Help", s.Answer("Help"));
            Assert.Equal(0, s.Current);
            Assert.Equal("reply step 1 \"a\": Done", s.Answer("Done"));
            Assert.Equal(1, s.Current);
            s.Answer("Done");
            Assert.Equal(1, s.Current);   // the last step stays
        }

        [Fact]
        public void SetCurrentChecksTheRange()
        {
            LiveSteps s = new LiveSteps();
            string why;
            s.Set("a | b", out why);
            Assert.False(s.SetCurrent(0));
            Assert.False(s.SetCurrent(3));
            Assert.True(s.SetCurrent(2));
            Assert.Equal(1, s.Current);
        }

        [Fact]
        public void ReplyNamesTheStepAndDropsEmptyText()
        {
            LiveSteps s = new LiveSteps();
            Assert.Equal("reply: the left box", s.Reply("the left box"));
            Assert.Null(s.Reply("  "));
            string why;
            s.Set("a | b", out why);
            s.SetCurrent(2);
            Assert.Equal("reply step 2: x y", s.Reply("x\ny"));
        }

        [Fact]
        public void TheMcpKeepsOnlyReplyLines()
        {
            string raw = "ok\nreply step 1 \"a\": Done\r\n> #3 status\nreply: the left box\nreplyish\nreply step 2: x\n";
            Assert.Equal("reply step 1 \"a\": Done\nreply: the left box\nreply step 2: x\n", BridgeText.ReplyLines(raw));
            Assert.Equal("", BridgeText.ReplyLines(null));
        }

        [Fact]
        public void VersionChangesWithEachEdit()
        {
            LiveSteps s = new LiveSteps();
            string why;
            int v = s.Version;
            s.Set("a | b", out why);
            Assert.NotEqual(v, s.Version);
            v = s.Version;
            s.SetCurrent(2);
            Assert.NotEqual(v, s.Version);
        }
    }
}
