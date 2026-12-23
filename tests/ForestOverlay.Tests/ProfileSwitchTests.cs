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
        public void TheBoxSaysWhatHappens()
        {
            Assert.Equal("Switch to the practice tool", ProfileSwitch.BoxTitle(false));
            Assert.Equal("Switch to the run tool", ProfileSwitch.BoxTitle(true));
            Assert.Equal("DOWNLOAD AND RESTART", ProfileSwitch.BoxGo(false, true));
            Assert.Equal("RESTART", ProfileSwitch.BoxGo(true, true));
            Assert.Equal("RESTART", ProfileSwitch.BoxGo(false, false));
            Assert.Contains("No official runs", ProfileSwitch.BoxLines(false));
            Assert.DoesNotContain("official", ProfileSwitch.BoxLines(true));
        }

        [Fact]
        public void ThePracticeProfileWithoutItsFileIsTheRunTool()
        {
            Assert.True(ProfileSwitch.RunToolRunning(true, false));
            Assert.True(ProfileSwitch.RunToolRunning(false, false));   // Practice profile, file missing / refused
            Assert.False(ProfileSwitch.RunToolRunning(false, true));
        }

        [Theory]
        [InlineData(false, PackState.Loaded, true, SwitchOffer.ToRun)]
        [InlineData(false, PackState.NotInstalled, true, SwitchOffer.GetPractice)]   // Practice profile, no file
        [InlineData(false, PackState.OtherVersion, false, SwitchOffer.GetPractice)]
        [InlineData(false, PackState.Failed, true, SwitchOffer.None)]                 // there, did not load: show why
        [InlineData(false, PackState.OtherBuild, true, SwitchOffer.None)]
        [InlineData(true, PackState.RaceProfile, true, SwitchOffer.ToPractice)]
        [InlineData(true, PackState.RaceProfile, false, SwitchOffer.GetPractice)]
        [InlineData(true, PackState.NotInstalled, true, SwitchOffer.GetPractice)]
        [InlineData(true, PackState.Failed, true, SwitchOffer.None)]
        public void TheTabOffersWhatARestartCanDo(bool raceProfile, PackState state, bool sameVersion, SwitchOffer offer)
        {
            Assert.Equal(offer, ProfileSwitch.Offer(raceProfile, state, sameVersion));
        }

        [Fact]
        public void ANotLoadedFileSaysWhy()
        {
            Assert.Contains("the practice file is Dev, the run file Release", ProfileSwitch.NotLoadedText("the practice file is Dev, the run file Release"));
            Assert.Contains("no reason given", ProfileSwitch.NotLoadedText(null));
        }

        [Fact]
        public void RelaunchWaitsForTheProcessThenSteamThenTheExe()
        {
            string a = ProfileSwitch.RelaunchScript(4321, @"C:\Games\The Forest\TheForest.exe");
            Assert.Contains("PID eq 4321", a);
            // Steam is asked only after the game is gone and Steam no longer marks it running.
            Assert.True(a.IndexOf("steam://rungameid/242760") > a.IndexOf(":gone"));
            Assert.True(a.IndexOf("steam://rungameid/242760") > a.IndexOf(@"HKCU\Software\Valve\Steam\Apps\242760"));
            Assert.True(a.IndexOf("IMAGENAME eq TheForest.exe", a.IndexOf(":up\r\n")) > a.IndexOf("steam://"));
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

        [Fact]
        public void HiddenScriptDropsTheMinimizedReopen()
        {
            string hidden = ProfileSwitch.RelaunchScript(1, @"C:\TheForest.exe", true);
            string shown = ProfileSwitch.RelaunchScript(1, @"C:\TheForest.exe");
            Assert.DoesNotContain("/min", hidden);
            Assert.Contains("/min", shown);
            Assert.Contains("PID eq 1", hidden);
        }

        [Fact]
        public void VbsRunsTheCmdWithWindowStyleZeroAndDeletesItself()
        {
            string v = ProfileSwitch.RelaunchVbs(@"C:\Users\Ana Müller\AppData\Local\Temp\ForestOverlay-relaunch.cmd");
            Assert.Contains("Run \"\"\"C:\\Users\\Ana Müller\\AppData\\Local\\Temp\\ForestOverlay-relaunch.cmd\"\"\", 0, False", v);
            Assert.Contains("DeleteFile WScript.ScriptFullName", v);
            Assert.Equal(v.Split('\n').Length, v.Split(new[] { "\r\n" }, System.StringSplitOptions.None).Length);
        }

        [Fact]
        public void VbsIsWrittenAsUtf16LittleEndianWithABom()
        {
            byte[] b = ProfileSwitch.VbsBytes("Aü");
            Assert.Equal(new byte[] { 0xFF, 0xFE, 0x41, 0x00, 0xFC, 0x00 }, b);
            Assert.Equal(new byte[] { 0xFF, 0xFE }, ProfileSwitch.VbsBytes(null));
        }

        [Fact]
        public void RouteLineSaysWhichRoute()
        {
            Assert.Contains("hidden through wscript", ProfileSwitch.RelaunchRouteLine(true, null));
            Assert.Contains(".cmd through explorer", ProfileSwitch.RelaunchRouteLine(false, null));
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

        [Fact]
        public void VbsRoute_OnlyWhenVeryLikelyToRun()
        {
            string ok = "\"C:\\Windows\\System32\\WScript.exe\" \"%1\" %*";
            Assert.Null(ProfileSwitch.VbsRouteSkipReason(true, true, null, null, ok));
            Assert.Null(ProfileSwitch.VbsRouteSkipReason(true, true, 1, 1, "cscript.exe //nologo %1"));
            Assert.NotNull(ProfileSwitch.VbsRouteSkipReason(false, true, null, null, ok));
            Assert.NotNull(ProfileSwitch.VbsRouteSkipReason(true, true, 0, null, ok));
            Assert.NotNull(ProfileSwitch.VbsRouteSkipReason(true, true, null, 0, ok));
            Assert.NotNull(ProfileSwitch.VbsRouteSkipReason(true, true, null, null, null));
            Assert.NotNull(ProfileSwitch.VbsRouteSkipReason(true, true, null, null, "notepad.exe %1"));
            Assert.NotNull(ProfileSwitch.VbsRouteSkipReason(true, false, null, null, ok));
            Assert.Contains("VBScript", ProfileSwitch.VbsRouteSkipReason(true, false, null, null, ok));
            Assert.Contains("turned off", ProfileSwitch.RelaunchRouteLine(false, "Windows Script Host is turned off"));
        }

        [Fact]
        public void TheSwitchBoxIsTheMocksWidthAndPlace()
        {
            // T-0907: docs/mocks/T-0712-updates.html .box measured at 1920 x 1080: 640 px wide, top 400 px
            Assert.Equal(640f / MenuFrame.PxPerUnit, SwitchBox.WidthUnits, 3);
            float bodyTop = MenuFrame.BodyPlain;
            float top = SwitchBox.Top(560f, 120f, bodyTop);
            Assert.Equal(400f, (top + MenuFrame.ContentTop + bodyTop) * MenuFrame.PxPerUnit, 2);
            // an area too short for it: centred instead, never above the area
            Assert.Equal(0f, SwitchBox.Top(100f, 120f, bodyTop));
        }
    }
}
