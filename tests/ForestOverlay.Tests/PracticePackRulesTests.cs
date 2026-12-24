using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The practice file (T-0474): when the run file loads it, what the run
    // report says, the startup line.
    // ------------------------------------------------------------------
    public class PracticePackRulesTests
    {
        private static readonly Version V = new Version(0, 24, 440, 0);

        [Fact]
        public void NoFileIsNotInstalled()
        {
            Assert.Equal(PackState.NotInstalled, PracticePackRules.Decide(false, null, V, false));
            Assert.Equal(PackState.NotInstalled, PracticePackRules.Decide(false, null, V, true));
        }

        /// An official run is made with the run file alone, so what records the runner is in it
        /// (T-1079); what shows a replay, and writes to the game for it, is not.
        [Fact]
        public void TheRunFileRecordsTheRunnerAndShowsNothing()
        {
            string root = AppContext.BaseDirectory;
            while (root != null && !System.IO.File.Exists(System.IO.Path.Combine(root, "practice", "Sources.props"))) root = System.IO.Path.GetDirectoryName(root);
            Assert.NotNull(root);
            string practice = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "practice", "Sources.props"));
            foreach (string name in new[] { "RunnerReader", "AnimReader", "HeldFx", "BodyLook", "HeldUpgrades", "HeldView", "ScreenFx", "ActionRecorder", "EventMarker", "BuildWatch", "BuildingPieceReader" })
                Assert.DoesNotContain("src/Game/" + name + ".cs", practice);
            foreach (string name in new[] { "ScreenFxShow", "ArmsReplica", "HeldFxCopy", "BodyLookCopy", "HeldUpgradesCopy", "HeldViewCopy", "HeldSound", "PieceMeshes", "ReplayBuildings" })
                Assert.Contains("src/Game/" + name + ".cs", practice);
            string sets = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "src", "Modules", "RunTimerModule.Runner.cs"));
            foreach (string source in new[] { "LookSource = ", "ScreenSource = ", "AnimSource = ", "InputNames = ", "InputSource = ", "QuickSlotSource = " }) Assert.Contains("Run.Recorder." + source, sets);
            // A mark or a building kept by both would stand twice in a run (T-1690, T-2328).
            foreach (string file in System.IO.Directory.GetFiles(System.IO.Path.Combine(root, "src", "Modules"), "PracticeRunModule*.cs"))
            {
                string text = System.IO.File.ReadAllText(file);
                foreach (string twice in new[] { "Recorder.RecordEvent(", "Recorder.RecordBuilding(", "Recorder.InputSource", "Recorder.QuickSlotSource", "new EventMarker(_timer" }) Assert.DoesNotContain(twice, text);
            }
        }

        [Fact]
        public void RaceProfileNeverLoadsIt()
        {
            Assert.Equal(PackState.RaceProfile, PracticePackRules.Decide(true, V, V, true));
        }

        [Fact]
        public void OnlyTheSameVersionLoads()
        {
            Assert.Equal(PackState.Loaded, PracticePackRules.Decide(true, new Version(0, 24, 440, 0), V, false));
            Assert.Equal(PackState.OtherVersion, PracticePackRules.Decide(true, new Version(0, 24, 439, 0), V, false));
            Assert.Equal(PackState.OtherVersion, PracticePackRules.Decide(true, null, V, false));
        }

        [Fact]
        public void BuildsMustMatch()
        {
            Assert.True(PracticePackRules.SameBuild("Release", "Release"));
            Assert.True(PracticePackRules.SameBuild("dev", "Dev"));
            Assert.False(PracticePackRules.SameBuild("Dev", "Release"));
            Assert.False(PracticePackRules.SameBuild(null, "Release"));
        }

        [Fact]
        public void ReportWordsHaveThreeStates()
        {
            Assert.Equal("not installed", PracticePackRules.ReportWords(PackState.NotInstalled));
            Assert.Equal("installed, not loaded", PracticePackRules.ReportWords(PackState.RaceProfile));
            Assert.Equal("installed, not loaded", PracticePackRules.ReportWords(PackState.OtherVersion));
            Assert.Equal("installed, not loaded", PracticePackRules.ReportWords(PackState.OtherBuild));
            Assert.Equal("installed, not loaded", PracticePackRules.ReportWords(PackState.Failed));
            Assert.Equal("loaded", PracticePackRules.ReportWords(PackState.Loaded));
        }

        [Fact]
        public void LogLinesStartWithThePrefix()
        {
            foreach (PackState s in Enum.GetValues(typeof(PackState)))
                Assert.StartsWith("Practice pack: ", PracticePackRules.LogLine(s, V, V, 11, null));
            Assert.Equal("Practice pack: loaded (ForestOverlay.Practice.dll v0.24.440, 11 modules).",
                         PracticePackRules.LogLine(PackState.Loaded, V, V, 11, null));
            Assert.Contains("v0.24.439, the run file v0.24.440",
                            PracticePackRules.LogLine(PackState.OtherVersion, new Version(0, 24, 439, 0), V, 0, null));
        }

        [Fact]
        public void FetchedOnceWhenAnInstallUpdatesFromOneFile()
        {
            Assert.True(PracticePackRules.ShouldFetch(PackState.NotInstalled, false, true));
            Assert.False(PracticePackRules.ShouldFetch(PackState.NotInstalled, false, false));   // removed by the runner, or a new run-file install
            Assert.False(PracticePackRules.ShouldFetch(PackState.NotInstalled, true, true));    // Race profile
        }

        [Fact]
        public void CatchUpIsSettledWithoutADownloadOnlyWhenNothingIsMissing()
        {
            Assert.True(PracticePackRules.CatchUpSettled(PackState.NotInstalled, false));    // a new install: nothing to catch up
            Assert.True(PracticePackRules.CatchUpSettled(PackState.Loaded, true));
            Assert.True(PracticePackRules.CatchUpSettled(PackState.RaceProfile, true));
            Assert.True(PracticePackRules.CatchUpSettled(PackState.OtherVersion, true));
            Assert.True(PracticePackRules.CatchUpSettled(PackState.OtherBuild, true));
            Assert.True(PracticePackRules.CatchUpSettled(PackState.Failed, true));
            // An install updating from one file with none beside it: settled
            // only by a download that succeeded, never up front.
            Assert.False(PracticePackRules.CatchUpSettled(PackState.NotInstalled, true));
        }

        [Fact]
        public void ASkippedCatchUpIsDueAgainNextLaunch()
        {
            // Launch 1: network checks off (or Race) - not settled, so the flag stays unset ...
            bool flag = PracticePackRules.CatchUpSettled(PackState.NotInstalled, true);
            Assert.False(flag);
            // ... and launch 2 (Practice profile, network on) still fetches.
            Assert.True(PracticePackRules.ShouldFetch(PackState.NotInstalled, false, !flag));
        }

        [Fact]
        public void AnotherVersionIsReplacedOutsideRace()
        {
            Assert.True(PracticePackRules.ShouldFetch(PackState.OtherVersion, false, false));
            Assert.False(PracticePackRules.ShouldFetch(PackState.OtherVersion, true, false));
            Assert.False(PracticePackRules.ShouldFetch(PackState.Loaded, false, true));
            Assert.False(PracticePackRules.ShouldFetch(PackState.OtherBuild, false, true));
            Assert.False(PracticePackRules.ShouldFetch(PackState.RaceProfile, false, true));
        }

        // ---- the run report's line ----

        private static RunReport Report(string pack)
        {
            RunReport r = new RunReport();
            r.Attempt = 1;
            r.GameHash = RunReport.KnownGameHashes[0];
            r.PracticePack = pack;
            return r;
        }

        [Theory]
        [InlineData("not installed", "OK  Practice pack: not installed.")]
        [InlineData("installed, not loaded", "OK  Practice pack: installed, not loaded.")]
        public void ReportFindingsLine(string pack, string line)
        {
            RunReport r = Report(pack);
            Assert.Contains(line, r.Findings());
            Assert.True(r.Clean);
        }

        [Fact]
        public void ReportRoundTripsTheKey()
        {
            RunReport r = Report(RunReport.PackNotLoaded);
            string text = r.Format();
            Assert.Contains("practicepack = installed, not loaded\n", text);
            RunReport back = RunReport.Parse(text);
            Assert.Equal(RunReport.PackNotLoaded, back.PracticePack);
        }

        [Fact]
        public void OldReportWithoutTheKeyParsesAsEmpty()
        {
            RunReport r = Report("");
            string text = r.Format();
            Assert.DoesNotContain("practicepack", text);
            Assert.Equal("", RunReport.Parse(text).PracticePack);
            List<string> f = r.Findings();
            foreach (string line in f) Assert.DoesNotContain("Practice pack", line);
        }
    }
}
