using System;
using System.IO;
using System.Text;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The spot file is rewritten on every Practice edit (T-0217): a crash
    // at any step of a write must leave a whole file behind.
    public class SafeFileTests : IDisposable
    {
        private readonly string _dir;
        private readonly string _file;

        public SafeFileTests()
        {
            _dir = Path.Combine(Path.GetTempPath(), "fo-safe-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _file = Path.Combine(_dir, "my-segments.txt");
        }

        public void Dispose()
        {
            try { Directory.Delete(_dir, true); } catch { }
        }

        private string Tmp { get { return _file + SafeFile.TempSuffix; } }
        private string Bak { get { return _file + SafeFile.BackupSuffix; } }

        [Fact]
        public void WritesANewFile()
        {
            SafeFile.WriteAllText(_file, "one", Encoding.UTF8);

            Assert.Equal("one", File.ReadAllText(_file));
            Assert.False(File.Exists(Tmp));
            Assert.False(File.Exists(Bak));
        }

        [Fact]
        public void ReplacesAnOldFileAndLeavesNothingBeside()
        {
            File.WriteAllText(_file, "old");
            SafeFile.WriteAllText(_file, "new", Encoding.UTF8);

            Assert.Equal("new", File.ReadAllText(_file));
            Assert.Equal(new[] { _file }, Directory.GetFiles(_dir));
        }

        [Fact]
        public void AStaleBackupDoesNotStopAWrite()
        {
            File.WriteAllText(_file, "old");
            File.WriteAllText(Bak, "older");
            SafeFile.WriteAllText(_file, "new", Encoding.UTF8);

            Assert.Equal("new", File.ReadAllText(_file));
            Assert.False(File.Exists(Bak));
        }

        [Fact]
        public void NothingBesideIsNothingToDo()
        {
            File.WriteAllText(_file, "whole");
            Assert.Equal("", SafeFile.Recover(_file));
            Assert.Equal("whole", File.ReadAllText(_file));
        }

        [Fact]
        public void CrashWritingTheTempKeepsTheOldFile()
        {
            File.WriteAllText(_file, "old");
            File.WriteAllText(Tmp, "ne");   // cut short

            Assert.NotEqual("", SafeFile.Recover(_file));
            Assert.Equal("old", File.ReadAllText(_file));
            Assert.False(File.Exists(Tmp));
        }

        [Fact]
        public void CrashAfterTheBackupTakesTheWholeTemp()
        {
            File.WriteAllText(Bak, "old");
            File.WriteAllText(Tmp, "new");

            Assert.NotEqual("", SafeFile.Recover(_file));
            Assert.Equal("new", File.ReadAllText(_file));
            Assert.False(File.Exists(Tmp));
            Assert.False(File.Exists(Bak));
        }

        [Fact]
        public void CrashDeletingTheBackupKeepsTheNewFile()
        {
            File.WriteAllText(_file, "new");
            File.WriteAllText(Bak, "old");

            Assert.NotEqual("", SafeFile.Recover(_file));
            Assert.Equal("new", File.ReadAllText(_file));
            Assert.False(File.Exists(Bak));
        }

        // T-1562: "not saved" was said of a file that had been swapped.
        [Fact]
        public void AReadOnlyFileIsRefusedAndStaysAsItWas()
        {
            File.WriteAllText(_file, "old");
            File.SetAttributes(_file, FileAttributes.ReadOnly);
            Assert.ThrowsAny<UnauthorizedAccessException>(() => SafeFile.WriteAllText(_file, "new", new UTF8Encoding(false)));
            File.SetAttributes(_file, FileAttributes.Normal);
            Assert.Equal("old", File.ReadAllText(_file));
            Assert.False(File.Exists(Tmp));
            Assert.False(File.Exists(Bak));
        }

        [Fact]
        public void ADeletedFileDoesNotComeBackFromItsLeftovers()
        {
            File.WriteAllText(_file, "old");
            File.WriteAllText(Bak, "older");
            File.SetAttributes(Bak, FileAttributes.ReadOnly);
            SafeFile.Delete(_file);
            Assert.Equal("", SafeFile.Recover(_file));
            Assert.False(File.Exists(_file));

            File.WriteAllText(_file, "old");
            File.SetAttributes(_file, FileAttributes.ReadOnly);
            Assert.ThrowsAny<UnauthorizedAccessException>(() => SafeFile.Delete(_file));
            File.SetAttributes(_file, FileAttributes.Normal);
            Assert.Equal("old", File.ReadAllText(_file));
        }

        [Fact]
        public void OnlyAFileStillInPiecesStopsARead()
        {
            File.WriteAllText(Bak, "old");
            Assert.True(SafeFile.Unfinished(_file));
            Directory.CreateDirectory(_file);   // the move back is refused
            Assert.ThrowsAny<IOException>(() => SafeFile.RecoverToRead(_file));
            Directory.Delete(_file);
            Assert.Equal("put the previous copy back", SafeFile.RecoverToRead(_file));
            Assert.False(SafeFile.Unfinished(_file));

            File.WriteAllText(Bak, "older");
            using (new FileStream(Bak, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                SafeFile.RecoverToRead(_file);   // held or not, the whole file can be read
            Assert.Equal("old", File.ReadAllText(_file));
        }

        [Fact]
        public void AReadOnlyBackupLeftBeforeDoesNotStopAWrite()
        {
            File.WriteAllText(_file, "old");
            File.WriteAllText(Bak, "older");
            File.SetAttributes(Bak, FileAttributes.ReadOnly);
            SafeFile.WriteAllText(_file, "new", new UTF8Encoding(false));
            Assert.Equal("new", File.ReadAllText(_file));
            Assert.False(File.Exists(Bak));
            File.WriteAllText(Bak, "older");
            File.SetAttributes(Bak, FileAttributes.ReadOnly);
            Assert.NotEqual("", SafeFile.Recover(_file));
            Assert.Equal("new", File.ReadAllText(_file));
            Assert.False(File.Exists(Bak));
        }

        [Fact]
        public void ALoneBackupGoesBack()
        {
            File.WriteAllText(Bak, "old");

            Assert.NotEqual("", SafeFile.Recover(_file));
            Assert.Equal("old", File.ReadAllText(_file));
        }

        [Fact]
        public void AnUnfinishedFirstWriteIsDropped()
        {
            File.WriteAllText(Tmp, "ha");

            Assert.NotEqual("", SafeFile.Recover(_file));
            Assert.False(File.Exists(_file));
            Assert.False(File.Exists(Tmp));
        }

        [Fact]
        public void ALeftoverNamesItsFile()
        {
            Assert.Equal("hud/Default.txt", SafeFile.TargetOf("hud/Default.txt.tmp", ".txt"));
            Assert.Equal("hud/Default.txt", SafeFile.TargetOf("hud/Default.txt.bak", ".txt"));
            Assert.Null(SafeFile.TargetOf("hud/Default.txt", ".txt"));
            Assert.Null(SafeFile.TargetOf("hud/other.cfg.tmp", ".txt"));
        }
    }
}
