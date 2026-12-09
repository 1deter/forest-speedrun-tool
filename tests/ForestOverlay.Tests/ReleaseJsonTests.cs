using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ReleaseJsonTests
    {
        // Trimmed from a real /releases/latest response. Note the spaces
        // after every colon, and that "name" appears for the release
        // (after the assets here) as well as for the asset.
        private const string Pretty = @"{
  ""url"": ""https://api.github.com/repos/1deter/forest-speedrun-tool/releases/394084553"",
  ""tag_name"": ""v0.16.1"",
  ""assets"": [
    {
      ""url"": ""https://api.github.com/repos/1deter/forest-speedrun-tool/releases/assets/582162976"",
      ""id"": 582162976,
      ""name"": ""ForestOverlay.dll"",
      ""label"": """",
      ""uploader"": {
        ""login"": ""github-actions[bot]""
      },
      ""size"": 164864,
      ""browser_download_url"": ""https://github.com/1deter/forest-speedrun-tool/releases/download/v0.16.1/ForestOverlay.dll""
    }
  ],
  ""name"": ""v0.16.1"",
  ""body"": ""**Full Changelog**: https://github.com/1deter/forest-speedrun-tool/compare/v0.16.0...v0.16.1""
}";

        private const string Url = "https://github.com/1deter/forest-speedrun-tool/releases/download/v0.16.1/ForestOverlay.dll";

        [Fact]
        public void FindsTheAssetInPrettyPrintedJson()
        {
            Assert.Equal(Url, ReleaseJson.ExtractAssetUrl(Pretty, "ForestOverlay.dll"));
        }

        // The asset from a real v0.19.1 response (compact, as the API sends
        // it), field order intact: the uploader object sits between the
        // name and "state", and "state" comes before the url.
        private const string RealAsset =
            "{\"tag_name\":\"v0.19.1\",\"assets\":[{\"url\":\"https://api.github.com/repos/1deter/forest-speedrun-tool/releases/assets/582428867\"," +
            "\"id\":582428867,\"node_id\":\"RA_kwDOUkfAHs4ityjD\",\"name\":\"ForestOverlay.dll\",\"label\":\"\"," +
            "\"uploader\":{\"login\":\"github-actions[bot]\",\"id\":41898282,\"type\":\"Bot\",\"site_admin\":false}," +
            "\"content_type\":\"application/x-msdownload\",\"state\":\"STATE\",\"size\":199680," +
            "\"download_count\":0,\"browser_download_url\":\"https://github.com/1deter/forest-speedrun-tool/releases/download/v0.19.1/ForestOverlay.dll\"}]," +
            "\"name\":\"v0.19.1\"}";

        [Fact]
        public void AnUploadedAssetIsDownloadable()
        {
            Assert.Equal("https://github.com/1deter/forest-speedrun-tool/releases/download/v0.19.1/ForestOverlay.dll",
                         ReleaseJson.ExtractAssetUrl(RealAsset.Replace("STATE", "uploaded"), "ForestOverlay.dll"));
        }

        [Fact]
        public void AnAssetStillUploadingIsNotDownloadable()
        {
            Assert.Null(ReleaseJson.ExtractAssetUrl(RealAsset.Replace("STATE", "starter"), "ForestOverlay.dll"));
        }

        [Fact]
        public void FindsTheAssetInCompactJson()
        {
            string compact = "{\"tag_name\":\"v1\",\"name\":\"v1\",\"assets\":[{\"name\":\"ForestOverlay.dll\"," +
                             "\"browser_download_url\":\"https://x/ForestOverlay.dll\"}]}";

            Assert.Equal("https://x/ForestOverlay.dll", ReleaseJson.ExtractAssetUrl(compact, "ForestOverlay.dll"));
        }

        [Fact]
        public void SkipsOtherAssetsAndTheReleaseName()
        {
            string json = "{\"name\": \"ForestOverlay\", \"assets\": [" +
                          "{\"name\": \"Other.dll\", \"browser_download_url\": \"https://x/Other.dll\"}," +
                          "{\"name\": \"ForestOverlay.dll\", \"browser_download_url\": \"https://x/ForestOverlay.dll\"}]}";

            Assert.Equal("https://x/ForestOverlay.dll", ReleaseJson.ExtractAssetUrl(json, "ForestOverlay.dll"));
        }

        [Fact]
        public void NoAssetMeansNull()
        {
            string json = "{\"tag_name\": \"v1\", \"name\": \"v1\", \"assets\": []}";

            Assert.Null(ReleaseJson.ExtractAssetUrl(json, "ForestOverlay.dll"));
            Assert.Null(ReleaseJson.ExtractAssetUrl(null, "ForestOverlay.dll"));
        }

        [Fact]
        public void ReadsTheTag()
        {
            Assert.Equal("v0.16.1", ReleaseJson.ExtractString(Pretty, "tag_name"));
            Assert.Null(ReleaseJson.ExtractString(Pretty, "missing"));
        }

        [Fact]
        public void NonStringValuesAreNotStrings()
        {
            Assert.Null(ReleaseJson.ExtractString(Pretty, "id"));
        }

        [Fact]
        public void ExplainsARateLimit()
        {
            // Verbatim shape of the 403 body GitHub sends.
            string json = "{\"message\":\"API rate limit exceeded for 1.2.3.4. (But here's the good news: " +
                          "Authenticated requests get a higher rate limit.)\",\"documentation_url\":\"https://docs.github.com\"}";

            Assert.Contains("hourly limit", ReleaseJson.DescribeError(json));
        }

        [Fact]
        public void ExplainsOtherErrors()
        {
            Assert.Equal("no release published yet", ReleaseJson.DescribeError("{\"message\": \"Not Found\"}"));
            Assert.Equal("GitHub said: Server Error", ReleaseJson.DescribeError("{\"message\": \"Server Error\"}"));
            Assert.Equal("could not read latest release", ReleaseJson.DescribeError("<html>captive portal</html>"));
        }

        [Theory]
        [InlineData("0.16.1", "0.16.0", 1)]
        [InlineData("0.16.0", "0.16.1", -1)]
        [InlineData("0.16", "0.16.0", 0)]
        [InlineData("0.10.0", "0.9.9", 1)]
        [InlineData("1.0.0-beta", "0.99.0", 1)]
        [InlineData("0.24.100", "0.24.99", 1)]
        public void ComparesVersionsNumerically(string a, string b, int expected)
        {
            Assert.Equal(expected, ReleaseJson.CompareVersions(a, b));
        }

        // --- release notes (the version's CHANGELOG.md section) ----------

        [Fact]
        public void GeneratedFullChangelogLineIsNotNotes()
        {
            // The v0.16.1 body is only GitHub's generated compare link.
            Assert.Null(ReleaseJson.ExtractNotes(Pretty));
        }

        [Fact]
        public void NotesAreUnescapedAndPlain()
        {
            string json = "{\"tag_name\":\"v0.23.0\",\"assets\":[{\"name\":\"ForestOverlay.dll\"}]," +
                          "\"name\":\"v0.23.0\",\"body\":\"### Fixed\\r\\n- **Checkpoints** fire in order\\r\\n" +
                          "* the \\\"end\\\" waits \\u2014 F12 skips\\r\\n\\r\\n\\r\\n`code` gone\\r\\n\\r\\n" +
                          "**Full Changelog**: https://github.com/x/y/compare/a...b\"}";

            Assert.Equal("Fixed\n- Checkpoints fire in order\n- the \"end\" waits — F12 skips\n\ncode gone",
                         ReleaseJson.ExtractNotes(json));
        }

        [Fact]
        public void HardWrappedBulletsAreJoined()
        {
            string md = "- Timed runs: checkpoints can no longer be skipped. The end waits until\n" +
                        "  every checkpoint has fired.\n" +
                        "- Inventory tab fills in\n" +
                        "  as soon as it opens.\n" +
                        "\n" +
                        "### Heading\n" +
                        "Plain text\n" +
                        "that wraps.";

            Assert.Equal("- Timed runs: checkpoints can no longer be skipped. The end waits until every checkpoint has fired.\n" +
                         "- Inventory tab fills in as soon as it opens.\n\n" +
                         "Heading\nPlain text that wraps.",
                         ReleaseJson.PlainNotes(md));
        }

        // T-0475: CI closes the notes with the DLLs' hashes; the Updates tab stops there.
        [Fact]
        public void TheHashSectionIsCutFromTheNotes()
        {
            string md = "- A fix.\n\n### SHA-256\n\n```\n" + new string('a', 64) + "  ForestOverlay.dll\n```\n";
            Assert.Equal("- A fix.", ReleaseJson.PlainNotes(md));
        }

        [Fact]
        public void NoBodyMeansNoNotes()
        {
            Assert.Null(ReleaseJson.ExtractNotes(RealAsset.Replace("STATE", "uploaded")));
            Assert.Null(ReleaseJson.ExtractNotes("{\"tag_name\":\"v1\",\"body\":null}"));
        }

        [Fact]
        public void UnescapeLeavesPlainTextAlone()
        {
            Assert.Equal("plain", ReleaseJson.Unescape("plain"));
            Assert.Equal("a\\b/c\td", ReleaseJson.Unescape("a\\\\b\\/c\\td"));
        }
    }
}
