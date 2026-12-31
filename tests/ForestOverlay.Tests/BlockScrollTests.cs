using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // Block scrolling (T-0775): whole rows per wheel step, no half row at either
    // edge, a sticky group band, the bar's block.
    public class BlockScrollTests
    {
        // Two groups of a band and 4 rows, 28 high: 10 rows, 280 in all.
        private static BlockScroll Keys(float view)
        {
            BlockScroll s = new BlockScroll();
            s.BeginRecord();
            float y = 0f;
            for (int g = 0; g < 2; g++)
            {
                int b = s.Band(0f, 400f, y, 28f, g);
                y += 28f;
                for (int r = 0; r < 4; r++) { s.Row(y); y += 28f; }
                s.EndBand(b, y);
            }
            s.Commit(y, view, 0f);
            return s;
        }

        [Fact]
        public void TheWheelMovesOneRowAndTheOffsetIsAlwaysARowsTop()
        {
            BlockScroll s = Keys(100f);
            Assert.True(s.Scrolls);
            Assert.Equal(10, s.Count);
            Assert.Equal(0f, s.Offset);
            Assert.True(s.Wheel(3f));                 // one notch
            Assert.Equal(28f, s.Offset);
            s.Wheel(6f);                              // two notches in one frame
            Assert.Equal(84f, s.Offset);
            s.Wheel(-30f);
            Assert.Equal(0f, s.Offset);
            Assert.False(s.Wheel(-3f));               // at the top: nothing moves
        }

        [Fact]
        public void TheLastRowEndsTheViewAndNoRowIsCutAtTheBottom()
        {
            BlockScroll s = Keys(100f);               // 3 whole rows (84) of 100 shown
            Assert.Equal(84f, s.ClipH);
            Assert.True(s.Shows(56f, 28f));
            Assert.False(s.Shows(84f, 28f));          // the half row is not drawn
            s.Step(99);
            // the last first row leaves the rest within 100: 280 - 196 = 84
            Assert.Equal(196f, s.Offset);
            Assert.Equal(84f, s.ClipH);
            Assert.False(s.Step(1));
        }

        [Fact]
        public void AShortFrameDoesNotScroll()
        {
            BlockScroll s = Keys(400f);
            Assert.False(s.Scrolls);
            Assert.Equal(0f, s.Offset);
            Assert.Equal(400f, s.ClipH);
            Assert.False(s.Wheel(3f));
            Assert.Equal(-1, s.Stuck(0f));
        }

        // Settings KEYS (test plan 2026-12-25): a group's last row at a column's top showed with no band.
        // With LiftLoneRows the column goes one band lower and the band stands in the room above.
        [Fact]
        public void ALoneLastRowGetsItsBandWhenTheColumnIsMovedDown()
        {
            BlockScroll s = Keys(100f);
            s.LiftLoneRows = true;
            s.First = 4;                              // group 0's last row (112) at the top, steps still follow
            Assert.Equal(112f, s.Offset);
            int b = s.Stuck(0f);
            Assert.Equal(0, s.BandTag(b));
            Assert.Equal(0f, s.StuckY(b));
            Assert.Equal(28f, s.Shift(0f));
            Assert.False(s.Covered(0f, 0f + s.Shift(0f), 28f));   // the row, drawn lower, is not under it
            s.Step(1);                                // the next band at the top: nothing moved
            Assert.Equal(0f, s.Shift(0f));
            Assert.Equal(-1, s.Stuck(0f));
            s.LiftLoneRows = false;
            s.First = 4;
            Assert.Equal(-1, s.Stuck(0f));            // off: as before (T-0887)
            Assert.Equal(0f, s.Shift(0f));
        }

        // I-1525: KEYS asked with the row's x (inside the band's padding): no row was ever under the band,
        // so a click on a stuck band rebound the key of the row hidden under it
        [Fact]
        public void ARowInsideTheBandsPaddingIsCoveredToo()
        {
            BlockScroll s = Keys(100f);
            s.Step(1);
            Assert.True(s.Covered(0f, 0f, 28f));
            Assert.True(s.Covered(10f, 0f, 28f));     // the row's x, BandPad in
            Assert.False(s.Covered(400f, 0f, 28f));   // past the band's width: another column
            Assert.False(s.Covered(10f, 28f, 28f));
        }

        // forest-ux on T-2559: in one column the lifted step drew what the step before drew (the band over
        // the second last row, the last row under it), so a notch did nothing; the wheel goes past it
        [Fact]
        public void InOneColumnTheWheelPassesTheLiftedStep()
        {
            BlockScroll s = Keys(100f);
            s.LiftLoneRows = true;
            s.First = 3;                              // the band stuck over row 3, row 4 under it
            Assert.True(s.Step(1));
            Assert.Equal(5, s.First);                 // past 4 (the same rows lifted) to the next band
            Assert.True(s.Step(-1));
            Assert.Equal(3, s.First);                 // and back past it
        }

        // gate 514 at 1920x1080 (Dev build): the left column reached the bottom, so at the last step its lone
        // last row had no room to be lifted and stood bare; the page now goes one band further
        [Fact]
        public void AColumnThatReachesTheBottomGetsTheRoomByOneMoreStep()
        {
            BlockScroll s = new BlockScroll { LiftLoneRows = true };
            s.BeginRecord();
            // left: A (band, rows 28 .. 196) to 224, B (band 224, row 252) to 280; right: a band and 9 rows to 280
            int a = s.Band(0f, 300f, 0f, 28f, 0);
            for (int r = 1; r <= 7; r++) s.Row(r * 28f);
            s.EndBand(a, 224f);
            int b = s.Band(0f, 300f, 224f, 28f, 1);
            s.Row(252f);
            s.EndBand(b, 280f);
            int c = s.Band(400f, 300f, 0f, 28f, 2);
            for (int r = 1; r <= 9; r++) s.Row(r * 28f);
            s.EndBand(c, 280f);
            s.Commit(280f, 100f, 0f);
            Assert.Equal(308f, s.Total);              // one band (28) of ground under the content
            s.Step(99);
            Assert.Equal(224f, s.Offset);             // the last step: B's band at the left's top, whole
            Assert.Equal(-1, s.Stuck(0f));
            s.Step(-1);
            Assert.Equal(196f, s.Offset);             // A's last row at the top: lifted, its band over it
            Assert.Equal(0, s.BandTag(s.Stuck(0f)));
            Assert.Equal(28f, s.Shift(0f));
            s.LiftLoneRows = false;
            s.Commit(280f, 100f, 0f);
            Assert.Equal(280f, s.Total);              // other pages: no ground added
        }

        [Fact]
        public void AtTheEndOnlyAColumnWithRoomBelowIsMovedDown()
        {
            BlockScroll s = new BlockScroll { LiftLoneRows = true };
            s.BeginRecord();
            // left: A (band, 4 rows) to 140, B (band, 2 rows) to 224; right: one band and 9 rows to 280
            int a = s.Band(0f, 300f, 0f, 28f, 0);
            for (int r = 1; r <= 4; r++) s.Row(r * 28f);
            s.EndBand(a, 140f);
            int bb = s.Band(0f, 300f, 140f, 28f, 1);
            s.Row(168f); s.Row(196f);
            s.EndBand(bb, 224f);
            int c = s.Band(400f, 300f, 0f, 28f, 2);
            for (int r = 1; r <= 9; r++) s.Row(r * 28f);
            s.EndBand(c, 280f);
            s.Commit(280f, 100f, 0f);
            s.Step(99);
            Assert.Equal(196f, s.Offset);             // the end: B's last row at the left's top
            Assert.Equal(1, s.BandTag(s.Stuck(0f)));
            Assert.Equal(28f, s.Shift(0f));           // 224 - 196 + 28 fits the 84 shown
            Assert.Equal(2, s.BandTag(s.Stuck(400f)));
            Assert.Equal(0f, s.Shift(400f));
        }

        // GENERAL at 1024x768 (tester 2026-12-25): the view ended on a band with none of its rows under it
        [Fact]
        public void TheViewNeverEndsOnABandAlone()
        {
            BlockScroll s = Keys(170f);               // 6 rows of 28 = 168 fit: band 0, its 4 rows, band 1 last
            Assert.Equal(140f, s.ClipH);              // band 1 waits: the view ends above it
            Assert.False(s.Shows(140f, 28f));
            s.Step(1);                                // its first row now fits under it
            Assert.Equal(168f, s.ClipH);
            Assert.True(s.Shows(112f, 28f));
        }

        // checker on T-2563: a lifted column stands its shift lower, so a band whose one row fitted unlifted
        // would end the view alone: the cut is made after the lift
        [Fact]
        public void ALiftedColumnIsJudgedWhereItIsDrawn()
        {
            // A: band 0, rows to 168; B: band 168, rows 196, 224; C: band 252, row 280; a view of 5 rows
            BlockScroll s = new BlockScroll { LiftLoneRows = true };
            s.BeginRecord();
            int a = s.Band(0f, 300f, 0f, 28f, 0);
            for (int r = 1; r <= 5; r++) s.Row(r * 28f);
            s.EndBand(a, 168f);
            int b = s.Band(0f, 300f, 168f, 28f, 1);
            s.Row(196f); s.Row(224f);
            s.EndBand(b, 252f);
            int c = s.Band(0f, 300f, 252f, 28f, 2);
            s.Row(280f);
            s.EndBand(c, 308f);
            s.Commit(308f, 140f, 0f);
            s.First = 5;                              // A's last row (140) at the top: lifted 28
            Assert.Equal(28f, s.Shift(0f));
            // unlifted, C's band would end the view alone at 112 and the cut would take B's second row;
            // lifted, C is below the view and both of B's rows show
            Assert.Equal(140f, s.ClipH);
            Assert.True(s.Shows(112f, 28f));
        }

        // checker round 2: with a band taller than a row (36 over rows of 28) the first row's foot is what must fit
        [Fact]
        public void ABandWaitsUntilItsFirstRowFitsWhole()
        {
            BlockScroll s = new BlockScroll { LiftLoneRows = true };
            s.BeginRecord();
            // A: band 0 (36), rows 36, 64, 92 to 120; B: band 120, rows 156, 184 to 212; C: band 212, rows 248, 276 to 304
            float[] bandAt = { 0f, 120f, 212f }, endAt = { 120f, 212f, 304f };
            for (int g = 0; g < 3; g++)
            {
                int b = s.Band(0f, 300f, bandAt[g], 36f, g);
                for (float y = bandAt[g] + 36f; y < endAt[g] - 1f; y += 28f) s.Row(y);
                s.EndBand(b, endAt[g]);
            }
            s.Commit(304f, 150f, 0f);
            s.First = 3;                              // A's last row (92) at the top: lifted 36
            Assert.Equal(92f, s.Offset);
            Assert.Equal(36f, s.Shift(0f));
            // B's band would stand at 64..100 and its first row at 100..128, past the clip of 120: B waits
            Assert.Equal(64f, s.ClipH);
        }

        // checker round 3: on two columns of other row heights the frame's tops are no column's own, so the
        // foot rule stays off there (as before T-2563) rather than leave a band alone
        [Fact]
        public void TwoColumnsOfOtherRowHeightsAreLeftAsTheyWere()
        {
            BlockScroll s = new BlockScroll();
            s.BeginRecord();
            int a = s.Band(0f, 200f, 0f, 30f, 0);
            for (int r = 1; r < 3; r++) s.Row(r * 30f);
            s.EndBand(a, 90f);
            int a2 = s.Band(0f, 200f, 90f, 30f, 1);
            s.Row(120f); s.Row(150f);
            s.EndBand(a2, 180f);
            int b = s.Band(300f, 200f, 0f, 20f, 2);
            for (int r = 1; r < 10; r++) s.Row(r * 20f);
            s.EndBand(b, 200f);
            s.Commit(200f, 145f, 0f);
            Assert.Equal(140f, s.ClipH);              // the whole rows that fit, nothing cut for a band
        }

        [Fact]
        public void TheGroupsBandSticksWhileItsGroupIsInViewAndLeavesWithIt()
        {
            BlockScroll s = Keys(100f);
            Assert.Equal(-1, s.Stuck(0f));            // in place at the top: not stuck
            s.Step(1);                                // the group's first row at the top
            int b = s.Stuck(0f);
            Assert.Equal(0, s.BandTag(b));
            Assert.Equal(0f, s.StuckY(b));
            Assert.True(s.Covered(0f, 0f, 28f));      // the row under the band is not drawn
            Assert.False(s.Covered(0f, 28f, 28f));
            Assert.False(s.Covered(400f, 0f, 28f));   // another column has no band stuck
            s.Step(2);                                // the group's last row under the one at the top
            Assert.Equal(0, s.BandTag(s.Stuck(0f)));
            s.Step(1);                                // its last row at the top: the band left with the group,
            Assert.Equal(-1, s.Stuck(0f));            // never standing empty over the next band (T-0887)
            s.Step(1);                                // the next group's band in place
            Assert.Equal(-1, s.Stuck(0f));
            s.Step(1);
            Assert.Equal(1, s.BandTag(s.Stuck(0f)));
        }

        /// The 100% tab: every column starts on a band whose line begins a gap above it, beside a column of rows.
        /// At every step each group in view has its band, stuck or where it stands (I-1324).
        [Fact]
        public void AGroupsBandIsDrawnWhereTheViewBeginsAtItsTop()
        {
            const float head = 24f, lead = 7f, band = 22f, row = 19f, view = 200f;
            BlockScroll s = new BlockScroll();
            float[] at = new float[4];
            System.Action draw = delegate
            {
                s.BeginRecord();
                s.Row(0f);                                              // the block's title
                for (int i = 0; i < 40; i++) s.Row(head + i * row);     // the seats' column
                float y = head - lead;
                for (int g = 0; g < at.Length; g++)
                {
                    at[g] = y;
                    int b = s.Band(100f, 80f, y + lead, band, g);
                    y += lead + band;
                    for (int i = 0; i < 9; i++) { s.Row(y); y += row; }
                    s.EndBand(b, y);
                }
                s.Commit(y, view, 0f);
            };
            draw();
            int atTop = 0;
            for (int first = 0; first <= s.MaxFirst; first++)
            {
                s.First = first;
                for (int g = 0; g < at.Length; g++)
                {
                    float line = at[g] - s.Offset, foot = line + lead + band;
                    if (line + lead < -0.5f || foot > s.ClipH) continue;
                    Assert.True(s.Shows(line, lead + band, lead), "step " + first + ", group " + g);
                    if (line < -0.5f) { atTop++; Assert.Equal(-1, s.Stuck(100f)); }
                }
            }
            Assert.True(atTop >= at.Length - 1);                        // the case itself was met
            Assert.False(s.Shows(-lead - 2f, lead + band, lead));       // the band's own top is cut: not drawn
        }

        [Fact]
        public void TwoColumnsRowsAtOneHeightAreOneRow()
        {
            BlockScroll s = new BlockScroll();
            s.BeginRecord();
            for (int i = 0; i < 5; i++) { s.Row(i * 28f); s.Row(i * 28f); }   // left and right column
            s.Row(5 * 28f);
            s.Commit(6 * 28f, 60f, 0f);
            Assert.Equal(6, s.Count);
        }

        [Fact]
        public void RowsOfDifferentHeightsSnapToTheirTops()
        {
            BlockScroll s = new BlockScroll();
            float[] h = { 20f, 40f, 20f, 60f, 20f };   // tops 0 20 60 80 140, total 160
            s.SetRows(h, h.Length, 70f);
            Assert.Equal(60f, s.ClipH);               // 20 + 40: the third row would be cut
            s.Wheel(3f);
            Assert.Equal(20f, s.Offset);
            Assert.Equal(60f, s.ClipH);               // 40 + 20
            s.Step(99);
            Assert.Equal(140f, s.Offset);             // the first top that leaves the rest (20) within 70: the last row whole
        }

        [Fact]
        public void AFrameWithNoRowsScrollsByItsPitch()
        {
            BlockScroll s = new BlockScroll();
            s.BeginRecord();
            s.Commit(280f, 100f, 28f);
            Assert.Equal(10, s.Count);
            s.Wheel(3f);
            Assert.Equal(28f, s.Offset);
        }

        [Fact]
        public void TheBarsBlockFollowsTheOffsetAndADragLandsOnARow()
        {
            BlockScroll s = Keys(100f);
            float off, len;
            s.Thumb(100f, 24f, out off, out len);
            Assert.Equal(0f, off);
            Assert.Equal(100f * 100f / 280f, len, 3);
            s.Step(99);
            s.Thumb(100f, 24f, out off, out len);
            Assert.Equal(100f - len, off, 3);
            s.DragTo(100f, len, 0f);
            Assert.Equal(0, s.First);
            s.DragTo(100f, len, (100f - len) * 0.5f);   // half way: 98 -> the row at 84 or 112
            Assert.True(s.Offset == 84f || s.Offset == 112f);
        }

        [Fact]
        public void RevealBringsARowIntoViewOnARowsTop()
        {
            BlockScroll s = Keys(100f);
            s.Reveal(28f, 28f);                       // already shown: stays
            Assert.Equal(0f, s.Offset);
            s.Reveal(224f, 28f);                      // far down: ~40% down the view
            Assert.Equal(168f, s.Offset);             // 224 - 40 = 184 -> the row at 168
            Assert.True(s.Shows(224f - s.Offset, 28f));
        }
        // A frame recorded control by control (Core/BlockFrame): what each control drew.
        [Fact]
        public void ShowWholeBringsAnOpenListIntoViewMovingTheLeast()
        {
            // 20 rows of 28 (560), a view of 140: rows 0-4 show
            BlockScroll s = new BlockScroll();
            float[] h = new float[20];
            for (int i = 0; i < h.Length; i++) h[i] = 28f;
            s.SetRows(h, h.Length, 140f);
            s.ShowWhole(56f, 56f);                      // already shown: stays
            Assert.Equal(0f, s.Offset);
            s.ShowWhole(84f, 112f);                     // a row at 84 and its list to 196: the least move
            Assert.Equal(56f, s.Offset);
            Assert.True(s.Shows(84f - s.Offset, 112f));
            s.ShowWhole(420f, 112f);                    // far below: its bottom at the view's bottom
            Assert.Equal(392f, s.Offset);
            Assert.True(s.Shows(420f - s.Offset, 112f));
            s.ShowWhole(28f, 56f);                      // above the view: its own row at the top
            Assert.Equal(28f, s.Offset);
            s.ShowWhole(280f, 280f);                    // taller than the view: its top shows
            Assert.Equal(280f, s.Offset);
        }

        [Fact]
        public void OverlappingSpansAreOneRowAndEachBlocksTopIsARow()
        {
            BlockScroll s = new BlockScroll();
            s.BeginRecord();
            s.Span(0f, 22f);                          // a toggle
            s.Span(24f, 44f);                         // a label...
            s.Span(28f, 48f);                         // ...and the slider under it: one block
            s.Span(52f, 74f);
            s.Span(12f, 20f);                         // drawn out of order, inside the first: nothing new
            s.Span(76f, 140f);                        // a wrapped paragraph
            s.Commit(140f, 60f, 20f);
            // 4 blocks; the paragraph (64) is taller than the view (60): steps of 20 inside it
            Assert.Equal(7, s.Count);
            Assert.Equal(0f, s.TopOf(0));
            Assert.Equal(24f, s.TopOf(1));
            Assert.Equal(52f, s.TopOf(2));
            Assert.Equal(76f, s.TopOf(3));
            Assert.Equal(96f, s.TopOf(4));
            // the bottom edge is a block's top: 52 (the block at 52 ends past 60)
            Assert.Equal(52f, s.ClipH);
            s.Step(1);
            Assert.Equal(24f, s.Offset);
        }

        [Fact]
        public void ABandFromSpansSticksAndItsHeadingIsOneRow()
        {
            BlockScroll s = new BlockScroll();
            s.BeginRecord();
            float y = 0f;
            for (int g = 0; g < 2; g++)
            {
                s.Span(y, y + 32f);                   // the band row (8 gap + heading)
                int b = s.MarkBand(0f, 300f, y, 32f, g);
                s.Span(y + 8f, y + 30f);              // the heading's label inside it
                y += 32f;
                for (int r = 0; r < 3; r++) { s.Span(y, y + 24f); y += 28f; }
                s.EndBand(b, y);
            }
            s.Commit(y, 90f, 0f);
            Assert.Equal(8, s.Count);                 // a band and 3 rows, twice: the label adds no row
            Assert.Equal(2, s.BandCount);
            s.Step(1);
            Assert.Equal(0, s.Stuck(0f));
            Assert.Equal(-1, s.Stuck(10f));           // another column: none
        }

        // A block taller than the view (I-0190): rows 0 / 30 / 630, view 400.
        private static BlockScroll Tall(float pitch)
        {
            BlockScroll s = new BlockScroll();
            s.BeginRecord();
            s.Span(0f, 30f);
            s.Span(30f, 630f);                        // a tall paragraph or nested group
            s.Span(630f, 660f);
            s.Commit(660f, 400f, pitch);
            return s;
        }

        [Fact]
        public void ABlockTallerThanTheViewScrollsThroughItselfByRowSteps()
        {
            BlockScroll s = Tall(20f);
            Assert.Equal(0f, s.Offset);
            Assert.True(s.Wheel(3f));
            Assert.Equal(30f, s.Offset);              // the tall block's top: whole-row snap still
            Assert.True(s.Wheel(3f));
            Assert.Equal(50f, s.Offset);              // one row-height step inside it
            // every part of 30..630 comes into the view on the way down
            float shownTo = 0f;
            for (int i = 0; i < 100; i++)
            {
                shownTo = System.Math.Max(shownTo, s.Offset + s.ClipH);
                if (!s.Step(1)) break;
            }
            Assert.True(shownTo >= 660f - 0.5f);
            Assert.Equal(660f, s.Offset + s.ClipH, 3);  // the end shown whole
            // the steps never go past the next block's top, which is still a row
            bool has630 = false;
            for (int i = 0; i < s.Count; i++) if (s.TopOf(i) == 630f) has630 = true;
            Assert.True(has630);
        }

        [Fact]
        public void ATallBlockStepsByTheStandardRowWithNoPitch()
        {
            BlockScroll s = Tall(0f);
            s.Step(2);
            Assert.Equal(30f + BlockScroll.StandardRow, s.Offset);
            s.Step(999);
            Assert.True(s.Offset + s.ClipH >= 660f - 0.5f);
        }

        [Fact]
        public void BlocksNoTallerThanTheViewGetNoInnerSteps()
        {
            BlockScroll s = Keys(100f);
            Assert.Equal(10, s.Count);
        }

        // the brute force of what Commit / First cache
        private static void AssertCacheMatches(BlockScroll s)
        {
            int max = 0;
            if (s.Scrolls)
            {
                max = s.Count - 1;
                for (int i = 0; i < s.Count; i++) if (s.Total - s.TopOf(i) <= s.View + 0.5f) { max = i; break; }
            }
            Assert.Equal(max, s.MaxFirst);
            int f = s.First < 0 ? 0 : s.First > max ? max : s.First;
            float off = s.Scrolls ? s.TopOf(f) : 0f;
            Assert.Equal(off, s.Offset);
            float clip = s.View;
            if (s.Scrolls)
            {
                float best = 0f;
                for (int i = 0; i <= s.Count; i++)
                {
                    float d = (i < s.Count ? s.TopOf(i) : s.Total) - off;
                    if (d <= s.View + 0.5f && d > best) best = d;
                }
                clip = best > 0f ? System.Math.Min(best, s.View) : s.View;
            }
            Assert.Equal(clip, s.ClipH);
        }

        [Fact]
        public void TheCachedOffsetClipAndLastRowMatchAFullCount()
        {
            System.Random r = new System.Random(775);
            for (int round = 0; round < 40; round++)
            {
                int n = r.Next(1, 60);
                float[] h = new float[n];
                for (int i = 0; i < n; i++) h[i] = 10f + r.Next(0, 120);
                BlockScroll s = new BlockScroll();
                s.SetRows(h, n, 50f + r.Next(0, 300));
                AssertCacheMatches(s);
                for (int k = 0; k < 30; k++)
                {
                    int pick = r.Next(4);
                    if (pick == 0) s.Wheel(r.Next(2) == 0 ? 3f : -3f);
                    else if (pick == 1) s.First = r.Next(-3, n + 3);
                    else if (pick == 2) s.Step(r.Next(-5, 6));
                    else s.Reveal(r.Next(0, (int)s.Total + 1), 20f);
                    AssertCacheMatches(s);
                }
            }
        }

        [Fact]
        public void RevealScrollsARowUnderTheStuckBandClear()
        {
            BlockScroll s = Keys(100f);
            s.Step(2);                                // the row at 56 under the stuck band
            Assert.True(s.Covered(0f, 0f, 28f));
            s.Reveal(56f, 28f);                       // without a column: counted as shown
            Assert.Equal(56f, s.Offset);
            s.Reveal(56f, 28f, 0f);                   // its column: under the band, so it moves
            Assert.False(s.Covered(0f, 56f - s.Offset, 28f));
            Assert.True(s.Shows(56f - s.Offset, 28f));
        }

        [Fact]
        public void OnlyARectWhollyUnderTheStuckBandIsHidden()
        {
            BlockScroll s = Keys(100f);
            Assert.False(s.Hidden(0f, 100f, 0f, 28f));    // nothing stuck
            s.Step(1);
            Assert.True(s.Hidden(10f, 100f, 0f, 28f));    // the row under the band
            Assert.True(s.Hidden(10f, 100f, 8f, 20f));    // a label inside it
            Assert.False(s.Hidden(10f, 100f, 20f, 28f));  // half under it: drawn
            Assert.False(s.Hidden(500f, 50f, 0f, 28f));   // right of the band
            Assert.Equal(1, s.ColumnCount);
            Assert.Equal(s.Stuck(0f), s.ColumnStuck(0));
        }

        [Fact]
        public void TheBarsLengthStaysWhileRowsOfDifferentHeightsScroll()
        {
            BlockScroll s = new BlockScroll();
            float[] h = { 20f, 40f, 20f, 60f, 20f, 30f, 50f };
            s.SetRows(h, h.Length, 70f);
            float off, len0, len;
            s.Thumb(70f, 8f, out off, out len0);
            while (s.Step(1))
            {
                s.Thumb(70f, 8f, out off, out len);
                Assert.Equal(len0, len, 3);
            }
        }

        [Fact]
        public void AFrameThatDrewNothingStepsByThePitch()
        {
            BlockScroll s = new BlockScroll();
            s.BeginRecord();
            s.Commit(100f, 50f, 20f);
            Assert.True(s.Scrolls);
            s.Step(1);
            Assert.Equal(20f, s.Offset);
        }

        [Fact]
        public void AStuckBandCoversTheRowItStandsOverSoNoHalfRowShowsUnderIt()
        {
            // a 21 high band over rows of 32.5 (Views RUN LINES): the band covers its row to the row's bottom
            BlockScroll s = new BlockScroll();
            s.BeginRecord();
            int b = s.Band(0f, 400f, 0f, 21f, 0);
            float y = 21f;
            for (int r = 0; r < 8; r++) { s.Row(y); y += 32.5f; }
            s.EndBand(b, y);
            s.Commit(y, 120f, 0f);
            s.Step(2);                                // the second row at the top: the band sticks
            int st = s.Stuck(0f);
            Assert.Equal(0, s.BandTag(st));
            Assert.Equal(32.5f, s.Cover(st), 2);
            Assert.True(s.Covered(0f, 0f, 32.5f));
            Assert.False(s.Covered(0f, 32.5f, 32.5f));    // the next row is whole, under the band's cover
            Assert.True(s.Hidden(0f, 100f, 0f, 32.5f));
        }

        [Fact]
        public void TheScrolledToTheEndStateLeavesNoEmptyBandStacked()
        {
            // two groups, the last scrolled to the end (what a wheel reaches): the first group's band is gone
            BlockScroll s = Keys(100f);
            s.Step(99);
            Assert.Equal(1, s.BandTag(s.Stuck(0f)));
            for (int i = 0; i < s.Count; i++)
            {
                s.First = i;
                int st = s.Stuck(0f);
                if (st >= 0) Assert.True(s.TopOf(s.MaxFirst) >= 0f && s.Cover(st) >= s.BandH(st));
            }
        }

        [Fact]
        public void AStuckBandsGapGivesWayToARowThatStartsInsideIt()
        {
            // a band 6 gap + 21, then a tab row of 24 and rows of 27 (the Timer page's LAYOUT): stuck over the tab row
            // it covers just that row and the gap shrinks, so the next row (Splits shown) is not hidden (T-0895)
            BlockScroll s = new BlockScroll();
            s.BeginRecord();
            int b = s.MarkBand(0f, 400f, 0f, 27f, 0, 6f);
            s.Row(0f);
            float y = 27f;
            s.Row(y); y += 24f;
            for (int r = 0; r < 8; r++) { s.Row(y); y += 27f; }
            s.EndBand(b, y);
            s.Commit(y, 100f, 0f);
            s.Step(1);                                // the tab row at the top: the band sticks over it
            int st = s.Stuck(0f);
            Assert.True(st >= 0);
            Assert.Equal(24f, s.Cover(st), 2);        // the tab row only, not the row after it
            Assert.Equal(3f, s.StuckGap(st), 2);      // 24 - the band's own 21
            Assert.False(s.Covered(0f, 24f, 27f));
        }

        [Fact]
        public void AStuckBandOfGapZeroPaintsWhereItDrew()
        {
            // a band recorded with no gap (Band, gap 0): StuckGap is 0, so the painted band starts at StuckY
            BlockScroll s = new BlockScroll();
            s.BeginRecord();
            int b = s.Band(0f, 400f, 0f, 32.5f, 0);
            float y = 32.5f;
            for (int r = 0; r < 8; r++) { s.Row(y); y += 32.5f; }
            s.EndBand(b, y);
            s.Commit(y, 100f, 0f);
            s.Step(1);
            int st = s.Stuck(0f);
            Assert.True(st >= 0);
            Assert.Equal(0f, s.StuckGap(st), 2);
            Assert.Equal(32.5f, s.Cover(st), 2);
        }

        [Fact]
        public void AStuckBandKeepsItsFullGapOverARowOfItsOwnHeight()
        {
            // the Settings KEYS record: gap 6 inside a 32.5 row, the next row at 32.5 -> the gap stays 6 (no jump)
            BlockScroll s = new BlockScroll();
            s.BeginRecord();
            s.Row(0f);
            int b = s.MarkBand(0f, 400f, 0f, 32.5f, 0, 6f);
            float y = 32.5f;
            for (int r = 0; r < 8; r++) { s.Row(y); y += 32.5f; }
            s.EndBand(b, y);
            s.Commit(y, 100f, 0f);
            s.Step(1);
            int st = s.Stuck(0f);
            Assert.True(st >= 0);
            Assert.Equal(6f, s.StuckGap(st), 2);
        }
    }
}
