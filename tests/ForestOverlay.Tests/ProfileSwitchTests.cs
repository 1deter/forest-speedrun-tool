using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The run tool / practice tool switch (T-0562).
    public class ProfileSwitchTests
    {
        [Fact]
        public void DownloadOnlyWhenTheFileIsMissingOrAnotherVersion()
        {
            Assert.True(ProfileSwitch.NeedsDownload(PackState.NotInstalled, false));
            Assert.True(ProfileSwitch.NeedsDownload(PackState.OtherVersion, false));
            Assert.True(ProfileSwitch.NeedsDownload(PackState.RaceProfile, false));
            Assert.False(ProfileSwitch.NeedsDownload(PackState.RaceProfile, true));
            Assert.False(ProfileSwitch.NeedsDownload(PackState.Loaded, true));
            Assert.False(ProfileSwitch.NeedsDownload(PackState.OtherBuild, false));
        }

        [Fact]
        public void ConfirmSaysARunEnds()
        {
            Assert.Contains("run in progress ends", ProfileSwitch.ConfirmText(true, false, true));
            Assert.DoesNotContain("run in progress", ProfileSwitch.ConfirmText(true, false, false));
            Assert.Contains("downloading", ProfileSwitch.ConfirmText(false, true, false));
            Assert.DoesNotContain("downloading", ProfileSwitch.ConfirmText(true, true, false));
        }

        [Fact]
        public void ButtonNamesTheOtherTool()
        {
            Assert.Equal("Switch to the run tool", ProfileSwitch.ButtonText(false, false));
            Assert.Equal("Get the practice tool", ProfileSwitch.ButtonText(true, true));
            Assert.Equal("Switch to the practice tool", ProfileSwitch.ButtonText(true, false));
        }

        [Fact]
        public void RelaunchWaitsForTheProcessThenSteamThenTheExe()
        {
            string a = ProfileSwitch.RelaunchScript(4321, @"C:\Games\The Forest\TheForest.exe");
            Assert.Contains("PID eq 4321", a);
            Assert.True(a.IndexOf("steam://rungameid/242760") > a.IndexOf(":go"));
            Assert.True(a.IndexOf("TheForest.exe\"") > a.IndexOf("steam://"));
            Assert.Contains(@"cd /d ""C:\Games\The Forest""", a);
        }
    }
}
