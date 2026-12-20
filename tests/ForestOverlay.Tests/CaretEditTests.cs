using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The kit's boxless typed value and slider number (T-0773).
    public class CaretEditTests
    {
        [Fact]
        public void TypingAddsLettersAndBackspaceTakesTheLast()
        {
            CaretEdit e = new CaretEdit();
            e.Begin(1, "Deter", false);
            Assert.True(e.Is(1));
            Assert.Equal("Deter", e.Text);
            Assert.Equal(CaretEdit.Result.Typed, e.Key(false, false, false, 's'));
            Assert.Equal("Deters", e.Text);
            Assert.Equal(CaretEdit.Result.Typed, e.Key(false, false, true, '\0'));
            Assert.Equal(CaretEdit.Result.Typed, e.Key(false, false, true, '\0'));
            Assert.Equal("Dete", e.Text);
        }

        [Fact]
        public void EscPutsBackWhatWasThereAndEnterKeepsWhatWasTyped()
        {
            CaretEdit e = new CaretEdit();
            e.Begin(2, "m/s", false);
            e.Key(false, false, true, '\0');
            Assert.Equal(CaretEdit.Result.Cancel, e.Key(false, true, false, '\0'));
            Assert.Equal("m/s", e.Cancel());
            Assert.False(e.Active);

            e.Begin(2, "m/s", false);
            e.Key(false, false, false, '!');
            Assert.Equal(CaretEdit.Result.Commit, e.Key(true, false, false, '\0'));
            Assert.Equal("m/s!", e.Commit());
            Assert.False(e.Active);
        }

        [Fact]
        public void ANumberIsReplacedByTheFirstLetter()
        {
            CaretEdit e = new CaretEdit();
            e.Begin(3, "0.5", true);
            Assert.Equal("", e.Text);
            Assert.Equal("0.5", e.From);
            e.Key(false, false, false, '1');
            Assert.Equal("1", e.Text);
        }

        [Fact]
        public void ControlCharactersAndTheCapAreIgnored()
        {
            CaretEdit e = new CaretEdit { Max = 3 };
            e.Begin(4, "", false);
            Assert.Equal(CaretEdit.Result.None, e.Key(false, false, false, '\t'));
            e.Key(false, false, false, 'a'); e.Key(false, false, false, 'b'); e.Key(false, false, false, 'c');
            Assert.Equal(CaretEdit.Result.None, e.Key(false, false, false, 'd'));
            Assert.Equal("abc", e.Text);
        }

        [Fact]
        public void NoKeyCountsWhileNothingTypes()
        {
            CaretEdit e = new CaretEdit();
            Assert.False(e.Active);
            Assert.False(e.Is(0));
            Assert.Equal(CaretEdit.Result.None, e.Key(true, false, false, 'x'));
        }

        [Fact]
        public void ATypedNumberTakesCommaOrDotAndIsClamped()
        {
            float v;
            Assert.True(SliderNumber.TryParse("1,5", 0f, 5f, out v));
            Assert.Equal(1.5f, v);
            Assert.True(SliderNumber.TryParse(" 80 % ", 0f, 100f, out v));
            Assert.Equal(80f, v);
            Assert.True(SliderNumber.TryParse("900", 0f, 100f, out v));
            Assert.Equal(100f, v);
            Assert.True(SliderNumber.TryParse("-3", 0f, 100f, out v));
            Assert.Equal(0f, v);
            Assert.False(SliderNumber.TryParse("abc", 0f, 1f, out v));
            Assert.False(SliderNumber.TryParse("", 0f, 1f, out v));
            Assert.False(SliderNumber.TryParse(null, 0f, 1f, out v));
        }

        [Fact]
        public void TheSliderMapsBothWaysOnItsStep()
        {
            Assert.Equal(0.5f, SliderNumber.Fraction(1f, 0f, 2f));
            Assert.Equal(1f, SliderNumber.Fraction(9f, 0f, 2f));   // past the reach: at the end
            Assert.Equal(0f, SliderNumber.Fraction(1f, 2f, 2f));
            Assert.Equal(0.25f, SliderNumber.At(0.13f, 0f, 2f, 0.05f), 4);
            Assert.Equal(60f, SliderNumber.At(0.5f, 20f, 100f, 1f));
        }

        [Fact]
        public void ATypedNumberGoesOnItsStep()
        {
            Assert.Equal(30f, SliderNumber.Snap(30.4f, 0f, 500f, 1f));
            Assert.Equal(31f, SliderNumber.Snap(30.6f, 0f, 500f, 1f));
            Assert.Equal(0.25f, SliderNumber.Snap(0.26f, 0f, 2f, 0.05f), 4);
            Assert.Equal(25f, SliderNumber.Snap(23f, 20f, 100f, 5f));     // counted from min
            Assert.Equal(100f, SliderNumber.Snap(103f, 20f, 100f, 5f));   // kept inside max
            Assert.Equal(1.37f, SliderNumber.Snap(1.37f, 0f, 5f, 0f), 4);  // no step: as typed
        }

        [Fact]
        public void TheNumberShowsNoTrailingZerosAndNoUnit()
        {
            Assert.Equal("0.5", SliderNumber.Format(0.5f, 2));
            Assert.Equal("30", SliderNumber.Format(30f, 2));
            Assert.Equal("86", SliderNumber.Format(86.4f, 0));
        }

        [Fact]
        public void ATypedSliderNumberIsRedOnlyWhenItIsNoNumber()
        {
            // I-0205: PAINT Size in cm - typing 10 is kept, letters are red, nothing typed is not
            Assert.False(SliderNumber.Bad("10", 2f, 100f));
            Assert.False(SliderNumber.Bad("500", 2f, 100f));   // kept, clamped
            Assert.False(SliderNumber.Bad("", 2f, 100f));
            Assert.False(SliderNumber.Bad(null, 2f, 100f));
            Assert.True(SliderNumber.Bad("1x", 2f, 100f));
            Assert.True(SliderNumber.Bad("-", 2f, 100f));
        }

        [Fact]
        public void CtrlA_SelectsAll_BackspaceClears_LetterReplaces()
        {
            // T-1005 (author QA 2026-12-19 #17): Ctrl+A selects, then Backspace or a letter takes it all
            CaretEdit e = new CaretEdit();
            e.Begin(1, "Deter", false);
            e.SelectAll();
            Assert.True(e.AllSelected);
            Assert.Equal(CaretEdit.Result.None, e.Key(false, false, false, '\0'));   // Ctrl / Shift alone
            Assert.True(e.AllSelected);
            Assert.Equal(CaretEdit.Result.Typed, e.Key(false, false, true, '\0'));
            Assert.Equal("", e.Text);
            Assert.False(e.AllSelected);

            e.Begin(1, "Deter", false);
            e.SelectAll();
            Assert.Equal(CaretEdit.Result.Typed, e.Key(false, false, false, 'm'));
            Assert.Equal("m", e.Text);
            Assert.False(e.AllSelected);
        }

        [Fact]
        public void CtrlA_OnEmpty_SelectsNothing_AndBeginForgetsIt()
        {
            CaretEdit e = new CaretEdit();
            e.Begin(1, "", false);
            e.SelectAll();
            Assert.False(e.AllSelected);
            e.Begin(1, "ab", false);
            e.SelectAll();
            e.Begin(2, "cd", false);
            Assert.False(e.AllSelected);
            Assert.Equal(CaretEdit.Result.Typed, e.Key(false, false, true, '\0'));
            Assert.Equal("c", e.Text);
        }

        [Fact]
        public void CtrlA_ThenEscape_PutsBackWhatWasThere()
        {
            CaretEdit e = new CaretEdit();
            e.Begin(1, "Deter", false);
            e.SelectAll();
            Assert.Equal(CaretEdit.Result.Cancel, e.Key(false, true, false, '\0'));
            Assert.Equal("Deter", e.Cancel());
            Assert.False(e.AllSelected);
        }

        [Fact]
        public void CaretBlink_SolidAfterAKey_ThenOnOff()
        {
            // T-1013 (author QA 2026-12-19 #45): the caret blinks like a text field's
            Assert.True(CaretBlink.On(10f, 10f));
            Assert.True(CaretBlink.On(10f + CaretBlink.Half * 0.9f, 10f));
            Assert.False(CaretBlink.On(10f + CaretBlink.Half * 1.5f, 10f));
            Assert.True(CaretBlink.On(10f + CaretBlink.Half * 2.5f, 10f));
            Assert.False(CaretBlink.On(10f + CaretBlink.Half * 3.5f, 10f));
        }
    }
}
