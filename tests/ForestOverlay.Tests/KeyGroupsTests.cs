using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class KeyGroupsTests
    {
        [Theory]
        // The author's developer-only keys (T-0263): dumps, type explorer, TAS, QA.
        [InlineData("dump.write", KeyGroups.Developer)]
        [InlineData("panel.explorer", KeyGroups.Developer)]
        [InlineData("tas.stop", KeyGroups.Developer)]
        [InlineData("tas.record", KeyGroups.Developer)]
        [InlineData("tas.replayLatest", KeyGroups.Developer)]
        [InlineData("qa.mark", KeyGroups.Developer)]
        [InlineData("tab.qa", KeyGroups.Developer)]
        [InlineData("practice.saveSpot", KeyGroups.Practice)]
        [InlineData("practice.goToSpot", KeyGroups.Practice)]
        [InlineData("run.restartCheckpoint", KeyGroups.Practice)]
        [InlineData("debug.freecam", KeyGroups.Practice)]
        [InlineData("debug.trajectory", KeyGroups.Developer)]
        [InlineData("run.manualSplit", KeyGroups.Runs)]
        [InlineData("run.abort", KeyGroups.Runs)]
        [InlineData("run.cycleComparison", KeyGroups.Runs)]
        [InlineData("run.closeResults", KeyGroups.Runs)]
        [InlineData("run.replayCamera", KeyGroups.Runs)]
        [InlineData("timer.free.startStop", KeyGroups.Runs)]
        [InlineData("timer.free.reset", KeyGroups.Runs)]
        [InlineData("timer.free.split", KeyGroups.Runs)]
        [InlineData("panel.main", KeyGroups.Window)]
        [InlineData("tab.settings", KeyGroups.Window)]
        [InlineData("tab.practice", KeyGroups.Window)]
        [InlineData("tab.runs", KeyGroups.Window)]
        [InlineData("tab.developer", KeyGroups.Window)]
        [InlineData("ui.toggleAll", KeyGroups.Window)]
        [InlineData("ui.toggleInfo", KeyGroups.Window)]
        public void EveryKnownKeyHasItsGroup(string id, int group)
        {
            Assert.Equal(group, KeyGroups.Of(id));
            Assert.Equal(group == KeyGroups.Developer, KeyGroups.IsDeveloper(id));
        }

        [Fact]
        public void AnUnknownKeyIsShownUnderOtherNeverHidden()
        {
            Assert.Equal(KeyGroups.Other, KeyGroups.Of("newmodule.something"));
            Assert.Equal(KeyGroups.Other, KeyGroups.Of(""));
            Assert.Equal(KeyGroups.Other, KeyGroups.Of(null));
            Assert.Contains(KeyGroups.Other, KeyGroups.Order);
        }

        [Fact]
        public void SettingsShowsEveryGroupButDeveloperOnce()
        {
            HashSet<int> seen = new HashSet<int>();
            foreach (int g in KeyGroups.Order)
            {
                Assert.True(seen.Add(g));
                Assert.NotEqual(KeyGroups.Developer, g);
                Assert.False(string.IsNullOrEmpty(KeyGroups.Headings[g]));
            }
            Assert.Equal(KeyGroups.Headings.Length - 1, seen.Count);
        }

        [Fact]
        public void TheTrajectoryKeyIsReboundBesideItsSwitch()
        {
            // T-0322: under the Experimental switch, still a developer key
            // (never in the runner's list).
            Assert.True(KeyGroups.BesideSwitch("debug.trajectory"));
            Assert.True(KeyGroups.IsDeveloper("debug.trajectory"));
            Assert.False(KeyGroups.BesideSwitch("debug.freecam"));
            Assert.False(KeyGroups.BesideSwitch("dump.write"));
            Assert.False(KeyGroups.BesideSwitch(null));
        }

        // T-0557 / T-0806: the dev tools, the update check and the freecam are
        // listed in the Dev build only; the hold warning is never a row.
        [Fact]
        public void ReleaseListsTheRunnersValuesOnly()
        {
            string[] dev = { "ShowUpdate", "ShowFreecam", "ShowTrajectory", "ShowBoostPreview", "ShowDumps" };
            string[] never = { "ShowLockWarning" };
            string[] cutToMock = { "ShowTotalSpeed", "ShowVelocity", "ShowPassengers", "ShowLoads", "ShowItems", "ShowLogs", "ShowSpot", "ShowPracticeStatus", "ShowLoadRemoved" };
            for (int i = 0; i < HudLines.All.Length; i++)
            {
                // A tracked item's slot is never listed as a value: its rows are Edit HUD's own (T-0752).
                if (HudLines.IsItemSlot(i)) { Assert.False(HudLines.Offered(i, true)); Assert.False(HudLines.Offered(i, false)); continue; }
                // The title is a fixed element: no row in either build (T-0782).
                if (HudLines.IsTitle(i)) { Assert.False(HudLines.Offered(i, true)); Assert.False(HudLines.Offered(i, false)); continue; }
                if (System.Array.IndexOf(never, HudLines.All[i].ConfigKey) >= 0)
                {
                    Assert.False(HudLines.Offered(i, true)); Assert.False(HudLines.Offered(i, false));
                    Assert.True(HudLines.All[i].DefaultOn);   // still drawn when it has something to say
                    continue;
                }
                bool isDev = System.Array.IndexOf(dev, HudLines.All[i].ConfigKey) >= 0;
                // the dev lines are listed in no build while HudLines.DevLinesListed is off (I-0268, the mock's Values)
                // the values the Edit HUD mock does not list are listed in no build while ValuesCutToMock is on (T-0920)
                bool cut = HudLines.ValuesCutToMock && System.Array.IndexOf(cutToMock, HudLines.All[i].ConfigKey) >= 0;
                Assert.Equal(!cut && (!isDev || HudLines.DevLinesListed), HudLines.Offered(i, true));
                Assert.Equal(!cut && !isDev, HudLines.Offered(i, false));
            }
            foreach (string key in dev) Assert.True(HudLines.IndexOfKey(key) >= 0, key);
            foreach (string key in never) Assert.True(HudLines.IndexOfKey(key) >= 0, key);
            Assert.False(HudLines.Offered(-1, true));
            Assert.False(HudLines.Offered(HudLines.All.Length, true));
        }

        // The hold-status line says nothing on the title (T-0891): no player, no line.
        [Fact]
        public void TheLockLineNeedsAPlayerAndAnOpenWindow()
        {
            Assert.False(HudLines.LockLineShown(true, true, false, true));    // the title screen: its stand-in player is found (under Edit HUD)
            Assert.False(HudLines.LockLineShown(false, false, false, true));  // no player at all
            Assert.True(HudLines.LockLineShown(true, false, false, true));    // in game, the lock not bound yet
            Assert.False(HudLines.LockLineShown(true, false, true, true));
            Assert.False(HudLines.LockLineShown(true, false, false, false));
        }

        // A line with no row reads no saved tick (T-0806): nothing left on the HUD a runner cannot untick.
        [Fact]
        public void ALineWithNoRowIgnoresItsSavedTick()
        {
            int update = HudLines.IndexOfKey("ShowUpdate");
            Assert.False(HudLines.ShownWith(update, true, false));
            Assert.Equal(HudLines.DevLinesListed, HudLines.ShownWith(update, true, true));   // no row in the Dev build either while the switch is off (I-0268)
            // the values cut to the Edit HUD mock draw nothing, whatever their saved tick (T-0920); the mock's own stay
            Assert.Equal(!HudLines.ValuesCutToMock, HudLines.ShownWith(HudLines.IndexOfKey("ShowTotalSpeed"), true, false));
            Assert.Equal(!HudLines.ValuesCutToMock, HudLines.ShownWith(HudLines.IndexOfKey("ShowLoadRemoved"), true, true));
            Assert.True(HudLines.ShownWith(HudLines.IndexOfKey("ShowSpeed"), true, false));
            Assert.True(HudLines.ShownWith(HudLines.IndexOfKey("ShowNextSplit"), true, false));
            int hold = HudLines.IndexOfKey("ShowLockWarning");
            Assert.True(HudLines.ShownWith(hold, false, false));
            Assert.True(HudLines.ShownWith(hold, false, true));
            int speed = HudLines.IndexOfKey("ShowSpeed");
            Assert.True(HudLines.ShownWith(speed, true, false));
            Assert.False(HudLines.ShownWith(speed, false, false));
        }
    }
}
