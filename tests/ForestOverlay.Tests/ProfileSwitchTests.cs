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
        public void ThePracticeProfileWithoutItsFileIsTheRunTool()
        {
            Assert.True(ProfileSwitch.RunToolRunning(true, false));
            Assert.True(ProfileSwitch.RunToolRunning(false, false));   // Practice profile, file missing / refused
            Assert.False(ProfileSwitch.RunToolRunning(false, true));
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
            // Steam is asked only after the game is gone and Steam no longer marks it running.
            Assert.True(a.IndexOf("steam://rungameid/242760") > a.IndexOf(":gone"));
            Assert.True(a.IndexOf("steam://rungameid/242760") > a.IndexOf(@"HKCU\Software\Valve\Steam\Apps\242760"));
            Assert.True(a.IndexOf("IMAGENAME eq TheForest.exe") > a.IndexOf("steam://"));
            Assert.Contains(@"cd /d ""C:\Games\The Forest""", a);
            Assert.Contains(@"start """" ""C:\Games\The Forest\TheForest.exe""", a);
        }

        [Fact]
        public void RelaunchTurnsTheLoaderBackOnAndIsPlainCmdText()
        {
            string a = ProfileSwitch.RelaunchScript(1, @"C:\TheForest.exe");
            // The game's environment holds DOORSTOP_DISABLE=TRUE: a child started with it has no BepInEx.
            Assert.True(a.IndexOf("set DOORSTOP_DISABLE=\r\n") > 0 && a.IndexOf("set DOORSTOP_DISABLE=") < a.IndexOf("start \"\" steam://"));
            Assert.StartsWith("@echo off\r\nchcp 65001 >nul\r\n", a);
            // CRLF on every OS (cmd's goto misreads LF-only files).
            Assert.Equal(a.Split('\n').Length, a.Split(new[] { "\r\n" }, System.StringSplitOptions.None).Length);
            Assert.Contains(@"cd /d ""C:\""", a);
        }

        [Theory]
        [InlineData(@"C:\Games\The Forest\TheForest.exe", @"C:\Games\The Forest", "TheForest.exe")]
        [InlineData(@"D:/Steam/The Forest/TheForest.exe", @"D:/Steam/The Forest", "TheForest.exe")]
        [InlineData(@"C:\TheForest.exe", @"C:\", "TheForest.exe")]
        [InlineData("TheForest.exe", "", "TheForest.exe")]
        [InlineData(null, "", "")]
        public void SplitsAWindowsPathOnAnyOs(string path, string dir, string name)
        {
            string d, n;
            ProfileSwitch.SplitWindowsPath(path, out d, out n);
            Assert.Equal(dir, d);
            Assert.Equal(name, n);
        }
    }
}
