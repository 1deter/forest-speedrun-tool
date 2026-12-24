using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The watcher's food, effigies and spawners, noted as they wake (Data/KnownOnes, T-2154).
    public class KnownOnesTests
    {
        [Fact]
        public void EachIsKnownOnce()
        {
            KnownOnes<string> k = new KnownOnes<string>();
            Assert.True(k.Add(1, "steak"));
            Assert.False(k.Add(1, "steak"));
            Assert.True(k.Add(2, "fish"));
            Assert.Equal(2, k.Count);
        }

        [Fact]
        public void TheGoneAreForgottenAndTheOthersKeepTheirOrder()
        {
            KnownOnes<string> k = new KnownOnes<string>();
            string[] all = { "a", "gone", "b", "gone", "c" };
            for (int i = 0; i < all.Length; i++) k.Add(i, all[i]);
            List<string> into = new List<string> { "from before" };
            k.Living(into, delegate(string s) { return s == "gone"; });
            Assert.Equal(new[] { "a", "b", "c" }, into);
            Assert.Equal(3, k.Count);
            k.Living(into, delegate(string s) { return s != "b"; });
            Assert.Equal(new[] { "b" }, into);
        }

        [Fact]
        public void ALoadForgetsTheOldWorldAndItsIds()
        {
            KnownOnes<string> k = new KnownOnes<string>();
            k.Add(1, "old");
            k.Add(2, "new");
            k.Prune(delegate(string s) { return s == "old"; });
            Assert.Equal(1, k.Count);
            Assert.False(k.Add(2, "new"));
            Assert.True(k.Add(1, "another"));
        }
    }
}
