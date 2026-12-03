using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0471: the subscriber prune runs once per load, whichever watcher asks first.
    public class OncePerLoadTests
    {
        [Fact]
        public void FirstAskOfALoadWins_TheSecondIsRefused()
        {
            OncePerLoad g = new OncePerLoad();
            g.Observe(true);                 // a load starts
            Assert.True(g.TryTake());        // SavestateModule's watcher sees the end first
            g.Observe(true);                 // GameFixesModule's watcher has not polled yet
            g.Observe(true);
            g.Observe(false);                // now it sees the end too
            Assert.False(g.TryTake());
        }

        [Fact]
        public void ReArmsOnlyWhenTheNextLoadStarts()
        {
            OncePerLoad g = new OncePerLoad();
            g.Observe(true);
            g.Observe(false);
            Assert.True(g.TryTake());
            g.Observe(false);
            Assert.False(g.TryTake());
            g.Observe(true);                 // the next load
            g.Observe(true);
            Assert.True(g.TryTake());
            Assert.False(g.TryTake());
        }

        [Fact]
        public void TheFirstLoadOfTheSessionIsTaken()
        {
            OncePerLoad g = new OncePerLoad();
            Assert.True(g.TryTake());        // no load seen yet: armed
        }
    }
}
