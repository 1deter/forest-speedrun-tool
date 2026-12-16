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
            s.Step(3);                                // the group's last row at the top
            Assert.Equal(0, s.BandTag(s.Stuck(0f)));
            s.Step(1);                                // the next group's band in place: the first leaves
            Assert.Equal(-1, s.Stuck(0f));
            s.Step(1);
            Assert.Equal(1, s.BandTag(s.Stuck(0f)));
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
            Assert.Equal(4, s.Count);
            Assert.Equal(0f, s.TopOf(0));
            Assert.Equal(24f, s.TopOf(1));
            Assert.Equal(52f, s.TopOf(2));
            Assert.Equal(76f, s.TopOf(3));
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
    }
}
