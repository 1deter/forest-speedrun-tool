using System.IO;
using System.Text.RegularExpressions;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // I-0460: a key bound to "Nothing" (read as held by its module) is not a search row.
    public class SearchHoldKeyTests
    {
        [Fact]
        public void EveryKeyBoundToNothingIsAHoldKey()
        {
            string dir = Directory.GetCurrentDirectory();
            while (dir != null && !Directory.Exists(Path.Combine(dir, "src", "Modules"))) dir = Path.GetDirectoryName(dir);
            Assert.NotNull(dir);
            int seen = 0;
            foreach (string f in Directory.GetFiles(Path.Combine(dir, "src", "Modules"), "*.cs"))
                foreach (Match m in Regex.Matches(File.ReadAllText(f), @"map\.Add\(""([^""]+)""[^\n]*,\s*Nothing\);"))
                {
                    seen++;
                    Assert.True(SearchLabels.IsHoldKey(m.Groups[1].Value), m.Groups[1].Value);
                }
            Assert.True(seen >= 4);
        }

        [Fact]
        public void AKeyThatActsOnAPressStays()
        {
            Assert.False(SearchLabels.IsHoldKey("paint.undo"));
            Assert.False(SearchLabels.IsHoldKey("run.resultsUp"));
        }
    }
}
