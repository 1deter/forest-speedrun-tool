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
            SettingDef rider = Def("rider", A, 2);
            rider.AskWith = "one";
            Assert.False(c.Add(rider, out why));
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
    }
}
