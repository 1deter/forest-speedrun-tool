using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    /// A run packed while it is played (T-1234): Data/LiveRunPack, AttemptLines, RunText, RunParts.
    public class LiveRunPackTests
    {
        /// A run of `seconds` with every kind of line, enemies that come and go among them.
        private static Attempt Made(float seconds)
        {
            Random r = new Random(5);
            Attempt a = new Attempt { AnchorLabel = "seg-1", Duration = seconds, Route = "abc", RecordedUtc = new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc),
                                      Splits = new[] { 1f, 2f }, RunnerId = "s-1", RunnerName = "Ann", Channels = new[] { "Health", "Energy" }, HasLoads = true, SplitLoads = new float[0] };
            a.Marks.Add(new RunMark { TimerMs = 1500, Name = "keycard", N = 1 });
            a.Perf = new PerfSummary { GcCount = 7 };
            a.Anim = new AnimTrack(2, new[] { "speed", "tilt" });
            a.Keys = new KeyTrack(new[] { "Jump", "Fire1" });
            a.QuickSlots = new QuickSlotTrack();
            a.Actors = new ActorSet();
            a.Actors.Shapes.Add(new ActorShape { Layers = 1, Floats = new[] { "walk", "turn" } });
            Func<float, float> n = f => (float)Math.Round((r.NextDouble() - 0.5) * f, 3);
            Vector3 p = new Vector3(100, 40, -200);
            int frame = 0;
            for (float t = 0; t < seconds; t = ++frame / 30f)
            {
                p += new Vector3(n(0.4f), n(0.05f), n(0.4f));
                a.Samples.Add(new RunSample { T = t, P = p, Speed = 3 + n(2) });
                a.Looks.Add(new LookSample { T = t, Yaw = n(360), Pitch = n(60), Eye = 1.7f });
                if (frame % 6 == 0) a.States.Add(new StateSample { T = t, Values = new[] { 100f, 90 + n(5) } });
                if (frame % 40 == 0) a.Items.Add(new ItemChange { T = t, Name = "Stick", Count = frame / 40 });
                if (frame % 40 == 0) a.Items.Add(new ItemChange { T = t, Name = "Rock", Count = frame });
                if (frame % 90 == 0) a.Events.Add(new RunEvent { T = t, Kind = "tree", P = p, Detail = "fell | \u00e9" });
                if (frame % 200 == 0) a.Buildings.Add(new RunBuilding { T = t, State = RunBuilding.Placed, Kind = "wall", P = p, Size = new Vector3(1, 1, 1), Pieces = new BuildingPieces() });
                if (frame % 200 == 150) a.Buildings.Add(new RunBuilding { T = t, State = RunBuilding.Built, Kind = "wall", P = p, Size = new Vector3(1, 1, 1), Pieces = Logs(frame) });
                if (frame % 15 == 0) a.Anim.LayerKeys.Add(new AnimLayerKey { T = t, Layer = frame % 2, S = new AnimLayerState { Hash = 77 + frame % 3, Rate = 1.0125f, Weight = 1, Next = frame % 45 == 0 ? 5 : 0, NextRate = 0.5f } });
                if (frame % 3 == 0) { a.Anim.FloatKeys.Add(new AnimFloatKey { T = t, Index = 0, Value = n(2), Rate = n(1) }); a.Anim.FloatKeys.Add(new AnimFloatKey { T = t, Index = 1, Value = n(90), Rate = n(1) }); }
                if (frame % 7 == 0) a.Anim.YawKeys.Add(new AnimYawKey { T = t, Yaw = n(360), Rate = n(20) });
                if (frame % 300 == 0) a.Anim.HeldChanges.Add(new AnimHeld { T = t, Ids = new[] { frame, 3 } });
                if (frame % 11 == 0) a.Keys.Changes.Add(new KeyChange { T = t, Index = frame % 2, Down = frame % 4 < 2 });
                if (frame % 400 == 0) a.QuickSlots.Samples.Add(new QuickSlotSample { T = t, S1 = frame, S2 = 2, S3 = 3, S4 = 4 });
                if (frame % 150 == 0)
                {
                    ActorTrack x = new ActorTrack { Id = a.Actors.Actors.Count, Kind = "mutant_male", From = t, Shape = 0, Look = "2;1;body", Anim = new AnimTrack(1, new[] { "walk", "turn" }) };
                    a.Actors.Actors.Add(x);
                }
                for (int i = Math.Max(0, a.Actors.Actors.Count - 3); i < a.Actors.Actors.Count; i++)
                {
                    ActorTrack x = a.Actors.Actors[i];
                    if (frame % 3 == 0) x.Pos.Add(new ActorPosKey { T = t, P = p, V = new Vector3(n(4), 0, n(4)) });
                    if (frame % 9 == 0) x.Anim.LayerKeys.Add(new AnimLayerKey { T = t, Layer = 0, S = new AnimLayerState { Hash = 900 + i, Rate = 1, Weight = 1 } });
                    if (frame % 4 == 0) x.Anim.FloatKeys.Add(new AnimFloatKey { T = t, Index = frame % 8 / 4, Value = (float)Math.Round(n(frame % 8 == 0 ? 2 : 100), 1), Rate = 0.5f });
                    if (frame % 5 == 0) x.Anim.YawKeys.Add(new AnimYawKey { T = t, Yaw = 10, Rate = 1 });
                    if (frame % 60 == 0) x.Marks.Add(new ActorMark { T = t, What = ActorMark.Health, Value = 100 - i });
                    if (frame % 150 == 75) x.Marks.Add(new ActorMark { T = t, What = ActorMark.Fire, Value = frame / 150 % 2 });
                    if (frame % 170 == 0) x.Looks.Add(new ActorLook { T = t, Look = "2;1;burnt" });
                }
            }
            a.Actors.Breaks.Add(new WorldBreak { T = 3, Kind = WorldBreak.Panel, P = p, Index = 4, By = 1 });
            return a;
        }

        private static BuildingPieces Logs(int n)
        {
            BuildingPieces b = new BuildingPieces();
            b.Meshes.Add("log");
            b.Items.Add(new BuildingPiece { P = new Vector3(n, 1, 2), Scale = new Vector3(1, 1, 1) });
            return b;
        }

        private static string Text(byte[] packed) { return Encoding.UTF8.GetString(RunPack.Unpack(packed, int.MaxValue)); }

        private static RunParts Played(Attempt a, float step, double ms)
        {
            RunReplayer play = new RunReplayer(a);
            LiveRunPack live = new LiveRunPack(play.Run);
            for (float t = 0; t < a.Duration; t += step) { play.Until(t); live.Go(ms); }
            Assert.True(live.Begun);
            play.End();
            return live.Finish();
        }

        [Theory]
        [InlineData(0.02f, 5.0)]
        [InlineData(0.05f, 0.02)]      // hardly any time: most is left for the finish
        [InlineData(10f, 1000.0)]
        public void ReadsBackAsTheRunWrittenAtOnce(float step, double ms)
        {
            Attempt a = Made(60);
            byte[] packed = Played(a, step, ms).Packed();
            Attempt back = AttemptReader.Read(packed, int.MaxValue);
            Assert.Equal(AttemptFormat.Write(a), AttemptFormat.Write(back));
            Assert.NotNull(back.Perf);
            // and the same lines, none twice
            Assert.Equal(AttemptFormat.Write(a).Split('\n').Where(l => !l.StartsWith("x|") && !l.StartsWith("i|")).OrderBy(l => l, StringComparer.Ordinal),
                         Text(packed).Split('\n').Where(l => !l.StartsWith("x|") && !l.StartsWith("i|") && !l.EndsWith("|2;1;body")).OrderBy(l => l, StringComparer.Ordinal));
        }

        /// Actors with nothing new are work too, also those whose last position key waits.
        [Fact]
        public void ThousandsOfIdleActorsAreLookedAtInPieces()
        {
            Attempt a = new Attempt { Actors = new ActorSet() };
            for (int i = 0; i < 5000; i++)
            {
                ActorTrack x = new ActorTrack { Id = i, Kind = "mutant_male", Look = "a" };
                x.Pos.Add(new ActorPosKey { T = 1 });
                a.Actors.Actors.Add(x);
            }
            AttemptLines lines = new AttemptLines(a);
            RunText text = new RunText(64);
            Assert.True(lines.Some(text, int.MaxValue / 2, false));
            text.Clear();
            Assert.False(lines.Some(text, 512, false));
            Assert.Equal(0, text.Length);
        }

        /// Every kind of line the replays record is in a run packed while it was played, once.
        [Theory]
        [InlineData(0.02)]
        [InlineData(1000.0)]
        public void KeepsEveryKindOfLine(double ms)
        {
            StringBuilder text = new StringBuilder("anchor|x\nrecorded|2026-12-22T11:00:00.0000000Z\nduration|30.000\n");
            for (int i = 0; i < 900; i++) text.Append("s|" + (i / 30f).ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + "|1.000|2.000|3.000|0.000\n");
            text.Append(EveryKind.Lines(30, 4));
            Attempt a = AttemptFormat.Parse(text.ToString().Split('\n'));
            LiveRunPack live = new LiveRunPack(a);
            for (int i = 0; i < 40; i++) live.Go(ms);
            Assert.True(live.Begun);
            byte[] packed = live.Finish().Packed();
            Assert.Equal("", EveryKind.Missing(Text(packed)));
            Assert.Equal(AttemptFormat.Write(a), AttemptFormat.Write(AttemptReader.Read(packed, int.MaxValue)));
            Assert.Equal(AttemptFormat.Write(a).Split('\n').OrderBy(l => l, StringComparer.Ordinal), Text(packed).Split('\n').OrderBy(l => l, StringComparer.Ordinal));
        }

        /// A second long frame gives the last position key a new speed: the file has the new one alone.
        [Fact]
        public void ThePositionKeyThatIsCorrectedIsWrittenOnce()
        {
            Attempt a = new Attempt { Actors = new ActorSet() };
            ActorTrack x = new ActorTrack { Kind = "mutant_male", Look = "a" };
            a.Actors.Actors.Add(x);
            x.Pos.Add(new ActorPosKey { T = 1, V = new Vector3(9, 0, 0) });
            AttemptLines lines = new AttemptLines(a);
            RunText text = new RunText(64);
            Assert.True(lines.Some(text, 10000, false));
            x.Pos[0] = new ActorPosKey { T = 1, V = new Vector3(4, 0, 0) };
            x.Pos.Add(new ActorPosKey { T = 2 });
            Assert.True(lines.Some(text, 10000, false));
            Assert.True(lines.Some(text, 10000, true));
            Assert.DoesNotContain("9.00", text.ToString());
            Assert.Equal(2, text.ToString().Split('\n').Count(l => l.StartsWith("xp|")));
        }

        /// At its cap of looks an actor's last one is replaced again and again: the file ends on the last.
        [Fact]
        public void TheLookThatIsReplacedIsWrittenLast()
        {
            Attempt a = new Attempt { Actors = new ActorSet { LookLimit = 2 } };
            ActorTrack x = new ActorTrack { Kind = "mutant_male", Look = "a" };
            a.Actors.Actors.Add(x);
            x.Looks.Add(new ActorLook { T = 1, Look = "b" });
            x.Looks.Add(new ActorLook { T = 2, Look = "stale" });
            AttemptLines lines = new AttemptLines(a);
            RunText text = new RunText(64);
            Assert.True(lines.Some(text, 10000, false));
            Assert.Contains("|b\n", text.ToString());
            x.Looks[1] = new ActorLook { T = 3, Look = "last" };
            Assert.True(lines.Some(text, 10000, true));
            Assert.DoesNotContain("stale", text.ToString());
            Assert.EndsWith("xl|0|3.000|last\n", text.ToString());
        }

        [Fact]
        public void AShortRunIsNotBegun()
        {
            Attempt a = Made(15);
            LiveRunPack live = new LiveRunPack(a);
            live.Go(100);
            Assert.False(live.Begun);
            Assert.False(live.Waits);
        }

        [Fact]
        public void IsAboutAsSmallAsPackedAtOnce()
        {
            Attempt a = Made(120);
            int live = Played(a, 0.02f, 5).Packed().Length, once = RunPack.Packed(Encoding.UTF8.GetBytes(AttemptFormat.Write(a))).Length;
            Assert.True(live < once * 1.08, live + " bytes for " + once);
        }

        [Fact]
        public void TheUploadIsTheSameRunInItsBundle()
        {
            Attempt a = Made(40);
            RunParts run = Played(a, 0.05f, 5);
            SegmentBundle b = new SegmentBundle { Segment = new Segment { Id = "seg-1", Name = "One" }, Hold = true };
            byte[] queued = run.In(b).Packed();
            Assert.True(SegmentBundle.IsHeld(Encoding.UTF8.GetString(RunPack.Head(queued, 512))));

            RunParts up = RunParts.Read(queued);
            Assert.True(PerfSummary.Has(up.Tail));
            up.Tail = PerfSummary.Strip(up.Tail);
            up.Head = AttemptOwners.Restamp(up.Head, "s-1", "s-2");
            byte[] sent = up.Packed();
            Assert.Equal(RunPack.TextLength(sent), up.TextLength);

            string error;
            SegmentBundle got = SegmentBundle.Parse(Text(sent), out error, null);
            Assert.Null(error);
            Attempt back = AttemptFormat.Parse(Assert.Single(got.Attempts).Split('\n'));
            Assert.Equal("s-2", back.RunnerId);
            Assert.Null(back.Perf);
            back.RunnerId = "s-1";
            back.Perf = a.Perf;
            Assert.Equal(AttemptFormat.Write(a), AttemptFormat.Write(back));
        }

        [Fact]
        public void DamagedPartsAreFound()
        {
            byte[] good = RunPack.Joined(RunPack.Packed(Encoding.UTF8.GetBytes("a|1\n")), RunPack.Packed(Encoding.UTF8.GetBytes("b|2\nb|3\n")));
            Assert.Equal("a|1\nb|2\nb|3\n", Text(good));
            Assert.Equal("a|1\n", Encoding.UTF8.GetString(RunPack.Head(good, 3)));
            for (int cut = 0; cut < good.Length; cut++) { byte[] b = good.Take(cut).ToArray(); Assert.Throws<FormatException>(() => RunPack.Unpack(b, 1000)); }
            for (int i = 0; i < good.Length; i++)
            {
                byte[] b = (byte[])good.Clone();
                b[i] ^= 0x41;
                try { Assert.Equal("a|1\nb|2\nb|3\n", Text(b)); }     // the coder's last bytes may not matter
                catch (FormatException) { }
            }
            Assert.Null(RunPack.Parts(RunPack.Joined(good)));           // none inside another
        }

        [Fact]
        public void NumbersAreWrittenAsToStringWritesThem()
        {
            Random r = new Random(9);
            RunText t = new RunText(64);
            for (int i = 0; i < 200000; i++)
            {
                float v = i < 2000 ? (i - 1000) / 2000f : (float)((r.NextDouble() - 0.5) * Math.Pow(10, r.Next(-4, 11)));
                int d = r.Next(0, 5);
                if (Math.Abs(v * Math.Pow(10, d)) % 1 == 0.5) continue;      // a tie: which way depends on the runtime
                t.Clear();
                string want = v.ToString("F" + d, System.Globalization.CultureInfo.InvariantCulture), got = t.Fixed(v, d).ToString();
                if (want.StartsWith("-") && want.Trim('-', '0', '.').Length == 0) want = want.Substring(1);
                Assert.Equal(want, got);
            }
            t.Clear();
            Assert.Equal("1.5|2|0|NaN|-7|\u00e9", t.Short(1.5f, 3).Append('|').Short(2f, 3).Append('|').Short(-0.0001f, 3).Append('|').Fixed(float.NaN, 3).Append('|').Whole(-7).Append("|\u00e9").ToString());
        }

        [Fact]
        public void IsOnDiskPackedAtOnce()
        {
            string dir = Path.Combine(Path.GetTempPath(), "live-run-" + Guid.NewGuid().ToString("N"));
            try
            {
                Attempt a = Made(40);
                RunReplayer play = new RunReplayer(a);
                LiveRunPack live = new LiveRunPack(play.Run);
                play.Until(35); live.Go(1000);
                play.End();
                AttemptStore store = new AttemptStore(new NoLog(), dir);
                RunParts parts;
                Assert.True(store.Save(live, out parts));
                string file = Assert.Single(Directory.GetFiles(Path.Combine(dir, "runs", "seg-1")));
                Assert.EndsWith(".run.fpk", file);
                Assert.Equal(1, store.CountOnRoute("seg-1", "abc"));
                Assert.Equal(AttemptFormat.Write(a), AttemptFormat.Write(Assert.Single(store.LoadAll("seg-1", false))));
                while (store.PackSome(5, true)) { }
                Assert.Equal(file, Assert.Single(Directory.GetFiles(Path.Combine(dir, "runs", "seg-1"))));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        private sealed class NoLog : IDataLog
        {
            public void LogInfo(object o) { }
            public void LogWarning(object o) { throw new InvalidOperationException(o.ToString()); }
        }
    }
}
