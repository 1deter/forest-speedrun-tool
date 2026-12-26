using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class UiScaleTests
    {
        private static UiScale At(int rw, int rh, int sw, int sh, bool follow)
        {
            UiScale s = new UiScale { SizesFollow = follow };
            s.SetReference(rw, rh);
            s.Update(sw, sh);
            return s;
        }

        [Fact]
        public void AtTheReferenceNothingMoves()
        {
            UiScale s = At(1920, 1080, 1920, 1080, true);
            Assert.Equal(1f, s.F);
            Assert.Equal(137f, s.PosX(137f));
            Assert.Equal(42f, s.PosY(42f));
            Assert.Equal(137f, s.ToRefX(137f));
        }

        [Theory]
        [InlineData(1920, 1080, 1920, 1f)]
        [InlineData(2560, 1440, 1920, 4f / 3f)]
        [InlineData(3440, 1440, 2580, 4f / 3f)]
        [InlineData(2560, 1664, 1662, 1664f / 1080f)]
        public void ANewInstallKeepsTheDefaultsTheSizeTheyHaveAt1080p(int sw, int sh, int refW, float f)
        {
            Assert.Equal(refW, UiScale.NewInstallRefW(sw, sh));
            UiScale s = At(UiScale.NewInstallRefW(sw, sh), UiScale.DefaultRefH, sw, sh, true);
            Assert.Equal(f, s.F, 4);
            Assert.Equal(1080f, s.VH, 1);
            Assert.InRange(s.PosX(100f), 99.9f, 100.1f);   // a default place is where the mock has it
        }

        [Fact]
        public void NoReferenceYetIsPlainPixels()
        {
            UiScale s = new UiScale();
            s.Update(2560, 1440);
            Assert.Equal(1f, s.F);
            Assert.Equal(10f, s.PosX(10f));
            Assert.Equal(10f, s.ToRefY(10f));
        }

        [Fact]
        public void SizesFollowKeepsThePlaceRelativeToTheFrame()
        {
            UiScale s = At(1920, 1080, 2560, 1440, true);
            Assert.Equal(4f / 3f, s.F, 3);
            Assert.Equal(1920f, s.VW, 2);
            Assert.Equal(1080f, s.VH, 2);
            // Drawn in the virtual screen then scaled by F: the same fraction of the frame.
            Assert.Equal(480f / 1920f, s.PosX(480f) * s.F / 2560f, 4);
            Assert.Equal(270f / 1080f, s.PosY(270f) * s.F / 1440f, 4);
        }

        // The finish screen put in the middle at 1920x1080 stood 60 px right of it at 1440x1080.
        [Theory]
        [InlineData(1440, 1080, true)]
        [InlineData(1024, 768, true)]
        [InlineData(2560, 1080, true)]
        [InlineData(1024, 768, false)]
        public void APieceInTheMiddleIsInTheMiddleOnAnyShape(int sw, int sh, bool follow)
        {
            UiScale s = At(1920, 1080, sw, sh, follow);
            Assert.Equal((s.VW - 480f) / 2f, s.PosX(720f, 480f), 2);
            Assert.Equal(0f, s.PosX(0f, 480f));
            Assert.Equal(s.VW - 480f, s.PosX(1440f, 480f), 2);        // against the right side
            Assert.Equal(300f, s.ToRefX(s.PosX(300f, 480f), 480f), 2);
            Assert.Equal(-1f, s.PosX(-1f, 480f));
        }

        [Fact]
        public void ASavedPlaceReadsBackOnlyWithTheWidthItWasSavedWith()
        {
            // so a resize saves its place with the width the panel is drawn at after it, not the mouse's
            UiScale s = At(1920, 1080, 1440, 1080, true);
            Assert.Equal(540f, s.PosX(s.ToRefX(540f, 360f), 360f), 2);
            Assert.Equal(531f, s.PosX(s.ToRefX(540f, 300f), 360f), 0);
        }

        [Fact]
        public void APieceAsWideAsTheScreenStartsAtItsLeft()
        {
            Assert.Equal(0f, At(1920, 1080, 800, 1080, true).PosX(720f, 900f));
            Assert.Equal(137f, At(1920, 1080, 1920, 1080, true).PosX(137f, 480f), 3);
        }

        [Fact]
        public void PixelSizesStillMoveRelatively()
        {
            UiScale s = At(1920, 1080, 960, 540, false);
            Assert.Equal(1f, s.F);
            Assert.Equal(240f, s.PosX(480f), 3);
            Assert.Equal(135f, s.PosY(270f), 3);
            Assert.Equal(480f, s.ToRefX(240f), 3);
        }

        [Fact]
        public void AnotherAspectKeepsTheFraction()
        {
            UiScale s = At(1920, 1080, 2560, 1080, true);   // ultrawide-ish
            Assert.Equal(1f, s.F);
            Assert.Equal(960f * 2560f / 1920f, s.PosX(960f), 2);
            Assert.Equal(960f, s.ToRefX(s.PosX(960f)), 2);
        }

        [Fact]
        public void SentinelsStay()
        {
            UiScale s = At(1920, 1080, 1280, 720, true);
            Assert.Equal(-1f, s.PosX(-1f));
            Assert.Equal(-1f, s.PosY(-1f));
        }

        [Fact]
        public void UpdateReportsChangesOnly()
        {
            UiScale s = new UiScale();
            s.SetReference(1920, 1080);
            Assert.True(s.Update(1920, 1080));
            Assert.False(s.Update(1920, 1080));
            Assert.True(s.Update(1280, 720));
            s.SizesFollow = false;
            Assert.True(s.Update(1280, 720));
            Assert.Equal(1f, s.F);
        }

        [Fact]
        public void FactorIsClamped()
        {
            UiScale s = At(1920, 1080, 100, 100, true);
            Assert.Equal(UiScale.MinFactor, s.F);
            s = At(480, 270, 7680, 4320, true);
            Assert.Equal(UiScale.MaxFactor, s.F);
        }

        [Fact]
        public void TheWindowScalesWithTheHeightAbove768Only()
        {
            Assert.Equal(1f, UiScale.WindowFactor(768));
            Assert.Equal(1f, UiScale.WindowFactor(720));
            Assert.Equal(1f, UiScale.WindowFactor(0));
            Assert.Equal(1080f / 768f, UiScale.WindowFactor(1080), 4);
            Assert.Equal(1440f / 768f, UiScale.WindowFactor(1440), 4);
            Assert.Equal(UiScale.MaxFactor, UiScale.WindowFactor(100000));
        }

        [Fact]
        public void WindowFontsRoundDownSoTextIsNeverWider()
        {
            float k1080 = UiScale.WindowFactor(1080), k1440 = UiScale.WindowFactor(1440);
            Assert.Equal(18, UiScale.WindowFontPx(13, k1080));   // 18.28
            Assert.Equal(24, UiScale.WindowFontPx(13, k1440));   // 24.375
            Assert.Equal(16, UiScale.WindowFontPx(12, k1080));   // 16.875: down, not 17
            Assert.Equal(26, UiScale.WindowFontPx(13, 2f));      // an exact product stays
            Assert.Equal(13, UiScale.WindowFontPx(13, 1f));
            Assert.Equal(11, UiScale.WindowFontPx(11, 1f));
            Assert.Equal(0, UiScale.WindowFontPx(0, k1080));     // 0 = the skin's size, left to the caller
            Assert.Equal(1, UiScale.WindowFontPx(1, 0.5f));
        }

        [Fact]
        public void WindowPixelsLandOnWholePixels()
        {
            float k = UiScale.WindowFactor(1080);   // 1.40625
            Assert.Equal(11f, UiScale.WindowPx(8f, k));      // 11.25
            Assert.Equal(84f, UiScale.WindowPx(60f, k));     // 84.375
            Assert.Equal(0f, UiScale.WindowPx(0f, k));
            Assert.Equal(-14f, UiScale.WindowPx(-10f, k));   // -14.06
            Assert.Equal(137f, UiScale.WindowPx(137f, 1f));
            // A scroll offset through pixels and back is stable after one trip.
            float px = UiScale.WindowPx(33.3f, k);
            Assert.Equal(px, UiScale.WindowPx(px / k, k));
        }

        // the fullscreen menu's BACK key at 1366x768 (K 0.96): 11 drew 10 px, under ux check 50's 11 (tester 2026-12-25)
        [Fact]
        public void A_key_hint_keeps_11_px_on_the_screen()
        {
            Assert.Equal(10, UiScale.WindowFontPx(11, 768f / 800f));
            int s = UiScale.AtLeastPx(11, 768f / 800f, 11);
            Assert.Equal(12, s);
            Assert.Equal(11, UiScale.WindowFontPx(s, 768f / 800f));
            Assert.Equal(11, UiScale.AtLeastPx(11, 1f, 11));
            Assert.Equal(11, UiScale.AtLeastPx(11, 1.35f, 11));
            // MenuRows.CapPx: the kit's caps (CapSize 9, KeyCap's 10) at 768 and 1080
            Assert.Equal(11, UiScale.WindowFontPx(UiScale.AtLeastPx(9, 768f / 800f, 11), 768f / 800f));
            Assert.Equal(11, UiScale.WindowFontPx(UiScale.AtLeastPx(10, 768f / 800f, 11), 768f / 800f));
            Assert.Equal(9, UiScale.AtLeastPx(9, 1.35f, 11));    // 12 px at 1080: unchanged
            Assert.Equal(10, UiScale.AtLeastPx(10, 1.35f, 11));
            // the windowed menu's K (UiScale.WindowFactor): 1 at 768, 1080/768 at 1080
            float w768 = UiScale.WindowFactor(768), w1080 = UiScale.WindowFactor(1080);
            Assert.Equal(11, UiScale.WindowFontPx(UiScale.AtLeastPx(9, w768, 11), w768));
            Assert.Equal(11, UiScale.WindowFontPx(UiScale.AtLeastPx(10, w768, 11), w768));
            Assert.Equal(9, UiScale.AtLeastPx(9, w1080, 11));    // 12 px: unchanged
            Assert.Equal(10, UiScale.AtLeastPx(10, w1080, 11));
        }

        // the menu's ESC by BACK: the kit's 9-unit cap is the T-0712 mock's 12 px at 1080 (round 49 step 3: at 11 units
        // BACK stood 4 px right of the mock); 768 raises it to 12 units for the 11 px hint floor
        [Fact]
        public void TheMenusEscCapIsTheMocks12PxAt1080And11PxAt768()
        {
            Assert.Equal(9, UiScale.AtLeastPx(9, 1080f / 800f, 11));
            Assert.Equal(12, UiScale.WindowFontPx(9, 1080f / 800f));
            Assert.Equal(9, UiScale.AtLeastPx(9, 1440f / 800f, 11));
            Assert.Equal(12, UiScale.AtLeastPx(9, 768f / 800f, 11));
            Assert.Equal(11, UiScale.WindowFontPx(12, 768f / 800f));
        }
    }
}
