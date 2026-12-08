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
