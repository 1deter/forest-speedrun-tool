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
        public void AStartedCountThatCouldNotBeReadIsNotWrittenOver()
        {
            string file = Path.Combine(SpotDir("cave7"), "started.txt");
            File.WriteAllText(file, "50");
            AttemptStore store = new AttemptStore(new Log(), _root);
            using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Assert.Equal(-1, store.Started("cave7"));
                Assert.Equal(4, store.SetStarted("cave7", 4));   // three finished runs are on file, one more starts
            }
            Assert.Equal("50", File.ReadAllText(file));
            Assert.Equal(52, store.SetStarted("cave7", 5));
            Assert.Equal("52", File.ReadAllText(file));
            Assert.Equal(53, store.SetStarted("cave7", 53));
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

        private static Attempt Long(int minute, int samples)
        {
            Attempt a = new Attempt { AnchorLabel = "cave7", Route = "r1", RecordedUtc = new DateTime(2026, 12, 22, 9, minute, 0, DateTimeKind.Utc), Duration = samples / 30f, Completed = true };
            for (int i = 0; i < samples; i++) a.Samples.Add(new RunSample { T = i / 30f, P = new UnityEngine.Vector3(i * 0.1f, 5f, -i), Speed = 3f });
            return a;
        }

        private static int PackAll(AttemptStore store)
        {
            int frames = 0;
            while (store.PackSome(0.5, true)) frames++;
            return frames;
        }

        [Fact]
        public void ALongRunIsPackedInPlaceAndReadsAsBefore()   // T-1231
        {
            AttemptStore store = new AttemptStore(new Log(), _root);
            string text;
            Attempt a = Long(1, 900);
            Assert.True(store.Save(a, out text));
            Assert.Equal(AttemptFormat.Write(a), text);
            string path = store.FileFor(a);
            Assert.True(File.Exists(path));                       // the text at once
            PackAll(store);
            Assert.False(File.Exists(path));
            Assert.True(File.Exists(path + ".fpk"));
            Assert.False(File.Exists(path + ".fpk.tmp"));

            Assert.Equal(path, Assert.Single(store.ListFiles("cave7")));
            Assert.Equal(1, store.CountFiles("cave7"));
            Assert.Equal(text, Assert.Single(store.RunTexts("cave7")));
            Assert.Equal(1, store.CountOnRoute("cave7", "r1"));
            Assert.Equal(0, store.CountOnRoute("cave7", "r2"));
            Assert.Equal(900, Assert.Single(store.LoadAll("cave7", true)).Samples.Count);
            Assert.Equal(900, store.LoadFile(path).Samples.Count);

            Assert.True(store.DropRecording(a));                  // short again: text, and the packed copy gone
            Assert.True(File.Exists(path));
            Assert.False(File.Exists(path + ".fpk"));
            Assert.Single(store.LoadFile(path).Samples);
        }

        /// T-1236: it runs in the frame of a finish, where unpacking an old run froze the game.
        [Fact]
        public void ARecordingIsDroppedWithoutReadingItsFile()
        {
            AttemptStore store = new AttemptStore(new Log(), _root);
            Attempt a = Long(1, 900);
            a.Splits = new float[] { 10.5f, 20.25f };
            a.HasLoads = true; a.Loads = 1; a.LoadTime = 2.5f; a.SplitLoads = new float[] { 0f, 2.5f };
            a.RunnerId = "r"; a.RunnerName = "n|n"; a.ModApi = true; a.Mods = "m";
            a.HasPlane = true; a.Plane = new UnityEngine.Vector3(1f, 2f, 3f); a.PlaneYaw = 4f;
            a.Channels = new[] { "Health" };
            a.Marks.Add(new RunMark { TimerMs = 1500, N = 1, Name = "cave" });
            Assert.True(store.Save(a));
            PackAll(store);
            string path = store.FileFor(a), wanted = RecordingDrop.Strip(AttemptFormat.Write(store.LoadFile(path)).Split('\n'));
            Assert.Contains("\nmarks|", wanted);
            File.WriteAllText(path + ".fpk", "nothing that unpacks");
            Assert.True(store.DropRecording(a));
            Assert.Equal(wanted, File.ReadAllText(path));
            Assert.False(File.Exists(path + ".fpk"));
        }

        [Fact]
        public void WhileSomeonePlaysNoFileIsTouched()
        {
            AttemptStore store = new AttemptStore(new Log(), _root);
            Attempt a = Long(1, 900);
            Assert.True(store.Save(a));
            string packed = store.FileFor(a) + ".fpk";
            while (store.PackSome(0.05, false)) { }
            Assert.False(File.Exists(packed));
            Assert.True(store.PackingWaits(true));
            Assert.False(store.PackingWaits(false));              // or uploads would never get their turn
            Assert.Equal(900, store.LoadFile(store.FileFor(a)).Samples.Count);
            Assert.True(store.Save(Long(2, 3)));                  // the next save takes it along
            Assert.True(File.Exists(packed));
            Assert.False(File.Exists(store.FileFor(a)));
            Assert.False(store.PackingWaits(true));
        }

        [Fact]
        public void ARunStillTextIsPackedOnceItsSpotIsOpened()
        {
            Attempt a = Long(1, 900);
            Assert.True(new AttemptStore(new Log(), _root).Save(a));   // the game ended before it was packed
            AttemptStore store = new AttemptStore(new Log(), _root);
            string path = store.FileFor(a);
            Assert.False(store.PackingWaits(true));
            Assert.Single(store.LoadAll("cave7", true));
            Assert.Single(store.LoadAll("cave7", true));
            Assert.False(store.PackingWaits(false));
            Assert.True(File.Exists(path));
            PackAll(store);
            Assert.False(File.Exists(path));
            Assert.Equal(900, Assert.Single(store.LoadAll("cave7", true)).Samples.Count);
            Assert.False(store.PackingWaits(true));
        }

        [Fact]
        public void AShortRunStaysText()
        {
            AttemptStore store = new AttemptStore(new Log(), _root);
            Attempt a = Long(1, 3);
            Assert.True(store.Save(a));
            Assert.Equal(0, PackAll(store));
            Assert.True(File.Exists(store.FileFor(a)));
            Assert.False(File.Exists(store.FileFor(a) + ".fpk"));
        }

        [Fact]
        public void BothCopiesAreOneRunAndGoTogether()
        {
            // The game closed between the packed copy and the text's removal.
            AttemptStore store = new AttemptStore(new Log(), _root);
            Attempt a = Long(1, 3);
            Assert.True(store.Save(a));
            string path = store.FileFor(a);
            File.WriteAllBytes(path + ".fpk", RunPack.Packed(File.ReadAllBytes(path)));
            Assert.Single(store.LoadAll("cave7", true));
            Assert.True(store.DeleteFile(path));
            Assert.Empty(store.ListFiles("cave7"));

            a = Long(2, 400);
            Assert.True(store.Save(a));
            PackAll(store);
            Assert.Equal(1, store.DeleteWhere("cave7", delegate(Attempt x) { return true; }));
            Assert.Empty(store.ListFiles("cave7"));
        }

        [Fact]
        public void ARunChangedOrDeletedWhileItIsPackedIsLeftAlone()
        {
            AttemptStore store = new AttemptStore(new Log(), _root);
            Attempt a = Long(1, 900), b = Long(2, 900), c = Long(3, 900);
            Assert.True(store.Save(a));
            Assert.True(store.Save(b));
            Assert.True(store.Save(c));
            Assert.True(store.PackSome(0.5, true));                     // a: begun
            Assert.True(store.DropRecording(a));
            Assert.True(store.DeleteFile(store.FileFor(b)));
            PackAll(store);
            Assert.Single(store.LoadFile(store.FileFor(a)).Samples);
            Assert.False(File.Exists(store.FileFor(a) + ".fpk"));
            Assert.False(File.Exists(store.FileFor(b) + ".fpk"));
            Assert.True(File.Exists(store.FileFor(c) + ".fpk"));
            Assert.Equal(2, store.CountFiles("cave7"));
        }

        [Fact]
        public void ADamagedPackedRunIsLeftOutAndTheOthersRead()
        {
            AttemptStore store = new AttemptStore(new Log(), _root);
            for (int i = 0; i < 12; i++) { Assert.True(store.Save(Long(i, 400))); }
            PackAll(store);
            string bad = store.ListFiles("cave7")[4] + ".fpk";
            byte[] b = File.ReadAllBytes(bad);
            b[b.Length / 2] ^= 8;
            File.WriteAllBytes(bad, b);
            System.Collections.Generic.List<Attempt> all = store.LoadAll("cave7", true);
            Assert.Equal(11, all.Count);
            for (int i = 1; i < all.Count; i++) Assert.True(all[i - 1].RecordedUtc < all[i].RecordedUtc);
        }

        [Fact]
        public void ADamagedPackedRunDoesNotKeepTheLaterOnesFromAnUpload()
        {
            AttemptStore store = new AttemptStore(new Log(), _root);
            for (int i = 0; i < 6; i++) { Assert.True(store.Save(Long(i, 400))); }
            PackAll(store);
            string bad = store.ListFiles("cave7")[1] + ".fpk";
            File.WriteAllBytes(bad, new byte[File.ReadAllBytes(bad).Length]);   // what a power cut leaves
            Assert.Equal(5, store.RunTexts("cave7").Count);
            Assert.Equal(5, store.CountOnRoute("cave7", "r1"));
        }

        [Fact]
        public void PinsThatCouldNotBeReadAreKeptThroughAPin()
        {
            AttemptStore store = new AttemptStore(new Log(), _root);
            Assert.True(store.SetPinned("cave7", "a.run", true));
            string path = Path.Combine(_root, "runs", "cave7", "pinned.txt");
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Assert.False(store.TryLoadPins("cave7", out _));
                Assert.False(store.SetPinned("cave7", "b.run", true));
            }
            Assert.Contains("a.run", store.LoadPins("cave7"));
            Assert.True(store.SetPinned("cave7", "b.run", true));
            Assert.Equal(2, store.LoadPins("cave7").Count);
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
