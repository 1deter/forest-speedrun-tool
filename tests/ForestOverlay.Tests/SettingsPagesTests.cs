using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // Settings as pages (T-0748): key groups and labels, clashes, the hold numbers, the one send switch, the delete phrase.
    public class SettingsPagesTests
    {
        [Theory]
        [InlineData(false, false, false)]
        [InlineData(true, true, true)]
        [InlineData(true, false, false)]   // runs alone (the practice file's old fold): off, nothing the runner did not tick
        [InlineData(false, true, false)]
        public void TheOneSendSwitchIsOnOnlyWhenBothOldSettingsWere(bool runs, bool attempts, bool merged)
        {
            Assert.Equal(merged, SendSwitch.Merged(runs, attempts));
            Assert.Equal(runs != attempts, SendSwitch.NeedsMerge(runs, attempts));
        }

        [Fact]
        public void ACutKeyHasARowOnlyWhileBound()
        {
            // T-0782: free recordings are out of the 1.0 UI; a runner who bound the key still sees it
            Assert.True(KeyPage.IsCut("rec.toggle"));
            Assert.Equal(KeyPage.None, KeyPage.Of("rec.toggle", true, false));
            Assert.Equal(KeyPage.PracticeRuns, KeyPage.Of("rec.toggle", true, true));
            Assert.False(KeyPage.IsCut("practice.saveSpot"));
            Assert.Equal(KeyPage.PracticeRuns, KeyPage.Of("practice.saveSpot", true, false));
        }

        [Fact]
        public void TwoRowsOnOneKeyBothClashAndNoneNeverClashes()
        {
            int[] keys = { 283, 0, 47, 283, 0, 48, 47 };
            bool[] f = KeyClash.Flags(keys);
            Assert.Equal(new[] { true, false, true, true, false, false, true }, f);
            Assert.Empty(KeyClash.Flags(new int[0]));
            Assert.Equal(new[] { false }, KeyClash.Flags(new[] { 5 }));
        }

        [Theory]
        [InlineData("", false)]
        [InlineData("1,5", false)]
        [InlineData("9999", false)]
        [InlineData("abc", true)]
        [InlineData("-1", true)]
        public void ATypedHoldNumberThatCannotBeKeptIsBad(string typed, bool bad)
        {
            Assert.Equal(bad, HoldNumbers.Bad(typed));
        }

        [Theory]
        [InlineData("0.5", 10f, 0.5f)]
        [InlineData("0,75", 10f, 0.75f)]
        [InlineData(" 30 ", 3600f, 30f)]
        [InlineData("12 s", 3600f, 12f)]
        [InlineData("0", 10f, 0f)]
        [InlineData("1.37", 10f, 1.37f)]
        [InlineData("99", HoldNumbers.HoldMax, 5f)]   // past the most: the most (the hold guard's own cap)
        [InlineData("500", 3600f, 500f)]   // past the slider's reach: kept
        public void AHoldNumberIsReadAsTyped(string text, float max, float expected)
        {
            float v;
            Assert.True(HoldNumbers.TryParse(text, max, out v));
            Assert.Equal(expected, v, 3);
        }

        [Theory]
        [InlineData("")]
        [InlineData("abc")]
        [InlineData("-1")]
        [InlineData(null)]
        public void NotANumberIsRefused(string text)
        {
            float v;
            Assert.False(HoldNumbers.TryParse(text, 10f, out v));
        }

        [Theory]
        [InlineData(0.5f)]
        [InlineData(0.25f)]
        [InlineData(1.37f)]
        [InlineData(30f)]
        [InlineData(45f)]
        [InlineData(500f)]
        [InlineData(0f)]
        public void AnyHoldValueRoundTripsThroughItsText(float v)
        {
            float back;
            Assert.True(HoldNumbers.TryParse(HoldNumbers.Format(v), HoldNumbers.AfterMax, out back));
            Assert.Equal(v, back, 3);
            Assert.DoesNotContain("s", HoldNumbers.Format(v));   // no unit mark
        }

        [Fact]
        public void TheSliderSnapsToItsStepAndItsThumbStaysOnTheTrack()
        {
            Assert.Equal(0.5f, HoldNumbers.Snap(0.512f, HoldNumbers.HoldStep), 3);
            Assert.Equal(31f, HoldNumbers.Snap(30.6f, HoldNumbers.AfterStep), 3);
            Assert.Equal(0.25f, HoldNumbers.Fraction(0.5f, HoldNumbers.HoldSlider), 3);
            Assert.Equal(1f, HoldNumbers.Fraction(500f, HoldNumbers.AfterSlider), 3);
            Assert.Equal(0f, HoldNumbers.Fraction(-1f, HoldNumbers.AfterSlider), 3);
        }

        [Theory]
        [InlineData("run.startNewGame", false, KeyPage.Runs)]
        [InlineData("run.abort", true, KeyPage.PracticeRuns)]
        [InlineData("practice.goToSpot", true, KeyPage.PracticeRuns)]
        [InlineData("debug.freecam", true, KeyPage.PracticeRuns)]
        [InlineData("debug.noclip", true, KeyPage.PracticeRuns)]
        [InlineData("debug.fullbright", true, KeyPage.PracticeRuns)]
        [InlineData("paint.undo", true, KeyPage.Paint)]
        [InlineData("timer.free.startStop", false, KeyPage.Timer)]
        [InlineData("timer.free.undoSplit", true, KeyPage.Timer)]
        [InlineData("run.showTimer", false, KeyPage.Timer)]
        [InlineData("run.showTimer", true, KeyPage.Timer)]
        [InlineData("panel.main", false, KeyPage.Overlay)]
        [InlineData("ui.toggleAll", false, KeyPage.Overlay)]
        [InlineData("panel.search", false, KeyPage.Overlay)]
        [InlineData("tab.runs", false, KeyPage.Tabs)]
        [InlineData("dump.write", false, KeyPage.None)]        // the Developer tab's
        [InlineData("debug.trajectory", false, KeyPage.None)]  // beside its switch
        [InlineData("live.stop", false, KeyPage.Other)]        // a new key is never hidden
        [InlineData("zone.place", true, KeyPage.ZoneEditor)]   // the modes' groups (T-0776)
        [InlineData("zone.done", true, KeyPage.ZoneEditor)]    // Enter leaves: a bind too (T-0776 review)
        [InlineData("replay.cursor", true, KeyPage.Replay)]
        [InlineData("fly.slow", true, KeyPage.Fly)]
        [InlineData("view.hide", true, KeyPage.Fly)]           // T-1066: with the keys they are read beside
        [InlineData("view.undo", true, KeyPage.Fly)]
        public void EveryKeyHasItsGroup(string id, bool practice, int group)
        {
            Assert.Equal(group, KeyPage.Of(id, practice));
        }

        [Fact]
        public void EveryGroupIsInOneColumn()
        {
            foreach (bool practice in new[] { false, true })
            {
                int[] l = practice ? KeyPage.LeftPractice : KeyPage.LeftRunFile, r = practice ? KeyPage.RightPractice : KeyPage.RightRunFile;
                for (int g = 0; g < KeyPage.Headings.Length; g++)
                {
                    if (!practice && (g == KeyPage.PracticeRuns || g == KeyPage.Paint || g >= KeyPage.ZoneEditor)) continue;   // the practice file's
                    if (practice && g == KeyPage.Runs) continue;
                    Assert.Equal(1, System.Array.FindAll(l, x => x == g).Length + System.Array.FindAll(r, x => x == g).Length);
                }
            }
        }

        [Fact]
        public void ARowSaysItShortly()
        {
            Assert.Equal("Abort run", KeyPage.Label("run.abort", "Abort run"));
            Assert.Equal("Hide shape", KeyPage.Label("view.hide", "Hide the shape aimed at"));
            Assert.Equal("Undo hide", KeyPage.Label("view.undo", "Bring back the last hidden shape"));
            Assert.Equal("Next comparison", KeyPage.Label("run.cycleComparison", "Splits: next comparison"));
            Assert.Equal("100%", KeyPage.Label("tab.collectibles", "Open 100% tab"));
            Assert.Equal("Undo split", KeyPage.Label("timer.free.undoSplit", "Free timer: undo split"));
            Assert.Equal("Show / hide", KeyPage.Label("run.showTimer", "Show / hide the timer"));
            Assert.Equal("Something new", KeyPage.Label("x.y", "Something new"));
            Assert.Equal("Remove zone", KeyPage.Label("zone.remove", "Zone editor: remove the picked checkpoint"));
            Assert.Equal("Done", KeyPage.Label("zone.done", "Zone editor: done (leave)"));
            Assert.Equal("Slow", KeyPage.Label("fly.slow", "Fly: slow (hold)"));
            // the Dev build's live-session keys: short names, not their sentences (T-0888)
            Assert.Equal("Live: click steps", KeyPage.Label("live.click", "Hold to click the live steps panel (frees the mouse, holds the player still)"));
            Assert.Equal("Live: reply", KeyPage.Label("live.reply", "Type a reply to deter (frees the mouse, holds the player still; Enter sends, Esc cancels)"));
        }

        [Fact]
        public void OverlayTabsRunInTheTabRowsOrder()
        {
            // made in any order (the reverse here), drawn Practice, Views, 100%, Settings, Updates, Developer (T-0888)
            string[] ids = { "tab.developer", "tab.update", "tab.settings", "tab.collectibles", "tab.debugview", "tab.practice" };
            int[] o = KeyPage.RowsInOrder(ids);
            string[] want = { "tab.practice", "tab.debugview", "tab.collectibles", "tab.settings", "tab.update", "tab.developer" };
            for (int i = 0; i < want.Length; i++) Assert.Equal(want[i], ids[o[i]]);
        }

        [Theory]
        [InlineData("delete runs", true)]
        [InlineData("  Delete Runs ", true)]
        [InlineData("delete my runs", false)]
        [InlineData("delete", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void DeleteWorksOnlyOnceThePhraseIsTyped(string typed, bool ok)
        {
            Assert.Equal(ok, DeletePhrase.Matches(typed));
        }

        [Fact]
        public void TheResetMarkIsDrawn()
        {
            byte[] a = IconImage.Alpha(IconKind.Reset, 14);
            Assert.Contains(a, b => b == 255);
            Assert.Contains(a, b => b == 0);
        }

        [Theory]
        [InlineData(DeathChoice.GameDeath, false, 0, false)]
        [InlineData(DeathChoice.ReloadSave, false, 1, true)]
        [InlineData(DeathChoice.RestartSpot, false, 1, true)]
        [InlineData(DeathChoice.GameDeath, true, 0, false)]
        [InlineData(DeathChoice.ReloadSave, true, 1, true)]
        [InlineData(DeathChoice.RestartSpot, true, 2, false)]
        [InlineData(DeathChoice.ReviveAtSpot, true, 3, false)]
        public void DeathRowsGreyWhatTheAnswerDoesNotUse(DeathChoice c, bool practice, int answer, bool reloadRows)
        {
            Assert.Equal(answer, DeathRows.AnswerIndex(c, practice));
            Assert.Equal(reloadRows, DeathRows.ReloadRowsApply(c, practice));
        }

        [Fact]
        public void DeathAnswersMapBack()
        {
            Assert.Equal(DeathChoice.GameDeath, DeathRows.ChoiceAt(0, false));
            Assert.Equal(DeathChoice.ReloadSave, DeathRows.ChoiceAt(1, false));
            for (int i = 0; i < 4; i++) Assert.Equal((DeathChoice)i, DeathRows.ChoiceAt(i, true));
            Assert.True(DeathRows.IsFailure("reload failed: x - load from the menu"));
            Assert.True(DeathRows.IsFailure("reload gave up: title screen never appeared"));
            Assert.True(DeathRows.IsFailure("reload unavailable: TitleScreen methods not found"));
            Assert.False(DeathRows.IsFailure("reloaded slot 2"));
            Assert.False(DeathRows.IsFailure(null));
        }

        [Fact]
        public void PagesRunDeathsBeforeThePracticePagesAndGeneralLast()
        {
            Assert.Equal(SettingsPages.Titles.Length, SettingsPages.Order.Length);
            Assert.Equal(new[] { SettingsPages.Keys, SettingsPages.Controls, SettingsPages.Deaths }, new[] { SettingsPages.Order[0], SettingsPages.Order[1], SettingsPages.Order[2] });
            Assert.Equal(new[] { SettingsPages.Game, SettingsPages.Paint }, new[] { SettingsPages.Order[3], SettingsPages.Order[4] });
            Assert.Equal("GAME", SettingsPages.Titles[SettingsPages.Game]);
            Assert.Equal(SettingsPages.General, SettingsPages.Order[SettingsPages.Order.Length - 1]);
            Assert.Equal("DEATHS", SettingsPages.Titles[SettingsPages.Deaths]);
            var seen = new System.Collections.Generic.HashSet<int>(SettingsPages.Order);
            Assert.Equal(SettingsPages.Order.Length, seen.Count);
        }

        [Fact]
        public void A_key_label_stops_before_its_key()
        {
            Assert.Equal(640f - 32f - 120f - 16f, KeyPage.LabelRoom(640f, 32f, 120f, 16f));
            Assert.Equal(0f, KeyPage.LabelRoom(100f, 32f, 120f, 16f));
        }

        [Fact]
        public void No_performance_or_loads_page()
        {
            Assert.DoesNotContain("PERFORMANCE", SettingsPages.Titles);
            Assert.DoesNotContain("LOADS", SettingsPages.Titles);
        }
    
        [Fact]
        public void AGameNumberIsKeptOnlyInsideItsRange()
        {
            int v;
            Assert.True(GameNumbers.TryParse(" 12 ", GameNumbers.LogsMin, GameNumbers.LogsMax, out v));
            Assert.Equal(12, v);
            Assert.False(GameNumbers.TryParse("0", GameNumbers.LogsMin, GameNumbers.LogsMax, out v));
            Assert.False(GameNumbers.TryParse("100", GameNumbers.LogsMin, GameNumbers.LogsMax, out v));
            Assert.False(GameNumbers.TryParse("-3", 1, 9999, out v));
            Assert.False(GameNumbers.TryParse("1.5", 1, 9999, out v));
            Assert.False(GameNumbers.TryParse("", 1, 9999, out v));
            Assert.True(GameNumbers.TryParse("9999", ItemCaps.MinCap, ItemCaps.MaxCap, out v));
            Assert.False(GameNumbers.TryParse("10000", ItemCaps.MinCap, ItemCaps.MaxCap, out v));
        }

        [Fact]
        public void ATypedNumberTurnsRedOnlyWhenItCannotBeKept()
        {
            Assert.False(GameNumbers.Bad("", 1, 99));
            Assert.False(GameNumbers.Bad(null, 1, 99));
            Assert.False(GameNumbers.Bad("50", 1, 99));
            Assert.True(GameNumbers.Bad("150", 1, 99));
            Assert.True(GameNumbers.Bad("x", 1, 99));
        }

        // audit r3 I-0264: a group's rows in the mock's order, the rest after in the order made.
        [Fact]
        public void KeyRowsFollowTheMocksOrder()
        {
            string[] ids = { "run.resultsUp", "run.manualSplit", "run.resultsToggle", "run.resultsWatch", "run.startNewGame", "run.abort", "panel.search", "panel.main", "run.resultsDown" };
            int[] order = KeyPage.RowsInOrder(ids);
            string[] got = new string[order.Length];
            for (int i = 0; i < order.Length; i++) got[i] = ids[order[i]];
            Assert.Equal(new[] { "run.startNewGame", "run.abort", "run.manualSplit", "run.resultsWatch", "run.resultsToggle", "panel.main", "panel.search", "run.resultsUp", "run.resultsDown" }, got);
        }
    }
}
