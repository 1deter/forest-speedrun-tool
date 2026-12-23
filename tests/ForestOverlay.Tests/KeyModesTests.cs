using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0776: a mode owns its keys while it is open (Data/KeyModes).
    public class KeyModesTests
    {
        [Theory]
        [InlineData("zone.place", KeyModes.Zone)]
        [InlineData("replay.pause", KeyModes.Replay)]
        [InlineData("fly.up", KeyModes.Fly)]
        [InlineData("view.hide", KeyModes.View)]      // T-1066: aim and hide while flying
        [InlineData("view.undo", KeyModes.View)]
        [InlineData("view.next", KeyModes.View)]
        [InlineData("view.panel", KeyModes.View)]
        [InlineData("paint.undo", KeyModes.Global)]   // paint reads beside the global keys
        [InlineData("practice.goToSpot", KeyModes.Global)]
        [InlineData("zone", KeyModes.Global)]
        [InlineData("", KeyModes.Global)]
        [InlineData(null, KeyModes.Global)]
        public void ABindsModeIsItsIdsPrefix(string id, int mode)
        {
            Assert.Equal(mode, KeyModes.Of(id));
            Assert.Equal(mode != KeyModes.Global, KeyModes.IsMode(id));
        }

        [Fact]
        public void APairOfASwitchedOffFeatureHoldsNoKeyOff()
        {
            const int f7 = 288, shift = KeyChord.LeftShift;
            int[] modes = { KeyModes.Global, KeyModes.Global };
            for (int on = 0; on < 2; on++)
            {
                bool[] shown = { true, on == 1 };   // F7 alone; Shift + F7 of a feature on or off
                int[] keys = { f7, f7 }, helds = { 0, shift };
                for (int i = 0; i < 2; i++)
                    if (!KeyModes.Counts(KeyModes.Global, modes[i], shown[i])) { keys[i] = 0; helds[i] = 0; }
                Assert.Equal(on == 0, KeyChord.Fires(0, keys, helds, 2, k => k == f7 || k == shift));
            }
            Assert.True(KeyModes.Counts(KeyModes.Fly, KeyModes.Fly, false));   // a mode's key works whenever its mode reads it
        }

        [Fact]
        public void ModesReadTogetherAreTheSameModeOrFlyingInsideOne()
        {
            Assert.True(KeyModes.Together(KeyModes.Global, KeyModes.Global));
            Assert.True(KeyModes.Together(KeyModes.Replay, KeyModes.Replay));
            Assert.True(KeyModes.Together(KeyModes.Zone, KeyModes.Fly));
            // T-1066: the view keys are read with the fly keys, never with the zone editor's or the
            // replay's, so Mouse 1 can hide a shape and place a zone corner
            Assert.True(KeyModes.Together(KeyModes.View, KeyModes.Fly));
            Assert.False(KeyModes.Together(KeyModes.View, KeyModes.Zone));
            Assert.False(KeyModes.Together(KeyModes.View, KeyModes.Replay));
            Assert.False(KeyModes.Together(KeyModes.View, KeyModes.Global));
            Assert.True(KeyModes.Together(KeyModes.Fly, KeyModes.Replay));
            Assert.False(KeyModes.Together(KeyModes.Zone, KeyModes.Replay));
            Assert.False(KeyModes.Together(KeyModes.Global, KeyModes.Replay));
            Assert.False(KeyModes.Together(KeyModes.Fly, KeyModes.Global));
        }

        [Fact]
        public void TheSameKeyInTwoModesOrInAModeAndPlayIsNoClash()
        {
            // R: restart in play, rewind in a replay, turn the grid in the zone editor.
            int[] keys = { 82, 82, 82, 82 };
            int[] modes = { KeyModes.Global, KeyModes.Replay, KeyModes.Zone, KeyModes.Global };
            Assert.Equal(new[] { true, false, false, true }, KeyModes.Flags(keys, modes));
        }

        [Fact]
        public void AFlyKeyClashesWithTheZoneEditorAndTheReplayNotWithPlay()
        {
            int[] keys = { 119, 119, 119, 119, 0, 0 };
            int[] modes = { KeyModes.Fly, KeyModes.Zone, KeyModes.Replay, KeyModes.Global, KeyModes.Fly, KeyModes.Fly };
            Assert.Equal(new[] { true, true, true, false, false, false }, KeyModes.Flags(keys, modes));
            Assert.Empty(KeyModes.Flags(new int[0], new int[0]));
        }

        [Fact]
        public void AnOpenModeHoldsOffTheGlobalKeysItReads()
        {
            int[] keys = { 273, 32, 82 };   // replay faster Up, replay pause Space, zone turn R
            int[] modes = { KeyModes.Replay, KeyModes.Replay, KeyModes.Zone };
            bool[] open = new bool[KeyModes.Count];
            Assert.False(KeyModes.Owned(273, keys, modes, 3, open));   // nothing open: the finish screen's Up scrolls

            open[KeyModes.Replay] = true;
            Assert.True(KeyModes.Owned(273, keys, modes, 3, open));
            Assert.True(KeyModes.Owned(32, keys, modes, 3, open));
            Assert.False(KeyModes.Owned(82, keys, modes, 3, open));    // the zone editor is closed
            Assert.False(KeyModes.Owned(0, keys, modes, 3, open));

            open[KeyModes.Zone] = true;
            Assert.True(KeyModes.Owned(82, keys, modes, 3, open));
        }

        [Fact]
        public void TheFreecamKeysAreAListAndNeverDashesAlone()
        {
            // I-0179: a key list, not a sentence; nothing bound reads "unbound", never "- - - -".
            Assert.Equal("Freecam keys: WASD move, Q / E down / up, Left Shift fast, Left Ctrl slow",
                ZoneEditorLegend.FlyList("W", "A", "S", "D", "Q", "E", "Left Shift", "Left Ctrl"));
            Assert.Equal("Freecam keys: unbound", ZoneEditorLegend.FlyList("", "", "", "", "", "", "", ""));
            Assert.Equal("Freecam keys: - / E down / up", ZoneEditorLegend.FlyList("", "", "", "", "", "E", "", null));
            Assert.Equal("Freecam keys: W - S D move, Left Ctrl slow", ZoneEditorLegend.FlyList("W", "", "S", "D", null, null, "", "Left Ctrl"));
        }

        [Fact]
        public void TheReplayHelpNamesTheBoundKeys()
        {
            // The T-0776 review: the Runs tab's help reads the binds; T-0783's keys.
            string[] replay = { "P", "Shift + J", "Shift + L", "J", "L", ",", ".", "Down", "Up", "V", "1", "2", "3", "Right mouse" };
            string[] fly = { "W", "A", "S", "D", "Q", "E", "Left Shift" };
            Assert.Equal(ReplayBar.KeyCount, replay.Length);
            string help = ReplayBar.Help(replay, fly);
            Assert.Contains("P play / pause, J / L 5 s back / on (Shift + J / Shift + L 1 s)", help);
            Assert.Contains("V the next view, 1 / 2 / 3 the splits, inputs and actions, Right mouse frees the cursor", help);
            Assert.Contains("Esc stops. At the end P plays it from the start; the restart key does nothing in a replay.", help);
            Assert.Contains("Free cam: W A S D fly, Q / E down / up, Left Shift faster.", help);
            Assert.DoesNotContain("Space", help);
        }

        [Fact]
        public void TheReplayKeyRowHasAWordPerItem()
        {
            Assert.Equal(ReplayBar.Items, ReplayBar.Words.Length);
            Assert.Equal("5 S", ReplayBar.Words[ReplayBar.ItemFive]);
            Assert.Equal("CURSOR", ReplayBar.Words[ReplayBar.ItemCursor]);
            Assert.Equal(3, ReplayBar.ShowWords.Length);
            Assert.Equal(2, ReplayBar.ViewWords.Length);
            Assert.Equal("ZOOM", ReplayBar.Words[ReplayBar.ItemZoom]);
        }

        [Fact]
        public void GlobalBindsNeverHoldEachOtherOff()
        {
            int[] keys = { 290 };
            int[] modes = { KeyModes.Global };
            bool[] open = { true, true, true, true };
            Assert.False(KeyModes.Owned(290, keys, modes, 1, open));
        }
    }
}
