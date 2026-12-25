using System;
using System.IO;
using System.Threading;
using ForestOverlay.Data;
using ForestOverlay.Modules;
using Xunit;

namespace ForestOverlay.Tests
{
    public class OwnRunsReaderTests : IDisposable
    {
        private sealed class Log : IDataLog
        {
            public void LogInfo(object data) { }
            public void LogWarning(object data) { }
            public void LogError(object data) { }
        }

        private static readonly string[] Ids = { "any", "hundred", "shark" };
        private readonly string _root = Path.Combine(Path.GetTempPath(), "own-runs-" + Guid.NewGuid().ToString("N"));
        private readonly AttemptStore _store;
        private int _finished;

        public OwnRunsReaderTests()
        {
            Directory.CreateDirectory(_root);
            _store = new AttemptStore(new Log(), _root);
            for (int i = 0; i < Ids.Length; i++) Save(Ids[i], 100f + i, 1);
        }

        public void Dispose() { Directory.Delete(_root, true); }

        private void Save(string id, float time, int day)
        {
            Assert.True(_store.Save(new Attempt
            {
                AnchorLabel = OwnRunData.SegmentId(id), RunnerId = "r", Completed = true, Duration = time, Samples = { new RunSample { T = 0.1f } },
                RecordedUtc = new DateTime(2026, 12, day, 9, 0, 0, DateTimeKind.Utc)
            }));
        }

        private OwnRunsReader Reader(Func<string, OwnRunData> loaded)
        {
            return new OwnRunsReader(_store, delegate { return "r"; }, delegate { return null; }, loaded, delegate { return _finished; }, null);
        }

        // One look at the category list: every row asks, then the worker's answer is taken.
        private static OwnRunData[] Look(OwnRunsReader r)
        {
            OwnRunData[] got = new OwnRunData[Ids.Length];
            for (int i = 0; i < Ids.Length; i++) got[i] = r.Get(Ids[i]);
            for (int i = 0; i < 10000 && r.Loading; i++) { r.Poll(); if (r.Loading) Thread.Sleep(2); }
            Assert.False(r.Loading);
            return got;
        }

        // T-2542: a saved run that does not read leaves the category marked, never silently without it
        [Fact]
        public void ARunThatDoesNotReadMarksItsCategoryAndIsCounted()
        {
            string dir = Path.Combine(_root, "runs", OwnRunData.SegmentId(Ids[1]));
            File.WriteAllText(Path.Combine(dir, "20261224_090000_90.000.run"), "anchor|x\nduration|90\n");   // no position sample: not a run
            OwnRunsReader r = Reader(null);
            string info = null;
            r.Info = delegate(string line) { if (line.StartsWith(Ids[1] + ":")) info = line; };
            for (int i = 0; i < Ids.Length; i++) Look(r);
            OwnRunData[] got = Look(r);
            Assert.True(r.Failed(Ids[1]));
            Assert.False(r.Failed(Ids[0]));
            Assert.Equal(101f, got[1].Best, 3);                      // the runs that read still count
            Assert.Equal(Ids[1] + ": 2 saved, 1 the runner's, 1 finished, best 101.000, 1 not read", info);
        }

        [Fact]
        public void EveryCategoryOfTheListKeepsItsBest()
        {
            OwnRunsReader r = Reader(null);
            for (int i = 0; i < Ids.Length; i++) Look(r);
            for (int k = 0; k < 3; k++)
            {
                OwnRunData[] got = Look(r);
                for (int i = 0; i < Ids.Length; i++)
                {
                    Assert.NotNull(got[i]);
                    Assert.Equal(100f + i, got[i].Best, 3);
                }
            }
        }

        [Fact]
        public void TheTimersOwnCategoryDoesNotHideTheOthers()
        {
            OwnRunData timer = new OwnRunData { Completed = 1, Best = 55f };
            OwnRunsReader r = Reader(delegate(string id) { return id == Ids[0] ? timer : null; });
            for (int i = 0; i < Ids.Length; i++) Look(r);
            OwnRunData[] got = Look(r);
            Assert.Same(timer, got[0]);
            Assert.Equal(101f, got[1].Best, 3);
            Assert.Equal(102f, got[2].Best, 3);
        }

        [Fact]
        public void AFinishedRunOrInvalidateReadsAgainAndKeepsTheOldNumbersMeanwhile()
        {
            OwnRunsReader r = Reader(null);
            for (int i = 0; i < Ids.Length; i++) Look(r);
            Save(Ids[1], 90f, 2);
            _finished++;
            Assert.Equal(101f, Look(r)[1].Best, 3);
            for (int i = 0; i < Ids.Length; i++) Look(r);
            Assert.Equal(90f, Look(r)[1].Best, 3);
            Save(Ids[2], 80f, 2);
            r.Invalidate();
            for (int i = 0; i < Ids.Length; i++) Look(r);
            Assert.Equal(80f, Look(r)[2].Best, 3);
        }
    }
}
