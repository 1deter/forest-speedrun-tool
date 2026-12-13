using System;
using System.Collections.Generic;
using System.IO;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The shared spot files went (author, 2026-12-12): the shipped
    // locations/community-spots.txt left in a runner's config folder goes
    // with them, unless the runner wrote spots into it.
    public class ShippedDataTests
    {
        private sealed class Log : IDataLog
        {
            public readonly List<string> Lines = new List<string>();
            public void LogInfo(object message) { Lines.Add(message.ToString()); }
            public void LogWarning(object message) { Lines.Add(message.ToString()); }
        }

        [Fact]
        public void RetiredCommunitySpots_RemovedWhenOnlyComments_KeptWithSpots()
        {
            string dir = Path.Combine(Path.GetTempPath(), "fo-shipped-" + Guid.NewGuid().ToString("N"));
            string locations = Path.Combine(dir, "locations");
            Directory.CreateDirectory(locations);
            string file = Path.Combine(locations, "community-spots.txt");
            string mine = Path.Combine(locations, "my-spots.txt");
            try
            {
                File.WriteAllText(file, "# ForestOverlay - community practice spots\n#\n\n# Start | Plane crash | 1 | 2 | 3\n");
                File.WriteAllText(mine, "# personal\n");
                Assert.Equal(1, ShippedData.RemoveRetired(dir, new Log()));
                Assert.False(File.Exists(file));
                Assert.True(File.Exists(mine));                       // never a file it did not ship
                Assert.Equal(0, ShippedData.RemoveRetired(dir, new Log()));   // gone already

                File.WriteAllText(file, "# shared\nCaves | Cave 2 | 1.00 | 2.00 | 3.00\n");
                Assert.Equal(0, ShippedData.RemoveRetired(dir, new Log()));  // a runner's lines: kept
                Assert.True(File.Exists(file));
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }

        [Fact]
        public void OnlyComments_BlankAndHashLinesOnly()
        {
            Assert.True(ShippedData.OnlyComments(new[] { "", "  # x", "#" }));
            Assert.True(ShippedData.OnlyComments(new string[0]));
            Assert.False(ShippedData.OnlyComments(new[] { "# x", "a | b | 1 | 2 | 3" }));
        }
    }
}
