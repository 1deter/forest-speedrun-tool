using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class HudLinesTests
    {
        // T-0601: a valid run prints no line in the game's messages; a
        // flagged one keeps its NOT VALID line.
        [Fact]
        public void RunMarkerIsEmptyWhileTheRunIsValid()
        {
            int max = HudLines.MaxLineChars;
            Assert.Equal("", HudLines.RunMarker(1, "Any%", "1", new List<string>(), 0, max));
            Assert.Equal("", HudLines.RunMarker(1, "Any%", "1", null, 0, max));
            Assert.Equal("", HudLines.Marker(false, "", HudLines.RunMarker(1, "Any%", "1", null, 0, max), "teleport"));
            var flags = new List<string> { "the test bridge is on" };
            Assert.Equal(HudLines.RunLineFit(1, "Any%", "1", flags, 0, max), HudLines.RunMarker(1, "Any%", "1", flags, 0, max));
            Assert.Contains("NOT VALID", HudLines.RunMarker(1, "Any%", "1", flags, 0, max));
        }

        [Fact]
        public void RunLineNamesTheNewestActionThenModApi()
        {
            string M = AttemptFormat.ModApiFlag;
            Assert.Equal("H", HudLines.RunLine("H", new List<string>(), 0));
            int max = HudLines.MaxLineChars;
            var worst = new List<string> { M, "Mods", "the test bridge is on", "practice action during the run: teleport" };
            string w = HudLines.RunLineFit(12, "a very long category label here", "1.2", worst, 2, max);
            Assert.True(w.Length <= max);
            Assert.Contains("NOT VALID: ", w);
            Assert.Contains("NOT VALID: practice action", w);
            string combo = HudLines.RunLineFit(3, "Any%", "1.0", new List<string> { M, "Mods", "the test bridge is on" }, 2, max);
            Assert.Equal("RUN #3 - NOT VALID: test bridge, ModAPI +1", combo);
            Assert.Contains("+", w);
            string lab = HudLines.RunLineFit(1, "a very long category label here", "1.2", new List<string> { "the test bridge is on" }, 0, max);
            Assert.True(lab.Length <= max);
            Assert.EndsWith("NOT VALID: test bridge", lab);
            Assert.Equal("RUN MODE #1 (Any%) v1.0 - NOT VALID: test bridge",
                HudLines.RunLineFit(1, "Any%", "1.0", new List<string> { "the test bridge is on" }, 0, 60));
            string one = HudLines.RunLine("RUN MODE #1 (Any%)", new List<string> { "the test bridge is on" }, 0);
            Assert.Equal("RUN MODE #1 (Any%) - NOT VALID: test bridge", one);
            Assert.True(one.Length <= HudLines.MaxLineChars);
            Assert.Equal("H - NOT VALID: ModAPI Detected", HudLines.RunLine("H", new List<string> { M }, 1));
            Assert.Equal("H - NOT VALID: tp, ModAPI", HudLines.RunLine("H", new List<string> { M, "tp" }, 1));
            Assert.Equal("H - NOT VALID: b, ModAPI +1", HudLines.RunLine("H", new List<string> { M, "a", "b" }, 1));
            Assert.Equal("H - NOT VALID: b +1", HudLines.RunLine("H", new List<string> { "a", "b" }, 0));
            Assert.Equal("H - NOT VALID: Mods, ModAPI", HudLines.RunLine("H", new List<string> { "Mods", M }, 2));
            Assert.Equal("H - NOT VALID: tp, ModAPI +1", HudLines.RunLine("H", new List<string> { M, "Mods", "tp" }, 2));
            Assert.Equal("H - NOT VALID: tp +1", HudLines.RunLine("H", new List<string> { "Mods", "tp" }, 1));
        }

        [Fact]
        public void MarkerPutsTheModApiFlagFirst()
        {
            Assert.Equal("", HudLines.Marker(false, null, null));
            Assert.Equal("teleport", HudLines.Marker(false, null, "teleport: Cave 5 (top)"));
            Assert.Equal("RUN MODE - attempt 1", HudLines.Marker(false, "RUN MODE - attempt 1", "teleport: x"));
            // Sticky: shown while clean too, above the tool or run mode's line.
            Assert.Equal("ModAPI", HudLines.Marker(true, null, null));
            Assert.Equal("ModAPI\nteleport", HudLines.Marker(true, null, "teleport: Cave 5 (top)"));
            // In run mode the run line says it (NOT VALID: ModAPI Detected): once, not twice.
            Assert.Equal("RUN MODE - attempt 1 - NOT VALID: ModAPI Detected",
                HudLines.Marker(true, "RUN MODE - attempt 1 - NOT VALID: ModAPI Detected", null));
        }

        [Fact]
        public void ShortReasonIsTheToolsName()
        {
            Assert.Equal("test bridge", HudLines.ShortReason("test bridge: screenshot"));
            Assert.Equal("savestate restore", HudLines.ShortReason("savestate restore (load)"));
            Assert.Equal("teleport", HudLines.ShortReason("teleport: Cave 5 (top)"));
            Assert.Equal("no blood, no stagger", HudLines.ShortReason("no blood, no stagger"));
            Assert.Equal("", HudLines.ShortReason(null));
        }

        [Fact]
        public void FindsLinesByModuleAndLabel()
        {
            Assert.Equal("Speed", HudLines.All[HudLines.Find("runinfo", "Speed")].Name);
            // The tracked items' slots (T-0752): one line each, behind Edit HUD's item rows.
            Assert.Equal("Item 1", HudLines.All[HudLines.Find("inventory", "Item1")].Name);
            Assert.Equal(HudLines.ItemFirst, HudLines.Find("inventory", "Item1"));
            Assert.Equal(HudLines.ItemFirst + 11, HudLines.Find("inventory", "Item12"));
            Assert.Equal("Items carried", HudLines.All[HudLines.Find("inventory", "Items")].Name);
            // The 100% totals left the HUD (T-0752): lines under the clock now.
            Assert.Equal(-1, HudLines.Find("collectibles", "Items"));
            // Not listed = always shown.
            Assert.Equal(-1, HudLines.Find("runinfo", "Something new"));
            Assert.Equal(-1, HudLines.Find("nosuchmodule", "Speed"));
            Assert.Equal(-1, HudLines.Find(null, "Speed"));
        }

        [Fact]
        public void HonestLabellingIsNeverSwitchable()
        {
            int locked = 0;
            foreach (HudLine l in HudLines.All)
            {
                if (!l.Locked) continue;
                locked++;
                Assert.False(l.Switchable);
                Assert.Null(l.ConfigKey);
                Assert.Contains("Always shown", l.Description);
            }
            Assert.Equal(1, locked);   // run mode's code (ON NOW and the practice marker went, T-0739)
            // A Pair can never land on a locked line.
            Assert.Equal(-1, HudLines.Find(HudLines.PluginModule, null));
        }

        private static readonly string[] LeanOff =
        {
            "ShowUpdate", "ShowSpeed", "ShowSpot", "ShowTotalSpeed", "ShowVelocity", "ShowPosition", "ShowItems",
            "ShowPracticeStatus", "ShowRunDelta", "ShowLoadRemoved", "ShowNextSplit", "ShowLastTime", "ShowPassengers", "ShowLoads",
            "ShowAttempts", "ShowRunTimer",
        };

        [Fact]
        public void EveryDefaultLabelIsAValueAndEndsInASpace()
        {
            foreach (string[] t in HudLines.DefaultText)
            {
                int i = HudLines.IndexOfKey(t[0]);
                Assert.True(i >= 0, t[0]);
                Assert.False(HudLines.All[i].Locked);
                Assert.EndsWith(" ", t[1]);
                Assert.Equal(t[1], HudLayout.CleanText(t[1]));
            }
            // The clock says what it is (and is LiveSplit's big number when popped out).
            Assert.DoesNotContain(HudLines.DefaultText, t => t[0] == "ShowRunTimer");
        }

        [Fact]
        public void ConfigKeysAreUniqueAndDefaultsAreLean()
        {
            HashSet<string> keys = new HashSet<string>();
            foreach (HudLine l in HudLines.All)
            {
                if (l.Locked) continue;
                // Every value has a layout key (T-0018: the 100% totals too).
                Assert.True(keys.Add(l.ConfigKey), l.ConfigKey);
                if (!l.Switchable) continue;
                // The lean default (T-0336): these are ticked by the runner.
                bool off = System.Array.IndexOf(LeanOff, l.ConfigKey) >= 0 || ItemValues.IsSlotKey(l.ConfigKey);
                Assert.Equal(!off, l.DefaultOn);
                Assert.False(string.IsNullOrEmpty(l.Description));
            }
            Assert.True(HudLines.IndexOfKey("ShowTitle") >= 0);
            Assert.Equal(-1, HudLines.IndexOfKey("Nope"));
        }

        [Fact]
        public void OnlyTheSpeedsOfferTheTrendColour()
        {
            Assert.True(HudLines.All[HudLines.IndexOfKey("ShowSpeed")].Trend);
            Assert.True(HudLines.All[HudLines.IndexOfKey("ShowTotalSpeed")].Trend);
            int offered = 0;
            for (int i = 0; i < HudLines.All.Length; i++)
            {
                if (!HudLines.All[i].Trend) continue;
                offered++;
                Assert.NotNull(HudLines.All[i].ConfigKey);   // kept in the layout by its key
                Assert.False(HudLines.All[i].Locked);
            }
            Assert.Equal(2, offered);
        }

        [Fact]
        public void CompactValuesUseFewerWords()
        {
            Assert.Equal("4.20", HudLines.Speed(4.2f, false));
            Assert.Equal("4.20", HudLines.Speed(4.2f, true));
            Assert.Equal("12   (3 stacks)", HudLines.Items(12, 3, false));
            Assert.Equal("12", HudLines.Items(12, 3, true));
            Assert.Equal("1.5, -2.0, 0.3", HudLines.Vector(1.5f, -2f, 0.26f, 1));
            Assert.Equal("up to date (v1.2.3)", HudLines.Update("up to date (v1.2.3)", false));
            Assert.Equal("up to date", HudLines.Update("up to date (v1.2.3)", true));
            Assert.Equal("v2 available (installed: 1)", HudLines.Update("v2 available (installed: 1)", true));
            Assert.Equal("Forest Overlay v1", HudLines.Title("1", false));
            Assert.Equal("Forest Overlay v1", HudLines.Title("1", true));
            Assert.Equal("Forest Overlay v1", HudLines.Title("1", false, false));
            Assert.Equal("Forest Overlay v1 PRACTICE", HudLines.Title("1", false, true));
            Assert.Equal("Forest Overlay v1 PRACTICE", HudLines.Title("1", true, true));
        }

        // The lean default (author, 2026-12-13, T-0739): a new profile shows
        // the title line and otherwise only values that appear on their own
        // when something is on (a hold warning, logs carried, pinned items,
        // freecam, the Dev previews and dumps). The timer popped out went off
        // too (author, 2026-12-23, T-0928).
        private static readonly string[] OnByDefault =
        {
            "ShowTitle", "ShowLockWarning", "ShowLogs", "ShowPinnedItems", "ShowFreecam",
            "ShowTrajectory", "ShowBoostPreview", "ShowDumps",
        };

        [Fact]
        public void ANewProfileShowsTheTitleAndOnlyValuesThatComeAndGo()
        {
            foreach (HudLine l in HudLines.All)
            {
                if (!l.Switchable) continue;
                Assert.True(l.DefaultOn == (System.Array.IndexOf(OnByDefault, l.ConfigKey) >= 0), l.ConfigKey);
            }
            Assert.False(HudLines.All[HudLines.IndexOfKey("ShowSpeed")].DefaultOn);
            Assert.Equal("PRACTICE", Watermark.Practice);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void OnAFreshInstallNothingButTheTitleStandsInTheColumn(bool devBuild)
        {
            for (int i = 0; i < HudLines.All.Length; i++)
            {
                HudLine l = HudLines.All[i];
                if (!l.Switchable || HudLines.IsTitle(i)) continue;
                if (l.ConfigKey == "ShowLockWarning") continue;   // a fault's line: only with the window open and no hold
                Assert.False(HudLines.ShownWith(i, l.DefaultOn, devBuild), l.ConfigKey);
            }
        }

        [Fact]
        public void TextSizeIsSMOrLWithASavedSizeLightingTheNearest()
        {
            // T-0846: S / M / L, M the skin's own
            Assert.Equal(new[] { 11, 0, 16 }, HudLines.ChoiceSizes);
            for (int i = 0; i < 3; i++) Assert.Equal(i, HudLines.SizeChoice(HudLines.ChoiceSizes[i]));
            Assert.Equal(1, HudLines.SizeChoice(0));
            Assert.Equal(0, HudLines.SizeChoice(10));
            Assert.Equal(0, HudLines.SizeChoice(12));
            Assert.Equal(1, HudLines.SizeChoice(14));
            Assert.Equal(2, HudLines.SizeChoice(18));
            Assert.Equal(2, HudLines.SizeChoice(24));
            // a hand-typed size still snaps to the nearest offered one when drawn
            Assert.Equal(1, HudLines.NearestSize(3));
            Assert.Equal(0, HudLines.NearestSize(-5));
            Assert.Equal("default", HudLines.SizeText(0));
            Assert.Equal("14 px", HudLines.SizeText(14));
        }

        [Fact]
        public void BoxScalesWithTextAndStaysOnScreen()
        {
            Assert.Equal(330f, HudLines.Width(0, 1920f));
            Assert.Equal(18f, HudLines.LineHeight(0));
            Assert.True(HudLines.Width(24, 1920f) > 330f);
            Assert.True(HudLines.LineHeight(24) > 18f);
            Assert.Equal(480f, HudLines.Width(24, 500f));   // never wider than the screen
            Assert.Equal(0f, HudLines.Clamp(-40f, 330f, 1920f));
            Assert.Equal(1590f, HudLines.Clamp(5000f, 330f, 1920f));
            Assert.Equal(0f, HudLines.Clamp(float.NaN, 330f, 1920f));
            Assert.Equal(0f, HudLines.Clamp(50f, 2000f, 1920f));   // bigger than the screen: pinned left
            Assert.Equal(10f, HudLines.Clamp(10f, 330f, 1920f));
        }
    }
}
