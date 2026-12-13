using System;
using System.Text;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Run mode's attempt log and hash chain (phase 2): what the game shows
    // as codes must be exactly what the site recomputes from the log, and
    // any change to the log must change the codes after it.
    // ------------------------------------------------------------------
    public class AttemptChainTests
    {
        private static AttemptChain Sample(string nonce = "00ff")
        {
            AttemptChain c = new AttemptChain();
            c.Header("a-0123456789abcdef", "r-00000000000000aa", "Runner|x", "0.24.216", "Any%", "s-0123456789ab", "abc123",
                     "seed0001", new DateTime(2026, 10, 2, 12, 0, 0, DateTimeKind.Utc));
            c.Step(1000, -1, true, 1.234f, -2.5f, 300f);
            c.Nonce(1200, nonce);
            c.Step(2000, 500, true, 1.3f, -2.5f, 301f);
            c.Split(2500, 0, 1000);
            c.Step(3000, 1500, false, 0, 0, 0);
            c.End(3100, "finished", 1600);
            return c;
        }

        [Fact]
        public void StepGameClockColumnRoundTripsAndOldStepsStillRead()
        {
            AttemptChain c = new AttemptChain();
            c.Header("a-0123456789abcdef", "r-00000000000000aa", "R", "0.24.1", "Any%", "-", "-", "s", DateTime.UtcNow);
            c.Step(1000, -1, true, 1f, 2f, 3f);
            c.Step(2000, 500, true, 1f, 2f, 3f, 1990);
            Assert.Contains("|2000|500|100|200|300|1990" + "\n", c.Text);
            AttemptChain.Replay r = AttemptChain.Read(c.Text);
            Assert.Null(r.Error);
            Assert.Equal(-1, r.Step(1).GameMs);
            Assert.Equal(1990, r.Step(2).GameMs);
        }

        private static string ReadShared(string path)
        {
            using (System.IO.FileStream fs = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite))
            using (System.IO.StreamReader sr = new System.IO.StreamReader(fs))
                return sr.ReadToEnd();
        }

        [Fact]
        public void AppendedLogEqualsTextAndATruncatedOneStillReads()
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "appendlog-" + Guid.NewGuid().ToString("N"));
            string path = System.IO.Path.Combine(dir, "a.log");
            try
            {
                AttemptChain c = new AttemptChain();
                c.Header("a-0123456789abcdef", "r-00000000000000aa", "Runner", "0.24.216", "Any%", "s-0123456789ab", "abc123",
                         "seed0001", new DateTime(2026, 10, 2, 12, 0, 0, DateTimeKind.Utc));
                using (AppendLog log = new AppendLog(path))
                {
                    c.Step(1000, -1, true, 1f, 2f, 3f);
                    log.Sync(c);
                    c.Step(2000, 500, true, 1f, 2f, 3f);
                    log.Sync(c);
                    log.Sync(c);   // nothing new: nothing written
                    // Cut off here, no end line: still reads (crash recovery).
                    string cut = ReadShared(path);
                    AttemptChain.Replay r = AttemptChain.Read(cut);
                    Assert.Null(r.Error);
                    Assert.False(r.Ended);
                    Assert.Equal(2, r.Steps.Count);
                    c.End(2100, "finished", 1600);
                    log.Sync(c);
                }
                Assert.Equal(c.Text, ReadShared(path));
            }
            finally { try { System.IO.Directory.Delete(dir, true); } catch (Exception) { } }
        }

        private static AttemptChain Open()
        {
            AttemptChain c = new AttemptChain();
            c.Header("a-0123456789abcdef", "r-00000000000000aa", "Runner", "0.24.216", "Any%", "s-0123456789ab", "abc123",
                     "seed0001", new DateTime(2026, 10, 2, 12, 0, 0, DateTimeKind.Utc));
            c.Step(1000, -1, true, 1f, 2f, 3f);
            return c;
        }

        [Fact]
        public void FinishWritesExactlyTheUploadedText()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "appendlog-" + Guid.NewGuid().ToString("N") + ".log");
            try
            {
                AttemptChain c = Open();
                AppendLog log = new AppendLog(path);
                log.Sync(c);
                c.Step(2000, 500, true, 1f, 2f, 3f);
                c.End(2100, "finished", 1600);
                log.Finish(c, "report line\n");
                Assert.Equal(AttemptChain.WithReport(c.Text, "report line\n"), ReadShared(path));
            }
            finally { try { System.IO.File.Delete(path); } catch (Exception) { } }
        }

        private sealed class FailOnce : System.IO.MemoryStream
        {
            public bool Fail;
            public override void Write(byte[] buffer, int offset, int count)
            {
                if (Fail) { Fail = false; base.Write(buffer, offset, count / 2); throw new System.IO.IOException("disk"); }
                base.Write(buffer, offset, count);
            }
        }

        [Fact]
        public void AFailedWriteIsRewrittenWholeNotAppendedTwice()
        {
            System.Collections.Generic.List<FailOnce> streams = new System.Collections.Generic.List<FailOnce>();
            AppendLog log = new AppendLog("x.log", delegate(string p) { FailOnce s = new FailOnce(); streams.Add(s); return s; });
            AttemptChain c = Open();
            log.Sync(c);
            c.Step(2000, 500, true, 1f, 2f, 3f);
            streams[0].Fail = true;
            Assert.Throws<System.IO.IOException>(delegate { log.Sync(c); });
            c.Step(3000, 900, true, 1f, 2f, 3f);
            log.Sync(c);   // a fresh stream, the whole text once
            Assert.Equal(2, streams.Count);
            Assert.Equal(c.Text, Encoding.UTF8.GetString(streams[1].ToArray()));
            c.Step(4000, 1200, true, 1f, 2f, 3f);
            log.Sync(c);   // then appending goes on
            Assert.Equal(2, streams.Count);
            Assert.Equal(c.Text, Encoding.UTF8.GetString(streams[1].ToArray()));
        }

        [Fact]
        public void RecoveryBuildsTheUploadedTextForEveryFileFormat()
        {
            AttemptChain c = Open();
            // new format: chain lines in the open file, the report in its own file
            Assert.Equal(c.Text + "[report]\nrep\n", AttemptChain.Recovered(c.Text, "rep\n"));
            // new format, no report file
            Assert.Equal(c.Text + "[report]\n", AttemptChain.Recovered(c.Text, ""));
            // v0.24.409 and earlier: marker and report already in the file, sent as it is
            string old = c.Text + "[report]\nold rep\n";
            Assert.Equal(old, AttemptChain.Recovered(old, ""));
            Assert.Equal(old, AttemptChain.Recovered(old, "other"));
            Assert.Equal(c.Text + "[report]", AttemptChain.Recovered(c.Text + "[report]", ""));
        }

        [Fact]
        public void RecoveredLogIsTheChainPlusMarkerPlusSavedReport()
        {
            AttemptChain c = new AttemptChain();
            c.Header("a-0123456789abcdef", "r-00000000000000aa", "Runner", "0.24.216", "Any%", "s-0123456789ab", "abc123",
                     "seed0001", new DateTime(2026, 10, 2, 12, 0, 0, DateTimeKind.Utc));
            c.Step(1000, -1, true, 1f, 2f, 3f);
            Assert.Equal(c.Text + "[report]\nreport line\n", AttemptChain.WithReport(c.Text, "report line\n"));
            Assert.Equal(c.Text + "[report]\n", AttemptChain.WithReport(c.Text, null));   // no report file: marker + empty
            AttemptChain.Replay r = AttemptChain.Read(AttemptChain.WithReport(c.Text, "report line\n"));
            Assert.Null(r.Error);
            Assert.False(r.Ended);
            Assert.Equal("report line", r.Report);
        }

        [Fact]
        public void ReplayRecomputesEveryCode()
        {
            AttemptChain c = Sample();
            AttemptChain.Replay r = AttemptChain.Read(c.Text + AttemptChain.ReportMarker + "\nreport line\n");
            Assert.Null(r.Error);
            Assert.Equal("a-0123456789abcdef", r.AttemptId);
            Assert.Equal("Runner x", r.RunnerName);    // a | in a name cannot break the line
            Assert.Equal("s-0123456789ab", r.SpotId);
            Assert.Equal(3, r.Steps.Count);
            Assert.Equal("00ff", r.Nonce);
            Assert.Equal(1200, r.NonceMs);
            Assert.Equal(1, r.Splits);
            Assert.True(r.Ended);
            Assert.Equal("finished", r.EndReason);
            Assert.Equal(1600, r.FinalTimerMs);
            Assert.Equal("report line", r.Report);
            Assert.Equal(c.Code, r.Steps[2].Code);
            Assert.Equal(c.Head, r.FinalHead);
            Assert.Equal(-1, r.Steps[0].TimerMs);
        }

        [Fact]
        public void PositionsAreWholeCentimetres()
        {
            string text = Sample().Text;
            Assert.Contains("step|1|1000|-|123|-250|30000\n", text);
            Assert.Contains("step|3|3000|1500|-|-|-\n", text);
        }

        [Fact]
        public void AnotherNonceChangesEveryLaterCode()
        {
            AttemptChain.Replay a = AttemptChain.Read(Sample("00ff").Text);
            AttemptChain.Replay b = AttemptChain.Read(Sample("00fe").Text);
            Assert.Equal(a.Steps[0].Head, b.Steps[0].Head);   // before the nonce: the same
            Assert.NotEqual(a.Steps[1].Head, b.Steps[1].Head);
            Assert.NotEqual(a.Steps[2].Head, b.Steps[2].Head);
        }

        [Fact]
        public void AnEditedLogDoesNotRead_OrReadsWithOtherHeads()
        {
            string text = Sample().Text;
            AttemptChain.Replay good = AttemptChain.Read(text);

            // A moved position: still a log, but every head from there differs.
            AttemptChain.Replay moved = AttemptChain.Read(text.Replace("step|2|2000|500|130|", "step|2|2000|500|131|"));
            Assert.Null(moved.Error);
            Assert.Equal(good.Steps[0].Head, moved.Steps[0].Head);
            Assert.NotEqual(good.Steps[1].Head, moved.Steps[1].Head);

            // A dropped step, time going back, an unknown line, a line after the end.
            Assert.NotNull(AttemptChain.Read(text.Replace("step|2|2000|500|130|-250|30100\n", "")).Error);
            Assert.NotNull(AttemptChain.Read(text.Replace("step|3|3000|", "step|3|1500|")).Error);
            Assert.NotNull(AttemptChain.Read(text.Replace("split|", "spilt|")).Error);
            Assert.NotNull(AttemptChain.Read(text + "step|4|4000|-|-|-|-\n").Error);
            Assert.NotNull(AttemptChain.Read("hello\n").Error);
        }

        [Fact]
        public void TheReportIsNotFolded()
        {
            string text = Sample().Text;
            AttemptChain.Replay a = AttemptChain.Read(text + "[report]\nclean\n");
            AttemptChain.Replay b = AttemptChain.Read(text + "[report]\nsomething else\n");
            Assert.Equal(a.FinalHead, b.FinalHead);
        }

        [Fact]
        public void CodesAreSixReadableCharacters()   // T-0479: 30 bits; four (20 bits) in a format 1 log
        {
            Assert.Equal("000000", AttemptChain.CodeOf(new byte[] { 0, 0, 0, 0 }));
            Assert.Equal("ZZZZZZ", AttemptChain.CodeOf(new byte[] { 0xff, 0xff, 0xff, 0xfc }));
            Assert.Equal("ZZZZZZ", AttemptChain.CodeOf(new byte[] { 0xff, 0xff, 0xff, 0xff }));   // bits 31-32 are not used
            Assert.Equal("100000", AttemptChain.CodeOf(new byte[] { 0x08, 0, 0, 0 }));   // the top 5 bits first
            Assert.Equal("000001", AttemptChain.CodeOf(new byte[] { 0, 0, 0, 0x04 }));   // the 30th bit last
            Assert.Equal("0000", AttemptChain.CodeOf(new byte[] { 0, 0, 0, 0 }, 4));
            Assert.Equal("ZZZZ", AttemptChain.CodeOf(new byte[] { 0xff, 0xff, 0xf0, 0 }, 4));
            Assert.Equal("1000", AttemptChain.CodeOf(new byte[] { 0x08, 0, 0, 0 }, 4));
            // The four-character code is the six's first four (the same top bits).
            byte[] h = { 0x5a, 0xc3, 0x91, 0x7e };
            Assert.StartsWith(AttemptChain.CodeOf(h, 4), AttemptChain.CodeOf(h));
            foreach (char c in "ILOU") Assert.DoesNotContain(c, AttemptChain.Alphabet);

            Assert.Equal("1A0Z", AttemptChain.NormaliseCode("la-oz"));
            Assert.Equal("1A0Z", AttemptChain.NormaliseCode(" 1 A 0 Z "));
            Assert.Equal("1A0Z2B", AttemptChain.NormaliseCode("la0z-2b"));
            Assert.Null(AttemptChain.NormaliseCode("1A0"));
            Assert.Null(AttemptChain.NormaliseCode("1A0U"));
            Assert.Null(AttemptChain.NormaliseCode("1A0Z2"));
            Assert.Null(AttemptChain.NormaliseCode("1A0Z2B3"));
        }

        [Fact]
        public void NewLogsShowSixCharacterCodes_OldLogsReadWithFour()
        {
            AttemptChain c = Sample();
            Assert.StartsWith(AttemptChain.FormatLine + "\n", c.Text);
            Assert.Equal(6, c.Code.Length);
            AttemptChain.Replay now = AttemptChain.Read(c.Text);
            Assert.Null(now.Error);
            Assert.Equal(6, now.CodeLength);
            Assert.Equal(c.Code, now.Steps[now.Steps.Count - 1].Code);

            // A log written before T-0479: the same lines under format 1.
            string old = AttemptChain.FormatLineV1 + c.Text.Substring(AttemptChain.FormatLine.Length);
            AttemptChain.Replay before = AttemptChain.Read(old);
            Assert.Null(before.Error);
            Assert.Equal(4, before.CodeLength);
            Assert.All(before.Steps, s => Assert.Equal(4, s.Code.Length));
            Assert.NotEqual(now.FinalHead, before.FinalHead);   // the format line is folded too
            Assert.Equal("not an attempt log (first line)", AttemptChain.Read("forest-attempt 3" + c.Text.Substring(AttemptChain.FormatLine.Length)).Error);
        }

        [Fact]
        public void MovesAreFoldedAndReadBack()
        {
            AttemptChain c = new AttemptChain();
            c.Header("a-0123456789abcdef", "r-1", "R", "0.24.227", "any", "", "", "seed", new DateTime(2026, 10, 3, 0, 0, 0, DateTimeKind.Utc));
            c.Step(0, -1, true, 0, 0, 0);
            string before = c.Head;
            c.Move(1500, "bomb-boost", true, 772.5f, 40.25f, -0.01f, "game time stopped 1.00 s | (the pause menu)");
            Assert.NotEqual(before, c.Head);   // folded: a removed move changes every later code
            c.Move(1600, "huge-speed", false, 0, 0, 0, "300 m/s");
            c.Step(2000, -1, true, 1, 1, 1);
            c.End(2100, "reset", -1);
            Assert.Contains("move|1500|bomb-boost|77250|4025|-1|game time stopped 1.00 s   (the pause menu)\n", c.Text);

            AttemptChain.Replay r = AttemptChain.Read(c.Text);
            Assert.Null(r.Error);
            Assert.Equal(2, r.Moves.Count);
            Assert.Equal(1500, r.Moves[0].RealMs);
            Assert.Equal("bomb-boost", r.Moves[0].Kind);
            Assert.True(r.Moves[0].HasPos);
            Assert.Equal(772.5, r.Moves[0].X, 3);
            Assert.Equal(-0.01, r.Moves[0].Z, 3);
            Assert.False(r.Moves[1].HasPos);
            Assert.Empty(r.Flags);   // a move is never a flag
            Assert.Equal(c.Head, r.FinalHead);
        }

        [Fact]
        public void BadMoveLinesAreRefused()
        {
            AttemptChain c = new AttemptChain();
            c.Header("a-0123456789abcdef", "r-1", "R", "p", "any", "", "", "seed", new DateTime(2026, 10, 3, 0, 0, 0, DateTimeKind.Utc));
            c.Step(1000, -1, true, 0, 0, 0);
            string text = c.Text;
            Assert.Equal("bad move line", AttemptChain.Read(text + "move|1200|bomb-boost|1|2|3\n").Error);
            Assert.Equal("bad move line", AttemptChain.Read(text + "move|1200|bomb-boost|x|2|3|d\n").Error);
            Assert.Equal("bad move line", AttemptChain.Read(text + "move|1200||1|2|3|d\n").Error);
            Assert.Equal("time goes backwards at a move", AttemptChain.Read(text + "move|900|bomb-boost|1|2|3|d\n").Error);
            Assert.Null(AttemptChain.Read(text + "move|1200|bomb-boost|-|-|-|d\n").Error);
        }

        [Fact]
        public void AttemptIds()
        {
            string id = AttemptChain.NewAttemptId();
            Assert.True(AttemptChain.IsAttemptId(id));
            Assert.NotEqual(id, AttemptChain.NewAttemptId());
            Assert.False(AttemptChain.IsAttemptId("a-0123456789ABCDEF"));
            Assert.False(AttemptChain.IsAttemptId("a-../../etc/passwd"));
            Assert.False(AttemptChain.IsAttemptId(null));
        }
    }
}
