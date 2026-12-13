using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // A run category's board as the site hands it to the Runs tab (T-0545):
    // one writer (the site) and one reader (the game) for the same text.
    // ------------------------------------------------------------------
    public class CategoryBoardTests
    {
        private static CategoryRun Run(int rank, string id, long timerMs, string name, params long[] splits)
        {
            return new CategoryRun
            {
                Rank = rank, AttemptId = id, RunnerId = "r-00000000000000aa", Name = name, TimerMs = timerMs,
                SetMs = 1765400000000, RankWhenSet = rank + 1, Verdict = "green", SplitsMs = splits,
            };
        }

        [Fact]
        public void RoundTrips_EveryField()
        {
            CategoryBoardData b = new CategoryBoardData
            {
                CategoryId = "any-normal", Difficulty = "Hard", View = CategoryBoard.Recent, Runners = 214, SuggestedSpawn = "planecrashPos14",
            };
            b.You = Run(23, "a-00000000000000aa", 1_612_345, "me", 212_400, -1, 802_300);
            b.Runs.Add(Run(1, "a-00000000000000bb", 1_500_001, "fast|runner"));   // a '|' in the name survives
            b.Runs.Add(Run(0, "a-00000000000000cc", 1_700_000, "line\nbreak"));    // a newline cannot break the format

            string text = CategoryBoard.Write(b);
            CategoryBoardData back = CategoryBoard.Parse("﻿" + text.Replace("\n", "\r\n"));
            Assert.NotNull(back);
            Assert.Equal(("any-normal", "Hard", "recent", 214, "planecrashPos14"),
                         (back.CategoryId, back.Difficulty, back.View, back.Runners, back.SuggestedSpawn));
            Assert.Equal((23, "a-00000000000000aa", 1_612_345L, 24, "green", "me"),
                         (back.You.Rank, back.You.AttemptId, back.You.TimerMs, back.You.RankWhenSet, back.You.Verdict, back.You.Name));
            Assert.Equal(new long[] { 212_400, -1, 802_300 }, back.You.SplitsMs);
            Assert.Equal(2, back.Runs.Count);
            Assert.Equal("fast|runner", back.Runs[0].Name);
            Assert.Empty(back.Runs[0].SplitsMs);
            Assert.Equal((0, "line break"), (back.Runs[1].Rank, back.Runs[1].Name));
            Assert.Equal("2025-12-10", back.Runs[0].SetDay);
            Assert.Equal(text, CategoryBoard.Write(back));
        }

        [Fact]
        public void Parse_NotABoard_Null_BadRunLinesSkipped_NoYouLine()
        {
            Assert.Null(CategoryBoard.Parse(null));
            Assert.Null(CategoryBoard.Parse("<html>502</html>"));
            Assert.Null(CategoryBoard.Parse("forest-category-board 2\nboard|x|-|top|0|-\n"));
            Assert.Null(CategoryBoard.Parse(CategoryBoard.Header + "\n"));                  // no board line
            CategoryBoardData b = CategoryBoard.Parse(CategoryBoard.Header + "\n" +
                "board|any|-|weird|-3|notamarker\n" +
                "run|1|a-1|r-1|0|0|-|green||zero time\n" +          // no time: skipped
                "run|1|a-2|r-2|12345\n" +                           // too short: skipped
                "run|x|a-3|r-3|60000|x|x|-|1;x;3|ok\n");
            Assert.NotNull(b);
            Assert.Equal(("", "top", 0, ""), (b.Difficulty, b.View, b.Runners, b.SuggestedSpawn));
            Assert.Null(b.You);
            CategoryRun r = Assert.Single(b.Runs);
            Assert.Equal((0, 60_000L, 0L, 0, "", "ok"), (r.Rank, r.TimerMs, r.SetMs, r.RankWhenSet, r.Verdict, r.Name));
            Assert.Equal(new long[] { 1, -1, 3 }, r.SplitsMs);
        }

        [Fact]
        public void Urls_EscapeTheirParts_AndLeaveOutWhatIsNotSet()
        {
            Assert.Equal("https://site/api/categories/any%25/board.txt?view=top",
                         CategoryBoard.Url("https://site/", "any%", "", "nonsense", null));
            Assert.Equal("https://site/api/categories/any/board.txt?view=mine&difficulty=HardSurvival&runner=r-00000000000000aa",
                         CategoryBoard.Url("https://site", "any", "HardSurvival", "mine", "r-00000000000000aa"));
            Assert.Equal("https://site/category/any", CategoryBoard.PageUrl("https://site/", "any", null));
            Assert.Equal("https://site/category/any?difficulty=Hard", CategoryBoard.PageUrl("https://site", "any", "Hard"));
        }

        [Fact]
        public void Category_SuggestedSpawn_RoundTrips_UnknownDropped_NotWrittenWhenNone()
        {
            RunCategory c = new RunCategory { Id = "any", Spawn = "planecrashPos14" };
            string text = c.Format();
            Assert.Contains("spawn = planecrashPos14\n", text);
            Assert.Equal("planecrashPos14", RunCategory.Parse(text)[0].Spawn);
            Assert.Equal("", RunCategory.Parse("[category]\nid = any\nspawn = planecrashPos99\n")[0].Spawn);
            Assert.DoesNotContain("spawn", new RunCategory { Id = "any" }.Format());
        }
            // T-0639: speedrun.com rows - the runner's fastest verified time, its tool run apart, a tool run's link.
        [Fact]
        public void SpeedrunComRows_RoundTrip_InBoardOrder_WithTheToolRunAndTheLink()
        {
            CategoryBoardData b = new CategoryBoardData { CategoryId = "any", Runners = 3 };
            CategoryRun birch = Run(1, "a-00000000000000bb", 1_491_320, "BIRCHWOOD");
            birch.SrcRunId = "zq1"; birch.SrcUrl = "https://www.speedrun.com/theforest/run/zq1";
            b.Runs.Add(birch);
            CategoryRun kel = new CategoryRun
            {
                Src = true, Rank = 2, RunnerId = "r-00000000000000cc", TimerMs = 1_510_400, SrcDay = "2026-11-02", SrcRunId = "yk2",
                SrcUrl = "https://www.speedrun.com/theforest/run/yk2", Name = "Kel|viner",
                Tool = Run(0, "a-00000000000000cc", 1_540_200, "KELVINER", 300_000, 900_000),
            };
            b.Runs.Add(kel);
            b.Runs.Add(new CategoryRun { Src = true, Rank = 3, TimerMs = 1_520_000, SrcRunId = "g3", SrcUrl = "https://www.speedrun.com/theforest/run/g3", Name = "guest" });

            string text = CategoryBoard.Write(b);
            Assert.Contains("\nlink|zq1|https://www.speedrun.com/theforest/run/zq1\n", text);
            CategoryBoardData back = CategoryBoard.Parse(text);
            Assert.Equal(3, back.Runs.Count);
            Assert.Equal((false, "zq1", "https://www.speedrun.com/theforest/run/zq1"), (back.Runs[0].Src, back.Runs[0].SrcRunId, back.Runs[0].SrcUrl));
            CategoryRun k = back.Runs[1];
            Assert.Equal((true, 2, "r-00000000000000cc", 1_510_400L, "2026-11-02", "src:yk2", "Kel|viner"),
                         (k.Src, k.Rank, k.RunnerId, k.TimerMs, k.Day, k.AttemptId, k.Name));
            Assert.NotNull(k.Tool);
            Assert.Equal(("a-00000000000000cc", 1_540_200L, 0), (k.Tool.AttemptId, k.Tool.TimerMs, k.Tool.Rank));
            Assert.Equal(new long[] { 300_000, 900_000 }, k.Tool.SplitsMs);
            Assert.Equal(("", "", null), (back.Runs[2].RunnerId, back.Runs[2].Day, back.Runs[2].Tool));
        }

        [Fact]
        public void SpeedrunComLines_AreNewKinds_ARunLineStaysAsItWas_AndAStrayToolOrLinkLineIsIgnored()
        {
            // An older reader skips lines of a kind it does not know; the run lines are unchanged.
            string text = CategoryBoard.Header + "\nboard|any|-|top|2|-\n" +
                          "tool|0|a-1|r-1|1000|1|-|green||orphan\n" +            // no src line before it
                          "run|1|a-2|r-2|2000|1|-|green||tool runner\n" +
                          "tool|0|a-3|r-3|3000|1|-|green||not after a src line\n" +
                          "src|2|-|2500|-|x|https://www.speedrun.com/a/run/x|srcer\n" +
                          "link|x|https://www.speedrun.com/a/run/x\n";          // after a src line: not a tool row's
            CategoryBoardData b = CategoryBoard.Parse(text);
            Assert.Equal(2, b.Runs.Count);
            Assert.Equal(("", ""), (b.Runs[0].SrcUrl, b.Runs[0].SrcRunId));
            Assert.Null(b.Runs[0].Tool);
            Assert.Null(b.Runs[1].Tool);
            Assert.Equal("https://www.speedrun.com/a/run/x", b.Runs[1].SrcUrl);
        }

        [Fact]
        public void TheRunFileAsksForSpeedrunComRows_AndOpensOnlySpeedrunComPages()
        {
            Assert.Equal("https://s/api/categories/any/board.txt?view=top", CategoryBoard.Url("https://s", "any", "", "top", ""));
            Assert.Equal("https://s/api/categories/any/board.txt?view=top&speedrun=1", CategoryBoard.Url("https://s", "any", "", "top", "", true));
            Assert.True(CategoryBoard.IsSpeedrunCom("https://www.speedrun.com/theforest/run/x"));
            Assert.True(CategoryBoard.IsSpeedrunCom("https://speedrun.com/theforest/run/x"));
            Assert.False(CategoryBoard.IsSpeedrunCom("http://www.speedrun.com/x"));
            Assert.False(CategoryBoard.IsSpeedrunCom("https://www.speedrun.com.evil.example/x"));
            Assert.False(CategoryBoard.IsSpeedrunCom("file:///C:/x.exe"));
            Assert.False(CategoryBoard.IsSpeedrunCom(""));
        }
    }
}
