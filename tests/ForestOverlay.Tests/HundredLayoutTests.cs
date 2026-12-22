using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The 100% tab's layout (T-0752): blocks, groups, counts, MISSING, columns.
    public class HundredLayoutTests
    {
        private static HundredBlock Block(string name, params HundredGroup[] groups)
        {
            var b = new HundredBlock { Name = name };
            b.Groups.AddRange(groups);
            return b;
        }

        private static HundredGroup Group(string name, int n, int found)
        {
            var g = new HundredGroup { Name = name };
            for (int i = 0; i < n; i++) g.Items.Add(new HundredItem { Name = name + i, Found = i < found });
            return g;
        }

        [Fact]
        public void All_CountsEachGroupBlockAndTheTotal()
        {
            var v = HundredLayout.Build(new[]
            {
                Block("A", Group("one", 4, 3), Group("two", 2, 2)),
                Block("B", Group("three", 3, 0)),
            }, false, 400);
            Assert.Equal(2, v.Blocks.Count);
            Assert.Equal("5 / 6", v.Blocks[0].Count);
            Assert.Equal("0 / 3", v.Blocks[1].Count);
            Assert.Equal(5, v.Found);
            Assert.Equal(9, v.Total);
            Assert.Equal(4, v.Left);
            Assert.Equal(2, v.Columns);
            Assert.Equal(new[] { 0, 1 }, new[] { v.Blocks[0].Col, v.Blocks[1].Col });
            var lines = v.Blocks[0].Cols[0];
            Assert.Equal("ONE", lines[0].Text);
            Assert.Equal("3 / 4", lines[0].Count);
            Assert.False(lines[0].Complete);
            Assert.True(lines[5].Complete);   // TWO: one heading + four rows before it
            Assert.Equal("TWO", lines[5].Text);
            Assert.True(lines[1].Found);
            Assert.False(lines[4].Found);
        }

        [Fact]
        public void Missing_ShowsWhatIsLeft_DropsCompleteGroupsAndBlocks_KeepsColumns()
        {
            var blocks = new[]
            {
                Block("A", Group("one", 4, 3), Group("two", 2, 2)),
                Block("DONE", Group("x", 2, 2)),
                Block("C", Group("three", 3, 1)),
            };
            var v = HundredLayout.Build(blocks, true, 400);
            Assert.Equal(2, v.Blocks.Count);
            Assert.Equal("1", v.Blocks[0].Count);
            Assert.Equal("C", v.Blocks[1].Name);
            Assert.Equal("2", v.Blocks[1].Count);
            // C sits in the third column as on ALL; the finished block's column stays empty.
            Assert.Equal(2, v.Blocks[1].Col);
            Assert.Equal(3, v.Columns);
            var lines = v.Blocks[0].Cols[0];
            Assert.Equal(2, lines.Count);   // heading + the one missing item
            Assert.Equal("1", lines[0].Count);
            Assert.False(lines[1].Found);
            Assert.Equal(3, v.Left);
        }

        [Fact]
        public void ATallBlock_TakesMoreColumns_AHeadingNeverEndsOne()
        {
            // 30 rows, a column holds 12 under the heading (cap 12 rows + heading).
            int cap = HundredLayout.BlockHeadCost + 12 * HundredLayout.ItemCost;
            var v = HundredLayout.Build(new[] { Block("BIG", Group("g", 30, 0)), Block("NEXT", Group("h", 2, 0)) }, false, cap);
            var big = v.Blocks[0];
            Assert.Equal(3, big.Span);
            Assert.Equal(3, big.Cols.Count);
            Assert.Equal(3, v.Blocks[1].Col);
            Assert.Equal(4, v.Columns);
            Assert.Equal(HundredLineKind.Group, big.Cols[0][0].Kind);

            // A heading that would be the last line of a column moves to the next.
            int cap2 = HundredLayout.BlockHeadCost + 5 * HundredLayout.ItemCost + HundredLayout.GroupCost;
            var v2 = HundredLayout.Build(new[] { Block("B", Group("a", 4, 0), Group("b", 4, 0)) }, false, cap2);
            var cols = v2.Blocks[0].Cols;
            Assert.Equal(2, cols.Count);
            Assert.Equal("B", cols[1][0].Text);
        }

        [Fact]
        public void Missing_UsesTheColumnsOfAll_EvenWhenItNeedsFewerLines()
        {
            int cap = HundredLayout.BlockHeadCost + 12 * HundredLayout.ItemCost;
            var blocks = new[] { Block("BIG", Group("g", 30, 25)), Block("NEXT", Group("h", 2, 0)) };
            var v = HundredLayout.Build(blocks, true, cap);
            Assert.Equal(3, v.Blocks[0].Span);
            Assert.Equal(3, v.Blocks[1].Col);
            Assert.Equal(5, v.Blocks[0].Cols[0].Count - 1);
        }

        [Fact]
        public void Seats_AreARowOfSix_MissingFlowsTogether()
        {
            var g = new HundredGroup { Seats = true };
            for (int i = 0; i < 43; i++) g.Items.Add(new HundredItem { Name = "s" + i, Found = i % 2 == 0 });
            var b = Block("PASSENGERS", g);
            var all = HundredLayout.Build(new[] { b }, false, 1000);
            Assert.Equal("22 / 43", all.Blocks[0].Count);
            Assert.Equal(8, all.Blocks[0].Cols[0].Count);   // no group heading: 43 seats, 6 to a row
            Assert.Equal(6, all.Blocks[0].Cols[0][0].SeatCount);
            Assert.Equal(1, all.Blocks[0].Cols[0][7].SeatCount);
            Assert.Equal("S0", all.Blocks[0].Cols[0][0].Seats[0]);
            Assert.True(all.Blocks[0].Cols[0][0].SeatFound[0]);
            Assert.False(all.Blocks[0].Cols[0][0].SeatFound[1]);
            var miss = HundredLayout.Build(new[] { b }, true, 1000);
            Assert.Equal("21", miss.Blocks[0].Count);
            Assert.Equal(4, miss.Blocks[0].Cols[0].Count);   // 21 missing seats: 3 full rows and 3
            Assert.Equal("S1", miss.Blocks[0].Cols[0][0].Seats[0]);
            Assert.Equal("S3", miss.Blocks[0].Cols[0][0].Seats[1]);
        }

        [Fact]
        public void AStackedBlock_SitsUnderTheBlockBefore_InItsColumn()
        {
            var g = new HundredGroup { Seats = true };
            for (int i = 0; i < 12; i++) g.Items.Add(new HundredItem { Name = "s" + i });
            var todo = Block("TO DO LIST", Group("", 5, 1));
            todo.StackBelow = true;
            var blocks = new[] { Block("PASSENGERS", g), todo, Block("OTHER", Group("o", 1, 0)) };
            var v = HundredLayout.Build(blocks, false, 1000);
            Assert.Equal(3, v.Blocks.Count);
            Assert.Equal(0, v.Blocks[1].Col);
            Assert.True(v.Blocks[1].StackBelow);
            Assert.Equal(v.Blocks[0].Cost + 8, v.Blocks[1].Top);
            Assert.Equal(1, v.Blocks[2].Col);
            Assert.Equal(2, v.Columns);

            // The block above is complete in MISSING: the list takes the top.
            var done = new HundredGroup { Seats = true };
            done.Items.Add(new HundredItem { Name = "x", Found = true });
            var v2 = HundredLayout.Build(new[] { Block("PASSENGERS", done), todo }, true, 1000);
            Assert.Single(v2.Blocks);
            Assert.Equal(0, v2.Blocks[0].Col);
            Assert.False(v2.Blocks[0].StackBelow);
            Assert.Equal(0, v2.Blocks[0].Top);
            Assert.Equal("4", v2.Blocks[0].Count);
        }

        [Fact]
        public void Assemble_OrdersShippedFirst_ThenTheGameBlocks_ThenACustomBlock()
        {
            var l = CollectionList.FromText(null,
                "[Mine]\nThing\n[[INVENTORY STORY ITEMS]]\n[Toy]\nTorso = 1\n[[UNIQUES]]\n[Tools]\nAxe = 2\n[[STORY ITEMS]]\n[Docs]\nPaper = 3 x2\n");
            Assert.Equal("100%", l.Entries[0].Block);
            var nature = Block("NATURE GUIDE", Group("p", 2, 1));
            var empty = Block("PASSENGERS");
            var blocks = HundredLayout.Assemble(l.Entries, null, new[] { nature, empty });
            Assert.Equal(new[] { "UNIQUES", "STORY ITEMS", "INVENTORY STORY ITEMS", "NATURE GUIDE", "100%" },
                blocks.ConvertAll(b => b.Name).ToArray());
            var docs = blocks[1].Groups[0].Items[0];
            Assert.Equal("0 / 2", docs.Count);
        }

        [Fact]
        public void TimmyDrawings_AreRowsFromTheFoundIds_EightInAll()
        {
            var l = CollectionList.FromText(null, "[[INVENTORY STORY ITEMS]]\n[Timmy drawings]\nTimmy drawings = 208\n");
            var blocks = HundredLayout.Assemble(l.Entries, new[] { 9, 10 }, null);
            var items = blocks[0].Groups[0].Items;
            Assert.Equal(8, items.Count);
            Assert.Equal("2 Cave barricade", items[1].Name);
            Assert.False(items[1].Found);
            Assert.Equal("9 Vault door", items[6].Name);
            Assert.True(items[6].Found);
            Assert.True(items[7].Found);
        }

        [Fact]
        public void TheShippedList_HasTheSixBlocksItsGroupsAndTheMocksTotals()
        {
            string path = System.IO.Path.Combine(Repo(), "collectibles", "100-percent.txt");
            var l = CollectionList.FromText(null, System.IO.File.ReadAllText(path));
            Assert.Equal(new[] { "UNIQUES", "STORY ITEMS", "INVENTORY STORY ITEMS" }, new List<string>(l.Blocks).ToArray());
            var blocks = HundredLayout.Assemble(l.Entries, null, null);
            var counts = new Dictionary<string, int>();
            foreach (var b in blocks) foreach (var g in b.Groups) counts[g.Name] = g.Items.Count;
            Assert.Equal(17, counts["Tools and weapons"]);
            Assert.Equal(9, counts["Flintlock pistol"]);
            Assert.Equal(10, counts["Documents"]);
            Assert.Equal(12, counts["Photos"]);
            Assert.Equal(7, counts["Sketches and schematics"]);
            Assert.Equal(5, counts["Toy"]);
            Assert.Equal(8, counts["Timmy drawings"]);
            Assert.Equal(7, counts["Camcorder"]);
            Assert.Equal(6, counts["Cassettes"]);
            Assert.Equal(4, counts["Endgame"]);
        }

        private static string Repo()
        {
            string d = System.AppContext.BaseDirectory;
            while (d != null && !System.IO.Directory.Exists(System.IO.Path.Combine(d, "collectibles"))) d = System.IO.Path.GetDirectoryName(d);
            return d;
        }

        // ---- the held key's panel (Peek) ----------------------------------

        [Fact]
        public void Peek_UntouchedGroupIsOneLine_OpenedGroupListsMissing_CompleteGone()
        {
            var v = HundredLayout.Build(new[]
            {
                Block("A", Group("untouched", 5, 0), Group("started", 4, 1), Group("done", 3, 3)),
            }, HundredMode.Peek, 400);
            var lines = v.Blocks[0].Cols[0];
            Assert.Equal(1 + 1 + 3, lines.Count);   // shut group, open heading, 3 missing
            Assert.True(lines[0].Shut);
            Assert.Equal("UNTOUCHED", lines[0].Text);
            Assert.Equal("5", lines[0].Count);
            Assert.False(lines[1].Shut);
            Assert.Equal("3", lines[1].Count);
            Assert.Equal(HundredLineKind.Item, lines[2].Kind);
            Assert.DoesNotContain(lines, l => l.Text == "DONE");
            Assert.Equal("8", v.Blocks[0].Count);
        }

        [Fact]
        public void Peek_GroupOpensAtItsFirstFind()
        {
            var g = Group("g", 3, 0);
            Assert.True(HundredLayout.Lines(Block("A", g), HundredMode.Peek)[0].Shut);
            g.Items[1].Found = true;
            var lines = HundredLayout.Lines(Block("A", g), HundredMode.Peek);
            Assert.False(lines[0].Shut);
            Assert.Equal(3, lines.Count);   // heading and the two missing
        }

        [Fact]
        public void Peek_CompleteBlocksAreGone_AndKeepEachBlocksColumn()
        {
            var v = HundredLayout.Build(new[]
            {
                Block("A", Group("a", 2, 2)),
                Block("B", Group("b", 2, 1)),
                Block("C", Group("c", 2, 0)),
            }, HundredMode.Peek, 400);
            Assert.Equal(2, v.Blocks.Count);
            Assert.Equal("B", v.Blocks[0].Name);
            Assert.Equal(1, v.Blocks[0].Col);   // A's slot stays empty, as in MISSING
            Assert.Equal(2, v.Blocks[1].Col);
            Assert.Equal(3, v.Columns);
            Assert.Equal(6, v.Total);
            Assert.Equal(3, v.Found);
            Assert.Equal(3, v.Left);
        }

        [Fact]
        public void Peek_NamelessGroupIsAlwaysOpen_AndTallBlockTakesMoreColumns()
        {
            var seats = Group("", 4, 0);
            Assert.Equal(4, HundredLayout.Lines(Block("P", seats), HundredMode.Peek).Count);
            var v = HundredLayout.Build(new[] { Block("T", Group("big", 3, 1), Group("more", 40, 2)) }, HundredMode.Peek, 200);
            Assert.True(v.Blocks[0].Span > 1);
            Assert.Equal(v.Blocks[0].Span, v.Columns);
        }

        [Fact]
        public void TimerLines_ParseFormatToggleAndResolve()
        {
            var keys = HundredTimerLines.Parse(" TOTAL |B:A||TOTAL|G:A/one");
            Assert.Equal(new[] { "TOTAL", "B:A", "G:A/one" }, keys.ToArray());
            Assert.Equal("TOTAL|B:A|G:A/one", HundredTimerLines.Format(keys));
            Assert.False(HundredTimerLines.Toggle(keys, "B:A"));
            Assert.True(HundredTimerLines.Toggle(keys, "B:A"));
            Assert.Equal("B:A", keys[keys.Count - 1]);

            var blocks = new[] { Block("A", Group("one", 4, 3), Group("two", 2, 2)), Block("B", Group("three", 3, 0)) };
            string label; int f, t;
            Assert.True(HundredTimerLines.Resolve("TOTAL", blocks, out label, out f, out t));
            Assert.Equal("FOUND", label); Assert.Equal(5, f); Assert.Equal(9, t);
            Assert.True(HundredTimerLines.Resolve("B:A", blocks, out label, out f, out t));
            Assert.Equal("A", label); Assert.Equal(5, f); Assert.Equal(6, t);
            Assert.True(HundredTimerLines.Resolve("G:A/two", blocks, out label, out f, out t));
            Assert.Equal("TWO", label); Assert.Equal(2, f); Assert.Equal(2, t);
            Assert.False(HundredTimerLines.Resolve("G:A/gone", blocks, out label, out f, out t));
            var choices = HundredTimerLines.Choices(blocks);
            Assert.Equal("TOTAL", choices[0].Key);
            Assert.Equal(new[] { "TOTAL", "B:A", "G:A/one", "G:A/two", "B:B" }, choices.ConvertAll(c => c.Key).ToArray());
            Assert.True(choices[2].Indented);
        }

        [Fact]
        public void Split_AGroupThatFitsAColumnMovesOverWholeNotHeaderless()   // T-0934
        {
            var lines = HundredLayout.Lines(Block("X", Group("a", 3, 0), Group("b", 3, 0)), false);
            var cols = HundredLayout.Split(lines, 80, 2);
            Assert.Equal(2, cols.Count);
            Assert.Equal(4, cols[0].Count);   // a and its three items
            Assert.Equal(HundredLineKind.Group, cols[1][0].Kind);
            Assert.Equal("B", cols[1][0].Text);
            Assert.Equal(4, cols[1].Count);
        }

        [Fact]
        public void Split_AGroupTallerThanAColumnRepeatsItsHeaderOnTheNext()   // T-0934
        {
            var lines = HundredLayout.Lines(Block("X", Group("a", 5, 0)), false);
            var cols = HundredLayout.Split(lines, 50, 3);
            Assert.True(cols.Count >= 2);
            for (int c = 0; c < cols.Count; c++)
            {
                Assert.Equal(HundredLineKind.Group, cols[c][0].Kind);
                Assert.Equal("A", cols[c][0].Text);
            }
            int items = 0;
            foreach (var col in cols) foreach (var l in col) if (l.Kind == HundredLineKind.Item) items++;
            Assert.Equal(5, items);
        }
    }
}
