using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using ForestOverlay.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ForestSite.Tests;

// ------------------------------------------------------------------
// Run mode attempts (phase 2): the judgement against what the server saw,
// and the plugin's calls end to end.
// ------------------------------------------------------------------
[Collection("site")]
public sealed class AttemptTests : IDisposable
{
    private const string Id = "a-0123456789abcdef";
    private const string Runner = "r-00000000000000aa";
    private const long Issued = 1_000_000_000;

    /// An attempt of `minutes`, a step a second, the nonce folded at 300 ms.
    private static AttemptChain Chain(int seconds, string nonce = "n1", bool end = true, long nonceMs = 300)
    {
        var c = new AttemptChain();
        c.Header(Id, Runner, "Runner", "test", "Any%", "s-0123456789ab", "h", "seed", DateTime.UtcNow);
        for (int s = 1; s <= seconds; s++)
        {
            if (nonce != null && nonceMs < s * 1000L && c.Steps == (int)(nonceMs / 1000)) c.Nonce(nonceMs, nonce);
            c.Step(s * 1000L, -1, true, s, 0, 0);
        }
        if (end) c.End(seconds * 1000L + 100, "reset", -1);
        return c;
    }

    /// Checkpoints every 60 steps, received when real time says they were sent.
    private static List<Attempts.Cp> Cps(AttemptChain.Replay r, long nonceMs = 300, long late = 200, int every = 60)
    {
        var list = new List<Attempts.Cp>();
        for (int n = every; n <= r.Steps.Count; n += every)
        {
            var s = r.Step(n);
            list.Add(new Attempts.Cp(n, s.Head, Issued + (s.RealMs - nonceMs) + late));
        }
        return list;
    }

    private static long LogAt(AttemptChain.Replay r) => Issued + (r.EndMs - r.NonceMs) + 500;

    [Fact]
    public void Online_CheckpointsMatch_Green()
    {
        var r = AttemptChain.Read(Chain(300).Text);
        var (v, why) = Attempts.Judge(r, "n1", Issued, Cps(r), LogAt(r));
        Assert.Equal("green", v);
        Assert.Contains("5 checkpoints", why[0]);
    }

    [Fact]
    public void Offline_Amber()
    {
        var r = AttemptChain.Read(Chain(300, nonce: null).Text);
        var (v, why) = Attempts.Judge(r, null, 0, new List<Attempts.Cp>(), Issued);
        Assert.Equal("amber", v);
        Assert.Contains("offline", why[0]);
    }

    [Fact]
    public void ASplicedLog_Red()
    {
        // The checkpoints were sent by the real attempt; the uploaded log
        // swaps its second half for another attempt's positions.
        var real = AttemptChain.Read(Chain(300).Text);
        string spliced = Chain(300).Text.Replace("step|200|200000|-|20000|", "step|200|200000|-|20001|");
        var r = AttemptChain.Read(spliced);
        Assert.Null(r.Error);
        var (v, why) = Attempts.Judge(r, "n1", Issued, Cps(real), LogAt(r));
        Assert.Equal("red", v);
        Assert.Contains(why, w => w.Contains("does not match") && w.Contains("4:00"));
    }

    [Fact]
    public void AnotherNonce_Red_NoNonce_Amber()
    {
        var other = AttemptChain.Read(Chain(100, nonce: "n2").Text);
        Assert.Equal("red", Attempts.Judge(other, "n1", Issued, new List<Attempts.Cp>(), LogAt(other)).verdict);

        var none = AttemptChain.Read(Chain(100, nonce: null).Text);
        Assert.Equal("amber", Attempts.Judge(none, "n1", Issued, new List<Attempts.Cp>(), Issued + 100_000).verdict);
        // A nonce the server never gave (an offline attempt with one made up).
        Assert.Equal("red", Attempts.Judge(other, null, 0, new List<Attempts.Cp>(), Issued).verdict);
    }

    [Fact]
    public void ALogMadeFasterThanRealTime_Red()
    {
        // The log claims 5 minutes, but the server received the 5-minute
        // checkpoint 2 minutes after the nonce.
        var r = AttemptChain.Read(Chain(300).Text);
        var cps = Cps(r).Select(c => c with { ReceivedMs = c.ReceivedMs - 180_000 }).ToList();
        var (v, why) = Attempts.Judge(r, "n1", Issued, cps, LogAt(r));
        Assert.Equal("red", v);
        Assert.Contains(why, w => w.Contains("ahead of real time"));
    }

    [Fact]
    public void AGap_Amber()
    {
        // Checkpoints at 1, 2, and then none until 6 minutes (the network went).
        var r = AttemptChain.Read(Chain(400).Text);
        var cps = Cps(r).Where(c => c.Step <= 120 || c.Step >= 360).ToList();
        var (v, why) = Attempts.Judge(r, "n1", Issued, cps, LogAt(r));
        Assert.Equal("amber", v);
        Assert.Contains(why, w => w.Contains("2:00-6:00"));
    }

    [Fact]
    public void TheLogsArrival_LateIsFine_EarlyIsRed()
    {
        var r = AttemptChain.Read(Chain(300).Text);
        // Uploaded a day later (queued offline): still green.
        Assert.Equal("green", Attempts.Judge(r, "n1", Issued, Cps(r), Issued + 86_400_000).verdict);
        // The last checkpoint 4:00, the end 7:00: the tail is the video's.
        var longer = AttemptChain.Read(Chain(420).Text);
        var (v, why) = Attempts.Judge(longer, "n1", Issued, Cps(longer).Where(c => c.Step <= 240).ToList(), LogAt(longer));
        Assert.Equal("amber", v);
        Assert.Contains(why, w => w.Contains("4:00-7:00"));
        // A 5-minute log that arrives a minute after the start was made up.
        Assert.Equal("red", Attempts.Judge(r, "n1", Issued, new List<Attempts.Cp>(), Issued + 60_000).verdict);
    }

    [Fact]
    public void ALateNonce_AndNoEnd_Amber()
    {
        var r = AttemptChain.Read(Chain(100, nonceMs: 40_300).Text);
        var (v, why) = Attempts.Judge(r, "n1", Issued, new List<Attempts.Cp>(), LogAt(r));
        Assert.Equal("amber", v);
        Assert.Contains(why, w => w.Contains("arrived at 0:40"));

        // With a timer that starts 40 s in, a code at 2:00 of the log is 1:20 on the video, in both lines.
        var timed = new AttemptChain();
        timed.Header(Id, Runner, "Runner", "test", "Any%", "-", "-", "seed", DateTime.UtcNow);
        for (long ms = 1000; ms <= 360_000; ms += 1000)
        {
            if (ms == 120_000) timed.Nonce(ms, "n1");
            timed.Step(ms, ms >= 40_000 ? ms - 40_000 : -1, true, 0, 0, 0);
        }
        timed.End(360_000, "finished", 320_000);
        var t = AttemptChain.Read(timed.Text);
        var lines = Attempts.Judge(t, "n1", Issued, new List<Attempts.Cp>(), LogAt(t)).why;
        Assert.Contains(lines, w => w.Contains("arrived at 1:20 "));
        Assert.Contains(lines, w => w.Contains("during 1:20-5:20"));

        var open = AttemptChain.Read(Chain(100, end: false).Text);
        Assert.Contains(Attempts.Judge(open, "n1", Issued, new List<Attempts.Cp>(), Issued + 100_000).why, w => w.Contains("no end"));
    }

    [Fact]
    public void RunModeFlags_Red()
    {
        var c = new AttemptChain();
        c.Header(Id, Runner, "Runner", "test", "Any%", "-", "-", "seed", DateTime.UtcNow);
        c.Nonce(100, "n1");
        c.Step(1000, -1, false, 0, 0, 0);
        c.Flag(1500, "the test bridge is on");
        c.End(2000, "reset", -1);
        var r = AttemptChain.Read(c.Text);
        var (v, why) = Attempts.Judge(r, "n1", Issued, new List<Attempts.Cp>(), Issued + 2000);
        Assert.Equal("red", v);
        Assert.Contains("the test bridge is on", why[0]);
    }

    // T-0295: a ModAPI session's attempts carry run mode's "ModAPI Detected"
    // flag; the attempt page marks them by it.
    [Fact]
    public void ModApiFlag_MarksTheAttempt_FromTheChainOrTheReport()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var a = new Attempts(new Store(dir), dir, () => Issued);
            var c = new AttemptChain();
            c.Header(AId(1), Runner, "Runner", "test", "Any%", "-", "-", "seed", new DateTime(2026, 10, 4, 12, 0, 0, DateTimeKind.Utc));
            c.Step(1000, -1, false, 0, 0, 0);
            c.Flag(1000, RunReport.ModApiFlag);
            c.End(2000, "reset", -1);
            string log = c.Text + AttemptChain.ReportMarker + "\n" + Report(r => r.Flags.Add(RunReport.ModApiFlag));
            Assert.Equal(200, a.Log(Runner, AId(1), log).Status);
            Assert.Equal(200, a.Log(Runner, AId(2), ResetLog(AId(2))).Status);

            var marked = System.Text.Json.JsonSerializer.SerializeToNode(a.View(AId(1)))!;
            Assert.True(marked["modApi"]!.GetValue<bool>());
            Assert.Equal("red", marked["verdict"]!.GetValue<string>());
            Assert.Contains(marked["why"]!.AsArray(), w => w!.GetValue<string>() == "Run mode flagged the attempt: ModAPI Detected.");
            Assert.False(System.Text.Json.JsonSerializer.SerializeToNode(a.View(AId(2)))!["modApi"]!.GetValue<bool>());

            // Either half alone is enough (a report written before the chain folded its flag).
            var plain = AttemptChain.Read(ResetLog(AId(3)));
            Assert.True(Attempts.ModApiSession(plain, RunReport.Parse(Report(r => r.Flags.Add(RunReport.ModApiFlag)))));
            Assert.True(Attempts.ModApiSession(AttemptChain.Read(c.Text), RunReport.Parse(Report())));
            Assert.False(Attempts.ModApiSession(plain, RunReport.Parse(Report(r => r.Flags.Add("the test bridge is on")))));

            // T-0308: other mods are named from the chain's flag or the report's.
            Assert.Equal("A, B", Attempts.ModsSession(plain, RunReport.Parse(Report(r => r.Flags.Add("Mods Detected: A, B")))));
            Assert.Equal("", Attempts.ModsSession(plain, RunReport.Parse(Report(r => r.Flags.Add(RunReport.ModApiFlag)))));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void Moves_NeverChangeTheVerdict()
    {
        var c = new AttemptChain();
        c.Header(Id, Runner, "Runner", "test", "Any%", "-", "-", "seed", DateTime.UtcNow);
        c.Nonce(100, "n1");
        c.Step(1000, -1, true, 0, 0, 0);
        c.Move(1500, "bomb-boost", true, 1, 2, 3, "game time stopped 2.00 s");
        c.Move(1600, "huge-speed", true, 1, 2, 3, "1,500 m/s");
        c.End(2000, "reset", -1);
        var r = AttemptChain.Read(c.Text);
        Assert.Null(r.Error);
        var (v, why) = Attempts.Judge(r, "n1", Issued, new List<Attempts.Cp>(), Issued + 2000);
        Assert.Equal("green", v);
        Assert.DoesNotContain(why, w => w.Contains("boost") || w.Contains("m/s"));
        var cat = RunCategory.Parse("[category]\nid = any\nname = Any%\nbanned = The explosives glitch\n").Single();
        var (ov, _) = Attempts.Overall(v, why, Report(), new HashSet<(string, string)>(), cat);
        Assert.Equal("green", ov);
    }

    [Fact]
    public void Events_ReadWithTheChain_NeverChangeTheVerdict()
    {
        var c = new AttemptChain();
        c.Header(Id, Runner, "Runner", "test", "Any%", "-", "-", "seed", DateTime.UtcNow);
        c.Nonce(100, "n1");
        c.Step(1000, -1, true, 0, 0, 0);
        c.Event(1200, 50, "cave-enter", true, 1, 2, 3, "Cave 6 - Lawyer Cave");
        c.Event(1300, 150, RunAudit.Death, true, 1, 2, 3, "died - Reload save on death loads the save");
        c.Event(1400, 250, RunAudit.Items, false, 0, 0, 0, "+3 Stick");
        c.Event(1500, 350, "brand-new-kind", false, 0, 0, 0, "from a newer plugin");
        c.Step(2000, 800, true, 1, 1, 1);
        c.End(2100, "reset", -1);
        var r = AttemptChain.Read(c.Text);
        Assert.Null(r.Error);
        Assert.Equal(4, r.Events.Count);
        var (v, why) = Attempts.Judge(r, "n1", Issued, new List<Attempts.Cp>(), Issued + 2100);
        Assert.Equal("green", v);
        Assert.DoesNotContain(why, w => w.Contains("Cave") || w.Contains("died"));

        var notes = Attempts.EventNotes(r.Events);
        Assert.Equal("Cave entered", notes[0].Label);
        Assert.Equal("caves", notes[0].Group);
        Assert.Equal(50, notes[0].TimerMs);
        Assert.True(notes[0].HasPos);
        Assert.Equal("brand-new-kind", notes[3].Label);   // an unknown kind still shows
        Assert.Equal("world", notes[3].Group);
        var groups = Attempts.EventGroups(notes);
        Assert.Equal(new[] { "caves", "items", "deaths", "world" }, groups.Select(g => g.Id).ToArray());
        Assert.All(groups, g => Assert.Equal(1, g.Count));
        Assert.Equal("1 death", RunAudit.Rundown(r.Events)[0]);

        // An edited event breaks the chain from there on.
        var edited = AttemptChain.Read(c.Text.Replace("Cave 6 - Lawyer Cave", "Cave 1 - Dead Cave"));
        Assert.Null(edited.Error);
        Assert.NotEqual(r.Step(2).Head, edited.Step(2).Head);
    }

    // --- T-0476: the log against itself ------------------------------------------------

    /// An online attempt walking 5 m a second along x, a step a second from
    /// x = 0; `before` writes lines ahead of a step (by its second).
    private static AttemptChain Walk(int seconds, Action<AttemptChain, int> before = null)
    {
        var c = new AttemptChain();
        c.Header(Id, Runner, "Runner", "test", "Any%", "-", "-", "seed", DateTime.UtcNow);
        c.Nonce(100, "n1");
        for (int s = 1; s <= seconds; s++)
        {
            before?.Invoke(c, s);
            c.Step(s * 1000L, s * 1000L, true, s * 5, 0, 0);
        }
        return c;
    }

    private static AttemptChain.Replay Ended(AttemptChain c, long endMs, long finalTimerMs = -1)
    {
        c.End(endMs, "reset", finalTimerMs);
        var r = AttemptChain.Read(c.Text);
        Assert.Null(r.Error);
        return r;
    }

    /// Walk with `split` lines (row, timer) from the 2nd second on, ended with a final timer.
    private static AttemptChain.Replay Splits(params (int row, long timer)[] splits)
    {
        var c = Walk(10, (ch, s) => { if (s >= 2 && s - 2 < splits.Length) ch.Split(s * 1000L - 500, splits[s - 2].row, splits[s - 2].timer); });
        return Ended(c, 10_100, 9_000);
    }

    [Fact]
    public void Implausible_AmberWithItsTime_NoCategorySwitchesItOff()
    {
        var r = Splits((0, 1_500), (2, 2_500));
        var found = Attempts.Implausibles(r);
        var split = Assert.Single(found);
        Assert.Equal(2_500, split.RealMs);

        // The receipt alone is green; the verdict is amber with the line.
        var (v, why) = Attempts.Judge(r, "n1", Issued, new List<Attempts.Cp>(), Issued + 10_000);
        Assert.Equal("green", v);
        var (ov, all) = Attempts.Overall(v, why, Report(), None, null, Attempts.Texts(found));
        Assert.Equal("amber", ov);
        Assert.Contains(split.Text, all);
        // A category that skips the anti-splice codes does not skip this.
        var cat = RunCategory.Parse("[category]\nid = any\nname = Any%\nantisplice = off\n").Single();
        Assert.False(cat.AntiSplice);
        var (cv, cwhy) = Attempts.Overall(v, why, Report(), None, cat, Attempts.Texts(found));
        Assert.Equal("amber", cv);
        Assert.Contains(split.Text, cwhy);
        // A red receipt stays red.
        Assert.Equal("red", Attempts.Overall("red", new[] { "x" }, Report(), None, null, Attempts.Texts(found)).verdict);
    }

    [Fact]
    public void Implausible_NoSpeedCheck_AFarMoveIsNotAFinding()
    {
        // Author, 2026-12-01: no position speed limit (ziplines, out-of-bounds
        // falls, far bomb boosts) - 2 km in a second is not a finding.
        var far = new AttemptChain();
        far.Header(Id, Runner, "Runner", "test", "Any%", "-", "-", "seed", DateTime.UtcNow);
        far.Step(1000, -1, true, 0, 0, 0);
        far.Step(2000, -1, true, 2000, 0, 0);
        Assert.Empty(Attempts.Implausibles(Ended(far, 2100)));
    }

    [Fact]
    public void Implausible_ManySplitsOutOfOrder_FiveListed_TheRestCounted()
    {
        var found = Attempts.Implausibles(Splits((5, 1_500), (5, 2_500), (5, 3_500), (5, 4_500), (5, 5_500), (5, 6_500), (5, 7_500), (5, 8_500)));
        Assert.Equal(Attempts.ShownPerCheck + 1, found.Count);
        Assert.Equal("From 0:06 on, 3 more splits out of route order.", found[^1].Text);
    }

    [Fact]
    public void Implausible_SplitsOutOfRouteOrder()
    {
        Assert.Empty(Attempts.Implausibles(Splits((0, 1_500), (1, 2_500), (2, 3_500))));
        Assert.Empty(Attempts.Implausibles(Splits()));
        // Read back: the rows and times.
        var read = Splits((0, 1_500), (1, 2_500));
        Assert.Equal(2, read.Splits);
        Assert.Equal((1, 2_500L, 2_500L), (read.SplitLines[1].Row, read.SplitLines[1].RealMs, read.SplitLines[1].TimerMs));

        var skipped = Assert.Single(Attempts.Implausibles(Splits((0, 1_500), (2, 2_500))));
        Assert.Equal("At 0:02 checkpoint 3 was split while checkpoint 2 was next - out of route order.", skipped.Text);
        Assert.Equal(2_500, skipped.RealMs);
        Assert.Contains("checkpoint 1 was split while checkpoint 2", Assert.Single(Attempts.Implausibles(Splits((0, 1_500), (0, 2_500)))).Text);
        Assert.Contains("is earlier than the split before it", Assert.Single(Attempts.Implausibles(Splits((0, 1_500), (1, 1_000)))).Text);
        Assert.Contains("is after the final timer (0:09)", Assert.Single(Attempts.Implausibles(Splits((0, 1_500), (1, 9_500)))).Text);
    }

    private static AttemptChain.Replay GameClockLog(double rate, bool column = true)
    {
        var c = new AttemptChain();
        c.Header(Id, Runner, "Runner", "test", "Any%", "s-0123456789ab", "h", "seed", DateTime.UtcNow);
        for (int s = 1; s <= 120; s++) c.Step(s * 1000L, -1, true, s, 0, 0, column ? (long)(s * 1000L * rate) : -1);
        c.End(120_100, "reset", -1);
        return AttemptChain.Read(c.Text);
    }

    private static AttemptChain.Replay VersionLog(string plugin, bool column)
    {
        var c = new AttemptChain();
        c.Header(Id, Runner, "Runner", plugin, "Any%", "s-0123456789ab", "h", "seed", DateTime.UtcNow);
        for (int s = 1; s <= 30; s++) c.Step(s * 1000L, -1, true, s, 0, 0, column ? s * 1000L : -1);
        c.End(30_100, "reset", -1);
        return AttemptChain.Read(c.Text);
    }

    [Fact]
    public void Implausible_AMissingGameClockOnlyFromTheVersionThatWritesIt()
    {
        Assert.Empty(Attempts.Implausibles(VersionLog("0.24.431", true)));
        Assert.Contains("game clock is missing", Assert.Single(Attempts.Implausibles(VersionLog("0.24.431", false))).Text);
        Assert.Contains("game clock is missing", Assert.Single(Attempts.Implausibles(VersionLog("0.25.0", false))).Text);
        Assert.Empty(Attempts.Implausibles(VersionLog("0.24.430", false)));
    }

    [Fact]
    public void Implausible_AGameClockRunningAheadOfRealTime()
    {
        var f = Assert.Single(Attempts.Implausibles(GameClockLog(1.05)));
        Assert.Contains("game's own clock ran", f.Text);
        Assert.Contains("sped-up game", f.Text);
        Assert.Empty(Attempts.Implausibles(GameClockLog(1.0)));
        Assert.Empty(Attempts.Implausibles(GameClockLog(0.9)));      // loads and pauses lag it
        Assert.Empty(Attempts.Implausibles(GameClockLog(1.05, column: false)));   // an old log judges as before
    }

    [Fact]
    public void Implausible_AFinalTimerLongerThanTheLogsRealTime()
    {
        // The timer starts a while in (the first input): shorter is normal.
        Assert.Null(Attempts.TimerOverSpan(Ended(Walk(60), 60_100, 59_000)));
        Assert.Null(Attempts.TimerOverSpan(Ended(Walk(60), 60_100, 30_000)));
        // Two clocks a frame apart: within a second (and 1 % of the span) is the same.
        Assert.Null(Attempts.TimerOverSpan(Ended(Walk(60), 60_100, 61_000)));

        // Longer than the whole attempt (no step read the timer).
        var untimed = new AttemptChain();
        untimed.Header(Id, Runner, "Runner", "test", "Any%", "-", "-", "seed", DateTime.UtcNow);
        untimed.Step(1000, -1, true, 0, 0, 0);
        var whole = Attempts.TimerOverSpan(Ended(untimed, 5_100, 9_000));
        Assert.Equal(5_100, whole!.RealMs);
        Assert.Equal("The final timer, 0:09, counted 4 s more than the real time that passed since the attempt started.", whole.Text);

        // Shorter than the attempt, but more than the real time since a step's
        // reading: the timer read 0:10 at 0:50 and ends at 0:40 ten seconds later.
        var c = new AttemptChain();
        c.Header(Id, Runner, "Runner", "test", "Any%", "-", "-", "seed", DateTime.UtcNow);
        c.Step(1000, -1, true, 0, 0, 0);
        c.Step(50_000, 10_000, true, 0, 0, 0);
        var since = Attempts.TimerOverSpan(Ended(c, 60_000, 40_000));
        Assert.Contains("counted 20 s more than the real time that passed since the timer read 0:10.", since!.Text);
        Assert.Single(Attempts.Implausibles(AttemptChain.Read(c.Text)));
        // A reset (no final timer) and an open log are not judged.
        Assert.Null(Attempts.TimerOverSpan(Ended(Walk(5), 5_100)));
        Assert.Null(Attempts.TimerOverSpan(AttemptChain.Read(Walk(5).Text)));
    }

    [Fact]
    public void Implausible_ShownOnTheAttempt_AndInTheUploadsAnswer()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var a = new Attempts(new Store(dir), dir, () => Issued);
            var c = new AttemptChain();
            c.Header(AId(1), Runner, "Runner", "test", "Any%", "-", "-", "seed", DateTime.UtcNow);
            c.Step(1000, -1, true, 0, 0, 0);
            c.End(2100, "reset", 9_000);
            var answer = System.Text.Json.JsonSerializer.SerializeToNode(a.Log(Runner, AId(1), c.Text + AttemptChain.ReportMarker + "\n" + Report()).Body)!;
            Assert.Contains(answer["why"]!.AsArray(), w => ((string)w!).StartsWith("The final timer, 0:09"));

            var view = System.Text.Json.JsonSerializer.SerializeToNode(a.View(AId(1)))!;
            var check = Assert.Single(view["checks"]!.AsArray())!;
            Assert.Equal(2100, (long)check["realMs"]!);
            Assert.StartsWith("The final timer, 0:09", (string)check["text"]!);
            Assert.Contains(view["why"]!.AsArray(), w => (string)w! == (string)check["text"]!);

