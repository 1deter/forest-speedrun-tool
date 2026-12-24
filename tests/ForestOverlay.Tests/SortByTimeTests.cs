using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The meat in the bag, in the order it turns (Data/SortByTime, T-2290).
    public class SortByTimeTests
    {
        [Theory]
        [InlineData("", "")]
        [InlineData("5a", "5a")]
        [InlineData("1a 2b 3c", "1a 2b 3c")]
        [InlineData("3a 1b 2c", "1b 2c 3a")]
        [InlineData("2a 2b 1c 2d 1e", "1c 1e 2a 2b 2d")]
        public void TheFirstToTurnStandsFirst(string from, string to)
        {
            List<string> all = new List<string>(from.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries));
            SortByTime.Sort(all, delegate(object o) { return ((string)o)[0] - '0'; });
            Assert.Equal(to, string.Join(" ", all.ToArray()));
        }
    }
}
