using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ProfileUnitsTests
    {
        [Fact]
        public void AnOwnerHoldingASliderMoveHearsOfASwitchWithTheSameValue()
        {
            Assert.True(ProfileUnits.Puts(true, true));
            Assert.True(ProfileUnits.Puts(false, false));
            Assert.False(ProfileUnits.Puts(false, true));
        }

        [Fact]
        public void XFollowsWidthYAndSizeFollowHeight()
        {
            Assert.Equal(200f, ProfileUnits.Convert(100f, ProfileUnit.X, 1920, 1080, 3840, 2160));
            Assert.Equal(150f, ProfileUnits.Convert(100f, ProfileUnit.Y, 1920, 1080, 2560, 1620));
            Assert.Equal(75f, ProfileUnits.Convert(100f, ProfileUnit.Size, 1920, 1080, 1440, 810));
            Assert.Equal(75f, ProfileUnits.Convert(100f, ProfileUnit.X, 1920, 1080, 1440, 1080));
        }

        [Fact]
        public void SentinelsNoUnitAndSameReferenceStay()
        {
            Assert.Equal(-1f, ProfileUnits.Convert(-1f, ProfileUnit.X, 1920, 1080, 3840, 2160));
            Assert.Equal(100f, ProfileUnits.Convert(100f, ProfileUnit.None, 1920, 1080, 3840, 2160));
            Assert.Equal(100f, ProfileUnits.Convert(100f, ProfileUnit.X, 1920, 1080, 1920, 1080));
            Assert.Equal(100f, ProfileUnits.Convert(100f, ProfileUnit.X, 0, 0, 3840, 2160));
        }

        [Fact]
        public void A1440pProfileOnA1080pReference()
        {
            Assert.Equal(960f, ProfileUnits.Convert(1280f, ProfileUnit.X, 2560, 1440, 1920, 1080));
            Assert.Equal(540f, ProfileUnits.Convert(720f, ProfileUnit.Y, 2560, 1440, 1920, 1080));
            Assert.Equal(300f, ProfileUnits.Convert(400f, ProfileUnit.Size, 2560, 1440, 1920, 1080));
            Assert.Equal(-1f, ProfileUnits.Convert(-1f, ProfileUnit.Y, 2560, 1440, 1920, 1080));
        }

        [Fact]
        public void ReferenceKeysRoundTripThroughAProfile()
        {
            HudProfile p = new HudProfile();
            p.Set(ProfileUnits.WidthKey, "2560");
            p.Set(ProfileUnits.HeightKey, "1440");
            HudProfile back = HudProfile.Parse(p.Format());
            Assert.Equal(2560, ProfileUnits.ParseDim(back.Get(ProfileUnits.WidthKey)));
            Assert.Equal(1440, ProfileUnits.ParseDim(back.Get(ProfileUnits.HeightKey)));
            Assert.Equal(0, ProfileUnits.ParseDim(HudProfile.Parse("").Get(ProfileUnits.WidthKey)));
        }

        [Fact]
        public void APieceKeepsItsMiddleAndItsSideOnAnotherShape()
        {
            // 340 wide at 1920x1080, a profile taken to 1440x1080 and to 2560x1440
            Assert.Equal(550f, ProfileUnits.ConvertX(790f, 340f, 340f, 1920, 1080, 1440, 1080));
            Assert.Equal(1100f, ProfileUnits.ConvertX(1580f, 340f, 340f, 1920, 1080, 1440, 1080));
            Assert.Equal(0f, ProfileUnits.ConvertX(0f, 340f, 340f, 1920, 1080, 1440, 1080));
            Assert.Equal(2107f, ProfileUnits.ConvertX(1580f, 340f, 453f, 1920, 1080, 2560, 1440));
            // docked, the same screen, no width known
            Assert.Equal(-1f, ProfileUnits.ConvertX(-1f, 340f, 340f, 1920, 1080, 1440, 1080));
            Assert.Equal(790f, ProfileUnits.ConvertX(790f, 340f, 340f, 1920, 1080, 1920, 1080));
            Assert.Equal(75f, ProfileUnits.ConvertX(100f, 0f, 0f, 1920, 1080, 1440, 1080));
        }

        [Fact]
        public void ParseDimIsForgiving()
        {
            Assert.Equal(1920, ProfileUnits.ParseDim(" 1920 "));
            Assert.Equal(0, ProfileUnits.ParseDim(null));
            Assert.Equal(0, ProfileUnits.ParseDim("x"));
            Assert.Equal(0, ProfileUnits.ParseDim("-5"));
        }
    }
}
