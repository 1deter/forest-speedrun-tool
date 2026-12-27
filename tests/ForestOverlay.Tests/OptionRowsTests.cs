using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The game's option menus as dropdowns: the pure parts (T-0588, docs/mocks/T-0588.html rev 3).
    public class OptionRowsTests
    {
        [Fact]
        public void TheOptionMenuCarriesTheTitleOnlyWithoutTheOverlayWindowOverIt()
        {
            Assert.True(OptionRows.MenuOwnsTitle(true, false));    // Esc > OPTIONS: one title, the menu's (T-0801)
            Assert.False(OptionRows.MenuOwnsTitle(true, true));    // the overlay window is over it: its title
            Assert.False(OptionRows.MenuOwnsTitle(false, false));  // no option menu: the HUD's title line
        }

        [Fact]
        public void OnlyATwoChoiceSettingFlips()
        {
            Assert.True(OptionRows.IsFlip(2));
            Assert.False(OptionRows.IsFlip(1));
            Assert.False(OptionRows.IsFlip(3));
            Assert.False(OptionRows.IsFlip(13));
        }

        [Fact]
        public void AFlipGoesToTheOtherChoiceAndAStrayValueToTheFirst()
        {
            Assert.Equal(1, OptionRows.Flipped(0, 2));
            Assert.Equal(0, OptionRows.Flipped(1, 2));
            Assert.Equal(0, OptionRows.Flipped(-1, 2));
            Assert.Equal(-1, OptionRows.Flipped(0, 0));
        }

        [Fact]
        public void TheListKeepsTheGamesOrderAndNeverHasHeaders()
        {
            DropdownItem[] items = OptionRows.Items("Vsync", new[] { "ON", "OFF", "AUTO" });
            Assert.Equal(3, items.Length);
            Assert.Equal("ON", items[0].Text);
            Assert.Equal("AUTO", items[2].Text);
            Assert.False(items[1].Header);
            Assert.Empty(OptionRows.Items("Vsync", null));
        }

        [Fact]
        public void TheRowUnderThePointIsFoundAndHiddenRowsAreSkipped()
        {
            float[] x = { 0, 0, 0 }, y = { 0, 40, 40 }, w = { 100, 100, 100 }, h = { 30, 30, 30 };
            bool[] shown = { true, false, true };
            Assert.Equal(0, OptionRows.RowAt(x, y, w, h, shown, 3, 50, 10));
            Assert.Equal(2, OptionRows.RowAt(x, y, w, h, shown, 3, 50, 50));   // row 1 is hidden: the one under it
            Assert.Equal(-1, OptionRows.RowAt(x, y, w, h, shown, 3, 50, 35));
            Assert.Equal(-1, OptionRows.RowAt(x, y, w, h, shown, 3, 100, 10));
        }

        [Fact]
        public void ANearTheBottomPanelSlidesUpAndStaysInTheView()
        {
            Assert.Equal(100f, DropdownMath.FitTop(100f, 200f, 0f, 800f));
            Assert.Equal(596f, DropdownMath.FitTop(700f, 200f, 0f, 800f), 3);
            Assert.Equal(4f, DropdownMath.FitTop(700f, 900f, 0f, 800f), 3);
        }

        [Fact]
        public void AnOptionListNearTheBottomOpensUpwardAndAlwaysFits()
        {
            // fits under its row: opens down
            Assert.Equal(130f, DropdownMath.CoverTop(100f, 30f, 200f, 0f, 800f));
            // the last row (GRAPHICS): would run off the bottom, opens upward over the rows above (I-0207)
            Assert.Equal(500f, DropdownMath.CoverTop(700f, 30f, 200f, 0f, 800f));
            // fits neither way: kept inside the view
            float top = DropdownMath.CoverTop(300f, 30f, 700f, 0f, 800f);
            Assert.True(top >= 0f && top + 700f <= 800f);
        }

        [Fact]
        public void AnUpwardListKeepsItsSideWhileTypingShrinksIt()
        {
            // opened with 200 px near the bottom: upward
            int side = DropdownMath.CoverSide(700f, 30f, 200f, 0f, 800f);
            Assert.Equal(DropdownMath.CoverAbove, side);
            // typing shrinks it to 60 px: it would fit under now, but stays over its row, ending at its top
            Assert.Equal(640f, DropdownMath.CoverTop(side, 700f, 30f, 60f, 0f, 800f));
            // a list that opened downward stays under its row
            int down = DropdownMath.CoverSide(100f, 30f, 60f, 0f, 800f);
            Assert.Equal(DropdownMath.CoverBelow, down);
            Assert.Equal(130f, DropdownMath.CoverTop(down, 100f, 30f, 60f, 0f, 800f));
            // grown past the view on its side: kept inside the view
            float top = DropdownMath.CoverTop(DropdownMath.CoverAbove, 100f, 30f, 300f, 0f, 800f);
            Assert.True(top >= 0f && top + 300f <= 800f);
        }

        [Fact]
        public void TheDisplayRowIsWindowModeWithThreeNamedModesByIndex()
        {
            Assert.True(OptionRows.IsDisplayRow("Option - Fullscreen"));
            Assert.False(OptionRows.IsDisplayRow("Option - Vsync"));
            Assert.Equal("WINDOW MODE", OptionRows.Title("Option - Fullscreen"));
            Assert.Null(OptionRows.Title("Option - Vsync"));
            DropdownItem[] items = OptionRows.Items("Fullscreen", new[] { "ON", "OFF", "BORDERLESS WINDOWED" });
            Assert.Equal("FULLSCREEN", items[0].Text);
            Assert.Equal("WINDOWED", items[1].Text);
            Assert.Equal("BORDERLESS", items[2].Text);
            Assert.Equal("ON", OptionRows.DisplayText("Vsync", 0, "ON"));   // other rows keep the game's text
        }

        [Fact]
        public void TheTintRowIsNamedTintOneToFourAndLeavesItsSwatchAlone()
        {
            Assert.Equal("TINT 1", OptionRows.DisplayText("Ghost Tint", 0, "0"));
            Assert.Equal("TINT 4", OptionRows.DisplayText("Ghost Tint", 3, "3"));
            Assert.True(OptionRows.IsSwatchRow("Option - Ghost Tint", false));
            Assert.True(OptionRows.IsSwatchRow("Option - Anything", true));
            Assert.False(OptionRows.IsSwatchRow("Option - Language", false));
            Assert.False(OptionRows.IsSwatchRow(null, false));
        }

        [Fact]
        public void OnlyRowsWithMoreThanTwoChoicesShowAChevron()
        {
            Assert.False(OptionRows.HasCaret(2));
            Assert.False(OptionRows.HasCaret(0));
            Assert.True(OptionRows.HasCaret(3));
            Assert.True(OptionRows.HasCaret(16));
        }

        [Fact]
        public void TheGamesTitleIsCapturedOnceAndNeverOurs()
        {
            Assert.Equal("FULLSCREEN", OptionRows.GameTitle(null, "FULLSCREEN", "WINDOW MODE"));
            Assert.Null(OptionRows.GameTitle(null, "WINDOW MODE", "WINDOW MODE"));
            Assert.Equal("FULLSCREEN", OptionRows.GameTitle("FULLSCREEN", "WINDOW MODE", "WINDOW MODE"));
            Assert.Equal("FULLSCREEN", OptionRows.GameTitle("FULLSCREEN", "Other", "WINDOW MODE"));
        }

        [Fact]
        public void ADeadModuleNeverHoldsAPress()
        {
            Assert.True(OptionRows.Fresh(100, 100, 3));
            Assert.True(OptionRows.Fresh(100, 103, 3));
            Assert.False(OptionRows.Fresh(100, 104, 3));
            Assert.False(OptionRows.Fresh(-100, 5, 3));
            Assert.False(OptionRows.Fresh(200, 100, 3));   // a scene reload reset the counter
        }

        [Fact]
        public void AListGoesStaleWhenTheGamesChoicesChange()
        {
            string[] was = { "ON", "OFF", "AUTO" };
            Assert.True(OptionRows.SameChoices(new List<string> { "ON", "OFF", "AUTO" }, was));
            Assert.False(OptionRows.SameChoices(new List<string> { "AN", "AUS", "AUTO" }, was));   // LANGUAGE replaced the items
            Assert.False(OptionRows.SameChoices(new List<string> { "ON", "OFF" }, was));
            Assert.False(OptionRows.SameChoices(null, was));
        }

        [Fact]
        public void TheRowNameLosesTheGamesPrefix()
        {
            Assert.Equal("Vsync", OptionRows.Name("Option - Vsync"));
            Assert.Equal("Other", OptionRows.Name("Other"));
            Assert.Equal("?", OptionRows.Name(null));
        }

        [Fact]
        public void TheTintListShowsEachTintsSwatch()
        {
            // the game's four GhostTints, read live 2026-12-13 (T-0710), as 0xRRGGBB
            Assert.Equal(0xCBCBCB, OptionRows.Rgb(0.796f, 0.796f, 0.796f));
            Assert.Equal(0x0064C8, OptionRows.Rgb(0f, 0.392f, 0.784f));
            // a picture per tint (in game: the swatch material) takes the place of TINT n
            object[] art = { "p0", "p1", "p2", "p3" };
            DropdownItem[] items = OptionRows.Items("Option - Ghost Tint", new List<string> { "0", "1", "2", "3" }, art);
            Assert.Equal("", items[1].Text);
            Assert.Same(art[1], items[1].Art);
            Assert.Same(art[3], items[3].Art);
            // pictures unknown, or fewer than the choices: TINT n and no picture
            DropdownItem[] none = OptionRows.Items("Option - Ghost Tint", new List<string> { "0", "1" }, null);
            Assert.Equal("TINT 1", none[0].Text);
            Assert.Null(none[0].Art);
            DropdownItem[] part = OptionRows.Items("Option - Ghost Tint", new List<string> { "0", "1" }, new object[] { "p0" });
            Assert.Equal("TINT 2", part[1].Text);
            Assert.Null(part[1].Art);
        }

        [Fact]
        public void AColourByteIsClamped()
        {
            Assert.Equal(0xFF0000, OptionRows.Rgb(2f, -1f, float.NaN));
            Assert.Equal(0x000080, OptionRows.Rgb(0f, 0f, 0.5f));
        }

        [Fact]
        public void TheTintSwatchIsRaisedNotReplaced()
        {
            // Tint 2's blue (0, 0.392, 0.784): every channel scales by the same factor, so the hue stays (T-0710)
            Assert.Equal(0f, OptionRows.Boost(0f));
            Assert.Equal(0.392f * OptionRows.SwatchBoost, OptionRows.Boost(0.392f), 4);
            Assert.Equal(0f, OptionRows.Boost(float.NaN));
            Assert.Equal(0f, OptionRows.Boost(-0.5f));
            Assert.True(OptionRows.SwatchBoost > 1f);
        }
    

        [Fact]
        public void ATwoChoiceRowReadsInItsArrowsOrder()
        {
            // ON, OFF rows step right towards index 0: OFF (index 1) is the left word
            Assert.Equal(1, OptionRows.FirstWord(true));
            // OFF, ON (REGROWING TREES) and HOLD, TOGGLE step right to index + 1: index 0 at the left
            Assert.Equal(0, OptionRows.FirstWord(false));
        }

        // T-0879: every label of a row but its name is the game's value text
        [Fact]
        public void EveryLabelButTheNameIsValueText()
        {
            Assert.False(OptionRows.IsValueText("Label"));
            Assert.True(OptionRows.IsValueText("Popup List/PopupLABEL_SWITCH"));
            Assert.True(OptionRows.IsValueText("Label (1)"));
            Assert.True(OptionRows.IsValueText("Popup List/Label"));
            Assert.False(OptionRows.IsValueText(""));
        }

        // T-0879: a long value takes the row's right half rather than the game's small box
        [Fact]
        public void ALongValueTakesTheRowsRightHalf()
        {
            Assert.Equal(200f, OptionRows.ValueRoom(120f, 500f, 50f));   // half 250 - 50
            Assert.Equal(300f, OptionRows.ValueRoom(300f, 500f, 50f));   // the box is wider: kept
            Assert.Equal(0f, OptionRows.ValueRoom(-5f, 40f, 50f));
        }

        // T-2030: the recording keeps the swatch's colour, raised ones over 1 too, whatever the PC's language
        [Fact]
        public void ASwatchsColourIsReadBackFromItsText()
        {
            string text = OptionRows.SwatchText(0f, 1.176f, 2.352f, 0.0784f);
            Assert.Equal("swatch 0 1.18 2.35 0.08", text);
            Assert.Equal(new[] { 0f, 1.18f, 2.35f, 0.08f }, OptionRows.SwatchColour(text));
            Assert.Null(OptionRows.SwatchColour(null));
            Assert.Null(OptionRows.SwatchColour(""));
            Assert.Null(OptionRows.SwatchColour("swatch 1 2 3"));
            Assert.Null(OptionRows.SwatchColour("swatch 1 2 3 x"));
            Assert.Null(OptionRows.SwatchColour("ENGLISH"));
        }

        [Fact]
        public void EscWhileTypingANumberIsOursNotTheGamesBack()
        {
            Assert.True(OptionRows.EscOurs(false, true, false, -100, 50));    // typing (T-1038)
            Assert.True(OptionRows.EscOurs(false, false, false, 49, 50));     // the Esc key event just ended the typing
            Assert.True(OptionRows.EscOurs(true, false, false, -100, 50));    // a list open
            Assert.False(OptionRows.EscOurs(false, false, false, 40, 50));    // nothing of ours: the game's BACK
            Assert.True(OptionRows.EscOurs(false, false, true, -100, 50));    // this frame's Esc already taken
            Assert.True(OptionRows.EscOurs(false, false, false, 48, 50));     // 2 frames after: still ours
            Assert.False(OptionRows.EscOurs(false, false, false, 47, 50));    // 3 frames after: the game's
        }

        [Fact]
        public void AListsBlackCoversWholeThePageRowItCuts()
        {
            // I-1612 at 1920x1080: RESOLUTION's three choices (42 each) ended over FIELD OF VIEW's upper half
            float top = 155f, bottom = 281f;
            OptionRows.CoverWhole(110f, 145f, 155f, 281f, ref top, ref bottom);   // the row above: untouched
            OptionRows.CoverWhole(165f, 200f, 155f, 281f, ref top, ref bottom);   // wholly under: no change
            OptionRows.CoverWhole(268f, 303f, 155f, 281f, ref top, ref bottom);   // cut: to its own edge
            OptionRows.CoverWhole(320f, 355f, 155f, 281f, ref top, ref bottom);   // V-SYNC below: untouched
            Assert.Equal(155f, top);
            Assert.Equal(303f, bottom);
            OptionRows.CoverWhole(140f, 175f, 155f, 281f, ref top, ref bottom);   // an upward list's cut row
            Assert.Equal(140f, top);
        }
    }
}
