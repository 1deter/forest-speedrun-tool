using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The timer of record's state machine (T-0467): arming, the start
    // crossing, checkpoints in order, the end, events and their
    // companions, autosplit, F12, a resume, a held clock. The pieces had
    // tests; the order they are driven in each frame had none.
    // ------------------------------------------------------------------
    public class RunTimerTests
    {
        private static readonly Vector3 Far = new Vector3(1000f, 0f, 0f);
        private static readonly Vector3 Origin = Vector3.zero;

        private static Trigger Zone(float x, float r)
        {
            Trigger t = new Trigger();
            t.Kind = TriggerKind.Zone;
            t.Position = new Vector3(x, 0f, 0f);
            t.Radius = r;
            return t;
        }

        private static Trigger Item(int id, int amount)
        {
            Trigger t = new Trigger();
            t.Kind = TriggerKind.Item;
            t.ItemId = id;
            t.Compare = Comparison.AtLeast;
            t.Amount = amount;
            return t;
        }

        private static Trigger Event(string name)
        {
            Trigger t = new Trigger();
            t.Kind = TriggerKind.Event;
            t.EventName = name;
            return t;
        }

        // One straight way, as a point (the rule before T-1348) or a body: the frame the clock
        // started and the frame it finished, -1 for never.
        private static void Way(Trigger start, Trigger end, Vector3 from, Vector3 step, bool body, out int started, out int finished, int turn = int.MaxValue)
        {
            Vector3[] ways = new Vector3[turn < 400 ? 2 * turn : 400];
            for (int i = 0; i < ways.Length; i++) ways[i] = from + step * (i <= turn ? i : 2 * turn - i);   // turn: walks back the way he came
            Way(start, end, ways, body, out started, out finished);
        }

        private static void Way(Trigger start, Trigger end, Vector3[] ways, bool body, out int started, out int finished, params Trigger[] checkpoints)
        {
            Segment s = new Segment();
            s.Id = "way";
            s.Checkpoints.AddRange(checkpoints);
            s.Start = start;
            s.End = end;
            RunTimer timer = new RunTimer();
            Sink sink = new Sink();
            Feed feed = new Feed();
            timer.Arm(s, "r", ways[0], null, 0, sink);
            started = finished = -1;
            for (int i = 0; i < ways.Length && finished < 0; i++)
            {
                Vector3 at = ways[i];
                timer.Frame(body ? PlayerBody.Of(at, float.NaN) : (PlayerBody)at, 0f, 1f / 60f, false, new Bag(), feed, i, sink);
                if (started < 0 && sink.Starts > 0) started = i;
                if (sink.Finishes > 0) finished = i;
            }
        }

        private static Trigger Box(Vector3 at, float x, float y, float z)
        {
            Trigger t = new Trigger();
            t.Kind = TriggerKind.Zone;
            t.Shape = ZoneShape.Box;
            t.Position = at;
            t.Extents = new Vector3(x, y, z);
            return t;
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void WhereverAPointFinishesTheBodyDoes(bool spawnInside)
        {
            // T-1348: any layout and way that worked with a point must still, no later, and
            // sooner only by the body's own size: never a finish out of nowhere.
            System.Random r = new System.Random(1288);
            Func<float, float> upTo = m => m * (float)r.NextDouble();
            int finished = 0;
            for (int n = 0; n < 20000; n++)
            {
                Trigger start = Box(Origin, 0.5f + upTo(4f), 0.5f + upTo(4f), 3f);
                Vector3 to = new Vector3(upTo(12f) - 2f, upTo(12f) - upTo(14f), 0f);
                Trigger end = Box(to, 0.1f + upTo(4f), 0.1f + upTo(4f), 3f);
                Vector3 from = spawnInside ? Origin : new Vector3(upTo(20f) - 10f, upTo(20f) - 10f, 0f);
                Vector3 way = (spawnInside ? to : new Vector3(upTo(4f) - 2f, upTo(4f) - 2f, 0f)) - from;
                Vector3 step = way * ((0.05f + upTo(0.5f)) / (float)Math.Max(1.0, way.magnitude));
                int s0, f0, s1, f1;
                Way(start, end, from, step, false, out s0, out f0);
                if (f0 < 0) continue;
                finished++;
                Way(start, end, from, step, true, out s1, out f1);
                string what = "from " + from.x + " " + from.y + " step " + step.x + " " + step.y + ", start " + TriggerParser.Write(start) +
                              ", end " + TriggerParser.Write(end) + ": point " + s0 + " to " + f0 + ", body " + s1 + " to " + f1;
                Assert.True(f1 >= 0 && f1 <= f0 && s1 <= s0, what);
                if (start.Extents.y > Math.Abs(from.y) && start.Extents.x > Math.Abs(from.x)) Assert.True(s1 == s0, what);
                // No longer than his own height or width takes to pass, whichever is slower on this way.
                double pass = Math.Max(2f * GhostBody.FeetBelow / Math.Abs(step.y), 2f * GhostBody.TouchRadius / Math.Abs(step.x));
                Assert.True(f0 - f1 <= pass + 1.0, what);
                Assert.True(PlayerBody.Of(from + step * f1, float.NaN).Touches(ref end), what);
            }
            Assert.True(finished > 3000, "only " + finished + " ways finished");
        }

        [Fact]
        public void ALoopWalkedIntoFinishesOnlyOnTheWayBack()
        {
            // The checker's case, round 5: an end laid by hand over the start zone, up to 4 m
            // larger on any side (one that is smaller is reached after the start on the way in, and
            // finishes there, as it did with a point). He walks in from outside, on through, and back.
            System.Random r = new System.Random(12882);
            Func<float, float> upTo = m => m * (float)r.NextDouble();
            int finished = 0;
            for (int n = 0; n < 20000; n++)
            {
                Vector3 half = new Vector3(3f + upTo(3f), 2.5f + upTo(3f), 3f);
                Trigger start = Box(Origin, half.x, half.y, 3f);
                Trigger end = Box(new Vector3(upTo(1f) - 0.5f, upTo(1f) - 0.5f, 0f), half.x + 0.5f + upTo(3.5f), half.y + 0.5f + upTo(3.5f), 3f);
                double way = upTo(6.28f);
                Vector3 dir = new Vector3((float)Math.Cos(way), (float)Math.Sin(way), 0f);
                Vector3 from = dir * -20f + new Vector3(upTo(4f) - 2f, upTo(2f) - 1f, 0f);
                float pace = 0.11f + upTo(0.2f);
                int turn = (int)(40f / pace);
                int s0, f0, s1, f1;
                Way(start, end, from, dir * pace, false, out s0, out f0, turn);
                if (f0 < 0) continue;
                finished++;
                Way(start, end, from, dir * pace, true, out s1, out f1, turn);
                string what = "from " + from.x + " " + from.y + " way " + way + " pace " + pace + ", start " + TriggerParser.Write(start) +
                              ", end " + TriggerParser.Write(end) + ": point " + s0 + " to " + f0 + ", body " + s1 + " to " + f1;
                Assert.True(f1 >= 0 && f1 <= f0 && s1 <= s0, what);
                double pass = Math.Max(2f * GhostBody.FeetBelow / Math.Abs(dir.y * pace), 2f * GhostBody.TouchRadius / Math.Abs(dir.x * pace));
                Assert.True(f0 - f1 <= pass + 1.0, what);
            }
            Assert.True(finished > 3000, "only " + finished + " ways finished");
        }

        [Fact]
        public void ALoopOfTwoCapturedZonesFinishesOnTheWayInOnlyWhereAPointDid()
        {
            // The checker's cases, round 6: the same size, turned alike, centimetres apart.
            System.Random r = new System.Random(12886);
            Func<float, float> upTo = m => m * (float)r.NextDouble();
            for (int n = 0; n < 10000; n++)
            {
                Trigger start = Box(Origin, 1.5f + upTo(2f), 1.5f, 1.5f + upTo(2f));
                start.Yaw = upTo(90f);
                Trigger end = start;
                end.Position = new Vector3(upTo(0.6f) - 0.3f, 0f, upTo(0.6f) - 0.3f);
                double way = upTo(6.28f);
                Vector3 dir = new Vector3((float)Math.Cos(way), 0f, (float)Math.Sin(way));
                Vector3 from = dir * -9f + new Vector3(upTo(2f) - 1f, 0f, upTo(2f) - 1f);
                int s0, f0, s1, f1;
                Way(start, end, from, dir * 0.18f, false, out s0, out f0, 100);
                Way(start, end, from, dir * 0.18f, true, out s1, out f1, 100);
                if (s0 < 0) continue;
                Assert.True(f1 >= 0 && (f0 < 0 || f1 <= f0) && (f0 >= 0 && f0 < 100) == (f1 < 100), "from " + from.x + " " + from.z + " way " + way +
                            ", start " + TriggerParser.Write(start) + ", end " + TriggerParser.Write(end) + ": point " + s0 + " to " + f0 + ", body " + s1 + " to " + f1);
            }
        }

        [Theory]
        [InlineData(0)]     // no checkpoint
        [InlineData(1)]     // an item he already holds
        [InlineData(2)]     // a zone
        public void AWanderingWayFinishesWhereverAPointDoes(int checkpoint)
        {
            // Zones side by side or over each other, ways that turn anywhere: never lost, never later.
            System.Random r = new System.Random(12887 + checkpoint);
            Func<float, float> upTo = m => m * (float)r.NextDouble();
            Vector3[] ways = new Vector3[600];
            int finished = 0;
            for (int n = 0; n < 8000; n++)
            {
                Trigger start = Box(Origin, 0.5f + upTo(3f), 0.5f + upTo(3f), 0.5f + upTo(3f));
                Trigger end = Box(new Vector3(upTo(10f) - 5f, upTo(4f) - 2f, upTo(10f) - 5f), 0.5f + upTo(3f), 0.5f + upTo(3f), 0.5f + upTo(3f));
                Vector3 at = new Vector3(upTo(12f) - 6f, 0f, upTo(12f) - 6f), to = at;
                string legs = "";
                Trigger[] on = checkpoint == 0 ? new Trigger[0] : checkpoint == 1 ? new[] { Item(210, 1) } :
                               new[] { Box(new Vector3(upTo(8f) - 4f, 0f, upTo(8f) - 4f), 0.5f + upTo(3f), 0.5f + upTo(3f), 0.5f + upTo(3f)) };
                for (int i = 0; i < ways.Length; i++)
                {
                    ways[i] = at;
                    Vector3 left = to - at;
                    if (left.magnitude < 0.2f)
                    {
                        to = new Vector3(upTo(12f) - 6f, upTo(2f) - 1f, upTo(12f) - 6f);
                        legs += " / " + i + ": " + at.x + " " + at.y + " " + at.z;
                        left = to - at;
                    }
                    at = at + left * (0.18f / (float)Math.Max(0.18, left.magnitude));
                }
                int s0, f0, s1, f1;
                Way(start, end, ways, false, out s0, out f0, on);
                if (f0 < 0) continue;
                finished++;
                Way(start, end, ways, true, out s1, out f1, on);
                Assert.True(f1 >= 0 && f1 <= f0 && s1 <= s0, "start " + TriggerParser.Write(start) + ", end " + TriggerParser.Write(end) +
                            (on.Length > 0 ? ", over " + TriggerParser.Write(on[0]) : "") + ": point " + s0 + " to " + f0 + ", body " + s1 + " to " + f1 + legs);
            }
            Assert.True(finished > 1000, "only " + finished + " ways finished");
        }

        [Fact]
        public void AnEndHeBrushedTheStartBesideFinishes()
        {
            // The start zone is only brushed, the end touched in the same moment (round 6).
            Trigger start = Box(Origin, 3f, 1.5f, 3f), end = Box(new Vector3(0f, 0f, 6.2f), 3f, 1.5f, 3f);
            int s, f;
            Way(start, end, new Vector3(-8f, 0f, 2.7f), new Vector3(0.1f, 0f, 0.01f), true, out s, out f);
            Assert.True(s > 0 && f > s && f < 100, s + " " + f);

            // A start zone lower than his middle, walked over into an end set close behind.
            Way(Box(new Vector3(0f, -4f, 0f), 3f, 3f, 3f), Box(new Vector3(6.3f, 0f, 0f), 3f, 3f, 3f), new Vector3(-8f, 0f, 0f),
                new Vector3(0.1f, 0f, 0f), true, out s, out f);
            Assert.True(s > 0 && f > s && f < 120, s + " " + f);

            // The end inside such a low start zone (round 7).
            Way(Box(new Vector3(0f, -1.85f, 0f), 5f, 0.5f, 5f), Box(new Vector3(2f, 0f, 0f), 1f, 1.5f, 1f), new Vector3(-8f, 0f, 0f),
                new Vector3(0.1f, 0f, 0f), true, out s, out f);
            Assert.True(s > 0 && f > s && f < 100, s + " " + f);
        }

        [Theory]
        [InlineData(0.3f)]
        [InlineData(0.6f)]
        [InlineData(0f)]
        public void ALowLoopWalkedIntoDoesNotFinishOnTheWayIn(float larger)
        {
            // Lower than his middle: only his feet are ever in it.
            Trigger start = Box(new Vector3(0f, -4f, 0f), 3f, 3f, 3f), end = Box(new Vector3(0f, -4f, 0f), 3f + larger, 3f, 3f);
            int s, f;
            Way(start, end, new Vector3(-8f, 0f, 0f), new Vector3(0.1f, 0f, 0f), true, out s, out f, 160);
            Assert.True(s > 0 && s < 60, "start " + s);
            Assert.True(f > 160, "finish " + f);
        }

        [Theory]
        [InlineData(0.1f, 0f)]
        [InlineData(0.3f, 0f)]
        [InlineData(0.6f, 0f)]
        [InlineData(1f, 0f)]
        [InlineData(0.3f, -4f)]     // lower than his middle: his feet go through it
        [InlineData(0.7f, -4f)]
        [InlineData(2f, -4f)]
        public void AnEndCloserThanTheBodyIsWideFinishes(float gap, float y)
        {
            int s, f;
            Vector3 walk = new Vector3(0.05f, 0f, 0f);
            Way(Box(Origin, 3f, 3f, 3f), Box(new Vector3(6f + gap, y, 0f), 3f, 3f, 3f), Origin, walk, true, out s, out f);
            Assert.True(s > 0 && f > s, s + " " + f);
            Way(Box(Origin, 3f, 3f, 3f), Box(new Vector3(3.15f + gap, y, 0f), 0.1f, 3f, 3f), Origin, walk, true, out s, out f);   // a thin one
            Assert.True(s > 0 && f > s, s + " " + f);
        }

        [Fact]
        public void PassingTheEndBeforeTheStartDoesNotFinish()
        {
            // The spawn is over the start zone's outline without touching it; the way goes
            // through the end first (the checker's case, round 4).
            Trigger start = Box(Origin, 3f, 1f, 3f), end = Box(new Vector3(0f, 6f, 0f), 3f, 0.5f, 3f);
            int s, f;
            Way(start, end, new Vector3(0f, 12f, 0f), new Vector3(0f, -0.05f, 0f), true, out s, out f);
            Assert.True(s > 0);
            Assert.Equal(-1, f);
        }

        private sealed class Bag : IItemCounts
        {
            public int AmountOf(int itemId) { return 1; }
        }

        private sealed class Feed : ITimerEvents
        {
            public readonly List<string> Names = new List<string>();
            public readonly List<bool> Companions = new List<bool>();
            public int Count { get { return Names.Count; } }
            public string NameAt(int i) { return Names[i]; }
            public bool CompanionAt(int i) { return Companions[i]; }
            public void Fire(string name) { Names.Add(name); Companions.Add(false); }
            public void FireCompanion(string name) { Names.Add(name); Companions.Add(true); }
        }

        private sealed class Sink : ITimerSink
        {
            public float HoldFactor = 1f;
            public int Refreshes;
            public int Starts, Finishes;
            public readonly List<int> Rows = new List<int>();
            public readonly List<float> Times = new List<float>();
            public readonly List<int> Blocked = new List<int>();
            public readonly List<string> AutoWhy = new List<string>();
            public readonly List<int> EventsSeen = new List<int>();
            public void RefreshInventory() { Refreshes++; }
            public void EventSeen(int index, Vector3 position) { EventsSeen.Add(index); }
            public void Started() { Starts++; }
            public void Split(int row, float t) { Rows.Add(row); Times.Add(t); }
            public void EndBlocked(int next, Trigger outstanding) { Blocked.Add(next); }
            public void Finished() { Finishes++; }
            public void AutoSplit(string why) { AutoWhy.Add(why); }
            public float ClockDt(float dt) { return dt * HoldFactor; }
        }

        private sealed class Rig
        {
            public readonly RunTimer Timer = new RunTimer();
            public readonly Feed Feed = new Feed();
            public readonly Sink Sink = new Sink();
            public readonly FakeItems Items = new FakeItems();
            public readonly Segment Seg = new Segment();
            public int Frame;

            public Rig(Trigger start, Trigger end, params Trigger[] checkpoints)
            {
                Seg.Id = "t";
                Seg.Start = start;
                Seg.End = end;
                for (int i = 0; i < checkpoints.Length; i++) Seg.Checkpoints.Add(checkpoints[i]);
            }

            public void Arm() { Timer.Arm(Seg, "route", Origin, Items, Feed.Count, Sink); }

            public void Step(Vector3 pos, float dt = 0.1f, bool loading = false)
            {
                Timer.Frame(pos, 0f, dt, loading, Items, Feed, ++Frame, Sink);
            }
        }

        [Fact]
        public void StartingInsideTheStartZoneStartsOnLeavingIt()
        {
            Rig r = new Rig(Zone(0f, 5f), Zone(100f, 2f));
            r.Arm();

            r.Step(Origin);                     // primes: standing in the zone
            Assert.Equal(RunRecorder.RunState.Armed, r.Timer.State);
            Assert.Equal(0, r.Sink.Starts);

            r.Step(new Vector3(10f, 0f, 0f));   // leaves it
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);
            Assert.Equal(1, r.Sink.Starts);
            Assert.Equal(0.1f, r.Timer.Elapsed, 3);   // started this frame; the frame's dt is the first tick
        }

        [Fact]
        public void EventStartRunsOnTheFrameItsEventArrives()
        {
            Rig r = new Rig(Event("first-input"), Zone(100f, 2f));
            r.Feed.Fire("first-input");   // before the arm: never seen
            r.Arm();

            r.Step(Origin);
            r.Step(Origin);
            Assert.Equal(RunRecorder.RunState.Armed, r.Timer.State);

            r.Feed.Fire("first-input");
            r.Step(Origin);
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);
            Assert.Equal(1, r.Sink.Starts);
            Assert.Equal(new List<int> { 1 }, r.Sink.EventsSeen);
        }

        [Fact]
        public void CheckpointsSplitInOrderOnly()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Zone(30f, 2f), Zone(60f, 2f));
            r.Arm();
            r.Step(Origin);
            r.Step(Far);                         // out of the start zone: running
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);

            r.Step(new Vector3(60f, 0f, 0f));    // checkpoint 2 first: nothing
            Assert.Empty(r.Sink.Rows);

            r.Step(new Vector3(30f, 0f, 0f));    // 1
            r.Step(Far);
            r.Step(new Vector3(60f, 0f, 0f));    // 2
            Assert.Equal(new List<int> { 0, 1 }, r.Sink.Rows);
            Assert.Equal(2, r.Timer.Splits.Count);
            Assert.Equal(r.Timer.Splits[0], r.Sink.Times[0], 3);
        }

        [Fact]
        public void EndWithACheckpointOutstandingIsBlockedThenFinishes()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Zone(50f, 2f));
            r.Arm();
            r.Step(Origin);
            r.Step(Far);
            r.Step(Far);   // the checkpoint and the end prime on their first look

            r.Step(new Vector3(100f, 0f, 0f));
            Assert.Equal(new List<int> { 0 }, r.Sink.Blocked);
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);
            Assert.Equal(0, r.Sink.Finishes);

            r.Step(new Vector3(50f, 0f, 0f));
            r.Step(Far);
            r.Step(new Vector3(100f, 0f, 0f));
            Assert.Equal(1, r.Sink.Finishes);

            Attempt done = r.Timer.Finish();
            Assert.NotNull(done);
            Assert.True(done.Completed);
            Assert.Equal(1, r.Timer.Splits.Count);
        }

        [Fact]
        public void TwoEventsInOneFrameAreBothEvaluated()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Event("a"), Event("b"));
            r.Arm();
            r.Step(Origin);
            r.Step(Far);

            r.Feed.Fire("a");
            r.Feed.Fire("b");
            r.Step(Far);
            Assert.Equal(new List<int> { 0, 1 }, r.Sink.Rows);
        }

        [Fact]
        public void OneOccurrenceUnderTwoNamesMovesTheRunOnce()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Event("cave-enter"), Event("cave-enter-cave06"));
            r.Arm();
            r.Step(Origin);
            r.Step(Far);

            r.Feed.Fire("cave-enter");
            r.Feed.FireCompanion("cave-enter-cave06");
            r.Step(Far);
            Assert.Equal(new List<int> { 0 }, r.Sink.Rows);
            // Both were still reported to the sink (a replay records the detail).
            Assert.Equal(2, r.Sink.EventsSeen.Count);
        }

        [Fact]
        public void AutoSplitIsOnePerFrame()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Event("autosplit"), Event("autosplit"), Event("autosplit"));
            r.Seg.AutoSplit.Add("cave-enter");
            r.Arm();
            r.Step(Origin);
            r.Step(Far);

            r.Feed.Fire("cave-enter");
            r.Feed.Fire("cave-enter");
            r.Step(Far);
            Assert.Equal(1, r.Sink.AutoWhy.Count);
            Assert.Equal(new List<int> { 0 }, r.Sink.Rows);

            r.Feed.Fire("cave-enter");
            r.Step(Far);   // the next frame can split again
            Assert.Equal(new List<int> { 0, 1 }, r.Sink.Rows);
        }

        [Fact]
        public void ManualAdvanceStartsSplitsAndFinishes()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Zone(50f, 2f));
            Assert.Equal(ManualStep.None, r.Timer.Advance(Origin, r.Items, false));   // idle

            r.Arm();
            Assert.Equal(ManualStep.Started, r.Timer.Advance(Origin, r.Items, false));
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);

            Assert.Equal(ManualStep.Split, r.Timer.Advance(Origin, r.Items, false));
            Assert.Equal(1, r.Timer.Splits.Count);
            Assert.True(r.Timer.OnlyEndLeft);

            Assert.Equal(ManualStep.Finish, r.Timer.Advance(Origin, r.Items, false));
        }

        // --- an official run (T-0536): the category's start and end, never F12 ---------------

        [Fact]
        public void Official_ManualAdvanceNeitherStartsNorFinishes()
        {
            // A new-game run as run mode arms it: first input starts, the end button ends.
            Rig r = new Rig(Event("first-input"), Event("end-button"));
            Assert.Equal(ManualStep.None, r.Timer.Advance(Origin, r.Items, true));      // idle: nothing to refuse

            r.Arm();
            Assert.Equal(ManualStep.Refused, r.Timer.Advance(Origin, r.Items, true));   // armed: F12 does not start it
            Assert.Equal(RunRecorder.RunState.Armed, r.Timer.State);
            r.Step(Origin);
            Assert.Equal(RunRecorder.RunState.Armed, r.Timer.State);

            r.Feed.Fire("first-input");
            r.Step(Origin);
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);
            Assert.Equal(1, r.Sink.Starts);

            r.Step(Far, 5f);
            Assert.Equal(ManualStep.Refused, r.Timer.Advance(Far, r.Items, true));      // running: F12 does not finish it
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);
            Assert.Equal(0, r.Sink.Finishes);

            r.Feed.Fire("game-end");                                                    // not this run's end
            r.Step(Far);
            Assert.Equal(0, r.Sink.Finishes);
            r.Feed.Fire("end-button");
            r.Step(Far);
            Assert.Equal(1, r.Sink.Finishes);
        }

        [Fact]
        public void Official_ManualAdvanceMovesOnlyAManualSplit()
        {
            Trigger manual = new Trigger();
            manual.Kind = TriggerKind.Manual;
            Rig r = new Rig(Event("first-input"), Event("end-button"), Event("cave-enter-cave06"), manual);
            r.Arm();
            r.Feed.Fire("first-input");
            r.Step(Origin);
            r.Step(Origin);

            // An event's checkpoint is the game's to fire: F12 does not skip it.
            Assert.Equal(ManualStep.Refused, r.Timer.Advance(Origin, r.Items, true));
            Assert.Equal(0, r.Timer.Splits.Count);
            r.Feed.Fire("cave-enter-cave06");
            r.Step(Origin);
            Assert.Equal(1, r.Timer.Splits.Count);

            // The runner's own manual split is F12's.
            Assert.Equal(ManualStep.Split, r.Timer.Advance(Origin, r.Items, true));
            Assert.Equal(2, r.Timer.Splits.Count);
            Assert.True(r.Timer.OnlyEndLeft);
            Assert.Equal(ManualStep.Refused, r.Timer.Advance(Origin, r.Items, true));   // only the end left: never by hand
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);
        }

        [Fact]
        public void Official_AClockThatStartsAtControl_RunsFromStartNowAndEndsOnItsEvent()
        {
            // clock = control: a manual start no event fires, started by the arming itself.
            Trigger manual = new Trigger();
            manual.Kind = TriggerKind.Manual;
            Rig r = new Rig(manual, Event("end-button"));
            r.Arm();
            r.Timer.ArmedAtControl(Origin, r.Items, r.Frame + 1, true);
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);
            Assert.Equal(0L, r.Timer.TimerMs());
            r.Step(Origin, 0.4f);                        // the control frame: its dt is the frame before control
            Assert.Equal(0L, r.Timer.TimerMs());
            r.Step(Origin, 2f);
            Assert.Equal(2000L, r.Timer.TimerMs());
            Assert.Equal(ManualStep.Refused, r.Timer.Advance(Origin, r.Items, true));
            r.Feed.Fire("end-button");
            r.Step(Origin);
            Assert.Equal(1, r.Sink.Finishes);
        }

        [Fact]
        public void ArmedAtControl_AStartEventInTheSameFrameStartsTheClockAtZero()
        {
            // A key held when control arrives: the arming, then the reader's
            // first-input, then the timer's frame - all in the control frame.
            Rig r = new Rig(Event("first-input"), Event("end-button"));
            r.Arm();
            r.Timer.ArmedAtControl(Origin, r.Items, r.Frame + 1, false);
            Assert.Equal(RunRecorder.RunState.Armed, r.Timer.State);
            r.Feed.Fire("first-input");
            r.Step(Origin, 0.4f);
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);
            Assert.Equal(1, r.Sink.Starts);
            Assert.Equal(0L, r.Timer.TimerMs());         // the control frame's dt is not the run's
            r.Step(Origin, 0.1f);
            Assert.Equal(100L, r.Timer.TimerMs());
        }

        [Fact]
        public void ArmedAtControl_NothingHeld_StaysArmedUntilTheFirstInput()
        {
            Rig r = new Rig(Event("first-input"), Event("end-button"));
            r.Arm();
            r.Timer.ArmedAtControl(Origin, r.Items, r.Frame + 1, false);
            for (int i = 0; i < 50; i++) r.Step(Origin);   // 5 s of looking around
            Assert.Equal(RunRecorder.RunState.Armed, r.Timer.State);
            Assert.Equal(-1L, r.Timer.TimerMs());

            r.Feed.Fire("first-input");
            r.Step(Origin, 0.1f);
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);
            Assert.Equal(100L, r.Timer.TimerMs());       // a later start counts its frame, as every start does
        }

        [Fact]
        public void WithoutArmedAtControl_AStartEventOnTheFirstLookStartsTheClock()
        {
            // The first look only primes a state (standing in a start zone after a teleport);
            // an event in it came after the arming (T-1389: it was lost, or started a frame late).
            Rig r = new Rig(Event("first-input"), Event("end-button"));
            r.Arm();
            r.Feed.Fire("first-input");
            r.Step(Origin);
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);
        }

        [Fact]
        public void ArmedAtControl_OnlyRightAfterArming()
        {
            Rig r = new Rig(Event("first-input"), Event("end-button"));
            r.Timer.ArmedAtControl(Origin, r.Items, 1, true);   // nothing armed: nothing starts
            Assert.Equal(RunRecorder.RunState.Idle, r.Timer.State);

            // A later arming forgets the control frame.
            r.Arm();
            r.Timer.ArmedAtControl(Origin, r.Items, 7, false);
            r.Arm();
            r.Frame = 6;
            r.Step(Origin);                              // frame 7: primes
            r.Feed.Fire("first-input");
            r.Step(Origin, 0.1f);
            Assert.Equal(100L, r.Timer.TimerMs());
        }

        // The abort key ([) as RunTimerModule.AbortRun presses it: the timer's
        // abort, then the arming it allows (ArmRun asks CanArm first).
        private static AbortOutcome PressAbort(Rig r, bool practiceOn)
        {
            AbortOutcome outcome = r.Timer.AbortByRunner(practiceOn);
            if (outcome == AbortOutcome.Rearm) ArmAsTheModuleDoes(r, practiceOn);
            return outcome;
        }

        private static void ArmAsTheModuleDoes(Rig r, bool practiceOn)
        {
            if (!r.Timer.CanArm(practiceOn)) return;
            r.Arm();
        }

        /// An official new-game run as run mode arms it, its clock started:
        /// by a key held at control (first-input) or by the arming (control).
        private static Rig OfficialRunning(bool atControl)
        {
            Trigger manual = new Trigger();
            manual.Kind = TriggerKind.Manual;
            Rig r = new Rig(atControl ? manual : Event("first-input"), Event("end-button"));
            r.Timer.Placed(true, ArmSource.RunMode, false);
            r.Arm();
            r.Timer.ArmedAtControl(Origin, r.Items, r.Frame + 1, atControl);
            r.Feed.Fire("first-input");
            r.Step(Origin);
            r.Step(Origin, 3f);
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);
            Assert.True(r.Timer.Official(false));
            Assert.True(r.Timer.ClockRan);
            return r;
        }

        // Everything a runner can do to a stopped official run: inputs, F12,
        // the end button - no clock, no finish.
        private static void NothingStartsOrFinishes(Rig r)
        {
            int starts = r.Sink.Starts, finishes = r.Sink.Finishes;
            Assert.Equal(RunRecorder.RunState.Idle, r.Timer.State);
            r.Step(Origin);
            r.Feed.Fire("first-input");
            r.Step(Origin);
            r.Step(Origin, 1f);
            Assert.Equal(ManualStep.None, r.Timer.Advance(Origin, r.Items, r.Timer.Official(false)));
            r.Feed.Fire("first-input");
            r.Step(Origin);
            r.Feed.Fire("end-button");
            r.Step(Origin);
            r.Step(Origin);
            Assert.Equal(RunRecorder.RunState.Idle, r.Timer.State);
            Assert.Equal(-1L, r.Timer.TimerMs());
            Assert.Equal(starts, r.Sink.Starts);
            Assert.Equal(finishes, r.Sink.Finishes);
        }

        [Theory]
        [InlineData(false)]   // clock = first-input
        [InlineData(true)]    // clock = control
        public void Official_Abort_ThenAbortAgain_ThenInputAndTheEndButton_NoClockNoFinish(bool atControl)
        {
            Rig r = OfficialRunning(atControl);

            Assert.Equal(AbortOutcome.Ended, PressAbort(r, false));   // "Run aborted"
            Assert.Equal(RunRecorder.RunState.Idle, r.Timer.State);   // stopped, not armed again
            Assert.False(r.Timer.CanArm(false));
            NothingStartsOrFinishes(r);

            // The second press saw "not running" and armed the run again mid-game
            // (checker, 2nd revise): it never does, however often it is pressed.
            // Nothing was running, so it is not told as an abort (T-0647).
            Assert.Equal(AbortOutcome.Over, PressAbort(r, false));
            Assert.Equal(RunRecorder.RunState.Idle, r.Timer.State);
            NothingStartsOrFinishes(r);
            for (int i = 0; i < 5; i++) PressAbort(r, false);
            Assert.Equal(RunRecorder.RunState.Idle, r.Timer.State);
            Assert.False(r.Timer.CanArm(false));
            NothingStartsOrFinishes(r);
            ArmAsTheModuleDoes(r, false);                             // nor any other arming
            NothingStartsOrFinishes(r);
            Assert.Equal(0, r.Sink.Finishes);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Official_AfterTheFinish_AbortDoesNotArmItAgain(bool atControl)
        {
            Rig r = OfficialRunning(atControl);
            r.Feed.Fire("end-button");
            r.Step(Origin);
            Assert.Equal(1, r.Sink.Finishes);
            Assert.NotNull(r.Timer.Finish());                         // the module's FinishRun
            Assert.Equal(RunRecorder.RunState.Idle, r.Timer.State);

            // Nothing is aborted after the finish: "the run is over", not "Run aborted" (T-0647).
            Assert.Equal(AbortOutcome.Over, PressAbort(r, false));
            Assert.Equal(AbortOutcome.Over, PressAbort(r, false));
            NothingStartsOrFinishes(r);
            Assert.Equal(1, r.Sink.Finishes);
        }

        [Fact]
        public void Official_AbortBeforeTheClockStarted_StaysArmed_AndStartsOnce()
        {
            Rig r = new Rig(Event("first-input"), Event("end-button"));
            r.Timer.Placed(true, ArmSource.RunMode, false);
            r.Arm();
            r.Timer.ArmedAtControl(Origin, r.Items, r.Frame + 1, false);
            r.Step(Origin);
            Assert.False(r.Timer.ClockRan);

            Assert.Equal(AbortOutcome.Rearm, PressAbort(r, false));   // its start is still ahead: armed again
            Assert.Equal(AbortOutcome.Rearm, PressAbort(r, false));
            Assert.Equal(RunRecorder.RunState.Armed, r.Timer.State);
            r.Step(Origin);
            r.Feed.Fire("first-input");
            r.Step(Origin);
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);

            Assert.Equal(AbortOutcome.Ended, PressAbort(r, false));   // now it ran: over
            Assert.Equal(AbortOutcome.Over, PressAbort(r, false));
            NothingStartsOrFinishes(r);
        }

        [Fact]
        public void Official_TheNextRunComesOnlyFromANewPlacement()
        {
            Rig r = OfficialRunning(false);
            PressAbort(r, false);
            PressAbort(r, false);
            NothingStartsOrFinishes(r);

            // A new-game start: PlaceAtSpot tells the timer, then arms.
            r.Timer.Placed(true, ArmSource.RunMode, false);
            Assert.False(r.Timer.ClockRan);
            ArmAsTheModuleDoes(r, false);
            r.Timer.ArmedAtControl(Origin, r.Items, r.Frame + 1, false);
            Assert.Equal(RunRecorder.RunState.Armed, r.Timer.State);
            r.Step(Origin);
            r.Feed.Fire("first-input");
            r.Step(Origin);
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);
            r.Step(Origin, 2f);
            r.Feed.Fire("end-button");
            r.Step(Origin);
            Assert.Equal(1, r.Sink.Finishes);
        }

        [Fact]
        public void Practice_AbortArmsTheSpotAgain_EveryTime_AsBefore()
        {
            // Not official: practice mode, and a run spot's run with the practice file loaded.
            foreach (ArmSource source in new[] { ArmSource.Practice, ArmSource.RunMode })
            {
                Rig r = new Rig(Event("first-input"), Event("end-button"));
                r.Timer.Placed(true, source, true);
                r.Arm();
                for (int run = 0; run < 3; run++)
                {
                    r.Step(Origin);
                    r.Feed.Fire("first-input");
                    r.Step(Origin);
                    Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);
                    Assert.Equal(AbortOutcome.Rearm, PressAbort(r, true));
                    Assert.Equal(RunRecorder.RunState.Armed, r.Timer.State);
                    Assert.Equal(AbortOutcome.Rearm, PressAbort(r, true));   // twice: still armed
                    Assert.Equal(RunRecorder.RunState.Armed, r.Timer.State);
                }
                Assert.Equal(3, r.Sink.Starts);
            }
        }

        [Fact]
        public void Official_IsRunModesRunWithoutThePracticeFile()
        {
            RunTimer t = new RunTimer();
            Assert.False(t.Official(false));                 // nothing armed
            t.Placed(true, ArmSource.RunMode, false);
            Assert.True(t.Official(false));                  // the run file alone
            Assert.False(t.Official(true));                  // the practice file loaded: a run spot is practice's, F12 as before
            t.Placed(true, ArmSource.Practice, true);
            Assert.False(t.Official(true));
            Assert.False(RunTiming.Official(false, ArmSource.Practice));
            Assert.False(RunTiming.Official(false, ArmSource.None));
        }

        [Fact]
        public void ResumeContinuesFromTheCapturedClockAndSkipsOneDt()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Zone(30f, 2f), Zone(60f, 2f));
            r.Arm();
            r.Timer.Resume(0, 12.5f, new float[] { 12.5f }, null, null, null, Origin, r.Items);

            Assert.Equal(12.5f, r.Timer.Elapsed, 3);
            Assert.Equal(1, r.Timer.Splits.Count);
            Assert.Equal(1, r.Timer.Next);
            Assert.Equal(0, r.Timer.ResumedFrom);

            r.Step(Far, 0.5f);
            Assert.Equal(12.5f, r.Timer.Elapsed, 3);   // the first frame adds nothing
            r.Step(Far, 0.5f);
            Assert.Equal(13.0f, r.Timer.Elapsed, 3);

            r.Arm();
            Assert.Equal(-1, r.Timer.ResumedFrom);
            Assert.Equal(0, r.Timer.Splits.Count);
        }

        [Fact]
        public void AHeldClockDoesNotAdvanceAndLoadsAreCounted()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f));
            r.Arm();
            r.Step(Origin);
            r.Step(Far, 0f);   // starts, adds nothing
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);

            r.Sink.HoldFactor = 0f;
            r.Step(Far, 1f);
            Assert.Equal(0f, r.Timer.Elapsed, 3);

            r.Sink.HoldFactor = 1f;
            r.Step(Far, 1f);
            r.Step(Far, 2f, true);   // a load frame
            Assert.Equal(3f, r.Timer.Elapsed, 3);
            Assert.Equal(2f, r.Timer.Recorder.LoadClock.LoadTime, 3);
            Assert.Equal(1f, r.Timer.Lrt, 3);
        }

        [Fact]
        public void AbortGoesIdleAndAResetFeedIsClamped()
        {
            Rig r = new Rig(Event("go"), Zone(100f, 2f));
            r.Feed.Fire("x");
            r.Feed.Fire("y");
            r.Arm();                // two events seen already
            r.Feed.Names.Clear();   // the feed was reset
            r.Feed.Companions.Clear();
            r.Step(Origin);
            r.Feed.Fire("go");
            r.Step(Origin);
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);

            r.Timer.Abort();
            Assert.Equal(RunRecorder.RunState.Idle, r.Timer.State);
            Assert.Null(r.Timer.Recorder.Current);
        }

        [Fact]
        public void ItemTriggersReadTheBaselineCapturedAtArm()
        {
            // Start: one more rope than held at the arm.
            Trigger start = Item(78, 1);
            start.Relative = true;
            Rig r = new Rig(start, Zone(100f, 2f), Item(210, 1));
            r.Items.Set(78, 3).Set(210, 0);
            r.Arm();
            Assert.Equal(1, r.Sink.Refreshes);   // item triggers: the inventory was made fresh
            Assert.Equal(3, r.Timer.Baseline.AmountOf(78));

            r.Step(Origin);
            Assert.Equal(RunRecorder.RunState.Armed, r.Timer.State);
            r.Items.Set(78, 4);
            r.Step(Origin);
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.State);

            r.Items.Set(210, 1);
            r.Step(Origin);
            Assert.Equal(new List<int> { 0 }, r.Sink.Rows);
        }

        // --- who times it (the arm source's transitions) --------------------------

        [Fact]
        public void APlacedTimedSpotIsTimedByWhoArmedIt()
        {
            RunTimer t = new RunTimer();
            t.Placed(true, ArmSource.RunMode, false);   // a run spot's start, practice mode off
            Assert.Equal(ArmSource.RunMode, t.Source);
            Assert.False(t.Timing(false, false));       // run mode not on: not timed
            Assert.True(t.Timing(false, true));         // run mode on: timed whatever practice mode says
            t.Placed(true, ArmSource.Practice, true);
            Assert.True(t.Timing(true, false));
        }

        [Fact]
        public void APlainSpotFollowsPracticeMode()
        {
            RunTimer t = new RunTimer();
            t.Placed(true, ArmSource.RunMode, true);
            t.Placed(false, ArmSource.None, true);
            Assert.Equal(ArmSource.Practice, t.Source);
            t.Placed(false, ArmSource.None, false);
            Assert.Equal(ArmSource.None, t.Source);
        }

        [Fact]
        public void RunModeEndingDropsOnlyAnUntimedByPracticeRunAndHandsBackToPracticeMode()
        {
            RunTimer t = new RunTimer();
            t.Placed(true, ArmSource.RunMode, false);
            Assert.True(t.RunModeEnded(false));          // the run file alone: the run is dropped
            Assert.Equal(ArmSource.None, t.Source);

            t.Placed(true, ArmSource.RunMode, true);
            Assert.False(t.RunModeEnded(true));          // practice file loaded: it goes on as practice
            Assert.Equal(ArmSource.Practice, t.Source);

            t.Placed(true, ArmSource.Practice, true);
            Assert.False(t.RunModeEnded(true));          // a practice run is untouched
            Assert.Equal(ArmSource.Practice, t.Source);
        }

        [Fact]
        public void ReleasingOnlyChangesARunModeSource()
        {
            RunTimer t = new RunTimer();
            t.Placed(true, ArmSource.RunMode, false);
            t.Released(false);
            Assert.Equal(ArmSource.None, t.Source);
            t.Placed(true, ArmSource.RunMode, true);
            t.Released(true);
            Assert.Equal(ArmSource.Practice, t.Source);

            t.Placed(true, ArmSource.Practice, true);
            t.Released(false);                           // a practice run keeps its source
            Assert.Equal(ArmSource.Practice, t.Source);
        }

        // --- what run mode reads ------------------------------------------------------------

        [Fact]
        public void TimerMsAndTimedLoadMs()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f));
            Assert.Equal(-1L, r.Timer.TimerMs());        // nothing running
            Assert.Equal(0L, r.Timer.TimedLoadMs());
            r.Arm();
            r.Step(Origin);
            r.Step(Far, 0f);                             // running, 0 s
            r.Step(Far, 1.5f);
            Assert.Equal(1500L, r.Timer.TimerMs());
            r.Step(Far, 0.25f, true);                    // a load frame
            Assert.Equal(1750L, r.Timer.TimerMs());
            Assert.Equal(250L, r.Timer.TimedLoadMs());
            r.Timer.Abort();
            Assert.Equal(-1L, r.Timer.TimerMs());
        }
    }
}
