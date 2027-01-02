using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The quick run start's pure part (T-0594): the column rule, which categories can be
    // run, their rules, the list's keys and the page's back steps.
    public class CategoryListTests
    {
        private static RunCategory NewGame(string end = "end-button", string mp = "any")
        {
            RunCategory c = new RunCategory { Id = "x", Name = "X", Start = RunCategory.StartNewGame, Multiplayer = mp };
            c.EndEvent = end;
            return c;
        }

        [Fact]
        public void Column_IsLongestPlusOneGap_LastColumnToo()
        {
            Assert.Equal(100f + TableColumns.Gap, TableColumns.Column(100f));
            Assert.Equal(TableColumns.Gap, TableColumns.Column(-5f));
            Assert.Equal(90f, TableColumns.Longest(new[] { 40f, 90f, 12f }));
        }

        [Fact]
        public void NameColumn_TakesTheRest_WithAFloor()
        {
            float[] cols = { 100f, 120f };
            Assert.Equal(380f, TableColumns.NameWidth(600f, cols, 70f));
            Assert.Equal(70f, TableColumns.NameWidth(250f, cols, 70f));
            // a team's names: whole while they fit, else what the rest leaves, never under the heading
            Assert.Equal(100f + TableColumns.Gap, TableColumns.CappedColumn(100f, 20f, 800f, 300f, 200f));
            Assert.Equal(300f, TableColumns.CappedColumn(900f, 20f, 800f, 300f, 200f));
            Assert.Equal(20f + TableColumns.Gap, TableColumns.CappedColumn(900f, 20f, 500f, 300f, 200f));
            // a name that fits is never cut, whatever the fractions of its width (1080p, 1440p, 2160p)
            string name = "CHEESECAKESPEEDRUNS + DETER";
            for (int i = 1; i <= 2000; i++)
            {
                float letter = 3f + i / 300f;
                float w = letter * name.Length;
                Assert.Equal(name, TableColumns.Cut(name, TableColumns.CappedColumn(w, 20f, 2000f, 300f, 200f), s => s.Length * letter));
            }
            Assert.Equal("CHEES...", TableColumns.Cut(name, 80f + TableColumns.Gap, s => s.Length * 10f));
            Assert.Equal(380f + 100f, TableColumns.EdgeOf(380f, cols, 1));
            Assert.Equal(380f, TableColumns.EdgeOf(380f, cols, 0));
        }

        [Fact]
        public void Runnable_NewGameOnly_WithReasons()
        {
            Assert.Equal("", CategoryList.NotRunnable(NewGame()));
            RunCategory hand = new RunCategory { Id = "h", Name = "H" };
            Assert.Equal(CategoryList.NotYet, CategoryList.NotRunnable(hand));
            Assert.Equal("", CategoryList.NotRunnable(NewGame(mp: "yes")));
            RunCategory refused = NewGame();
            refused.Refused.Add("clock: x");
            Assert.Equal(CategoryList.NeedsUpdate, CategoryList.NotRunnable(refused));
            Assert.Equal(CategoryList.NotYet, CategoryList.NotRunnable(null));
        }

        [Fact]
        public void PlayWord_HostForCoop()
        {
            Assert.Equal("PLAY", CategoryList.PlayWord(NewGame()));
            Assert.Equal("HOST", CategoryList.PlayWord(NewGame(mp: "yes")));
        }

        [Fact]
        public void EnterPlays_ButNeverRestartsAnOpenAttempt()
        {
            Assert.True(CategoryList.EnterPlays("", false));
            Assert.False(CategoryList.EnterPlays("", true));
            Assert.False(CategoryList.EnterPlays(CategoryList.NotYet, false));
        }

        [Fact]
        public void Group_ByTheEnd()
        {
            Assert.Equal(0, CategoryList.GroupOf(NewGame()));
            Assert.Equal(1, CategoryList.GroupOf(NewGame("clothing-bathrobe")));
            Assert.Equal(0, CategoryList.GroupOf(NewGame("end-button-crash")));      // 100% (mock T-0594: full game)
            Assert.Equal(0, CategoryList.GroupOf(NewGame("end-button-shutdown")));
        }

        [Fact]
        public void Rules_AreTheModeratorsLines_Else_WrittenOut()
        {
            RunCategory own = NewGame();
            own.Rules.Add("  One.  ");
            own.Rules.Add("");
            own.Rules.Add("Two.");
            Assert.Equal(new[] { "One.", "Two." }, CategoryList.Rules(own).ToArray());

            // A move the moderators ticked as banned is a rule, written as theirs are.
            own.SetMove("bomb-boost", RunCategory.MoveBanned);
            Assert.Equal(new[] { "One.", "Two.", "No bomb boosts" }, CategoryList.Rules(own).ToArray());
            own.Rules.Add("-Three");
            Assert.Equal("-No bomb boosts", CategoryList.Rules(own)[3]);
            own.Banned.Add("Bomb boosts");   // written there too: the panel shows no Banned beside rule lines
            Assert.Contains("-No bomb boosts", CategoryList.Rules(own));
            RunCategory none = NewGame();
            none.SetMove("bomb-boost", RunCategory.MoveBanned);
            Assert.Contains("No bomb boosts.", CategoryList.Rules(none));

            var r = CategoryList.Rules(NewGame());
            Assert.Equal("The clock starts on the first input.", r[0]);
            Assert.Contains("end panel", r[1]);

            RunCategory hundred = NewGame();
            hundred.Requires = RunCategory.RequiresHundred;
            hundred.Difficulty = "hard";
            var h = CategoryList.Rules(hundred);
            Assert.Contains(h, l => l.StartsWith("Every required item"));
            Assert.Contains(h, l => l == "Played on Hard.");

            RunCategory coop = NewGame(mp: "yes");
            var c = CategoryList.Rules(coop);
            Assert.Contains(c, l => l.Contains("longest"));
            Assert.Contains(c, l => l.Contains("2/2"));
            Assert.DoesNotContain(c, l => l.ToLowerInvariant().Contains("see "));
        }

        [Fact]
        public void BestAndRankText()
        {
            Assert.Equal("", CategoryList.BestText(float.NaN));
            Assert.Equal("27:41.300", CategoryList.BestText(1661.3f));
            Assert.Equal("#16", CategoryList.RankText(16));
            Assert.Equal("", CategoryList.RankText(0));
        }

        [Fact]
        public void MoveFocus_StopsAtTheEnds()
        {
            Assert.Equal(0, CategoryList.MoveFocus(-1, 1, 5));
            Assert.Equal(4, CategoryList.MoveFocus(-1, -1, 5));
            Assert.Equal(4, CategoryList.MoveFocus(4, 1, 5));
            Assert.Equal(0, CategoryList.MoveFocus(0, -1, 5));
            Assert.Equal(3, CategoryList.MoveFocus(2, 1, 5));
            Assert.Equal(-1, CategoryList.MoveFocus(0, 1, 0));
        }

        [Fact]
        public void Nav_OpensOnThePage_AndBackStepsOneLevel()
        {
            RunsPageNav n = new RunsPageNav();
            n.Opened(false);
            Assert.True(n.OnList);
            Assert.False(n.LevelOpen);
            Assert.False(n.Back(0));

            n.Opened(true);
            Assert.False(n.OnList);
            n.RulesOpen = true;
            Assert.True(n.LevelOpen);
            Assert.True(n.Back(3));          // the panel closes first
            Assert.False(n.OnList);
            Assert.True(n.Back(3));          // then the page goes back to the list
            Assert.True(n.OnList);
            Assert.Equal(3, n.Focus);
            Assert.False(n.Back(3));         // nothing left: the menu's own back
        }

        [Fact]
        public void Nav_OneEscReadTwice_StepsOutOfRulesOnly()
        {
            // T-1014: Esc on RULES also left the category - the same press reached Back twice
            RunsPageNav n = new RunsPageNav();
            n.Opened(true);
            n.RulesOpen = true;
            Assert.True(n.BackOnce(2, 100));
            Assert.False(n.RulesOpen);
            Assert.False(n.BackOnce(2, 101));   // the second path's read of the same press
            Assert.False(n.OnList);               // still on the category's page
            Assert.True(n.BackOnce(2, 100 + RunsPageNav.EscFrames + 1));   // a new press goes back
            Assert.True(n.OnList);
            Assert.Equal(2, n.Focus);
        }

        [Fact]
        public void Nav_BackOnce_FirstPressAtFrameZeroWorks()
        {
            RunsPageNav n = new RunsPageNav();
            n.Opened(true);
            Assert.True(n.BackOnce(0, 0));
            Assert.True(n.OnList);
        }

        // PLAY's warning box (T-0740): Esc steps out of it first, back to the page.
        [Fact]
        public void Nav_TheWarningBoxClosesFirst()
        {
            RunsPageNav n = new RunsPageNav();
            n.Opened(true);
            n.WarnOpen = true;
            Assert.True(n.BoxOpen);
            Assert.True(n.LevelOpen);
            Assert.True(n.Back(0));
            Assert.False(n.WarnOpen);
            Assert.False(n.BoxOpen);
            Assert.False(n.OnList);          // still on the category's page
            n.WarnOpen = true;
            n.OpenPage();
            Assert.False(n.WarnOpen);
        }

        [Fact]
        public void ListHeight_CountsHeadsAndTheGroupGap()
        {
            Assert.Equal(38f * 5 + 30f, CategoryList.ContentHeight(3, 2, 38f, 30f));
            Assert.Equal(38f * 3, CategoryList.ContentHeight(2, 1, 38f, 30f));
            Assert.Equal(0f, CategoryList.ContentHeight(0, 0, 38f, 30f));
            // 5 rows of 38 + 30 gap = 220 in a 200 view: it scrolls, 6 units reach the bottom
            Assert.Equal(6, CategoryList.ScrollUnits(220f, 38f));
        }

        [Fact]
        public void ListFocus_ScrollsTheRowIntoView()
        {
            Assert.Equal(0, CategoryList.FirstToShow(0, 0f, 38f, 200f));
            Assert.Equal(1, CategoryList.FirstToShow(3, 38f, 38f, 200f));
            Assert.Equal(2, CategoryList.FirstToShow(0, 230f, 38f, 200f));
        }

        [Fact]
        public void OneRowIsLitAndItIsTheOneEnterOpens()
        {
            RunsPageNav n = new RunsPageNav();
            Assert.Equal(-1, n.Lit);
            n.Point(1, 100f, 100f, 1f);          // the mouse rests on the second row
            Assert.Equal(1, n.Lit);
            n.Step(1, 4);                        // the arrows go on from it
            Assert.Equal(2, n.Lit);
            n.Point(1, 100f, 100f, 1.1f);
            Assert.Equal(2, n.Lit);              // alone, the mouse still on the second
            n.Point(1, 101f, 101f, 3f);          // a bump of the desk
            Assert.Equal(2, n.Lit);
            n.Point(0, 100f, 60f, 4f);           // the mouse moved: its row alone
            Assert.Equal(0, n.Lit);
            n.Point(-1, 900f, 60f, 5f);          // off the rows: where the keys were
            Assert.Equal(2, n.Lit);
        }

        [Fact]
        public void AStepAtTheListsEndTakesTheLightFromThePointerToo()
        {
            RunsPageNav n = new RunsPageNav();
            n.Focus = 3;
            n.Point(3, 100f, 100f, 1f);
            n.Step(1, 4);
            n.Point(2, 100f, 100f, 1.1f);        // the list scrolled under the resting mouse
            Assert.Equal(3, n.Lit);
        }

        [Fact]
        public void APointerTheGameMovesRightAfterAStepLightsNothing()
        {
            RunsPageNav n = new RunsPageNav();
            n.Point(1, 100f, 100f, 1f);
            n.Step(1, 4);
            n.Point(0, 500f, 400f, 1.05f);
            Assert.Equal(2, n.Lit);
            n.Point(0, 500f, 400f, 3f);
            Assert.Equal(2, n.Lit);
        }

        [Fact]
        public void BackOnTheListTheRestingMouseDoesNotTakeThePadsRow()
        {
            RunsPageNav n = new RunsPageNav();
            n.Point(0, 100f, 100f, 1f);
            n.Step(1, 4);
            n.Step(1, 4);
            n.Point(0, 100f, 100f, 1.1f);
            n.OpenPage();
            n.Back(2);
            n.Point(0, 100f, 100f, 9f);
            Assert.Equal(2, n.Lit);
            n.OpenPage();
            Assert.Equal(-1, n.Lit);             // no row of a list that is not up
        }

        [Fact]
        public void BackOnTheListTheCategoryLeftIsLitWhereverTheMouseWentMeanwhile()
        {
            RunsPageNav n = new RunsPageNav();
            n.Point(2, 100f, 100f, 1f);
            n.OpenPage();
            n.Back(2);
            n.Point(1, 300f, 160f, 9f);          // moved while the page was up
            Assert.Equal(2, n.Lit);
            n.Point(1, 300f, 160f, 11f);
            Assert.Equal(2, n.Lit);
            n.Point(1, 320f, 160f, 12f);         // and moved again on the list
            Assert.Equal(1, n.Lit);
        }

        [Fact]
        public void OpenedAgainOnTheListTheRowUnderTheRestingMouseIsLit()
        {
            RunsPageNav n = new RunsPageNav();
            n.Point(0, 100f, 100f, 1f);
            n.Step(1, 4);
            n.Point(0, 100f, 100f, 1.1f);
            n.Opened(false);
            n.Point(0, 100f, 100f, 9f);
            Assert.Equal(0, n.Lit);
        }
    }
}
