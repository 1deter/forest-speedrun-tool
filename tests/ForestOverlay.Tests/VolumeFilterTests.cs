using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class VolumeFilterTests
    {
        [Fact]
        public void ExcludeFieldSplitsTrimsAndDropsBlanks()
        {
            Assert.Equal(new[] { "CaveLoad", "AreaBounds" },
                         VolumeFilter.ParseExclude(" CaveLoad ,, AreaBounds , "));
            Assert.Empty(VolumeFilter.ParseExclude(""));
            Assert.Empty(VolumeFilter.ParseExclude(null));
        }

        [Fact]
        public void ExcludeMatchesSubstringIgnoringCase()
        {
            string[] ex = { "caveload" };
            Assert.True(VolumeFilter.IsExcluded("Cave5_CaveLoadTrigger", ex));
            Assert.False(VolumeFilter.IsExcluded("KeycardDoor", ex));
            Assert.False(VolumeFilter.IsExcluded("anything", new string[0]));
        }

        [Fact]
        public void AddToExcludeAppendsOnceAndSkipsCoveredNames()
        {
            string t = VolumeFilter.AddToExclude("", "CaveLoad");
            Assert.Equal("CaveLoad", t);

            t = VolumeFilter.AddToExclude(t, "Terrain");
            Assert.Equal("CaveLoad, Terrain", t);

            // Already covered by "CaveLoad" - no duplicate.
            Assert.Equal(t, VolumeFilter.AddToExclude(t, "Cave5_CaveLoad"));
        }

        [Fact]
        public void RemoveAtTakesOneFragmentOut()
        {
            Assert.Equal("CaveLoad, +layer:PickUp", VolumeFilter.RemoveAt("CaveLoad, Terrain, +layer:PickUp", 1));
            Assert.Equal("Terrain", VolumeFilter.RemoveAt(" CaveLoad ,Terrain", 0));
            Assert.Equal("", VolumeFilter.RemoveAt("CaveLoad", 0));
            Assert.Equal("CaveLoad", VolumeFilter.RemoveAt("CaveLoad", 3));
            Assert.Equal("", VolumeFilter.RemoveAt(null, 0));
        }

        [Fact]
        public void LargestKeepsTopNLargestFirst()
        {
            LargestList l = new LargestList(3);
            l.Add("a", 5f);
            l.Add("b", 50f);
            l.Add("c", 20f);
            l.Add("d", 1f);   // too small, list is full
            l.Add("e", 30f);  // pushes "a" out

            Assert.Equal(3, l.Count);
            Assert.Equal(new[] { "b", "e", "c" }, new[] { l.Names[0], l.Names[1], l.Names[2] });
            Assert.Equal(new[] { 50f, 30f, 20f }, new[] { l.Sizes[0], l.Sizes[1], l.Sizes[2] });
        }

        [Fact]
        public void LargestKeepsOneEntryPerNameAtItsBiggestSize()
        {
            LargestList l = new LargestList(3);
            l.Add("tree", 10f);
            l.Add("tree", 40f);
            l.Add("tree", 5f);
            l.Add("rock", 20f);

            Assert.Equal(2, l.Count);
            Assert.Equal("tree", l.Names[0]);
            Assert.Equal(40f, l.Sizes[0]);
            Assert.Equal("rock", l.Names[1]);
        }

        [Fact]
        public void WouldRankOnlyWhenRoomOrBiggerThanTheSmallest()
        {
            LargestList l = new LargestList(2);
            Assert.True(l.WouldRank(1f));
            l.Add("a", 10f);
            l.Add("b", 20f);
            Assert.False(l.WouldRank(5f));
            Assert.True(l.WouldRank(15f));

            l.Clear();
            Assert.Equal(0, l.Count);
            Assert.True(l.WouldRank(0.1f));
        }

        [Fact]
        public void PathsLayersAndOnlyFilters()
        {
            string[] f = VolumeFilter.ParseExclude("Collision, Caves/Cave6, layer:Prop");
            Assert.True(VolumeFilter.NeedsPath(f));
            Assert.True(VolumeFilter.NeedsLayer(f));
            Assert.True(VolumeFilter.IsHidden("RockCollision", "a/RockCollision", "Default", f));
            Assert.True(VolumeFilter.IsHidden("default", "Caves/Cave6/x/default", "Default", f));
            Assert.True(VolumeFilter.IsHidden("Tent", "Tent", "prop", f));
            Assert.False(VolumeFilter.IsHidden("Tent", "Camp/Tent", "Default", f));

            string[] only = VolumeFilter.ParseExclude("+layer:PickUp, +Keycard, Sheen");
            Assert.False(VolumeFilter.NeedsPath(only));
            Assert.False(VolumeFilter.IsHidden("Stick", null, "PickUp", only));
            Assert.False(VolumeFilter.IsHidden("KeycardTrigger", null, "Default", only));
            Assert.True(VolumeFilter.IsHidden("Wall", null, "Default", only));
            Assert.True(VolumeFilter.IsHidden("Sheen", null, "PickUp", only));   // an exclude still wins
            Assert.False(VolumeFilter.IsHidden("Anything", null, null, new string[0]));
        }

        // --- T-1072: one shape ---------------------------------------------

        private const string Rock = "Sections/EndgameCaves/Cave_Final_Collision/Collision";
        private const string Lab = "Sections/HellCorridor/Collision/Collision";

        [Fact]
        public void ShapeKeyNamesOnePathAndPlace()
        {
            string key = VolumeFilter.ShapeKey(Lab, 53.94f, -386.02f, 1319.06f);
            Assert.Equal("=" + Lab + "@53.9 -386.0 1319.1", key);
            Assert.True(VolumeFilter.IsShapeKey(key));
            Assert.False(VolumeFilter.IsShapeKey("Collision"));
            Assert.False(VolumeFilter.IsShapeKey("="));
            Assert.Equal("=a/b@0.0 0.0 0.0", VolumeFilter.ShapeKey("a/b", -0.01f, 0.04f, 0f));
        }

        [Fact]
        public void ShapeKeyRefusesAPathTheFieldWouldBreak()
        {
            Assert.Null(VolumeFilter.ShapeKey("a,b/c", 0, 0, 0));
            Assert.Null(VolumeFilter.ShapeKey("a@b/c", 0, 0, 0));
            Assert.Null(VolumeFilter.ShapeKey(" a/c", 0, 0, 0));
            Assert.Null(VolumeFilter.ShapeKey("", 0, 0, 0));
        }

        [Fact]
        public void AShapeKeySurvivesTheFieldAndHidesOnlyItsShape()
        {
            string field = VolumeFilter.AddToExclude("TerrainBounds", VolumeFilter.ShapeKey(Lab, 10f, -386f, 1300f));
            string[] frags = VolumeFilter.ParseExclude(field);
            Assert.Equal(2, frags.Length);
            ShapeKeys keys = ShapeKeys.Parse(frags);
            Assert.NotNull(keys);
            Assert.Equal(1, keys.Count);

            Assert.True(keys.Hides(Lab, 10.04f, -386.03f, 1299.96f));         // the shape, float noise and rounding
            Assert.False(keys.Hides(Lab, 14f, -386f, 1300f));                 // its sibling of the same name
            Assert.False(keys.Hides(Rock, 10f, -386f, 1300f));                // another path at that place
            Assert.False(keys.Hides("sections/hellcorridor/collision/collision", 10f, -386f, 1300f));

            // the name / path / layer test leaves a key alone, both ways
            Assert.False(VolumeFilter.IsHidden("Collision", Lab, "Blocker", new[] { frags[1] }));
            Assert.True(VolumeFilter.IsHidden("TerrainBounds", null, null, frags));
            Assert.False(VolumeFilter.NeedsPath(new[] { frags[1] }));
            Assert.True(VolumeFilter.NeedsPath(new[] { frags[1], "Cave_Final_Collision/" }));
        }

        [Fact]
        public void AShapeKeyIsAddedBesideANameThatOccursInItsPath()
        {
            string key = VolumeFilter.ShapeKey(Rock, 1f, 2f, 3f);
            string field = VolumeFilter.AddToExclude("Cave, Sections", key);
            Assert.Equal("Cave, Sections, " + key, field);
            Assert.Equal(field, VolumeFilter.AddToExclude(field, key));                       // once
            string other = VolumeFilter.ShapeKey(Rock, 9f, 2f, 3f);
            Assert.Equal(field + ", " + other, VolumeFilter.AddToExclude(field, other));      // its sibling is another shape
            Assert.Equal("Cave, Sections", VolumeFilter.AddToExclude("Cave, Sections", "Cave_Final")); // names as before
        }

        [Fact]
        public void TheBlackBoxesMarkBelongsToFreecam()
        {
            RunCategory.Feature f = RunCategory.FeatureOfMark("freecam view: black boxes hidden");
            Assert.NotNull(f);
            Assert.Equal("freecam", f.Key);
        }

        [Fact]
        public void UndoTakesTheNewestShapeAndLeavesNames()
        {
            string a = VolumeFilter.ShapeKey(Rock, 1f, 2f, 3f), b = VolumeFilter.ShapeKey(Lab, 4f, 5f, 6f);
            string field = VolumeFilter.AddToExclude(VolumeFilter.AddToExclude(VolumeFilter.AddToExclude("", a), "TerrainBounds"), b);
            Assert.Equal(2, VolumeFilter.ShapeKeyCount(field));
            Assert.Equal(2, VolumeFilter.LastShapeKey(field));
            field = VolumeFilter.RemoveAt(field, VolumeFilter.LastShapeKey(field));
            Assert.Equal(a + ", TerrainBounds", field);
            Assert.Equal(0, VolumeFilter.LastShapeKey(field));
            field = VolumeFilter.RemoveAt(field, 0);
            Assert.Equal("TerrainBounds", field);
            Assert.Equal(-1, VolumeFilter.LastShapeKey(field));      // a name is the page's to remove
            Assert.Equal(0, VolumeFilter.ShapeKeyCount(field));
            Assert.Equal(-1, VolumeFilter.LastShapeKey(null));
        }

        [Fact]
        public void TwoShapesAtOnePlaceAreToldApartByPath()
        {
            ShapeKeys keys = ShapeKeys.Parse(new[] { VolumeFilter.ShapeKey(Rock, 1f, 2f, 3f), VolumeFilter.ShapeKey(Lab, 1f, 2f, 3f) });
            Assert.Equal(2, keys.Count);
            Assert.True(keys.Hides(Lab, 1f, 2f, 3f));
            Assert.True(keys.Hides(Rock, 1f, 2f, 3f));
            Assert.False(keys.Hides("Other/Collision", 1f, 2f, 3f));
        }

        [Fact]
        public void NoKeysMeansNothingToDoAndABrokenKeyIsLeftOut()
        {
            Assert.Null(ShapeKeys.Parse(null));
            Assert.Null(ShapeKeys.Parse(new[] { "Collision", "layer:Blocker", "+a/b" }));
            Assert.Null(ShapeKeys.Parse(new[] { "=a/b", "=a/b@1 2", "=a/b@x 2 3", "=@1 2 3" }));
            ShapeKeys keys = ShapeKeys.Parse(new[] { "=a/b@1 2", "=a/b@1.5 -2 3e0" });
            Assert.Equal(1, keys.Count);
            Assert.True(keys.Hides("a/b", 1.5f, -2f, 3f));
        }

        [Fact]
        public void ARowNamesTheOwnerBeforeTheName()
        {
            Assert.Equal("Cave_Final_Collision / Collision", VolumeFilter.ShapeLabel(Rock));
            Assert.Equal("HellCorridor / Collision", VolumeFilter.ShapeLabel(Lab));                    // Collision/Collision
            Assert.Equal("HellCorridor / Collision (2)", VolumeFilter.ShapeLabel("Sections/HellCorridor/Collision/Collision (2)"));
            Assert.Equal("CaveFinal_Ground / CF_Ground", VolumeFilter.ShapeLabel("A/CaveFinal_Ground/CF_Ground"));
            Assert.Equal("TerrainBounds", VolumeFilter.ShapeLabel("TerrainBounds"));
            Assert.Equal("Collision", VolumeFilter.ShapeLabel("Collision/Collision"));
            Assert.Equal("Room (x) / Door", VolumeFilter.ShapeLabel("Room (x)/Door"));
            Assert.Equal("", VolumeFilter.ShapeLabel(null));

            Assert.Equal("HellCorridor / Collision", VolumeFilter.Label(VolumeFilter.ShapeKey(Lab, 1f, 2f, 3f)));
            Assert.Equal("Cave_Final_Collision/", VolumeFilter.Label("Cave_Final_Collision/"));
        }
            // T-1066 stage 2: NEXT steps along the crosshair's line, nearest first, round to the first.
        [Fact]
        public void NextStepsBehindAndRound()
        {
            float[] d = { 9f, 2f, 5f };
            int[] id = { 30, 10, 20 };
            ShapePick.Sort(d, id, 3);
            Assert.Equal(new[] { 10, 20, 30 }, id);
            Assert.Equal(new[] { 2f, 5f, 9f }, d);
            Assert.Equal(0, ShapePick.At(3, 0));
            Assert.Equal(2, ShapePick.At(3, 2));
            Assert.Equal(0, ShapePick.At(3, 3));
            Assert.Equal(-1, ShapePick.At(0, 1));
        }

        [Fact]
        public void TheStepFollowsItsShapeOrFallsBack()
        {
            int[] id = { 10, 20, 30 };
            Assert.Equal(0, ShapePick.Keep(id, 3, 20, 0));    // no NEXT pressed: the nearest
            Assert.Equal(1, ShapePick.Keep(id, 3, 20, 1));    // still on the line
            Assert.Equal(2, ShapePick.Keep(id, 3, 30, 1));    // one in front of it went (hidden): it stays lit
            Assert.Equal(0, ShapePick.Keep(id, 3, 99, 2));    // the crosshair left it: the nearest again
        }

        // Presses as the module makes them: each pick is told what is lit and whether NEXT was pressed since.
        [Fact]
        public void EachPressOfNextGoesOneShapeDeeper()
        {
            int[] id = { 10, 20, 30 };
            int step = 0, lit = 0;
            step = ShapePick.Step(id, 3, lit, step, false); lit = id[step];
            Assert.Equal(10, lit);
            step = ShapePick.Step(id, 3, lit, step, true); lit = id[step];
            Assert.Equal(20, lit);
            step = ShapePick.Step(id, 3, lit, step, false); lit = id[step];
            Assert.Equal(20, lit);                                   // the picks between presses hold it
            step = ShapePick.Step(id, 3, lit, step, true); lit = id[step];
            Assert.Equal(30, lit);
            step = ShapePick.Step(id, 3, lit, step, true); lit = id[step];
            Assert.Equal(10, lit);                                   // round to the nearest
            // the big one in front is hidden while a small one is lit: the small one stays lit
            int[] rest = { 20, 30 };
            Assert.Equal(1, ShapePick.Step(rest, 2, 30, 2, false));
            Assert.Equal(0, ShapePick.Step(rest, 0, 30, 2, true));
        }

        // T-1066 after the PC check: a moving shape is hidden as an object; UNDO walks objects and places back in order.
        [Fact]
        public void UndoWalksObjectsAndPlacesInOrder()
        {
            ObjectHides h = new ObjectHides();
            int at; string key;
            Assert.True(h.Hide(7, "creepy / pushCollider"));
            Assert.False(h.Hide(7, "creepy / pushCollider"));   // one row, however often it is clicked
            h.HidPlace("=a/b@1 2 3");
            Assert.True(h.Hide(9, "deer / body"));
            Assert.Equal(1, h.Undo(1, out at, out key)); Assert.Equal(1, at); h.RemoveAt(at);
            Assert.Equal(0, h.Undo(1, out at, out key)); Assert.Equal("=a/b@1 2 3", key);
            Assert.Equal(1, h.Undo(0, out at, out key)); Assert.Equal(0, at); h.RemoveAt(at);
            Assert.Equal(-1, h.Undo(0, out at, out key));
            Assert.Equal(0, h.Undo(2, out at, out key));         // places saved in an earlier session:
            Assert.Null(key);                                    // the newest saved one
        }

        // A row taken away (its x, its object gone) leaves the order: UNDO stops at what is still hidden.
        [Fact]
        public void UndoSkipsRowsAlreadyShown()
        {
            ObjectHides h = new ObjectHides();
            int at; string key;
            h.Hide(1, "A"); h.HidPlace("=p@0 0 0"); h.Hide(2, "B");
            h.RemoveAt(1);                                       // B's row goes
            Assert.Equal(0, h.Undo(1, out at, out key));         // the place, not A
            Assert.Equal("=p@0 0 0", key);
            Assert.Equal(1, h.Undo(0, out at, out key)); Assert.Equal(0, at);

            ObjectHides g = new ObjectHides();
            g.Hide(1, "A"); g.HidPlace("=p@0 0 0");
            g.PlaceShown("=P@0 0 0");                            // the place's x
            Assert.Equal(1, g.Undo(0, out at, out key)); Assert.Equal(0, at);
            g.Clear();
            Assert.Equal(-1, g.Undo(0, out at, out key));
        }

        [Fact]
        public void LargestShapesKeepsARowPerShape()
        {
            LargestShapes l = new LargestShapes(3);
            l.Add(0, 5f); l.Add(1, 50f); l.Add(2, 5f); l.Add(3, 20f); l.Add(4, 1f);
            Assert.Equal(3, l.Count);
            Assert.Equal(new[] { 1, 3, 0 }, l.Slots);
            Assert.Equal(new[] { 50f, 20f, 5f }, l.Sizes);
            l.Clear();
            Assert.Equal(0, l.Count);
        }
    }
}
