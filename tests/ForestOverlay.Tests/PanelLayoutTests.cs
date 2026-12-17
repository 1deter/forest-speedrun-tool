using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The Panels mode's places across sessions (T-0772).
    public class PanelLayoutTests
    {
        [Fact]
        public void FormatAndParseRoundTrip()
        {
            List<PanelLayout.Place> places = new List<PanelLayout.Place>
            {
                new PanelLayout.Place(PanelLayout.Launcher, 24f, 70f, 250f, 330f),
                new PanelLayout.Place("Runs", 282.5f, 70f, 430f, 420f),
            };
            string text = PanelLayout.Format(places);
            Assert.Equal("@launcher\t24\t70\t250\t330\nRuns\t282.5\t70\t430\t420\n", text);
            List<PanelLayout.Place> back = PanelLayout.Parse(text);
            Assert.Equal(2, back.Count);
            Assert.Equal("Runs", back[1].Name);
            Assert.Equal(282.5f, back[1].X);
            Assert.Equal(420f, back[1].H);
        }

        [Fact]
        public void BadLinesAreSkipped()
        {
            string text = "Runs\t1\t2\t3\t4\r\n" +      // CRLF still reads
                          "broken line\n" +
                          "Timer\tx\t2\t3\t4\n" +
                          "Zero\t1\t2\t0\t4\n" +
                          "\t1\t2\t3\t4\n" +
                          "Practice\t1,5\t2\t3\t4\n";   // a comma is no invariant number
            List<PanelLayout.Place> p = PanelLayout.Parse(text);
            Assert.Single(p);
            Assert.Equal("Runs", p[0].Name);
            Assert.Empty(PanelLayout.Parse(null));
        }

        [Fact]
        public void NamesWithTabsAreNotWritten()
        {
            string text = PanelLayout.Format(new[] { new PanelLayout.Place("a\tb", 1f, 1f, 1f, 1f), null });
            Assert.Equal("", text);
        }

        [Fact]
        public void FindIgnoresCase()
        {
            List<PanelLayout.Place> p = PanelLayout.Parse("Runs\t1\t2\t3\t4\n");
            Assert.NotNull(PanelLayout.Find(p, "RUNS"));
            Assert.Null(PanelLayout.Find(p, "Timer"));
        }

        [Fact]
        public void APlaceOffAScreenDoesNotFit()
        {
            PanelLayout.Place p = new PanelLayout.Place("Runs", 1400f, 70f, 430f, 420f);
            Assert.True(PanelLayout.Fits(p, 1920f, 1080f));
            Assert.False(PanelLayout.Fits(p, 1366f, 768f));
            Assert.False(PanelLayout.Fits(new PanelLayout.Place("x", -5f, 0f, 10f, 10f), 100f, 100f));
            Assert.False(PanelLayout.Fits(null, 100f, 100f));
        }
    }
}
