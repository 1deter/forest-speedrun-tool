using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0469: a run spot's start through the game's own load.
    public class RunPresetTests
    {
        // LevelSerializer.Resume's rule (IL): the save's name -> difficulty.
        [Theory]
        [InlineData("Peaceful", "Peaceful", false)]
        [InlineData("Hard", "Hard", false)]
        [InlineData("HardSurvival", "HardSurvival", false)]
        [InlineData("Creative", "Peaceful", true)]
        [InlineData("Normal", "Normal", false)]
        [InlineData("normal", "Normal", false)]   // Resume compares exactly
        [InlineData("Custom", "Normal", false)]
        [InlineData("", "Normal", false)]
        [InlineData(null, "Normal", false)]
        public void LoadDifficulty_FollowsResume(string name, string want, bool wantCreative)
        {
            bool creative;
            Assert.Equal(want, RunPreset.LoadDifficulty(name, out creative));
            Assert.Equal(wantCreative, creative);
        }

        private const string Save = "BlNlclYxMAABAAAAGUxldmVsU2VyaWFsaXplcitTYXZlRW50cnk=";

        private static SavestateFile Preset()
        {
            SavestateFile f = new SavestateFile();
            f.Name = "Normal Any%";
            f.Difficulty = "Normal";
            f.Data = "NOCOMPRESSIONQUJDRA==";
            f.Resume = Save;
            return f;
        }

        [Fact]
        public void Preset_HashIsTheSaveAsShipped()
        {
            SavestateFile f = Preset();
            Assert.True(f.IsPreset);
            Assert.Equal(Segment.StateHash(Save), f.StateHash());
            Assert.NotEqual(Segment.StateHash(f.Data), f.StateHash());
            Assert.True(f.StateMatches(Segment.StateHash(Save)));
            Assert.False(f.StateMatches(Segment.StateHash(f.Data)));

            RunPreset p = RunPreset.From(f);
            Assert.True(p.IsPreset);
            Assert.Equal(Save, p.Save);
            Assert.Equal(Segment.StateHash(Save), p.Hash);
            Assert.Equal("Normal", p.Mode);
        }

        // Author, 2026-12-02 (round 2): a run spot = a category AND the
        // game's own save; a category over a capture is a practice spot.
        [Theory]
        [InlineData("Any%", true, true)]
        [InlineData("Any%", false, false)]
        [InlineData("", true, false)]
        [InlineData(null, true, false)]
        [InlineData("", false, false)]
        public void IsRunSpot_NeedsCategoryAndGameSave(string category, bool hasSave, bool want)
        {
            Assert.Equal(want, RunPreset.IsRunSpot(category, hasSave));
        }

        // The editor's cheap check reads the header only.
        [Fact]
        public void HeaderIsPreset_ReadsTheResumeLine()
        {
            Assert.True(SavestateFile.HeaderIsPreset(new System.IO.StringReader(Preset().Write())));
            SavestateFile capture = Preset();
            capture.Resume = "";
            Assert.False(SavestateFile.HeaderIsPreset(new System.IO.StringReader(capture.Write())));
            Assert.False(SavestateFile.HeaderIsPreset(new System.IO.StringReader("not a savestate\nresume = x\n")));
            Assert.False(SavestateFile.HeaderIsPreset(new System.IO.StringReader("")));
            // CRLF files too.
            Assert.True(SavestateFile.HeaderIsPreset(new System.IO.StringReader(Preset().Write().Replace("\n", "\r\n"))));
        }

        [Fact]
        public void Capture_HashIsTheData()
        {
            SavestateFile f = Preset();
            f.Resume = "";
            Assert.False(f.IsPreset);
            Assert.Equal(Segment.StateHash(f.Data), f.StateHash());
            Assert.True(f.StateMatches(Segment.HashText(f.Data)));   // a spot named before T-0414
        }

        // The `resume` line round-trips, and a reader that does not know it
        // (older versions) still has its `data`.
        [Fact]
        public void ResumeLine_RoundTrips_AndDataStays()
        {
            string text = Preset().Write();
            Assert.Contains("resume = " + Save + "\n", text);
            Assert.True(text.IndexOf("resume = ") < text.IndexOf("data = "));

            string error;
            SavestateFile back = SavestateFile.Parse(text, out error);
            Assert.Null(error);
            Assert.Equal(Save, back.Resume);
            Assert.Equal("NOCOMPRESSIONQUJDRA==", back.Data);
            Assert.Equal(Preset().StateHash(), back.StateHash());

            // An older reader: the line removed is what it sees.
            SavestateFile old = SavestateFile.Parse(text.Replace("resume = " + Save + "\n", ""), out error);
            Assert.Null(error);
            Assert.False(old.IsPreset);
            Assert.Equal("NOCOMPRESSIONQUJDRA==", old.Data);
        }

        [Fact]
        public void Capture_WritesNoResumeLine()
        {
            SavestateFile f = Preset();
            f.Resume = "";
            Assert.DoesNotContain("resume =", f.Write());
        }

        [Fact]
        public void SegmentBundle_ChecksAPresetByItsSave()
        {
            SavestateFile f = Preset();
            Segment s = new Segment();
            s.StartState = f.StateHash();
            Assert.True(SegmentBundle.StateIsTheRoutes(s, f.Write()));
            s.StartState = Segment.StateHash(f.Data);
            Assert.False(SegmentBundle.StateIsTheRoutes(s, f.Write()));
        }

        [Fact]
        public void Describe_NamesModeAndHash()
        {
            RunPreset p = RunPreset.From(Preset());
            Assert.Equal("preset save Normal, " + p.Hash.Substring(0, 12), p.Describe());
            SavestateFile c = Preset();
            c.Difficulty = "Creative";
            Assert.StartsWith("preset save Creative (Peaceful), ", RunPreset.From(c).Describe());
        }

        [Fact]
        public void NewGame_Creative_LoadsPeacefulUnderTheCreativeType_OwnHash()
        {
            bool creative;
            Assert.Equal("Peaceful", RunPreset.LoadDifficulty(RunPreset.CreativeName, out creative));
            Assert.True(creative);
            RunPreset c = RunPreset.NewGame("x", "Creative", "planecrashPos3");
            RunPreset p = RunPreset.NewGame("x", "Peaceful", "planecrashPos3");
            Assert.True(c.IsNewGame);
            Assert.Equal(Segment.StateHash("newgame Creative planecrashPos3 mechanism 5"), c.Hash);
            Assert.NotEqual(p.Hash, c.Hash);
            Assert.Equal(Segment.StateHash("newgame Normal planecrashPos3 mechanism 5"), RunPreset.NewGame("x", "Normal", "planecrashPos3").Hash);
            RunReport r = new RunReport { NewGameDifficulty = "Creative", NewGameSpawn = "planecrashPos3", NewGameHash = c.Hash };
            Assert.True(r.NewGameHashOk());
        }
    }
}
