using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class CutWindowTests
    {
        [Fact]
        public void ShutUntilAskedForAndAgainAfterItsTime()
        {
            CutWindow w = new CutWindow();
            Assert.False(w.Open(0f));
            w.For(10f, 3f);
            Assert.True(w.Open(10f));
            Assert.True(w.Open(12.9f));
            Assert.False(w.Open(13f));
        }

        [Fact]
        public void AShorterAskNeverCutsALongerOne()
        {
            CutWindow w = new CutWindow();
            w.For(10f, 30f);
            w.For(11f, 1f);
            Assert.True(w.Open(39f));
        }

        [Fact]
        public void TheEndOfALoadShortensIt()
        {
            CutWindow w = new CutWindow();
            w.For(10f, 30f);
            w.Until(11f, 1f);
            Assert.True(w.Open(11.9f));
            Assert.False(w.Open(12f));
        }

        [Fact]
        public void InsideACallWhateverTheTime()
        {
            CutWindow w = new CutWindow();
            w.Begin();
            w.Begin();
            w.End();
            Assert.True(w.Open(5f));
            w.End();
            w.End();   // one too many
            Assert.False(w.Open(5f));
            w.Begin();
            Assert.True(w.Open(5f));
        }

        [Fact]
        public void ClosedIsClosed()
        {
            CutWindow w = new CutWindow();
            w.For(1f, 30f);
            w.Begin();
            w.Close();
            Assert.False(w.Open(2f));
        }
    }
}
