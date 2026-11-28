using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The practice-setup commands' arguments and text (T-0500).
    public class BridgeSetupTests
    {
        [Theory]
        [InlineData("on", true)]
        [InlineData("OFF", false)]
        [InlineData("true", true)]
        [InlineData("no", false)]
        [InlineData("1", true)]
        [InlineData(" 0 ", false)]
        public void Switch_Parses(string text, bool expected)
        {
            bool v;
            Assert.True(BridgeSetup.TryParseSwitch(text, out v));
            Assert.Equal(expected, v);
        }

        [Fact]
        public void Switch_RejectsJunk()
        {
            bool v;
            Assert.False(BridgeSetup.TryParseSwitch("maybe", out v));
            Assert.False(BridgeSetup.TryParseSwitch("", out v));
            Assert.False(BridgeSetup.TryParseSwitch(null, out v));
        }

        [Fact]
        public void SpotName_JoinsTrimsAndCaps()
        {
            Assert.Equal("my test spot", BridgeSetup.SpotName(new List<string> { "my", "test", "spot" }));
            Assert.Equal("", BridgeSetup.SpotName(new List<string>()));
            Assert.Equal(BridgeSetup.MaxSpotName, BridgeSetup.SpotName(new List<string> { new string('x', 200) }).Length);
        }

        [Fact]
        public void MatchName_ExactThenPrefixThenSubstring()
        {
            List<string> ids = new List<string> { "practice", "practicerun", "map" };
            List<string> titles = new List<string> { "Practice", "Runs", "Map" };
            Assert.Equal(0, BridgeSetup.MatchName(ids, titles, "practice"));   // exact beats the longer id
            Assert.Equal(1, BridgeSetup.MatchName(ids, titles, "run"));        // prefix of a title
            Assert.Equal(2, BridgeSetup.MatchName(ids, titles, "ap"));         // substring
            Assert.Equal(-1, BridgeSetup.MatchName(ids, titles, "pr"));        // two prefixes
            Assert.Equal(-1, BridgeSetup.MatchName(ids, titles, "nothing"));
            Assert.Equal(-1, BridgeSetup.MatchName(ids, titles, " "));
        }

        [Fact]
        public void SwitchAnswer_NamesTheValueBefore()
        {
            Assert.Equal("uploads on -> off", BridgeSetup.SwitchAnswer("uploads", true, false));
            Assert.Equal("uploads off (unchanged)", BridgeSetup.SwitchAnswer("uploads", false, false));
        }

        [Fact]
        public void GoldsText_ListsPbSumAttemptsAndGolds()
        {
            Segment s = new Segment();
            s.Id = "s-1"; s.Name = "Test";
            s.Start = new Trigger { Kind = TriggerKind.Zone };
            s.End = new Trigger { Kind = TriggerKind.Zone };
            s.Checkpoints.Add(new Trigger { Kind = TriggerKind.Zone });
            Attempt a = new Attempt { Completed = true, Duration = 20f, Splits = new[] { 8f } };
            SplitStats st = SplitStats.Build(new List<Attempt> { a }, 1);
            List<string> text = BridgeSetup.GoldsText(s, st, 3, 1);
            Assert.Equal("spot 's-1' 'Test'", text[0]);
            Assert.Equal("PB 20.000, sum of best 20.000", text[1]);
            Assert.Equal("attempts 3 (1 finished)", text[2]);
            Assert.StartsWith("gold 1 'Checkpoint 1' 8.000", text[3]);
            Assert.StartsWith("gold 2 'End' 12.000", text[4]);
        }

        [Fact]
        public void GoldsText_UntimedSpot_IsOneLine()
        {
            Segment s = new Segment { Id = "s-2", Name = "Plain" };
            List<string> text = BridgeSetup.GoldsText(s, null, 0, 0);
            Assert.Single(text);
            Assert.Contains("not timed", text[0]);
        }
    }
}
