using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class CamHoldRuleTests
    {
        [Fact] public void Holds_a_camera_the_game_switched_off() { Assert.True(CamHoldRule.ShouldHold(true, false, true, false)); }
        [Fact] public void Held_mask_is_the_terrain_layer_only() { Assert.Equal(1 << 26, CamHoldRule.HeldMask(-134218017)); }
        [Fact] public void Held_mask_draws_no_terrain_the_camera_did_not() { Assert.Equal(0, CamHoldRule.HeldMask(-134218017 & ~(1 << 26))); }
        [Fact] public void Row_off_never_holds() { Assert.False(CamHoldRule.ShouldHold(false, false, true, false)); }
        [Fact] public void A_second_open_does_not_overwrite_the_saved_mask() { Assert.False(CamHoldRule.ShouldHold(true, true, true, false)); }
        [Fact] public void A_camera_left_on_or_missing_is_left_alone()
        {
            Assert.False(CamHoldRule.ShouldHold(true, false, true, true));
            Assert.False(CamHoldRule.ShouldHold(true, false, false, false));
        }
    }
}
