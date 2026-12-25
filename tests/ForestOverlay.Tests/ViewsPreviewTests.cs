using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0763 stage 2: the Views pages' layout and the PREVIEW frame's sample scenes (pure parts).
    public class ViewsPreviewTests
    {
        [Fact]
        public void OwnLine_LiveShowsPartOfIt_KeepAfterFinishAllOfIt()
        {
            // T-1002: the Live line tick changes the preview (a run going: the line so far)
            Assert.Equal(0, ViewsPreviewMath.OwnShown(false, false));
            Assert.Equal(ViewsPreviewMath.OwnLivePoints, ViewsPreviewMath.OwnShown(true, false));
            Assert.True(ViewsPreviewMath.OwnLivePoints > 1 && ViewsPreviewMath.OwnLivePoints < ViewsPreviewMath.OwnPoints);
            Assert.Equal(ViewsPreviewMath.OwnPoints, ViewsPreviewMath.OwnShown(false, true));
            Assert.Equal(ViewsPreviewMath.OwnPoints, ViewsPreviewMath.OwnShown(true, true));
        }

        [Fact]
        public void Layout_TwoColumnsAndPreview_At16x9()
        {
            ViewsLayout.Plan p = ViewsLayout.Make(1278f, 2, MenuFrame.ColW);
            Assert.Equal(2, p.Cols);
            Assert.Equal(ViewsLayout.ColW, p.Col);
            Assert.Equal(ViewsLayout.PreviewBandW, p.Preview);
            Assert.Equal(2 * (ViewsLayout.ColW + ViewsLayout.Gap), p.PreviewX);
            Assert.True(p.PreviewX + p.Preview <= 1278f);
        }

        [Fact]
        public void Layout_StacksTheColumnsAt4x3_PreviewStays()
        {
            ViewsLayout.Plan p = ViewsLayout.Make(923f, 2, MenuFrame.ColW);
            Assert.Equal(1, p.Cols);
            Assert.Equal(ViewsLayout.PreviewBandW, p.Preview);
            Assert.Equal(ViewsLayout.ColW + ViewsLayout.Gap, p.PreviewX);
        }

        [Fact]
        public void Layout_PreviewShrinksThenHides()
        {
            ViewsLayout.Plan s = ViewsLayout.Make(700f, 1, MenuFrame.ColW);
            Assert.Equal(1, s.Cols);
            Assert.Equal(700f - ViewsLayout.ColW - ViewsLayout.Gap, s.Preview);
            ViewsLayout.Plan n = ViewsLayout.Make(600f, 2, MenuFrame.ColW);
            Assert.Equal(0f, n.Preview);
            Assert.Equal(1, n.Cols);
            Assert.Equal(MenuFrame.ColW, n.Col);
            ViewsLayout.Plan tiny = ViewsLayout.Make(300f, 2, MenuFrame.ColW);
            Assert.Equal(300f, tiny.Col);
        }

        [Fact]
        public void Layout_OneColumnPageNeverAsksTwo()
        {
            Assert.Equal(1, ViewsLayout.Make(1278f, 1, MenuFrame.ColW).Cols);
            Assert.Equal(1, ViewsLayout.Make(3000f, 1, MenuFrame.ColW).Cols);
        }

        [Fact]
        public void Path_IsInsideTheFrame_AndHasAColourPerPoint()
        {
            for (int i = 0; i < ViewsPreviewMath.PathPoints; i++)
            {
                Assert.InRange(ViewsPreviewMath.PathX[i], 0f, 1f);
                Assert.InRange(ViewsPreviewMath.PathY[i], 0f, 1f);
                Assert.InRange(ViewsPreviewMath.PathBucket[i], 0, SpeedRamp.Buckets - 1);
            }
            Assert.NotEqual(ViewsPreviewMath.PathBucket[0], ViewsPreviewMath.PathBucket[ViewsPreviewMath.PathPoints / 2]);
        }

        [Fact]
        public void AheadRange_OffIsTheWholeLine_OnIsFromTheGhost()
        {
            int a, b;
            ViewsPreviewMath.AheadRange(28, 11, 42f, 5f, false, out a, out b);
            Assert.Equal(0, a); Assert.Equal(27, b);
            ViewsPreviewMath.AheadRange(28, 11, 42f, 5f, true, out a, out b);
            Assert.Equal(11, a);
            Assert.Equal(11 + 4, b);   // 42 s / 27 steps = 1.56 s a step; 5 s = 4 steps (rounded up)
            ViewsPreviewMath.AheadRange(28, 11, 42f, 60f, true, out a, out b);
            Assert.Equal(27, b);
            ViewsPreviewMath.AheadRange(28, 11, 42f, 0.1f, true, out a, out b);
            Assert.Equal(12, b);
        }

        [Fact]
        public void LineAlpha_FollowsTheBehindSetting()
        {
            Assert.Equal(0.7f, ViewsPreviewMath.LineAlpha(0.7f, false, ViewsPreviewMath.BehindHidden, 0.33f));
            Assert.Equal(0f, ViewsPreviewMath.LineAlpha(0.7f, true, ViewsPreviewMath.BehindHidden, 0.33f));
            Assert.Equal(0.7f * 0.33f, ViewsPreviewMath.LineAlpha(0.7f, true, ViewsPreviewMath.BehindFaint, 0.33f), 4);
            Assert.Equal(0.7f, ViewsPreviewMath.LineAlpha(0.7f, true, ViewsPreviewMath.BehindThrough, 0.33f));
        }

        [Fact]
        public void TheSampleLinePassesBehindTheScenery()
        {
            bool any = false, outside = false;
            for (int i = 1; i < ViewsPreviewMath.PathPoints; i++)
            {
                bool b = ViewsPreviewMath.BehindScenery(ViewsPreviewMath.PathX[i - 1], ViewsPreviewMath.PathY[i - 1], ViewsPreviewMath.PathX[i], ViewsPreviewMath.PathY[i]);
                if (b) any = true; else outside = true;
            }
            Assert.True(any);
            Assert.True(outside);
        }

        [Fact]
        public void WidthUnits_ScalesFrom1080ToTheMenu()
        {
            Assert.Equal(2.2222f, ViewsPreviewMath.WidthUnits(3f), 3);
            Assert.Equal(1f, ViewsPreviewMath.WidthUnits(1f));
        }

        [Fact]
        public void ExtraShift_AlternatesSides()
        {
            Assert.True(ViewsPreviewMath.ExtraShift(0) > 0f);
            Assert.True(ViewsPreviewMath.ExtraShift(1) < 0f);
            Assert.True(System.Math.Abs(ViewsPreviewMath.ExtraShift(2)) > System.Math.Abs(ViewsPreviewMath.ExtraShift(0)));
        }

        [Fact]
        public void MarkLines_FollowTheChosenFields()
        {
            List<string> l = new List<string>();
            ViewsPreviewMath.MarkLines(MarkSpec.Parse("off"), l);
            Assert.Empty(l);
            ViewsPreviewMath.MarkLines(MarkSpec.Parse("dot"), l);
            Assert.Empty(l);
            ViewsPreviewMath.MarkLines(MarkSpec.Parse("time,delta"), l);
            Assert.Single(l);
            Assert.Equal("0:18.2" + MarkLabels.Gap + "-0.4", l[0]);
            ViewsPreviewMath.MarkLines(MarkSpec.Parse("time,ch:Health,wrap"), l);
            Assert.Equal(2, l.Count);
            Assert.Equal("Health 100", l[1]);
            ViewsPreviewMath.MarkLines(MarkSpec.Parse("time,ch:Health,wrap,join:stats"), l);
            Assert.Single(l);
        }

        [Fact]
        public void WorldShown_TriggerSampleShowsAtTheDefaults()
        {
            // draw distance 30 m, skip bigger than 40 m, both kinds on: the orange sample is drawn
            Assert.True(ViewsPreviewMath.WorldShown(1, true, true, 30f, true, 40f));
            Assert.True(ViewsPreviewMath.WorldShown(1, false, true, 30f, true, 40f));
        }

        [Fact]
        public void WorldShown_KindDistanceAndSize()
        {
            // 0 collider 22 m / 11 m, 1 trigger 48 m / 30 m, 3 collider 110 m / 140 m
            Assert.True(ViewsPreviewMath.WorldShown(0, true, true, 60f, false, 30f));
            Assert.False(ViewsPreviewMath.WorldShown(0, false, true, 60f, false, 30f));
            Assert.False(ViewsPreviewMath.WorldShown(1, true, false, 60f, false, 30f));
            Assert.True(ViewsPreviewMath.WorldShown(1, false, true, 60f, false, 30f));
            Assert.False(ViewsPreviewMath.WorldShown(2, true, true, 60f, false, 30f));   // 85 m, past the distance
            Assert.True(ViewsPreviewMath.WorldShown(3, true, true, 120f, false, 30f));
            Assert.False(ViewsPreviewMath.WorldShown(3, true, true, 120f, true, 30f));   // too big with the limit on
            Assert.False(ViewsPreviewMath.WorldShown(9, true, true, 120f, false, 30f));
        }

        [Fact]
        public void ReplayFigure_FirstPersonHasNone()
        {
            float x, y, s; bool shown;
            ViewsPreviewMath.ReplayFigure(ReplayLook.ThirdPerson, out x, out y, out s, out shown);
            Assert.True(shown); Assert.True(s > 1f);
            ViewsPreviewMath.ReplayFigure(ReplayLook.FirstPerson, out x, out y, out s, out shown);
            Assert.False(shown);
            ViewsPreviewMath.ReplayFigure(ReplayLook.Free, out x, out y, out s, out shown);
            Assert.True(shown); Assert.True(s < 1f);
        }

        [Theory]
        [InlineData(1278f, 2)]
        [InlineData(1278f, 1)]   // REPLAY asks for one column: the rule is still drawn before PREVIEW
        [InlineData(700f, 1)]
        public void ARuleSitsBeforeThePreviewWhateverTheColumnCount(float w, int wanted)
        {
            ViewsLayout.Plan p = ViewsLayout.Make(w, wanted, MenuFrame.ColW);
            Assert.True(p.Preview > 0f);
            Assert.Equal(p.PreviewX - ViewsLayout.Gap * 0.5f, ViewsLayout.PreviewRuleX(p));
        }

        [Fact]
        public void NoPreviewNoRule()
        {
            Assert.Equal(-1f, ViewsLayout.PreviewRuleX(ViewsLayout.Make(300f, 1, MenuFrame.ColW)));
        }

        // RUN LINES preview (tester 2026-12-25): the figure stood on the label's first digit
        [Fact]
        public void TheCheckpointLabelGoesRightOfTheFigureWhereTheyMeet()
        {
            Assert.Equal(64f, ViewsPreviewMath.LabelClear(50f, 40f, 60f, 13f, 45f, 20f, 60f, 60f, 4f));   // over it: moved
            Assert.Equal(80f, ViewsPreviewMath.LabelClear(80f, 40f, 60f, 13f, 45f, 20f, 60f, 60f, 4f));   // clear: kept
            Assert.Equal(50f, ViewsPreviewMath.LabelClear(50f, 70f, 60f, 13f, 45f, 20f, 60f, 60f, 4f));   // below it: kept
            Assert.Equal(50f, ViewsPreviewMath.LabelClear(50f, 40f, 60f, 13f, 0f, 0f, 0f, 0f, 4f));      // no figure
        }
    }
}
