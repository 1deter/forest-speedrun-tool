using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The website's board of each runner's best (other runners' PBs as
    // comparisons in game). The site writes it with the same file.
    // ------------------------------------------------------------------
    public class SiteBoardTests
    {
        private static BoardEntry Entry(long id, string runner, string name, float duration, params float[] splits)
        {
            return new BoardEntry { RunId = id, RunnerId = runner, Name = name, Duration = duration, Splits = splits };
        }

        [Fact]
        public void RoundTrip_KeepsOrderNamesAndUnknownSplits()
        {
            var board = new List<BoardEntry>
            {
                Entry(12, "r-00000000000000aa", "maks | the runner", 9.25f, 4.5f, 9.25f),
                Entry(7, "r-00000000000000bb", "sx", 9.5f, float.NaN, 9.5f),
            };
            List<BoardEntry> back = SiteBoard.Parse(SiteBoard.Write(board));

            Assert.Equal(2, back.Count);
            Assert.Equal(12, back[0].RunId);
            Assert.Equal("r-00000000000000aa", back[0].RunnerId);
            Assert.Equal("maks | the runner", back[0].Name);
            Assert.Equal(9.25f, back[0].Duration, 3);
            Assert.Equal(new[] { 4.5f, 9.25f }, back[0].Splits);
            Assert.True(float.IsNaN(back[1].Splits[0]));
            Assert.Equal(9.5f, back[1].Splits[1], 3);
        }

        [Fact]
        public void Parse_RefusesWhatIsNotABoard()
        {
            Assert.Null(SiteBoard.Parse(null));
            Assert.Null(SiteBoard.Parse("{\"title\":\"Not Found\"}"));
            Assert.Null(SiteBoard.Parse("forest-board 2\npb|1|r-a|1|1|x\n"));
            Assert.Empty(SiteBoard.Parse("forest-board 1\r\n"));
            // A broken line is skipped, not fatal.
            Assert.Single(SiteBoard.Parse("forest-board 1\npb|x|r-a|1|1|bad id\npb|3|r-b|2|2|ok\n"));
        }

        [Fact]
        public void Others_LeavesOutTheRunnerAndOtherRowCounts()
        {
            var board = new List<BoardEntry>
            {
                Entry(1, "r-me", "me", 8f, 3f, 8f),
                Entry(2, "r-a", "a", 9f, 4f, 9f),
                Entry(3, "r-b", "b", 9f, 9f),   // another checkpoint count
            };
            List<BoardEntry> others = SiteBoard.Others(board, "r-me", 2);
            Assert.Single(others);
            Assert.Equal("r-a", others[0].RunnerId);
        }

        private static Attempt Run(float duration, params float[] splits)
        {
            return new Attempt { Duration = duration, Splits = splits, Completed = true };
        }

        [Fact]
        public void Own_IsTheAskersRow_OrNull()
        {
            var board = new List<BoardEntry> { Entry(2, "r-a", "a", 6.77f, 6.77f), Entry(1, "r-me", "me", 7.93f, 7.93f) };
            Assert.Equal(1, SiteBoard.Own(board, "r-me").RunId);
            Assert.Null(SiteBoard.Own(board, "r-other"));
            Assert.Null(SiteBoard.Own(board, ""));
            Assert.Null(SiteBoard.Own(null, "r-me"));
        }

        // T-1320, the author's case: nothing saved on this PC, 7.93 on the website, a 41.632 finish.
        [Fact]
        public void ApplyOwn_NothingSavedHere_TheWebsitesBestIsThePb()
        {
            SplitStats st = SplitStats.Build(new List<Attempt>(), 0);
            Assert.True(SiteBoard.ApplyOwn(st, Entry(1, "r-me", "me", 7.93f, 7.93f)));
            RunResult r = RunResults.Build(st, st.PbSplits, true, "Personal best", new[] { 41.632f }, new[] { "End" }, 3, 3);
            Assert.False(r.NewPb);
            Assert.False(r.FirstFinish);
            Assert.Equal(7.93f, r.PreviousPb);
            Assert.Equal("7.930", r.BestPossible);
            Assert.False(RunResults.BeatsPb(41.632f, st.Pb));
            Assert.True(RunResults.BeatsPb(7.5f, st.Pb));
            Assert.Equal(0, st.Completed);   // the attempts stay this PC's
        }

        [Fact]
        public void ApplyOwn_FasterRunSavedHere_KeepsThePb_TakesTheGolds()
        {
            SplitStats st = SplitStats.Build(new List<Attempt> { Run(8f, 5f) }, 1);
            Assert.True(SiteBoard.ApplyOwn(st, Entry(1, "r-me", "me", 9f, 4f, 9f)));
            Assert.Equal(8f, st.Pb);
            Assert.Equal(new[] { 5f, 8f }, st.PbSplits);
            Assert.Equal(new[] { 4f, 3f }, st.BestSegments);
            Assert.Equal(7f, st.SumOfBest);
            Assert.Equal(1, st.Version);
            Assert.False(SiteBoard.ApplyOwn(st, Entry(1, "r-me", "me", 9f, 4f, 9f)));   // again: nothing new
            Assert.Equal(1, st.Version);
        }

        [Fact]
        public void ApplyOwn_NoRow_OtherCheckpointCount_UnknownSplits()
        {
            SplitStats st = SplitStats.Build(new List<Attempt>(), 1);
            Assert.False(SiteBoard.ApplyOwn(st, null));
            Assert.False(SiteBoard.ApplyOwn(null, Entry(1, "r-me", "me", 9f, 9f)));
            // the end alone counts: no segment is made up from it
            Assert.True(SiteBoard.ApplyOwn(st, Entry(1, "r-me", "me", 9f, 9f)));
            Assert.Equal(9f, st.Pb);
            Assert.True(float.IsNaN(st.PbSplits[0]));
            Assert.True(float.IsNaN(st.BestSegments[1]));
        }

        [Fact]
        public void OwnIsFaster_ToTheMillisecond()
        {
            BoardEntry own = Entry(1, "r-me", "me", 7.93f, 7.93f);
            Assert.True(SiteBoard.OwnIsFaster(own, float.NaN));
            Assert.True(SiteBoard.OwnIsFaster(own, 7.94f));
            Assert.False(SiteBoard.OwnIsFaster(own, 7.9302f));   // the same run, saved here to more places
            Assert.False(SiteBoard.OwnIsFaster(own, 7.5f));
            Assert.False(SiteBoard.OwnIsFaster(null, float.NaN));
        }

        [Fact]
        public void Url_EscapesIdAndRoute()
        {
            Assert.Equal("https://x.test/api/spots/s-1/ab%2Bc%3D/board.txt", SiteBoard.Url("https://x.test/", "s-1", "ab+c="));
            Assert.Equal("https://x.test/api/spots/s-1/ab/board.txt?runner=r-1", SiteBoard.Url("https://x.test/", "s-1", "ab", "r-1"));
            Assert.Equal("https://x.test/api/runs/42/file?packed=1", SiteBoard.RunFileUrl("https://x.test", 42));
        }
    }
}
