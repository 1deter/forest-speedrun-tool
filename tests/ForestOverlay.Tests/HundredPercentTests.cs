using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The 100% category's requirement check (T-0645): held now, not latched.
    public class HundredPercentTests
    {
        private static CollectionEntry E(string cat, string name, int id, int required = 1)
        {
            return new CollectionEntry { Category = cat, Name = name, ItemId = id, Required = required };
        }

        [Fact]
        public void Held_ByTheInventoryNow_NotByTheLatch()
        {
            var katana = E("Unique tools and weapons", "Katana", 180);
            katana.Seen = true;   // the tab's latch: ignored
            katana.Held = 1;
            var map = E("Unique tools and weapons", "Map", 169);
            var entries = new List<CollectionEntry> { katana, map };
            var held = new Dictionary<int, int> { { 169, 1 } };
            var r = HundredPercent.Evaluate(entries, id => held.ContainsKey(id) ? held[id] : 0, 3, new string[0]);
            Assert.Equal(new[] { "Katana" }, r.Missing);
            Assert.False(r.Complete);
            Assert.Equal("1 missing: Katana", HundredPercent.Detail(r));
        }

        [Fact]
        public void Quantities_AndTheTodoList()
        {
            var entries = new List<CollectionEntry> { E("Cassettes", "Cassette 1", 69, 2) };
            var r = HundredPercent.Evaluate(entries, id => 1, 5, new[] { "Build a shelter" });
            Assert.Equal(new[] { "Cassette 1", "To Do: Build a shelter" }, r.Missing);
        }

        [Fact]
        public void MergedParts_AreNotChecked_AndSaidSo()
        {
            var entries = new List<CollectionEntry>
            {
                E("Toy pieces", "Toy Torso", 136), E("Flintlock parts", "Gun Part 1", 232),
                E("Flintlock parts", "Gun Part 2", 233), E("Timmy drawings", "Timmy Drawings", 208),
                E("Endgame", "Artifact Ball", 294),
            };
            var r = HundredPercent.Evaluate(entries, id => id == 294 ? 1 : 0, 3, new string[0]);
            Assert.True(r.Complete);
            Assert.Equal(new[] { "Toy pieces", "Flintlock parts", "Timmy drawings" }, r.Unchecked);
            Assert.Equal("0 missing; not checked: Toy pieces, Flintlock parts, Timmy drawings", HundredPercent.Detail(r));
        }

        [Fact]
        public void UnresolvedItem_AndAnUnreadableBook_AreNotChecked()
        {
            var r = HundredPercent.Evaluate(new List<CollectionEntry> { E("Endgame", "Keycard", -1) }, id => 0, 0, null);
            Assert.True(r.Complete);
            Assert.Equal(2, r.Unchecked.Count);
        }

        [Fact]
        public void Detail_CapsTheNames_AndParsesBack()
        {
            var entries = new List<CollectionEntry>();
            for (int i = 0; i < 20; i++) entries.Add(E("Magazines", "Mag" + i, i));
            var r = HundredPercent.Evaluate(entries, id => 0, 1, new string[0]);
            string text = HundredPercent.Detail(r);
            Assert.StartsWith("20 missing: Mag0, Mag1", text);
            Assert.Contains("and 8 more", text);
            int n; string rest;
            Assert.True(HundredPercent.Parse(text, out n, out rest));
            Assert.Equal(20, n);
            Assert.StartsWith("Mag0", rest);
            Assert.True(HundredPercent.Parse("0 missing", out n, out rest));
            Assert.Equal(0, n);
            Assert.False(HundredPercent.Parse("lots", out n, out rest));
            Assert.False(HundredPercent.Parse(null, out n, out rest));
        }

        [Fact]
        public void RunCategory_RequiresLine_RoundTrips_AndARefusedValueIsSaid()
        {
            var c = new RunCategory { Id = "hundred", Name = "100%", Requires = RunCategory.RequiresHundred, EndEvent = "end-button-crash" };
            Assert.True(c.NeedsHundredPercent);
            Assert.Contains("requires = 100-percent\n", c.Format());
            var back = RunCategory.Parse(c.Format())[0];
            Assert.True(back.NeedsHundredPercent);
            Assert.Equal("end-button-crash", back.EndEvent);
            Assert.DoesNotContain("requires =", new RunCategory { Id = "x" }.Format());
            var bad = RunCategory.Parse("[category]\nid = x\nrequires = everything\n")[0];
            Assert.False(bad.NeedsHundredPercent);
            Assert.Contains("requires:", Assert.Single(bad.Refused));
        }

        [Fact]
        public void ShippedList_MatchesTheRuling()
        {
            string text = System.IO.File.ReadAllText(System.IO.Path.Combine(Repo(), "collectibles", "100-percent.txt"));
            Assert.Contains("Latin Paper = 154", text);
            Assert.DoesNotContain("Sinkhole Sketch", text);
            Assert.DoesNotContain("Megan Crayons", text);
            Assert.DoesNotContain("Polaroid", text);
            foreach (int id in new[] { 308, 309, 310, 311 }) Assert.Contains("= " + id, text);
        }

        private static string Repo()
        {
            string d = System.AppContext.BaseDirectory;
            while (d != null && !System.IO.Directory.Exists(System.IO.Path.Combine(d, "collectibles"))) d = System.IO.Path.GetDirectoryName(d);
            return d;
        }
    }
}
