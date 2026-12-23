using System;
using System.IO;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    /// The spot files on disk: what a load and a save may never lose.
    public class SegmentLibraryTests : IDisposable
    {
        private sealed class Log : IDataLog
        {
            public void LogInfo(object message) { }
            public void LogWarning(object message) { }
        }

        private readonly string _dir = Path.Combine(Path.GetTempPath(), "segment-library-" + Guid.NewGuid().ToString("N"));
        private string Own { get { return Path.Combine(Path.Combine(_dir, "segments"), SegmentLibrary.UserFileName); } }

        public SegmentLibraryTests() { Directory.CreateDirectory(Path.Combine(_dir, "segments")); }
        public void Dispose() { Directory.Delete(_dir, true); }

        private static string Spot(string id, string name)
        {
            return "[segment]\nid = " + id + "\nname = " + name + "\nspawn = 1 2 3\n";
        }

        private SegmentLibrary Load()
        {
            SegmentLibrary l = new SegmentLibrary(new Log(), _dir);
            l.Reload();
            return l;
        }

        [Fact]
        public void ACopyOfTheFileBesideItNeverStandsInForTheRunnersOwn()
        {
            File.WriteAllText(Own, Spot("a", "mine"));
            for (int i = 0; i < 12; i++)
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(Own), i + " my-segments - Copy.txt"), Spot("a", "old"));

            SegmentLibrary l = Load();
            Assert.Equal("mine", l.ById("a").Name);
            l.Add(new Segment { Id = "b", Name = "new", HasSpawn = true });
            Assert.True(l.SaveFile(SegmentLibrary.UserFileName));
            Assert.Contains("mine", File.ReadAllText(Own));
        }

        [Fact]
        public void AFileThatCouldNotBeReadIsNotWrittenOver()
        {
            File.WriteAllText(Own, Spot("a", "mine"));
            SegmentLibrary l;
            using (new FileStream(Own, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                l = Load();
                Assert.Empty(l.All);
                l.Add(new Segment { Id = "b", Name = "new", HasSpawn = true });
                Assert.False(l.SaveFile(SegmentLibrary.UserFileName));
            }
            Assert.True(l.SaveFile(SegmentLibrary.UserFileName));
            Assert.Equal("mine", l.ById("a").Name);
            Assert.Equal(2, Load().All.Count);
        }

        // A crash between the write's two moves, and the .bak held at the next start (T-1565).
        private SegmentLibrary LoadWithTheBackupHeld(FileStream held)
        {
            Assert.False(File.Exists(Own));
            SegmentLibrary l = Load();
            Assert.Null(l.ById("a"));
            l.Add(new Segment { Id = "c", Name = "new", HasSpawn = true });
            Assert.False(l.SaveFile(SegmentLibrary.UserFileName));
            Assert.True(File.Exists(Own + ".bak"));
            held.Dispose();
            return l;
        }

        // Moving a held file works on Linux, so a folder stands in the way of the move instead.
        private FileStream HoldBackup()
        {
            File.WriteAllText(Own + ".bak", Spot("a", "one") + "\n" + Spot("b", "two"));
            return new FileStream(Own + ".bak", FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }

        [Fact]
        public void SpotsLeftInABackupAreNotWrittenOver()
        {
            FileStream held = HoldBackup();
            SegmentLibrary l;
            if (Environment.OSVersion.Platform == PlatformID.Win32NT) l = LoadWithTheBackupHeld(held);
            else
            {
                held.Dispose();
                Directory.CreateDirectory(Own);
                l = LoadWithTheBackupHeld(held);
                Directory.Delete(Own);
            }
            Assert.True(l.SaveFile(SegmentLibrary.UserFileName));
            Assert.Equal(3, Load().All.Count);
        }

        [Fact]
        public void ADeleteAfterABackupWasHeldTakesOnlyItsOwnSpot()
        {
            FileStream held = HoldBackup();
            held.Dispose();
            Directory.CreateDirectory(Own);
            SegmentLibrary l = Load();
            Segment c = new Segment { Id = "c", Name = "new", HasSpawn = true };
            l.Add(c);
            l.Remove(c);
            Assert.False(l.SaveFile(SegmentLibrary.UserFileName));
            Assert.True(File.Exists(Own + ".bak"));
            Directory.Delete(Own);
            Assert.True(l.SaveFile(SegmentLibrary.UserFileName));
            Assert.Equal(2, Load().All.Count);
        }

        // A crash while a deleted spot's old line was taken out of locations/.
        [Fact]
        public void OldSpotsLeftInABackupComeBack()
        {
            string old = Path.Combine(_dir, "locations");
            Directory.CreateDirectory(old);
            string file = Path.Combine(old, "my-spots.txt");
            File.WriteAllText(file + ".bak", "Cat | One | 1 | 2 | 3\nCat | Two | 1 | 2 | 3\n");
            File.WriteAllText(file + ".tmp", "# deleted: Cat | One | 1 | 2 | 3\nCat | Two | 1 | 2 | 3\n");
            SegmentLibrary l = Load();
            Assert.Single(l.All);
            Assert.Equal("Two", l.All[0].Name);
            Assert.Equal(new[] { file }, Directory.GetFiles(old));
        }

        [Fact]
        public void ADeleteIsRefusedWhileAnOldLineIsOnlyInABackup()
        {
            string old = Path.Combine(_dir, "locations");
            Directory.CreateDirectory(old);
            string file = Path.Combine(old, "my-spots.txt");
            File.WriteAllText(file + ".bak", "Cat | One | 1 | 2 | 3\n");
            Directory.CreateDirectory(file);   // the move back is refused
            File.WriteAllText(Own, Spot("spot.cat.one", "One"));
            SegmentLibrary l = Load();
            Segment gone = l.ById("spot.cat.one");
            l.Remove(gone);
            Assert.True(l.SaveFile(SegmentLibrary.UserFileName));   // the same name in segments/ is not held up
            Assert.False(l.RemoveLegacy(gone));
            Directory.Delete(file);
            Assert.True(l.RemoveLegacy(gone));
            Assert.Empty(Load().All);
        }

        [Fact]
        public void AFileReadAgainFinishesItsWriteFirst()
        {
            File.WriteAllText(Own, Spot("a", "one"));
            SegmentLibrary l = Load();
            File.Move(Own, Own + ".bak");
            l.ReloadFile(SegmentLibrary.UserFileName);
            Assert.Equal("one", l.ById("a").Name);
            Assert.True(File.Exists(Own));

            File.Move(Own, Own + ".bak");
            Directory.CreateDirectory(Own);
            l.ReloadFile(SegmentLibrary.UserFileName);
            Assert.Equal("one", l.ById("a").Name);   // what was read before stands
            Directory.Delete(Own);
        }

        [Fact]
        public void ARefusedDeleteLeavesTheFileAndTheSpotInItsPlace()
        {
            File.WriteAllText(Own, Spot("a", "one") + "\n" + Spot("b", "two"));
            SegmentLibrary l = Load();
            Segment gone = l.ById("a");
            l.Remove(gone);
            File.SetAttributes(Own, FileAttributes.ReadOnly);
            Assert.False(l.SaveFile(SegmentLibrary.UserFileName));
            File.SetAttributes(Own, FileAttributes.Normal);
            l.PutBack(gone, 0);
            l.PutBack(gone, 0);
            Assert.Equal(2, l.All.Count);
            Assert.Same(gone, l.All[0]);
            Assert.NotNull(Load().ById("a"));
            Assert.True(l.SaveFile(SegmentLibrary.UserFileName));   // the next edit keeps it (T-1562)
            Assert.NotNull(Load().ById("a"));
        }

        [Fact]
        public void ADeletedSpotOfTheOldFolderStaysDeleted()
        {
            string old = Path.Combine(_dir, "locations");
            Directory.CreateDirectory(old);
            File.WriteAllText(Path.Combine(old, "my-spots.txt"), "# mine\nCaves | Cave 1 | 1 | 2 | 3 | 90\nCaves | Cave 2 | 4 | 5 | 6\n");

            SegmentLibrary l = Load();
            Assert.Equal(2, l.All.Count);
            Segment gone = l.ById("spot.caves.cave-1");
            l.Remove(gone);
            Assert.True(l.SaveFile(gone.SourceFile) && l.RemoveLegacy(gone));

            l = Load();
            Assert.Single(l.All);
            gone = l.All[0];
            l.Remove(gone);
            Assert.True(l.SaveFile("my-spots.txt") && l.RemoveLegacy(gone));
            Assert.Empty(Load().All);
        }

        [Fact]
        public void ADeleteInTheOldFolderCoversEveryFileAndSaysWhenOneIsHeld()
        {
            string old = Path.Combine(_dir, "locations");
            Directory.CreateDirectory(old);
            string first = Path.Combine(old, "my-spots.txt"), second = Path.Combine(old, "shared.txt");
            File.WriteAllText(first, "Caves | Cave 1 | 1 | 2 | 3 | 90\n");
            File.WriteAllText(second, "Caves | Cave 1 | 1 | 2 | 3 | 90\n");

            SegmentLibrary l = Load();
            Segment gone = l.All[0];
            l.Remove(gone);
            using (new FileStream(first, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.False(l.RemoveLegacy(gone));
            Assert.True(l.RemoveLegacy(gone));
            Assert.Empty(Load().All);
        }

        [Fact]
        public void TheRunnersOwnSpotReadLateReplacesTheCopysAndIsNotLost()
        {
            File.WriteAllText(Own, Spot("a", "mine"));
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(Own), "copy.txt"), Spot("a", "old"));
            SegmentLibrary l;
            using (new FileStream(Own, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                l = Load();
            Assert.Equal("old", l.ById("a").Name);
            l.Add(new Segment { Id = "b", Name = "new", HasSpawn = true });
            Assert.True(l.SaveFile(SegmentLibrary.UserFileName));
            Assert.Equal("mine", l.ById("a").Name);
            Assert.Equal(2, l.All.Count);
            Assert.Contains("mine", File.ReadAllText(Own));
        }

        [Fact]
        public void OldFolderLinesDoNotStandInForAHeldFileOfTheSameName()
        {
            string old = Path.Combine(_dir, "locations");
            Directory.CreateDirectory(old);
            File.WriteAllText(Path.Combine(old, "my-spots.txt"), "Caves | Cave 1 | 1 | 2 | 3 | 90\n");
            string moved = Path.Combine(Path.GetDirectoryName(Own), "my-spots.txt");
            File.WriteAllText(moved, Spot("spot.caves.cave-1", "Edited"));
            using (new FileStream(moved, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.Empty(Load().All);
            Assert.Equal("Edited", Load().All[0].Name);
        }

        [Fact]
        public void AFileHeldDuringAReloadKeepsItsSpots()
        {
            string web = Path.Combine(Path.GetDirectoryName(Own), SiteSpots.SegmentFile);
            File.WriteAllText(web, Spot("a", "kept"));
            SegmentLibrary l = Load();
            using (new FileStream(web, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                l.ReloadFile(SiteSpots.SegmentFile);
            Assert.Equal("kept", l.ById("a").Name);
        }

        [Fact]
        public void ReloadingAFileKeepsTheObjectsOfSpotsThatDidNotChange()
        {
            string web = Path.Combine(Path.GetDirectoryName(Own), SiteSpots.SegmentFile);
            File.WriteAllText(web, Spot("a", "practised") + "start = event first-input\nend = zone 1 2 3 4\n" + Spot("b", "other"));
            SegmentLibrary l = Load();
            Segment a = l.ById("a"), b = l.ById("b");

            File.WriteAllText(web, Spot("b", "other, moved") + Spot("a", "practised") + "start = event first-input\nend = zone 1 2 3 4\n");
            l.ReloadFile(SiteSpots.SegmentFile);
            Assert.Same(a, l.ById("a"));
            Assert.NotSame(b, l.ById("b"));
            Assert.Equal("other, moved", l.ById("b").Name);
            Assert.Equal(2, l.All.Count);

            File.WriteAllText(web, Spot("b", "other, moved"));
            l.ReloadFile(SiteSpots.SegmentFile);
            Assert.Null(l.ById("a"));
        }
    }
}
