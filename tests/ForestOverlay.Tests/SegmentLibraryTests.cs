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
            Assert.True(l.SaveFile(gone.SourceFile));

            l = Load();
            Assert.Single(l.All);
            l.Remove(l.All[0]);
            Assert.True(l.SaveFile("my-spots.txt"));
            Assert.Empty(Load().All);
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
