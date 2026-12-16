using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class FreshSlateTests
    {
        [Fact]
        public void An_upgrade_resets_once()
        {
            Assert.Equal(FreshSlate.Step.Reset, FreshSlate.Decide(true, 0));
            Assert.Equal(FreshSlate.Step.Nothing, FreshSlate.Decide(true, FreshSlate.Current));
        }

        [Fact]
        public void A_new_install_only_stamps()
        {
            Assert.Equal(FreshSlate.Step.StampOnly, FreshSlate.Decide(false, 0));
            Assert.Equal(FreshSlate.Step.Nothing, FreshSlate.Decide(false, FreshSlate.Current));
        }

        [Fact]
        public void A_later_stamp_never_resets_again()
        {
            Assert.Equal(FreshSlate.Step.Nothing, FreshSlate.Decide(true, FreshSlate.Current + 1));
        }

        [Fact]
        public void Keys_reset_but_online_and_runs_do_not()
        {
            Assert.True(FreshSlate.ResetsSection("Hotkeys"));
            Assert.True(FreshSlate.ResetsSection("Game controls"));
            Assert.False(FreshSlate.ResetsSection("Site"));
            Assert.False(FreshSlate.ResetsSection("Community"));
            Assert.False(FreshSlate.ResetsSection("Runs"));
            Assert.False(FreshSlate.ResetsSection("Deaths"));
            Assert.False(FreshSlate.ResetsSection("hotkeys"));
        }

        [Fact]
        public void The_kept_folder_never_overwrites_an_earlier_one()
        {
            var taken = new HashSet<string> { "a/hud-before-fresh-slate", "a/hud-before-fresh-slate-2" };
            Assert.Equal("a/hud-before-fresh-slate-3", FreshSlate.FreeName("a/hud-before-fresh-slate", taken.Contains));
            Assert.Equal("b/x", FreshSlate.FreeName("b/x", taken.Contains));
        }
    }
}
