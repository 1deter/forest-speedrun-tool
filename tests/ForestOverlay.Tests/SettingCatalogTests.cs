using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0954: the settings registry's pure half - a page's rows by group then order, the
    // first-start box's rows and which of them show.
    public class SettingCatalogTests
    {
        private static readonly SettingGroup A = new SettingGroup("t.a", 7, "A", 10);
        private static readonly SettingGroup B = new SettingGroup("t.b", 7, "B", 20);
        private static readonly SettingGroup Other = new SettingGroup("t.other", 8, "OTHER", 5);

        private static SettingDef Def(string id, SettingGroup g, int order)
        {
            return new SettingDef { Id = id, Kind = SettingKind.Tick, Group = g, Order = order, Label = id };
        }

        private static SettingCatalog With(params SettingDef[] defs)
        {
            var c = new SettingCatalog();
            string why;
            foreach (SettingDef d in defs) Assert.True(c.Add(d, out why), why);
            return c;
        }

        private static string[] Ids(SettingCatalog c, int[] rows)
        {
            var a = new string[rows.Length];
            for (int i = 0; i < rows.Length; i++) a[i] = c.At(rows[i]).Id;
            return a;
        }

        [Fact]
        public void APagesRowsRunByGroupThenOrderWhateverOrderTheyWereDeclaredIn()
        {
            SettingCatalog c = With(Def("b2", B, 20), Def("a2", A, 20), Def("x", Other, 1), Def("b1", B, 10), Def("a1", A, 10));
            Assert.Equal(new[] { "a1", "a2", "b1", "b2" }, Ids(c, c.Rows(7)));
            Assert.Equal(new[] { "x" }, Ids(c, c.Rows(8)));
            Assert.Empty(c.Rows(99));
        }

        [Fact]
        public void RowsOnOnePlaceKeepTheOrderTheyWereDeclaredIn()
        {
            SettingCatalog c = With(Def("first", A, 10), Def("second", A, 10), Def("third", A, 10), Def("zero", A, 5));
            Assert.Equal(new[] { "zero", "first", "second", "third" }, Ids(c, c.Rows(7)));
        }

        [Fact]
        public void TwoGroupsOnOnePlaceStayApart()
        {
            var g1 = new SettingGroup("t.g1", 7, "ONE", 10);
            var g2 = new SettingGroup("t.g2", 7, "TWO", 10);
            SettingCatalog c = With(Def("p", g2, 1), Def("q", g1, 1), Def("r", g2, 2), Def("s", g1, 2));
            Assert.Equal(new[] { "q", "s", "p", "r" }, Ids(c, c.Rows(7)));
        }

        [Fact]
        public void ASettingAddedLaterTakesItsPlaceAndTheVersionMoves()
        {
            SettingCatalog c = With(Def("a1", A, 10), Def("a3", A, 30));
            int[] before = c.Rows(7);
            int v = c.Version;
            string why;
            Assert.True(c.Add(Def("a2", A, 20), out why));
            Assert.NotEqual(v, c.Version);
            Assert.Equal(2, before.Length);   // the old layout is not changed under its reader
            Assert.Equal(new[] { "a1", "a2", "a3" }, Ids(c, c.Rows(7)));
        }

        [Fact]
        public void ASettingWithNoIdNoGroupOrATakenIdIsRefused()
        {
            var c = new SettingCatalog();
            string why;
            Assert.False(c.Add(null, out why));
            Assert.False(c.Add(Def("", A, 1), out why));
            Assert.Equal("no id", why);
            Assert.False(c.Add(new SettingDef { Id = "g" }, out why));
            Assert.Equal("no group", why);
            Assert.True(c.Add(Def("one", A, 1), out why));
            Assert.False(c.Add(Def("one", B, 1), out why));
            Assert.Equal("declared twice", why);
            Assert.Equal(1, c.Count);
            Assert.Same(A, c.At(0).Group);   // the first declaration stands
        }

        [Fact]
        public void PageOfFindsTheSettingsPage()
        {
            SettingCatalog c = With(Def("a1", A, 10), Def("x", Other, 1));
            Assert.Equal(7, c.PageOf("a1"));
            Assert.Equal(8, c.PageOf("x"));
            Assert.Equal(-1, c.PageOf("nobody"));
            Assert.Equal(-1, c.PageOf(null));
            Assert.Equal(-1, c.IndexOf("nobody"));
        }

        private static SettingDef Asked(string id, int askOrder, string with)
        {
            SettingDef d = Def(id, A, 1);
            d.AskBox = "box";
            d.AskOrder = askOrder;
            d.AskWith = with;
            return d;
        }

        [Fact]
        public void ThePerformanceRowSitsAfterRunsAndHoldBackAndRidesBesideTheRunsQuestion()
        {
            // from the constants RunUploadModule declares the rows with (T-0953): Sends group, asked beside Runs
            SettingGroup sends = SettingGroups.Sends;
            SettingDef perf = Def(SettingRows.Perf, sends, SettingRows.PerfOrder);
            perf.AskBox = AskBoxes.FirstStart; perf.AskOrder = SettingRows.PerfAskOrder; perf.AskWith = SettingRows.Runs;
            SettingDef runs = Def(SettingRows.Runs, sends, SettingRows.RunsOrder);
            runs.AskBox = AskBoxes.FirstStart; runs.AskOrder = SettingRows.RunsAskOrder;
            SettingCatalog c = With(Def("site.postPbs", sends, 40), perf, Def("site.holdBack", sends, 20), runs);
            Assert.Equal(new[] { SettingRows.Runs, "site.holdBack", SettingRows.Perf, "site.postPbs" }, Ids(c, c.Rows(SettingsPages.General)));
            Assert.Equal(new[] { SettingRows.Runs, SettingRows.Perf }, Ids(c, c.AskRows(AskBoxes.FirstStart)));
            // a runner who answered Runs before: nothing needs asking, so the row is not shown by itself
            int[] rows = c.AskRows(AskBoxes.FirstStart);
            var needs = new bool[rows.Length];
            var shown = new bool[rows.Length];
            Assert.Equal(0, c.AskShown(rows, needs, shown));
            needs[0] = true;
            Assert.Equal(2, c.AskShown(rows, needs, shown));
        }

        [Fact]
        public void ABoxesRowsRunInTheirAskOrderAndOnlyItsOwn()
        {
            SettingDef other = Def("elsewhere", A, 1);
            other.AskBox = "another";
            SettingCatalog c = With(Asked("updates", 30, "runs"), other, Def("plain", A, 2), Asked("runs", 10, null), Asked("problems", 20, null));
            Assert.Equal(new[] { "runs", "problems", "updates" }, Ids(c, c.AskRows("box")));
            Assert.Equal(new[] { "elsewhere" }, Ids(c, c.AskRows("another")));
            Assert.Empty(c.AskRows("none"));
            Assert.Empty(c.AskRows(null));
        }

        [Theory]
        // runs asked, problems asked -> shown: runs, problems, updates
        [InlineData(true, true, true, true, true, 3)]
        // only problems left: its row alone (the update check rides with runs)
        [InlineData(false, true, false, true, false, 1)]
        // only runs left: runs and the update check
        [InlineData(true, false, true, false, true, 2)]
        // everything answered: no box
        [InlineData(false, false, false, false, false, 0)]
        public void ARowShowsWhileItsQuestionIsOpenOrTheOneItRidesWithIs(bool runs, bool problems, bool showRuns, bool showProblems, bool showUpdates, int count)
        {
            SettingCatalog c = With(Asked("runs", 10, null), Asked("problems", 20, null), Asked("updates", 30, "runs"));
            int[] rows = c.AskRows("box");
            var shown = new bool[rows.Length];
            int n = c.AskShown(rows, new[] { runs, problems, false }, shown);
            Assert.Equal(count, n);
            Assert.Equal(new[] { showRuns, showProblems, showUpdates }, shown);
        }

        [Fact]
        public void ARiderNeverShowsByItselfNorBehindAnotherRider()
        {
            SettingCatalog c = With(Asked("runs", 10, null), Asked("updates", 20, "runs"), Asked("chained", 30, "updates"), Asked("lost", 40, "nobody"));
            int[] rows = c.AskRows("box");
            var shown = new bool[rows.Length];
            // a rider's own `needs` is ignored
            Assert.Equal(0, c.AskShown(rows, new[] { false, true, true, true }, shown));
            Assert.Equal(2, c.AskShown(rows, new[] { true, false, false, false }, shown));
            Assert.Equal(new[] { true, true, false, false }, shown);
        }

        [Fact]
        public void TheMaskChangesWhenARowComesOrGoes()
        {
            Assert.Equal(0, SettingCatalog.AskMask(new[] { false, false, false }, 3));
            Assert.Equal(5, SettingCatalog.AskMask(new[] { true, false, true }, 3));
            Assert.Equal(1, SettingCatalog.AskMask(new[] { true, true, true }, 1));
        }

        [Fact]
        public void GeneralsGroupsRunInTheMocksOrderOnOnePage()
        {
            SettingGroup[] g = { SettingGroups.Features, SettingGroups.KeyHints, SettingGroups.Runner, SettingGroups.Sends, SettingGroups.Updates, SettingGroups.Performance };
            for (int i = 0; i < g.Length; i++)
            {
                Assert.Equal(SettingsPages.General, g[i].Page);
                if (i > 0) Assert.True(g[i - 1].Order < g[i].Order);
            }
        }

        [Fact]
        public void AskPutsADeclaredSettingInABoxAndRefusesTheRest()
        {
            SettingCatalog c = With(Def("runs", A, 1), Def("updates", A, 2));
            string why;
            Assert.False(c.Ask("nobody", "box", 1, null, out why));
            Assert.Equal("not declared", why);
            Assert.False(c.Ask("runs", null, 1, null, out why));
            Assert.Equal("names no box", why);
            Assert.False(c.Ask("runs", "", 1, null, out why));
            Assert.False(c.Ask("runs", "box", 1, "runs", out why));
            Assert.Equal("rides with itself", why);
            Assert.Empty(c.AskRows("box"));
            Assert.True(c.Ask("updates", "box", 30, "runs", out why));
            Assert.True(c.Ask("runs", "box", 10, null, out why));
            Assert.Equal(new[] { "runs", "updates" }, Ids(c, c.AskRows("box")));
            Assert.Equal("runs", c.At(c.IndexOf("updates")).AskWith);
        }

        [Fact]
        public void ASettingAskedAfterTheBoxWasFirstReadStillShows()
        {
            SettingCatalog c = With(Def("runs", A, 1), Def("late", A, 2));
            string why;
            Assert.True(c.Ask("runs", "box", 10, null, out why));
            Assert.Single(c.AskRows("box"));   // read once: cached
            int v = c.Version;
            Assert.True(c.Ask("late", "box", 5, null, out why));
            Assert.NotEqual(v, c.Version);
            Assert.Equal(new[] { "late", "runs" }, Ids(c, c.AskRows("box")));
        }

        [Fact]
        public void AQuestionStartsOffAndARowBesideItStartsAtItsOwnValue()
        {
            var t = new AskTicks();
            Assert.False(t.Ready);
            // rows: a question whose setting happens to be on, a question that is off, a rider on, a rider off
            t.Start(new[] { false, false, true, true }, new[] { true, false, true, false });
            Assert.True(t.Ready);
            Assert.False(t.Value(0));   // never ticked for the runner, whatever the setting holds
            Assert.False(t.Value(1));
            Assert.True(t.Value(2));
            Assert.False(t.Value(3));
        }

        [Fact]
        public void TheTicksAreKeptUntilTheAnswerThenStartAgain()
        {
            var t = new AskTicks();
            t.Start(new[] { false, true }, new[] { false, true });
            t.Toggle(0);
            t.Toggle(1);
            // a second Start before the answer (a redraw) keeps what the runner ticked
            t.Start(new[] { false, true }, new[] { false, true });
            Assert.True(t.Value(0));
            Assert.False(t.Value(1));
            t.Answered();
            Assert.False(t.Ready);
            t.Start(new[] { false, true }, new[] { false, true });
            Assert.False(t.Value(0));
            Assert.True(t.Value(1));
        }

        [Fact]
        public void ATickOutsideTheBoxIsOffAndATogglingItDoesNothing()
        {
            var t = new AskTicks();
            Assert.False(t.Value(0));
            t.Toggle(3);
            t.Start(new[] { true }, new[] { true });
            Assert.False(t.Value(-1));
            Assert.False(t.Value(1));
            t.Toggle(-1);
            Assert.True(t.Value(0));
        }

        // T-0955: the shipped groups - one id each, no two at one place on a page, so a page's
        // bands always come in the order SettingGroups gives them.
        [Fact]
        public void ShippedGroupsHaveOneIdAndOnePlaceEach()
        {
            var ids = new System.Collections.Generic.HashSet<string>();
            var places = new System.Collections.Generic.HashSet<string>();
            int n = 0;
            foreach (var f in typeof(SettingGroups).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                var g = (SettingGroup)f.GetValue(null);
                Assert.True(ids.Add(g.Id), "group id twice: " + g.Id);
                Assert.True(places.Add(g.Page + ":" + g.Order), "two groups at one place: " + g.Id);
                n++;
            }
            Assert.True(n >= 13);
        }

        [Fact]
        public void GamePageBandsRunPlayerWorldItemCaps()
        {
            var c = With(Def("caps", SettingGroups.ItemCaps, 10), Def("enemies", SettingGroups.World, 30),
                         Def("god", SettingGroups.Player, 10), Def("fast", SettingGroups.World, 10), Def("logs", SettingGroups.World, 20));
            Assert.Equal(new[] { "god", "fast", "logs", "enemies", "caps" }, Ids(c, c.Rows(SettingsPages.Game)));
        }

        [Fact]
        public void DeathsPageIsOneGroupWithNoHeading()
        {
            Assert.Null(SettingGroups.Deaths.Heading);
            var c = With(Def("reload", SettingGroups.Deaths, 40), Def("ondeath", SettingGroups.Deaths, 11),
                         Def("capture", SettingGroups.Deaths, 20), Def("ondeath.list", SettingGroups.Deaths, 10));
            Assert.Equal(new[] { "ondeath.list", "ondeath", "capture", "reload" }, Ids(c, c.Rows(SettingsPages.Deaths)));
        }

        // T-0956: Views' pages are registry pages of their own, apart from Settings' and each other.
        [Fact]
        public void ViewsColumnsAreTheirOwnPages()
        {
            var c = With(Def("more", SettingGroups.MoreLines, 10), Def("live", SettingGroups.ThisRun, 10), Def("width", SettingGroups.Lines, 10),
                         Def("colour", SettingGroups.ComparedRun, 10), Def("camera", SettingGroups.Replay, 10));
            Assert.Equal(new[] { "width", "live" }, Ids(c, c.Rows(SettingsPages.ViewsRunLines)));
            Assert.Equal(new[] { "colour", "more" }, Ids(c, c.Rows(SettingsPages.ViewsRunLinesB)));
            Assert.Equal(new[] { "camera" }, Ids(c, c.Rows(SettingsPages.ViewsReplay)));
            Assert.Null(SettingGroups.Replay.Heading);
            Assert.Empty(c.Rows(SettingsPages.Game));
        }

        // T-0964 (was T-0960's fixed sides): a page's groups split by height, in Order.
        private const float Col = 100f, Gap = 10f, Hold = 32.5f;

        // T-1011 (QA #49): the run file's GENERAL has four groups (RUNNER, SENDS, UPDATES, PERFORMANCE) and draws through
        // the registry's DrawPage like every page, so a full-HD or wider menu puts them side by side before any scroll.
        [Fact]
        public void AFullHdMenuHasRoomForTwoColumnsOfTheRunFilesGeneral()
        {
            float w = MenuFrame.ContentWidth(MenuFrame.Width(1920, 1080));
            Assert.True(ColumnSplit.Fits(w, MenuFrame.ColW, MenuFrame.ColGap, 4));
            // the four groups' rough heights (band + rows) split so neither column is the whole page
            int left = ColumnSplit.Left(new[] { 130f, 240f, 190f, 110f }, 4, 0, 0f, 0f);
            Assert.InRange(left, 1, 3);
        }

        [Fact]
        public void TwoColumnsNeedRoomAndTwoGroups()
        {
            Assert.True(ColumnSplit.Fits(210f, Col, Gap, 2));
            Assert.False(ColumnSplit.Fits(209.9f, Col, Gap, 2));
            Assert.False(ColumnSplit.Fits(500f, Col, Gap, 1));
            Assert.False(ColumnSplit.Fits(500f, Col, Gap, 0));
        }

        [Fact]
        public void TheSplitLeavesTheTallerColumnShortest()
        {
            // GAME today: PLAYER and WORLD short, ITEM CAPS long -> ITEM CAPS alone on the right
            Assert.Equal(2, ColumnSplit.Left(new[] { 120f, 150f, 400f }, 3, 0, Hold, 0f));
            // a long first group stands alone on the left
            Assert.Equal(1, ColumnSplit.Left(new[] { 400f, 100f, 100f, 100f }, 4, 0, Hold, 0f));
            // evened out: 100+200 | 150+150
            Assert.Equal(2, ColumnSplit.Left(new[] { 100f, 200f, 150f, 150f }, 4, 0, Hold, 0f));
        }

        [Fact]
        public void OnATieTheLeftTakesMore()
        {
            // 100 | 100+100 and 100+100 | 100 are both 200 tall: the left takes the extra group
            Assert.Equal(2, ColumnSplit.Left(new[] { 100f, 100f, 100f }, 3, 0, Hold, 0f));
            Assert.Equal(1, ColumnSplit.Left(new[] { 100f, 100f }, 2, 0, Hold, 0f));
        }

        [Fact]
        public void ASplitShownHoldsUntilAnotherIsShorterByMoreThanTheHold()
        {
            float[] h = { 100f, 200f, 150f, 150f };   // best k = 2 (300 tall); k = 3 is 450, k = 1 is 500
            Assert.Equal(2, ColumnSplit.Left(h, 4, 3, Hold, 0f));
            float[] near = { 100f, 120f, 110f, 100f };   // best k = 2 (220 tall); k = 1 is 330, k = 3 is 330
            Assert.Equal(2, ColumnSplit.Left(near, 4, 2, Hold, 0f));
            float[] grew = { 100f, 120f, 130f, 100f };   // k = 2 is 230, held k = 3 is 350: moves
            Assert.Equal(2, ColumnSplit.Left(grew, 4, 3, Hold, 0f));
            float[] small = { 100f, 120f, 105f, 10f };   // best k = 2 (220); held k = 1 is 235: within the hold, stays
            Assert.Equal(1, ColumnSplit.Left(small, 4, 1, Hold, 0f));
        }

        [Fact]
        public void TheGroundBetweenGroupsCounts()
        {
            // the ground goes over every band in a column but its first
            Assert.Equal(140f, ColumnSplit.Tall(new[] { 100f, 60f, 60f }, 3, 1, 20f));
            Assert.Equal(180f, ColumnSplit.Tall(new[] { 100f, 60f, 60f }, 3, 2, 20f));
            // four short groups: with no ground 100 | the rest (120) is best; their three gaps make it 180, so 100+30 | the rest
            float[] h = { 100f, 30f, 30f, 30f, 30f };
            Assert.Equal(1, ColumnSplit.Left(h, 5, 0, Hold, 0f));
            Assert.Equal(2, ColumnSplit.Left(h, 5, 0, Hold, 20f));
        }

        [Fact]
        public void TheSplitIsDecidedWhenThePageOpensThenHolds()
        {
            // opened: never drawn, or not drawn in the frame before
            Assert.True(ColumnSplit.Opened(int.MinValue, 10));
            Assert.True(ColumnSplit.Opened(5, 10));
            Assert.False(ColumnSplit.Opened(9, 10));
            // decided in the first frames (estimates, then measured heights), then held
            Assert.True(ColumnSplit.Decides(0, 0, 3));
            Assert.True(ColumnSplit.Decides(ColumnSplit.SettleFrames - 1, 3, 3));
            Assert.False(ColumnSplit.Decides(ColumnSplit.SettleFrames, 3, 3));
            Assert.False(ColumnSplit.Decides(500, 3, 3));   // a cap added later moves nothing
            // a group appearing or going: decided again
            Assert.True(ColumnSplit.Decides(500, 3, 2));
        }

        [Fact]
        public void FewerThanTwoGroupsAreOneColumn()
        {
            Assert.Equal(1, ColumnSplit.Left(new[] { 300f }, 1, 0, Hold, 0f));
            Assert.Equal(0, ColumnSplit.Left(new float[0], 0, 0, Hold, 0f));
        }

        [Fact]
        public void GroupsReadInOrderOnEverySettingsPage()
        {
            // the split keeps Order (the priority): GENERAL's practice groups first, then the run file's
            Assert.True(SettingGroups.Features.Order < SettingGroups.KeyHints.Order);
            Assert.True(SettingGroups.KeyHints.Order < SettingGroups.Runner.Order);
            Assert.True(SettingGroups.Runner.Order < SettingGroups.Sends.Order);
            Assert.True(SettingGroups.Sends.Order < SettingGroups.Updates.Order);
            Assert.True(SettingGroups.Updates.Order < SettingGroups.Performance.Order);
            Assert.True(SettingGroups.Player.Order < SettingGroups.World.Order);
            Assert.True(SettingGroups.World.Order < SettingGroups.ItemCaps.Order);
        }

        // T-0957: Edit HUD's pages put the same ground over every band, the first too; a page that
        // says nothing keeps the Settings rule (none over the first, the default after).
        [Fact]
        public void APagesBandRuleIsItsOwnAndTheDefaultIsTheSettingsOne()
        {
            var c = new SettingCatalog();
            Assert.Equal(0f, c.BandGap(7, true, 12f));
            Assert.Equal(12f, c.BandGap(7, false, 12f));
            c.SetBands(8, 12f, 12f);
            Assert.Equal(12f, c.BandGap(8, true, 99f));
            Assert.Equal(12f, c.BandGap(8, false, 99f));
            c.SetBands(9, 3f, 5f);
            Assert.Equal(3f, c.BandGap(9, true, 12f));
            Assert.Equal(5f, c.BandGap(9, false, 12f));
            Assert.Equal(0f, c.BandGap(7, true, 12f));   // another page's rule does not leak
        }

        // T-0957: Edit HUD's and the Practice EDIT frame's pages keep the bands the pages drew by hand,
        // in that order; the pages are none of the Settings pages or the Views' ones.
        [Fact]
        public void EditPagesKeepTheirBandsInOrderAndTheirOwnIds()
        {
            Assert.Equal(new[] { "LAYOUT", "COLUMNS", "UNDER THE CLOCK", "100% LINES", "COLOURS" },
                new[] { SettingGroups.TimerLayout.Heading, SettingGroups.TimerColumns.Heading, SettingGroups.TimerUnder.Heading,
                        SettingGroups.TimerHundred.Heading, SettingGroups.TimerColours.Heading });
            Assert.True(SettingGroups.TimerLayout.Order < SettingGroups.TimerColumns.Order
                        && SettingGroups.TimerColumns.Order < SettingGroups.TimerUnder.Order
                        && SettingGroups.TimerUnder.Order < SettingGroups.TimerHundred.Order
                        && SettingGroups.TimerHundred.Order < SettingGroups.TimerColours.Order);
            Assert.Null(SettingGroups.ResultsTop.Heading);   // the Finish screen page opens on its rows, no band
            Assert.Null(SettingGroups.InputsTop.Heading);
            Assert.Equal("COLUMNS", SettingGroups.ResultsColumns.Heading);
            Assert.Equal("LINES", SettingGroups.ResultsLines.Heading);
            Assert.Equal("KEYS", SettingGroups.InputsKeys.Heading);
            Assert.Equal("THE COLUMN", SettingGroups.TheColumn.Heading);
            Assert.Null(SettingGroups.ValueRows.Heading);
            Assert.Null(SettingGroups.SpotLeft.Heading);
            Assert.Null(SettingGroups.SpotRight.Heading);
            int[] ids = { SettingsPages.EditTimer, SettingsPages.EditResults, SettingsPages.EditInputs, SettingsPages.EditColumn,
                          SettingsPages.EditValue, SettingsPages.PracticeEditLeft, SettingsPages.PracticeEditRight,
                          SettingsPages.ViewsRunLines, SettingsPages.ViewsRunLinesB, SettingsPages.ViewsReplay };
            for (int i = 0; i < ids.Length; i++)
            {
                Assert.True(ids[i] >= SettingsPages.Titles.Length);   // never a Settings tab
                for (int j = i + 1; j < ids.Length; j++) Assert.NotEqual(ids[i], ids[j]);
            }
        }
    }
}