            // A clean log: an empty list (the page says nothing is beyond the game).
            Assert.Equal(200, a.Log(Runner, AId(2), ResetLog(AId(2))).Status);
            Assert.Empty(System.Text.Json.JsonSerializer.SerializeToNode(a.View(AId(2)))!["checks"]!.AsArray());
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    // T-0244: the timeline's All lists the moves the game saw beside the
    // events, by time; tree cuts stay in the log but not the report.
    [Fact]
    public void EventNotes_TakeTheMovesIn_LeaveTheTreesOut()
    {
        var c = new AttemptChain();
        c.Header(Id, Runner, "Runner", "test", "Any%", "-", "-", "seed", DateTime.UtcNow);
        c.Step(1000, -1, true, 0, 0, 0);
        c.Event(1200, -1, "first-input", true, 0, 0, 0, "the runner took control");
        c.Event(2000, -1, RunAudit.Bomb, true, 1, 2, 3, null);
        c.Move(2000, "bomb-boost", true, 1, 2, 3, "game time stopped 1.04 s");
        c.Event(2500, -1, RunAudit.PauseOpen, true, 0, 0, 0, null);
        c.Event(4000, -1, RunAudit.Tree, true, 0, 0, 0, "3 trees cut down (from 0:02)");
        c.Move(4100, "brand-new-move", false, 0, 0, 0, "from a newer plugin");
        c.End(5000, "reset", -1);
        var r = AttemptChain.Read(c.Text);
        Assert.Null(r.Error);

        var notes = Attempts.EventNotes(r.Events, r.Moves);
        Assert.Equal(new[] { "first-input", "bomb", "bomb-boost", "pause-open", "brand-new-move" }, notes.Select(n => n.Kind).ToArray());
        var boost = notes[2];
        Assert.Equal("Bomb boost", boost.Label);
        Assert.Equal(RunAudit.MovesGroup, boost.Group);
        Assert.Equal(-1, boost.TimerMs);
        Assert.True(boost.HasPos);
        Assert.Equal("brand-new-move", notes[4].Label);
        var groups = Attempts.EventGroups(notes);
        Assert.Equal(new[] { "fights", "moves", "movement", "menu" }, groups.Select(g => g.Id).ToArray());
        Assert.Equal("Moves the game saw", groups[1].Label);
        Assert.Equal(2, groups[1].Count);
        Assert.DoesNotContain(notes, n => n.Kind == RunAudit.Tree);
        Assert.DoesNotContain(groups, g => g.Id == "building");

        // Without moves, the events alone (tree cuts still left out).
        Assert.Equal(3, Attempts.EventNotes(r.Events).Count);
        // A log from before the audit log: moves stay in their own section.
        Assert.Empty(Attempts.EventNotes(new List<AttemptChain.EventInfo>(), r.Moves));
    }

    [Fact]
    public void MoveNotes_NameTheBannedMoveTheyMayBe()
    {
        var cat = RunCategory.Parse("[category]\nid = any\nname = Any%\nbanned = No log boosting\nbanned = The Explosives glitch\n").Single();
        var moves = new List<AttemptChain.MoveInfo>
        {
            new() { RealMs = 1, Kind = "bomb-boost", Detail = "d", HasPos = true, X = 1 },
            new() { RealMs = 2, Kind = "huge-speed", Detail = "d" },
            new() { RealMs = 3, Kind = "something-new", Detail = "d" },
        };
        var notes = Attempts.MoveNotes(moves, cat);
        Assert.Equal("The Explosives glitch", notes[0].MaybeBanned);   // not "log boosting": a bomb boost is not a log boost
        Assert.Equal("Bomb boost", notes[0].Label);
        Assert.Null(notes[1].MaybeBanned);
        Assert.Equal("something-new", notes[2].Label);                 // a kind from a newer plugin still shows
        Assert.Null(Attempts.MoveNotes(moves, null)[0].MaybeBanned);
        var noBomb = RunCategory.Parse("[category]\nid = g\nname = Glitched\nbanned = No OOB\n").Single();
        Assert.Null(Attempts.MoveNotes(moves, noBomb)[0].MaybeBanned);

        var caves = RunCategory.Parse("[category]\nid = gl\nname = Glitchless\nbanned = No bomb boosting\nbanned = Cave force loads\n").Single();
        var cave = Attempts.MoveNotes(new[] { new AttemptChain.MoveInfo { RealMs = 4, Kind = "cave-force-load", Detail = "d" } }, caves)[0];
        Assert.Equal("Cave state force load", cave.Label);
        Assert.Equal("Cave force loads", cave.MaybeBanned);

        var falls = RunCategory.Parse("[category]\nid = gl\nname = Glitchless\nbanned = No waterfall clips\nbanned = Fall damage cancels\n").Single();
        var fall = Attempts.MoveNotes(new[] { new AttemptChain.MoveInfo { RealMs = 5, Kind = "fall-damage-cancel", Detail = "d" } }, falls)[0];
        Assert.Equal("Fall damage cancel", fall.Label);
        Assert.Equal("Fall damage cancels", fall.MaybeBanned);   // not "waterfall"

        var lift = Attempts.MoveNotes(new[] { new AttemptChain.MoveInfo { RealMs = 6, Kind = "lift", Detail = "d" } }, cat)[0];
        Assert.Equal("Lift out of a structure", lift.Label);
        Assert.Equal("No log boosting", lift.MaybeBanned);
        var clip = Attempts.MoveNotes(new[] { new AttemptChain.MoveInfo { RealMs = 7, Kind = "clip", Detail = "d" } }, falls)[0];
        Assert.Equal("Clip through a solid", clip.Label);
        Assert.Equal("No waterfall clips", clip.MaybeBanned);
        Assert.Null(Attempts.MoveNotes(new[] { new AttemptChain.MoveInfo { RealMs = 8, Kind = "clip", Detail = "d" } }, cat)[0].MaybeBanned);
    }

    [Fact]
    public void MoveNotes_TheModeratorsTickDecides()
    {
        var cat = RunCategory.Parse("[category]\nid = any\nname = Any%\nmove bomb-boost = banned\nmove clip = allowed\nbanned = Clipping\nbanned = Cave skips\n").Single();
        string Note(string kind) => Attempts.MoveNotes(new[] { new AttemptChain.MoveInfo { RealMs = 1, Kind = kind, Detail = "d" } }, cat)[0].MaybeBanned;
        Assert.Equal("No bomb boosts", Note("bomb-boost"));       // no written rule names it
        Assert.Null(Note("clip"));                                // allowed, whatever the words say
        Assert.Equal("Cave skips", Note("cave-force-load"));      // undecided: the words, as before
        Assert.Null(Note("lift"));
        Assert.Null(Note("huge-speed"));
    }

    // --- what ran: the report ------------------------------------------------

    private static string Report(Action<RunReport> change = null)
    {
        var r = new RunReport { Attempt = 1, Started = "Normal", PluginVersion = "test", GameHash = RunReport.KnownGameHashes[0] };
        change?.Invoke(r);
        return r.Format();
    }

    private static readonly ISet<(string, string)> None = new HashSet<(string, string)>();

    [Fact]
    public void Report_Clean_Green_NoReport_Amber()
    {
        var (v, f) = Attempts.JudgeReport(Report(), None);
        Assert.Equal("green", v);
        Assert.All(f, x => Assert.Equal("ok", x.Level));
        Assert.Equal("amber", Attempts.JudgeReport("", None).verdict);
        Assert.Equal("amber", Attempts.JudgeReport(Report(r => r.GameHash = ""), None).verdict);
        Assert.Equal("red", Attempts.JudgeReport(Report(r => r.GameHash = "0123"), None).verdict);
    }

    [Fact]
    public void Report_GameFileAndFallbackNotes_DoNotChangeTheVerdict()
    {
        var (v, f) = Attempts.JudgeReport(Report(r => r.GameFileHash = new string('a', 64)), None);
        Assert.Equal("green", v);
        Assert.Contains(f, x => x.Level == "note" && x.Text.Contains("file on disk is not the code that was loaded (aaaaaaaaaaaa)"));
        (v, f) = Attempts.JudgeReport(Report(r => r.GameFrom = "32-bit game"), None);
        Assert.Equal("green", v);
        Assert.Contains(f, x => x.Level == "note" && x.Text.Contains("checked from its file, not from memory (32-bit game)"));
    }

    [Fact]
    public void Report_AnotherMod_Red_UnlessAllowed()
    {
        string text = Report(r =>
        {
            r.OtherPlugins.Add("Other 1.0 (other.dll)");
            r.ForeignPatches.Add("PlayerStats.Update (by other.mod)");
            r.ForeignPatches.Add("PlayerStats.Fell (by other.mod)");
        });
        var (v, f) = Attempts.JudgeReport(text, None);
        Assert.Equal("red", v);
        Assert.Contains(f, x => x.Level == "bad" && x.Text == "Another mod was loaded: Other 1.0 (other.dll).");
        // Patches are said once per owner, with their methods.
        Assert.Single(f, x => x.Text.Contains("other.mod"));
        Assert.Contains(f, x => x.Text.Contains("2 methods: PlayerStats.Update, PlayerStats.Fell"));

        var allowed = new HashSet<(string, string)> { ("mod", "Other 1.0 (other.dll)"), ("patches", "other.mod") };
        var (v2, f2) = Attempts.JudgeReport(text, allowed);
        Assert.Equal("green", v2);
        Assert.Equal(2, f2.Count(x => x.Level == "allowed"));
        // Another version is another entry.
        Assert.Equal("red", Attempts.JudgeReport(text.Replace("Other 1.0", "Other 1.1"), allowed).verdict);
    }

    [Fact]
    public void Report_CheatsRed_PracticeBeforeANote_UnreadNotAllowable()
    {
        Assert.Equal("red", Attempts.JudgeReport(Report(r => r.Cheats.Add("GodMode")), None).verdict);
        var (v, f) = Attempts.JudgeReport(Report(r => r.PracticeBefore = "Go"), None);
        Assert.Equal("green", v);
        Assert.Contains(f, x => x.Level == "note");
        var unread = RunReport.Parse(Report(r => r.OtherPlugins.Add("could not list the plugins: boom")));
        Assert.Empty(Attempts.Items(unread));
        Assert.Equal("some.mod", Attempts.PatchOwner("A.B (by some.mod)"));
        Assert.Null(Attempts.PatchOwner("A.B"));
    }

    // --- a changed game, part by part -----------------------------------------

    private static readonly GameCode Table = new(
        new[] { "# Assembly-CSharp test", "girlMutantAiManager 1111111111111111", "PlayerStats 2222222222222222", "TheForest.Utils.LocalPlayer 3333333333333333" },
        new[] { "# areas", "^(girl|.*Megan) = the Megan boss fight", "^(PlayerStats|.*Health) = player health" });

    private static string Changed(params string[] hashes) => Report(r =>
    {
        r.GameHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
        r.TypeHashes.AddRange(hashes);
    });

    [Fact]
    public void GameCode_ComparesPartByPart()
    {
        var d = Table.Compare(new[] { "girlMutantAiManager 1111111111111111", "PlayerStats 9999999999999999", "Cheat 4444444444444444" });
        Assert.Equal(new[] { "PlayerStats" }, d.Changed);
        Assert.Equal(new[] { "Cheat" }, d.Added);
        Assert.Equal(new[] { "TheForest.Utils.LocalPlayer" }, d.Missing);
        Assert.Equal("the Megan boss fight", Table.Area("girlMutantAiManager"));
        Assert.Equal(GameCode.Other, Table.Area("Cheat"));
    }

    [Fact]
    public void AChangedGame_IsNamedByArea_TheNamesBehindAFold()
    {
        var (v, f) = Attempts.JudgeReport(Changed("girlMutantAiManager 1111111111111112", "PlayerStats 2222222222222222",
                                                  "TheForest.Utils.LocalPlayer 3333333333333333"), None, Table);
        Assert.Equal("red", v);
        var game = f[0];
        Assert.Equal("bad", game.Level);
        Assert.Equal("The game's code was changed: the Megan boss fight (1). 1 of 3 parts differ from the Steam game.", game.Text);
        Assert.Equal(new[] { "Changed in the Megan boss fight: girlMutantAiManager." }, game.Details);

        // The same code in another file: amber, said plainly.
        var same = Attempts.JudgeReport(Changed("girlMutantAiManager 1111111111111111", "PlayerStats 2222222222222222",
                                                "TheForest.Utils.LocalPlayer 3333333333333333"), None, Table);
        Assert.Equal("amber", same.verdict);
        Assert.Equal("warn", same.findings[0].Level);
        // No per-type hashes (an older plugin), or no table: red, unnamed.
        Assert.Equal("The game's code is not the Steam game's - it was changed or is another version.",
                     Attempts.JudgeReport(Changed(), None, Table).findings[0].Text);
        Assert.Contains("no table", Attempts.JudgeReport(Changed("PlayerStats 1"), None, new GameCode(new string[0], new string[0])).findings[0].Text);
    }

    [Fact]
    public void TheShippedAreas_NameTheGamesParts()
    {
        var steam = GameCode.Steam;
        Assert.Equal("the Megan boss fight", steam.Area("girlMutantAiManager"));
        Assert.Equal("cannibals and mutants", steam.Area("mutantAI"));
        Assert.Equal("player movement", steam.Area("FirstPersonCharacter"));
        Assert.Equal("the game's scripted actions (PlayMaker)", steam.Area("HutongGames.PlayMaker.Actions.FloatCompare"));
        Assert.Equal("cheats and the debug console", steam.Area("Cheats"));
        Assert.Equal(GameCode.Other, steam.Area("zzzz"));
        // The Steam build's table, written in game (RunIntegrity.WriteTypeHashes).
        Assert.True(steam.Count > 3000, "steam-types.txt has " + steam.Count + " types");
        var none = steam.Compare(new[] { "PlayerStats a6ed9e529f0ef306" });
        Assert.Empty(none.Changed);
        Assert.Equal(new[] { "PlayerStats" }, steam.Compare(new[] { "PlayerStats 0000000000000000" }).Changed);
        Assert.Equal("game = x\nflag = y", Attempts.ShownReport("game = x\ntypehash = A 1\nflag = y"));
        Assert.Equal("game = x\nteam = (private) 2\nflag = team = z", Attempts.ShownReport("game = x\nteam = " + TeamWord + " 2\nflag = team = z"));
    }

    // --- the API ------------------------------------------------------------

    private readonly string _data;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _http;

    public AttemptTests()
    {
        _data = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("FOREST_DATA", _data);
        Environment.SetEnvironmentVariable("FOREST_SRC_SYNC", "off");
        Environment.SetEnvironmentVariable("FOREST_ADMIN_TOKEN", "admin-secret");
        _factory = new WebApplicationFactory<Program>();
        _http = _factory.CreateClient();
    }

