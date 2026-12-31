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
    }
}
