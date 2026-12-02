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

        // Author, 2026-12-02: only the game's own save starts a run; a
        // capture is refused with what to do about it.
        [Fact]
        public void StartRefusal_OnlyASlotSaveStartsARun()
        {
            Assert.Null(RunPreset.StartRefusal(Preset()));
            SavestateFile capture = Preset();
            capture.Resume = "";
            Assert.Equal(RunPreset.NoSaveRefusal, RunPreset.StartRefusal(capture));
            Assert.Equal("This spot has no slot save - Use this slot's save first.", RunPreset.NoSaveRefusal);
            Assert.NotNull(RunPreset.StartRefusal(null));
            Assert.False(RunPreset.From(capture).IsPreset);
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
    }
}
