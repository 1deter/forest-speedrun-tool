using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class PutAwayGuardTests
    {
        [Fact] public void Mode_on_needs_put_away() { Assert.True(PutAwayGuard.Needed(true, false)); }
        [Fact] public void Ghost_left_after_mode_down_needs_put_away() { Assert.True(PutAwayGuard.Needed(false, true)); }
        [Fact] public void Nothing_out_needs_nothing() { Assert.False(PutAwayGuard.Needed(false, false)); }
    }
}
