using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0638: a run-spot category's Play with the run file alone - the official
    // save from the site's copy of the spot, used only when its hash is the category's.
    public class SpotStartTests
    {
        private const string Save = "BlNlclYxMAABAAAAGUxldmVsU2VyaWFsaXplcitTYXZlRW50cnk=";

        private static string StateText(string resume)
        {
            SavestateFile f = new SavestateFile();
            f.Name = "Normal Cave";
            f.Difficulty = "Normal";
            f.Data = "NOCOMPRESSIONQUJDRA==";
            f.Resume = resume;
            return f.Write();
        }

        private static RunCategory Cat(string hash = null)
        {
            RunCategory c = new RunCategory { Id = "cave", Name = "Cave%", Spot = "s-0123456789ab" };
            c.StartHash = hash ?? Segment.StateHash(Save);
            c.EndEvent = "megan-to-machine";
            return c;
        }

        private static string Bundle(string start, string stateText, bool checkpoint = true)
        {
            Segment s = new Segment { Id = "s-0123456789ab", Name = "Cave start" };
            if (start != null) TriggerParser.Parse(start, out s.Start);
            TriggerParser.Parse("event end-button", out s.End);
            if (checkpoint) { Trigger c; TriggerParser.Parse("item 57 >= +1", out c); s.Checkpoints.Add(c); }
            SegmentBundle b = new SegmentBundle { Segment = s, StartState = stateText, PluginVersion = "website" };
            return b.Write();
        }

        [Fact]
        public void HasRunSpot_NeedsSpotAndHash_NotANewGame()
        {
            Assert.True(SpotStart.HasRunSpot(Cat()));
            Assert.False(SpotStart.HasRunSpot(Cat("")));
            RunCategory noSpot = Cat(); noSpot.Spot = "";
            Assert.False(SpotStart.HasRunSpot(noSpot));
            RunCategory ng = Cat(); ng.Start = RunCategory.StartNewGame;
            Assert.False(SpotStart.HasRunSpot(ng));
            Assert.False(SpotStart.HasRunSpot(null));
        }

        [Fact]
        public void BlockedReason_ACategoryThisVersionCannotRead_WaitsForAnUpdate()
        {
            // The Start key takes the picked category past the page's NotRunnable:
            // an end this version does not know would fall back to the end button.
            string text = "[category]\nid = cave\nname = Cave%\nspot = s-0123456789ab\nstarthash = " + Segment.StateHash(Save) + "\nend = event ";
            RunCategory newer = RunCategory.Parse(text + "shark-eaten\n")[0];
            Assert.True(SpotStart.HasRunSpot(newer));
            Assert.Equal(NewGamePick.NeedsUpdate, SpotStart.BlockedReason(newer));
            Assert.Null(SpotStart.BlockedReason(RunCategory.Parse(text + "end-button\n")[0]));
            Assert.NotNull(SpotStart.BlockedReason(Cat("")));
            Assert.NotNull(SpotStart.BlockedReason(null));
        }

        [Fact]
        public void Runnable_RunSpotCategoryWithItsHash()
        {
            Assert.Equal("", CategoryList.NotRunnable(Cat()));
            Assert.Equal(CategoryList.NotYet, CategoryList.NotRunnable(Cat("")));
        }

        [Fact]
        public void Read_TheOfficialSave_TimedOnTheSpotWithTheCategorysEnd()
        {
            Segment seg;
            string error;
            RunPreset p = SpotStart.Read(Bundle("zone 1 2 3 4", StateText(Save)), Cat(), out seg, out error);
            Assert.Null(error);
            Assert.NotNull(p);
            Assert.True(p.IsPreset);
            Assert.Equal(Save, p.Save);
            Assert.Equal(Segment.StateHash(Save), p.Hash);
            Assert.Equal("Cave%", p.Name);
            Assert.Equal("s-0123456789ab", seg.Id);
            Assert.Equal("Cave%", seg.RunCategory);
            Assert.Equal(Cat().StartHash, seg.StartState);
            Assert.Equal(TriggerKind.Zone, seg.Start.Kind);
            Assert.Equal(TriggerKind.Event, seg.End.Kind);
            Assert.Equal("megan-to-machine", seg.End.EventName);
            Assert.Single(seg.Checkpoints);
            Assert.True(seg.IsTimed);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("manual")]
        public void Read_NoOrManualStart_IsTheFirstInput(string start)
        {
            Segment seg;
            string error;
            Assert.NotNull(SpotStart.Read(Bundle(start, StateText(Save)), Cat(), out seg, out error));
            Assert.Equal(TriggerKind.Event, seg.Start.Kind);
            Assert.Equal(TriggerParser.FirstInput, seg.Start.EventName);
        }

        [Fact]
        public void Read_AnotherSave_IsRefused()
        {
            Segment seg;
            string error;
            string detail;
            Assert.Null(SpotStart.Read(Bundle(null, StateText("QUJDRA==")), Cat(), out seg, out error, out detail));
            // the notice says what is wrong and what to do, the checksums are the log's (T-2552)
            Assert.Equal(SpotStart.NotOfficial, error);
            Assert.Contains("the category names", detail);
            Assert.Null(seg);
        }

        [Fact]
        public void Read_HashCaseDoesNotMatter()
        {
            Segment seg;
            string error;
            Assert.NotNull(SpotStart.Read(Bundle(null, StateText(Save)), Cat(Segment.StateHash(Save).ToUpperInvariant()), out seg, out error));
        }

        [Fact]
        public void Read_NoSaveOrNotABundle_IsRefused()
        {
            Segment seg;
            string error;
            Assert.Null(SpotStart.Read(Bundle(null, null), Cat(), out seg, out error));
            Assert.Equal(SpotStart.NoSave, error);
            Assert.Null(SpotStart.Read(Bundle(null, StateText("")), Cat(), out seg, out error));
            Assert.Equal(SpotStart.NotOfficial, error);
            Assert.Null(SpotStart.Read("<html>", Cat(), out seg, out error));
            Assert.Equal(SpotStart.CopyUnread, error);
            // no notice line carries a checksum, a parser's message or brackets
            foreach (string w in new[] { SpotStart.NoRunSpot, SpotStart.CopyUnread, SpotStart.NoSave, SpotStart.SaveUnread, SpotStart.NotOfficial })
            {
                Assert.DoesNotContain("(", w);
                Assert.True(w.Length <= 64, w);
            }
            RunCategory none = Cat("");
            Assert.Null(SpotStart.Read(Bundle(null, StateText(Save)), none, out seg, out error));
        }

        [Fact]
        public void FileUrl_NamesTheState()
        {
            Assert.Equal("https://x/api/spots/s-1/foseg", SiteSpots.FileUrl("https://x/", "s-1", ""));
            Assert.Equal("https://x/api/spots/s-1/foseg?state=ab12", SiteSpots.FileUrl("https://x/", "s-1", "ab12"));
        }

        [Fact]
        public void CacheName_IsAFileName()
        {
            Assert.Equal("s-0123456789ab.foseg", SpotStart.CacheName(Cat()));
            RunCategory odd = Cat(); odd.Spot = "../x y";
            Assert.Equal("___x_y.foseg", SpotStart.CacheName(odd));
        }
    }
}
