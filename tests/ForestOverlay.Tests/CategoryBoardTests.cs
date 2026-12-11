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
    }
}
