using System;
using System.IO;
using System.Threading;
using ForestOverlay.Data;
using ForestOverlay.Modules;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class OwnRunsReaderTests : IDisposable
    {
        private sealed class Log : IDataLog
        {
            public void LogInfo(object data) { }
            public void LogWarning(object data) { }
            public void LogError(object data) { }
        }

        private static readonly string[] Ids = { "any", "hundred", "shark" };
        private readonly string _root = Path.Combine(Path.GetTempPath(), "own-runs-" + Guid.NewGuid().ToString("N"));
        private readonly AttemptStore _store;
        private int _finished;

        public OwnRunsReaderTests()
        {
            Directory.CreateDirectory(_root);
            _store = new AttemptStore(new Log(), _root);
            for (int i = 0; i < Ids.Length; i++) Save(Ids[i], 100f + i, 1);
        }

        public void Dispose() { Directory.Delete(_root, true); }

        private void Save(string id, float time, int day, string route = "")
        {
            Assert.True(_store.Save(new Attempt
            {
                AnchorLabel = OwnRunData.SegmentId(id), RunnerId = "r", Completed = true, Duration = time, Samples = { new RunSample { T = 0.1f } }, Route = route,
                RecordedUtc = new DateTime(2026, 12, day, 9, 0, 0, DateTimeKind.Utc)
            }));
        }

        private OwnRunsReader Reader(Func<string, OwnRunData> loaded)
        {
            return new OwnRunsReader(_store, delegate { return "r"; }, delegate { return null; }, loaded, delegate { return _finished; }, null);
        }

        // One look at the category list: every row asks, then the worker's answer is taken.
        private static OwnRunData[] Look(OwnRunsReader r)
        {
            OwnRunData[] got = new OwnRunData[Ids.Length];
            for (int i = 0; i < Ids.Length; i++) got[i] = r.Get(Ids[i]);
            for (int i = 0; i < 10000 && r.Loading; i++) { r.Poll(); if (r.Loading) Thread.Sleep(2); }
            Assert.False(r.Loading);
            return got;
        }

        // T-2542: a saved run that does not read leaves the category marked, never silently without it
        [Fact]
        public void ARunThatDoesNotReadMarksItsCategoryAndIsCounted()
        {
            string dir = Path.Combine(_root, "runs", OwnRunData.SegmentId(Ids[1]));
            File.WriteAllText(Path.Combine(dir, "20261224_090000_90.000.run"), "anchor|x\nduration|90\n");   // no position sample: not a run
            OwnRunsReader r = Reader(null);
            string info = null;
            r.Info = delegate(string line) { if (line.StartsWith(Ids[1] + ":")) info = line; };
            for (int i = 0; i < Ids.Length; i++) Look(r);
            OwnRunData[] got = Look(r);
            Assert.True(r.Failed(Ids[1]));
            Assert.False(r.Failed(Ids[0]));
            Assert.Equal(101f, got[1].Best, 3);                      // the runs that read still count
            Assert.Equal(Ids[1] + ": 2 saved, 1 the runner's, 1 finished, best 101.000, 1 not read", info);
        }

        // T-2554: the list's own read leaves out another route's runs as the run timer does (decisions.md
        // *Only the same route compares*), and says how many, so the page names it instead of NO RUN YET
        [Fact]
        public void RunsOfAnOlderRouteAreLeftOutAsTheTimerLeavesThemOut()
        {
            RunCategory now = new RunCategory { Id = Ids[2], Start = RunCategory.StartNewGame };
            RunCategory before = new RunCategory { Id = Ids[2], Start = RunCategory.StartNewGame, EndEvent = "boss-dead" };
            string route = NewGamePick.Timed(now).RouteFingerprint(), old = NewGamePick.Timed(before).RouteFingerprint();
            Assert.NotEqual(route, old);                                   // a changed end is another route
            Assert.Equal(OwnRunData.SegmentId(Ids[2]), NewGamePick.Timed(now).Id);
            Save(Ids[2], 50f, 3, old);
            Save(Ids[2], 120f, 4, route);
            OwnRunsReader r = Reader(null);
            r.CategoryOf = delegate(string id) { return id == Ids[2] ? now : null; };
            string info = null;
            r.Info = delegate(string line) { if (line.StartsWith(Ids[2] + ":")) info = line; };
            for (int i = 0; i < Ids.Length; i++) Look(r);
            OwnRunData got = Look(r)[2];
            Assert.Equal(102f, got.Best, 3);                              // the 50 s run is the older route's
            Assert.Equal(1, got.OlderRoute);
            Assert.Equal(Ids[2] + ": 3 saved, 3 the runner's (1 on an older route), 2 finished, best 102.000", info);
            Assert.Equal(0, Look(r)[0].OlderRoute);                        // a route not known leaves none out

            // only the older route's runs: no best, and the count says why
            RunCategory solo = new RunCategory { Id = "solo", Start = RunCategory.StartNewGame };
            Save("solo", 70f, 5, old);
            r.CategoryOf = delegate(string id) { return id == "solo" ? solo : id == Ids[2] ? now : null; };
            OwnRunData s = null;
            for (int i = 0; i < 10000 && (s == null || r.Loading); i++) { s = r.Get("solo"); r.Poll(); if (r.Loading) Thread.Sleep(2); }
            s = r.Get("solo");
            Assert.False(s.Any);
            Assert.Equal(1, s.OlderRoute);
            // an attempt from before routes were kept counts on any route (the timer's rule too)
            Assert.True(OwnRunData.Same(new Attempt(), route));
            Assert.False(OwnRunData.Same(new Attempt { Route = old }, route));
            Assert.True(OwnRunData.Same(new Attempt { Route = old }, null));
        }

        // T-2555: a run saved the way the tool saves it (run mode's segment for the category: NewGamePick.Timed,
        // SpotStart.Read; RunTimer.Arm records seg.Id and seg.RouteFingerprint()) is the best the list reads,
        // for a new-game category and a run-spot one, so the two sides cannot drift apart again
        [Fact]
        public void ARunSavedAsTheToolSavesItIsTheBestTheListReads()
        {
            const string save = "BlNlclYxMAABAAAAGUxldmVsU2VyaWFsaXplcitTYXZlRW50cnk=";
            SavestateFile f = new SavestateFile { Name = "Normal Cave", Difficulty = "Normal", Data = "NOCOMPRESSIONQUJDRA==", Resume = save };
            Segment spot = new Segment { Id = "s-0123456789ab", Name = "Cave start" };
            TriggerParser.Parse("event end-button", out spot.End);
            Trigger cp; TriggerParser.Parse("item 57 >= +1", out cp); spot.Checkpoints.Add(cp);
            string bundle = new SegmentBundle { Segment = spot, StartState = f.Write(), PluginVersion = "website" }.Write();
            RunCategory spotCat = new RunCategory { Id = "cave", Name = "Cave%", Spot = "s-0123456789ab", StartHash = Segment.StateHash(save), EndEvent = "megan-to-machine" };
            RunCategory ngCat = new RunCategory { Id = "anyng", Name = "Any%", Start = RunCategory.StartNewGame };
            Assert.True(SpotStart.HasRunSpot(spotCat));
            string keptPath = Path.Combine(_root, "kept.foseg");
            File.WriteAllText(keptPath, bundle);

            Segment spotSeg, ngSeg = NewGamePick.Timed(ngCat);
            string why;
            Assert.NotNull(SpotStart.Read(bundle, spotCat, out spotSeg, out why));
            SaveAs(spotSeg, 300f, 6);
            SaveAs(ngSeg, 400f, 7);

            OwnRunsReader r = Reader(null);
            r.CategoryOf = delegate(string id) { return id == spotCat.Id ? spotCat : id == ngCat.Id ? ngCat : null; };
            r.KeptSpotPath = delegate(RunCategory c) { return keptPath; };
            Assert.Equal(300f, ReadOne(r, spotCat.Id).Best, 3);
            Assert.Equal(400f, ReadOne(r, ngCat.Id).Best, 3);
            Assert.Equal(spotSeg.Id, OwnRunData.SegmentFor(spotCat));
            Assert.Equal(ngSeg.Id, OwnRunData.SegmentFor(ngCat));
            Assert.Equal(spotSeg.RouteFingerprint(), OwnRunData.RouteFor(spotCat, bundle));
            Assert.Equal(ngSeg.RouteFingerprint(), OwnRunData.RouteFor(ngCat, null));

            // the spot's checkpoints changed on the site (a new version): the saved run is the older one's
            spot.Checkpoints.Clear();
            File.WriteAllText(keptPath, new SegmentBundle { Segment = spot, StartState = f.Write(), PluginVersion = "website" }.Write());
            r.Invalidate();
            OwnRunData now = ReadOne(r, spotCat.Id);
            Assert.False(now.Any);
            Assert.Equal(1, now.OlderRoute);
            // a practice run of the same website spot (its own end, no category start state) is never the category's
            File.WriteAllText(keptPath, bundle);
            Segment practice = new Segment { Id = spot.Id, Name = "Cave start" };
            TriggerParser.Parse("event end-button", out practice.End);
            SaveAs(practice, 200f, 8);
            r.Invalidate();
            Assert.Equal(300f, ReadOne(r, spotCat.Id).Best, 3);
            Assert.Equal(1, ReadOne(r, spotCat.Id).OlderRoute);   // counted as another route's, never as the best
            // no kept copy (never started in run mode on this install): none of the spot's runs is the category's
            r.KeptSpotPath = delegate(RunCategory c) { return Path.Combine(_root, "none.foseg"); };
            r.Invalidate();
            OwnRunData none = ReadOne(r, spotCat.Id);
            Assert.False(none.Any);
            Assert.Equal(0, none.OlderRoute);
            Assert.Equal(OwnRunData.NoRoute, r.RouteRead(spotCat.Id));
        }

        // T-2556: the list's BEST is the same word whichever side read the category: its own read from disk,
        // or the run timer's stats while the category is played - in every state the page can show
        [Fact]
        public void TheListAndTheTimerAgreeInEveryState()
        {
            RunCategory cat = new RunCategory { Id = "states", Start = RunCategory.StartNewGame };
            RunCategory before = new RunCategory { Id = "states", Start = RunCategory.StartNewGame, EndEvent = "boss-dead" };
            Segment seg = NewGamePick.Timed(cat), old = NewGamePick.Timed(before);
            string dir = Path.Combine(_root, "runs", seg.Id);
            string[] states = { "no file", "unreadable", "older version", "another runner's", "not finished", "a best", "a best and an unreadable" };
            string[] want = { OwnRunData.NoRunYet, OwnRunData.NotRead, OwnRunData.OlderOnly, OwnRunData.NoRunYet, OwnRunData.NoRunYet, "1:40.000", "1:40.000" };
            for (int k = 0; k < states.Length; k++)
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                switch (k)
                {
                    case 1: Cut(seg, dir); break;
                    case 2: SaveAs(old, 90f, 9); break;
                    case 3: Hand(seg, "x", true); break;
                    case 4: Unfinished(seg); break;
                    case 5: SaveAs(seg, 100f, 10); break;
                    case 6: SaveAs(seg, 100f, 10); Cut(seg, dir); break;
                }
                // the list's own read from disk
                OwnRunsReader disk = Reader(null);
                disk.CategoryOf = delegate(string id) { return cat; };
                string fromDisk = OwnRunData.BestWord(ReadOne(disk, cat.Id), disk.Failed(cat.Id));
                // the timer's, as RunTimerModule.LoadAttemptsFor + ResetSplits and RunsTabModule.OwnFromTimer make it
                int unread;
                System.Collections.Generic.List<Attempt> all = _store.LoadAll(seg.Id, true, out unread), own = new System.Collections.Generic.List<Attempt>();
                int older = OwnRunData.Pick(all, seg.RouteFingerprint(), "r", null, own, new System.Collections.Generic.List<Attempt>());
                OwnRunData timerData = OwnRunData.From(SplitStats.Build(own, seg.Checkpoints.Count));
                timerData.OlderRoute = older;
                timerData.Unread = unread;
                OwnRunsReader played = Reader(delegate(string id) { return timerData; });
                played.CategoryOf = disk.CategoryOf;
                OwnRunData got = played.Get(cat.Id);
                string fromTimer = OwnRunData.BestWord(got, played.Failed(cat.Id));
                Assert.True(want[k] == fromDisk, states[k] + ": the list's read says " + fromDisk);
                Assert.True(want[k] == fromTimer, states[k] + ": the timer's stats say " + fromTimer);
                Assert.Equal(disk.Failed(cat.Id), played.Failed(cat.Id));   // the page's NOT READ line too
            }
        }

        // A run that did not finish, as the tool leaves one: the recorder aborts it, no run file is written
        // (a reset's split times go to unfinished.txt, never to a .run; a .run reads as finished).
        private void Unfinished(Segment seg)
        {
            RunTimer timer = new RunTimer();
            timer.Arm(seg, seg.RouteFingerprint(), Vector3.zero, null, 0, null);
            timer.Recorder.ForceStart(Vector3.zero);
            timer.Recorder.Tick(new Vector3(1f, 0f, 0f), 1f, 30f, null);
            timer.Recorder.Abort();
            Assert.Null(timer.Recorder.Finish());
        }

        // A run file cut short, as a crash mid-write leaves one (T-2545): it does not read.
        private void Cut(Segment seg, string dir)
        {
            Attempt a = new Attempt { AnchorLabel = seg.Id, Route = seg.RouteFingerprint(), RunnerId = "r", Duration = 80f, Samples = { new RunSample { T = 0.1f }, new RunSample { T = 80f } } };
            string text = AttemptFormat.Write(a);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "20261225_090000_80.000.run"), text.Substring(0, text.Length - 6));
        }

        private void Hand(Segment seg, string runner, bool completed)
        {
            Assert.True(_store.Save(new Attempt
            {
                AnchorLabel = seg.Id, Route = seg.RouteFingerprint(), RunnerId = runner, Completed = completed, Duration = 70f,
                Samples = { new RunSample { T = 0.1f } }, RecordedUtc = new DateTime(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc)
            }));
        }

        // As the tool saves a finished run: RunTimerModule arms RunTimer with the segment and its
        // RouteFingerprint (ArmedRoute), the recorder labels the attempt with the segment's id.
        private void SaveAs(Segment seg, float time, int day)
        {
            RunTimer timer = new RunTimer();
            timer.Arm(seg, seg.RouteFingerprint(), Vector3.zero, null, 0, null);
            timer.Recorder.ForceStart(Vector3.zero);
            timer.Recorder.Tick(new Vector3(1f, 0f, 0f), 1f, time, null);
            Attempt a = timer.Recorder.Finish();
            Assert.NotNull(a);
            Assert.Equal(seg.Id, a.AnchorLabel);
            a.RunnerId = "r";
            a.RecordedUtc = new DateTime(2026, 12, day, 9, 0, 0, DateTimeKind.Utc);
            if (a.Samples.Count == 0) a.Samples.Add(new RunSample { T = 0.1f });
            Assert.True(_store.Save(a));
        }

        private static OwnRunData ReadOne(OwnRunsReader r, string id)
        {
            OwnRunData d = r.Get(id);
            for (int i = 0; i < 10000 && r.Loading; i++) { r.Poll(); if (r.Loading) Thread.Sleep(2); }
            for (int i = 0; i < 100; i++)
            {
                d = r.Get(id);
                if (!r.Loading) break;
                for (int k = 0; k < 10000 && r.Loading; k++) { r.Poll(); if (r.Loading) Thread.Sleep(2); }
            }
            return r.Get(id);
        }

        [Fact]
        public void EveryCategoryOfTheListKeepsItsBest()
        {
            OwnRunsReader r = Reader(null);
            for (int i = 0; i < Ids.Length; i++) Look(r);
            for (int k = 0; k < 3; k++)
            {
                OwnRunData[] got = Look(r);
                for (int i = 0; i < Ids.Length; i++)
                {
                    Assert.NotNull(got[i]);
                    Assert.Equal(100f + i, got[i].Best, 3);
                }
            }
        }

        [Fact]
        public void TheTimersOwnCategoryDoesNotHideTheOthers()
        {
            OwnRunData timer = new OwnRunData { Completed = 1, Best = 55f };
            OwnRunsReader r = Reader(delegate(string id) { return id == Ids[0] ? timer : null; });
            for (int i = 0; i < Ids.Length; i++) Look(r);
            OwnRunData[] got = Look(r);
            Assert.Same(timer, got[0]);
            Assert.Equal(101f, got[1].Best, 3);
            Assert.Equal(102f, got[2].Best, 3);
        }

        [Fact]
        public void AFinishedRunOrInvalidateReadsAgainAndKeepsTheOldNumbersMeanwhile()
        {
            OwnRunsReader r = Reader(null);
            for (int i = 0; i < Ids.Length; i++) Look(r);
            Save(Ids[1], 90f, 2);
            _finished++;
            Assert.Equal(101f, Look(r)[1].Best, 3);
            for (int i = 0; i < Ids.Length; i++) Look(r);
            Assert.Equal(90f, Look(r)[1].Best, 3);
            Save(Ids[2], 80f, 2);
            r.Invalidate();
            for (int i = 0; i < Ids.Length; i++) Look(r);
            Assert.Equal(80f, Look(r)[2].Best, 3);
        }
    }
}
