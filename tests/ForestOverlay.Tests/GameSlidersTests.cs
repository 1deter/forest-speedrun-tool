using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The game's settings sliders: value <-> number maps and the defaults (T-0996).
    public class GameSlidersTests
    {
        // The game's own area is 189.66 x 20.62 on a 200 x 40 bar in a row 42 high (T-0996, live).
        [Fact]
        public void APressAnywhereOnTheBarIsTheSliders()
        {
            float x0, x1, y0, y1;
            GameSliders.Grip(0f, 200f, -20f, 20f, -21f, 21f, out x0, out x1, out y0, out y1);
            Assert.Equal(-8f, x0, 3);      // a little left of the bar: 0 is easy to hit
            Assert.Equal(200f, x1, 3);     // to the bar's very end, not into the number
            Assert.Equal(-21f, y0, 3);     // the row's whole height
            Assert.Equal(21f, y1, 3);
        }

        [Fact]
        public void TheGripIsTheSameWithTopAndBottomSwapped()
        {
            float x0, x1, y0, y1;
            GameSliders.Grip(100f, 300f, 440f, 400f, 441f, 399f, out x0, out x1, out y0, out y1);
            Assert.Equal(399f, y0, 3);
            Assert.Equal(441f, y1, 3);
            GameSliders.Grip(100f, 300f, 400f, 440f, 410f, 430f, out x0, out x1, out y0, out y1);   // a box lower than the bar
            Assert.Equal(400f, y0, 3);
            Assert.Equal(440f, y1, 3);
        }

        [Fact]
        public void RowsAreFoundByTheirObjectName()
        {
            Assert.NotNull(GameSliders.Find("Option - Fov"));
            Assert.NotNull(GameSliders.Find("Option - Mouse SMOOTHING"));
            Assert.NotNull(GameSliders.Find("Option - contrast"));
            Assert.Null(GameSliders.Find("Option - Something Else"));
            Assert.Null(GameSliders.Find("Fov"));
            Assert.Null(GameSliders.Find(null));
        }

        [Fact]
        public void FovShowsOnItsOwnScale()
        {
            GameSliders.Spec s = GameSliders.Find("Option - Fov");
            Assert.Equal(60f, GameSliders.Number(s, 0f));
            Assert.Equal(95f, GameSliders.Number(s, 1f));
            Assert.Equal(78f, GameSliders.Number(s, 0.5f));      // 77.5 shown rounded, as the game's label did
            Assert.Equal(0.5f, GameSliders.Value(s, 77.5f), 4);
            Assert.Equal(1f, GameSliders.Value(s, 120f), 4);
            Assert.Equal(0f, GameSliders.Value(s, 10f), 4);
        }

        [Fact]
        public void TheOthersShowZeroToOneHundred()
        {
            string[] names = { "Brightness World And Day", "Brightness Caves And Night", "Contrast", "Sound Effects", "VolumeMusic", "VolumeMicrophone", "Ghost Opacity", "Mouse X Sensitivity", "Mouse Y Sensitivity", "Mouse SMOOTHING" };
            for (int i = 0; i < names.Length; i++)
            {
                GameSliders.Spec s = GameSliders.Find("Option - " + names[i]);
                Assert.Equal(0f, GameSliders.Number(s, 0f));
                Assert.Equal(100f, GameSliders.Number(s, 1f));
                Assert.Equal(50f, GameSliders.Number(s, 0.5f));
                Assert.Equal(0.25f, GameSliders.Value(s, 25f), 4);
            }
        }

        [Fact]
        public void OnlyTheTwoBrightnessRowsAndContrastHaveADefault()
        {
            Assert.Equal(0.63f, GameSliders.Find("Option - Brightness World And Day").Default, 4);
            Assert.Equal(0f, GameSliders.Find("Option - Brightness Caves And Night").Default, 4);
            Assert.Equal(0.4f, GameSliders.Find("Option - Contrast").Default, 4);
            Assert.False(GameSliders.Find("Option - Fov").HasDefault);
            Assert.False(GameSliders.Find("Option - Sound Effects").HasDefault);
            Assert.True(GameSliders.Find("Option - Contrast").HasDefault);
        }

        [Fact]
        public void ATypedNumberMapsToTheValueAndTextIsPlain()
        {
            GameSliders.Spec s = GameSliders.Find("Option - Fov");
            float v;
            Assert.True(GameSliders.TryValue(s, "95", out v));
            Assert.Equal(1f, v, 4);
            Assert.True(GameSliders.TryValue(s, "200", out v));   // clamped
            Assert.Equal(1f, v, 4);
            Assert.False(GameSliders.TryValue(s, "abc", out v));
            Assert.Equal("78", GameSliders.Text(s, 0.5f));
            Assert.Equal("40", GameSliders.Text(GameSliders.Find("Option - Contrast"), 0.4f));
        }

        [Fact]
        public void TheDefaultTickIsReadAcrossTheBar()
        {
            Assert.Equal(0.4f, GameSliders.Across(14f, 10f, 20f), 4);
            Assert.Equal(0f, GameSliders.Across(5f, 10f, 20f), 4);
            Assert.True(float.IsNaN(GameSliders.Across(1f, 3f, 3f)));
        }

        [Fact]
        public void TheShownNumberCommittedAgainWritesNothing()
        {
            Assert.False(GameSliders.Changed("8", "8"));
            Assert.False(GameSliders.Changed("78", " 78 "));
            Assert.True(GameSliders.Changed("8", "9"));
            Assert.True(GameSliders.Changed("78", "80"));
        }

        // I-1534, DISPLAY at 1920x1080 in units: list values end at 478, FOV's bar 304..464, the brightness bars 304..492
        [Fact]
        public void NumbersEndAtTheValuesEdgeAndTheTrackBeforeThem()
        {
            float t, r;
            GameSliders.Fit(304f, 464f, 478f, 511f, out t, out r);
            Assert.Equal(478f, r);
            Assert.Equal(434f, t);
            GameSliders.Fit(304f, 492f, 478f, 539f, out t, out r);
            Assert.Equal(478f, r);
            Assert.Equal(434f, t);
            // GAMEPLAY's volumes: the bar already ends before the number, kept as the game's
            GameSliders.Fit(318f, 422f, 478f, 486f, out t, out r);
            Assert.Equal(478f, r);
            Assert.Equal(422f, t);
        }

        // the number's typed field (NumberW wide, ending at the number's edge) never lies over the track (checker, T-2570)
        [Fact]
        public void TheNumbersFieldStartsWhereTheTrackEnds()
        {
            float[][] cases = { new[] { 304f, 464f, 478f, 511f }, new[] { 304f, 492f, 478f, 539f }, new[] { 318f, 422f, 478f, 486f },
                                new[] { 304f, 464f, float.NaN, 480f }, new[] { 400f, 464f, 478f, 511f } };
            foreach (float[] c in cases)
            {
                float t, r;
                GameSliders.Fit(c[0], c[1], c[2], c[3], out t, out r);
                Assert.True(r - GameSliders.NumberW >= t - 0.001f);
            }
        }

        [Fact]
        public void NoOtherRowOrNoRoomKeepsTheGamesBar()
        {
            float t, r;
            GameSliders.Fit(304f, 464f, float.NaN, 511f, out t, out r);   // the box's edge, as before
            Assert.Equal(464f, t);
            Assert.Equal(511f, r);
            GameSliders.Fit(304f, 464f, float.NaN, 480f, out t, out r);   // a narrow box: the number right of the bar
            Assert.Equal(464f, t);
            Assert.Equal(508f, r);
            GameSliders.Fit(400f, 464f, 478f, 511f, out t, out r);        // 42 units of track would be too short
            Assert.Equal(464f, t);
            Assert.Equal(511f, r);
        }

        [Fact]
        public void APressAlongTheShorterTrackSetsItsShare()
        {
            Assert.Equal(0f, GameSliders.At(290f, 304f, 434f));
            Assert.Equal(0.5f, GameSliders.At(369f, 304f, 434f), 3);
            Assert.Equal(1f, GameSliders.At(470f, 304f, 434f));
        }
    }
}
