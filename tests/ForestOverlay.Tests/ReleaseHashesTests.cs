using System.Collections.Generic;
using System.Text;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0475: the updater refuses a DLL whose SHA-256 differs from the
    // release's SHA256SUMS.txt, or that the list does not name.
    public class ReleaseHashesTests
    {
        private static readonly byte[] Run = Encoding.ASCII.GetBytes("MZrun");
        private static readonly byte[] Pack = Encoding.ASCII.GetBytes("MZpack");

        private static string Sums()
        {
            // sha256sum's two forms: text ("  name") and binary (" *name").
            return ReleaseHashes.Sha256Hex(Run) + "  ForestOverlay.dll\n" +
                   ReleaseHashes.Sha256Hex(Pack).ToUpperInvariant() + " *ForestOverlay.Practice.dll\r\n" +
                   "not a hash line\n";
        }

        [Fact]
        public void KnownDigest()
        {
            Assert.Equal("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
                         ReleaseHashes.Sha256Hex(new byte[0]));
        }

        [Fact]
        public void ParsesBothFormsAndSkipsOtherLines()
        {
            Dictionary<string, string> map = ReleaseHashes.Parse(Sums());
            Assert.Equal(2, map.Count);
            Assert.Equal(ReleaseHashes.Sha256Hex(Pack), map["ForestOverlay.Practice.dll"]);
        }

        [Fact]
        public void MatchingFilesPass()
        {
            Dictionary<string, string> map = ReleaseHashes.Parse(Sums());
            Assert.Null(ReleaseHashes.Check(map, "ForestOverlay.dll", Run));
            Assert.Null(ReleaseHashes.Check(map, "ForestOverlay.Practice.dll", Pack));
        }

        [Fact]
        public void AChangedFileIsRefused()
        {
            string why = ReleaseHashes.Check(ReleaseHashes.Parse(Sums()), "ForestOverlay.dll", Pack);
            Assert.Contains("does not match", why);
        }

        [Fact]
        public void NoListOrNoLineIsRefused()
        {
            // A 404's "Not Found" body parses to nothing.
            Assert.Contains("publishes no SHA-256", ReleaseHashes.Check(ReleaseHashes.Parse("Not Found"), "ForestOverlay.dll", Run));
            Assert.Contains("publishes no SHA-256", ReleaseHashes.Check(null, "ForestOverlay.dll", Run));
        }

        // The updater's gate (UpdateChecker.Download / FetchPracticeFile).
        [Fact]
        public void AListStill404ingRightAfterPublishingIsAWait()
        {
            string why;
            Assert.Equal(ReleaseHashes.Verdict.Wait,
                         ReleaseHashes.Gate(ReleaseHashes.Parse("Not Found"), 404, true, "ForestOverlay.dll", Run, out why));
        }

        [Fact]
        public void A404WhereNoWaitHelpsIsARefusal()
        {
            // The practice file catching up is for an old, settled release.
            string why;
            Assert.Equal(ReleaseHashes.Verdict.Refuse,
                         ReleaseHashes.Gate(ReleaseHashes.Parse("Not Found"), 404, false, "ForestOverlay.Practice.dll", Pack, out why));
            Assert.Contains("publishes no SHA-256", why);
        }

        [Fact]
        public void AMismatchIsRefusedAndAMatchAccepted()
        {
            Dictionary<string, string> map = ReleaseHashes.Parse(Sums());
            string why;
            Assert.Equal(ReleaseHashes.Verdict.Refuse, ReleaseHashes.Gate(map, 200, true, "ForestOverlay.dll", Pack, out why));
            Assert.Contains("does not match", why);
            Assert.Equal(ReleaseHashes.Verdict.Accept, ReleaseHashes.Gate(map, 200, true, "ForestOverlay.dll", Run, out why));
            Assert.Null(why);
        }

        [Fact]
        public void AListThatLeavesTheFileOutIsRefusedEvenWhileWaitingIsAllowed()
        {
            string why;
            Dictionary<string, string> onlyRun = ReleaseHashes.Parse(ReleaseHashes.Sha256Hex(Run) + "  ForestOverlay.dll");
            Assert.Equal(ReleaseHashes.Verdict.Refuse,
                         ReleaseHashes.Gate(onlyRun, 200, true, "ForestOverlay.Practice.dll", Pack, out why));
        }

        [Fact]
        public void TheUrlIsTheDownloadAddressNotTheApi()
        {
            Assert.Equal("https://github.com/o/r/releases/download/v1.2.3/SHA256SUMS.txt", ReleaseHashes.Url("o/r", "1.2.3"));
        }
    }
}
