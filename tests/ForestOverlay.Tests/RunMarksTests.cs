using System;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Run marks (T-0644, T-0536 slice 3): which names are marks, the
    // occurrence counter and the cap, TimeOf, the marks.txt text, the
    // attempt log's `mark` lines (old logs still read) and the .run's
    // `marks|` line (old files still load).
    // ------------------------------------------------------------------
    public class RunMarksTests
    {
        [Theory]
        [InlineData("cave-enter-cave06")]
        [InlineData("cave-exit-cave06")]
        [InlineData("clothing-30")]
        [InlineData("passenger-3")]
        [InlineData("item-12")]
        [InlineData("keycard-door-210")]
        [InlineData("red-elevator")]
        [InlineData("timmy-pickup")]
        [InlineData("megan-transform")]
        [InlineData("megan-pickup")]
        [InlineData("megan-to-machine")]
        [InlineData("end-button")]
        [InlineData("end-button-crash")]
        [InlineData("end-button-shutdown")]
        [InlineData("shark-ragdoll")]
        [InlineData("story-timmy-pickup")]
        [InlineData("built-log-cabin")]
        [InlineData("crafted-bomb-timed")]
        [InlineData("kill-deer")]
        public void SpecificNamesAreMarks(string name) { Assert.True(RunMarks.IsMark(name)); }

        [Theory]
        [InlineData("cave-enter")]
        [InlineData("cave-exit")]
        [InlineData("clothing")]
        [InlineData("passenger")]
        [InlineData("keycard-door")]
        [InlineData("built")]
        [InlineData("crafted")]
        [InlineData("kill-enemy")]
        [InlineData("kill-animal")]
        [InlineData("story")]
        [InlineData("first-input")]
        [InlineData("cave-enter-")]
        [InlineData("a|b")]
        [InlineData("")]
        [InlineData(null)]
        public void GeneralCompanionsAndOthersAreNot(string name) { Assert.False(RunMarks.IsMark(name)); }

        [Fact]
        public void LogCountsEachNameAndTimeOfFindsTheNth()
        {
            var log = new RunMarkLog();
            RunMark m;
            Assert.True(log.Add(100, 50, "cave-enter-cave06", out m));
            Assert.Equal(1, m.N);
            Assert.True(log.Add(200, 150, "cave-exit-cave06", out m));
            Assert.True(log.Add(300, 250, "cave-enter-cave06", out m));
            Assert.Equal(2, m.N);
            Assert.False(log.Add(400, 350, "cave-enter", out m));     // a companion
            Assert.False(log.Add(400, -1, "cave-exit-cave06", out m)); // the clock is not running
            Assert.Equal(3, log.Count);
            Assert.Equal(50, RunMarks.TimeOf(log.Marks, "cave-enter-cave06", 1));
            Assert.Equal(250, RunMarks.TimeOf(log.Marks, "cave-enter-cave06", 2));
            Assert.Equal(-1, RunMarks.TimeOf(log.Marks, "cave-enter-cave06", 3));
            Assert.Equal(-1, RunMarks.TimeOf(log.Marks, "nope", 1));
            Assert.Equal(-1, RunMarks.TimeOf(log.Marks, "cave-enter-cave06", 0));
        }

        [Fact]
        public void CapIsOneThousandAndCountsTheDropped()
        {
            var log = new RunMarkLog();
            RunMark m;
            for (int i = 0; i < RunMarkLog.Cap; i++) Assert.True(log.Add(i, i, "kill-deer", out m));
            Assert.False(log.Add(9999, 9999, "kill-deer", out m));
            Assert.Equal(RunMarkLog.Cap, log.Count);
            Assert.Equal(1, log.Dropped);
            log.Clear();
            Assert.Equal(0, log.Count);
            Assert.True(log.Add(1, 1, "kill-deer", out m));
            Assert.Equal(1, m.N);
        }

        [Fact]
        public void TextRoundTripsAndRefusesWhatIsNotMarks()
        {
            var log = new RunMarkLog();
            RunMark m;
            log.Add(1, 100, "cave-enter-cave06", out m);
            log.Add(2, 200, "cave-enter-cave06", out m);
            string text = RunMarks.Format(log.Marks);
            Assert.Equal("forest-marks 1\ncave-enter-cave06|1|100\ncave-enter-cave06|2|200\n", text);
            var back = RunMarks.Parse(text);
            Assert.Equal(2, back.Count);
            Assert.Equal(200, RunMarks.TimeOf(back, "cave-enter-cave06", 2));
            Assert.Empty(RunMarks.Parse(RunMarks.Format(null)));
            Assert.Null(RunMarks.Parse(""));
            Assert.Null(RunMarks.Parse("forest-marks 2\n"));
            Assert.Null(RunMarks.Parse("forest-marks 1\ncave-enter|1|100\n"));
            Assert.Null(RunMarks.Parse("forest-marks 1\nkill-deer|0|100\n"));
            Assert.Null(RunMarks.Parse("forest-marks 1\nkill-deer|1|-5\n"));
            Assert.Null(RunMarks.Parse("forest-marks 1\nkill-deer|1\n"));
        }

        private static AttemptChain Chain(bool marks)
        {
            var c = new AttemptChain();
            c.Header("a-0123456789abcdef", "r-00000000000000aa", "R", "0.24.1", "Any%", "-", "-", "s", new DateTime(2026, 10, 2, 12, 0, 0, DateTimeKind.Utc));
            c.Step(1000, 100, true, 1f, 2f, 3f);
            if (marks)
            {
                c.Mark(1500, 600, "cave-enter-cave06", 1);
                c.Mark(1800, 900, "cave-enter-cave06", 2);
            }
            c.Step(2000, 1100, true, 1f, 2f, 3f);
            c.End(2100, "finished", 1200);
            return c;
        }

        [Fact]
        public void ChainMarkLinesRoundTripAndAreFolded()
        {
            var with = Chain(true);
            Assert.Contains("mark|1500|600|cave-enter-cave06|1\n", with.Text);
            var r = AttemptChain.Read(with.Text);
            Assert.Null(r.Error);
            Assert.Equal(2, r.Marks.Count);
            Assert.Equal(900, RunMarks.TimeOf(r.Marks, "cave-enter-cave06", 2));
            Assert.Equal(1800, r.Marks[1].RealMs);
            Assert.NotEqual(Chain(false).Head, with.Head);            // a mark is in the chain
            Assert.Equal(with.Head, r.FinalHead);
        }

        [Fact]
        public void OldLogWithoutMarksStillParses()
        {
            var r = AttemptChain.Read(Chain(false).Text);
            Assert.Null(r.Error);
            Assert.Empty(r.Marks);
            Assert.Equal(2, r.Steps.Count);
        }

        [Fact]
        public void BadMarkLinesAreRefused()
        {
            string good = Chain(true).Text;
            Assert.NotNull(AttemptChain.Read(good.Replace("mark|1500|600|cave-enter-cave06|1", "mark|1500|600|cave-enter-cave06")).Error);
            Assert.NotNull(AttemptChain.Read(good.Replace("mark|1500|600|cave-enter-cave06|1", "mark|1500|600||1")).Error);
            Assert.NotNull(AttemptChain.Read(good.Replace("mark|1500|600|cave-enter-cave06|1", "mark|1500|600|cave-enter-cave06|0")).Error);
            Assert.NotNull(AttemptChain.Read(good.Replace("mark|1800|", "mark|1400|")).Error);   // time goes backwards
        }

        private static Attempt OneSample()
        {
            var a = new Attempt { AnchorLabel = "s-1", Duration = 1f };
            RunSample s;
            s.T = 0f; s.P = new Vector3(1, 2, 3); s.Speed = 0f;
            a.Samples.Add(s);
            return a;
        }

        [Fact]
        public void RunFileMarksLineRoundTripsAndOldFilesLoad()
        {
            Attempt a = OneSample();
            Assert.DoesNotContain("marks|", AttemptFormat.Write(a));   // none: no line
            RunMark m;
            m.RealMs = -1; m.TimerMs = 600; m.Name = "cave-enter-cave06"; m.N = 1; a.Marks.Add(m);
            m.TimerMs = 900; m.N = 2; a.Marks.Add(m);
            string text = AttemptFormat.Write(a);
            Assert.Contains("marks|600:1:cave-enter-cave06|900:2:cave-enter-cave06", text);
            Attempt back = AttemptFormat.Parse(text.Split('\n'));
            Assert.Equal(2, back.Marks.Count);
            Assert.Equal(900, RunMarks.TimeOf(back.Marks, "cave-enter-cave06", 2));
            Attempt old = AttemptFormat.Parse(AttemptFormat.Write(OneSample()).Split('\n'));
            Assert.Empty(old.Marks);
            Assert.Single(old.Samples);
        }
    }
}
