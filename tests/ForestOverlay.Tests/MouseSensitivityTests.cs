using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // One mouse sensitivity (T-2841) and the distance per turn (T-2842).
    public class MouseSensitivityTests
    {
        [Fact]
        public void EqualValuesAreOneRowUntilTheTick()
        {
            Assert.False(MouseSensitivity.Separate(false, 0.5f, 0.5f));
            Assert.False(MouseSensitivity.Separate(false, 0.5f, 0.5002f));   // float noise is not a difference
            Assert.True(MouseSensitivity.Separate(true, 0.5f, 0.5f));
        }

        [Fact]
        public void ValuesThatDifferAreNeverHiddenBehindOneRow()
        {
            // the author's own install, 2026-12-20: both read "8" on the old whole-number rows
            Assert.True(MouseSensitivity.Separate(false, 0.0784f, 0.0846f));
            Assert.True(MouseSensitivity.Differ(0.0846f, 0.0784f));
        }

        [Fact]
        public void AJoinedYIsWrittenOnlyWhenXMoves()
        {
            Assert.False(MouseSensitivity.Follows(0.5f, 0.5f));      // looking at the page: Y 0.5003 keeps its value
            Assert.True(MouseSensitivity.Follows(0.5f, 0.5001f));    // the smallest drag step
            Assert.False(MouseSensitivity.Separate(false, 0.5f, 0.5003f));
        }

        [Fact]
        public void ThePageIsDecidedOnlyOnceTheGameHasFilledItsSliders()
        {
            // first draw: the sliders still at the prefab's values; then the game writes the saved 0.0784 / 0.0846
            int n = 0;
            n = MouseSensitivity.Still(n, 0f, 0.5f, 0f, 0.5f);
            Assert.Equal(0, n);
            n = MouseSensitivity.Still(n, 0.5f, 0.5f, 0.5f, 0.5f);
            Assert.True(n < MouseSensitivity.StillDraws);
            n = MouseSensitivity.Still(n, 0.5f, 0.0784f, 0.5f, 0.0846f);
            Assert.Equal(0, n);                                   // they moved: wait again
            for (int i = 0; i < MouseSensitivity.StillDraws; i++) n = MouseSensitivity.Still(n, 0.0784f, 0.0784f, 0.0846f, 0.0846f);
            Assert.Equal(MouseSensitivity.StillDraws, n);
            Assert.True(MouseSensitivity.Separate(false, 0.0784f, 0.0846f));
        }

        [Fact]
        public void RowsMoveOnlyByADistanceThatIsOneRow()
        {
            Assert.True(MouseSensitivity.PitchOk(43.75f));    // live, 2026-12-31
            Assert.True(MouseSensitivity.PitchOk(44.31f));
            Assert.False(MouseSensitivity.PitchOk(0f));
            Assert.False(MouseSensitivity.PitchOk(-44f));     // Y above X: not the page we know
            Assert.False(MouseSensitivity.PitchOk(120f));
            Assert.False(MouseSensitivity.PitchOk(float.NaN));
        }

        [Fact]
        public void TheFactorIsTheGamesLerpAndClampsLikeIt()
        {
            Assert.Equal(0.25f, MouseSensitivity.Factor(0f), 5);
            Assert.Equal(1.625f, MouseSensitivity.Factor(0.5f), 5);
            Assert.Equal(3f, MouseSensitivity.Factor(1f), 5);
            Assert.Equal(0.25f, MouseSensitivity.Factor(-2f), 5);
            Assert.Equal(3f, MouseSensitivity.Factor(7f), 5);
        }

        [Fact]
        public void ADistanceAndItsValueAreTheSameSetting()
        {
            const float k = 0.03f, speed = 5f, dpi = 800f;
            float cm = MouseSensitivity.CmPerTurn(0.0784f, dpi, k, speed);
            float s;
            Assert.True(MouseSensitivity.TryValue(cm, dpi, k, speed, out s));
            Assert.Equal(0.0784f, s, 4);
            // twice the DPI, half the distance
            Assert.Equal(cm / 2f, MouseSensitivity.CmPerTurn(0.0784f, dpi * 2f, k, speed), 3);
        }

        [Fact]
        public void ADistancePastTheGamesRangeStopsAtItsEnd()
        {
            const float k = 0.03f, speed = 5f, dpi = 800f;
            float longest, shortest, s;
            MouseSensitivity.Range(dpi, k, speed, out longest, out shortest);
            Assert.True(longest > shortest);
            Assert.Equal(12f, longest / shortest, 3);   // 3 / 0.25: the slider's whole reach
            Assert.False(MouseSensitivity.TryValue(longest * 2f, dpi, k, speed, out s));
            Assert.Equal(0f, s);
            Assert.False(MouseSensitivity.TryValue(shortest / 2f, dpi, k, speed, out s));
            Assert.Equal(1f, s);
        }

        [Fact]
        public void NothingComesOfANumberThatIsNoDistance()
        {
            float s;
            Assert.False(MouseSensitivity.TryValue(0f, 800f, 0.03f, 5f, out s));
            Assert.False(MouseSensitivity.TryValue(20f, 0f, 0.03f, 5f, out s));
            Assert.True(float.IsNaN(MouseSensitivity.CmPerTurn(0.5f, 0f, 0.03f, 5f)));
            Assert.Equal(2.54f, MouseSensitivity.ToCm(1f), 4);
            Assert.Equal(1f, MouseSensitivity.ToInches(2.54f), 4);
        }

        // The tester's counts for a full turn in X (2026-12-31): 3212 at 0.0721, 2743 at 0.1, 886 at 0.5.
        [Theory]
        [InlineData(0.0721f, 3212f)]
        [InlineData(0.1f, 2743f)]
        [InlineData(0.5f, 886f)]
        public void TheMeasuredCountsForAFullTurnComeOut(float s, float counts)
        {
            float deg = MouseSensitivity.DegreesPerCount(s, MouseSensitivity.AxisPerCount, MouseSensitivity.YawSpeed);
            Assert.Equal(counts, 360f / deg, 0);
            // at 800 DPI: counts / 800 inches (the tester's counts are whole numbers: within a count)
            float turn = 360f / deg;
            Assert.InRange(MouseSensitivity.Distance(MouseSensitivity.In, 800, s, MouseSensitivity.YawSpeed), (turn - 0.01f) / 800f, (turn + 0.01f) / 800f);
            Assert.InRange(MouseSensitivity.Distance(MouseSensitivity.Cm, 800, s, MouseSensitivity.YawSpeed), (turn - 0.01f) / 800f * 2.54f, (turn + 0.01f) / 800f * 2.54f);
        }

        [Fact]
        public void UpAndDownTurnsSlowerSoItsDistanceIsLonger()
        {
            float x = MouseSensitivity.Distance(MouseSensitivity.Cm, 800, 0.1f, MouseSensitivity.YawSpeed);
            float y = MouseSensitivity.Distance(MouseSensitivity.Cm, 800, 0.1f, MouseSensitivity.PitchSpeed);
            Assert.Equal(1.25f, y / x, 3);
        }

        [Fact]
        public void ATypedDistanceSetsTheValueAndStopsAtTheRangesEnd()
        {
            float s;
            float cm = MouseSensitivity.Distance(MouseSensitivity.Cm, 800, 0.2f, MouseSensitivity.YawSpeed);
            Assert.True(MouseSensitivity.TryTyped(MouseSensitivity.Cm, 800, MouseSensitivity.YawSpeed, cm.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture), out s));
            Assert.Equal(0.2f, s, 3);
            Assert.True(MouseSensitivity.TryTyped(MouseSensitivity.In, 800, MouseSensitivity.YawSpeed, (cm / 2.54f).ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture), out s));
            Assert.Equal(0.2f, s, 3);
            Assert.True(MouseSensitivity.TryTyped(MouseSensitivity.Cm, 800, MouseSensitivity.YawSpeed, "9999", out s));
            Assert.Equal(0f, s);     // longer than the slowest setting gives
            Assert.True(MouseSensitivity.TryTyped(MouseSensitivity.Cm, 800, MouseSensitivity.YawSpeed, "0,1", out s));
            Assert.Equal(1f, s);     // shorter than the fastest gives; a comma is a decimal point
            Assert.False(MouseSensitivity.TryTyped(MouseSensitivity.Cm, 800, MouseSensitivity.YawSpeed, "abc", out s));
            Assert.False(MouseSensitivity.TryTyped(MouseSensitivity.Cm, 800, MouseSensitivity.YawSpeed, "0", out s));
            Assert.False(MouseSensitivity.TryTyped(MouseSensitivity.Game, 800, MouseSensitivity.YawSpeed, "20", out s));
            Assert.False(MouseSensitivity.TryTyped(MouseSensitivity.Cm, 0, MouseSensitivity.YawSpeed, "20", out s));
        }

        [Fact]
        public void TheRowsAndTheUnitFollowThePick()
        {
            Assert.Equal(1, MouseSensitivity.ExtraRows(MouseSensitivity.Game));
            Assert.Equal(2, MouseSensitivity.ExtraRows(MouseSensitivity.Cm));
            Assert.Equal(2, MouseSensitivity.ExtraRows(MouseSensitivity.In));
            Assert.Equal(MouseSensitivity.Game, MouseSensitivity.Unit(7));   // a config value we do not know
            Assert.False(MouseSensitivity.AsDistance(MouseSensitivity.Cm, 0));   // no DPI typed yet: the game's number stays
            Assert.False(MouseSensitivity.AsDistance(MouseSensitivity.Game, 800));
            Assert.True(MouseSensitivity.AsDistance(MouseSensitivity.In, 1600));
            Assert.Equal(1, MouseSensitivity.Decimals(MouseSensitivity.Cm));
            Assert.Equal(2, MouseSensitivity.Decimals(MouseSensitivity.In));
        }

        [Fact]
        public void ADpiIsAWholeNumberInRange()
        {
            int dpi;
            Assert.True(MouseSensitivity.TryDpi("800", out dpi));
            Assert.Equal(800, dpi);
            Assert.True(MouseSensitivity.TryDpi(" 1600 ", out dpi));
            Assert.False(MouseSensitivity.TryDpi("0", out dpi));
            Assert.False(MouseSensitivity.TryDpi("999999", out dpi));
            Assert.False(MouseSensitivity.TryDpi("fast", out dpi));
            Assert.Equal(0, dpi);
        }

        [Fact]
        public void ADistanceKeepsItsDecimals()
        {
            // 886 counts at 0.5: 2.8 cm and 1.11 in at 800 DPI; a round distance keeps its zero
            Assert.Equal("2.8", MouseSensitivity.DistanceText(MouseSensitivity.Cm, 800, 0.5f, MouseSensitivity.YawSpeed));
            Assert.Equal("1.11", MouseSensitivity.DistanceText(MouseSensitivity.In, 800, 0.5f, MouseSensitivity.YawSpeed));
            float s;
            Assert.True(MouseSensitivity.TryTyped(MouseSensitivity.Cm, 800, MouseSensitivity.YawSpeed, "10", out s));
            Assert.Equal("10.0", MouseSensitivity.DistanceText(MouseSensitivity.Cm, 800, s, MouseSensitivity.YawSpeed));
            Assert.True(MouseSensitivity.TryTyped(MouseSensitivity.In, 800, MouseSensitivity.YawSpeed, "3.9", out s));
            Assert.Equal("3.90", MouseSensitivity.DistanceText(MouseSensitivity.In, 800, s, MouseSensitivity.YawSpeed));
        }

        [Fact]
        public void HalfATypedDpiIsNotWrongYet()
        {
            Assert.True(MouseSensitivity.IsNumber("8"));
            Assert.True(MouseSensitivity.IsNumber("16"));
            Assert.False(MouseSensitivity.IsNumber("fast"));
            Assert.False(MouseSensitivity.IsNumber("NONE"));
        }

        [Fact]
        public void ATenthOfACentimetreNearTheSlowEndIsItsOwnValue()
        {
            // 400 DPI, 36.6 -> 36.5 cm: under the 0.0005 a dragged slider's set ignores, so typed sets are exact
            float a, b;
            Assert.True(MouseSensitivity.TryTyped(MouseSensitivity.Cm, 400, MouseSensitivity.YawSpeed, "36.6", out a));
            Assert.True(MouseSensitivity.TryTyped(MouseSensitivity.Cm, 400, MouseSensitivity.YawSpeed, "36.5", out b));
            Assert.True(b > a);
            Assert.Equal("36.5", MouseSensitivity.DistanceText(MouseSensitivity.Cm, 400, b, MouseSensitivity.YawSpeed));
        }

        [Fact]
        public void TheShownNumberIsBuiltAgainForAnotherUnitDpiOrAxis()
        {
            int cm = MouseSensitivity.Reads(MouseSensitivity.Cm, 800, MouseSensitivity.YawSpeed);
            Assert.NotEqual(0, cm);
            Assert.NotEqual(cm, MouseSensitivity.Reads(MouseSensitivity.In, 800, MouseSensitivity.YawSpeed));
            Assert.NotEqual(cm, MouseSensitivity.Reads(MouseSensitivity.Cm, 1600, MouseSensitivity.YawSpeed));
            Assert.NotEqual(cm, MouseSensitivity.Reads(MouseSensitivity.Cm, 800, MouseSensitivity.PitchSpeed));
            Assert.Equal(cm, MouseSensitivity.Reads(MouseSensitivity.Cm, 800, MouseSensitivity.YawSpeed));
            // the game's number: the unit GAME, no DPI yet, or a page that has not decided (speed 0)
            Assert.Equal(0, MouseSensitivity.Reads(MouseSensitivity.Game, 800, MouseSensitivity.YawSpeed));
            Assert.Equal(0, MouseSensitivity.Reads(MouseSensitivity.Cm, 0, MouseSensitivity.YawSpeed));
            Assert.Equal(0, MouseSensitivity.Reads(MouseSensitivity.Cm, 800, 0f));
            Assert.NotEqual(0, MouseSensitivity.Reads(MouseSensitivity.In, MouseSensitivity.MaxDpi, MouseSensitivity.PitchSpeed));
        }

        [Fact]
        public void ANumberBegunAsTheGamesIsNotKeptAsADistance()
        {
            // I-1305: the page shows the game's number for its first draws (0), then centimetres
            int cm = MouseSensitivity.Reads(MouseSensitivity.Cm, 800, MouseSensitivity.YawSpeed);
            Assert.True(MouseSensitivity.TypedAsAnother(true, true, 0, cm));
            Assert.True(MouseSensitivity.TypedAsAnother(true, true, cm, MouseSensitivity.Reads(MouseSensitivity.In, 800, MouseSensitivity.YawSpeed)));
            Assert.False(MouseSensitivity.TypedAsAnother(true, true, cm, cm));
            Assert.False(MouseSensitivity.TypedAsAnother(false, true, 0, cm));   // nobody types: only the text is rebuilt
            Assert.False(MouseSensitivity.TypedAsAnother(true, false, 0, cm));   // no text was ever built for the row
        }

        [Fact]
        public void NothingTypedIntoTheDpiSaysNothing()
        {
            // I-1705: a click that ended the typing with '' showed MOUSE DPI NOT SET
            Assert.False(MouseSensitivity.SaysWhyNot(""));
            Assert.False(MouseSensitivity.SaysWhyNot(" "));
            Assert.False(MouseSensitivity.SaysWhyNot(null));
            Assert.True(MouseSensitivity.SaysWhyNot("20"));
            Assert.True(MouseSensitivity.SaysWhyNot("abc"));
        }
    }
}
