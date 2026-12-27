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

        // T-2616: the game's own line when Steam cannot be reached.
        private const string NoSteam = "Unity: [Error] [Steamworks.NET] SteamAPI_Init() failed. Refer to Valve's documentation";

        [Theory]
        [InlineData(NoSteam, false)]
        [InlineData("Unity: [Error] [Steamworks.NET] SteamAPI_Init() failed - 3 more times since the last line", false)]
        [InlineData("Unity: [Exception] InvalidOperationException: Steamworks is not initialized.", true)]
        [InlineData("Unity: [Error] [Steamworks.NET] Packsize Test returned false", true)]
        [InlineData("Unity: [Error] something else, then [Steamworks.NET] SteamAPI_Init() failed", true)]
        public void OnlySteamNotReachedIsNoProblem(string line, bool problem)
        {
            Assert.Equal(problem, ProblemRules.IsProblem("Warning", "ForestOverlay", "ForestOverlay", line));
        }

        [Fact]
        public void HeldReportsOfSteamNotReachedAreDropped()
        {
            DateTime now = new DateTime(2026, 12, 27);
            List<ProblemMeta> held = new List<ProblemMeta> { Held("steam", "a", now), Held("other", "b", now), Held("both", "a", now), Held("bare", "c", now) };
            held[0].Summary = ProblemRules.Summary("UNITY", NoSteam);
            held[1].Summary = "UNITY Unity: [Error] d3d11: failed";
            held[2].Problems.Add(new ProblemEntry("a", 1, held[0].Summary));
            held[2].Problems.Add(new ProblemEntry("b", 1, held[1].Summary));
            Assert.Equal(new string[] { "steam" }, ProblemRules.HeldOnlySteamUnreachable(held).ToArray());
            Assert.Empty(ProblemRules.HeldToDelete(held, now));   // age and number alone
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

        private static ProblemItem Item(string fp, string summary)
        {
            ProblemItem p = new ProblemItem();
            p.Fingerprint = fp; p.Summary = summary; p.Count = 2; p.Level = "ERROR"; p.Text = summary;
            p.Report = Encoding.UTF8.GetBytes("report of " + fp + "\nsecond line");
            return p;
        }

        [Fact]
        public void TheFirstProblemOpensABundleDueTenMinutesLater()
        {
            ProblemBundle b = new ProblemBundle();
            Assert.False(b.Open);
            Assert.False(b.Due(1000, false));
            Assert.True(b.Add(Item("aa", "ERROR a"), 100.0));
            Assert.True(b.Open);
            Assert.False(b.Due(100.0 + 599.0, false));
            Assert.True(b.Due(100.0 + 600.0, false));
            Assert.Equal(300.0, b.DueIn(100.0 + 300.0), 3);
        }

        [Fact]
        public void TheGameClosingMakesTheBundleDueAtOnceButAnEmptyOneNever()
        {
            ProblemBundle b = new ProblemBundle();
            Assert.False(b.Due(5, true));
            b.Add(Item("aa", "ERROR a"), 0.0);
            Assert.True(b.Due(1.0, true));
        }

        [Fact]
        public void ASecondLineOfTheSameProblemIsNotAddedTwice()
        {
            ProblemBundle b = new ProblemBundle();
            Assert.True(b.Add(Item("aa", "ERROR a"), 0.0));
            Assert.False(b.Add(Item("aa", "ERROR a"), 1.0));
            Assert.Single(b.Problems);
            Assert.Equal(0.0, b.OpenedAt);   // the clock is the first problem's
        }

        [Fact]
        public void ABundleOfThirtyProblemsIsFullAndDueAtOnce()
        {
            ProblemBundle b = new ProblemBundle();
            for (int i = 0; i < ProblemBundle.MaxProblems; i++) Assert.True(b.Add(Item("p" + i, "ERROR " + i), 0.0));
            Assert.True(b.Full);
            Assert.True(b.Due(1.0, false));
            Assert.False(b.Add(Item("extra", "ERROR x"), 1.0));
        }

        [Fact]
        public void TheOpenBundleSurvivesItsFile()
        {
            ProblemBundle b = new ProblemBundle();
            b.Add(Item("aa", "ERROR a"), 0.0);
            ProblemItem crash = Item("bb", "CRASH native crash");
            crash.CrashDir = "C:\\Game\\2026-12-11_101010";
            b.Add(crash, 0.0);
            ProblemBundle back = ProblemBundle.Parse(b.Write());
            Assert.Equal(2, back.Problems.Count);
            Assert.Equal("ERROR a", back.Problems[0].Summary);
            Assert.Equal(2, back.Problems[0].Count);
            Assert.Equal("report of aa\nsecond line", Encoding.UTF8.GetString(back.Problems[0].Report));
            Assert.Equal("C:\\Game\\2026-12-11_101010", back.Problems[1].CrashDir);
            Assert.Null(back.Problems[0].CrashDir);
            Assert.Empty(ProblemBundle.Parse("garbage\n\t\t\n").Problems);
        }

        [Fact]
        public void TheProblemsHeaderListsEachProblemEncoded()
        {
            List<ProblemEntry> list = new List<ProblemEntry>();
            list.Add(new ProblemEntry("aa11", 3, "ERROR a b"));
            list.Add(new ProblemEntry("bb22", 1, "CRASH \u00e9"));
            string v = ProblemRules.BundleHeader(list);
            Assert.DoesNotContain("\n", v);
            Assert.DoesNotContain("\t", v);
            Assert.Equal("aa11%093%09ERROR%20a%20b%0Abb22%091%09CRASH%20%C3%A9", v);
        }

        [Fact]
        public void TheUploadCarriesBothTheBundleAndTheFirstProblem()
        {
            List<ProblemEntry> list = new List<ProblemEntry>();
            list.Add(new ProblemEntry("aa11", 3, "ERROR a"));
            list.Add(new ProblemEntry("bb22", 1, "ERROR b"));
            string[] h = ProblemRules.UploadHeaders("i-1", "", list, "0.24.9");
            Dictionary<string, string> d = new Dictionary<string, string>();
            for (int i = 0; i < h.Length; i += 2) d[h[i]] = h[i + 1];
            Assert.Equal("aa11", d["X-Problem-Fingerprint"]);
            Assert.Equal("3", d["X-Problem-Count"]);
            Assert.Equal("ERROR%20a", d["X-Problem-Summary"]);
            Assert.Equal("aa11%093%09ERROR%20a%0Abb22%091%09ERROR%20b", d["X-Problems"]);
            Assert.False(d.ContainsKey("X-Runner-Token"));
        }

        [Fact]
        public void TheProblemsHeaderStaysUnderSevenKilobytes()
        {
            List<ProblemEntry> list = new List<ProblemEntry>();
            for (int i = 0; i < 30; i++) list.Add(new ProblemEntry(new string('a', 16), 5, new string('\u00e9', 200)));
            string v = ProblemRules.BundleHeader(list);
            Assert.True(v.Length <= ProblemRules.HeaderMaxBytes);
            Assert.Contains("%0A", v);
            // The summaries are cut to 100 characters; whole lines go from the end.
            string firstLine = v.Split(new string[] { "%0A" }, StringSplitOptions.None)[0];
            Assert.True(firstLine.Length < 16 + 9 + 100 * 6 + 1);
            // Never more than 30 lines, never fewer than one.
            List<ProblemEntry> many = new List<ProblemEntry>();
            for (int i = 0; i < 45; i++) many.Add(new ProblemEntry("f" + i, 1, "ERROR " + i));
            Assert.Equal(30, ProblemRules.BundleHeader(many).Split(new string[] { "%0A" }, StringSplitOptions.None).Length);
        }

        [Fact]
        public void ABundleMetaKeepsEveryProblemAndTheOldOnesStillRead()
        {
            ProblemMeta m = new ProblemMeta();
            m.Version = "0.24.9"; m.CreatedUtc = new DateTime(2026, 12, 11, 8, 0, 0);
            m.Problems.Add(new ProblemEntry("aa", 3, "ERROR a"));
            m.Problems.Add(new ProblemEntry("bb", 1, "ERROR b | c"));
            ProblemMeta back = ProblemMeta.Parse(m.Write(), "f.zip");
            Assert.Equal(2, back.Entries().Count);
            Assert.Equal("bb", back.Entries()[1].Fingerprint);
            Assert.Equal("ERROR b | c", back.Entries()[1].Summary);
            Assert.Equal("aa", back.Fingerprint);   // the first, for a reader of one

            // A v0.24.453 single-report meta has no problem lines.
            ProblemMeta old = ProblemMeta.Parse("fingerprint: cc\nsummary: ERROR c\ncount: 4\nversion: 0.24.453\ncreated: 2026-12-10 08:00:00\n", "o.zip");
            Assert.Single(old.Entries());
            Assert.Equal(4, old.Entries()[0].Count);
        }

        [Fact]
        public void AnOverSizedBundleIsSplitIntoMoreZips()
        {
            List<long> sizes = new List<long>(new long[] { 3000, 3000, 3000, 9000, 100 });
            List<List<int>> g = ProblemRules.SplitProblems(sizes, 7000);
            Assert.Equal(4, g.Count);
            Assert.Equal(new int[] { 0, 1 }, g[0].ToArray());
            Assert.Equal(new int[] { 2 }, g[1].ToArray());
            Assert.Equal(new int[] { 3 }, g[2].ToArray());   // bigger than the budget: alone
            Assert.Equal(new int[] { 4 }, g[3].ToArray());
            Assert.Single(ProblemRules.SplitProblems(new List<long>(new long[] { 10, 20 }), 7000));
        }

        [Fact]
        public void AZipWrittenHereReadsBack()
        {
            System.IO.MemoryStream ms = new System.IO.MemoryStream();
            using (ZipWriter w = new ZipWriter(ms))
            {
                w.Add("problem.txt", "hello \u00e9", DateTime.Now);
                w.Add("logs/a.log", new byte[] { 1, 2, 3, 0, 255 }, DateTime.Now);
                w.Finish();
            }
            List<ZipItem> items = ZipReader.Read(ms.ToArray());
            Assert.Equal(2, items.Count);
            Assert.Equal("problem.txt", items[0].Name);
            Assert.Equal("hello \u00e9", Encoding.UTF8.GetString(items[0].Data));
            Assert.Equal(new byte[] { 1, 2, 3, 0, 255 }, items[1].Data);
        }

        // --- the zip assembly (T-0619) ---------------------------------------------------

        private static ProblemOwn Own(string fp, string summary, int fileBytes)
        {
            ProblemOwn o = new ProblemOwn(new ProblemEntry(fp, 2, summary));
            o.Files.Add(new ZipItem("problem.txt", new byte[fileBytes], false));
            return o;
        }

        private static List<ZipItem> Shared()
        {
            List<ZipItem> s = new List<ZipItem>();
            s.Add(new ZipItem("logs/a.log", Encoding.UTF8.GetBytes("log a"), true));
            s.Add(new ZipItem("unity/output_log.txt", Encoding.UTF8.GetBytes("unity"), true));
            s.Add(new ZipItem("config/x.cfg", Encoding.UTF8.GetBytes("cfg"), false));
            return s;
        }

        private static int CountNamed(AssembledZip z, string name)
        {
            int n = 0;
            for (int i = 0; i < z.Items.Count; i++) if (z.Items[i].Name == name) n++;
            return n;
        }

        [Fact]
        public void ABundleIsOneZipWithOneProblemFolderEachAndTheLogsOnce()
        {
            List<ProblemOwn> own = new List<ProblemOwn>();
            own.Add(Own("aaaaaaaa1111", "ERROR a", 50));
            own.Add(Own("bbbbbbbb2222", "ERROR b", 60));
            own.Add(Own("cccccccc3333", "ERROR c", 70));
            List<AssembledZip> zips = ProblemZips.Assemble(own, Shared(), "i-1", "0.24.9", new DateTime(2026, 12, 11), "10 minutes passed", ProblemRules.ZipCapBytes);
            Assert.Single(zips);
            AssembledZip z = zips[0];
            Assert.Equal("", z.Suffix);
            Assert.Equal(1, CountNamed(z, "problems/1-aaaaaaaa/problem.txt"));
            Assert.Equal(1, CountNamed(z, "problems/2-bbbbbbbb/problem.txt"));
            Assert.Equal(1, CountNamed(z, "problems/3-cccccccc/problem.txt"));
            Assert.Equal(1, CountNamed(z, "logs/a.log"));       // once for the bundle, not once per problem
            Assert.Equal(1, CountNamed(z, "unity/output_log.txt"));
            Assert.Equal(1, CountNamed(z, "config/x.cfg"));
            Assert.Equal(1, CountNamed(z, "bundle.txt"));
            Assert.Equal("bundle.txt", z.Items[0].Name);
            Assert.Equal(3, z.Meta.Problems.Count);
            Assert.Equal("aaaaaaaa1111", z.Meta.Fingerprint);
            string index = Encoding.UTF8.GetString(z.Items[0].Data);
            Assert.Contains("Sent because: 10 minutes passed", index);
            Assert.Contains("problems/2-bbbbbbbb/ - ERROR b", index);
        }

        [Fact]
        public void AnOverSizedBundleBecomesPartsEachWithTheLogsAndNumberedFolders()
        {
            long big = ProblemRules.ZipCapBytes / 2;
            List<ProblemOwn> own = new List<ProblemOwn>();
            own.Add(Own("aa", "ERROR a", (int)big));
            own.Add(Own("bb", "ERROR b", (int)big));
            own.Add(Own("cc", "ERROR c", 100));
            List<AssembledZip> zips = ProblemZips.Assemble(own, Shared(), "i-1", "0.24.9", DateTime.UtcNow, "x", ProblemRules.ZipCapBytes);
            Assert.True(zips.Count >= 2);
            int problems = 0;
            for (int g = 0; g < zips.Count; g++)
            {
                Assert.Equal("_p" + (g + 1) + "of" + zips.Count, zips[g].Suffix);
                Assert.Equal(1, CountNamed(zips[g], "logs/a.log"));
                Assert.Equal(1, CountNamed(zips[g], "problems/1-" + zips[g].Meta.Problems[0].Fingerprint + "/problem.txt"));
                Assert.True(ProblemRules.Total(zips[g].Items) <= ProblemRules.ZipCapBytes);
                problems += zips[g].Meta.Problems.Count;
            }
            Assert.Equal(3, problems);
        }

        [Fact]
        public void HeldReportsMergeIntoOneBundleWithTheNewestLogs()
        {
            // An old held zip (report.txt + logs) and a new one (problems/1-x/...), as ZipWriter wrote them.
            List<ZipItem> oldHeld = new List<ZipItem>();
            oldHeld.Add(new ZipItem("report.txt", Encoding.UTF8.GetBytes("old report"), false));
            oldHeld.Add(new ZipItem("logs/old.log", Encoding.UTF8.GetBytes("old log"), true));
            oldHeld.Add(new ZipItem("crash/error.log", Encoding.UTF8.GetBytes("crash"), true));
            List<ZipItem> newHeld = new List<ZipItem>();
            newHeld.Add(new ZipItem("bundle.txt", new byte[1], false));
            newHeld.Add(new ZipItem("problems/1-bb/problem.txt", Encoding.UTF8.GetBytes("new report"), false));
            newHeld.Add(new ZipItem("logs/new.log", Encoding.UTF8.GetBytes("new log"), true));
            newHeld.Add(new ZipItem("config/x.cfg", Encoding.UTF8.GetBytes("cfg"), false));

            List<ProblemOwn> own = new List<ProblemOwn>();
            List<ZipItem> shared = new List<ZipItem>();
            ProblemOwn a = new ProblemOwn(new ProblemEntry("aaaaaaaa", 1, "ERROR a"));
            ProblemOwn b = new ProblemOwn(new ProblemEntry("bbbbbbbb", 3, "ERROR b"));
            ProblemZips.FromHeldZip(oldHeld, false, a.Files, shared);
            ProblemZips.FromHeldZip(newHeld, true, b.Files, shared);
            own.Add(a); own.Add(b);
            List<AssembledZip> zips = ProblemZips.Assemble(own, shared, "i-1", "0.24.9", DateTime.UtcNow, "the offer", ProblemRules.ZipCapBytes);

            Assert.Single(zips);
            AssembledZip z = zips[0];
            Assert.Equal("old report", Encoding.UTF8.GetString(z.Items.Find(i => i.Name == "problems/1-aaaaaaaa/problem.txt").Data));
            Assert.Equal("crash", Encoding.UTF8.GetString(z.Items.Find(i => i.Name == "problems/1-aaaaaaaa/crash/error.log").Data));
            Assert.Equal("new report", Encoding.UTF8.GetString(z.Items.Find(i => i.Name == "problems/2-bbbbbbbb/problem.txt").Data));
            Assert.Equal(1, CountNamed(z, "logs/new.log"));
            Assert.Equal(0, CountNamed(z, "logs/old.log"));    // only the newest held zip's logs
            Assert.Equal(1, CountNamed(z, "config/x.cfg"));
            Assert.Equal(2, z.Meta.Problems.Count);
            Assert.Equal(3, z.Meta.Problems[1].Count);
        }

        [Fact]
        public void TheLogsAreCutBeforeTheProblemsAreTouched()
        {
            List<ZipItem> shared = new List<ZipItem>();
            shared.Add(new ZipItem("logs/big.log", new byte[ProblemRules.ZipCapBytes], true));
            List<ProblemOwn> own = new List<ProblemOwn>();
            own.Add(Own("aa", "ERROR a", 1000));
            AssembledZip z = ProblemZips.Assemble(own, shared, "i", "v", DateTime.UtcNow, "x", ProblemRules.ZipCapBytes)[0];
            Assert.True(z.Fits);
            Assert.Equal(1000, z.Items.Find(i => i.Name == "problems/1-aa/problem.txt").Data.Length);
            Assert.True(z.Items.Find(i => i.Name == "logs/big.log").Data.Length < ProblemRules.ZipCapBytes);
        }

        // --- restarts: the closing bundle, the merge, the failure ------------------------

        [Fact]
        public void AClosingFileIsNamedByItsStemAndOtherFilesAreNot()
        {
            string name = ProblemFiles.ClosingName("20261211_101010_000_bundle");
            Assert.Equal("closing-20261211_101010_000_bundle.txt", name);
            Assert.Equal("20261211_101010_000_bundle", ProblemFiles.StemOf(name));
            Assert.Null(ProblemFiles.StemOf("open.txt"));
            Assert.Null(ProblemFiles.StemOf("closing-.txt"));
        }

        [Fact]
        public void AClosingFileWhoseZipIsInPendingIsNotSentTwice()
        {
            string stem = "20261211_101010_000_bundle";
            Assert.False(ProblemFiles.IsDone(stem, new string[0]));
            Assert.False(ProblemFiles.IsDone(stem, new string[] { "20261211_101010_001_bundle.zip", stem + ".zip.meta" }));
            Assert.True(ProblemFiles.IsDone(stem, new string[] { stem + ".zip" }));
            Assert.True(ProblemFiles.IsDone(stem, new string[] { stem + "_p1of2.zip", stem + "_p2of2.zip" }));
            Assert.True(ProblemFiles.IsDone(stem, new string[] { stem + "_p1.zip" }));   // v0.24.459 and older: no count
        }

        [Fact]
        public void ASplitBundleStoppedBetweenTwoPartsIsMadeAgainAndItsPartsGo()
        {
            // T-0621: the worker wrote _p1of3 and the game quit before _p2of3.
            string stem = "20261211_101010_000_bundle";
            string[] pending = { stem + "_p1of3.zip", stem + "_p1of3.zip.meta", "20261211_101010_001_bundle_p2of2.zip" };
            Assert.False(ProblemFiles.IsDone(stem, pending));
            Assert.Equal(new List<string> { stem + "_p1of3.zip" }, ProblemFiles.StrayParts(stem, pending));
            Assert.False(ProblemFiles.IsDone(stem, new string[] { stem + "_p1of3.zip", stem + "_p3of3.zip" }));
            Assert.True(ProblemFiles.IsDone(stem, new string[] { stem + "_p3of3.zip", stem + "_p1of3.zip", stem + "_p2of3.zip" }));
            Assert.False(ProblemFiles.IsDone(stem, new string[] { stem + "_pxof3.zip", stem + "_p2of1.zip" }));
        }

        [Fact]
        public void AFailedBundlePutBackIntoAFullOneKeepsEveryProblemAndGoesInBatches()
        {
            // T-0621: the open bundle filled to 30 while the closing one was being made; that one failed.
            ProblemBundle open = new ProblemBundle();
            for (int i = 0; i < ProblemBundle.MaxProblems; i++) open.Add(Item("n" + i, "ERROR n" + i), 500.0);
            ProblemBundle failed = new ProblemBundle();
            for (int i = 0; i < 5; i++) failed.Add(Item("f" + i, "ERROR f" + i), 0.0);
            failed.Add(Item("n0", "ERROR n0"), 0.0);   // in both: once
            open.PutBack(failed, 1000.0, 1);
            Assert.Equal(ProblemBundle.MaxProblems + 5, open.Problems.Count);
            Assert.True(open.Due(1000.0, false));
            Assert.False(open.Add(Item("new", "ERROR new"), 1000.0));   // a new problem still stops at full

            ProblemBundle back = ProblemBundle.Parse(open.Write());   // a quit now: open.txt keeps them all
            Assert.Equal(ProblemBundle.MaxProblems + 5, back.Problems.Count);

            ProblemBundle first = open.TakeBatch();
            Assert.Equal(ProblemBundle.MaxProblems, first.Problems.Count);
            Assert.Equal(5, open.Problems.Count);
            Assert.True(open.Due(1000.0, false));   // the rest is still due: it goes next
            ProblemBundle second = open.TakeBatch();
            Assert.Equal(5, second.Problems.Count);
            Assert.False(open.Open);
        }

        [Fact]
        public void ALaunchKeepsAnOpenAndAClosingBundleWhenTogetherTheyPassThirty()
        {
            ProblemBundle open = new ProblemBundle();
            for (int i = 0; i < 25; i++) open.Add(Item("o" + i, "ERROR o" + i), 0.0);
            ProblemBundle closing = new ProblemBundle();
            for (int i = 0; i < 10; i++) closing.Add(Item("c" + i, "ERROR c" + i), 0.0);
            ProblemBundle launch = new ProblemBundle();
            launch.Absorb(ProblemBundle.Parse(open.Write()), 5.0);
            Assert.Equal(10, launch.Absorb(ProblemBundle.Parse(closing.Write()), 5.0));
            Assert.Equal(35, launch.Problems.Count);
        }

        [Fact]
        public void ALaunchAfterAQuitTakesBackWhatWasClosingAndOpenOnceEach()
        {
            // open.txt had two problems; a closing file had one of them and a third.
            ProblemBundle open = new ProblemBundle();
            open.Add(Item("aa", "ERROR a"), 0.0);
            open.Add(Item("bb", "ERROR b"), 0.0);
            ProblemBundle closing = new ProblemBundle();
            closing.Add(Item("bb", "ERROR b"), 0.0);
            closing.Add(Item("cc", "ERROR c"), 0.0);

            ProblemBundle launch = new ProblemBundle();
            launch.Absorb(ProblemBundle.Parse(open.Write()), 5.0);
            Assert.Equal(1, launch.Absorb(ProblemBundle.Parse(closing.Write()), 5.0));
            Assert.Equal(3, launch.Problems.Count);
            Assert.True(launch.Has("cc"));
        }

        [Fact]
        public void AFailedBundleComesBackDueAgainSoonerThanTenMinutesAndLaterEachTime()
        {
            ProblemBundle failed = new ProblemBundle();
            failed.Add(Item("aa", "ERROR a"), 0.0);

            ProblemBundle open = new ProblemBundle();   // nothing new meanwhile
            open.PutBack(failed, 1000.0, 1);
            Assert.True(open.Has("aa"));
            Assert.Equal(60.0, open.DueIn(1000.0), 3);

            ProblemBundle again = new ProblemBundle();
            again.PutBack(failed, 1000.0, 3);
            Assert.Equal(180.0, again.DueIn(1000.0), 3);

            ProblemBundle many = new ProblemBundle();
            many.PutBack(failed, 1000.0, 50);
            Assert.Equal(600.0, many.DueIn(1000.0), 3);   // never more than ten minutes
        }

        [Fact]
        public void AFailedBundleKeepsAnEarlierClockWhenANewOneOpenedMeanwhile()
        {
            ProblemBundle failed = new ProblemBundle();
            failed.Add(Item("aa", "ERROR a"), 0.0);
            ProblemBundle open = new ProblemBundle();
            open.Add(Item("bb", "ERROR b"), 900.0);     // opened 100 s ago: due in 500 s
            open.PutBack(failed, 1000.0, 1);
            Assert.Equal(2, open.Problems.Count);
            Assert.Equal(60.0, open.DueIn(1000.0), 3);  // the put-back's earlier due time wins
            ProblemBundle open2 = new ProblemBundle();
            open2.Add(Item("bb", "ERROR b"), 405.0);    // opened 595 s ago: due in 5 s
            open2.PutBack(failed, 1000.0, 1);
            Assert.Equal(5.0, open2.DueIn(1000.0), 3);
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

        [Fact]
        public void TheSpeedrunComKeyIsNeverInTheReportConfig()   // T-1010
        {
            string cfg = "[Site]\r\nSpeedrunKey = abcdEFGH1234secret\r\nSpeedrunSend = true\r\n";
            string r = ProblemRules.RedactConfig(cfg);
            Assert.DoesNotContain("abcdEFGH1234secret", r);
            Assert.Contains("SpeedrunKey = <removed>", r);
            Assert.Contains("SpeedrunSend = true", r);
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
