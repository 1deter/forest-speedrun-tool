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

    }
}
