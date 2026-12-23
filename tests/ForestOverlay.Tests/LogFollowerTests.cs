using System;
using System.IO;
using System.Text;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The kept log's copy (Data/LogFollower, T-1710).
    public class LogFollowerTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "follow-" + Guid.NewGuid().ToString("N"));
        private string Source { get { return Path.Combine(_dir, "LogOutput.log"); } }
        private string Target { get { return Path.Combine(_dir, "copy.log"); } }
        private readonly LogFollower _f;

        public LogFollowerTests()
        {
            Directory.CreateDirectory(_dir);
            _f = new LogFollower(Source, Target);
        }

        public void Dispose()
        {
            _f.Close();
            Directory.Delete(_dir, true);
        }

        // As a report reads it: while it is held open for writing.
        private string Read()
        {
            using (FileStream fs = new FileStream(Target, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (StreamReader r = new StreamReader(fs)) return r.ReadToEnd();
        }

        private static void Append(FileStream log, string text)
        {
            byte[] b = Encoding.UTF8.GetBytes(text);
            log.Write(b, 0, b.Length);
            log.Flush();
        }

        [Fact]
        public void EachLookAddsWhatIsNewAndIsReadableAtOnce()
        {
            using (FileStream log = new FileStream(Source, FileMode.Create, FileAccess.Write, FileShare.Read))
            {
                Append(log, "one\n");
                Assert.Equal(4, _f.Copy());
                Assert.Equal("one\n", Read());
                Assert.Equal(0, _f.Copy());
                Append(log, "two\n");
                Append(log, new string('x', 200000));
                Assert.Equal(200004, _f.Copy());
                Assert.Equal("one\ntwo\n" + new string('x', 200000), Read());
            }
        }

        [Fact]
        public void NoSourceYetIsLookedForAgain()
        {
            Assert.Equal(0, _f.Copy());
            Assert.False(File.Exists(Target));
            File.WriteAllText(Source, "late");
            Assert.Equal(4, _f.Copy());
            Assert.Equal("late", Read());
        }

        [Fact]
        public void AShorterSourceStartsOver()
        {
            File.WriteAllText(Source, "a long first text");
            _f.Copy();
            using (FileStream s = new FileStream(Source, FileMode.Open, FileAccess.Write, FileShare.ReadWrite)) { s.SetLength(0); Append(s, "new"); }
            Assert.Equal(3, _f.Copy());
            Assert.Equal("new", Read());
        }

        [Fact]
        public void ALookWithNothingNewMakesNoGarbage()
        {
            File.WriteAllText(Source, "text");
            _f.Copy();
            _f.Copy();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) _f.Copy();
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
