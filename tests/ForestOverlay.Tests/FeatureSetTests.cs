using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0786: the overlay features' ticks (the first-open box and Settings > GENERAL).
    public class FeatureSetTests
    {
        [Fact]
        public void SpotsAreAlwaysOnAndTheRestStartOff()
        {
            var s = new FeatureSet();
            Assert.True(s.On(Feature.None));
            for (int i = 0; i < FeatureSet.Count; i++) Assert.False(s.On(FeatureSet.At(i)));
            Assert.False(s.AllOn);
        }

        [Fact]
        public void ATakesEverythingThenNothing()
        {
            var s = new FeatureSet();
            bool all;
            s.Toggle(out all);
            Assert.True(all);
            Assert.True(s.AllOn);
            s.Toggle(out all);
            Assert.False(all);
            for (int i = 0; i < FeatureSet.Count; i++) Assert.False(s.On(FeatureSet.At(i)));
        }

        [Fact]
        public void AWithSomeTickedTakesEverything()
        {
            var s = new FeatureSet();
            s.Set(Feature.Views, true);
            bool all;
            s.Toggle(out all);
            Assert.True(all);
        }

        [Fact]
        public void VersionMovesOnlyOnAChange()
        {
            var s = new FeatureSet();
            int v = s.Version;
            s.Set(Feature.Paint, false);
            Assert.Equal(v, s.Version);
            s.Set(Feature.Paint, true);
            Assert.Equal(v + 1, s.Version);
            s.Set(Feature.Paint, true);
            Assert.Equal(v + 1, s.Version);
        }

        [Fact]
        public void TheRunFileShowsEverythingAndSpotsAlways()
        {
            var s = new FeatureSet();
            Assert.True(s.Shows(Feature.Views, false));
            Assert.False(s.Shows(Feature.Views, true));
            Assert.True(s.Shows(Feature.None, true));
            s.Set(Feature.Views, true);
            Assert.True(s.Shows(Feature.Views, true));
        }

        [Fact]
        public void EachTickHasAUniqueNameKeyAndNote()
        {
            var names = new System.Collections.Generic.HashSet<string>();
            var keys = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < FeatureSet.Count; i++)
            {
                Feature f = FeatureSet.At(i);
                Assert.True(names.Add(FeatureSet.Name(f)));
                Assert.True(keys.Add(FeatureSet.Key(f)));
                Assert.NotEqual("", FeatureSet.Note(f));
            }
            Assert.Equal("100%", FeatureSet.Name(Feature.Collect));
        }

        [Fact]
        public void TurningOffKeepsNothingOfItsOwn()
        {
            // hide, don't reset: the set holds ticks only, so a feature's own settings are untouched by it
            var s = new FeatureSet();
            s.Set(Feature.Game, true);
            s.Set(Feature.Game, false);
            s.Set(Feature.Game, true);
            Assert.True(s.On(Feature.Game));
        }

        // The run file: the practice file is not loaded, so nothing is hidden and no key is read (rule 12).
        [Fact]
        public void TheRunFileHidesNothingWhateverTheTicks()
        {
            var s = new FeatureSet();
            for (int i = 0; i < FeatureSet.Count; i++) Assert.True(s.Shows(FeatureSet.At(i), false));
            Assert.True(s.ShowsEither(Feature.Timing, Feature.Views, false));
        }

        [Fact]
        public void TheBoxReadsNoKeyInTheRunFileOrOnceAnswered()
        {
            Assert.Equal(FeatureBoxKey.None, FeatureBox.Decide(false, true, false, false, false));
            Assert.Equal(FeatureBoxKey.None, FeatureBox.Decide(false, false, true, false, false));
        }

        [Fact]
        public void EnterAnswersAndATogglesWhileTheBoxIsOn()
        {
            Assert.Equal(FeatureBoxKey.Answer, FeatureBox.Decide(true, true, false, false, false));
            Assert.Equal(FeatureBoxKey.Toggle, FeatureBox.Decide(true, false, true, false, false));
            Assert.Equal(FeatureBoxKey.None, FeatureBox.Decide(true, false, false, false, false));
        }

        [Fact]
        public void ATypedInATextFieldOrWithAModifierIsNotTheBoxs()
        {
            Assert.Equal(FeatureBoxKey.None, FeatureBox.Decide(true, false, true, false, true));
            Assert.Equal(FeatureBoxKey.None, FeatureBox.Decide(true, false, true, true, false));
        }

        // Timing off hides what is Timing's only; the Runs tab stays while Views keeps its replays.
        [Fact]
        public void TheRunsTabGoesOnlyWhenTimingAndViewsAreBothOff()
        {
            var s = new FeatureSet();
            Assert.False(s.ShowsEither(Feature.Timing, Feature.Views, true));
            s.Set(Feature.Views, true);
            Assert.True(s.ShowsEither(Feature.Timing, Feature.Views, true));
            s.Set(Feature.Views, false);
            s.Set(Feature.Timing, true);
            Assert.True(s.ShowsEither(Feature.Timing, Feature.Views, true));
            Assert.True(s.ShowsEither(Feature.Timing, Feature.None, true));
        }

        [Fact]
        public void ATickedOffFeatureKeepsItsOtherTicks()
        {
            var s = new FeatureSet();
            bool all; s.Toggle(out all);
            s.Set(Feature.Paint, false);
            Assert.True(s.On(Feature.Game));
            Assert.False(s.AllOn);
        }

        [Fact]
        public void SetSaysOnlyWhenATickWentOff()
        {
            var s = new FeatureSet();
            Assert.False(s.Set(Feature.Timing, true));    // off -> on
            Assert.False(s.Set(Feature.Timing, true));    // no change
            Assert.True(s.Set(Feature.Timing, false));    // on -> off: what it runs stops
            Assert.False(s.Set(Feature.Timing, false));
            Assert.False(s.Set(Feature.None, false));
        }


        // T-1251: something several features use is there while any of them is on.
        [Fact]
        public void ASharedControlShowsWhileAnyOfItsFeaturesIsOn()
        {
            var s = new FeatureSet();
            Assert.True(s.ShowsAny(0, true));                          // nobody's: always
            Assert.False(s.ShowsAny(FeatureSet.Replays, true));
            Assert.True(s.ShowsAny(FeatureSet.Replays, false));        // the run file hides nothing
            s.Set(Feature.Views, true);
            Assert.False(s.ShowsAny(FeatureSet.Replays, true));        // a replay is not Views'
            s.Set(Feature.Online, true);
            Assert.True(s.ShowsAny(FeatureSet.Replays, true));
            s.Set(Feature.Online, false);
            s.Set(Feature.Timing, true);
            Assert.True(s.ShowsAny(FeatureSet.Replays, true));
        }

        [Fact]
        public void EveryFeatureHasABitOfItsOwn()
        {
            Assert.Equal(0, FeatureSet.Bit(Feature.None));
            int all = 0;
            for (int i = 1; i <= FeatureSet.Count; i++)
            {
                int bit = FeatureSet.Bit((Feature)i);
                Assert.Equal(0, all & bit);
                all |= bit;
            }
        }

        // T-1250: a plain config row of a feature that is off is not offered in the search menu.
        [Theory]
        [InlineData("Splits", Feature.Timing)]
        [InlineData("DebugViews", Feature.Views)]
        [InlineData("Paint", Feature.Paint)]
        [InlineData("Inventory", Feature.Game)]
        [InlineData("Community", Feature.Online)]
        [InlineData("Hotkeys", Feature.None)]
        [InlineData("Runs", Feature.None)]
        public void AConfigSectionBelongsToItsFeature(string section, Feature f)
        {
            Assert.Equal(f, FeatureSet.OfSection(section));
        }

        // T-0812 (mock T-0712-first-open): 760 px wide at 1080 p, the page under it drawn on a repaint only.
        [Fact]
        public void TheBoxIsTheMocksWidthAndThePageUnderItTakesNoInput()
        {
            Assert.Equal(563f, FeatureBox.Width(1600f));
            Assert.Equal(460f, FeatureBox.Width(500f));
            Assert.True(FeatureBox.DrawPageUnder(true));
            Assert.False(FeatureBox.DrawPageUnder(false));
        }

        [Fact]
        public void TheBoxIsTheMocksHeight()
        {
            // T-0906: docs/mocks/T-0712-first-open.html .fbox measured at 1920 x 1080: 464 px with Spots and six ticks
            Assert.Equal(464f, FeatureBox.HeightPx(FeatureSet.Count));
            Assert.Equal(464f - 44f, FeatureBox.HeightPx(FeatureSet.Count - 1));
        }
    }
}
