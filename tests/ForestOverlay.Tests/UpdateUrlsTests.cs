using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0864: the Dev build's update base override. With no base (every
    // Release build) the addresses are the ones the updater asked before,
    // byte for byte; with one, all of them move to it in GitHub's layout.
    public class UpdateUrlsTests
    {
        private const string Repo = "1deter/forest-speedrun-tool";

        [Fact]
        public void NoBaseIsGitHubExactlyAsBefore()
        {
            // The literals UpdateChecker / ReleaseHashes / UpdateStaging built before T-0864.
            Assert.Equal("https://api.github.com/repos/1deter/forest-speedrun-tool/releases/latest",
                         UpdateUrls.Latest(Repo, null));
            Assert.Equal("https://api.github.com/repos/1deter/forest-speedrun-tool/releases?per_page=1",
                         UpdateUrls.Newest(Repo, null));
            Assert.Equal("https://github.com/1deter/forest-speedrun-tool/releases/download/v0.24.449/SHA256SUMS.txt",
                         UpdateUrls.Asset(Repo, null, "0.24.449", ReleaseHashes.File));
            Assert.Equal("https://github.com/1deter/forest-speedrun-tool/releases/download/v0.24.449/ForestOverlay.Practice.dll",
                         UpdateUrls.Asset(Repo, null, "0.24.449", UpdateStaging.PracticeFile));
            Assert.Equal(ReleaseHashes.Url(Repo, "0.24.449"), UpdateUrls.Asset(Repo, null, "0.24.449", ReleaseHashes.File));
            Assert.Equal(UpdateStaging.PracticeAssetUrl(Repo, "0.24.449"), UpdateUrls.Asset(Repo, null, "0.24.449", UpdateStaging.PracticeFile));
        }

        [Fact]
        public void BaseMovesEveryRequest()
        {
            const string b = "http://127.0.0.1:8765";
            Assert.Equal("http://127.0.0.1:8765/releases/latest", UpdateUrls.Latest(Repo, b));
            Assert.Equal("http://127.0.0.1:8765/releases?per_page=1", UpdateUrls.Newest(Repo, b));
            Assert.Equal("http://127.0.0.1:8765/releases/download/v1.2.3/SHA256SUMS.txt",
                         UpdateUrls.Asset(Repo, b, "1.2.3", ReleaseHashes.File));
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData("", null)]
        [InlineData("   ", null)]
        [InlineData("http://127.0.0.1:8765", "http://127.0.0.1:8765")]
        [InlineData(" http://127.0.0.1:8765/ ", "http://127.0.0.1:8765")]
        [InlineData("https://example.test/rig//", "https://example.test/rig")]
        [InlineData("HTTP://localhost:8765", "HTTP://localhost:8765")]
        public void NormalizeAccepts(string raw, string expected)
        {
            string why;
            Assert.Equal(expected, UpdateUrls.Normalize(raw, out why));
            Assert.Null(why);
        }

        [Theory]
        [InlineData("127.0.0.1:8765")]
        [InlineData("ftp://127.0.0.1")]
        [InlineData("file:///C:/rig")]
        [InlineData("http://")]
        [InlineData("http:///")]
        [InlineData("http://127.0.0.1:8765/a b")]
        [InlineData("http://127.0.0.1:8765/?x=1")]
        [InlineData("http://127.0.0.1:8765/#x")]
        public void NormalizeRefuses(string raw)
        {
            string why;
            Assert.Null(UpdateUrls.Normalize(raw, out why));
            Assert.NotNull(why);
        }
        // tools/GcHammer/fake-release.py's answer (one line of its output):
        // the checker must read it as an up-to-date release with its assets.
        private const string FakeRelease =
            "{\"tag_name\": \"v0.24.475\", \"name\": \"v0.24.475\", \"prerelease\": true, \"body\": \"## v0.24.475\\n\\n- Changed: fake release.\\n\", " +
            "\"assets\": [{\"name\": \"ForestOverlay.dll\", \"state\": \"uploaded\", \"size\": 1000000, \"browser_download_url\": \"http://127.0.0.1:8765/releases/download/v0.24.475/ForestOverlay.dll\"}, " +
            "{\"name\": \"ForestOverlay.Practice.dll\", \"state\": \"uploaded\", \"size\": 1000000, \"browser_download_url\": \"http://127.0.0.1:8765/releases/download/v0.24.475/ForestOverlay.Practice.dll\"}]}";

        [Fact]
        public void FakeReleaseReadsAsUpToDate()
        {
            Assert.Equal("v0.24.475", ReleaseJson.ExtractString(FakeRelease, "tag_name"));
            Assert.Equal(0, ReleaseJson.CompareVersions("0.24.475", "0.24.475"));
            Assert.Equal("http://127.0.0.1:8765/releases/download/v0.24.475/ForestOverlay.dll",
                         ReleaseJson.ExtractAssetUrl(FakeRelease, "ForestOverlay.dll"));
            Assert.Equal("http://127.0.0.1:8765/releases/download/v0.24.475/ForestOverlay.Practice.dll",
                         ReleaseJson.ExtractAssetUrl(FakeRelease, UpdateStaging.PracticeFile));
            // The newest channel's answer is the same object in an array of one.
            Assert.Equal("v0.24.475", ReleaseJson.ExtractString("[" + FakeRelease + "]", "tag_name"));
        }
    }
}
