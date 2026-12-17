using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The 100% tab fitted to its width (T-0752, run 41 F2 / F3 / held panel).
    public class HundredFitTests
    {
        // A font whose letters are 0.55 (item) / 0.62 (bold) of its size wide.
        private sealed class Fake : IHundredMeter
        {
            public float Width(string text, HundredFont font, int px)
            {
                return text.Length * px * (font == HundredFont.Item ? 0.55f : 0.62f);
            }
        }

        private static readonly Fake Meter = new Fake();

        private static HundredGroup Group(string name, int n, string prefix, int found)
        {
            HundredGroup g = new HundredGroup { Name = name };
            for (int i = 0; i < n; i++)
                g.Items.Add(new HundredItem { Name = prefix + " ITEM NUMBER " + i, Found = i < found, Count = i == 1 ? "1 / 2" : null });
            return g;
        }

        // Six blocks like the shipped tab: 26 + 38 + 30 + 44 items, 43 seats, 21 tasks.
        private static List<HundredBlock> Tab()
        {
            HundredBlock u = new HundredBlock { Name = "UNIQUES" };
            u.Groups.Add(Group("Tools and weapons", 17, "tool", 16)); u.Groups.Add(Group("Flintlock", 9, "gun part", 1));
            HundredBlock s = new HundredBlock { Name = "STORY ITEMS" };
            s.Groups.Add(Group("Documents", 10, "document", 7)); s.Groups.Add(Group("Photos", 12, "photo", 7));
            s.Groups.Add(Group("Magazines", 3, "magazine", 0)); s.Groups.Add(Group("Sketches and schematics", 5, "sketch", 2));
            s.Groups.Add(Group("Caches", 8, "cache", 4));
            HundredBlock i = new HundredBlock { Name = "INVENTORY STORY ITEMS" };
            i.Groups.Add(Group("Toy", 5, "toy", 3)); i.Groups.Add(Group("Cassettes", 6, "cassette", 1)); i.Groups.Add(Group("Endgame", 4, "artifact", 2));
            i.Groups.Add(Group("Timmy drawings", 8, "drawing", 5)); i.Groups.Add(Group("Camcorder", 7, "tape", 5));
            HundredBlock n = new HundredBlock { Name = "NATURE GUIDE" };
            n.Groups.Add(Group("Plant life 1", 9, "plant", 5)); n.Groups.Add(Group("Plant life 2", 9, "flower", 7));
            n.Groups.Add(Group("Animals 1", 9, "animal", 8)); n.Groups.Add(Group("Animals 2", 8, "bird", 7)); n.Groups.Add(Group("Animals 3", 9, "fish", 6));
            HundredBlock p = new HundredBlock { Name = "PASSENGERS" };
            HundredGroup seats = p.Group(""); seats.Seats = true;
            for (int r = 1; r <= 8; r++)
                foreach (char c in "ABCDE") if (seats.Items.Count < 43) seats.Items.Add(new HundredItem { Name = r + c.ToString(), Found = seats.Items.Count < 33 });
            HundredBlock t = new HundredBlock { Name = "TO DO LIST", StackBelow = true };
            HundredGroup tg = t.Group("");
            for (int k = 0; k < 21; k++) tg.Items.Add(new HundredItem { Name = "task " + k, Found = k < 18 });
            return new List<HundredBlock> { u, s, i, n, p, t };
        }

        // The room under the heading row in mock pixels at the three screens of run 41.
        public static IEnumerable<object[]> Screens()
        {
            yield return new object[] { 1728f, 770f };   // 1920x1080
            yield return new object[] { 1727f, 770f };   // 1366x768 (16:9: the same in mock pixels)
            yield return new object[] { 1246f, 738f };   // 1024x768
        }

        private static void NoOverflow(HundredView v, HundredPlan plan)
        {
            int gp = HundredLayout.FontPx(HundredFont.Group, v.Size), ip = HundredLayout.FontPx(HundredFont.Item, v.Size);
            int sp = HundredLayout.FontPx(HundredFont.Seat, v.Size), bp = HundredLayout.FontPx(HundredFont.Block, v.Size);
            foreach (HundredBlockView b in v.Blocks)
            {
                Assert.True(b.X >= 0f && b.X + b.W <= v.Width + 0.5f, b.Name + " inside the view");
                Assert.True(Meter.Width(b.Title, HundredFont.Block, bp) + Meter.Width(b.Count, HundredFont.Block, bp) <= b.W + 0.5f, b.Name + " heading");
                foreach (List<HundredLine> col in b.Cols)
                    foreach (HundredLine l in col)
                    {
                        if (l.Kind == HundredLineKind.Seats)
                        {
                            for (int s = 0; s < l.SeatCount; s++)
                                {
                                Assert.True(Meter.Width(l.Seats[s], HundredFont.Seat, sp) <= b.SeatStride + 0.5f, "seat " + l.Seats[s] + " clear of the next");
                                Assert.True(l.Seats[s].IndexOf(HundredLayout.Ellipsis, System.StringComparison.Ordinal) < 0, "seat " + l.Seats[s] + " whole, not cut");
                            }
                            Assert.True(7f + l.SeatCount * b.SeatStride <= b.SubW + 8f, "seat row inside the column");
                            continue;
                        }
                        float w = 2f * HundredLayout.LinePad + Meter.Width(l.Text, l.Kind == HundredLineKind.Group ? HundredFont.Group : HundredFont.Item,
                                                                         l.Kind == HundredLineKind.Group ? gp : ip);
                        if (l.Count != null) w += HundredLayout.CountGap + Meter.Width(l.Count, HundredFont.Group, gp);
                        Assert.True(w <= b.SubW + 0.5f, b.Name + ": '" + l.Text + "' fits its column (" + w + " > " + b.SubW + ")");
                    }
            }
        }

        // The tab's pitch is the mock's (T-0892, T-0712-lists #body rules, measured at 1920 x 1080): an item 19 px,
        // a group's head 24 px under a 7 px gap, a block's head 28 px.
        [Fact]
        public void TheTabDrawsTheMocksPitch()
        {
            Assert.Equal(19f, HundredLayout.ItemCost * HundredLayout.TabRowPx, 3);
            Assert.Equal(19f, HundredLayout.TabItemPx, 3);
            Assert.InRange(HundredLayout.GroupCost * HundredLayout.TabRowPx, 30f, 31f);   // 24 head + 7 gap (30.4)
            Assert.InRange(HundredLayout.TabGroupLead, 6f, 7f);
            // one block, a group of 3 and one of 2: 28 head + (16 + 30 + 16 + 20) units * 1.9
            HundredBlock b = new HundredBlock { Name = "B" };
            b.Groups.Add(Group("a", 3, "x", 0)); b.Groups.Add(Group("b", 2, "y", 0));
            HundredView v = HundredLayout.Build(new List<HundredBlock> { b }, HundredMode.All, 1000);
            Assert.Single(v.Blocks);
            // the column starts on a band, which has no gap above it: 6.4 px of the first group's 30.4 are not drawn
            float want = HundredLayout.TabHeadPx + (16 + 30 + 16 + 20) * HundredLayout.TabRowPx - HundredLayout.TabGroupLead;
            Assert.Equal(want, HundredLayout.TabNeed(v), 2);
            // the plan counts a room taller by what the head's units over-count (22 units * 1.9 - 28 = 13.8 px), at the tab's pitch
            Assert.Equal(13.8f, HundredLayout.TabHeadSave, 2);
            Assert.Equal(866.3f, HundredLayout.TabRoom(770f), 1);
        }

        [Fact]
        public void AStackedBlockSitsTwentyFivePxUnderTheOneAbove()
        {
            HundredBlock a = new HundredBlock { Name = "A" }; a.Groups.Add(Group("a", 4, "x", 0));
            HundredBlock c = new HundredBlock { Name = "C", StackBelow = true }; c.Groups.Add(Group("", 2, "y", 0));
            HundredView v = HundredLayout.Build(new List<HundredBlock> { a, c }, HundredMode.All, 1000);
            Assert.Equal(2, v.Blocks.Count);
            Assert.True(v.Blocks[1].StackBelow);
            // the 7 px after a group and the 18 px gap, the mock's 25
            Assert.Equal(25f, HundredLayout.TabBlockTop(v, 1) - HundredLayout.TabBlockHeight(v.Blocks[0]), 2);
        }

        [Theory]
        [MemberData(nameof(Screens))]
        public void Plan_EveryBlockFitsTheBody_AndSlotsDoNotOverlap(float width, float height)
        {
            List<HundredBlock> blocks = Tab();
            HundredPlan plan = HundredLayout.MakePlan(blocks, width, height, Meter);
            Assert.InRange(plan.Size, HundredLayout.SizeMin, HundredLayout.SizeMax);
            float end = 0f;
            for (int b = 0; b < blocks.Count; b++)
            {
                if (blocks[b].StackBelow) { Assert.Equal(plan.X[b - 1], plan.X[b]); continue; }
                Assert.True(plan.X[b] >= end - 0.5f, "slot " + b + " starts after the one before");
                Assert.True(plan.W[b] >= HundredLayout.MinSub);
                end = plan.X[b] + plan.W[b] + HundredLayout.BlockGap;
            }
            Assert.True(end - HundredLayout.BlockGap <= width + 0.5f, "the slots fit the body: " + end + " vs " + width);
            Assert.True(plan.NatExtent <= width + 0.5f);
        }

        [Theory]
        [MemberData(nameof(Screens))]
        public void AllMissingAndPeek_NothingOverflowsItsSlot_AndMissingFillsTheSlot(float width, float height)
        {
            List<HundredBlock> blocks = Tab();
            HundredPlan plan = HundredLayout.MakePlan(blocks, width, height, Meter);
            HundredView all = HundredLayout.Fit(blocks, HundredMode.All, plan, Meter, false);
            HundredView miss = HundredLayout.Fit(blocks, HundredMode.Missing, plan, Meter, false);
            HundredView peek = HundredLayout.Fit(blocks, HundredMode.Peek, plan, Meter, true);
            NoOverflow(all, plan); NoOverflow(miss, plan); NoOverflow(peek, plan);
            foreach (HundredBlockView b in miss.Blocks)
            {
                // The slot is the one ALL gave; the columns together fill it.
                Assert.Equal(plan.X[b.Index], b.X, 2);
                Assert.Equal(plan.W[b.Index], b.W, 2);
                Assert.Equal(b.W, b.Cols.Count * b.SubW + (b.Cols.Count - 1) * HundredLayout.ColGap, 2);
            }
            foreach (HundredBlockView b in peek.Blocks) Assert.True(b.X + b.W <= width + 0.5f);
            Assert.True(peek.Width <= width + 0.5f);
        }

        // T-0909: a plan made while the list was read in part (3 blocks) is not one for 6
        [Fact]
        public void APlanCoversOnlyTheBlocksItWasMadeFor()
        {
            List<HundredBlock> blocks = Tab();
            HundredPlan few = HundredLayout.MakePlan(blocks.GetRange(0, 3), 1728f, 770f, Meter);
            Assert.True(few.Covers(3));
            Assert.False(few.Covers(blocks.Count));
            Assert.True(HundredLayout.MakePlan(blocks, 1728f, 770f, Meter).Covers(blocks.Count));
            Assert.False(new HundredPlan().Covers(0 + 1));
        }

        [Fact]
        public void MissingBlockWithFewerColumns_GetsOneWiderColumn_NotAHalfWidthOne()
        {
            List<HundredBlock> blocks = Tab();
            HundredPlan plan = HundredLayout.MakePlan(blocks, 1728f, 770f, Meter);
            HundredView all = HundredLayout.Fit(blocks, HundredMode.All, plan, Meter, false);
            HundredView miss = HundredLayout.Fit(blocks, HundredMode.Missing, plan, Meter, false);
            for (int b = 0; b < all.Blocks.Count; b++)
            {
                HundredBlockView a = all.Blocks[b];
                HundredBlockView m = miss.Blocks.Find(x => x.Index == a.Index);
                if (m == null || a.Cols.Count < 2 || m.Cols.Count >= a.Cols.Count) continue;
                Assert.True(m.SubW > a.SubW, a.Name + " keeps its slot with a wider column");
                return;
            }
        }

        [Fact]
        public void LongNames_AreCutWithAnEllipsis_OnlyAfterTheSizeFloor()
        {
            // A narrow body: the size goes down to the floor, then names are cut.
            List<HundredBlock> blocks = Tab();
            HundredPlan narrow = HundredLayout.MakePlan(blocks, 700f, 700f, Meter);
            Assert.Equal(HundredLayout.SizeMin, narrow.Size);
            Assert.False(narrow.Fits);
            HundredView v = HundredLayout.Fit(blocks, HundredMode.All, narrow, Meter, false);
            bool cut = false;
            foreach (HundredBlockView b in v.Blocks)
                foreach (List<HundredLine> col in b.Cols)
                    foreach (HundredLine l in col)
                        if (l.Kind == HundredLineKind.Item && l.Text != l.Full)
                        {
                            cut = true;
                            Assert.EndsWith(HundredLayout.Ellipsis, l.Text);
                            Assert.StartsWith(l.Text.Substring(0, l.Text.Length - 1).TrimEnd(), l.Full);
                        }
            Assert.True(cut);
            // A roomy body keeps the full size and cuts nothing.
            HundredPlan wide = HundredLayout.MakePlan(blocks, 5000f, 770f, Meter);
            Assert.Equal(HundredLayout.SizeMax, wide.Size);
            Assert.True(wide.Fits);
            HundredView w = HundredLayout.Fit(blocks, HundredMode.All, wide, Meter, false);
            foreach (HundredBlockView b in w.Blocks)
                foreach (List<HundredLine> col in b.Cols)
                    foreach (HundredLine l in col) Assert.Equal(l.Full, l.Text);
        }

        [Fact]
        public void Cut_StopsAtACharacterBoundary_AndKeepsAWholeShortName()
        {
            Assert.Equal("RUSTY AXE", HundredLayout.Cut("RUSTY AXE", 200f, HundredFont.Item, 13, Meter));
            string s = HundredLayout.Cut("TENNIS RACKET", 50f, HundredFont.Item, 13, Meter);
            Assert.EndsWith(HundredLayout.Ellipsis, s);
            Assert.True(Meter.Width(s, HundredFont.Item, 13) <= 50f);
            Assert.Equal(HundredLayout.Ellipsis, HundredLayout.Cut("TENNIS RACKET", 1f, HundredFont.Item, 13, Meter));
            // Never between the halves of a surrogate pair.
            string pair = "AB😀CD";
            string c = HundredLayout.Cut(pair, Meter.Width("AB😀", HundredFont.Item, 13) + 0.1f, HundredFont.Item, 13, Meter);
            Assert.DoesNotContain("\uD83D" + HundredLayout.Ellipsis, c);
        }

        [Fact]
        public void SeatGeometry_SeatsPerRowFollowTheColumn_NeverOverlapping()
        {
            float gap;
            Assert.Equal(6, HundredLayout.SeatGeometry(300f, 22f, out gap));
            for (float w = 20f; w < 220f; w += 7f)
            {
                int n = HundredLayout.SeatGeometry(w, 22f, out gap);
                Assert.InRange(n, 1, 6);
                Assert.InRange(gap, 3f, 6f);
                if (n > 1) Assert.True(7f + n * 22f + (n - 1) * gap <= w + 0.01f, "n=" + n + " in " + w);
            }
        }

        [Fact]
        public void TheSeatBlock_ShrinksItsRows_InANarrowColumn_AndStillFits()
        {
            List<HundredBlock> blocks = Tab();
            HundredPlan plan = HundredLayout.MakePlan(blocks, 700f, 700f, Meter);
            int seatsBlock = 4;
            Assert.True(plan.Spr[seatsBlock] < HundredLayout.SeatsPerRow);
            HundredView v = HundredLayout.Fit(blocks, HundredMode.All, plan, Meter, false);
            foreach (HundredBlockView b in v.Blocks)
                if (b.Index == seatsBlock)
                    foreach (List<HundredLine> col in b.Cols)
                        foreach (HundredLine l in col) Assert.True(l.SeatCount <= plan.Spr[seatsBlock]);
        }

        [Fact]
        public void LowerText_GivesShorterRows_SoFewerColumns()
        {
            List<HundredBlock> blocks = Tab();
            HundredPlan big = HundredLayout.MakePlan(blocks, 5000f, 770f, Meter);
            HundredPlan small = HundredLayout.MakePlan(blocks, 700f, 770f, Meter);
            Assert.True(small.Cap > big.Cap);
        }

        [Fact]
        public void NatureEntriesWithNoPage_AreNotInTheGuide()
        {
            int[] ids = PageGrouping.PageIds(new List<int[]>
            {
                new[] { 1, 2, 10, 101 }, null, new[] { 1, 2, 20, 201 },
            });
            Assert.Equal(new[] { 0, 2 }, PageGrouping.OnPage(ids));
            Assert.Empty(PageGrouping.OnPage(new int[] { 0, 0 }));
        }
    }
}
