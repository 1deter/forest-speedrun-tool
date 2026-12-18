using System;
using System.IO;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0840 (author, 2026-12-17): CLEAR TIMES clears a spot's golds with its times; DELETE takes
    // the spot's whole saved folder.
    public class AttemptStoreTests : IDisposable
    {
        private sealed class Log : IDataLog
        {
            public void LogInfo(object message) { }
            public void LogWarning(object message) { }
        }

        private readonly string _root = Path.Combine(Path.GetTempPath(), "fo-attempts-" + Guid.NewGuid().ToString("N"));

        public void Dispose() { try { Directory.Delete(_root, true); } catch (Exception) { } }

        private string SpotDir(string id)
        {
            string dir = Path.Combine(_root, "runs", id);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "checkpoint-segments.txt"), "x\n");
            File.WriteAllText(Path.Combine(dir, "unfinished.txt"), "y\n");
            File.WriteAllText(Path.Combine(dir, "started.txt"), "7");
            File.WriteAllText(Path.Combine(dir, "a.run"), "z");
            return dir;
        }

        [Fact]
        public void DropRecordingRewritesTheSameFileWithItsTimes()
        {
            // T-0915: the file keeps its name and times, one sample left
            AttemptStore store = new AttemptStore(new Log(), _root);
            Attempt a = new Attempt { AnchorLabel = "cave7", RecordedUtc = new DateTime(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc), Duration = 70.25f, Completed = true };
            for (int i = 0; i < 30; i++) a.Samples.Add(new RunSample { T = i * 0.1f });
            Assert.True(store.Save(a));
            Assert.True(store.DropRecording(a));
            Assert.Single(store.ListFiles("cave7"));
            Attempt back = store.LoadFile(store.FileFor(a));
            Assert.Single(back.Samples);
            Assert.Equal(70.25f, back.Duration, 3);
            Assert.Empty(Directory.GetFiles(Path.Combine(_root, "runs", "cave7"), "*.bak"));
            Assert.False(store.DropRecording(new Attempt { AnchorLabel = "cave7", Duration = 1f }));   // no such file
        }

        [Fact]
        public void ClearGoldsRemovesTheCheckpointSegmentsAndUnfinishedRunsOnly()
        {
            string dir = SpotDir("cave7");
            AttemptStore store = new AttemptStore(new Log(), _root);
            Assert.True(store.HasGolds("cave7"));          // T-0843: CLEAR TIMES live for golds alone
            Assert.Equal(2, store.ClearGolds("cave7"));
            Assert.False(store.HasGolds("cave7"));
            Assert.False(store.HasGolds("no-such-spot"));
            Assert.False(File.Exists(Path.Combine(dir, "checkpoint-segments.txt")));
            Assert.False(File.Exists(Path.Combine(dir, "unfinished.txt")));
            Assert.True(File.Exists(Path.Combine(dir, "started.txt")));   // the started count stays
            Assert.True(File.Exists(Path.Combine(dir, "a.run")));         // attempts go through DeleteWhere
            Assert.Equal(0, store.ClearGolds("cave7"));                   // nothing left to clear
            Assert.Equal(0, store.ClearGolds("no-such-spot"));
        }

        [Fact]
        public void DeleteFolderTakesTheSpotsWholeSavedFolder()
        {
            string dir = SpotDir("sinkhole");
            AttemptStore store = new AttemptStore(new Log(), _root);
            Assert.Equal(4, store.DeleteFolder("sinkhole"));
            Assert.False(Directory.Exists(dir));
            Assert.Equal(0, store.DeleteFolder("sinkhole"));
        }

        [Fact]
        public void GoldsStampChangesWhenAGoldIsAddedAndIsZeroWithNone()
        {
            // T-0844: TIMES reads the golds again when the stamp moves
            string dir = SpotDir("bridge");
            AttemptStore store = new AttemptStore(new Log(), _root);
            File.Delete(Path.Combine(dir, "unfinished.txt"));
            long one = store.GoldsStamp("bridge");
            Assert.True(store.HasGolds("bridge"));         // one golds' file is enough
            File.AppendAllText(Path.Combine(dir, "checkpoint-segments.txt"), "more\n");
            Assert.NotEqual(one, store.GoldsStamp("bridge"));
            store.ClearGolds("bridge");
            Assert.Equal(0L, store.GoldsStamp("bridge"));
            Assert.Equal(0L, store.GoldsStamp("no-such-spot"));
        }
    }
}
