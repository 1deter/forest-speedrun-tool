using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0784: a notice's key (or a key cap) opens the menu at a setting, the row lit about a
    // second, then settling; the notice carries where it goes.
    public class RowLightTests
    {
        [Fact]
        public void TheRowIsLitAboutASecondThenFadesAndSettles()
        {
            RowLight l = new RowLight();
            l.Light(SettingRows.PaintMarks, 10f);
            Assert.Equal(1f, l.Alpha(SettingRows.PaintMarks, 10f));
            Assert.Equal(1f, l.Alpha(SettingRows.PaintMarks, 11f));          // lit about a second
            float mid = l.Alpha(SettingRows.PaintMarks, 10f + RowLight.HoldSeconds + RowLight.FadeSeconds * 0.5f);
            Assert.InRange(mid, 0.49f, 0.51f);                               // fading
            Assert.Equal(0f, l.Alpha(SettingRows.PaintMarks, 10f + RowLight.HoldSeconds + RowLight.FadeSeconds));
            Assert.False(l.Lit(SettingRows.PaintMarks, 13f));                // settled
            // the mock's loop: full to 35 % of 3 s, gone at 70 %
            Assert.InRange(RowLight.HoldSeconds, 1.0f, 1.1f);
            Assert.InRange(RowLight.HoldSeconds + RowLight.FadeSeconds, 2.0f, 2.2f);
        }

        [Fact]
        public void OnlyTheLitRowLightsAndOneLightReplacesTheOther()
        {
            RowLight l = new RowLight();
            Assert.Equal(0f, l.Alpha("", 0f));
            l.Light("paint.undo", 0f);                                       // a KEYS row from a key cap
            Assert.Equal(0f, l.Alpha(SettingRows.Logs, 0.5f));
            Assert.True(l.Lit("paint.undo", 0.5f));
            l.Light(SettingRows.Logs, 5f);                                   // a notice's row after it
            Assert.False(l.Lit("paint.undo", 5.5f));
            Assert.True(l.Lit(SettingRows.Logs, 5.5f));
            l.Clear();
            Assert.False(l.Lit(SettingRows.Logs, 5.5f));
        }

        [Fact]
        public void TheRowIsBroughtIntoViewOnce()
        {
            RowLight l = new RowLight();
            l.Light(SettingRows.Runs, 0f);
            Assert.False(l.TakeReveal(SettingRows.HeldProblems, 0f));
            Assert.True(l.RevealWaits(SettingRows.Runs));
            Assert.True(l.TakeReveal(SettingRows.Runs, 0f));
            Assert.False(l.TakeReveal(SettingRows.Runs, 0f));
            Assert.False(l.RevealWaits(SettingRows.Runs));
            Assert.True(l.Lit(SettingRows.Runs, 0.2f));                      // still lit after the scroll
            l.Light("", 1f);
            Assert.False(l.RevealWaits(""));
        }

        [Fact]
        public void TheClockStartsAtTheFirstDraw()
        {
            RowLight l = new RowLight();
            l.Light(SettingRows.Logs, 0f);
            Assert.True(l.TakeReveal(SettingRows.Logs, 3f));                // a slow first frame (I-0221)
            Assert.Equal(1f, l.Alpha(SettingRows.Logs, 3f + RowLight.HoldSeconds * 0.9f));
            l.Clear();
            Assert.False(l.RevealWaits(SettingRows.Logs));                  // another page dropped it
        }

        [Fact]
        public void EachNamedRowHasItsPage()
        {
            Assert.Equal(SettingsPages.General, SettingRows.PageOf(SettingRows.Runs));
            Assert.Equal(SettingsPages.General, SettingRows.PageOf(SettingRows.HeldProblems));
            Assert.Equal(SettingsPages.Paint, SettingRows.PageOf(SettingRows.PaintMarks));
            Assert.Equal(SettingsPages.Game, SettingRows.PageOf(SettingRows.Logs));
            Assert.Equal(-1, SettingRows.PageOf("paint.undo"));
            Assert.Equal(-1, SettingRows.PageOf(null));
        }

        [Fact]
        public void TheWindowKeyGoesWhereTheNewestNoticeWithATargetSays()
        {
            NoticeStack s = new NoticeStack();
            Assert.Null(s.Going(0f));
            NoticeStack.Entry a = s.Add("held", 0f, 14f, false);
            a.Kind = NoticeKind.Waits;
            a.Go = "settings"; a.GoPage = SettingsPages.General; a.GoRow = SettingRows.HeldProblems;
            NoticeStack.Entry b = s.Add("plain", 1f, 6f, false);
            Assert.Same(a, s.Going(2f));                                    // a notice with no tab is passed over
            NoticeStack.Entry c = s.Add("paint", 2f, 9f, false);
            c.Kind = NoticeKind.NotDone;
            c.Go = "settings"; c.GoPage = SettingsPages.Paint; c.GoRow = SettingRows.PaintMarks;
            Assert.Same(c, s.Going(3f));
            Assert.Equal(SettingRows.PaintMarks, s.Going(3f).GoRow);
            Assert.Equal(SettingsPages.Paint, s.Going(3f).GoPage);
            Assert.Same(a, s.Going(12f));                                   // PAINT FULL ran out first
            Assert.Null(s.Going(20f));
            // a reused entry starts with no target
            s.Expire(20f);
            NoticeStack.Entry d = s.Add("new", 21f, 6f, false);
            Assert.Equal(-1, d.GoPage);
            Assert.Equal("", d.GoRow);
            Assert.NotNull(b);
        }
    }
}
