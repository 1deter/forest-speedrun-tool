using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class TabKeepTests
    {
        private static readonly object Practice = new object(), Views = new object(), Collect = new object(), Settings = new object(), Updates = new object();

        [Fact]
        public void The_open_tab_follows_a_tab_added_before_it()
        {
            List<object> was = new List<object> { Practice, Settings, Updates };
            List<object> now = new List<object> { Practice, Views, Collect, Settings, Updates };
            Assert.Equal(3, TabKeep.Place(was, 1, now));
            Assert.Equal(0, TabKeep.Place(was, 0, now));
        }

        [Fact]
        public void The_open_tab_follows_a_tab_taken_before_it()
        {
            List<object> was = new List<object> { Practice, Views, Settings, Updates };
            List<object> now = new List<object> { Practice, Settings, Updates };
            Assert.Equal(1, TabKeep.Place(was, 2, now));
            Assert.Equal(-1, TabKeep.Place(was, 1, now));   // the open tab itself is gone
            Assert.Equal(-1, TabKeep.Place(was, 9, now));
        }
    }
}
