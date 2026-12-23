using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // I-0461: with Online off Compare to offers no other runner.
    public class OnlineOffBoardTests
    {
        private static List<BoardEntry> One(string runner, long id)
        {
            BoardEntry e = new BoardEntry();
            e.RunnerId = runner; e.Name = runner; e.RunId = id; e.Duration = 10f;
            List<BoardEntry> l = new List<BoardEntry>();
            l.Add(e);
            return l;
        }

        [Fact]
        public void NoneWithOnlineOff() { Assert.Empty(SiteBoard.Offered(false, One("a", 1), One("b", -1))); }

        [Fact]
        public void BothListsWithOnlineOn() { Assert.Equal(2, SiteBoard.Offered(true, One("a", 1), One("b", -1)).Count); }
    }
}