    public void Dispose()
    {
        _http.Dispose();
        _factory.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_data, true); } catch { }
    }

    private async Task<string> Register(string runner)
    {
        var r = await _http.PostAsJsonAsync("/api/register", new { runner, name = "Runner" });
        return (await r.Content.ReadFromJsonAsync<JsonObject>())["token"].GetValue<string>();
    }

    private async Task<HttpResponseMessage> Post(string token, string path, HttpContent body)
    {
        var msg = new HttpRequestMessage(HttpMethod.Post, path) { Content = body };
        if (token != null) msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _http.SendAsync(msg);
    }

    [Fact]
    public async Task StartCheckpointLog_Green_ThenImmutable()
    {
        string token = await Register(Runner);
        var start = await Post(token, "/api/attempts", JsonContent.Create(new { attempt = Id, category = "Any%", spot = "s-0123456789ab" }));
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        string nonce = (await start.Content.ReadFromJsonAsync<JsonObject>())["nonce"].GetValue<string>();
        Assert.Equal(32, nonce.Length);

        // A retry gets the same nonce; another runner cannot take the id.
        var again = await Post(token, "/api/attempts", JsonContent.Create(new { attempt = Id, category = "Any%", spot = "" }));
        Assert.Equal(nonce, (await again.Content.ReadFromJsonAsync<JsonObject>())["nonce"].GetValue<string>());
        string other = await Register("r-00000000000000bb");
        Assert.Equal(HttpStatusCode.Conflict, (await Post(other, "/api/attempts", JsonContent.Create(new { attempt = Id }))).StatusCode);

        var c = new AttemptChain();
        c.Header(Id, Runner, "Runner", "test", "Any%", "s-0123456789ab", "h", "seed", DateTime.UtcNow);
        c.Nonce(50, nonce);
        c.Step(1000, -1, true, 1, 2, 3);
        c.Step(2000, 100, true, 1, 2, 4);
        var cp = await Post(token, "/api/attempts/" + Id + "/checkpoints", JsonContent.Create(new { step = 2, head = c.Head }));
        Assert.Equal(HttpStatusCode.OK, cp.StatusCode);
        // Not yours / too soon.
        Assert.Equal(HttpStatusCode.NotFound, (await Post(other, "/api/attempts/" + Id + "/checkpoints", JsonContent.Create(new { step = 2, head = c.Head }))).StatusCode);
        Assert.Equal((HttpStatusCode)429, (await Post(token, "/api/attempts/" + Id + "/checkpoints", JsonContent.Create(new { step = 3, head = c.Head }))).StatusCode);

        c.Step(3000, 1100, true, 1, 2, 5);
        c.Move(3050, "bomb-boost", true, 772.5f, 40f, 0f, "game time stopped 1.00 s");
        c.Event(3060, 1110, "cave-enter", true, 10f, -20f, 30f, "Cave 1 - Dead Cave");
        c.End(3100, "finished", 1150);
        string log = c.Text + AttemptChain.ReportMarker + "\n" + Report();
        var up = await Post(token, "/api/attempts/" + Id + "/log", new StringContent(log, Encoding.UTF8, "text/plain"));
        Assert.Equal(HttpStatusCode.OK, up.StatusCode);
        Assert.Equal("green", (await up.Content.ReadFromJsonAsync<JsonObject>())["verdict"].GetValue<string>());

        // The same log again is fine; a different one never replaces it.
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + Id + "/log", new StringContent(log, Encoding.UTF8, "text/plain"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(token, "/api/attempts/" + Id + "/log", new StringContent(log + "x\n", Encoding.UTF8, "text/plain"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(token, "/api/attempts/" + Id + "/checkpoints", JsonContent.Create(new { step = 3, head = c.Head }))).StatusCode);

        // Public: the view, the log, a code from the video.
        var view = await _http.GetFromJsonAsync<JsonObject>("/api/attempts/" + Id);
        Assert.Equal("green", view["verdict"].GetValue<string>());
        Assert.Equal("finished", view["endReason"].GetValue<string>());
        Assert.Equal(1150, view["finalTimerMs"].GetValue<long>());
        Assert.Equal(Report().TrimEnd('\n'), view["report"].GetValue<string>());
        Assert.Equal("green", view["recording"]["verdict"].GetValue<string>());
        // A move is shown, never judged: the attempt is still green.
        var mv = Assert.Single(view["moves"].AsArray());
        Assert.Equal("Bomb boost", mv["label"].GetValue<string>());
        Assert.Equal(3050, mv["realMs"].GetValue<long>());
        Assert.Equal(772.5, mv["pos"][0].GetValue<double>(), 3);
        // The audit log: the rundown and the timeline, never judged - the
        // move in both too (T-0244), by its time.
        var evs = view["events"].AsArray();
        Assert.Equal(2, evs.Count);
        Assert.Equal("Bomb boost", evs[0]["label"].GetValue<string>());
        Assert.Equal("moves", evs[0]["group"].GetValue<string>());
        var ev = evs[1];
        Assert.Equal("Cave entered", ev["label"].GetValue<string>());
        Assert.Equal("caves", ev["group"].GetValue<string>());
        Assert.Equal(1110, ev["timerMs"].GetValue<long>());
        Assert.Equal(-20, ev["pos"][1].GetValue<double>(), 3);
        Assert.Equal(new[] { "Moves the game saw: Bomb boost (1)", "1 cave entry: Cave 1 - Dead Cave" },
                     view["rundown"].AsArray().Select(l => l.GetValue<string>()).ToArray());
        Assert.Equal(new[] { "caves", "moves" }, view["eventGroups"].AsArray().Select(g => g["id"].GetValue<string>()).ToArray());
        Assert.All(view["findings"].AsArray(), f => Assert.Equal("ok", f["level"].GetValue<string>()));
        Assert.Equal(log, await _http.GetStringAsync("/api/attempts/" + Id + "/log"));
        var found = await _http.GetFromJsonAsync<JsonObject>("/api/attempts/" + Id + "/code/" + c.Code.ToLowerInvariant());
        Assert.Contains(found["matches"].AsArray(), m => m["step"].GetValue<int>() == 3);
        // The Runs tab's light check (T-0266): there, with nothing else about it.
        var exists = await _http.GetFromJsonAsync<JsonObject>("/api/attempts/exists?ids=" + Id + ",a-00000000000000fe");
        Assert.Equal(new[] { "gone", "there" }, exists.Select(p => p.Key).OrderBy(k => k, StringComparer.Ordinal).ToArray());
        Assert.Equal(new[] { Id }, Ids(exists, "there"));
        Assert.Equal(new[] { "a-00000000000000fe" }, Ids(exists, "gone"));

        // Only the owner deletes one.
        var del = new HttpRequestMessage(HttpMethod.Delete, "/api/admin/attempts/" + Id);
        del.Headers.Add("X-Admin-Token", "admin-secret");
        Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(del)).StatusCode);
        var gone = await _http.GetAsync("/api/attempts/" + Id);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
        // The plugin drops a deleted attempt from its Runs tab on exactly this
        // answer (src/Data/SentAttempts.GoneError, T-0144).
        Assert.Equal("no such attempt", (await gone.Content.ReadFromJsonAsync<JsonObject>())["error"].GetValue<string>());
        Assert.Equal(new[] { Id }, Ids(await _http.GetFromJsonAsync<JsonObject>("/api/attempts/exists?ids=" + Id), "gone"));
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/attempts/" + Id + "/log")).StatusCode);
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, string token, object json = null)
    {
        var msg = new HttpRequestMessage(method, path);
        if (json != null) msg.Content = JsonContent.Create(json);
        if (token != null) msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _http.SendAsync(msg);
    }

    private async Task SendLog(string token, string attemptId, string runner)
    {
        var up = await Post(token, "/api/attempts/" + attemptId + "/log", new StringContent(LogFor(attemptId, runner), Encoding.UTF8, "text/plain"));
        Assert.Equal(HttpStatusCode.OK, up.StatusCode);
    }

    // T-0478: a runner deletes their own attempts, one or all; never another's.
    [Fact]
    public async Task Runner_DeletesTheirOwnAttempts_NotAnothers()
    {
        string mine = await Register(Runner), theirs = await Register("r-00000000000000bb");
        await SendLog(mine, Id, Runner);
        await SendLog(mine, "a-00000000000000a2", Runner);
        await SendLog(theirs, "a-00000000000000b1", "r-00000000000000bb");

        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(HttpMethod.Delete, "/api/attempts/" + Id, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Delete, "/api/attempts/a-00000000000000b1", mine)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Delete, "/api/attempts/../x", mine)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/api/attempts/a-00000000000000b1")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Delete, "/api/attempts/" + Id, mine)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/attempts/" + Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/attempts/" + Id + "/log")).StatusCode);

        var all = await Send(HttpMethod.Delete, "/api/runner/data", mine);
        Assert.Equal(HttpStatusCode.OK, all.StatusCode);
        Assert.Equal(1, (await all.Content.ReadFromJsonAsync<JsonObject>())["attempts"].GetValue<int>());
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/attempts/a-00000000000000a2")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/api/attempts/a-00000000000000b1")).StatusCode);
    }

    // T-0478: after the move an attempt sent before stays the runner's (the
    // row moves; the log keeps its chain), and new logs name the new id.
    [Fact]
    public async Task Rekey_MovesAttempts_LogsUnchanged()
    {
        const string New = "r-0123456789abcdef";
        string token = await Register(Runner);
        await SendLog(token, Id, Runner);
        string before = await _http.GetStringAsync("/api/attempts/" + Id + "/log");
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, "/api/runner/rekey", token, new { runner = New })).StatusCode);
        Assert.Equal(before, await _http.GetStringAsync("/api/attempts/" + Id + "/log"));
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/api/attempts/" + Id)).StatusCode);
        // A log naming the new id goes in; one naming the old id no longer does.
        await SendLog(token, "a-00000000000000a3", New);
        var old = await Post(token, "/api/attempts/a-00000000000000a4/log", new StringContent(
            LogFor("a-00000000000000a4", Runner), Encoding.UTF8, "text/plain"));
        Assert.Equal(HttpStatusCode.BadRequest, old.StatusCode);
        // The moved attempt is deleted by the token, as theirs.
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Delete, "/api/attempts/" + Id, token)).StatusCode);
    }

    // T-0479: six-character codes; a log from before (format 1) keeps its four.
    [Fact]
    public async Task Codes_SixCharacters_OldLogsFour()
    {
        string token = await Register(Runner);
        string log = LogFor(Id, Runner);
        Assert.StartsWith(AttemptChain.FormatLine + "\n", log);
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + Id + "/log", new StringContent(log, Encoding.UTF8, "text/plain"))).StatusCode);
        var view = await _http.GetFromJsonAsync<JsonObject>("/api/attempts/" + Id);
        Assert.Equal(6, view["codeLength"].GetValue<int>());
        string code = AttemptChain.Read(log).Steps[0].Code;
        Assert.Equal(6, code.Length);
        var hit = await _http.GetFromJsonAsync<JsonObject>("/api/attempts/" + Id + "/code/" + code.Substring(0, 3) + "-" + code.Substring(3));
        Assert.Single(hit["matches"].AsArray());
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync("/api/attempts/" + Id + "/code/ABCDE")).StatusCode);

        const string OldId = "a-00000000000000a9";
        string old = AttemptChain.FormatLineV1 + LogFor(OldId, Runner).Substring(AttemptChain.FormatLine.Length);
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + OldId + "/log", new StringContent(old, Encoding.UTF8, "text/plain"))).StatusCode);
        Assert.Equal(4, (await _http.GetFromJsonAsync<JsonObject>("/api/attempts/" + OldId))["codeLength"].GetValue<int>());
        string oldCode = AttemptChain.Read(old).Steps[0].Code;
        Assert.Equal(4, oldCode.Length);
        Assert.Single((await _http.GetFromJsonAsync<JsonObject>("/api/attempts/" + OldId + "/code/" + oldCode))["matches"].AsArray());
    }

    // I-0060: with no log yet the server does not know which plugin runs, so it says no length.
    [Fact]
    public async Task Codes_NoLengthWhileRunning()
    {
        string token = await Register(Runner);
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts", JsonContent.Create(new { attempt = Id, category = "Any%", spot = "" }))).StatusCode);
        var view = JsonNode.Parse(await (await Send(HttpMethod.Get, "/api/attempts/" + Id, token)).Content.ReadAsStringAsync()).AsObject();
        Assert.True(view.ContainsKey("codeLength"));
        Assert.Null(view["codeLength"]);
    }

    // The answer lost (a timeout on the way back): the same log sent again is told the same verdict.
    [Fact]
    public void SameLogSentAgain_SameVerdictAsTheFirstTime()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var a = new Attempts(new Store(dir), dir, () => Issued);
            var c = new AttemptChain();
            c.Header(AId(1), Runner, "Runner", "test", "Any%", "-", "-", "seed", DateTime.UtcNow);
            c.Step(1000, -1, true, 0, 0, 0);
            c.End(2100, "finished", 1000);
            string text = c.Text + AttemptChain.ReportMarker + "\n" + Report(r => r.Cheats.Add("god mode"));
            var first = System.Text.Json.JsonSerializer.SerializeToNode(a.Log(Runner, AId(1), text).Body)!;
            var again = System.Text.Json.JsonSerializer.SerializeToNode(a.Log(Runner, AId(1), text).Body)!;
            Assert.Equal("red", first["verdict"]!.GetValue<string>());
            Assert.Equal("red", again["verdict"]!.GetValue<string>());
            Assert.Equal(first["why"]!.ToJsonString(), again["why"]!.ToJsonString());
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    // Performance data switched off between a lost answer and the retry: the same attempt, not another log.
    [Fact]
    public void SameLogSentAgain_WithoutItsPerfSection_IsNotRefused()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var a = new Attempts(new Store(dir), dir, () => Issued);
            var c = new AttemptChain();
            c.Header(AId(1), Runner, "Runner", "test", "Any%", "-", "-", "seed", DateTime.UtcNow);
            c.Step(1000, -1, true, 0, 0, 0);
            c.End(2100, "reset", -1);
            string full = AttemptChain.WithReport(c.Text, Report(), "perf|x\n");
            string stripped = AttemptChain.StripPerf(full);
            Assert.NotEqual(full, stripped);
            Assert.Equal(200, a.Log(Runner, AId(1), full).Status);
            Assert.Equal(200, a.Log(Runner, AId(1), stripped).Status);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    private static string LogFor(string attemptId, string runner)
    {
        var c = new AttemptChain();
        c.Header(attemptId, runner, "Runner", "test", "Any%", "s-0123456789ab", "h", "seed", DateTime.UtcNow);
        c.Step(1000, -1, true, 1, 2, 3);
        c.End(1100, "finished", 1000);
        return c.Text + AttemptChain.ReportMarker + "\n" + Report();
    }

    private static string[] Ids(JsonObject answer, string list) =>
        answer[list].AsArray().Select(n => n.GetValue<string>()).ToArray();

    [Fact]
    public async Task ExistsCheck_NamesEachOnce_AndIsCapped()
    {
        // The plugin's light check (src/Data/SentAttempts.ExistsMeaning, T-0266):
        // not an attempt id = gone, each id once in the order asked, empty
        // names skipped; no ids or too many is a 400, never a 404 (a 404
        // tells the plugin the site predates the check).
        var a = await _http.GetFromJsonAsync<JsonObject>("/api/attempts/exists?ids=a-00000000000000fe,,../x,a-00000000000000fe");
        Assert.Empty(Ids(a, "there"));
        Assert.Equal(new[] { "a-00000000000000fe", "../x" }, Ids(a, "gone"));
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync("/api/attempts/exists")).StatusCode);
        string many = string.Join(",", Enumerable.Range(0, Attempts.MaxExistIds + 1).Select(i => "a-" + i.ToString("x16")));
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync("/api/attempts/exists?ids=" + many)).StatusCode);
        string max = string.Join(",", Enumerable.Range(0, Attempts.MaxExistIds).Select(i => "a-" + i.ToString("x16")));
        Assert.Equal(Attempts.MaxExistIds, Ids(await _http.GetFromJsonAsync<JsonObject>("/api/attempts/exists?ids=" + max), "gone").Length);
    }

    [Fact]
    public async Task AnOfflineLog_IsTaken_Amber()
    {
        string token = await Register(Runner);
        var c = Chain(5, nonce: null);
        var up = await Post(token, "/api/attempts/" + Id + "/log", new StringContent(c.Text, Encoding.UTF8, "text/plain"));
        Assert.Equal(HttpStatusCode.OK, up.StatusCode);
        Assert.Equal("amber", (await up.Content.ReadFromJsonAsync<JsonObject>())["verdict"].GetValue<string>());

        // A log naming someone else, a damaged log, a bad id.
        string other = await Register("r-00000000000000bb");
        var stolen = await Post(other, "/api/attempts/a-00000000000000ff/log", new StringContent(c.Text.Replace(Id, "a-00000000000000ff"), Encoding.UTF8, "text/plain"));
        Assert.Equal(HttpStatusCode.BadRequest, stolen.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(token, "/api/attempts/a-00000000000000fe/log", new StringContent("forest-attempt 1\nnope\n", Encoding.UTF8, "text/plain"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(token, "/api/attempts/a-..%2F..%2Fx/log", new StringContent(c.Text, Encoding.UTF8, "text/plain"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(null, "/api/attempts/" + Id + "/log", new StringContent(c.Text, Encoding.UTF8, "text/plain"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/attempts/a-00000000000000fe")).StatusCode);
    }

    private async Task<HttpStatusCode> AdminCall(HttpMethod method, string path)
    {
        var msg = new HttpRequestMessage(method, path);
        msg.Headers.Add("X-Admin-Token", "admin-secret");
        return (await _http.SendAsync(msg)).StatusCode;
    }

    [Fact]
    public async Task AnotherMod_Red_AllowedByAnAdmin_TheVerdictFollows()
    {
        string token = await Register(Runner);
        string log = Chain(5, nonce: null).Text + AttemptChain.ReportMarker + "\n" + Report(r => r.OtherPlugins.Add("Other 1.0 (other.dll)"));
        var up = await Post(token, "/api/attempts/" + Id + "/log", new StringContent(log, Encoding.UTF8, "text/plain"));
        var answer = await up.Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal("red", answer["verdict"].GetValue<string>());
        Assert.Contains(answer["why"].AsArray(), w => w.GetValue<string>().Contains("Other 1.0"));

        // Listed for the admins, allowed: the receipt's amber (offline) is what is left.
        var list = await AdminGet("/api/admin/allowed");
        Assert.Contains(list.AsArray(), x => x["kind"].GetValue<string>() == "mod" && x["text"].GetValue<string>() == "Other 1.0 (other.dll)" && !x["allowed"].GetValue<bool>());
        string q = "/api/admin/allowed?kind=mod&text=" + Uri.EscapeDataString("Other 1.0 (other.dll)");
        Assert.Equal(HttpStatusCode.OK, await AdminCall(HttpMethod.Post, q));
        // A reset: its runner's to see (T-0650) - asked with their token.
        var view = await ViewAs(token, Id);
        Assert.Equal("amber", view["verdict"].GetValue<string>());
        Assert.Contains(view["findings"].AsArray(), f => f["level"].GetValue<string>() == "allowed");
        Assert.Equal(HttpStatusCode.BadRequest, await AdminCall(HttpMethod.Post, "/api/admin/allowed?kind=nope&text=x"));

        // Taken off the list: red again.
        Assert.Equal(HttpStatusCode.OK, await AdminCall(HttpMethod.Delete, q));
        Assert.Equal("red", (await ViewAs(token, Id))["verdict"].GetValue<string>());
        Assert.Equal(HttpStatusCode.Forbidden, (await _http.GetAsync("/api/admin/allowed")).StatusCode);

        // The page: the app; a reset is private, so no link preview names it (T-0650).
        string page = await _http.GetStringAsync("/attempt/" + Id);
        Assert.DoesNotContain("Any% attempt by Runner", page);
        Assert.Contains("/attempt.js?v=", page);
        Assert.Contains("<title>Forest Overlay</title>", await _http.GetStringAsync("/attempt/a-00000000000000fe"));
    }

    private async Task<JsonObject> ViewAs(string token, string id)
    {
        var msg = new HttpRequestMessage(HttpMethod.Get, "/api/attempts/" + id);
        msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var r = await _http.SendAsync(msg);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return await r.Content.ReadFromJsonAsync<JsonObject>();
    }

    // T-0650 (author, 2026-12-12): a finished attempt is public; a reset or
    // unfinished one only its runner and the admins see - everyone else gets
    // the same 404 as for no attempt.
    [Fact]
    public async Task ResetAttempt_PrivateToItsRunnerAndAdmins_FinishedPublic()
    {
        string token = await Register(Runner), other = await Register("r-00000000000000bb");
        string reset = Chain(5, nonce: null).Text + AttemptChain.ReportMarker + "\n" + Report();
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + Id + "/log", new StringContent(reset, Encoding.UTF8, "text/plain"))).StatusCode);
        string code = AttemptChain.Read(reset).Steps[0].Code;

        foreach (string path in new[] { "/api/attempts/" + Id, "/api/attempts/" + Id + "/log", "/api/attempts/" + Id + "/code/" + code })
        {
            var anon = await _http.GetAsync(path);
            Assert.Equal(HttpStatusCode.NotFound, anon.StatusCode);
            var asOther = new HttpRequestMessage(HttpMethod.Get, path);
            asOther.Headers.Authorization = new AuthenticationHeaderValue("Bearer", other);
            Assert.Equal(HttpStatusCode.NotFound, (await _http.SendAsync(asOther)).StatusCode);
            var asRunner = new HttpRequestMessage(HttpMethod.Get, path);
            asRunner.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(asRunner)).StatusCode);
            var asAdmin = new HttpRequestMessage(HttpMethod.Get, path);
            asAdmin.Headers.Add("X-Admin-Token", "admin-secret");
            Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(asAdmin)).StatusCode);
        }
        // The same answer as a missing one (the plugin's gone check reads it), and
        // the light check still lists it as there - it is not deleted.
        Assert.Equal("no such attempt", (await (await _http.GetAsync("/api/attempts/" + Id)).Content.ReadFromJsonAsync<JsonObject>())["error"].GetValue<string>());
        Assert.Equal(new[] { Id }, Ids(await _http.GetFromJsonAsync<JsonObject>("/api/attempts/exists?ids=" + Id), "there"));

        // A finished one: public, as before.
        const string Done = "a-00000000000000d1";
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + Done + "/log", new StringContent(LogFor(Done, Runner), Encoding.UTF8, "text/plain"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/api/attempts/" + Done)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/api/attempts/" + Done + "/log")).StatusCode);
        Assert.Contains("attempt by Runner", await _http.GetStringAsync("/attempt/" + Done));
    }

    [Fact]
    public async Task SignedInBrowser_SeesItsRunnersPrivateAttempt_CodeOnceSignOutEnds()
    {
        string token = await Register(Runner), other = await Register("r-00000000000000bb");
        string reset = Chain(5, nonce: null).Text + AttemptChain.ReportMarker + "\n" + Report();
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + Id + "/log", new StringContent(reset, Encoding.UTF8, "text/plain"))).StatusCode);

        // A code needs the game's token.
        Assert.Equal(HttpStatusCode.Unauthorized, (await Bare().PostAsync("/api/runner/signin", null)).StatusCode);
        string mine = await SignIn(token), theirs = await SignIn(other);
        Assert.StartsWith("forest_runner=", mine);

        Assert.Equal(HttpStatusCode.OK, (await GetWithCookie("/api/attempts/" + Id, mine)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetWithCookie("/api/attempts/" + Id + "/log", mine)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await GetWithCookie("/api/attempts/" + Id, theirs)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await GetWithCookie("/api/attempts/" + Id, "forest_runner=fr_madeup")).StatusCode);
        var meNow = await (await GetWithCookie("/api/me", mine)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(Runner, meNow["runner"].GetValue<string>());
        Assert.Null((await Bare().GetFromJsonAsync<JsonObject>("/api/me"))["runner"]);

        // A code is spent once.
        var codeReq = new HttpRequestMessage(HttpMethod.Post, "/api/runner/signin");
        codeReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        string code = (await (await Bare().SendAsync(codeReq)).Content.ReadFromJsonAsync<JsonObject>())["code"].GetValue<string>();
        Assert.Equal(HttpStatusCode.OK, (await Bare().PostAsJsonAsync("/api/signin", new { code })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Bare().PostAsJsonAsync("/api/signin", new { code })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Bare().PostAsJsonAsync("/api/signin", new { code = "fs_madeup" })).StatusCode);

        // Signing out ends the session on the site, not just in the browser.
        var outReq = new HttpRequestMessage(HttpMethod.Post, "/api/signout");
        outReq.Headers.Add("Cookie", mine);
        Assert.Equal(HttpStatusCode.OK, (await Bare().SendAsync(outReq)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await GetWithCookie("/api/attempts/" + Id, mine)).StatusCode);
    }

    [Fact]
    public async Task SpeedrunComSignIn_SeesTheLinkedGamesPrivateAttempts_KeyNeverKept()   // T-0653
    {
        var fake = new FakeSpeedrun();
        _factory.Services.GetRequiredService<SpeedrunProfile>().Http = new HttpClient(fake);
        string token = await Register(Runner), stranger = await Register("r-00000000000000bb");
        string reset = Chain(5, nonce: null).Text + AttemptChain.ReportMarker + "\n" + Report();
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + Id + "/log", new StringContent(reset, Encoding.UTF8, "text/plain"))).StatusCode);

        // Not linked yet: a good key names the account but signs nobody in.
        var early = await Bare().PostAsJsonAsync("/api/src/signin", new { key = "goodkey1" });
        Assert.Equal(HttpStatusCode.NotFound, early.StatusCode);
        Assert.Contains("Denis", (await early.Content.ReadFromJsonAsync<JsonObject>())["error"].GetValue<string>());
        // Linking needs a browser the game signed in.
        Assert.Equal(HttpStatusCode.Unauthorized, (await Bare().PostAsJsonAsync("/api/src/link", new { key = "goodkey1" })).StatusCode);

        string game = await SignIn(token);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendWithCookie(HttpMethod.Post, "/api/src/link", game, new { key = "badkey" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendWithCookie(HttpMethod.Post, "/api/src/link", game, new { key = "goodkey1" })).StatusCode);
        var meGame = await (await GetWithCookie("/api/me", game)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal("Denis", meGame["src"]["name"].GetValue<string>());
        // The game reads its link with its token (T-0750): the name, nothing for another install.
        var linked = await GameSrc(token);
        Assert.True(linked["linked"].GetValue<bool>());
        Assert.Equal("Denis", linked["name"].GetValue<string>());
        Assert.False((await GameSrc(stranger))["linked"].GetValue<bool>());
        Assert.Equal(HttpStatusCode.Unauthorized, (await Bare().GetAsync("/api/runner/src")).StatusCode);

        // "Sign in as X?" names the linked account, as the account page does.
        var codeReq = new HttpRequestMessage(HttpMethod.Post, "/api/runner/signin");
        codeReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        string code = (await (await Bare().SendAsync(codeReq)).Content.ReadFromJsonAsync<JsonObject>())["code"].GetValue<string>();
        var who = await (await Bare().PostAsJsonAsync("/api/signin/who", new { code })).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal("Denis", who["name"].GetValue<string>());

        // Another browser, no game: the key signs it in and the runner's private attempt opens.
        Assert.Equal(HttpStatusCode.BadRequest, (await Bare().PostAsJsonAsync("/api/src/signin", new { key = "badkey" })).StatusCode);
        var signed = await Bare().PostAsJsonAsync("/api/src/signin", new { key = "goodkey1" });
        Assert.Equal(HttpStatusCode.OK, signed.StatusCode);
        string browser = signed.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        Assert.Equal(HttpStatusCode.OK, (await GetWithCookie("/api/attempts/" + Id, browser)).StatusCode);
        var meBrowser = await (await GetWithCookie("/api/me", browser)).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(Runner, meBrowser["runner"].GetValue<string>());
        Assert.False(meBrowser["canLink"].GetValue<bool>());

        // Another account sees nothing of it.
        string theirs = await SignIn(stranger);
        Assert.Equal(HttpStatusCode.OK, (await SendWithCookie(HttpMethod.Post, "/api/src/link", theirs, new { key = "goodkey2" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await GetWithCookie("/api/attempts/" + Id, theirs)).StatusCode);

        // Unlinking without a game (T-1283): a key sign-in drops its own account's link, nobody else's; signed out, nothing.
        Assert.Equal(HttpStatusCode.Unauthorized, (await Bare().DeleteAsync("/api/src/link")).StatusCode);
        string otherBrowser = (await Bare().PostAsJsonAsync("/api/src/signin", new { key = "goodkey2" })).Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        Assert.Equal(HttpStatusCode.OK, (await SendWithCookie(HttpMethod.Delete, "/api/src/link", otherBrowser, null)).StatusCode);
        Assert.False((await GameSrc(stranger))["linked"].GetValue<bool>());
        Assert.True((await GameSrc(token))["linked"].GetValue<bool>());
        Assert.Null((await (await GetWithCookie("/api/me", otherBrowser)).Content.ReadFromJsonAsync<JsonObject>())["runner"]);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendWithCookie(HttpMethod.Delete, "/api/src/link", otherBrowser, null)).StatusCode);

        // The key is nowhere in the database or the admin log.
        foreach (string f in Directory.GetFiles(_data, "forest.db*"))
            Assert.DoesNotContain("goodkey1", Encoding.Latin1.GetString(ReadShared(f)));

        // Unlinked: the speedrun.com browser loses the runner, and the key no longer signs in.
        Assert.Equal(HttpStatusCode.OK, (await SendWithCookie(HttpMethod.Delete, "/api/src/link", game, null)).StatusCode);
        Assert.False((await GameSrc(token))["linked"].GetValue<bool>());
        Assert.Equal(HttpStatusCode.NotFound, (await GetWithCookie("/api/attempts/" + Id, browser)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Bare().PostAsJsonAsync("/api/src/signin", new { key = "goodkey1" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetWithCookie("/api/attempts/" + Id, game)).StatusCode);   // the game's own sign-in stays

        // speedrun.com down: said so, not "bad key".
        fake.Down = true;
        Assert.Equal(HttpStatusCode.BadGateway, (await Bare().PostAsJsonAsync("/api/src/signin", new { key = "goodkey1" })).StatusCode);
        Assert.All(fake.Keys, k => Assert.Matches("^(goodkey1|goodkey2|badkey)$", k));
    }

    [Fact]
    public async Task GameLinksWithTheKey_NoBrowser_KeyNeverKept()   // T-1010 (decisions.md *The send's design*, option B)
    {
        var fake = new FakeSpeedrun();
        _factory.Services.GetRequiredService<SpeedrunProfile>().Http = new HttpClient(fake);
        string token = await Register(Runner);
        Assert.False((await GameSrc(token))["linked"].GetValue<bool>());

        // No token, a stranger's token: refused before speedrun.com is asked.
        Assert.Equal(HttpStatusCode.Unauthorized, (await Bare().PostAsJsonAsync("/api/runner/src", new { key = "goodkey1" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await GameLink("not-a-token", "goodkey1")).StatusCode);
        Assert.Empty(fake.Keys);

        // A key speedrun.com does not know: 400, nothing linked.
        Assert.Equal(HttpStatusCode.BadRequest, (await GameLink(token, "badkey")).StatusCode);
        Assert.False((await GameSrc(token))["linked"].GetValue<bool>());

        // The runner's key: linked, the name speedrun.com's.
        var ok = await GameLink(token, "goodkey1");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var body = await ok.Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal("Denis", body["name"].GetValue<string>());
        var linked = await GameSrc(token);
        Assert.True(linked["linked"].GetValue<bool>());
        Assert.Equal("Denis", linked["name"].GetValue<string>());
        // and the key then signs a browser in, as a browser link would
        Assert.Equal(HttpStatusCode.OK, (await Bare().PostAsJsonAsync("/api/src/signin", new { key = "goodkey1" })).StatusCode);

        // The key is nowhere in the database.
        foreach (string f in Directory.GetFiles(_data, "forest.db*"))
            Assert.DoesNotContain("goodkey1", Encoding.Latin1.GetString(ReadShared(f)));

        // speedrun.com down: 502, the link as it was.
        fake.Down = true;
        Assert.Equal(HttpStatusCode.BadGateway, (await GameLink(token, "goodkey2")).StatusCode);
        Assert.Equal("Denis", (await GameSrc(token))["name"].GetValue<string>());
    }

    /// The game's POST /api/runner/src with its token and the runner's key (T-1010).
    private Task<HttpResponseMessage> GameLink(string token, string key)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/runner/src");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        req.Content = JsonContent.Create(new { key });
        return Bare().SendAsync(req);
    }

    /// The database file read while the site still holds it open (Windows: File.ReadAllBytes shares read only and throws IOException on a file a connection has open).
    private static byte[] ReadShared(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var ms = new MemoryStream();
        fs.CopyTo(ms);
        return ms.ToArray();
    }

    /// speedrun.com's /api/v1/profile: goodkey1 = Denis, goodkey2 = Other, anything else 403.
    private sealed class FakeSpeedrun : HttpMessageHandler
    {
        public bool Down;
        public readonly List<string> Keys = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            if (Down) throw new HttpRequestException("down");
            Assert.Equal("https://www.speedrun.com/api/v1/profile", req.RequestUri.ToString());
            string key = req.Headers.GetValues("X-API-Key").Single();
            lock (Keys) Keys.Add(key);
            string body = key == "goodkey1" ? "{\"data\":{\"id\":\"src-denis\",\"names\":{\"international\":\"Denis\"}}}"
                        : key == "goodkey2" ? "{\"data\":{\"id\":\"src-other\",\"names\":{\"international\":\"Other\"}}}" : null;
            return Task.FromResult(body == null ? new HttpResponseMessage(HttpStatusCode.Forbidden)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }

    private Task<HttpResponseMessage> SendWithCookie(HttpMethod method, string path, string cookie, object body)
    {
        var req = new HttpRequestMessage(method, path);
        req.Headers.Add("Cookie", cookie);
        if (body != null) req.Content = JsonContent.Create(body);
        return Bare().SendAsync(req);
    }

    /// The game's GET /api/runner/src with its token (T-0750).
    private async Task<JsonObject> GameSrc(string token)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/runner/src");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var res = await Bare().SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return await res.Content.ReadFromJsonAsync<JsonObject>();
    }

    [Fact]
    public async Task SignInWho_NamesTheCodesRunner_WithoutSpendingIt()
    {
        string token = await Register(Runner);
        var codeReq = new HttpRequestMessage(HttpMethod.Post, "/api/runner/signin");
        codeReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        string code = (await (await Bare().SendAsync(codeReq)).Content.ReadFromJsonAsync<JsonObject>())["code"].GetValue<string>();

        for (int i = 0; i < 2; i++)   // asked twice: still good
        {
            var res = await Bare().PostAsJsonAsync("/api/signin/who", new { code });
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            Assert.False(res.Headers.Contains("Set-Cookie"));   // a question is no sign-in
            var who = await res.Content.ReadFromJsonAsync<JsonObject>();
            Assert.Equal(Runner, who["runner"].GetValue<string>());
            Assert.False(string.IsNullOrEmpty(who["name"].GetValue<string>()));
        }
        Assert.Equal(HttpStatusCode.OK, (await Bare().PostAsJsonAsync("/api/signin", new { code })).StatusCode);

        // Spent, made up, too long or missing: refused as /api/signin refuses it.
        foreach (string bad in new[] { code, "fs_madeup", new string('a', 65), null })
            Assert.Equal(HttpStatusCode.BadRequest, (await Bare().PostAsJsonAsync("/api/signin/who", new { code = bad })).StatusCode);
    }

    /// The game's sign-in: a code from the token, spent by the page; the session cookie ("name=value").
    private async Task<string> SignIn(string token)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/runner/signin");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var res = await Bare().SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        string code = (await res.Content.ReadFromJsonAsync<JsonObject>())["code"].GetValue<string>();
        var signed = await Bare().PostAsJsonAsync("/api/signin", new { code });
        Assert.Equal(HttpStatusCode.OK, signed.StatusCode);
        string set = signed.Headers.GetValues("Set-Cookie").Single();
        Assert.Contains("httponly", set.ToLowerInvariant());
        Assert.Contains("samesite=lax", set.ToLowerInvariant());
        return set.Split(';')[0];
    }

    // The factory's client keeps cookies; these tests send the one they mean.
    private HttpClient _bare;
    private HttpClient Bare() => _bare ??= _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { HandleCookies = false });

    private Task<HttpResponseMessage> GetWithCookie(string path, string cookie)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, path);
        req.Headers.Add("Cookie", cookie);
        return Bare().SendAsync(req);
    }

    // --- security audit (2026-10-04) -------------------------------------------------

    private static string AId(int n) => "a-" + n.ToString("x16");

    /// A short reset's log (a few steps), offline, at a fixed time.
    private static string ResetLog(string id, string runner = Runner)
    {
        var c = new AttemptChain();
        c.Header(id, runner, "Runner", "test", "Any%", "s-0123456789ab", "h", "seed", new DateTime(2026, 10, 4, 12, 0, 0, DateTimeKind.Utc));
        for (int s = 1; s <= 3; s++) c.Step(s * 1000L, -1, true, s, 0, 0);
        c.End(3100, "reset", -1);
        return c.Text;
    }

    [Fact]
    public void LoadsView_TheTimerWithoutTheLoads_NullForOlderLogs()
    {
        var c = new AttemptChain();
        c.Header(AId(1), Runner, "Runner", "test", "Any%", "s-0123456789ab", "h", "seed", new DateTime(2026, 10, 4, 12, 0, 0, DateTimeKind.Utc));
        c.Step(1000, 0, true, 0, 0, 0);
        c.Load(12000, 10500, 9800);
        c.End(20000, "finished", 19000);
        var node = System.Text.Json.JsonSerializer.SerializeToNode(Attempts.LoadsView(AttemptChain.Read(c.Text)))!;
        Assert.Equal(1, node["count"]!.GetValue<int>());
        Assert.Equal(10500, node["realMs"]!.GetValue<long>());
        Assert.Equal(9800, node["timedMs"]!.GetValue<long>());
        Assert.Equal(9200, node["lrtMs"]!.GetValue<long>());
        Assert.Null(Attempts.LoadsView(AttemptChain.Read(ResetLog(AId(2)))));
    }

    [Fact]
    public void DailyCaps_PerRunner_CountsAndBytes_ResetAfterADay()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            long now = Issued;
            var a = new Attempts(new Store(dir), dir, () => now) { MaxAttemptsPerDay = 3 };
            const string Other = "r-00000000000000bb";

            // Three logs a day: the fourth is refused - 413, which the plugin
            // sets aside without retrying - and nothing of it is stored.
            for (int i = 1; i <= 3; i++) Assert.Equal(200, a.Log(Runner, AId(i), ResetLog(AId(i))).Status);
            var refused = a.Log(Runner, AId(4), ResetLog(AId(4)));
            Assert.Equal(413, refused.Status);
            Assert.Contains("daily limit", System.Text.Json.JsonSerializer.Serialize(refused.Body));
            Assert.Equal(UploadOutcome.Refused, SiteProtocol.Classify(refused.Status));
            Assert.Null(a.View(AId(4)));
            Assert.Null(a.LogText(AId(4)));
            // A stored log sent again is still answered; another runner is not held.
            Assert.Equal(200, a.Log(Runner, AId(1), ResetLog(AId(1))).Status);
            Assert.Equal(200, a.Log(Other, AId(5), ResetLog(AId(5), Other)).Status);

            // Starts are capped the same way (the attempt then runs offline).
            for (int i = 6; i <= 8; i++) Assert.Equal(200, a.Start(Other, AId(i), "Any%", "").Status);
            Assert.Equal(413, a.Start(Other, AId(9), "Any%", "").Status);
            Assert.Equal(UploadOutcome.Refused, SiteProtocol.Classify(413));

            // A day later there is room again.
            now += Attempts.DayMs + 1;
            Assert.Equal(200, a.Log(Runner, AId(4), ResetLog(AId(4))).Status);
            Assert.Equal(200, a.Start(Other, AId(9), "Any%", "").Status);

            // The byte cap: two logs' worth a day.
            now += Attempts.DayMs + 1;
            a.MaxAttemptsPerDay = 1000;
            a.MaxLogBytesPerDay = Encoding.UTF8.GetByteCount(ResetLog(AId(10))) * 2;
            Assert.Equal(200, a.Log(Runner, AId(10), ResetLog(AId(10))).Status);
            Assert.Equal(200, a.Log(Runner, AId(11), ResetLog(AId(11))).Status);
            Assert.Equal(413, a.Log(Runner, AId(12), ResetLog(AId(12))).Status);

            // The defaults leave heavy real use far below: thousands of
            // resets a day and gigabytes of logs.
            var fresh = new Attempts(new Store(dir), dir);
            Assert.True(fresh.MaxAttemptsPerDay >= 5_000);
            Assert.True(fresh.MaxLogBytesPerDay >= 2L * 1024 * 1024 * 1024);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void View_JudgesALogOnce_UntilTheAllowListOrTheAttemptChanges()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var a = new Attempts(new Store(dir), dir, () => Issued);
            string log = ResetLog(AId(1)) + AttemptChain.ReportMarker + "\n" + Report(r => r.OtherPlugins.Add("Other 1.0 (other.dll)"));
            Assert.Equal(200, a.Log(Runner, AId(1), log).Status);

            // A running attempt has no log to judge.
            Assert.Equal(200, a.Start(Runner, AId(2), "Any%", "").Status);
            a.View(AId(2));
            Assert.Equal(0, a.LogsJudged);

            string V(object view) => System.Text.Json.JsonSerializer.SerializeToNode(view)!["verdict"]!.GetValue<string>();
            Assert.Equal("red", V(a.View(AId(1))));
            for (int i = 0; i < 5; i++) Assert.Equal("red", V(a.View(AId(1))));
            Assert.Equal(1, a.LogsJudged);

            // The admins allow the mod: judged again, the verdict follows.
            a.Allow("mod", "Other 1.0 (other.dll)", "admin");
            Assert.Equal("amber", V(a.View(AId(1))));
            Assert.Equal("amber", V(a.View(AId(1))));
            Assert.Equal(2, a.LogsJudged);
            a.Disallow("mod", "Other 1.0 (other.dll)");
            Assert.Equal("red", V(a.View(AId(1))));
            Assert.Equal(3, a.LogsJudged);

            // Deleted, then the same id's log again: the new one is judged.
            Assert.True(a.Delete(AId(1)));
            Assert.Null(a.View(AId(1)));
            Assert.Equal(200, a.Log(Runner, AId(1), ResetLog(AId(1))).Status);
            Assert.Equal("amber", V(a.View(AId(1))));   // offline, no report
            Assert.Equal(4, a.LogsJudged);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void Board_AskedForByManyAfterAStart_JudgesEachLogOnce()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new Store(dir);
            var categories = new Categories(store);
            Assert.Null(categories.Save("any", new RunCategory { Id = "any", Name = "Any%", Status = "published" }.Format(), "admin").error);
            var before = new Attempts(store, dir, () => Issued, categories);
            const int logs = 20, visitors = 8;
            for (int i = 1; i <= logs; i++) Assert.Equal(200, before.Log(Runner, AId(i), FinishedLog(AId(i), "any", 1_000 + i)).Status);

            var a = new Attempts(store, dir, () => Issued, categories);   // the site after a deploy: nothing judged yet
            using var together = new Barrier(visitors);
            var asks = Enumerable.Range(0, visitors).Select(_ => new Thread(() => { together.SignalAndWait(); a.CategoryBoardView("any", null, null, null); })).ToList();
            asks.ForEach(t => t.Start());
            asks.ForEach(t => t.Join());
            Assert.Equal(logs, a.LogsJudged);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public async Task DailyCap_AnsweredOverHttp_As413()
    {
        _factory.Services.GetRequiredService<Attempts>().MaxAttemptsPerDay = 1;
        string token = await Register(Runner);
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + AId(1) + "/log", new StringContent(ResetLog(AId(1)), Encoding.UTF8, "text/plain"))).StatusCode);
        var r = await Post(token, "/api/attempts/" + AId(2) + "/log", new StringContent(ResetLog(AId(2)), Encoding.UTF8, "text/plain"));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, r.StatusCode);
        Assert.Contains("daily limit", (await r.Content.ReadFromJsonAsync<JsonObject>())["error"].GetValue<string>());
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts", JsonContent.Create(new { attempt = AId(3), category = "Any%", spot = "" }))).StatusCode);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await Post(token, "/api/attempts", JsonContent.Create(new { attempt = AId(4), category = "Any%", spot = "" }))).StatusCode);
    }

    private async Task<JsonNode> AdminGet(string path)
    {
        var msg = new HttpRequestMessage(HttpMethod.Get, path);
        msg.Headers.Add("X-Admin-Token", "admin-secret");
        var r = await _http.SendAsync(msg);
        return await r.Content.ReadFromJsonAsync<JsonNode>();
    }

    // --- the official runs (T-0223) ------------------------------------------------

    /// A finished (or reset) attempt: a step a second up to `endMs`, the
    /// site's start code folded at `nonceMs` when there is one (none:
    /// offline).
    private static string FinishedLog(string id, string category, long timerMs, string reason = "finished", string runner = Runner, string report = null,
                                      string nonce = null, long nonceMs = 300, long endMs = 3100, bool marks = false, string flag = null, int version = 0)
    {
        var c = new AttemptChain();
        c.Header(id, runner, "Runner", "test", category, "", "h", "seed", new DateTime(2026, 10, 4, 12, 0, 0, DateTimeKind.Utc));
        for (int s = 1; s * 1000L <= endMs; s++)
        {
            if (nonce != null && nonceMs < s * 1000L) { c.Nonce(nonceMs, nonce); nonce = null; }
            c.Step(s * 1000L, s * 1000L, true, s, 0, 0);
        }
        if (nonce != null) c.Nonce(nonceMs, nonce);
        if (marks) { c.Mark(3010, 2400, "cave-enter-cave06", 1); c.Mark(3020, 2800, "cave-exit-cave06", 1); c.Mark(3030, 2900, "cave-enter-cave06", 2); }
        if (flag != null) c.Flag(3050, flag);
        c.End(endMs, reason, timerMs);
        return c.Text + AttemptChain.ReportMarker + "\n" + In(report ?? Report(), category, version);   // a clean report unless given one
    }

    /// The report with its category line, as the tool writes it (version 0: a
    /// tool that knows only the run spot's name).
    private static string In(string report, string category, int version = 0)
    {
        var r = RunReport.Parse(report);
        r.Category = category.Length > 0 ? RunCategory.Slug(category) : "";
        r.CategoryVersion = version;
        return r.Format();
    }

    /// The site's start code for a new attempt, over HTTP.
    private async Task<string> StartOnline(string token, string id, string category)
    {
        var r = await Post(token, "/api/attempts", JsonContent.Create(new { attempt = id, category, spot = "" }));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<JsonObject>())!["nonce"]!.GetValue<string>();
    }

    /// The same, straight from an Attempts.
    private static string StartOnline(Attempts a, string runner, string id) =>
        System.Text.Json.JsonSerializer.SerializeToNode(a.Start(runner, id, "any-normal", "").Body)!["nonce"]!.GetValue<string>();

    private async Task PutCategory(string id, string name, string status)
    {
        var c = new RunCategory { Id = id, Name = name, Status = status, Difficulty = "normal" };
        var put = new HttpRequestMessage(HttpMethod.Put, "/api/admin/categories/" + id) { Content = new StringContent(c.Format(), Encoding.UTF8) };
        put.Headers.Add("X-Admin-Token", "admin-secret");
        Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(put)).StatusCode);
    }

    private const string Runner2 = "r-00000000000000bb";
    private const string Mod = "Other 1.0 (other.dll)";

    [Fact]
    public async Task MeBest_TheSignedInRunnersPlaces_AsTheBoardsGiveThem()   // T-1283
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _http.GetAsync("/api/me/best")).StatusCode);
        string token = await Register(Runner), token2 = await Register(Runner2);
        string mine = await SignIn(token), theirs = await SignIn(token2);
        async Task<List<string>> Best(string cookie, string query = "")
        {
            var r = await GetWithCookie("/api/me/best" + query, cookie);
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            return (await r.Content.ReadFromJsonAsync<JsonArray>())!.Select(b =>
                (string)b!["kind"] + "|" + (string)b["href"] + "|" + (string)b["name"] + "|" + (string)b["difficulty"] + "|" + (long)b["ms"] + "|" + (int)b["place"]).ToList();
        }
        Assert.Empty(await Best(mine));

        async Task Up(string t, int n, string category, long timerMs, string runner, string reason = "finished", string flag = null) =>
            Assert.Equal(HttpStatusCode.OK, (await Post(t, "/api/attempts/" + AId(n) + "/log",
                new StringContent(FinishedLog(AId(n), category, timerMs, reason, runner, null, await StartOnline(t, AId(n), category), flag: flag), Encoding.UTF8, "text/plain"))).StatusCode);
        await Up(token, 1, "any-normal", 2_900, Runner);
        await Up(token, 2, "any-normal", 2_600, Runner);
        await Up(token, 3, "any-normal", 1_000, Runner, "reset");
        await Up(token, 4, "secret-draft", 1_500, Runner);
        await Up(token2, 5, "any-normal", 2_000, Runner2);
        await PutCategory("secret-draft", "Secret Draft", "draft");
        await PutCategory("any-normal", "Any% - Normal", "published");

        // The best finished run and its place; a reset and a draft category are nowhere.
        Assert.Equal(new[] { "run|/attempt/" + AId(2) + "|Any% - Normal||2600|2" }, await Best(mine));
        Assert.Equal(new[] { "run|/attempt/" + AId(5) + "|Any% - Normal||2000|1" }, await Best(theirs));

        // The game sends a new-game run as a spot's run too: the category stands once, and one with
        // only a run that is NOT VALID (the bridge was on) nowhere. A spot of the runner's own stays.
        await Up(token, 6, "bridge-only", 1_200, Runner, flag: "the test bridge is on");
        await PutCategory("bridge-only", "Bridge Only", "published");
        foreach (string id in new[] { OwnRunData.SegmentId("any-normal"), OwnRunData.SegmentId("bridge-only"), "s-0123456789ab" })
        {
            var seg = new Segment { Id = id, Name = id, Category = "Test" };
            seg.Start = new Trigger { Kind = TriggerKind.Zone, Position = new UnityEngine.Vector3(0, 0, 0), Radius = 3 };
            seg.End = new Trigger { Kind = TriggerKind.Zone, Position = new UnityEngine.Vector3(0, 0, 40), Radius = 3 };
            var run = new Attempt { AnchorLabel = id, Route = seg.RouteFingerprint(), Duration = 1.2f, Completed = true, RunnerId = Runner, RunnerName = "Runner",
                                    RecordedUtc = new DateTime(2026, 10, 4, 12, 0, 0, DateTimeKind.Utc) };
            for (int i = 0; i <= 10; i++) run.Samples.Add(new RunSample { T = 0.12f * i, P = new UnityEngine.Vector3(0, 0, 4 * i), Speed = 6 });
            var b = new SegmentBundle { Segment = seg, Exported = "now", PluginVersion = "test" };
            b.Attempts.Add(AttemptFormat.Write(run));
            var sent = await Post(token, "/api/runs", new StringContent(b.Write(), Encoding.UTF8, "text/plain"));
            Assert.Single((await sent.Content.ReadFromJsonAsync<JsonObject>())!["added"]!.AsArray());
        }
        Assert.Equal(new[] { "run|/attempt/" + AId(2) + "|Any% - Normal||2600|2", "spot|/spot/s-0123456789ab|s-0123456789ab||1200|1" }, await Best(mine));
        // A spot's own page asks for that spot alone, a new-game one's too.
        foreach (string id in new[] { OwnRunData.SegmentId("any-normal"), "s-0123456789ab" })
        {
            Assert.Equal(new[] { "spot|/spot/" + id + "|" + id + "||1200|1" }, await Best(mine, "?spot=" + id));
            Assert.Empty(await Best(theirs, "?spot=" + id));
        }
    }

    [Fact]
    public async Task Official_OnlyPublished_EachRunnersBest_RecentAndAverage_RedRunsOnlyOnceAllowed_DraftsNeverNamed()
    {
        string token = await Register(Runner), token2 = await Register(Runner2);
        // Online, short enough that the start code covers it: green. (The
        // log reaches the site at once, so a run is a few seconds long.)
        async Task Up(string t, int n, string category, long timerMs, string reason = "finished", string runner = Runner, string report = null, int version = 0) =>
            Assert.Equal(HttpStatusCode.OK, (await Post(t, "/api/attempts/" + AId(n) + "/log",
                new StringContent(FinishedLog(AId(n), category, timerMs, reason, runner, report, await StartOnline(t, AId(n), category), version: version),
                                  Encoding.UTF8, "text/plain"))).StatusCode);
        await Up(token, 1, "any-normal", 2_900);
        await Up(token, 2, "any-normal", 2_000);
        await Up(token, 3, "any-normal", 1_000, "reset");          // a reset is not a run
        await Up(token, 4, "Any% - Normal", 2_600);                 // a run spot's `run = ` by name
        await Up(token, 5, "secret-draft", 1_500, version: 1);   // its exact version: a draft judges no other
        await Up(token, 6, "any-normal", 800, report: Report(r => r.OtherPlugins.Add(Mod)));   // problems found: red
        await Up(token2, 7, "any-normal", 2_500, runner: Runner2);

        // Nothing published (the live site today): an empty list, no category named.
        Assert.Equal("[]", await _http.GetStringAsync("/api/official"));
        await PutCategory("secret-draft", "Secret Draft", "draft");
        await PutCategory("any-normal", "Any% - Normal", "draft");
        Assert.Equal("[]", await _http.GetStringAsync("/api/official"));

        await PutCategory("any-normal", "Any% - Normal", "published");
        string text = await _http.GetStringAsync("/api/official");
        foreach (string hidden in new[] { "secret", "Secret Draft", "manhunt", AId(3), AId(5) })
            Assert.DoesNotContain(hidden, text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(AId(6), text);        // the red run is not listed (nor in a runner's recent runs)
        var cat = Assert.Single(JsonNode.Parse(text)!.AsArray())!;
        Assert.Equal(("any-normal", "Any% - Normal", 2), ((string)cat["id"], (string)cat["name"], (int)cat["count"]));
        var runs = cat["runs"]!.AsArray();
        // One row per runner: the fastest accepted run.
        Assert.Equal(new[] { AId(2), AId(7) }, runs.Select(r => (string)r!["id"]));
        Assert.Equal(new long[] { 2_000, 2_500 }, runs.Select(r => (long)r!["timerMs"]));
        Assert.All(runs, r => Assert.EndsWith("Z", (string)r!["at"]));
        // Recent runs and their average: A's accepted runs (1, 2, 4), B's one.
        Assert.Equal(new[] { AId(1), AId(2), AId(4) }, runs[0]!["recent"]!.AsArray().Select(r => (string)r!["id"]).OrderBy(x => x));
        Assert.Equal(2_500, (long)runs[0]!["avgMs"]);
        Assert.Equal(new[] { AId(7) }, runs[1]!["recent"]!.AsArray().Select(r => (string)r!["id"]));
        Assert.Equal(2_500, (long)runs[1]!["avgMs"]);

        // The moderators allow the mod: the run is cleared, and tops the board.
        string q = "/api/admin/allowed?kind=mod&text=" + Uri.EscapeDataString(Mod);
        Assert.Equal(HttpStatusCode.OK, await AdminCall(HttpMethod.Post, q));
        runs = JsonNode.Parse(await _http.GetStringAsync("/api/official"))!.AsArray()[0]!["runs"]!.AsArray();
        Assert.Equal(new[] { AId(6), AId(7) }, runs.Select(r => (string)r!["id"]));
        // Taken off the list: gone again.
        Assert.Equal(HttpStatusCode.OK, await AdminCall(HttpMethod.Delete, q));
        runs = JsonNode.Parse(await _http.GetStringAsync("/api/official"))!.AsArray()[0]!["runs"]!.AsArray();
        Assert.Equal(new[] { AId(2), AId(7) }, runs.Select(r => (string)r!["id"]));

        // T-0456. Offline (no site start code), fastest of all: amber, never
        // listed, and cannot be approved.
        Assert.Equal(HttpStatusCode.OK, (await Post(token2, "/api/attempts/" + AId(8) + "/log",
            new StringContent(FinishedLog(AId(8), "any-normal", 500, runner: Runner2), Encoding.UTF8, "text/plain"))).StatusCode);
        Assert.Equal("amber", (string)(await AdminGet("/api/attempts/" + AId(8)))["verdict"]);
        Assert.Equal(HttpStatusCode.Conflict, await AdminCall(HttpMethod.Post, "/api/admin/attempts/" + AId(8) + "/approve"));
        // Online, but a final timer longer than the attempt it ran in (an
        // invented log): amber by the site's own check (T-0476), never
        // listed, cannot be approved.
        string n9 = await StartOnline(token2, AId(9), "any-normal");
        Assert.Equal(HttpStatusCode.OK, (await Post(token2, "/api/attempts/" + AId(9) + "/log",
            new StringContent(FinishedLog(AId(9), "any-normal", 9_000, runner: Runner2, nonce: n9), Encoding.UTF8, "text/plain"))).StatusCode);
        var v9 = await AdminGet("/api/attempts/" + AId(9));
        Assert.Equal("amber", (string)v9["verdict"]);
        Assert.Contains(v9["checks"]!.AsArray(), c => ((string)c!["text"]).Contains("final timer"));
        Assert.Contains("longer than the attempt", (string)v9["officialRefusal"]);
        Assert.Equal(HttpStatusCode.Conflict, await AdminCall(HttpMethod.Post, "/api/admin/attempts/" + AId(9) + "/approve"));
        // Online with a late start code: amber, listed only once approved by hand.
        string n10 = await StartOnline(token2, AId(10), "any-normal");
        Assert.Equal(HttpStatusCode.OK, (await Post(token2, "/api/attempts/" + AId(10) + "/log",
            new StringContent(FinishedLog(AId(10), "any-normal", 600, runner: Runner2, nonce: n10, nonceMs: 31_000, endMs: 31_100),
                              Encoding.UTF8, "text/plain"))).StatusCode);
        Assert.Equal("amber", (string)(await AdminGet("/api/attempts/" + AId(10)))["verdict"]);
        string Ids(JsonNode n) => string.Join(",", n.AsArray()[0]!["runs"]!.AsArray().Select(r => (string)r!["id"]));
        Assert.Equal(AId(2) + "," + AId(7), Ids(JsonNode.Parse(await _http.GetStringAsync("/api/official"))!));
        // T-0484: the admin page lists the amber attempt to approve - not the green or red ones, nor
        // the two the boards refuse (8, 9) - and the list is the admins' only.
        var approvals = (await AdminGet("/api/admin/attempts/approvals"))!.AsArray();
        var a10 = Assert.Single(approvals)!;
        Assert.Equal((AId(10), "amber", false, "any-normal", 600L), ((string)a10["id"], (string)a10["verdict"], (bool)a10["approved"],
                                                                     (string)a10["category"], (long)a10["finalTimerMs"]));
        Assert.Null(a10["approvedBy"]);
        Assert.Equal("Any% - Normal", (string)a10["categoryName"]);
        Assert.Equal(HttpStatusCode.Forbidden, (await _http.GetAsync("/api/admin/attempts/approvals")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, await AdminCall(HttpMethod.Post, "/api/admin/attempts/" + AId(10) + "/approve"));
        Assert.True((bool)(await AdminGet("/api/attempts/" + AId(10)))["approved"]);
        Assert.Equal(AId(10) + "," + AId(2), Ids(JsonNode.Parse(await _http.GetStringAsync("/api/official"))!));
        // Approved: listed as such, with who and when.
        a10 = Assert.Single((await AdminGet("/api/admin/attempts/approvals"))!.AsArray())!;
        Assert.True((bool)a10["approved"]);
        Assert.False(string.IsNullOrEmpty((string)a10["approvedBy"]));
        Assert.EndsWith("Z", (string)a10["approvedAt"]);
        Assert.Equal(HttpStatusCode.OK, await AdminCall(HttpMethod.Delete, "/api/admin/attempts/" + AId(10) + "/approve"));
        Assert.Equal(AId(2) + "," + AId(7), Ids(JsonNode.Parse(await _http.GetStringAsync("/api/official"))!));
        Assert.False((bool)Assert.Single((await AdminGet("/api/admin/attempts/approvals"))!.AsArray())!["approved"]);
        // A green one is not approved by hand (it needs none), a red one never.
        Assert.Equal(HttpStatusCode.Conflict, await AdminCall(HttpMethod.Post, "/api/admin/attempts/" + AId(2) + "/approve"));
        Assert.Equal(HttpStatusCode.Conflict, await AdminCall(HttpMethod.Post, "/api/admin/attempts/" + AId(6) + "/approve"));
        Assert.Equal(HttpStatusCode.NotFound, await AdminCall(HttpMethod.Post, "/api/admin/attempts/" + AId(99) + "/approve"));
        // Only a finished attempt: a reset is not a run.
        string n11 = await StartOnline(token2, AId(11), "any-normal");
        Assert.Equal(HttpStatusCode.OK, (await Post(token2, "/api/attempts/" + AId(11) + "/log",
            new StringContent(FinishedLog(AId(11), "any-normal", 600, "reset", Runner2, nonce: n11, nonceMs: 31_000, endMs: 31_100),
                              Encoding.UTF8, "text/plain"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, await AdminCall(HttpMethod.Post, "/api/admin/attempts/" + AId(11) + "/approve"));

        // Back to a draft: gone again.
        await PutCategory("any-normal", "Any% - Normal", "draft");
        Assert.Equal("[]", await _http.GetStringAsync("/api/official"));
    }

    // T-0292 (author, 2026-10-11 / 2026-12-12): a held-back attempt is judged on arrival but is on no
    // list; its page opens by the link; the release lists it, with the day it was shown.
    [Fact]
    public async Task HeldAttempt_NotOfficial_PageOpensByLink_ReleaseListsIt_AnUnmarkedOneAsToday()
    {
        string token = await Register(Runner), other = await Register(Runner2);
        await PutCategory("any-normal", "Any% - Normal", "published");
        async Task Up(string t, int n, long timerMs, bool hold, bool started = true, string runner = Runner)
        {
            string nonce = null;
            if (started)
            {
                var s = await Post(t, "/api/attempts", JsonContent.Create(new { attempt = AId(n), category = "any-normal", spot = "", hold }));
                nonce = (await s.Content.ReadFromJsonAsync<JsonObject>())!["nonce"]!.GetValue<string>();
            }
            // An attempt started offline has only its log: the mark rides in the query.
            Assert.Equal(HttpStatusCode.OK, (await Post(t, "/api/attempts/" + AId(n) + "/log" + (!started && hold ? "?hold=1" : ""),
                new StringContent(FinishedLog(AId(n), "any-normal", timerMs, "finished", runner, null, nonce), Encoding.UTF8, "text/plain"))).StatusCode);
        }
        string Ids() => string.Join(",", JsonNode.Parse(_http.GetStringAsync("/api/official").Result)!.AsArray()[0]!["runs"]!.AsArray().Select(r => (string)r!["id"]));
        async Task<JsonObject> Held(string t)
        {
            var m = new HttpRequestMessage(HttpMethod.Get, "/api/held");
            if (t != null) m.Headers.Authorization = new AuthenticationHeaderValue("Bearer", t);
            var r = await _http.SendAsync(m);
            return r.StatusCode == HttpStatusCode.OK ? await r.Content.ReadFromJsonAsync<JsonObject>() : null;
        }

        await Up(token, 1, 2_000, hold: true);                      // held, started online
        await Up(token, 2, 2_500, hold: false);                     // as today
        await Up(other, 3, 2_800, hold: false, runner: Runner2);    // another runner's, as today
        Assert.Equal(AId(2) + "," + AId(3), Ids());                 // the held one, though fastest, is not listed

        // Its page opens by the link (a finished attempt is public), says it is held, and no date yet.
        var view = await _http.GetFromJsonAsync<JsonObject>("/api/attempts/" + AId(1));
        Assert.True((bool)view!["held"]!);
        Assert.Null(view["heldUntil"]);
        Assert.Equal("green", (string)view["verdict"]);             // judged on arrival, as any
        Assert.False((bool)(await _http.GetFromJsonAsync<JsonObject>("/api/attempts/" + AId(2)))!["held"]!);
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/attempt/" + AId(1))).StatusCode);

        // The admins' approvals list tags a held amber one (a late start code) and not an unheld one.
        foreach (var (n, hold) in new[] { (5, true), (6, false) })
        {
            string nonce5 = (await (await Post(token, "/api/attempts", JsonContent.Create(new { attempt = AId(n), category = "any-normal", spot = "", hold })))
                .Content.ReadFromJsonAsync<JsonObject>())!["nonce"]!.GetValue<string>();
            Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + AId(n) + "/log", new StringContent(
                FinishedLog(AId(n), "any-normal", 600, nonce: nonce5, nonceMs: 31_000, endMs: 31_100), Encoding.UTF8, "text/plain"))).StatusCode);
        }
        var approvals = (await AdminGet("/api/admin/attempts/approvals")).AsArray();
        Assert.Equal(new[] { AId(5), AId(6) }, approvals.Select(x => (string)x!["id"]).OrderBy(x => x));
        Assert.All(approvals, x => Assert.Equal((string)x!["id"] == AId(5), (bool)x["held"]!));

        // An attempt started offline: the log's ?hold=1 holds it too.
        await Up(token, 4, 2_100, hold: true, started: false);
        Assert.Equal(AId(2) + "," + AId(3), Ids());
        Assert.True((bool)(await _http.GetFromJsonAsync<JsonObject>("/api/attempts/" + AId(4)))!["held"]!);

        // The count: the runner's own, the token's.
        Assert.Null(await Held(null));
        var counts = await Held(token);
        Assert.Equal((0, 3), ((int)counts!["runs"]!, (int)counts["attempts"]!));
        Assert.Equal((0, 0), ((int)(await Held(other))!["runs"]!, (int)(await Held(other))!["attempts"]!));

        // The release is the runner's: the other runner's releases nothing of theirs.
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(null, "/api/held/release", new StringContent(""))).StatusCode);
        var none = await (await Post(other, "/api/held/release", new StringContent(""))).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(0, (int)none!["attempts"]!);
        Assert.Equal(AId(2) + "," + AId(3), Ids());

        var rel = await (await Post(token, "/api/held/release", new StringContent(""))).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal((0, 3), ((int)rel!["runs"]!, (int)rel["attempts"]!));
        // The cached official list moves at once: the released ones are on it, fastest first.
        Assert.Equal(AId(1) + "," + AId(3), Ids());
        var after = await _http.GetFromJsonAsync<JsonObject>("/api/attempts/" + AId(1));
        Assert.False((bool)after!["held"]!);
        Assert.EndsWith("Z", (string)after["heldUntil"]);
        Assert.Equal((0, 0), ((int)(await Held(token))!["runs"]!, (int)(await Held(token))!["attempts"]!));
        // Again: nothing left to release.
        var again = await (await Post(token, "/api/held/release", new StringContent(""))).Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(0, (int)again!["attempts"]!);
    }

    // T-0484 (checker revise): an approved attempt stays on the admin list however many newer runs
    // came after it, so it can always be taken back.
    [Fact]
    public void ForApproval_KeepsAnOldApprovedAttempt_PastTheWindow()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            long now = Issued;
            var a = new Attempts(new Store(dir), dir, () => now) { ApprovalRead = 1 };
            // Online with a late start code: amber, approvable.
            string n1 = StartOnline(a, Runner, AId(1));
            Assert.Equal(200, a.Log(Runner, AId(1), FinishedLog(AId(1), "any-normal", 600, nonce: n1, nonceMs: 31_000, endMs: 31_100)).Status);
            Assert.True(a.Approve(AId(1), "mod").ok);
            // Two newer amber runs: the window of one holds only the newest.
            for (int i = 2; i <= 3; i++)
            {
                now += 1000;
                string n = StartOnline(a, Runner, AId(i));
                Assert.Equal(200, a.Log(Runner, AId(i), FinishedLog(AId(i), "any-normal", 600, nonce: n, nonceMs: 31_000, endMs: 31_100)).Status);
            }
            var list = System.Text.Json.JsonSerializer.SerializeToNode(a.ForApproval())!.AsArray();
            Assert.Equal(new[] { AId(3), AId(1) }, list.Select(x => (string)x!["id"]));
            Assert.True((bool)list[1]!["approved"]);
            Assert.Equal("mod", (string)list[1]!["approvedBy"]);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    // --- a run's page: splits, place, comparisons (T-1303) --------------------------

    [Theory]
    [InlineData("cave-exit-cave06|1", "Cave 6 exit")]
    [InlineData("cave-enter-cave06|2", "Cave 6 entry (2)")]
    [InlineData("cave-enter-underwatercave2|1", "Underwater Cave 2 entry")]
    [InlineData("timmy-pickup|1", "Found Timmy")]
    [InlineData("keycard-door-210|1", "Keycard door")]
    [InlineData("end-button|1", "End button")]
    [InlineData("built-log-cabin|1", "Built log cabin")]
    [InlineData("item-plane-axe|1", "Plane axe")]
    [InlineData("item-axe-crafted|1", "Crafted axe")]
    [InlineData("built-wall-ex|1", "Built wall")]
    [InlineData("built-ex-wall-chunk|1", "Built wall")]
    [InlineData("built-|1", "Built")]
    [InlineData("crafted-axe-crafted|1", "Crafted axe")]
    [InlineData("crafted-bomb-timed|2", "Crafted timed bomb (2)")]
    [InlineData("", "")]
    [InlineData("|1", "")]
    [InlineData("item-|1", "")]
    public void SplitName_InARunnersWords(string key, string name) => Assert.Equal(name, Attempts.SplitName(key));

    [Fact]
    public void SplitRows_TakeTheNearestMark_AndLeaveOutTheEnd()
    {
        var c = new AttemptChain();
        c.Header(AId(1), Runner, "Runner", "test", "any", "", "h", "seed", DateTime.UtcNow);
        c.Mark(1000, 990, "timmy-pickup", 1); c.Mark(1000, 1000, "cave-exit-cave01", 1);
        c.Split(1000, 0, 1005); c.Split(2000, 1, 2000); c.Split(3000, 2, 3000);
        c.End(3000, "finished", 3000);
        Assert.Equal(new[] { new Attempts.SplitRow(1005, "cave-exit-cave01|1"), new Attempts.SplitRow(2000, "") }, Attempts.SplitRows(AttemptChain.Read(c.Text)));
    }

    [Fact]
    public void TimesAt_ByTheMark_ElseByNumberWhenBothHaveAsMany()
    {
        Attempts.SplitRow R(long ms, string key = "") => new(ms, key);
        var mine = new[] { R(10, "a|1"), R(20, "b|1") };
        Assert.Equal(new long[] { 11, 22, 30 }, Attempts.TimesAt(mine, new[] { R(5, "x|1"), R(11, "a|1"), R(22, "b|1") }, 30));
        Assert.Equal(new long[] { 7, -1, 30 }, Attempts.TimesAt(mine, new[] { R(7), R(9, "c|1") }, 30));   // two different moments never compare
        Assert.Equal(new long[] { -1, -1, 30 }, Attempts.TimesAt(mine, new[] { R(7) }, 30));
        Assert.Equal(new long[] { 30 }, Attempts.TimesAt(Array.Empty<Attempts.SplitRow>(), mine, 30));
    }

    [Fact]
    public void TimerAt_FromTheStepBefore_NeverPastTheNextStepOrTheEnd()
    {
        var c = new AttemptChain();
        c.Header(AId(1), Runner, "Runner", "test", "any", "", "h", "seed", DateTime.UtcNow);
        c.Step(1000, -1, true, 0, 0, 0); c.Step(2000, 500, true, 0, 0, 0); c.Step(3000, 900, true, 0, 0, 0);
        c.End(5000, "finished", 1500);
        var r = AttemptChain.Read(c.Text);
        Assert.Equal(new long[] { -1, -1, 500, 700, 900, 900, 1500 }, new long[] { 500, 1500, 2000, 2200, 2900, 3000, 4900 }.Select(t => Attempts.TimerAt(r, t)));
    }

    [Fact]
    public void At_AFindingsMoment_IsTheRunsTimer()
    {
        var c = new AttemptChain();
        c.Header(AId(1), Runner, "Runner", "test", "any", "", "h", "seed", DateTime.UtcNow);
        c.Step(4_000, -1, true, 0, 0, 0); c.Step(65_000, 60_000, true, 0, 0, 0); c.Step(70_000, -1, false, 0, 0, 0);
        c.Split(80_000, 1, 75_000); c.Step(80_000, 75_000, true, 0, 0, 0);
        c.End(90_000, "finished", 85_000);
        var r = AttemptChain.Read(c.Text);
        // Before the first reading 0:00; while it stood still, its last reading; never past the end.
        Assert.Equal(new[] { "0:00", "1:00", "1:00", "1:15", "1:25" }, new long[] { 5_000, 65_000, 72_000, 80_000, 99_000 }.Select(t => Attempts.At(r, t)));
        Assert.StartsWith("At 1:15 checkpoint 2 was split", Assert.Single(Attempts.SplitOrder(r)).Text);
        // No timer in the whole log: its real time.
        Assert.Equal("2:00", Attempts.At(AttemptChain.Read(Chain(300).Text), 120_000));
    }

    [Fact]
    public void View_AReceiptStoredWithRealTimes_IsWordedAgain_TheStoredVerdictStands()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            long now = Issued;
            var store = new Store(dir);
            var a = new Attempts(store, dir, () => now, new Categories(store, () => now));
            string nonce = JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(a.Start(Runner, AId(1), "any", "").Body))!["nonce"]!.GetValue<string>();
            // The timer starts 10 s in; no checkpoint reaches the site for the whole 5:10.
            var c = new AttemptChain();
            c.Header(AId(1), Runner, "Runner", "test", "any", "", "h", "seed", DateTime.UtcNow);
            c.Nonce(300, nonce);
            for (long ms = 1000; ms <= 310_000; ms += 1000) c.Step(ms, ms >= 10_000 ? ms - 10_000 : -1, true, 0, 0, 0);
            c.End(310_000, "finished", 300_000);
            now += 311_000;
            Assert.Equal(200, a.Log(Runner, AId(1), c.Text).Status);

            string[] Shown() => JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(
                new Attempts(store, dir, () => now, new Categories(store, () => now)).View(AId(1))))!["recording"]!["why"]!.AsArray().Select(w => (string)w!).ToArray();
            const string old = "No checkpoint reached the site during 0:00-5:10 - checked by the video's codes only.";
            store.Update("UPDATE attempts SET why = $w WHERE id = $id", ("$w", old), ("$id", AId(1)));
            Assert.Equal(old.Replace("5:10", "5:00"), Assert.Single(Shown()));
            // A verdict that a judgement now would not give keeps the lines it was given with.
            store.Update("UPDATE attempts SET verdict = 'red', why = 'An old rule.' WHERE id = $id", ("$id", AId(1)));
            Assert.Equal("An old rule.", Assert.Single(Shown()));
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    /// A made-up log near the size limit must not hold the site's processor:
    /// each split was once worded by a scan of every step, and named by a scan
    /// of every mark (13 s for 2 MB).
    [Fact]
    public void AMadeUpLogOfManySplits_IsReadInOneGo()
    {
        const int many = 40_000;
        var c = new AttemptChain();
        c.Header(AId(1), Runner, "Runner", "test", "any", "", "h", "seed", DateTime.UtcNow);
        for (int i = 1; i <= many; i++) c.Step(i * 10, i == 1 ? 1 : -1, true, 0, 0, 0);
        for (int i = 1; i <= many; i++) { c.Split(many * 10, 7, i); c.Mark(many * 10, i, "item-plane-axe", i); }
        c.End(many * 10, "finished", many + 1);
        var r = AttemptChain.Read(c.Text);
        Assert.Null(r.Error);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Assert.NotEmpty(Attempts.Implausibles(r));
        var rows = Attempts.SplitRows(r);
        Assert.Equal(Attempts.MaxSplitRows, rows.Length);
        Assert.Equal("item-plane-axe|" + rows.Length, rows[^1].Key);
        Assert.InRange(clock.ElapsedMilliseconds, 0, 2_000);

        // A name no game thing has would be written once per split: it names none.
        var named = new AttemptChain();
        named.Header(AId(1), Runner, "Runner", "test", "any", "", "h", "seed", DateTime.UtcNow);
        named.Split(1_000, 0, 900); named.Mark(1_000, 900, "item-" + new string('x', 100_000), 1);
        named.Split(2_000, 1, 1_900); named.Mark(2_000, 1_900, "item-" + new string('x', Attempts.MaxMarkName - 5), 1);
        named.Split(2_500, 2, 2_400); named.Mark(2_500, 2_400, "item-", 1);   // no mark's name (it once broke the page)
        named.End(3_000, "finished", 2_900);
        Assert.Equal(new[] { 0, Attempts.MaxMarkName + 2, 0 }, Attempts.SplitRows(AttemptChain.Read(named.Text)).Select(s => s.Key.Length));
    }

    [Fact]
    public void AttemptSummary_AMadeUpTimerPastAnyTime_StillAnswers() =>
        Assert.Contains("Checked", Pages.AttemptSummary(new JsonObject { ["verdict"] = "green", ["finalTimerMs"] = long.MaxValue }).description);

    [Fact]
    public void SegmentsOf_ASplitOutOfOrder_HasNone_AndTheNextCountsFromTheLatest()
    {
        Assert.Equal(new long[] { 100, 200, -1, 400 }, Attempts.SegmentsOf(new long[] { 100, 300, 50, 700 }));
        Assert.Equal(new long[] { 100, -1, -1 }, Attempts.SegmentsOf(new long[] { 100, -1, 700 }));   // unknown, so the next too
    }

    [Fact]
    public void View_PlaceOnItsBoard_AndTheRunsItsSplitsAreReadAgainst()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            long now = Issued;
            var store = new Store(dir);
            var categories = new Categories(store, () => now);
            Assert.Null(categories.Save("any", new RunCategory { Id = "any", Name = "Any%", Status = "published", Difficulty = "normal" }.Format(), "admin").error);
            Assert.Null(categories.Save("secret", new RunCategory { Id = "secret", Name = "Secret", Status = "draft" }.Format(), "admin").error);
            var a = new Attempts(store, dir, () => now, categories);
            void Up(int n, string runner, long timerMs, string category, string report, params long[] splits)
            {
                now += 60_000;
                string nonce = System.Text.Json.JsonSerializer.SerializeToNode(a.Start(runner, AId(n), category, "").Body)!["nonce"]!.GetValue<string>();
                Assert.Equal(200, a.Log(runner, AId(n), SplitLog(AId(n), runner, timerMs, nonce, In(report, category), splits)).Status);
            }
            string clean = Report(r => r.Difficulty = "Normal"), modded = Report(r => { r.Difficulty = "Normal"; r.OtherPlugins.Add(Mod); });
            Up(1, Runner, 3_000, "any", clean, 1_000, 2_000);
            Up(2, Runner2, 2_500, "any", clean, 1_100, 1_900);
            Up(3, Runner3, 2_800, "any", clean, 900, 2_100);
            Up(4, Runner, 3_050, "any", clean, 1_050, 2_050);
            Up(5, Runner3, 2_000, "any", modded, 500, 1_000);   // red
            Up(6, Runner, 2_000, "secret", clean);
            foreach (var (id, name) in new[] { (Runner, "A"), (Runner2, "B"), (Runner3, "C") }) store.Register(id, name);

            JsonNode Board(int n, string viewer = null) => JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(a.View(AId(n), viewer)))!["board"];
            string[] Names(JsonNode b) => b["compare"]!.AsArray().Select(c => (string)c!["name"]!).ToArray();
            long[] Times(JsonNode b, int i) => b["compare"]![i]!["timesMs"]!.AsArray().Select(t => (long)t!).ToArray();

            // The third: against the record, the best segments of the others (0.9, 0.8, 0.6).
            var third = Board(1);
            Assert.Equal((3, true, "any"), ((int)third["place"]!, (bool)third["listed"]!, (string)third["id"]!));
            Assert.Equal(new[] { "B", "" }, Names(third));
            Assert.Equal(new long[] { 1_100, 1_900, 2_500 }, Times(third, 0));
            Assert.Equal(new long[] { 900, 1_700, 2_300 }, Times(third, 1));
            Assert.Equal(new[] { false, false, false }, third["gold"]!.AsArray().Select(g => (bool)g!));
            // The record: against the next one, and the reader's own best.
            var first = Board(2, Runner);
            Assert.Equal(1, (int)first["place"]!);
            Assert.Equal(new[] { "C", "A", "" }, Names(first));
            Assert.Equal(new[] { false, true, true }, first["gold"]!.AsArray().Select(g => (bool)g!));
            // A slower run of a runner on the board names their better one; a refused one is not listed and holds no gold.
            var slower = Board(4);
            Assert.Equal((0, true, AId(1), 3_000L), ((int)slower["place"]!, (bool)slower["listed"]!, (string)slower["best"]!["id"]!, (long)slower["best"]!["timerMs"]!));
            var red = Board(5);
            Assert.Equal((0, false), ((int)red["place"]!, (bool)red["listed"]!));
            Assert.Null(red["best"]);
            Assert.DoesNotContain(true, red["gold"]!.AsArray().Select(g => (bool)g!));
            // A draft category is never named, so there is no board.
            Assert.Null(Board(6));
            // The heading's category, also before a log has arrived: a published one only.
            Assert.Equal(200, a.Start(Runner, AId(7), "any", "").Status);
            (string, string) Category(int n) => JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(a.View(AId(n)))) is { } v ? ((string)v["categoryId"]!, (string)v["categoryName"]!) : default;
            Assert.Equal(("any", "Any%"), Category(7));
            Assert.Equal(("", ""), Category(6));
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    // --- a category's board (T-0545) ------------------------------------------------

    private const string Runner3 = "r-00000000000000cc";

    /// A finished attempt with `split` lines at these timer times.
    private static string SplitLog(string id, string runner, long timerMs, string nonce, string report, params long[] splits)
    {
        var c = new AttemptChain();
        c.Header(id, runner, "Runner " + runner.Substring(16), "test", "any", "", "h", "seed", new DateTime(2026, 10, 4, 12, 0, 0, DateTimeKind.Utc));
        c.Step(300, 0, true, 0, 0, 0);
        c.Nonce(300, nonce);
        for (int i = 0; i < splits.Length; i++) c.Split(400 + i, i, splits[i]);
        c.Step(1000, 1000, true, 1, 0, 0);
        c.Step(2000, 2000, true, 2, 0, 0);
        c.Step(3000, 3000, true, 3, 0, 0);
        c.End(3100, "finished", timerMs);
        return c.Text + AttemptChain.ReportMarker + "\n" + report;
    }

    [Fact]
    public void CategoryBoard_EachRunnersBest_ByDifficulty_RankWhenSet_Views_Splits_DraftsNeverNamed()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            long now = Issued;
            var store = new Store(dir);
            var categories = new Categories(store, () => now);
            var any = new RunCategory { Id = "any", Name = "Any%", Status = "published", Difficulty = "any", Spawn = "planecrashPos14" };
            Assert.Null(categories.Save("any", any.Format(), "admin").error);
            Assert.Null(categories.Save("secret", new RunCategory { Id = "secret", Name = "Secret", Status = "draft" }.Format(), "admin").error);
            var a = new Attempts(store, dir, () => now, categories);
            string Played(string d) => Report(r => { r.Difficulty = d == "HardSurvival" ? "Hard" : d; r.NewGameDifficulty = d; r.NewGameSpawn = "planecrashPos14"; r.NewGameHash = r.ExpectedNewGameHash(); });
            void Up(int n, string runner, long timerMs, string difficulty, string report = null, string category = "any", params long[] splits)
            {
                now += 60_000;   // each attempt a minute after the last
                string nonce = System.Text.Json.JsonSerializer.SerializeToNode(a.Start(runner, AId(n), category, "").Body)!["nonce"]!.GetValue<string>();
                Assert.Equal(200, a.Log(runner, AId(n), SplitLog(AId(n), runner, timerMs, nonce, In(report ?? Played(difficulty), category), splits)).Status);
            }
            Up(1, Runner, 3_000, "Normal");
            Up(2, Runner, 2_500, "Normal", null, "any", 1_000, 2_000);
            Up(3, Runner2, 2_800, "Normal");
            Up(4, Runner2, 2_000, "HardSurvival");
            Up(5, Runner3, 1_000, "Normal", Report(r => { r.Difficulty = "Normal"; r.OtherPlugins.Add(Mod); }));   // red
            Up(6, Runner, 900, "Normal", null, "secret");
            Up(7, Runner, 2_200, "Hard");   // Hard Survival runs count on the Hard board

            CategoryBoardData Board(string difficulty = null, string view = null, string runner = null) =>
                CategoryBoard.Parse(a.CategoryBoardText("any", difficulty, view, runner));

            // One runner across installs (T-1059): linked to one account, two ids are one row.
            {
                foreach (string r in new[] { Runner, Runner2 }) store.Register(r, "One");
                store.LinkSrc("", Runner, "uAAA", "One");
                Assert.Equal(2, Board().Runners);
                store.LinkSrc("", Runner2, "uAAA", "One");
                foreach (string me in new[] { Runner, Runner2 })
                {
                    var one = Board(null, null, me);
                    Assert.Equal((1, AId(4), me), (one.Runners, one.Runs.Single().AttemptId, one.Runs.Single().RunnerId));
                    Assert.Equal((AId(4), me), (one.You.AttemptId, one.You.RunnerId));
                    Assert.Equal(5, Board(null, "mine", me).Runs.Count);
                    var view = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(a.CategoryBoardView("any", null, null, me)))!;
                    Assert.Equal(me, (string)view["you"]!["runner"]!);
                    // speedrun.com's rows ranked in: still one row, still the asker's.
                    var speedrun = new SpeedrunRuns(store, store.RunnerOfSrc);
                    Assert.Equal(me, CategoryBoard.Parse(a.CategoryBoardText("any", null, null, me, speedrun)).You.RunnerId);
                }
                store.UnlinkSrc(Runner); store.UnlinkSrc(Runner2);
                store.Update("DELETE FROM runners");
                // An admin's join shows at once, not when the kept list runs out.
                foreach (string r in new[] { "r-00000000000000d1", "r-00000000000000d2" }) store.Register(r, "Two");
                Up(8, "r-00000000000000d1", 2_900, "Normal");
                Up(9, "r-00000000000000d2", 2_950, "Normal");
                Assert.Equal(4, Board().Runners);
                Assert.Equal(200, store.Merge("r-00000000000000d2", "r-00000000000000d1").status);
                Assert.Equal(3, Board().Runners);
                Assert.True(a.Delete(AId(8)) && a.Delete(AId(9)));
                store.Update("DELETE FROM runners");
            }

            // Every difficulty: each runner's best, the red run nowhere.
            var all = Board();
            Assert.Equal(("any", "", "top", 2, "planecrashPos14"), (all.CategoryId, all.Difficulty, all.View, all.Runners, all.SuggestedSpawn));
            Assert.Equal(new[] { AId(4), AId(7) }, all.Runs.Select(r => r.AttemptId));
            Assert.Equal(new[] { 1, 2 }, all.Runs.Select(r => r.Rank));
            Assert.Null(all.You);

            // Normal: A's 2.5 s first, B's 2.8 s - set when A's best was there already.
            var normal = Board("normal", null, Runner);
            Assert.Equal("Normal", normal.Difficulty);
            Assert.Equal(new[] { AId(2), AId(3) }, normal.Runs.Select(r => r.AttemptId));
            Assert.Equal(new[] { 1, 2 }, normal.Runs.Select(r => r.RankWhenSet));
            Assert.Equal(new long[] { 1_000, 2_000 }, normal.Runs[0].SplitsMs);
            // The name is the registered runner's (none registered here).
            Assert.Equal(("", "green", Issued + 120_000), (normal.Runs[0].Name, normal.Runs[0].Verdict, normal.Runs[0].SetMs));
            Assert.Equal((1, AId(2)), (normal.You.Rank, normal.You.AttemptId));
            // Hard Survival has no board of its own: its run ranks among the Hard runs,
            // and an old link naming it reads as Hard.
            var hard = Board("Hard", null, Runner);
            Assert.Equal("Hard", hard.Difficulty);
            Assert.Equal(new[] { AId(4), AId(7) }, hard.Runs.Select(r => r.AttemptId));
            Assert.Equal(new[] { 1, 2 }, hard.Runs.Select(r => r.Rank));
            Assert.Equal(new[] { 1, 2 }, hard.Runs.Select(r => r.RankWhenSet));
            Assert.Equal((2, AId(7)), (hard.You.Rank, hard.You.AttemptId));
            var viaOld = Board("HardSurvival", "mine", Runner2);
            Assert.Equal("Hard", viaOld.Difficulty);
            Assert.Equal(new[] { AId(4) }, viaOld.Runs.Select(r => r.AttemptId));
            Assert.Equal((1, AId(4)), (viaOld.You.Rank, viaOld.You.AttemptId));
            var json = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(a.CategoryBoardView("any", "HardSurvival", null, null)))!;
            Assert.Equal("Hard", (string)json["difficulty"]!);
            Assert.DoesNotContain("HardSurvival", json["difficulties"]!.AsArray().Select(n => (string)n!));
            Assert.Equal(0, Board("Peaceful").Runners);
            // Creative is no chip and no board of its own (T-0695): the strip
            // never offers it, and a link naming it reads as the whole board.
            Assert.DoesNotContain("Creative", json["difficulties"]!.AsArray().Select(n => (string)n!));
            var viaCreative = Board("Creative");
            Assert.Equal("", viaCreative.Difficulty);
            Assert.Equal(all.Runs.Select(r => r.AttemptId), viaCreative.Runs.Select(r => r.AttemptId));

            // The account page's lines (T-1283): one per difficulty they are on, placed as that board places them.
            Assert.Equal(new[] { ("Normal", "/attempt/" + AId(2), 2_500L, 1), ("Hard", "/attempt/" + AId(7), 2_200L, 2) },
                a.BestOf(Runner).Select(x => (x.Difficulty, x.Href, x.Ms, x.Place)).OrderByDescending(x => x.Item1));
            Assert.Empty(a.BestOf(Runner3));   // a red run only

            // The site's page (T-1300): opened with no pick it is the board most runners are on (two each: Normal);
            // the RUNS line is that board's, its latest run any accepted one on it, not only a best.
            System.Text.Json.Nodes.JsonNode Json(object o) => System.Text.Json.JsonSerializer.SerializeToNode(o)!;
            var opened = Json(a.CategoryBoardView("any", Attempts.DefaultBoard, null, Runner2));
            Assert.Equal(("Normal", 2, "Any%"), ((string)opened["difficulty"], (int)opened["runners"], (string)opened["category"]!["name"]));
            Assert.Equal("Normal", (string)Json(a.CategoryBoardView("any", "Creative", null, null))["difficulty"]);
            string line = Json(a.CategoryList(Runner2, null)).ToJsonString();
            Assert.Equal("[{\"id\":\"any\",\"name\":\"Any%\",\"runners\":2,\"latest\":\"" + Json(a.CategoryBoardView("any", "Normal", null, null))["runs"]![1]!["at"] +
                         "\",\"record\":{\"ms\":2500,\"by\":\"" + Runner + "\"},\"pb\":{\"ms\":2800,\"rank\":2}}]", line);
            Assert.Null(Json(a.CategoryList(null, null))[0]!["pb"]);
            Up(10, Runner3, 3_500, "Hard");   // three on Hard: it opens there now
            Up(11, Runner3, 3_600, "Hard");   // slower, but the latest run
            opened = Json(a.CategoryBoardView("any", Attempts.DefaultBoard, null, null));
            Assert.Equal(("Hard", 3), ((string)opened["difficulty"], (int)opened["runners"]));
            Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(now).UtcDateTime, DateTime.Parse((string)Json(a.CategoryList(null, null))[0]!["latest"], null,
                System.Globalization.DateTimeStyles.AdjustToUniversal));
            Assert.True(a.Delete(AId(10)) && a.Delete(AId(11)));

            // Recent: the runners' bests, newest first.
            Assert.Equal(new[] { AId(3), AId(2) }, Board("Normal", "recent").Runs.Select(r => r.AttemptId));
            // Mine: the runner's finished runs, newest first, any verdict; rank only on the best.
            var mine = Board("Normal", "mine", Runner);
            Assert.Equal(new[] { AId(2), AId(1) }, mine.Runs.Select(r => r.AttemptId));
            Assert.Equal(new[] { 1, 0 }, mine.Runs.Select(r => r.Rank));
            var red = Board(null, "mine", Runner3);
            Assert.Equal(("red", 0, 0), (red.Runs.Single().Verdict, red.Runs.Single().Rank, red.Runs.Single().RankWhenSet));
            Assert.Null(red.You);
            Assert.Empty(Board(null, "mine", null).Runs);             // no runner named: nothing
            Assert.Empty(Board(null, "mine", "r-NOTANID").Runs);

            // A draft, an unknown category, a difficulty it does not have: no board.
            Assert.Null(a.CategoryBoardText("secret", null, null, null));
            Assert.Null(a.CategoryBoardText("nope", null, null, null));
            Assert.Null(a.CategoryBoardText("any", "Nightmare", null, null));
            var normalOnly = new RunCategory { Id = "any", Name = "Any%", Status = "published", Difficulty = "normal" };
            Assert.Null(categories.Save("any", normalOnly.Format(), "admin").error);
            Assert.Null(a.CategoryBoardText("any", "Hard", null, null));
            // One difficulty: the board is the category's, whatever was asked.
            Assert.Equal("", Board("Normal").Difficulty);
            Assert.Equal("", Board().SuggestedSpawn);   // the new version has none
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public async Task MarksTxt_GreenFinished_Served_ETag304_OthersRefused()
    {
        string token = await Register(Runner);
        await PutCategory("any-normal", "Any% - Normal", "published");   // one the site lacks is amber
        // A finished green attempt with marks.
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + AId(1) + "/log",
            new StringContent(FinishedLog(AId(1), "any-normal", 2_000, nonce: await StartOnline(token, AId(1), "any-normal"), marks: true), Encoding.UTF8, "text/plain"))).StatusCode);
        var r = await _http.GetAsync("/api/attempts/" + AId(1) + "/marks.txt");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.StartsWith("text/plain", r.Content.Headers.ContentType!.MediaType);
        var marks = RunMarks.Parse(await r.Content.ReadAsStringAsync())!;
        Assert.Equal(3, marks.Count);
        Assert.Equal(2800, RunMarks.TimeOf(marks, "cave-exit-cave06", 1));
        Assert.Equal(2900, RunMarks.TimeOf(marks, "cave-enter-cave06", 2));
        var again = new HttpRequestMessage(HttpMethod.Get, "/api/attempts/" + AId(1) + "/marks.txt");
        again.Headers.TryAddWithoutValidation("If-None-Match", r.Headers.ETag!.ToString());
        Assert.Equal(HttpStatusCode.NotModified, (await _http.SendAsync(again)).StatusCode);

        // A log from before marks: the header alone.
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + AId(2) + "/log",
            new StringContent(FinishedLog(AId(2), "any-normal", 2_000, nonce: await StartOnline(token, AId(2), "any-normal")), Encoding.UTF8, "text/plain"))).StatusCode);
        Assert.Empty(RunMarks.Parse(await _http.GetStringAsync("/api/attempts/" + AId(2) + "/marks.txt"))!);

        // Not finished, offline (amber, unapproved), unknown, not an id: refused.
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + AId(3) + "/log",
            new StringContent(FinishedLog(AId(3), "any-normal", 2_000, reason: "reset", nonce: await StartOnline(token, AId(3), "any-normal"), marks: true), Encoding.UTF8, "text/plain"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + AId(4) + "/log",
            new StringContent(FinishedLog(AId(4), "any-normal", 2_000, marks: true), Encoding.UTF8, "text/plain"))).StatusCode);
        foreach (string id in new[] { AId(3), AId(4), AId(9), "nope" })
            Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/attempts/" + id + "/marks.txt")).StatusCode);
    }

    [Fact]
    public async Task CategoryBoard_OverHttp_ETag304_404ForADraft_AndThePage()
    {
        string token = await Register(Runner);
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + AId(1) + "/log",
            new StringContent(FinishedLog(AId(1), "any-normal", 2_000, nonce: await StartOnline(token, AId(1), "any-normal")), Encoding.UTF8, "text/plain"))).StatusCode);
        await PutCategory("any-normal", "Any% - Normal", "draft");
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/categories/any-normal/board.txt")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/categories/any-normal/board")).StatusCode);
        var draft = await _http.GetAsync("/category/any-normal");
        Assert.Equal(HttpStatusCode.NotFound, draft.StatusCode);     // as an id nobody uses
        string page = await draft.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Any% - Normal", page);                // a draft's name never leaves the site

        await PutCategory("any-normal", "Any% - Normal", "published");
        var r = await _http.GetAsync("/api/categories/any-normal/board.txt?runner=" + Runner);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var board = CategoryBoard.Parse(await r.Content.ReadAsStringAsync());
        Assert.Equal((1, AId(1)), (board.Runners, board.You.AttemptId));
        var again = new HttpRequestMessage(HttpMethod.Get, "/api/categories/any-normal/board.txt?runner=" + Runner);
        again.Headers.TryAddWithoutValidation("If-None-Match", r.Headers.ETag!.ToString());
        Assert.Equal(HttpStatusCode.NotModified, (await _http.SendAsync(again)).StatusCode);

        var json = JsonNode.Parse(await _http.GetStringAsync("/api/categories/any-normal/board"))!;
        Assert.Equal(("Any% - Normal", 1, AId(1)), ((string)json["name"], (int)json["runners"], (string)json["runs"]![0]!["id"]));
        Assert.Empty(json["difficulties"]!.AsArray());             // one difficulty: no picker
        Assert.Contains("Any% - Normal", await _http.GetStringAsync("/category/any-normal"));
        Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/category/any-normal"))).StatusCode);
    }

    [Fact]
    public void OfficialRefusal_NoStartCode_OrATimerLongerThanTheAttempt()
    {
        Assert.Contains("no start code", Attempts.OfficialRefusal(null, 60_000, 50_000));
        Assert.Null(Attempts.OfficialRefusal("n1", 60_000, 50_000));
        Assert.Null(Attempts.OfficialRefusal("n1", 60_000, 60_000));
        // Two clocks a frame apart: up to a second plus the drift over.
        Assert.Null(Attempts.OfficialRefusal("n1", 60_000, 60_000 + Attempts.TimerOverSpanMs + 600));
        Assert.Contains("longer than the attempt", Attempts.OfficialRefusal("n1", 60_000, 60_000 + Attempts.TimerOverSpanMs + 601));
        Assert.Contains("longer than the attempt", Attempts.OfficialRefusal("n1", 3_100, 3_600_000));
        Assert.Null(Attempts.OfficialRefusal("n1", 60_000, -1));   // no timer: nothing to compare
    }

    [Fact]
    public void Official_KeepsEachVerdict_EvenWhenTheViewsCacheHoldsNothing()
    {
        // Security audit (2026-10-11): with the views' cache full, every new
        // log made the next /api/official replay every finished log again.
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new Store(dir);
            var categories = new Categories(store, () => Issued);
            var cat = new RunCategory { Id = "any-normal", Name = "Any% - Normal", Status = "published", Difficulty = "normal" };
            Assert.Null(categories.Save("any-normal", cat.Format(), "admin").error);
            var a = new Attempts(store, dir, () => Issued, categories) { MaxCachedLog = 1 };   // no view is kept
            string red = Report(r => r.OtherPlugins.Add(Mod));
            for (int n = 1; n <= 3; n++)
                Assert.Equal(200, a.Log(Runner, AId(n), FinishedLog(AId(n), "any-normal", 2_000 + n, report: red, nonce: StartOnline(a, Runner, AId(n)))).Status);
            int Listed() => System.Text.Json.JsonSerializer.SerializeToNode(a.Official())!.AsArray().Single()!["count"]!.GetValue<int>();

            Assert.Equal(0, Listed());
            Assert.Equal(3, a.LogsJudged);
            // A new log changes the list: only that one is judged.
            Assert.Equal(200, a.Log(Runner2, AId(4), FinishedLog(AId(4), "any-normal", 2_500, runner: Runner2, nonce: StartOnline(a, Runner2, AId(4)))).Status);
            Assert.Equal(1, Listed());
            Assert.Equal(4, a.LogsJudged);
            // The allow-list changes every verdict: judged again, once.
            a.Allow("mod", Mod, "admin");
            Assert.Equal(2, Listed());
            Assert.Equal(8, a.LogsJudged);
            // A view still replays (nothing kept) and agrees.
            Assert.NotEqual("red", System.Text.Json.JsonSerializer.SerializeToNode(a.View(AId(1)))!["verdict"]!.GetValue<string>());
            Assert.Equal(9, a.LogsJudged);
            // A deleted attempt's verdict goes with it.
            Assert.True(a.Delete(AId(4)));
            Assert.Equal(1, Listed());
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void FindCode_ReadsTheJudgedLog_NotAReplayPerLookUp()
    {
        // Security audit (2026-10-11): each look-up replayed the whole log.
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var a = new Attempts(new Store(dir), dir, () => Issued);
            var c = new AttemptChain();
            c.Header(AId(1), Runner, "Runner", "test", "Any%", "", "h", "seed", new DateTime(2026, 10, 4, 12, 0, 0, DateTimeKind.Utc));
            for (int s = 1; s <= 3; s++) c.Step(s * 1000L, s * 1000L, true, s, 0, 0);
            string code = c.Code;
            c.End(3100, "reset", -1);
            Assert.Equal(200, a.Log(Runner, AId(1), c.Text).Status);

            JsonNode Find(string typed) => System.Text.Json.JsonSerializer.SerializeToNode(a.FindCode(AId(1), typed));
            for (int i = 0; i < 5; i++)
            {
                var found = Find(code.ToLowerInvariant());
                Assert.Equal(code, found!["code"]!.GetValue<string>());
                Assert.Contains(found["matches"]!.AsArray(), m => m!["step"]!.GetValue<int>() == 3 && m["realMs"]!.GetValue<long>() == 3000);
            }
            Assert.Equal(1, a.LogsJudged);
            Assert.Null(a.FindCode(AId(1), "toolong"));
            // An attempt with no log yet: nothing to judge.
            Assert.Equal(200, a.Start(Runner, AId(2), "Any%", "").Status);
            Assert.Empty(System.Text.Json.JsonSerializer.SerializeToNode(a.FindCode(AId(2), code))!["matches"]!.AsArray());
            Assert.Equal(1, a.LogsJudged);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void Log_TwoFirstUploadsAtOnce_OneIsKept_TheOtherRefused()
    {
        // Security audit (2026-10-11): both found no log in, both were
        // written - the file of one, the verdict of the other.
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var a = new Attempts(new Store(dir), dir, () => Issued);
            for (int round = 1; round <= 5; round++)
            {
                string id = AId(round);
                var logs = Enumerable.Range(0, 8).Select(i => FinishedLog(id, "Any%", 60_000 + i)).ToArray();
                var start = new Barrier(logs.Length);
                var answers = new (string l, int Status)[logs.Length];
                var threads = logs.Select((l, i) => new Thread(() => { start.SignalAndWait(); answers[i] = (l, a.Log(Runner, id, l).Status); })).ToList();
                threads.ForEach(t => t.Start());
                threads.ForEach(t => t.Join());
                var kept = Assert.Single(answers, x => x.Status == 200);
                Assert.All(answers.Where(x => x.Status != 200), x => Assert.Equal(409, x.Status));
                Assert.Equal(kept.l, a.LogText(id));
            }
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void PathOf_ReadsTheStepPositions_InMetres_SkippingLoads()
    {
        var c = new AttemptChain();
        c.Header(AId(1), Runner, "Runner", "test", "Any%", "", "h", "seed", new DateTime(2026, 10, 4, 12, 0, 0, DateTimeKind.Utc));
        c.Step(1000, 400, true, 1.5f, 10f, -3f);
        c.Step(2000, 1400, false, 0, 0, 0);               // a load: no player
        c.Step(3000, -1, true, 4.5f, 10f, -3f, 2990);     // with the game's clock, as the plugin writes it now
        var path = Attempts.PathOf(c.Text);
        Assert.Equal(2, path.Count);
        Assert.Equal(new[] { 1.0, 1.5, 10.0, -3.0, 0.0, 0.4 }, path[0]);     // the timer started 0.6 s in
        Assert.Equal(new[] { 3.0, 4.5, 10.0, -3.0, 1.5, -1.0 }, path[1]);   // 3 m in 2 s; no timer
        Assert.Empty(Attempts.PathOf(""));
    }

    // A step also carries the game clock (T-0530): the page's map lost every newer attempt's route.
    [Fact]
    public void PathOf_ReadsStepsWithTheGameClock()
    {
        var c = new AttemptChain();
        c.Header(AId(1), Runner, "Runner", "0.24.491", "Any%", "", "h", "seed", new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc));
        c.Step(1000, 1000, true, 1.5f, 10f, -3f, 990);
        c.Step(2000, 2000, false, 0, 0, 0, 1990);
        c.Step(3000, 3000, true, 4.5f, 10f, -3f, 2990);
        Assert.Null(AttemptChain.Read(c.Text).Error);
        var path = Attempts.PathOf(c.Text);
        Assert.Equal(2, path.Count);
        Assert.Equal(new[] { 3.0, 4.5, 10.0, -3.0, 1.5, 3.0 }, path[1]);
    }

    // A link preview's time is the page's, to the millisecond: a time a hair under in binary lost one.
    [Fact]
    public void LinkPreviews_ShowTheTimeThePagesShow()
    {
        for (long ms = 60_000; ms < 90_000; ms++)
        {
            string want = "1:" + ((ms - 60_000) / 1000).ToString("00") + "." + (ms % 1000).ToString("000");
            var a = new System.Text.Json.Nodes.JsonObject { ["verdict"] = "green", ["finalTimerMs"] = ms };
            Assert.StartsWith(want + ". ", Pages.AttemptSummary(a).description);
        }
    }

    // --- T-0536: the category's start and end --------------------------------------------

    private static readonly string Since = Attempts.StartEndSince.ToString();

    /// A new-game run as the plugin logs it: the attempt begins at control
    /// (step 1 at 0), a step a second, the first input at `inputMs`, the
    /// timer's zero at `zeroMs` (each line reads the timer from there), the
    /// end event's line at `eventMs` and the end line at `endMs`. A negative
    /// `inputMs` / `eventMs`: no such line.
    private static string RunLog(string plugin, long inputMs = 4_000, long zeroMs = 3_984, string endKind = "end-button",
                                 long eventMs = 20_000, long endMs = 20_001, string reason = "finished", string id = Id,
                                 string nonce = null, string report = null)
    {
        var c = new AttemptChain();
        c.Header(id, Runner, "Runner", plugin, "any-normal", "newgame Normal planecrashPos14", "h", "seed", new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc));
        long Timer(long ms) => ms >= zeroMs ? ms - zeroMs : -1;
        var lines = new List<(long ms, int order, Action write)>();
        for (long ms = 0; ms < endMs; ms += 1000) { long at = ms; lines.Add((at, 2, () => c.Step(at, Timer(at), true, 0, 0, 0, at))); }
        if (nonce != null) lines.Add((300, 0, () => c.Nonce(300, nonce)));
        // The audit's lines come before the step of the same frame.
        if (inputMs >= 0) lines.Add((inputMs, 1, () => c.Event(inputMs, Timer(inputMs), "first-input", true, 0, 0, 0, "the runner took control")));
        if (eventMs >= 0) lines.Add((eventMs, 1, () => c.Event(eventMs, -1, endKind, true, 0, 0, 0, "crash")));   // the timer has finished: no reading
        foreach (var l in lines.OrderBy(l => l.ms).ThenBy(l => l.order)) l.write();
        c.End(endMs, reason, (eventMs >= 0 ? eventMs : endMs) - zeroMs);
        return c.Text + AttemptChain.ReportMarker + "\n" + (report ?? "");
    }

    private static AttemptChain.Replay Run(string plugin = null, long inputMs = 4_000, long zeroMs = 3_984, string endKind = "end-button",
                                           long eventMs = 20_000, long endMs = 20_001, string reason = "finished")
    {
        var r = AttemptChain.Read(RunLog(plugin ?? Since, inputMs, zeroMs, endKind, eventMs, endMs, reason));
        Assert.Null(r.Error);
        return r;
    }

    private static RunCategory NewGameCategory(string clock = RunCategory.ClockFirstInput, string end = RunCategory.DefaultEndEvent, bool antiSplice = true) =>
        new() { Id = "any-normal", Name = "Any% - Normal", Version = 1, Status = "published", Difficulty = "normal", Start = RunCategory.StartNewGame,
                Clock = clock, EndEvent = end, AntiSplice = antiSplice };

    private static AttemptChain.Replay HundredRun(string hundred, string plugin = null, string reason = "finished")
    {
        string log = RunLog(plugin ?? Since, endKind: "end-button-crash", reason: reason);
        if (hundred != null)
        {
            var c = new AttemptChain();
            c.Event(20_000, -1, "hundred", false, 0, 0, 0, hundred);
            string line = c.Text.Split('\n').First(l => l.StartsWith("event|"));
            int at = log.IndexOf("end|", StringComparison.Ordinal);
            log = log.Insert(at, line + "\n");
        }
        var r = AttemptChain.Read(log);
        Assert.Null(r.Error);
        return r;
    }

    // --- T-0453: a category that names a spot ------------------------------

    private static readonly string StateA = new string('a', 64), StateB = new string('b', 64);

    private static RunCategory SpotCategory(string spot = "s-0123456789ab", string startHash = null) =>
        new() { Id = "glitched-cave", Name = "Cave run", Version = 1, Status = "published", Spot = spot, StartHash = startHash ?? StateA, AntiSplice = true };

    // T-2833 (2026-12-31): the category given at the start counts. The report is outside the hash
    // chain, so one that leaves its category out or names another is judged by the start's rules and
    // marked: amber, with the reason for the moderators.
    [Fact]
    public void StartsCategory_Judges_AReportThatNamesNoneOrAnotherIsMarked()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            const long day = 24L * 3600 * 1000;
            long now = Issued;
            var store = new Store(dir);
            var categories = new Categories(store, () => now);
            var a = new Attempts(store, dir, () => now, categories);
            RunCategory Cat(string id, string name, string difficulty) => new() { Id = id, Name = name, Status = "published", Difficulty = difficulty };
            void Save(RunCategory c) => Assert.Null(categories.Save(c.Id, c.Format(), "admin").error);
            Save(Cat("any-normal", "Any% - Normal", "normal"));
            Save(Cat("easy", "Easy", "any"));

            // `category` as the start call gives it; the answer to the log and the page must agree.
            (string verdict, string[] why) Run(int n, string category, string reportCategory, int version, string difficulty = "Normal", bool online = true)
            {
                now += 60_000;
                string nonce = online ? System.Text.Json.JsonSerializer.SerializeToNode(a.Start(Runner, AId(n), category, "").Body)!["nonce"]!.GetValue<string>() : null;
                string report = In(Report(r => r.Difficulty = difficulty), reportCategory, version);
                var c = new AttemptChain();
                c.Header(AId(n), Runner, "Runner", "test", category, "", "h", "seed", new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc));
                if (nonce != null) c.Nonce(300, nonce);
                c.Step(1000, 1000, true, 1, 0, 0);
                c.Step(2000, 2000, true, 2, 0, 0);
                c.End(2500, "finished", 2_000);
                (string, string[]) Of(object o)
                {
                    var j = System.Text.Json.JsonSerializer.SerializeToNode(o)!;
                    return (j["verdict"]!.GetValue<string>(), j["why"]!.AsArray().Select(x => x!.GetValue<string>()).ToArray());
                }
                var answer = Of(a.Log(Runner, AId(n), c.Text + AttemptChain.ReportMarker + "\n" + report).Body);
                var page = Of(a.View(AId(n)));
                Assert.Equal(answer.Item1, page.Item1);
                Assert.Equal(answer.Item2, page.Item2);
                return answer;
            }

            // What honest tools send: the id and its version; only a run spot's name (its slug, version 0).
            Assert.Equal("green", Run(1, "any-normal", "any-normal", 1).verdict);
            Assert.Equal("green", Run(2, "Any% - Normal", "Any% - Normal", 0).verdict);
            Assert.Equal("green", Run(3, "ANY% - normal", "any-normal", 1).verdict);
            // By hand under a word the site has no category for: nothing to say.
            Assert.Equal("green", Run(4, "Normal", "", 0).verdict);
            Assert.Equal("red", Run(5, "any-normal", "any-normal", 1, "Hard").verdict);

            // The line left out: the start's rules all the same, and a mark.
            var (v, why) = Run(6, "any-normal", "", 0);
            Assert.Equal("amber", v);
            Assert.Contains(why, w => w.StartsWith("The report leaves out the category") && w.Contains("Any% - Normal's rules"));
            (v, why) = Run(7, "any-normal", "", 0, "Hard");
            Assert.Equal("red", v);
            Assert.Contains(why, w => w.StartsWith("The category is played on Normal"));
            // Another one, with laxer rules: the same.
            (v, why) = Run(8, "any-normal", "easy", 1);
            Assert.Equal("amber", v);
            Assert.Contains(why, w => w.StartsWith("The report names another category ('easy')"));
            Assert.Equal("red", Run(9, "any-normal", "easy", 1, "Hard").verdict);
            Assert.Equal("red", Run(10, "any-normal", "", 0, "Hard", online: false).verdict);   // offline: the log's own first lines
            Assert.Equal("amber", Run(11, "any-normal", "any-normal", 9).verdict);              // a version nobody saved

            // The rules change to Hard. A tool that has not seen it yet is judged by the version it ran under.
            now += day;
            Save(Cat("any-normal", "Any% - Normal", "hard"));
            Assert.Equal("green", Run(12, "any-normal", "any-normal", 1).verdict);
            Assert.Equal("green", Run(13, "any-normal", "any-normal", 2, "Hard").verdict);
            // Days later it is no longer believed: online the start's version, offline a mark on the named one.
            now += 3 * day;
            (v, why) = Run(14, "any-normal", "any-normal", 1);
            Assert.Equal("red", v);
            Assert.Contains(why, w => w.StartsWith("The report names version 1 of Any% - Normal, replaced on "));
            (v, why) = Run(15, "any-normal", "any-normal", 1, online: false);
            Assert.Equal("amber", v);
            Assert.Contains(why, w => w.Contains("started offline"));

            // Earlier runs keep the version of their own start.
            string Verdict(int n) => System.Text.Json.JsonSerializer.SerializeToNode(new Attempts(store, dir, () => now, categories).View(AId(n)))!["verdict"]!.GetValue<string>();
            Assert.Equal("green", Verdict(1));
            Assert.Equal("green", Verdict(2));
            Assert.Equal("amber", Verdict(6));

            // A start under a name the site learns later: judged by it from then on, not from the cache.
            Assert.Equal("green", Run(16, "Caves", "", 0).verdict);
            Save(Cat("caves", "Caves", "hard"));
            Assert.Equal("red", System.Text.Json.JsonSerializer.SerializeToNode(a.View(AId(16)))!["verdict"]!.GetValue<string>());

            // Two under one name: a hidden or draft one never judges, and a run stands on its judge's board alone.
            string[] Board(string id) => CategoryBoard.Parse(a.CategoryBoardText(id, null, null, null)).Runs.Select(r => r.AttemptId).ToArray();
            Save(Cat("strict", "Shared", "normal"));
            var lax = Cat("lax", "Shared", "any");
            lax.Status = "hidden";
            Save(lax);
            (v, why) = Run(17, "Shared", "lax", 1, "Hard");
            Assert.Equal("red", v);
            Assert.Contains(why, w => w.StartsWith("The report names another category ('lax')"));
            lax.Status = "published";
            Save(lax);
            Assert.Equal("green", Run(18, "Shared", "lax", 2, "Hard").verdict);
            Assert.Equal(new[] { AId(18) }, Board("lax"));
            Assert.Empty(Board("strict"));
            string[] Official(string id) => System.Text.Json.JsonSerializer.SerializeToNode(a.Official())!.AsArray().Single(c => (string)c!["id"] == id)!["runs"]!
                .AsArray().Select(r => (string)r!["id"]).ToArray();
            Assert.Equal(new[] { AId(18) }, Official("lax"));
            Assert.Empty(Official("strict"));

            // A draft's name brings none of its rules to the public page.
            var draft = Cat("secret", "Secret", "hard");
            draft.Status = "draft";
            Save(draft);
            Run(19, "Secret", "", 0);
            Assert.DoesNotContain("Secret starts", System.Text.Json.JsonSerializer.Serialize(a.View(AId(19))));
            Assert.Null(System.Text.Json.JsonSerializer.SerializeToNode(a.View(AId(19)))!["rules"]);
            Run(23, "secret", "", 0);
            Assert.Null(System.Text.Json.JsonSerializer.SerializeToNode(a.View(AId(23)))!["rules"]);

            // A rename changes no earlier run's judge, a restarted site's neither.
            Save(Cat("ren", "Before", "normal"));
            Assert.Equal("green", Run(20, "Before", "before", 0).verdict);
            Assert.Equal("green", Run(21, "Before", "ren", 1).verdict);
            Assert.Equal("red", Run(22, "Before", "", 0, "Hard").verdict);
            now += 60_000;
            Save(Cat("ren", "After", "normal"));
            Assert.Equal(("green", "green", "red"), (Verdict(20), Verdict(21), Verdict(22)));
            // Started offline before the rename, sent after it.
            Assert.DoesNotContain(Run(24, "Before", "ren", 1, online: false).why, w => w.StartsWith("The report"));
            Assert.Equal("red", Run(25, "Before", "", 0, "Hard", online: false).verdict);

            JsonNode Page(int n) => System.Text.Json.JsonSerializer.SerializeToNode(a.View(AId(n)))!;
            // Started under a draft, published since: the first published rules judge, whatever the draft's were.
            var early = Cat("early", "Early", "any");
            early.Status = "draft";
            Save(early);
            Run(40, "Early", "early", 0, "Hard");
            Run(41, "Early", "early", 0);
            Run(42, "early", "early", 1, "Hard");   // names the draft's version
            now += 60_000;
            Save(Cat("early", "Early", "normal"));
            Assert.Equal(("red", "green", "red"), (Verdict(40), Verdict(41), Verdict(42)));
            Assert.Equal(new[] { AId(41) }, Board("early"));
            Assert.Equal(new[] { AId(41) }, Official("early"));
            Assert.Equal("red", Page(40)["verdict"]!.GetValue<string>());
            early.Status = "draft";                 // taken back: the page as a restarted site gives it
            now += 60_000;
            Save(early);
            Assert.Equal(Verdict(40), Page(40)["verdict"]!.GetValue<string>());

            // Taken back to a draft, or hidden: its new rules judge nobody and are on no page, by name or by id.
            int next = 50;
            foreach (string status in new[] { "draft", "hidden" })
            {
                string id = "back-" + status, name = "Back " + status;
                Save(Cat(id, name, "normal"));
                Run(next, name, id, 1);
                now += 60_000;
                var back = Cat(id, name, "hard");
                back.Status = status;
                Save(back);
                Assert.Equal("green", Page(next++)["verdict"]!.GetValue<string>());   // started while it was published
                foreach (string start in new[] { name, id })
                    foreach (bool online in new[] { true, false })
                    {
                        Assert.NotEqual("red", Run(next, start, "", 0, online: online).verdict);
                        Assert.Null(Page(next++)["rules"]);
                    }
                Assert.DoesNotContain(Run(next++, name, id, 1).why, w => w.StartsWith("The report"));   // the id of the name it was started by
                var never = Cat("never-" + status, "Never " + status, "hard");
                never.Status = status;
                Save(never);
                Run(next, never.Id, "", 0);
                Assert.Null(Page(next++)["rules"]);
            }
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    private static AttemptChain.Replay FromSpot(string spotId, string state)
    {
        var c = new AttemptChain();
        c.Header(Id, Runner, "Runner", Since, "glitched-cave", spotId, state, "seed", new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc));
        c.Step(0, -1, true, 0, 0, 0);
        c.End(1000, "finished", 900);
        var r = AttemptChain.Read(c.Text + AttemptChain.ReportMarker + "\n");
        Assert.Null(r.Error);
        return r;
    }

    private static RunCategory HundredCategory() =>
        new() { Id = "hundred", Name = "100%", Version = 1, Status = "published", Start = RunCategory.StartNewGame,
                EndEvent = "end-button-crash", Requires = RunCategory.RequiresHundred };

    [Fact]
    public void Hundred_AllHeld_NothingToSay_SomethingMissing_RedNotHundred()
    {
        var cat = HundredCategory();
        Assert.Empty(Attempts.Hundred(HundredRun("0 missing; not checked: Toy pieces"), cat));
        var bad = Assert.Single(Attempts.Hundred(HundredRun("2 missing: Katana, To Do: Build a shelter"), cat));
        Assert.StartsWith("Not 100%: 2 missing - Katana", bad);
        Assert.Contains("Not 100%", Assert.Single(Attempts.Hundred(HundredRun("what"), cat)));
        // A finish nobody checked; an unfinished run and another category are not judged.
        Assert.Contains("no check", Assert.Single(Attempts.Hundred(HundredRun(null), cat)));
        Assert.Empty(Attempts.Hundred(HundredRun(null, reason: "abandoned"), cat));
        Assert.Empty(Attempts.Hundred(HundredRun(null), NewGameCategory()));
        // The overall verdict follows: red, with the list.
        var (verdict, why) = Attempts.Overall("green", new string[0], "", new HashSet<(string, string)>(), cat, null, Attempts.OffRule(HundredRun("1 missing: Map"), cat));
        Assert.Equal("red", verdict);
        Assert.Contains(why, w => w.Contains("1 missing - Map"));
    }

    [Fact]
    public void SpotRule_TheCategorysSpotAndStartHash_NothingToSay()
    {
        Assert.Empty(Attempts.SpotRule(FromSpot("s-0123456789ab", StateA), SpotCategory()));
        Assert.Empty(Attempts.SpotRule(FromSpot("s-0123456789ab", StateA.ToUpperInvariant()), SpotCategory()));
    }

    [Fact]
    public void SpotRule_AnotherSpot_NoState_AnotherState_OrNoStartHash_AreRed()
    {
        string other = Assert.Single(Attempts.SpotRule(FromSpot("s-ffffffffffff", StateA), SpotCategory()));
        Assert.Equal("The attempt did not start from Cave run's spot (it started from spot s-ffffffffffff), so it does not count for Cave run.", other);
        Assert.Contains("started from no spot", Assert.Single(Attempts.SpotRule(FromSpot("", StateA), SpotCategory())));
        Assert.Contains("does not say which start state", Assert.Single(Attempts.SpotRule(FromSpot("s-0123456789ab", ""), SpotCategory())));
        Assert.Contains("not Cave run's", Assert.Single(Attempts.SpotRule(FromSpot("s-0123456789ab", StateB), SpotCategory())));
        Assert.Contains("not Cave run's", Assert.Single(Attempts.SpotRule(FromSpot("s-0123456789ab", "1234abcd"), SpotCategory())));   // an old 8-digit hash
        // No official start set yet: nothing counts, whatever the log says.
        Assert.Equal("Cave run has no official start yet, so no attempt counts for it.",
                     Assert.Single(Attempts.SpotRule(FromSpot("s-0123456789ab", StateA), SpotCategory(startHash: ""))));
    }

    [Fact]
    public void SpotRule_NoSpot_OrANewGameCategory_NotJudged()
    {
        Assert.Empty(Attempts.SpotRule(FromSpot("s-ffffffffffff", "x"), SpotCategory("")));
        var newGame = NewGameCategory();
        newGame.Spot = "s-0123456789ab";
        Assert.Empty(Attempts.SpotRule(FromSpot("s-ffffffffffff", "x"), newGame));
        Assert.Empty(Attempts.SpotRule(FromSpot("s-ffffffffffff", "x"), null));
    }

    [Fact]
    public void StartHash_ReadAndWritten_AWrongOneRefused()
    {
        var c = RunCategory.Parse(SpotCategory(startHash: StateA).Format())[0];
        Assert.Equal(StateA, c.StartHash);
        Assert.Contains("starthash = " + StateA, c.Format());
        Assert.Equal(StateB, RunCategory.Parse("[category]\nid = x\nname = X\nstarthash = " + StateB.ToUpperInvariant() + "\n")[0].StartHash);
        var bad = RunCategory.Parse("[category]\nid = x\nname = X\nstarthash = 1234abcd\n")[0];
        Assert.Equal("", bad.StartHash);
        Assert.Contains(bad.Refused, w => w.StartsWith("starthash"));
        Assert.DoesNotContain("starthash", SpotCategory(startHash: "").Format());
    }

    [Fact]
    public void SpotRule_JudgedWhenTheLogArrives_AndOnTheAttemptsPage_OnlyTheOfficialStartIsOnTheBoard()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new Store(dir);
            var categories = new Categories(store, () => Issued);
            Assert.Null(categories.Save("glitched-cave", SpotCategory().Format(), "admin").error);
            var a = new Attempts(store, dir, () => Issued, categories);
            const string spot = "s-0123456789ab";
            // A runner's capture uploaded under the spot's id with its own state proves nothing.
            var forged = new SavestateFile { Name = "cave", Level = "TheForest", Data = "edited" };
            var copy = new Segment { Id = spot, Name = "Cave", StartState = forged.StateHash() };
            var cb = new StringBuilder();
            SegmentFormat.WriteSegment(cb, copy, "\n");
            store.SeeRoute(spot, "copy", copy.Name, "", cb.ToString(), true);

            var rep = new RunReport { Attempt = 1, Started = "Normal", PluginVersion = Since, GameHash = RunReport.KnownGameHashes[0], Difficulty = "Normal",
                                      Category = "glitched-cave", CategoryVersion = 1 };
            string report = rep.Format();
            string Log(string id, string spotId, string hash, string runner = Runner)
            {
                var c = new AttemptChain();
                c.Header(id, runner, "Runner", Since, "glitched-cave", spotId, hash, "seed", new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc));
                string nonce = System.Text.Json.JsonSerializer.SerializeToNode(a.Start(runner, id, "glitched-cave", spotId).Body)!["nonce"]!.GetValue<string>();
                c.Step(0, 0, true, 0, 0, 0, 0);
                c.Nonce(300, nonce);
                c.Step(1000, 1000, true, 0, 0, 0, 1000);
                c.Step(2000, 2000, true, 0, 0, 0, 2000);
                c.End(2500, "finished", 2500);
                return c.Text + AttemptChain.ReportMarker + "\n" + report;
            }
            JsonNode Json(object o) => System.Text.Json.JsonSerializer.SerializeToNode(o);
            string Verdict(object o) => Json(o)!["verdict"]!.GetValue<string>();
            string[] Why(JsonNode n) => n!["why"]!.AsArray().Select(x => x!.GetValue<string>()).ToArray();

            Assert.Equal("green", Verdict(a.Log(Runner, AId(1), Log(AId(1), spot, StateA)).Body));
            var elsewhere = a.Log(Runner, AId(2), Log(AId(2), "s-ffffffffffff", StateA));
            Assert.Equal("red", Verdict(elsewhere.Body));
            Assert.Contains(Why(Json(elsewhere.Body)), w => w.StartsWith("The attempt did not start from Cave run's spot"));
            Assert.Equal("red", Verdict(a.Log(Runner2, AId(3), Log(AId(3), spot, forged.StateHash(), Runner2)).Body));

            var view = Json(a.View(AId(2)));
            Assert.Equal("red", view!["verdict"]!.GetValue<string>());
            Assert.Contains(Why(view), w => w.StartsWith("The attempt did not start from Cave run's spot"));
            // T-0872: the page draws the reason from its own field (why mixes in the receipt's lines)
            Assert.StartsWith("The attempt did not start from Cave run's spot",
                Assert.Single(view["offRule"]!.AsArray())!.GetValue<string>());
            Assert.Empty(Json(a.View(AId(1)))!["offRule"]!.AsArray());
            Assert.Equal("green", Verdict(a.View(AId(1))));
            Assert.Equal("red", Verdict(a.View(AId(3))));
            Assert.Equal(1, Json(a.Official())!.AsArray().Single()!["count"]!.GetValue<int>());

            // The admin takes the start hash off (a new category version): the attempt names version 1, still judged by it.
            Assert.Null(categories.Save("glitched-cave", SpotCategory(startHash: "").Format(), "admin").error);
            Assert.Equal("green", Verdict(a.View(AId(1))));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void StartEnd_ARunByTheCategorysRule_NothingToSay()
    {
        // The first input one frame after the clock's zero (the frame the input came in counts), the end right after its event.
        Assert.Empty(Attempts.StartEnd(Run(), NewGameCategory()));
        // A key held when control arrives: the clock reads 0 on the first-input line.
        Assert.Empty(Attempts.StartEnd(Run(inputMs: 12, zeroMs: 12), NewGameCategory()));
    }

    [Fact]
    public void StartEnd_TheEnd_WithinATenthOfASecondAfterTheCategorysEndEvent()
    {
        var cat = NewGameCategory();
        Assert.Empty(Attempts.StartEnd(Run(eventMs: 20_000, endMs: 20_000 + Attempts.StartEndWithinMs), cat));
        var late = Assert.Single(Attempts.StartEnd(Run(eventMs: 20_000, endMs: 20_001 + Attempts.StartEndWithinMs), cat));
        Assert.StartsWith("The run did not end at the category's end", late);
        Assert.Contains("'End button pressed'", late);
        Assert.Contains("0.1 s before the end", late);

        // Finished by hand, with no end button at all - or 12 s after one.
        Assert.Contains("has no 'End button pressed'", Assert.Single(Attempts.StartEnd(Run(eventMs: -1), cat)));
        Assert.Contains("12.0 s before the end", Assert.Single(Attempts.StartEnd(Run(eventMs: 8_000, endMs: 20_000), cat)));
        // The autosplitter's moment is not the category's end.
        Assert.Single(Attempts.StartEnd(Run(endKind: "game-end"), cat));

        // A category that ends on another event wants that one.
        var machine = NewGameCategory(end: "megan-to-machine");
        Assert.Empty(Attempts.StartEnd(Run(endKind: "megan-to-machine"), machine));
        Assert.Contains("'Megan into the artifact'", Assert.Single(Attempts.StartEnd(Run(endKind: "end-button"), machine)));
    }

    [Fact]
    public void StartEnd_TheClock_FirstInput_RedWhenItStartedLater()
    {
        var cat = NewGameCategory();
        // The clock's zero up to 0.1 s after the first input's line: fine. (No reading on that line: the timer was not running yet.)
        Assert.Empty(Attempts.StartEnd(Run(inputMs: 4_000, zeroMs: 4_000 + Attempts.StartEndWithinMs), cat));
        var late = Assert.Single(Attempts.StartEnd(Run(inputMs: 4_000, zeroMs: 4_001 + Attempts.StartEndWithinMs), cat));
        Assert.StartsWith("The clock did not start at the category's start (on the runner's first input)", late);
        Assert.Contains("0.1 s later", late);
        // A key held through the load, the clock started 9 s into the run (the hole T-0536 closed).
        Assert.Contains("9.0 s later", Assert.Single(Attempts.StartEnd(Run(inputMs: 0, zeroMs: 9_000), cat)));

        // Before the input: a long frame is not a wrong start, a second is.
        Assert.Empty(Attempts.StartEnd(Run(inputMs: 4_000, zeroMs: 4_000 - Attempts.StartEarlyMs), cat));
        var early = Assert.Single(Attempts.StartEnd(Run(inputMs: 4_000, zeroMs: 3_999 - Attempts.StartEarlyMs), cat));
        Assert.Contains("1.0 s earlier", early);

        // No first input in the log of a finished run.
        Assert.Contains("has no first input", Assert.Single(Attempts.StartEnd(Run(inputMs: -1), cat)));
    }

    [Fact]
    public void StartEnd_TheClock_Control_FromTheAttemptsFirstStep()
    {
        var cat = NewGameCategory(clock: RunCategory.ClockControl);
        Assert.Empty(Attempts.StartEnd(Run(zeroMs: 0), cat));
        Assert.Empty(Attempts.StartEnd(Run(zeroMs: 0, inputMs: -1), cat));   // the first input does not matter
        // Started on the first input instead: the time before it was free.
        var late = Assert.Single(Attempts.StartEnd(Run(inputMs: 4_000, zeroMs: 4_000), cat));
        Assert.StartsWith("The clock did not start at the category's start (when control arrives)", late);
        Assert.Contains("4.0 s later", late);
        // And the other way round: a first-input category, a clock from control.
        Assert.Contains("4.0 s earlier", Assert.Single(Attempts.StartEnd(Run(inputMs: 4_000, zeroMs: 0), NewGameCategory())));
    }

    [Fact]
    public void StartEnd_BothWrong_BothSaid()
    {
        var bad = Attempts.StartEnd(Run(inputMs: 0, zeroMs: 9_000, eventMs: -1), NewGameCategory());
        Assert.Equal(2, bad.Count);
        Assert.StartsWith("The run did not end", bad[0]);
        Assert.StartsWith("The clock did not start", bad[1]);
    }

    [Theory]
    [InlineData("0.24.458")]   // ended its runs by hand: not judged by a rule it never had
    [InlineData("0.24.0")]
    [InlineData("test")]
    [InlineData("")]
    public void StartEnd_AnOlderPluginIsNotJudged(string plugin)
    {
        Assert.Empty(Attempts.StartEnd(Run(plugin, inputMs: 0, zeroMs: 9_000, eventMs: -1), NewGameCategory()));
    }

    [Fact]
    public void StartEnd_OnlyAFinishedRunOfANewGameCategory()
    {
        var cat = NewGameCategory();
        Assert.Single(Attempts.StartEnd(Run(eventMs: -1), cat));
        Assert.Single(Attempts.StartEnd(Run("0.25.0", eventMs: -1), cat));   // every later plugin too
        Assert.Empty(Attempts.StartEnd(Run(eventMs: -1, reason: "reset"), cat));
        Assert.Empty(Attempts.StartEnd(Run(eventMs: -1, reason: "death"), cat));
        Assert.Empty(Attempts.StartEnd(Run(eventMs: -1), null));            // a category the site does not have
        var byHand = NewGameCategory();
        byHand.Start = RunCategory.StartByHand;
        Assert.Empty(Attempts.StartEnd(Run(eventMs: -1), byHand));
        Assert.Empty(Attempts.StartEnd(null, cat));
        Assert.Empty(Attempts.StartEnd(AttemptChain.Read("nonsense"), cat));
    }

    [Fact]
    public void StartEnd_IsRedInTheVerdict_WhateverTheCodes()
    {
        var off = Attempts.StartEnd(Run(eventMs: -1), NewGameCategory());
        var (v, why) = Attempts.Overall("green", new[] { "ok" }, Report(), None, null, null, off);
        Assert.Equal("red", v);
        Assert.Contains(off[0], why);
        // A category without the anti-splice codes still has a start and an end.
        (v, why) = Attempts.Overall("amber", new[] { "offline" }, Report(), None, NewGameCategory(antiSplice: false), null, off);
        Assert.Equal("red", v);
        Assert.Contains(off[0], why);
        // Nothing off: the verdict is what it was.
        Assert.Equal("green", Attempts.Overall("green", new[] { "ok" }, Report(), None, null, null, new List<string>()).verdict);
    }

    [Fact]
    public void StartEnd_JudgedWhenTheLogArrives_AndOnTheAttemptsPage_OnlyAGoodRunIsOnTheBoard()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new Store(dir);
            var categories = new Categories(store, () => Issued);
            Assert.Null(categories.Save("any-normal", NewGameCategory().Format(), "admin").error);
            var a = new Attempts(store, dir, () => Issued, categories);
            var rep = new RunReport { Attempt = 1, Started = "Normal", PluginVersion = Since, GameHash = RunReport.KnownGameHashes[0], Difficulty = "Normal",
                                      Category = "any-normal", CategoryVersion = 1, NewGameDifficulty = "Normal", NewGameSpawn = "planecrashPos14" };
            rep.NewGameHash = rep.ExpectedNewGameHash();
            string report = rep.Format();
            JsonNode Json(object o) => System.Text.Json.JsonSerializer.SerializeToNode(o);
            string[] Why(JsonNode n) => n!["why"]!.AsArray().Select(x => x!.GetValue<string>()).ToArray();

            // By the rule: green, and on the category's board.
            var good = a.Log(Runner, AId(1), RunLog(Since, id: AId(1), eventMs: 3_000, endMs: 3_001, inputMs: 500, zeroMs: 490,
                                                    nonce: StartOnline(a, Runner, AId(1)), report: report));
            Assert.Equal(200, good.Status);
            Assert.Equal("green", Json(good.Body)!["verdict"]!.GetValue<string>());
            // Finished with no end button (a changed plugin's manual finish): red, with the reason, and not listed.
            var bad = a.Log(Runner, AId(2), RunLog(Since, id: AId(2), eventMs: -1, endMs: 2_001, inputMs: 500, zeroMs: 490,
                                                   nonce: StartOnline(a, Runner, AId(2)), report: report));
            Assert.Equal(200, bad.Status);
            Assert.Equal("red", Json(bad.Body)!["verdict"]!.GetValue<string>());
            Assert.Contains(Why(Json(bad.Body)), w => w.StartsWith("The run did not end at the category's end"));

            var view = Json(a.View(AId(2)));
            Assert.Equal("red", view!["verdict"]!.GetValue<string>());
            Assert.Contains(Why(view), w => w.StartsWith("The run did not end at the category's end"));
            Assert.Equal("green", Json(a.View(AId(1)))!["verdict"]!.GetValue<string>());
            Assert.Equal(1, Json(a.Official())!.AsArray().Single()!["count"]!.GetValue<int>());

            // The same bad log from the release before: not judged by the rule.
            var old = a.Log(Runner, AId(3), RunLog("0.24.458", id: AId(3), eventMs: -1, endMs: 2_001, inputMs: 500, zeroMs: 490,
                                                   nonce: StartOnline(a, Runner, AId(3)), report: report));
            Assert.Equal("green", Json(old.Body)!["verdict"]!.GetValue<string>());
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    // --- co-op (T-2807) ------------------------------------------------------------

    private const string TeamWord = "0123456789abcdef";

    private static RunCategory CoopCategory()
    {
        var c = new RunCategory { Id = "co-op-any", Name = "Co-op Any%", Version = 1, Status = "published", Start = RunCategory.StartNewGame, Multiplayer = "yes", Source = "cat1" };
        c.Rules.Add("Limit 5 players");
        return c;
    }

    private static RunReport CoopReport(int players = 2, string word = TeamWord)
    {
        var rep = new RunReport { Attempt = 1, Started = "Normal", PluginVersion = Since, GameHash = RunReport.KnownGameHashes[0], Difficulty = "Normal", Multiplayer = true,
                                  Category = "co-op-any", CategoryVersion = 1, NewGameDifficulty = "Normal", NewGameSpawn = "planecrashPos14", Team = word, TeamPlayers = players };
        rep.NewGameHash = rep.ExpectedNewGameHash();
        return rep;
    }

    /// A co-op log as the plugin writes it: control at 0, the first input at 500, n/n at
    /// `readyMs`, the cutscene 1.03 s later and the final timer the one of n/n.
    private static string CoopLog(string id, string runner, string nonce, long readyMs, RunReport report, bool ready = true, long early = 0)
    {
        var c = new AttemptChain();
        c.Header(id, runner, "Runner", Since, "co-op-any", "newgame Normal planecrashPos14", "h", "seed", new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc));
        long end = readyMs + 1_030;
        long Timer(long ms) => ms >= 490 ? ms - 490 : -1;
        var lines = new List<(long ms, int order, Action write)>();
        for (long ms = 0; ms < end; ms += 1000) { long at = ms; lines.Add((at, 2, () => c.Step(at, Timer(at), true, 0, 0, 0, at))); }
        if (nonce != null) lines.Add((300, 0, () => c.Nonce(300, nonce)));
        lines.Add((500, 1, () => c.Event(500, 10, "first-input", true, 0, 0, 0, "the runner took control")));
        if (ready) lines.Add((readyMs, 1, () => c.Event(readyMs, Timer(readyMs), CoopRun.Ready, true, 0, 0, 0, "2/2")));
        lines.Add((end, 1, () => c.Event(end, -1, "end-button", true, 0, 0, 0, "crash")));
        foreach (var l in lines.OrderBy(l => l.ms).ThenBy(l => l.order)) l.write();
        c.End(end + 1, "finished", Timer(readyMs) - early);
        return c.Text + AttemptChain.ReportMarker + "\n" + report.Format();
    }

    [Fact]
    public void StartEnd_Coop_EndsWhenEveryPlayerIsAtThePanel()
    {
        List<string> Off(bool ready = true, long early = 0)
        {
            var r = AttemptChain.Read(CoopLog(AId(1), Runner, null, 9_500, CoopReport(), ready, early));
            Assert.Null(r.Error);
            Assert.Empty(Attempts.Implausibles(r));   // steps read past the final timer are no contradiction
            return Attempts.StartEnd(r, CoopCategory());
        }
        Assert.Empty(Off());
        Assert.Contains("never shows every player", Assert.Single(Off(ready: false)));
        Assert.Contains("3.0 s before every player", Assert.Single(Off(early: 3_000)));
        Assert.Empty(Off(early: -1_030));   // the time of the cutscene: later, never better
    }

    [Fact]
    public void Judge_Coop_WantsATeamWithinTheLimit()
    {
        string Bad(RunReport r) => string.Join("|", Categories.Judge(r, CoopCategory()).Where(f => f.Level == "bad").Select(f => f.Text));
        Assert.Equal("", Bad(CoopReport()));
        Assert.Equal("", Bad(CoopReport(5)));
        Assert.Contains("allows 5", Bad(CoopReport(6)));
        Assert.Contains("no other player", Bad(CoopReport(1)));
        var single = CoopReport(word: "");
        single.NewGameHash = single.ExpectedNewGameHash();
        Assert.Contains("not started as a co-op run", Bad(single));
        Assert.Equal(0, Categories.PlayerLimit(new[] { "No limit on players" }));
    }

    [Fact]
    public void CoopBoard_ATeamOnce_TimedByItsSlowest_OnlyWhenEveryPlayerIsIn()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            long now = Issued;
            var store = new Store(dir);
            var categories = new Categories(store, () => now);
            Assert.Null(categories.Save("co-op-any", CoopCategory().Format(), "admin").error);
            var a = new Attempts(store, dir, () => now, categories);
            JsonNode Json(object o) => System.Text.Json.JsonSerializer.SerializeToNode(o);
            void Up(int n, string runner, long readyMs, RunReport rep, bool ready = true) =>
                Assert.Equal(200, a.Log(runner, AId(n), CoopLog(AId(n), runner, Json(a.Start(runner, AId(n), "co-op-any", "").Body)!["nonce"]!.GetValue<string>(), readyMs, rep, ready)).Status);
            CategoryBoardData Board(string runner, string view = "top") => CategoryBoard.Parse(a.CategoryBoardText("co-op-any", null, view, runner));
            const string Runner3 = "r-00000000000000cc";

            Up(1, Runner, 3_000, CoopReport());
            Assert.Equal("green", Json(a.View(AId(1)))!["verdict"]!.GetValue<string>());
            Assert.DoesNotContain(TeamWord, Json(a.View(AId(1)))!.ToJsonString());
            // Alone so far: on nobody's board, in the runner's own list.
            Assert.Empty(Board(Runner).Runs);
            Assert.Null(Board(Runner).You);
            Assert.Equal("amber", Assert.Single(Board(Runner, "mine").Runs).Verdict);
            Assert.Empty(Board(Runner2, "mine").Runs);

            // The teammate started moving later or finished later: the longest time counts, one row for both.
            Up(2, Runner2, 3_400, CoopReport());
            foreach (string who in new[] { Runner, Runner2 })
            {
                var row = Assert.Single(Board(who).Runs);
                Assert.Equal((1, AId(2), 2_910L, who), (row.Rank, row.AttemptId, row.TimerMs, row.RunnerId));
                Assert.Contains(" + ", row.Name);
                Assert.Equal(AId(2), Board(who).You.AttemptId);
                Assert.Single(Board(who, "mine").Runs);
                Assert.Equal(1, Assert.Single(a.BestOf(who)).Place);
            }
            Assert.Null(Board(Runner3).You);
            Assert.Equal(1, Json(a.Official())!.AsArray().Single()!["count"]!.GetValue<int>());
            // Both attempts' pages name the team's place.
            foreach (int n in new[] { 1, 2 }) Assert.Equal(1, Json(a.View(AId(n)))!["board"]!["place"]!.GetValue<int>());

            // Another team with one of them, faster; then a run whose teammate's attempt is red.
            Up(3, Runner, 2_000, CoopReport(word: "aaaaaaaaaaaaaaaa"));
            Up(4, Runner3, 2_100, CoopReport(word: "aaaaaaaaaaaaaaaa"));
            Up(5, Runner, 1_500, CoopReport(word: "bbbbbbbbbbbbbbbb"));
            Up(6, Runner2, 1_500, CoopReport(word: "bbbbbbbbbbbbbbbb"), ready: false);
            var both = Board(Runner);
            Assert.Equal(new[] { AId(4), AId(2) }, both.Runs.Select(r => r.AttemptId).ToArray());
            Assert.Equal(AId(4), both.You.AttemptId);
            Assert.Equal(AId(2), Board(Runner2).You.AttemptId);
            // Three were in the game, two sent it: waits for the third.
            Up(7, Runner, 1_200, CoopReport(3, "cccccccccccccccc"));
            Up(8, Runner2, 1_200, CoopReport(3, "cccccccccccccccc"));
            Assert.Equal(2, Board(Runner).Runs.Count);
            // Whoever got hold of the word: a stranger's later attempt under it joins nobody's run.
            now += 60_000;
            Up(11, Runner3, 3_600, CoopReport());
            Assert.Equal(2_910L, Board(Runner2).You.TimerMs);
            Assert.DoesNotContain(Board(Runner3).Runs, r => r.AttemptId == AId(11));
            Assert.Contains(Board(Runner3, "mine").Runs, r => r.AttemptId == AId(11) && r.Verdict == "amber");
            Assert.False(Json(a.View(AId(11)))!["board"]!["listed"]!.GetValue<bool>());
            Assert.Equal(0, Json(a.View(AId(11)))!["board"]!["place"]!.GetValue<int>());
            // Nor does it take a red teammate's place, started in time or not; the red one's page has no place.
            Up(12, Runner3, 1_600, CoopReport(word: "bbbbbbbbbbbbbbbb"));
            Assert.Equal(2, Board(Runner3).Runs.Count);
            Assert.Equal(0, Json(a.View(AId(6)))!["board"]!["place"]!.GetValue<int>());
            Up(13, Runner, 2_500, CoopReport(word: "eeeeeeeeeeeeeeee"));
            Up(14, Runner2, 2_500, CoopReport(word: "eeeeeeeeeeeeeeee"), ready: false);
            Up(15, Runner3, 2_500, CoopReport(word: "eeeeeeeeeeeeeeee"));
            Assert.Equal(2, Board(Runner3).Runs.Count);
            // With speedrun.com's runs in, both players' pages give their run's place, though one has a faster team.
            foreach (var src in new[] { null, new SpeedrunRuns(store) })
                foreach (int n in new[] { 1, 2 }) Assert.Equal(2, Json(a.View(AId(n), null, src))!["board"]!["place"]!.GetValue<int>());
            // One player's two attempts are not a team.
            Up(9, Runner3, 1_100, CoopReport(word: "dddddddddddddddd"));
            Up(10, Runner3, 1_100, CoopReport(word: "dddddddddddddddd"));
            Assert.Equal(2, Board(Runner3).Runs.Count);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void CoopBoard_FourPlayers_JoiningLeavingAndTooMany()
    {
        string dir = Path.Combine(Path.GetTempPath(), "forest-site-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            long now = Issued;
            var store = new Store(dir);
            var categories = new Categories(store, () => now);
            Assert.Null(categories.Save("co-op-any", CoopCategory().Format(), "admin").error);
            var a = new Attempts(store, dir, () => now, categories);
            JsonNode Json(object o) => System.Text.Json.JsonSerializer.SerializeToNode(o);
            string Begin(int n, string runner) => Json(a.Start(runner, AId(n), "co-op-any", "").Body)!["nonce"]!.GetValue<string>();
            void End(int n, string runner, string nonce, long readyMs, RunReport rep) =>
                Assert.Equal(200, a.Log(runner, AId(n), CoopLog(AId(n), runner, nonce, readyMs, rep)).Status);
            CategoryBoardData Board(string runner, string view = "top") => CategoryBoard.Parse(a.CategoryBoardText("co-op-any", null, view, runner));
            string[] four = { Runner, Runner2, "r-00000000000000cc", "r-00000000000000dd" };
            const string Fifth = "r-00000000000000ee", Sixth = "r-00000000000000ff";
            RunReport Four() => CoopReport(4, "aaaaaaaaaaaaaaaa");

            // Each gets control and joins at another moment, the last one 2 s into the run; all end together.
            string[] nonce = new string[4];
            for (int i = 0; i < 3; i++) { nonce[i] = Begin(i + 1, four[i]); now += 300; }
            now += 1_100;
            nonce[3] = Begin(4, four[3]);
            now += 2_000;
            for (int i = 0; i < 4; i++)
            {
                Assert.Empty(Board(four[0]).Runs);   // not before the fourth one's attempt is in
                End(i + 1, four[i], nonce[i], i == 3 ? 2_000 : 4_000 - 300 * i, Four());
            }
            foreach (string who in four)
            {
                var row = Assert.Single(Board(who).Runs);
                Assert.Equal((1, AId(1), 3_510L, who), (row.Rank, row.AttemptId, row.TimerMs, row.RunnerId));   // the first to move: the longest time
                Assert.Equal(4, row.Name.Split(" + ").Length);
                Assert.Equal(AId(1), Board(who).You.AttemptId);
                Assert.Single(Board(who, "mine").Runs);
            }
            for (int n = 1; n <= 4; n++) Assert.Equal(1, Json(a.View(AId(n)))!["board"]!["place"]!.GetValue<int>());
            Assert.Null(Board(Fifth).You);

            // One of four leaves for good: three finish, the report still says four, and no team is on the board.
            RunReport Left() => CoopReport(4, "bbbbbbbbbbbbbbbb");
            now += 60_000;
            for (int i = 0; i < 4; i++) nonce[i] = Begin(11 + i, four[i]);
            for (int i = 0; i < 3; i++) End(11 + i, four[i], nonce[i], 3_000, Left());
            Assert.Equal(AId(1), Assert.Single(Board(Runner).Runs).AttemptId);
            Assert.Contains(Board(Runner, "mine").Runs, r => r.AttemptId == AId(11) && r.Verdict == "amber");

            // The same, but they come back into the game: a new attempt under the team's word completes it.
            RunReport Back() => CoopReport(4, "cccccccccccccccc");
            now += 60_000;
            for (int i = 0; i < 4; i++) nonce[i] = Begin(21 + i, four[i]);
            now += 1_500;
            string again = Begin(25, four[3]);
            for (int i = 0; i < 3; i++) End(21 + i, four[i], nonce[i], 3_200, Back());
            Assert.Single(Board(Runner).Runs);
            End(25, four[3], again, 1_600, Back());
            Assert.Equal(2_710L, Assert.Single(Board(four[3]).Runs).TimerMs);   // the board shows a team's best

            // Six at once is over the category's limit: nobody's attempt counts.
            now += 60_000;
            string[] six = four.Append(Fifth).Append(Sixth).ToArray();
            for (int i = 0; i < 6; i++) End(31 + i, six[i], Begin(31 + i, six[i]), 1_500, CoopReport(6, "dddddddddddddddd"));
            Assert.Equal("red", Json(a.View(AId(31)))!["verdict"]!.GetValue<string>());
            Assert.DoesNotContain(Board(Fifth).Runs, r => r.TimerMs < 2_000);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public async Task CoopLog_IsServedWithoutTheTeamsWord()
    {
        string token = await Register(Runner);
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + AId(1) + "/log",
            new StringContent(CoopLog(AId(1), Runner, null, 3_000, CoopReport()), Encoding.UTF8, "text/plain"))).StatusCode);
        string log = await _http.GetStringAsync("/api/attempts/" + AId(1) + "/log");
        Assert.Contains("team = (private) 2", log);
        Assert.DoesNotContain(TeamWord, log);
    }

    [Fact]
    public void MergeTeams_ARowPerTeam_SpeedruncomsTeamIsTheToolsWhenAllAreLinked()
    {
        SpeedrunRuns.SrcRun Src(string id, long ms, params string[] players) =>
            new(id, "co-op-any", players.Select(p => new SpeedrunRuns.Player(p, p.ToUpperInvariant())).ToList(), ms, "2026-01-01", "https://www.speedrun.com/x/run/" + id);
        SpeedrunRuns.ToolRun Tool(long ms) => new("a1", Runner2, "A + B", ms, 1, "green", 1, new long[0], new[] { Runner2, Runner });
        string Link(string p) => p == "a" ? Runner : p == "b" ? Runner2 : null;
        var src = new[] { Src("r1", 60_000, "b", "a"), Src("r2", 70_000, "a", "b"), Src("r3", 65_000, "a", "z"), Src("r4", 90_000, "z", "a") };

        var rows = SpeedrunRuns.MergeTeams(new[] { Tool(60_400) }, src, Link, Runner);
        Assert.Equal(new[] { ("tool", "A + B", 1), ("speedrun.com", "A + Z", 2) }, rows.Select(r => (r.Source, r.Name, r.Rank)).ToArray());
        Assert.Equal("r1", rows[0].SrcRunId);
        Assert.Equal(Runner, rows[1].RunnerId);
        // speedrun.com's is faster: its row, the tool's under it.
        rows = SpeedrunRuns.MergeTeams(new[] { Tool(80_000) }, src, Link, null);
        Assert.Equal(("speedrun.com", 60_000L, "a1", ""), (rows[0].Source, rows[0].TimerMs, rows[0].Tool.AttemptId, rows[0].RunnerId));
        Assert.Equal(2, rows.Count);
    }

    [Fact]
    public async Task AttemptView_CarriesThePathForTheMapReplay()
    {
        string token = await Register(Runner);
        Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + AId(1) + "/log",
            new StringContent(FinishedLog(AId(1), "any-normal", 60_000), Encoding.UTF8, "text/plain"))).StatusCode);
        var view = await _http.GetFromJsonAsync<JsonObject>("/api/attempts/" + AId(1));
        var path = view["path"]!.AsArray();
        Assert.Equal(3, path.Count);
        Assert.Equal(new[] { 3.0, 3.0, 0.0, 0.0 }, path[2]!.AsArray().Take(4).Select(v => (double)v!));
    }

    [Fact]
    public async Task AttemptMarks_AreTheSavedRunsOfTheSameRunnerTimerAndMoment()   // T-2327
    {
        string token = await Register(Runner);
        async Task Up(int n, long timerMs, string reason = "finished") =>
            Assert.Equal(HttpStatusCode.OK, (await Post(token, "/api/attempts/" + AId(n) + "/log",
                new StringContent(FinishedLog(AId(n), "any-normal", timerMs, reason, endMs: timerMs + 30_000), Encoding.UTF8, "text/plain"))).StatusCode);
        async Task Save(string segment, float duration, int second, string kind)
        {
            var seg = new Segment { Id = segment, Name = segment, Category = "Test" };
            seg.Start = new Trigger { Kind = TriggerKind.Zone, Position = new UnityEngine.Vector3(0, 0, 0), Radius = 3 };
            seg.End = new Trigger { Kind = TriggerKind.Zone, Position = new UnityEngine.Vector3(0, 0, 40), Radius = 3 };
            var run = new Attempt { AnchorLabel = segment, Route = seg.RouteFingerprint(), Duration = duration, Completed = true, RunnerId = Runner, RunnerName = "Runner",
                                    RecordedUtc = new DateTime(2026, 10, 4, 12, 0, 0, DateTimeKind.Utc).AddSeconds(second) };   // when its clock started; the attempt began at 12:00:00
            for (int i = 0; i <= 10; i++) run.Samples.Add(new RunSample { T = duration / 10 * i, P = new UnityEngine.Vector3(0, 0, 4 * i), Speed = 6 });
            run.Events.Add(new RunEvent { T = 1f, Kind = RunAudit.Built, Detail = kind, P = new UnityEngine.Vector3(1, 2, 3) });
            run.Buildings.Add(new RunBuilding { T = 1f, State = RunBuilding.Built, Kind = kind, P = new UnityEngine.Vector3(4, 5, 6), Size = new UnityEngine.Vector3(1, 1, 1) });
            var bundle = new SegmentBundle { Segment = seg, Exported = "now", PluginVersion = "test" };
            bundle.Attempts.Add(AttemptFormat.Write(run));
            var sent = await Post(token, "/api/runs", new StringContent(bundle.Write(), Encoding.UTF8, "text/plain"));
            Assert.Single((await sent.Content.ReadFromJsonAsync<JsonObject>())!["added"]!.AsArray());
        }
        async Task<string> Marks(int n)
        {
            var m = await _http.GetFromJsonAsync<JsonObject>("/api/attempts/" + AId(n) + "/marks");
            return string.Join(",", m["events"]!.AsArray().Select(e => (string)e![2]).Concat(m["buildings"]!.AsArray().Select(x => (string)x![2])));
        }

        string own = OwnRunData.SegmentId("any-normal");
        await Up(1, 600_000);                                // ten minutes, its clock started within the first 30 s
        Assert.Equal("", await Marks(1));                    // no run saved
        await Save(own, 600f, 60, "Raft");                   // the same timer, started too late to be it
        await Save(own, 600f, -60, "Sled");                  // and too early
        await Save(own, 600.5f, 20, "Bed");                  // another timer
        await Save("s-0123456789ab", 600f, 20, "Fire");      // another spot
        Assert.Equal("", await Marks(1));
        await Save(own, 600f, 25, "LogCabin");
        Assert.Equal("Built: Log cabin,Log cabin", await Marks(1));

        // An unfinished run is private, and its answer says no more than a missing one's.
        await Up(2, 2_000, "reset");
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/attempts/" + AId(2) + "/marks")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/attempts/" + AId(3) + "/marks")).StatusCode);

        // A run held back or hidden shows nothing here either.
        using (var c = new Store(_data).Open())
        using (var cmd = c.CreateCommand()) { cmd.CommandText = "UPDATE runs SET held = 1"; cmd.ExecuteNonQuery(); }
        Assert.Equal("", await Marks(1));
    }
}
