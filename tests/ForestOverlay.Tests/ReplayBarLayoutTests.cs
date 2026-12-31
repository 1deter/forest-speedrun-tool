using System;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0783 (forest-ux I-0214): the replay bar's SPEED never meets the right-hand group
    // (SPLITS / INPUTS / ACTIONS and the views) at 1920 x 1080, 1366 x 768 or 1024 x 768.
    // Widths estimated as the game draws them: bold capitals ~0.7 em, the font size the
    // mock's 1080 p size times height / 1080, never under 11 px (Core/ModeHud).
    public class ReplayBarLayoutTests
    {
        private static float Px(float px1080, float s) { return Math.Max(11f, (float)Math.Round(px1080 * s)); }
        private static float W(string text, float px1080, float s) { return (float)Math.Ceiling(text.Length * 0.7f * Px(px1080, s)); }
        private static float Cap(string text, float s) { return W(text, 14f, s) + (float)Math.Round(16f * s); }

        private static ReplayBarLayout Bar(int screenW, int screenH, bool hints, string action, string speed)
        {
            float s = KeyRowLayout.Scale(screenH);
            ReplayBarLayout b = new ReplayBarLayout();
            b.S = s;
            b.Left = (float)Math.Round(40f * s);
            b.Right = screenW - b.Left;
            b.ClockW = W("0:42.10", 18f, s);
            b.TotalW = W("/ 1:31.86", 18f, s);
            b.ActionW = action == null ? 0f : W(action, 16f, s);
            b.SpeedWordW = W("SPEED", 18f, s);
            b.SpeedW = W(speed, 18f, s);
            for (int i = 0; i < 3; i++) { b.ShowW[i] = W(ReplayBar.ShowWords[i], 18f, s); b.ShowCapW[i] = Cap((i + 1).ToString(), s); }
            for (int i = 0; i < b.ViewW.Length; i++) b.ViewW[i] = W(ReplayBar.ViewWords[i], 18f, s);
            b.ViewCapW = Cap("V", s);
            b.Hints = hints;
            b.Place();
            return b;
        }

        private static void NothingTouches(ReplayBarLayout b)
        {
            Assert.True(b.RightX >= b.Left, "the right group starts off screen");
            Assert.True(b.RightX + b.RightW <= b.Right + 0.5f, "the right group runs off the right edge");
            Assert.True(b.SpeedX >= b.LeftEnd(b.Action), "SPEED meets the clock / action");
            Assert.True(b.SpeedX + b.SpeedWidth <= b.Right, "SPEED runs off the right edge");
            if (!b.TwoRows) Assert.True(b.SpeedX + b.SpeedWidth < b.RightX, "SPEED meets the right group");
        }

        [Theory]
        [InlineData(1920, 1080)]
        [InlineData(1366, 768)]
        [InlineData(1024, 768)]
        [InlineData(1728, 1080)]
        [InlineData(2560, 1664)]
        [InlineData(800, 768)]
        public void Speed_never_meets_the_right_group(int w, int h)
        {
            foreach (bool hints in new[] { true, false })
                foreach (string speed in new[] { "1\u00d7", "0.25\u00d7" })
                    foreach (string action in new[] { null, "PLACED STICK \u00d73", "PICKED UP REBREATHER \u00d712" })
                        NothingTouches(Bar(w, h, hints, action, speed));
        }

        [Fact]
        public void At_1080p_one_row_with_its_caps_as_the_mock()
        {
            ReplayBarLayout b = Bar(1920, 1080, true, "PLACED STICK \u00d73", "0.25\u00d7");
            Assert.False(b.TwoRows);
            Assert.True(b.Caps);
            Assert.True(b.Action);
        }

        // T-0923: the bar keeps its full size at 16:10 (only the key row shrinks): one row, its caps shown.
        [Theory]
        [InlineData(1728, 1080)]
        [InlineData(2560, 1664)]
        public void At_16_10_one_row_with_its_caps(int w, int h)
        {
            ReplayBarLayout b = Bar(w, h, true, null, "0.25\u00d7");
            Assert.False(b.TwoRows);
            Assert.True(b.Caps);
        }

        [Fact]
        public void On_a_narrow_screen_the_right_group_takes_its_own_row()
        {
            ReplayBarLayout b = Bar(800, 768, true, "PLACED STICK \u00d73", "0.25\u00d7");
            Assert.True(b.TwoRows);
            Assert.True(b.Caps);   // back on its own row, where they fit
        }

        [Fact]
        public void The_caps_go_before_the_row_does()
        {
            // A right group that fits only without its caps: one row, no caps.
            ReplayBarLayout b = new ReplayBarLayout { S = 1f, Left = 0f, Right = 1000f, ClockW = 100f, TotalW = 100f, SpeedWordW = 60f, SpeedW = 40f, ViewCapW = 30f };
            for (int i = 0; i < 3; i++) { b.ShowW[i] = 40f; b.ShowCapW[i] = 30f; }
            for (int i = 0; i < b.ViewW.Length; i++) b.ViewW[i] = 81f;
            // without caps: 3*40 + 2*22 + 26 + 2*81 + 22 = 374 -> starts 626; with: + 4 * 40 = 534 -> 466
            // SPEED centred: (1000 - 108) / 2 = 446 .. 554
            b.Place();
            Assert.False(b.TwoRows);
            Assert.False(b.Caps);
            Assert.Equal(626f, b.RightX);
        }

        [Fact]
        public void Actions_greys_with_its_reason_when_the_list_cannot_show()
        {
            Assert.Null(ReplayBar.ActionsBlocked(true, false, true));
            Assert.Contains("SPLITS", ReplayBar.ActionsBlocked(false, false, true));
            Assert.Contains("recording", ReplayBar.ActionsBlocked(true, true, true));
            Assert.Contains("recording", ReplayBar.ActionsBlocked(false, true, true));
        }

        // T-1251: an online run is watched with Timing off; the timer that lists them is gone.
        [Fact]
        public void Splits_and_actions_grey_with_Timing_off()
        {
            Assert.Null(ReplayBar.SplitsBlocked(true));
            Assert.Contains("Timing is off", ReplayBar.SplitsBlocked(false));
            Assert.Contains("Timing is off", ReplayBar.ActionsBlocked(true, false, false));
        }

        [Fact]
        public void Every_word_the_bar_measured_is_laid_out()
        {
            // The bar copied four views after there were three, and WATCH broke on its first draw (2026-12-22).
            float[] show = new float[ReplayBar.ShowWords.Length], caps = new float[ReplayBar.ShowWords.Length], views = new float[ReplayBar.ViewWords.Length];
            for (int i = 0; i < show.Length; i++) { show[i] = 10f + i; caps[i] = 20f + i; }
            for (int i = 0; i < views.Length; i++) views[i] = 30f + i;
            ReplayBarLayout b = new ReplayBarLayout();
            b.TakeWords(show, caps, views);
            Assert.Equal(show, b.ShowW);
            Assert.Equal(caps, b.ShowCapW);
            Assert.Equal(views, b.ViewW);
        }

        [Fact]
        public void The_views_are_the_player_and_the_free_cam()
        {
            Assert.Equal(new[] { "PLAYER", "FREE CAM" }, ReplayBar.ViewWords);
            foreach (ReplayView v in System.Enum.GetValues(typeof(ReplayView)))
                Assert.Equal(v == ReplayView.Free ? "FREE CAM" : "PLAYER", ReplayBar.ViewWords[ReplayBar.WordOf(v)]);
        }

        // --- the game's dial (T-1609) ---

        [Fact]
        public void A_row_level_with_the_dial_ends_a_gap_before_it()
        {
            // 1080 p: the dial from x 1646, y 840 to 1018; the track's band 1008 to 1040
            Assert.Equal(1632f, ReplayBarLayout.RightBefore(40f, 1880f, 1008f, 1040f, true, 1646f, 840f, 1018f, 14f));
        }

        [Fact]
        public void A_row_under_or_over_the_dial_keeps_its_end()
        {
            Assert.Equal(1880f, ReplayBarLayout.RightBefore(40f, 1880f, 1034f, 1062f, true, 1646f, 840f, 1018f, 14f));
            Assert.Equal(1880f, ReplayBarLayout.RightBefore(40f, 1880f, 700f, 800f, true, 1646f, 840f, 1018f, 14f));
        }

        [Fact]
        public void No_dial_or_one_right_of_the_row_or_one_that_would_take_half_the_row_changes_nothing()
        {
            Assert.Equal(1880f, ReplayBarLayout.RightBefore(40f, 1880f, 1008f, 1040f, false, 1646f, 840f, 1018f, 14f));
            Assert.Equal(1880f, ReplayBarLayout.RightBefore(40f, 1880f, 1008f, 1040f, true, 1900f, 840f, 1018f, 14f));
            Assert.Equal(1880f, ReplayBarLayout.RightBefore(40f, 1880f, 1008f, 1040f, true, 900f, 840f, 1018f, 14f));
        }

        [Theory]
        [InlineData(1080f, 12f, 1f, 2f)]
        [InlineData(960f, 11f, 1f, 2f)]
        [InlineData(768f, 11f, 1f, 5f)]
        public void A_marks_count_keeps_clear_of_the_cap_below_it(float screenH, float font, float ring, float lift)
        {
            float s = screenH / 1080f, line = System.Math.Max((float)System.Math.Round(12f * s), font + 2f);
            Assert.Equal(lift, ReplayBarLayout.CountLift(s, font, line, ring));
        }

        [Fact]
        public void A_marks_label_goes_over_the_key_row_only_where_the_row_reaches()
        {
            Assert.True(ReplayBarLayout.LabelMeetsRow(1300f, 330f, 46f, 1630f, 16f));    // FREE CAM at 1920
            Assert.True(ReplayBarLayout.LabelMeetsRow(1310f, 330f, 46f, 1300f, 16f));    // too close
            Assert.False(ReplayBarLayout.LabelMeetsRow(1400f, 230f, 46f, 1300f, 16f));   // PLAYER's shorter row
            Assert.False(ReplayBarLayout.LabelMeetsRow(100f, 330f, 0f, 0f, 16f));        // no keys shown
        }

        [Fact]
        public void The_dial_line_waits_for_a_second_reading_after_a_size_change()
        {
            Assert.False(ReplayBarLayout.DialLineDue(4, 0, true, 0f));
            Assert.True(ReplayBarLayout.DialLineDue(4, 0, true, 1f));
            Assert.False(ReplayBarLayout.DialLineDue(4, 4, true, 1f));    // once
            Assert.True(ReplayBarLayout.DialLineDue(2, 0, false, 0f));    // the HUD is off: at once
            Assert.False(ReplayBarLayout.DialLineDue(1, 0, false, 5f));
        }

        [Fact]
        public void Only_a_box_at_the_lower_right_counts_as_the_dial()
        {
            Assert.True(ReplayBarLayout.DialPlausible(1646f, 840f, 1824f, 1018f, 1920f, 1080f));
            Assert.True(ReplayBarLayout.DialPlausible(1170f, 600f, 1298f, 724f, 1366f, 768f));
            Assert.False(ReplayBarLayout.DialPlausible(100f, 840f, 280f, 1018f, 1920f, 1080f));      // at the left
            Assert.False(ReplayBarLayout.DialPlausible(1646f, 100f, 1824f, 280f, 1920f, 1080f));     // at the top
            Assert.False(ReplayBarLayout.DialPlausible(1000f, 840f, 1824f, 1018f, 1920f, 1080f));    // too wide
            Assert.False(ReplayBarLayout.DialPlausible(1646f, 840f, 2400f, 1018f, 1920f, 1080f));    // off the screen
            Assert.False(ReplayBarLayout.DialPlausible(1824f, 840f, 1824f, 1018f, 1920f, 1080f));    // no size
            Assert.False(ReplayBarLayout.DialPlausible(float.NaN, 840f, 1824f, 1018f, 1920f, 1080f));
        }

        // --- the dial moves up (T-2652) ---

        [Fact]
        public void The_dial_goes_up_by_what_its_lower_edge_is_inside_the_bars_room()
        {
            // 1080 p: its lower edge 62 px above the bottom, the bar's room 112 px
            Assert.Equal(50f, ReplayBarLayout.DialLift(1018f, 1080f, 112f));
            Assert.Equal(25f, ReplayBarLayout.DialLift(1018f, 1080f, 86.2f));    // the bar fading: part of the way, whole pixels
        }

        [Fact]
        public void A_dial_clear_already_or_no_room_to_clear_is_not_moved()
        {
            Assert.Equal(0f, ReplayBarLayout.DialLift(900f, 1080f, 112f));
            Assert.Equal(0f, ReplayBarLayout.DialLift(1018f, 1080f, 0f));
            Assert.Equal(0f, ReplayBarLayout.DialLift(1018f, 0f, 112f));
            Assert.Equal(0f, ReplayBarLayout.DialLift(float.NaN, 1080f, 112f));
        }

        [Fact]
        public void The_dial_never_goes_up_more_than_a_third_of_the_screen()
        {
            Assert.Equal(360f, ReplayBarLayout.DialLift(1018f, 1080f, 900f));
        }
    }
}
