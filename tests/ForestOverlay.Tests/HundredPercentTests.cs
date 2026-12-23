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
            var katana = E("Tools and weapons", "Katana", 180);
            katana.Seen = true;   // the tab's latch: ignored
            katana.Held = 1;
            var map = E("Tools and weapons", "Map", 169);
            var entries = new List<CollectionEntry> { katana, map };
            var held = new Dictionary<int, int> { { 169, 1 } };
            var r = HundredPercent.Evaluate(entries, id => held.ContainsKey(id) ? held[id] : 0, 3, new string[0], 5, 0, 43, 0);
            Assert.Equal(new[] { "Tools and weapons: Katana" }, r.Missing);
            Assert.False(r.Complete);
            Assert.Equal("1 missing: Tools and weapons: Katana", HundredPercent.Detail(r));
        }

        [Fact]
        public void Quantities_AndTheTodoList()
        {
            var entries = new List<CollectionEntry> { E("Cassettes", "Cassette 1", 69, 2) };
            var r = HundredPercent.Evaluate(entries, id => 1, 5, new[] { "Build a shelter" }, 5, 0, 43, 0);
            Assert.Equal(new[] { "Cassettes: Cassette 1", "To Do: Build a shelter" }, r.Missing);
        }

        [Fact]
        public void MergedParts_AreNotChecked_AndSaidSo()
        {
            var entries = new List<CollectionEntry>
            {
                E("Toy", "Torso", 136), E("Flintlock pistol", "Gun part 1", 232),
                E("Flintlock pistol", "Gun part 2", 233), E("Timmy drawings", "Timmy drawings", 208),
                E("Flintlock pistol", "Flintlock pistol", 230),
                E("Endgame", "Artifact ball", 294),
            };
            var r = HundredPercent.Evaluate(entries, id => id == 294 || id == 230 ? 1 : 0, 3, new string[0], 5, 0, 43, 0);
            Assert.True(r.Complete);
            Assert.Equal(new[] { "Toy pieces", "Flintlock parts", "Timmy drawings" }, r.Unchecked);
            Assert.Equal("0 missing; not checked: Toy pieces, Flintlock parts, Timmy drawings", HundredPercent.Detail(r));

            // The pistol itself is checked, only the parts are not.
            r = HundredPercent.Evaluate(entries, id => 0, 3, new string[0], 5, 0, 43, 0);
            Assert.Equal(new[] { "Flintlock pistol: Flintlock pistol", "Endgame: Artifact ball" }, r.Missing);
        }

        [Fact]
        public void UnresolvedItem_IsNotChecked_AnUnreadableBookOrListCannotCheck()
        {
            var r = HundredPercent.Evaluate(new List<CollectionEntry> { E("Endgame", "Keycard", -1), E("Tools", "Axe", 5) }, id => 1, 3, null, 5, 0, 43, 0);
            Assert.True(r.Complete);
            Assert.Single(r.Unchecked);

            // A failed read is never "0 missing": no verdict, the site reads it red.
            r = HundredPercent.Evaluate(new List<CollectionEntry> { E("Tools", "Axe", 5) }, id => 1, 0, null, 5, 0, 43, 0);
            Assert.False(r.Complete);
            Assert.Equal("cannot check: the To Do List could not be read", HundredPercent.Detail(r));
            Assert.False(HundredPercent.Evaluate(new List<CollectionEntry>(), id => 1, 3, null, 5, 0, 43, 0).Complete);
            r = HundredPercent.Evaluate(new List<CollectionEntry> { E("Endgame", "Keycard", -1) }, id => 1, 3, null, 5, 0, 43, 0);
            Assert.StartsWith("cannot check: ", HundredPercent.Detail(r));
            int n; string rest;
            Assert.False(HundredPercent.Parse(HundredPercent.Detail(r), out n, out rest));
        }

        [Fact]
        public void FromText_ReadsAListWithoutAFolder()
        {
            var l = CollectionList.FromText(null, "[Tools]\nAxe = 5\nKatana\n");
            Assert.Equal(2, l.Entries.Count);
            Assert.Equal("Tools", l.Entries[0].Category);
            Assert.Equal("Katana", l.Entries[1].Name);
        }

        [Fact]
        public void TheLatchIsForOneGame_ANewRunOrANewGameStartsEmpty()
        {
            var scope = new SeenScope();
            Assert.False(scope.Over(0, true, false, () => true));    // the launch's title screen
            Assert.True(scope.Over(0, false, true, () => true));     // a new game
            Assert.False(scope.Over(0, false, true, () => true));    // still it
            Assert.True(scope.Over(1, false, true, () => true));     // an attempt starts in it
            Assert.False(scope.Over(1, true, false, () => true));    // quit to the title: the list stays up
            Assert.False(scope.Over(1, false, false, () => true));   // loading
            Assert.False(scope.Over(1, false, true, () => false));   // a save continued
            Assert.True(scope.Over(2, false, true, () => false));    // the next attempt, from a run save in game

            var l = CollectionList.FromText(null, "[Tools]\nAxe = 5\nArm = 6 x2\n");
            l.Entries[0].Held = 1; l.Entries[0].Seen = true;
            l.Entries[1].Held = 1;
            Assert.Equal(1, l.SeenCount);
            l.ForgetSeen();
            Assert.Equal(0, l.SeenCount);
            Assert.Equal(0, l.Entries[1].Held);
        }

        [Fact]
        public void NatureGuide_AndPassengers_AreRequired_AFailedReadCannotCheck()
        {
            var entries = new List<CollectionEntry> { E("Tools", "Axe", 5) };
            var r = HundredPercent.Evaluate(entries, id => 1, 3, new string[0], 40, 3, 43, 5);
            Assert.False(r.Complete);
            Assert.Equal(new[] { "Nature guide: 3 left", "Passengers: 5 left" }, r.Missing);
            Assert.Equal("2 missing: Nature guide: 3 left, Passengers: 5 left", HundredPercent.Detail(r));
            r = HundredPercent.Evaluate(entries, id => 1, 3, new string[0], 40, 0, 43, 0);
            Assert.True(r.Complete);

            // Not read: no verdict, never "0 missing".
            r = HundredPercent.Evaluate(entries, id => 1, 3, new string[0], 0, 0, 43, 0);
            Assert.Equal("cannot check: the nature guide could not be read", HundredPercent.Detail(r));
            r = HundredPercent.Evaluate(entries, id => 1, 3, new string[0], 40, 0, 0, 0);
            Assert.Equal("cannot check: the passenger manifest could not be read", HundredPercent.Detail(r));
        }

        [Fact]
        public void SharkRagdoll_IsAFight()
        {
            Assert.Equal("fights", RunAudit.Group("shark-ragdoll"));
        }

        [Fact]
        public void Detail_CapsTheNames_AndParsesBack()
        {
            var entries = new List<CollectionEntry>();
            for (int i = 0; i < 20; i++) entries.Add(E("Magazines", "Mag" + i, i));
            var r = HundredPercent.Evaluate(entries, id => 0, 1, new string[0], 5, 0, 43, 0);
            string text = HundredPercent.Detail(r);
            Assert.StartsWith("20 missing: Magazines: Mag0, Magazines: Mag1", text);
            Assert.Contains("and 8 more", text);
            int n; string rest;
            Assert.True(HundredPercent.Parse(text, out n, out rest));
            Assert.Equal(20, n);
            Assert.StartsWith("Magazines: Mag0", rest);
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
            Assert.Contains("Latin paper = 154", text);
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
