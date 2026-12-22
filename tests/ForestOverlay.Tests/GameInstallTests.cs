using System;
using System.Collections.Generic;
using System.IO;
using ForestOverlay.BridgeMcp;
using Xunit;

namespace ForestOverlay.Tests
{
    // Several games at once (T-0641): the MCP server drives, and closes, its own install's game only.
    public class GameInstallTests : IDisposable
    {
        private readonly string _tmp = Directory.CreateTempSubdirectory("game-install-").FullName;
        private string Dir(string name) { return Directory.CreateDirectory(Path.Combine(_tmp, name)).FullName; }
        public void Dispose() { Directory.Delete(_tmp, true); }

        private static List<(int, string)> Running(params (int, string)[] p) { return new List<(int, string)>(p); }

        [Fact]
        public void PicksTheGameOfItsOwnFolder()
        {
            string install = Dir("The Forest"), copy = Dir("copy");
            var both = Running((10, install), (20, copy));
            Assert.Equal(10, GameInstall.Pick(both, install, false));
            Assert.Equal(20, GameInstall.Pick(both, copy, true));
            Assert.Equal(20, GameInstall.Pick(both, copy + Path.DirectorySeparatorChar, true));
        }

        [Fact]
        public void AnotherInstallsGameIsNotOurs()
        {
            string install = Dir("The Forest"), copy = Dir("copy");
            Assert.Equal(0, GameInstall.Pick(Running((20, copy)), install, false));
            Assert.Equal(0, GameInstall.Pick(Running((10, install)), copy, true));
            Assert.Equal(0, GameInstall.Pick(Running(), install, false));
        }

        [Fact]
        public void AProcessWithNoReadableFolderCountsOnlyAloneAndForTheInstall()
        {
            string install = Dir("The Forest"), copy = Dir("copy");
            Assert.Equal(10, GameInstall.Pick(Running((10, null)), install, false));
            Assert.Equal(0, GameInstall.Pick(Running((10, null)), copy, true));
            Assert.Equal(0, GameInstall.Pick(Running((10, null), (20, copy)), install, false));
        }

        [Fact]
        public void AnotherCopysGameIsSeenBesideOurOwn()
        {
            string install = Dir("The Forest"), copy = Dir("copy");
            Assert.True(GameInstall.OtherRuns(Running((20, copy)), install, false));
            Assert.True(GameInstall.OtherRuns(Running((10, install), (20, copy)), install, false));
            Assert.False(GameInstall.OtherRuns(Running((10, install)), install, false));
            Assert.False(GameInstall.OtherRuns(Running(), install, false));
        }

        [Fact]
        public void ALinkedFolderIsTheSameInstall()
        {
            string install = Dir("The Forest");
            string link = Path.Combine(_tmp, "link");
            try { Directory.CreateSymbolicLink(link, install); }
            catch (IOException) { return; }   // Windows without the right to make links
            Assert.Equal(10, GameInstall.Pick(Running((10, install)), link, false));
        }

        [Fact]
        public void TheCheckoutsFileNamesTheFolder()
        {
            string checkout = Dir("checkout");
            Assert.Null(GameInstall.RootFromFile(checkout));
            Assert.Null(GameInstall.RootFromFile(null));
            File.WriteAllText(Path.Combine(checkout, GameInstall.RootFile), "C:\\Forest Copies\\2\r\nslot=4\r\n");
            Assert.Equal("C:\\Forest Copies\\2", GameInstall.RootFromFile(checkout));
        }

        [Fact]
        public void TheMarkerMakesACopy()
        {
            string copy = Dir("copy");
            Assert.False(GameInstall.IsCopy(copy));
            File.WriteAllText(Path.Combine(copy, GameInstall.CopyMarker), "2");
            Assert.True(GameInstall.IsCopy(copy));
        }
    }
}
