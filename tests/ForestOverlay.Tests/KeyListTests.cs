using System;
using System.Collections.Generic;
using System.Linq;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class KeyListTests
    {
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(31)]
        [InlineData(32)]
        [InlineData(33)]
        [InlineData(1000)]
        public void HoldsWhatAListHolds(int n)
        {
            KeyList<AnimYawKey> k = new KeyList<AnimYawKey>();
            List<AnimYawKey> l = new List<AnimYawKey>();
            for (int i = 0; i < n; i++)
            {
                AnimYawKey y = new AnimYawKey { T = i, Yaw = i * 0.5f };
                k.Add(y);
                l.Add(y);
                Assert.Equal(y, k[k.Count - 1]);
            }
            Assert.Equal(l.Count, k.Count);
            Assert.Equal(l, k.ToList());                    // the interface's way (CopyTo)
            int at = 0;
            foreach (AnimYawKey y in k) Assert.Equal(l[at++], y);   // the struct's
            Assert.Equal(n, at);
            for (int i = 0; i < n; i++) Assert.Equal(l[i], k[i]);
            Assert.Throws<ArgumentOutOfRangeException>(() => k[n]);
            Assert.Throws<ArgumentOutOfRangeException>(() => k[-1]);
        }

        [Fact]
        public void AKeyIsReplacedAndAClearedListStartsOver()
        {
            KeyList<int> k = new KeyList<int>();
            k.AddRange(Enumerable.Range(0, 100));
            k[64] = -1;
            Assert.Equal(63, k[63]);
            Assert.Equal(-1, k[64]);
            Assert.Equal(65, k[65]);
            Assert.Equal(64, k.IndexOf(-1));
            Assert.False(k.Contains(64));
            k.Clear();
            Assert.Empty(k);
            Assert.Throws<ArgumentOutOfRangeException>(() => k[0]);
            k.Add(7);
            Assert.Equal(7, k[0]);
            Assert.Single(k);
        }

        // What it is for: a fight's keys asked for three times what they take.
        [Fact]
        public void GrowingAsksForLittleMoreThanItHolds()
        {
            KeyList<AnimLayerKey> warm = new KeyList<AnimLayerKey>();
            warm.Add(new AnimLayerKey());
            KeyList<AnimLayerKey> k = new KeyList<AnimLayerKey>();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 4097; i++) k.Add(new AnimLayerKey { T = i });
            long made = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.True(made < 4097 * 48 * 1.1, "made " + made + " for " + 4097 * 48);
        }
    }
}
