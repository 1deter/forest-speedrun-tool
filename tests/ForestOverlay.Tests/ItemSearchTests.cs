using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0752: Edit HUD's item search (letters in order, matched positions, ranking).
    public class ItemSearchTests
    {
        private static List<int> At(string q, string name)
        {
            List<int> at = new List<int>();
            Assert.True(ItemSearch.Match(q, name, at));
            return at;
        }

        [Fact]
        public void LettersMustAppearInOrder()
        {
            Assert.True(ItemSearch.Match("rp", "Rope", null));
            Assert.False(ItemSearch.Match("pr", "Rope", null));
            Assert.False(ItemSearch.Match("rox", "Rope", null));
            Assert.True(ItemSearch.Match("", "Rope", null));
            Assert.False(ItemSearch.Match("a", null, null));
        }

        [Fact]
        public void CaseAndTypedSpacesAreIgnored()
        {
            Assert.Equal(new[] { 0, 1, 2, 3 }, At("ROPE", "rope"));
            Assert.Equal(new[] { 0, 1, 2, 3, 4 }, At("cl oth", "Cloth x"));
            Assert.Equal(new[] { 0, 1, 2, 3, 4 }, At("cloth", "Cloth"));
        }

        [Fact]
        public void MatchedPositionsAreTheLettersFound()
        {
            Assert.Equal(new[] { 0, 4 }, At("sk", "Stick"));
            Assert.Equal(new[] { 0, 3 }, At("rp", "Rxxp"));
            Assert.Equal(new[] { 1, 2 }, At("ti", "Stick"));
        }

        [Fact]
        public void AContiguousRunWinsOverScatteredLetters()
        {
            // "ar" is contiguous in "Arrows" at 0, and also in "Crossbow Arrow" at a word start.
            Assert.Equal(new[] { 0, 1 }, At("ar", "Arrows"));
            Assert.Equal(new[] { 9, 10 }, At("ar", "Crossbow Arrow"));
            // A word start beats an earlier run inside a word.
            Assert.Equal(new[] { 6, 7 }, At("ro", "Cerro Rope"));
        }

        [Fact]
        public void RanksPrefixThenWordStartThenInsideThenSpread()
        {
            int prefix = ItemSearch.Rank("ro", "Rope");
            int word = ItemSearch.Rank("ro", "Big Rope");
            int inside = ItemSearch.Rank("ro", "Arrow");
            int spread = ItemSearch.Rank("ro", "Raw Meat Stew Flo");
            Assert.True(prefix >= 0 && prefix < word && word < inside && inside < spread, prefix + " " + word + " " + inside + " " + spread);
            Assert.Equal(-1, ItemSearch.Rank("zz", "Rope"));
        }

        [Fact]
        public void ShorterNamesComeFirstThenAToZ()
        {
            Assert.True(ItemSearch.Rank("ro", "Rope") < ItemSearch.Rank("ro", "Rope Coil"));
            List<string> names = new List<string> { "Rope Coil", "Rock", "Rope", "Bark Rope", "Arrow", "Nothing" };
            List<int> found = new List<int>();
            ItemSearch.Find("ro", names, null, found);
            List<string> got = new List<string>();
            foreach (int i in found) got.Add(names[i]);
            // Prefixes by length (Rock before Rope: A-Z), then Rope Coil, then a word start, then inside.
            Assert.Equal(new[] { "Rock", "Rope", "Rope Coil", "Bark Rope", "Arrow" }, got.ToArray());
        }

        [Fact]
        public void FindLeavesOutTheTrackedAndCapsTheList()
        {
            List<string> names = new List<string> { "Rope", "Rock", "Cloth" };
            List<int> found = new List<int>();
            ItemSearch.Find("ro", names, new List<string> { "rope" }, found);
            Assert.Equal(new[] { 1 }, found.ToArray());

            List<string> many = new List<string>();
            for (int i = 0; i < 100; i++) many.Add("Item " + i);
            ItemSearch.Find("", many, null, found);
            Assert.Equal(ItemSearch.MaxResults, found.Count);
        }

        // T-0863 (audit r3: 'mod' offered Marigold and Camcorder): spread letters only when nothing holds them together.
        [Fact]
        public void SpreadMatchesGoWhenANameHoldsTheLettersTogether()
        {
            List<string> names = new List<string> { "Marigold", "Modern axe", "Camcorder", "Modern bow flashlight", "Medicine" };
            List<int> found = new List<int>();
            ItemSearch.Find("mod", names, null, found);
            List<string> got = new List<string>();
            foreach (int i in found) got.Add(names[i]);
            Assert.Equal(new[] { "Modern axe", "Modern bow flashlight" }, got.ToArray());

            // the mock's 'mda': nothing holds it together, so the spread matches stay
            ItemSearch.Find("mda", names, null, found);
            got.Clear();
            foreach (int i in found) got.Add(names[i]);
            Assert.Contains("Modern axe", got);
        }

        [Fact]
        public void AnEmptyQueryListsAToZ()
        {
            List<string> names = new List<string> { "Stick", "Arrow", "Rope" };
            List<int> found = new List<int>();
            ItemSearch.Find("", names, null, found);
            Assert.Equal(new[] { 1, 2, 0 }, found.ToArray());
        }

        [Fact]
        public void CapsKeepsTheLengthSoTheMatchedPlacesLineUp()
        {
            Assert.Equal("MODERN AXE", ItemSearch.Caps("Modern axe"));
            Assert.Equal("", ItemSearch.Caps(null));
            Assert.Equal("", ItemSearch.Caps(""));
            // the matched places index the capitals: "mda" marks M, D, A of MODERN AXE (letters 0, 3, 7)
            var at = new List<int>();
            Assert.True(ItemSearch.Match("mda", "Modern axe", at));
            string caps = ItemSearch.Caps("Modern axe");
            string marked = "";
            for (int i = 0; i < at.Count; i++) marked += caps[at[i]];
            Assert.Equal("MDA", marked);
        }
    }
}
