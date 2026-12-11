using System;
using System.Collections.Generic;
using System.Text;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // Automatic problem reports (T-0549): the fingerprint, the headers, the
    // answers, the cap, the zip size limit and the held-report rules.
    public class ProblemReportTests
    {
        [Fact]
        public void TheSameProblemWithOtherNumbersHasOneFingerprint()
        {
            string a = ProblemRules.Fingerprint("Savestates: restore failed at 12.5 id=4516 0x7ff61234");
            string b = ProblemRules.Fingerprint("Savestates: restore failed at 99.1 id=7 0xABCDEF");
            Assert.Equal(a, b);
            Assert.Equal(16, a.Length);
            Assert.NotEqual(a, ProblemRules.Fingerprint("Savestates: restore worked"));
        }

        [Fact]
        public void TheMessageAndTheFirstStackFrameCount()
        {
            string a = ProblemRules.Fingerprint("boom\n  at A.B()\n  at X.Y()");
            Assert.NotEqual(a, ProblemRules.Fingerprint("boom\n  at C.D()\n  at X.Y()"));   // another first frame
            Assert.Equal(a, ProblemRules.Fingerprint("boom\n  at A.B()\n  at Z.Z()"));       // later frames do not
            Assert.NotEqual(a, ProblemRules.Fingerprint("boom"));                            // no frame at all
        }

        [Fact]
        public void PathsHandlesAndHexIdsAreTakenOut()
        {
            string a = ProblemRules.Fingerprint("Savestate: could not read C:\\Users\\ann\\cfg\\a.fosave handle #12 id deadbeef01 at /home/ann/x/y");
            string b = ProblemRules.Fingerprint("Savestate: could not read D:/Games/b/c.fosave handle #9 id 00ff11aa22 at /tmp/q/r");
            Assert.Equal(a, b);
            Assert.NotEqual(a, ProblemRules.Fingerprint("Savestate: could not write C:\\x\\y handle #12 id deadbeef01 at /a/b"));
        }

        [Fact]
        public void OneUnityErrorIsOneFingerprintWhateverTheFilterAppended()
        {
            UnityLogFilter f = new UnityLogFilter();
            string first = f.Next("Error", "d3d11: failed to create 2D texture id=4516", "", true, 0.0);
            Assert.EndsWith("(off the main thread)", first);
            // Repeats inside the window are counted, and come with the next line.
            f.Next("Error", "d3d11: failed to create 2D texture id=4517", "", false, 1.0);
            f.Next("Error", "d3d11: failed to create 2D texture id=4518", "", false, 2.0);
            string again = f.Next("Error", "d3d11: failed to create 2D texture id=4519", "", false, UnityLogFilter.RepeatSeconds + 5.0);
            Assert.Contains("more times since the last line", again);
            // Past the per-minute limit lines are held back; the tail says how many.
            UnityLogFilter g = new UnityLogFilter();
            for (int i = 0; i < UnityLogFilter.PerMinute; i++) g.Next("Error", "filler " + (char)('a' + i), "", false, 0.0);
            g.Next("Error", "late one", "", false, 1.0);
            g.Next("Error", "late two", "", false, 2.0);
            string held = g.Next("Error", "d3d11: failed to create 2D texture id=1", "", false, 70.0);
            string heldWithTail = g.Next("Error", "x", "", false, 70.0) ?? held;
            Assert.NotNull(held);

            string fp = ProblemRules.Fingerprint(first);
            Assert.Equal(fp, ProblemRules.Fingerprint(again));
            Assert.Equal(fp, ProblemRules.Fingerprint(held));
            Assert.Equal(fp, ProblemRules.Fingerprint(first + " - 3 other lines held back (over 30 a minute)"));
            Assert.Equal(fp, ProblemRules.Fingerprint(again + " - 1 other line held back (over 30 a minute)"));
            Assert.Equal(fp, ProblemRules.Fingerprint("Unity: [Error] d3d11: failed to create 2D texture id=1 - 1 more time since the last line"));
            Assert.NotNull(heldWithTail);
        }

        [Fact]
        public void PendingReportsAreCappedOldestDroppedFirst()
        {
            List<ProblemRules.PendingFile> files = new List<ProblemRules.PendingFile>();
            for (int i = 0; i < 5; i++) files.Add(new ProblemRules.PendingFile("f" + i, 10));
            Assert.Empty(ProblemRules.PendingToDrop(files, 5, 1000));
            List<string> byCount = ProblemRules.PendingToDrop(files, 3, 1000);
            Assert.Equal(new string[] { "f0", "f1" }, byCount.ToArray());
            List<string> byBytes = ProblemRules.PendingToDrop(files, 100, 25);
            Assert.Equal(new string[] { "f0", "f1", "f2" }, byBytes.ToArray());
        }

        [Fact]
        public void TheNewestPendingReportAlwaysStays()
        {
            List<ProblemRules.PendingFile> files = new List<ProblemRules.PendingFile>();
            files.Add(new ProblemRules.PendingFile("old", 5));
            files.Add(new ProblemRules.PendingFile("big", 500));
            Assert.Equal(new string[] { "old" }, ProblemRules.PendingToDrop(files, 10, 100).ToArray());
        }

        [Fact]
        public void AnErrorOfOurSourceIsAProblem()
        {
            Assert.True(ProblemRules.IsProblem("Error", "ForestOverlay", "ForestOverlay", "Awake() threw"));
            Assert.True(ProblemRules.IsProblem("Fatal", "ForestOverlay", "ForestOverlay", "x"));
            Assert.False(ProblemRules.IsProblem("Warning", "ForestOverlay", "ForestOverlay", "x failed"));
            Assert.False(ProblemRules.IsProblem("Error", "Other plugin", "ForestOverlay", "x"));
            Assert.False(ProblemRules.IsProblem("Error", "ForestOverlay", "ForestOverlay", ""));
        }

        [Theory]
        [InlineData("Savestate restore failed: boom")]
        [InlineData("Savestate: capture step 'x' failed: y")]
        [InlineData("Savestate: refused - no saved object matches this game's player ('a' b).")]
        [InlineData("AnimalKeeper: restore failed: x")]
        [InlineData("Book page restore failed: x")]
        [InlineData("Run start: loading failed - x.")]
        [InlineData("New game start: 'a' failed - x.")]
        [InlineData("Game save: slot failed - x.")]
        [InlineData("Location load failed: x")]
        [InlineData("Quick-load without the menu failed (x) - using the menu.")]
        [InlineData("Upload: a.foseg refused - HTTP 400: bad (moved to uploads/refused).")]
        [InlineData("Attempts: a-1 log refused - bad (moved to uploads/attempts/refused).")]
        [InlineData("Run timer: the results panel failed (the run is saved): x")]
        [InlineData("TitleLoad: LoadSavedLevel threw: x")]
        public void AWarningThatSaysAFeatureFailedIsAProblem(string line)
        {
            Assert.True(ProblemRules.IsProblem("Warning", "ForestOverlay", "ForestOverlay", line));
            Assert.False(ProblemRules.IsProblem("Warning", "Other", "ForestOverlay", line));
        }

        [Theory]
        [InlineData("Upload: a.foseg not sent: timed out; retry in 30 s.")]
        [InlineData("Upload: register failed: no answer.")]
        [InlineData("Upload: token refused (401); uploads paused. 2 run file(s) wait.")]
        [InlineData("Problems: a.zip not sent: timed out; retry in 30 s.")]
        [InlineData("Update: could not move x aside (y)")]
        [InlineData("Savestate: captured 12 objects")]
        [InlineData("Unity: [Log] x failed")]
        public void NetworkWarningsAndPlainLinesAreNot(string line)
        {
            Assert.False(ProblemRules.IsProblem("Warning", "ForestOverlay", "ForestOverlay", line));
        }

        [Fact]
        public void AUnityErrorLineIsAProblemEvenAsAWarning()
        {
            Assert.True(ProblemRules.IsProblem("Warning", "ForestOverlay", "ForestOverlay", "Unity: [Error] d3d11: failed"));
            Assert.True(ProblemRules.IsProblem("Warning", "ForestOverlay", "ForestOverlay", "Unity: [Exception] NullReference"));
            Assert.False(ProblemRules.IsProblem("Warning", "ForestOverlay", "ForestOverlay", "Unity: [Log] hello"));
        }

        [Fact]
        public void TheSummaryIsOneLineAtMost200AndPercentEncoded()
        {
            string s = ProblemRules.Summary("ERROR", "Savestates: restore failed: " + new string('x', 400) + "\nsecond line");
            Assert.True(s.Length <= ProblemRules.MaxSummary);
            Assert.DoesNotContain("\n", s);
            Assert.Equal("ERROR%20a%3Ab%C3%A9", ProblemRules.EncodeSummary("ERROR a:bé"));
        }

        [Fact]
        public void TheHeadersCarryEverythingTheSiteReads()
        {
            string[] h = ProblemRules.UploadHeaders("i-abc", "ft_tok", "00ff", 7, "ERROR x y", "0.24.9");
            Dictionary<string, string> d = new Dictionary<string, string>();
            for (int i = 0; i < h.Length; i += 2) d[h[i]] = h[i + 1];
            Assert.Equal("i-abc", d["X-Install-Id"]);
            Assert.Equal("ft_tok", d["X-Runner-Token"]);
            Assert.Equal("00ff", d["X-Problem-Fingerprint"]);
            Assert.Equal("7", d["X-Problem-Count"]);
            Assert.Equal("ERROR%20x%20y", d["X-Problem-Summary"]);
            Assert.Equal("0.24.9", d["X-Plugin-Version"]);
        }

        [Fact]
        public void NoRunnerTokenNoHeader()
        {
            string[] h = ProblemRules.UploadHeaders("i-abc", "", "00ff", 1, "x", "1");
            Assert.DoesNotContain("X-Runner-Token", h);
        }

        [Fact]
        public void TheSitesAnswersAreSorted()
        {
            Assert.Equal(ProblemOutcome.Sent, ProblemRules.Classify(200));
            Assert.Equal(ProblemOutcome.Refused, ProblemRules.Classify(400));
            Assert.Equal(ProblemOutcome.Refused, ProblemRules.Classify(413));
            Assert.Equal(ProblemOutcome.RetryLater, ProblemRules.Classify(429));
            Assert.Equal(ProblemOutcome.RetryLater, ProblemRules.Classify(503));
            Assert.Equal(ProblemOutcome.RetryLater, ProblemRules.Classify(0));
        }

        [Fact]
        public void TheSiteTokenIsNeverInTheReportConfig()
        {
            string cfg = "[Site]\r\nUrl = https://x\r\nToken = ft_secret\r\nTokenOther = keep\r\n";
            string r = ProblemRules.RedactConfig(cfg);
            Assert.DoesNotContain("ft_secret", r);
            Assert.Contains("Token = <removed>", r);
            Assert.Contains("TokenOther = keep", r);
            Assert.Contains("Url = https://x", r);
        }

        private static ZipItem Log(string name, int bytes)
        {
            byte[] data = new byte[bytes];
            for (int i = 0; i < bytes; i++) data[i] = (byte)(i % 31 == 0 ? '\n' : 'a');
            data[bytes - 1] = (byte)'Z';
            return new ZipItem(name, data, true);
        }

        [Fact]
        public void TheZipIsCutToTheCapFromTheStartOfTheBiggestLog()
        {
            List<ZipItem> items = new List<ZipItem>();
            items.Add(new ZipItem("report.txt", Encoding.UTF8.GetBytes("hello"), false));
            items.Add(Log("logs/a.log", 6 * 1024 * 1024));
            items.Add(Log("logs/b.log", 5 * 1024 * 1024));
            items.Add(Log("logs/small.log", 10000));
            Assert.True(ProblemRules.Fit(items, ProblemRules.ZipCapBytes));
            Assert.True(ProblemRules.Total(items) <= ProblemRules.ZipCapBytes);
            // The tail is kept, the small log and the report are untouched.
            Assert.Equal((byte)'Z', items[1].Data[items[1].Data.Length - 1]);
            Assert.Equal(10000, items[3].Data.Length);
            Assert.Equal(5, items[0].Data.Length);
            Assert.StartsWith("[... trimmed", Encoding.UTF8.GetString(items[1].Data, 0, 12));
        }

        [Fact]
        public void AZipThatCannotBeCutSaysSo()
        {
            List<ZipItem> items = new List<ZipItem>();
            items.Add(new ZipItem("savestate", new byte[9 * 1024 * 1024], false));
            Assert.False(ProblemRules.Fit(items, ProblemRules.ZipCapBytes));
        }

        [Fact]
        public void ASmallZipIsLeftAlone()
        {
            List<ZipItem> items = new List<ZipItem>();
            items.Add(Log("logs/a.log", 50000));
            Assert.True(ProblemRules.Fit(items, ProblemRules.ZipCapBytes));
            Assert.Equal(50000, items[0].Data.Length);
        }

        [Fact]
        public void TheLedgerCountsEveryTimeAndAllowsThreeReports()
        {
            ProblemLedger l = new ProblemLedger();
            DateTime now = new DateTime(2026, 12, 11, 12, 0, 0);
            for (int i = 0; i < 5; i++)
            {
                l.Seen("aa", "ERROR x", now);
                if (l.CanMake("aa")) l.Made("aa");
            }
            Assert.Equal(5, l.SeenCount("aa"));
            Assert.Equal(3, l.MadeCount("aa"));
            Assert.False(l.CanMake("aa"));
            Assert.True(l.CanMake("bb"));
        }

        [Fact]
        public void TheLedgerSurvivesTheFile()
        {
            ProblemLedger l = new ProblemLedger();
            l.Seen("aa", "ERROR a | pipe", new DateTime(2026, 12, 1));
            l.Seen("aa", "ERROR a | pipe", new DateTime(2026, 12, 2));
            l.Made("aa");
            ProblemLedger back = ProblemLedger.Parse(l.Write());
            Assert.Equal(2, back.SeenCount("aa"));
            Assert.Equal(1, back.MadeCount("aa"));
            Assert.Contains("ERROR a | pipe", back.Write());
        }

        [Fact]
        public void ABrokenLedgerFileIsSkippedLineByLine()
        {
            ProblemLedger l = ProblemLedger.Parse("garbage\nok|2|1|2026-12-01|x\n||||\nbad|a|b|c|d\n");
            Assert.Equal(1, l.Rows);
            Assert.Equal(2, l.SeenCount("ok"));
        }

        [Fact]
        public void TheMetaFileSurvivesItsText()
        {
            ProblemMeta m = new ProblemMeta();
            m.Fingerprint = "00ff00ff00ff00ff";
            m.Summary = "ERROR x";
            m.Count = 4;
            m.Version = "0.24.9";
            m.CreatedUtc = new DateTime(2026, 12, 11, 8, 30, 5);
            ProblemMeta b = ProblemMeta.Parse(m.Write(), "f.zip");
            Assert.Equal("00ff00ff00ff00ff", b.Fingerprint);
            Assert.Equal("ERROR x", b.Summary);
            Assert.Equal(4, b.Count);
            Assert.Equal("0.24.9", b.Version);
            Assert.Equal(m.CreatedUtc, b.CreatedUtc);
            Assert.Equal("f.zip", b.File);
        }

        [Fact]
        public void AMissingMetaIsNotAnError()
        {
            ProblemMeta b = ProblemMeta.Parse(null, "f.zip");
            Assert.Equal("", b.Fingerprint);
            Assert.Equal(1, b.Count);
        }

        private static ProblemMeta Held(string file, string fp, DateTime created)
        {
            ProblemMeta m = new ProblemMeta();
            m.File = file; m.Fingerprint = fp; m.Summary = "ERROR " + fp; m.CreatedUtc = created;
            return m;
        }

        [Fact]
        public void HeldReportsOlderThanThirtyDaysGo()
        {
            DateTime now = new DateTime(2026, 12, 11);
            List<ProblemMeta> held = new List<ProblemMeta>();
            held.Add(Held("old", "a", now.AddDays(-31)));
            held.Add(Held("new", "b", now.AddDays(-1)));
            List<string> del = ProblemRules.HeldToDelete(held, now);
            Assert.Equal(new string[] { "old" }, del.ToArray());
        }

        [Fact]
        public void HeldReportsKeepThreePerProblemTheNewest()
        {
            DateTime now = new DateTime(2026, 12, 11);
            List<ProblemMeta> held = new List<ProblemMeta>();
            for (int i = 0; i < 5; i++) held.Add(Held("f" + i, "a", now.AddHours(-10 + i)));
            List<string> del = ProblemRules.HeldToDelete(held, now);
            Assert.Equal(2, del.Count);
            Assert.Contains("f0", del);
            Assert.Contains("f1", del);
        }

        [Fact]
        public void HeldReportsAreAtMostTwentyOldestDroppedFirst()
        {
            DateTime now = new DateTime(2026, 12, 11);
            List<ProblemMeta> held = new List<ProblemMeta>();
            for (int i = 0; i < 25; i++) held.Add(Held("f" + i, "p" + i, now.AddHours(-30 + i)));
            List<string> del = ProblemRules.HeldToDelete(held, now);
            Assert.Equal(5, del.Count);
            for (int i = 0; i < 5; i++) Assert.Contains("f" + i, del);
        }

        [Fact]
        public void HeldProblemsAreNamedInRunnerWords()
        {
            Assert.Equal("The tool crashed last time", ProblemRules.PlainWords("CRASH native crash EXCEPTION_X"));
            Assert.Equal("A tool error: Savestates: restore failed", ProblemRules.PlainWords("ERROR Savestates: restore failed"));
            Assert.Equal("A tool error: d3d11 failed", ProblemRules.PlainWords("UNITY Unity: [Error] d3d11 failed"));
            Assert.Equal("1 problem report", ProblemRules.Plural(1, "problem report"));
            Assert.Equal("2 problem reports", ProblemRules.Plural(2, "problem report"));
        }

        [Fact]
        public void TheOfferGroupsByProblemAndCounts()
        {
            DateTime now = new DateTime(2026, 12, 11);
            List<ProblemMeta> held = new List<ProblemMeta>();
            held.Add(Held("1", "a", now));
            held.Add(Held("2", "a", now));
            held.Add(Held("3", "b", now));
            held.Add(Held("4", "c", now));
            List<string> lines = ProblemRules.OfferLines(held, 2);
            Assert.Equal(3, lines.Count);
            Assert.Equal("A tool error: a (2 times)", lines[0]);
            Assert.Equal("A tool error: b", lines[1]);
            Assert.Equal("and 1 more", lines[2]);
        }
    }
}
