using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-1321: which edited spots go to the website by themselves, and when.
    public class SpotEditsTests
    {
        private const string Me = "r-00000000000000aa", Other = "r-00000000000000bb";

        private static SiteSpot Listed(string owner) { return new SiteSpot { Id = "s-1", Owner = owner }; }

        private static SpotEditStep At(float now, bool here = true, bool settled = true, bool canSend = true,
                                       float edited = 100f, float list = 90f, SiteSpot site = null)
        {
            return SpotEdits.Step(here, settled, canSend, now, edited, list, site, Me);
        }

        [Fact]
        public void AnOwnListedSpotGoesOnceLeftAlone()
        {
            Assert.Equal(SpotEditStep.Wait, At(105f, site: Listed(Me)));
            Assert.Equal(SpotEditStep.Send, At(100f + SpotEdits.Quiet, site: Listed(Me)));
            Assert.Equal(SpotEditStep.Wait, At(200f, settled: false, site: Listed(Me)));
        }

        [Fact]
        public void ASpotThatWasNeverSharedStaysHere()
        {
            // the list was read before the edit: it may have been put there since
            Assert.Equal(SpotEditStep.AskList, At(200f));
            Assert.Equal(SpotEditStep.AskList, At(200f, list: float.NaN));
            Assert.Equal(SpotEditStep.Drop, At(200f, list: 150f));
            // another runner's spot under the same id
            Assert.Equal(SpotEditStep.Drop, At(200f, site: Listed(Other)));
            Assert.Equal(SpotEditStep.Drop, At(200f, site: Listed("")));
        }

        [Fact]
        public void WithSendingOffItIsKept_ADeletedOneIsNot()
        {
            Assert.Equal(SpotEditStep.Wait, At(200f, canSend: false, site: Listed(Me)));
            Assert.Equal(SpotEditStep.Drop, At(200f, here: false, canSend: false, site: Listed(Me)));
        }

        [Fact]
        public void TheMarksOutliveTheGame()
        {
            SpotEdits e = new SpotEdits();
            Assert.True(e.Mark("s-1", 5f));
            Assert.False(e.Mark("S-1", 9f));   // the file is not written again
            Assert.Equal(9f, e.EditedAt(0));
            Assert.True(e.Mark("s-2", 6f));
            Assert.False(e.Mark("", 6f));

            SpotEdits next = new SpotEdits();
            next.Load(e.Text().Replace("\n", "\r\n"));
            Assert.Equal(2, next.Count);
            Assert.Equal("s-1", next.IdAt(0));
            Assert.Equal(SpotEditStep.Send, SpotEdits.Step(true, true, true, 0f, next.EditedAt(0), 0f, Listed(Me), Me));

            Assert.True(next.Remove("s-1"));
            Assert.False(next.Remove("s-1"));
            Assert.Equal("s-2\n", next.Text());

            next.Mark("s-3", 8f);
            next.Load("s-3\ns-4\n");   // the file could not be read at the start: read before it is written
            Assert.Equal(8f, next.EditedAt(1));
            Assert.Equal("s-2\ns-3\ns-4\n", next.Text());
            Assert.Equal(0, new SpotEdits().Count);
        }
    }
}
