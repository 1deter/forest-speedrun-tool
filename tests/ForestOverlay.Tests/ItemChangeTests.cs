using System.Collections.Generic;
using System.Text;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-1340 (author, 2026-12-22): an item split is "any change of that
    // item", a new spot's clock starts on the first input, and the Kind
    // lists have no ZONE and no KEY start. Old spots keep reading, writing
    // and firing as they did.
    public class ItemChangeTests
    {
        private static readonly Vector3 Origin = Vector3.zero;
        private static readonly Vector3 Far = new Vector3(1000f, 0f, 0f);

        private static Trigger Change(int id)
        {
            Trigger t;
            Assert.True(TriggerParser.Parse("item " + id + " change", out t));
            return t;
        }

        private static Trigger Zone(float x, float r)
        {
            Trigger t = new Trigger();
            t.Kind = TriggerKind.Zone;
            t.Position = new Vector3(x, 0f, 0f);
            t.Radius = r;
            return t;
        }

        private sealed class Feed : ITimerEvents
        {
            public int Count { get { return 0; } }
            public string NameAt(int index) { return null; }
            public bool CompanionAt(int index) { return false; }
        }

        private sealed class Sink : ITimerSink
        {
            public readonly List<int> Rows = new List<int>();
            public int Starts, Finishes;
            public readonly List<int> Blocked = new List<int>();
            public void RefreshInventory() { }
            public void EventSeen(int index, Vector3 position) { }
            public void Started() { Starts++; }
            public void Split(int row, float t) { Rows.Add(row); }
            public void EndBlocked(int next, Trigger outstanding) { Blocked.Add(next); }
            public void Finished() { Finishes++; }
            public void AutoSplit(string why) { }
            public float ClockDt(float dt) { return dt; }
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

            public void Start()
            {
                Timer.Arm(Seg, "route", Origin, Items, 0, Sink);
                Timer.StartNow(Origin, Items);
            }

            public void Step(Vector3 pos) { Timer.Frame(pos, 0f, 0.1f, false, Items, Feed, ++Frame, Sink); }
        }

        // --- the text ---------------------------------------------------------

        [Fact]
        public void ParsesAndWritesItemChange()
        {
            Trigger t = Change(37);
            Assert.Equal(TriggerKind.Item, t.Kind);
            Assert.Equal(37, t.ItemId);
            Assert.Equal(Comparison.Changed, t.Compare);
            Assert.True(t.IsItemChange);
            Assert.Equal("item 37 change", TriggerParser.Write(t));
            Assert.Equal("item 37 change", t.Describe());

            Trigger back;
            Assert.True(TriggerParser.Parse(TriggerParser.Write(t), out back));
            Assert.True(back.IsItemChange);
            Assert.Equal(37, back.ItemId);
        }

        [Theory]
        [InlineData("item 37")]
        [InlineData("item x change")]
        [InlineData("item 37 changes")]
        [InlineData("item 37 change 2")]
        public void RefusesWhatIsNotAnItemTrigger(string text)
        {
            Trigger t;
            Assert.False(TriggerParser.Parse(text, out t));
        }

        [Theory]
        [InlineData("item 210 >= 1")]
        [InlineData("item 210 >= +3")]
        [InlineData("item 48 <= 0")]
        [InlineData("item 91 == 5")]
        [InlineData("manual")]
        [InlineData("zone 1 2 3 4")]
        [InlineData("box 1 2 3 4 5 6")]
        [InlineData("box 1 2 3 4 5 6 45")]
        [InlineData("poly 2 3 0 0 4 0 4 4")]
        [InlineData("event first-input")]
        [InlineData("event hold-interact|first-input")]
        public void OldTriggersWriteBackAsTheyWere(string text)
        {
            Trigger t;
            Assert.True(TriggerParser.Parse(text, out t));
            Assert.False(t.IsItemChange);
            // numbers are written with two decimals: the written form is the stable one
            string written = TriggerParser.Write(t);
            if (t.Kind != TriggerKind.Zone) Assert.Equal(text, written);
            Trigger back;
            Assert.True(TriggerParser.Parse(written, out back));
            Assert.Equal(written, TriggerParser.Write(back));
        }

        [Fact]
        public void AnOldSpotKeepsItsTextAndItsRoute()
        {
            string[] lines =
            {
                "[segment]", "id = old", "name = Old", "category = Caves", "spawn = 1 2 3 4 5",
                "start = manual", "check = item 210 >= +1", "split = Keycard", "check = zone 5 6 7 3",
                "check = poly 2 3 0 0 4 0 4 4", "end = box 9 9 9 3 3 3 90",
            };
            List<Segment> a = SegmentFormat.ParseAll(lines, null);
            Assert.Single(a);
            StringBuilder sb = new StringBuilder();
            SegmentFormat.WriteSegment(sb, a[0], "\n");
            string written = sb.ToString();
            Assert.Contains("start    = manual\n", written);
            Assert.Contains("check    = item 210 >= +1\n", written);
            Assert.Contains("check    = zone ", written);
            Assert.Contains("check    = poly ", written);
            Assert.Contains("end      = box ", written);

            List<Segment> b = SegmentFormat.ParseAll(written.Split('\n'), null);
            Assert.Equal(a[0].RouteFingerprint(), b[0].RouteFingerprint());
            StringBuilder again = new StringBuilder();
            SegmentFormat.WriteSegment(again, b[0], "\n");
            Assert.Equal(written, again.ToString());
        }

        [Fact]
        public void ASpotWithAnItemChangeRoundTrips()
        {
            Segment s = new Segment();
            s.Id = "n";
            s.Name = "New";
            s.Start = TriggerKinds.FirstInput();
            s.Checkpoints.Add(Change(37));
            s.End = Zone(50f, 3f);
            StringBuilder sb = new StringBuilder();
            SegmentFormat.WriteSegment(sb, s, "\n");
            Assert.Contains("start    = event first-input\n", sb.ToString());
            Assert.Contains("check    = item 37 change\n", sb.ToString());

            List<string> warnings = new List<string>();
            List<Segment> back = SegmentFormat.ParseAll(sb.ToString().Split('\n'), delegate(int line, string why) { warnings.Add(why); });
            Assert.Empty(warnings);
            Assert.True(back[0].Start.IsFirstInput);
            Assert.True(back[0].Checkpoints[0].IsItemChange);
            Assert.Equal(s.RouteFingerprint(), back[0].RouteFingerprint());
        }

        // --- firing -------------------------------------------------------------

        [Fact]
        public void FiresOnAGainAndOnALoss()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Change(37), Change(37));
            r.Items.Set(37, 2);
            r.Start();

            r.Step(Far);
            r.Step(Far);
            Assert.Empty(r.Sink.Rows);            // nothing changed: holding 2 is no split

            r.Items.Set(37, 3);                   // gained
            r.Step(Far);
            Assert.Equal(new[] { 0 }, r.Sink.Rows.ToArray());

            r.Step(Far);
            r.Step(Far);
            Assert.Single(r.Sink.Rows);           // the second checkpoint waits for another change

            r.Items.Set(37, 2);                   // lost
            r.Step(Far);
            Assert.Equal(new[] { 0, 1 }, r.Sink.Rows.ToArray());
        }

        [Fact]
        public void TheFirstOneEverIsAChange()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Change(210));
            r.Start();
            r.Step(Far);
            Assert.Empty(r.Sink.Rows);
            r.Items.Set(210, 1);                  // acquired
            r.Step(Far);
            Assert.Single(r.Sink.Rows);
        }

        [Fact]
        public void AnItemGainedAndUsedBeforeItsCheckpointStillSplitsIt()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Zone(50f, 2f), Change(109));
            r.Start();
            r.Step(Far);
            r.Items.Set(109, 1);                  // a soda taken
            r.Step(Far);
            r.Items.Set(109, 0);                  // and drunk: back at the start's count
            r.Step(Far);
            Assert.Empty(r.Sink.Rows);

            r.Step(new Vector3(50f, 0f, 0f));     // the zone checkpoint
            r.Step(new Vector3(50f, 0f, 0f));     // the soda changed since: at once
            Assert.Equal(new[] { 0, 1 }, r.Sink.Rows.ToArray());
        }

        [Fact]
        public void AnItemThatWasNeverPickedNeverFires()
        {
            Trigger none = TriggerKinds.Picked(new Trigger(), false, TriggerKinds.SplitItem);   // ITEM, nothing picked
            Assert.Equal(0, none.ItemId);
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), none);
            r.Start();
            r.Step(Far);
            r.Items.Set(0, 5);
            r.Step(Far);
            r.Step(Far);
            Assert.Empty(r.Sink.Rows);
        }

        [Fact]
        public void TheHandsComingBackAfterARestoreAreNoChange()
        {
            // the axe is the start state's held item: the restore puts it back after the clock started
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Change(80));
            r.Start();                            // hands still empty: 0
            r.Timer.ItemsSettling = true;
            r.Step(Far);
            r.Items.Set(80, 1);                   // the restore's equip lands
            r.Step(Far);
            r.Timer.ItemsSettling = false;
            r.Step(Far);
            r.Step(Far);
            Assert.Empty(r.Sink.Rows);

            r.Items.Set(80, 0);                   // the runner drops it: a change
            r.Step(Far);
            Assert.Single(r.Sink.Rows);
        }

        [Fact]
        public void AResumedRunKeepsAnEarlierChangeWhileTheHandsSettle()
        {
            // the keycard (210) was taken before the capture; the axe (80) comes back to the hands after the restore
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Zone(50f, 2f), Change(80), Change(210));
            r.Items.Set(210, 1);
            r.Timer.Arm(r.Seg, "route", Origin, r.Items, 0, r.Sink);
            List<KeyValuePair<int, int>> marks = new List<KeyValuePair<int, int>>
            {
                new KeyValuePair<int, int>(80, 1), new KeyValuePair<int, int>(210, 0),
            };
            r.Timer.Resume(0, 5f, new[] { 5f }, null, marks, null, Origin, r.Items);
            r.Timer.ItemsSettling = true;
            r.Step(Far);                          // 80 reads 0 for now: the first look only notes it
            r.Items.Set(80, 1);                   // back in the hands
            r.Step(Far);
            r.Timer.ItemsSettling = false;
            r.Step(Far);
            Assert.Empty(r.Sink.Rows);            // the axe coming back split nothing

            r.Items.Set(80, 0);
            r.Step(Far);                          // the axe dropped: checkpoint 2
            r.Step(Far);                          // the keycard from before the capture: at once
            Assert.Equal(new[] { 1, 2 }, r.Sink.Rows.ToArray());
        }

        [Fact]
        public void AnItemTakenEarlySplitsWhenItsCheckpointComesUp()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Zone(50f, 2f), Change(210));
            r.Start();
            r.Step(Far);
            r.Items.Set(210, 1);                  // before the zone checkpoint
            r.Step(Far);
            Assert.Empty(r.Sink.Rows);

            r.Step(new Vector3(50f, 0f, 0f));     // the zone
            Assert.Equal(new[] { 0 }, r.Sink.Rows.ToArray());
            r.Step(new Vector3(50f, 0f, 0f));     // the keycard already changed: at once
            Assert.Equal(new[] { 0, 1 }, r.Sink.Rows.ToArray());
        }

        [Fact]
        public void TwoItemsChangedInOneFrameSplitAFrameApart()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Change(1), Change(2));
            r.Start();
            r.Step(Far);
            r.Items.Set(1, 1).Set(2, 1);
            r.Step(Far);
            Assert.Single(r.Sink.Rows);
            r.Step(Far);
            Assert.Equal(2, r.Sink.Rows.Count);
        }

        [Fact]
        public void TheEndWatchedEarlyMovesNoMark()
        {
            // the end is an item change, a zone checkpoint is outstanding
            Rig r = new Rig(Zone(0f, 1f), Change(37), Zone(50f, 2f));
            r.Start();
            r.Step(Far);
            r.Items.Set(37, 1);
            r.Step(Far);
            Assert.Single(r.Sink.Blocked);           // said once: the end fired early
            Assert.Equal(0, r.Sink.Finishes);

            r.Step(new Vector3(50f, 0f, 0f));        // the checkpoint
            r.Step(new Vector3(50f, 0f, 0f));        // the end: its change still counts
            Assert.Equal(1, r.Sink.Finishes);
        }

        [Fact]
        public void TheClockStartsOnAnItemChangeAndCountsFromThere()
        {
            Rig r = new Rig(Change(37), Zone(100f, 2f), Change(37));
            r.Items.Set(37, 1);
            r.Timer.Arm(r.Seg, "route", Origin, r.Items, 0, r.Sink);
            r.Step(Origin);
            r.Step(Origin);
            Assert.Equal(0, r.Sink.Starts);

            r.Items.Set(37, 2);
            r.Step(Origin);
            Assert.Equal(1, r.Sink.Starts);
            r.Step(Origin);
            r.Step(Origin);
            Assert.Empty(r.Sink.Rows);             // the start's own change is not the checkpoint's

            r.Items.Set(37, 3);
            r.Step(Origin);
            Assert.Single(r.Sink.Rows);
        }

        [Fact]
        public void OldRelativeAndTotalTriggersFireAsBefore()
        {
            Trigger rel, abs;
            Assert.True(TriggerParser.Parse("item 5 >= +2", out rel));
            Assert.True(TriggerParser.Parse("item 6 >= 1", out abs));
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), rel, abs, Change(5));
            r.Items.Set(5, 3);
            r.Start();
            r.Step(Far);
            r.Items.Set(5, 4);
            r.Step(Far);
            Assert.Empty(r.Sink.Rows);             // +1 of +2
            r.Items.Set(5, 5);
            r.Step(Far);
            Assert.Single(r.Sink.Rows);
            r.Items.Set(6, 1);
            r.Step(Far);
            Assert.Equal(2, r.Sink.Rows.Count);
            r.Step(Far);                           // item 5 changed since the start: the change one fires as it comes up
            Assert.Equal(3, r.Sink.Rows.Count);
        }

        // --- a checkpoint state ---------------------------------------------------

        [Fact]
        public void MarksRoundTripAndAreLeftOutWhenThereAreNone()
        {
            CheckpointState s = new CheckpointState();
            s.Index = 0;
            s.Route = "r";
            s.CapturedUtc = new System.DateTime(2026, 12, 22, 12, 0, 0, System.DateTimeKind.Utc);
            s.ResumeAt = 5f;
            s.Splits = new[] { 5f };
            s.Baseline.Add(new KeyValuePair<int, int>(37, 1));
            Assert.DoesNotContain("marks", s.Write());   // an older build reads the same file

            s.Marks.Add(new KeyValuePair<int, int>(37, 2));
            Assert.Contains("marks = 37:2\n", s.Write());
            string error;
            CheckpointState back = CheckpointState.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Single(back.Baseline);
            Assert.Equal(1, back.Baseline[0].Value);
            Assert.Single(back.Marks);
            Assert.Equal(37, back.Marks[0].Key);
            Assert.Equal(2, back.Marks[0].Value);
            Assert.Empty(back.Moved);

            s.Moved.Add(109);
            s.Moved.Add(37);
            Assert.Contains("moved = 109,37\n", s.Write());
            back = CheckpointState.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(new[] { 109, 37 }, back.Moved.ToArray());
        }

        [Fact]
        public void AResumedRunSplitsOnAChangeThatCameBackToItsMark()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Zone(50f, 2f), Change(109));
            r.Timer.Arm(r.Seg, "route", Origin, r.Items, 0, r.Sink);
            List<KeyValuePair<int, int>> marks = new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(109, 0) };
            r.Timer.Resume(0, 5f, new[] { 5f }, null, marks, new List<int> { 109 }, Origin, r.Items);
            r.Step(Far);
            Assert.Single(r.Sink.Rows);            // taken and drunk before the capture: at once, as then
        }

        [Fact]
        public void AResumedRunSplitsAsTheRunThatCapturedIt()
        {
            // checkpoint 1 (item 37) fired at 2 held; the state was captured then
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Change(37), Change(37), Change(210));
            r.Items.Set(37, 2).Set(210, 1);   // as restored; the keycard was taken before the capture
            r.Timer.Arm(r.Seg, "route", Origin, r.Items, 0, r.Sink);
            List<KeyValuePair<int, int>> baseline = new List<KeyValuePair<int, int>>
            {
                new KeyValuePair<int, int>(37, 1), new KeyValuePair<int, int>(210, 0),
            };
            List<KeyValuePair<int, int>> marks = new List<KeyValuePair<int, int>>
            {
                new KeyValuePair<int, int>(37, 2), new KeyValuePair<int, int>(210, 0),
            };
            r.Timer.Resume(0, 5f, new[] { 5f }, baseline, marks, null, Origin, r.Items);

            r.Step(Far);
            r.Step(Far);
            Assert.Empty(r.Sink.Rows);             // 37 is at its mark: checkpoint 2 waits

            r.Items.Set(37, 3);
            r.Step(Far);
            Assert.Single(r.Sink.Rows);
            r.Step(Far);                           // the keycard, changed before the capture: at once
            Assert.Equal(2, r.Sink.Rows.Count);
        }

        [Fact]
        public void ASnapshotMeasuresFromTheStartUntilMarked()
        {
            ItemSnapshot s = new ItemSnapshot();
            FakeItems live = new FakeItems().Set(7, 4);
            s.Capture(live, new List<int> { 7 });
            Assert.Equal(4, s.MarkOf(7));
            s.Mark(7, 6);
            Assert.Equal(6, s.MarkOf(7));
            Assert.Equal(4, s.AmountOf(7));        // the start count is a relative trigger's, untouched
            s.Capture(live, new List<int> { 7 });
            Assert.Equal(4, s.MarkOf(7));          // a new run: no marks
            Assert.False(s.ChangedSinceMark(7, 4));
            Assert.True(s.ChangedSinceMark(7, 5));
        }

        // --- the Kind lists ---------------------------------------------------------

        [Fact]
        public void TheClocksKindsAreFirstInputItemEvent()
        {
            Assert.Equal(TriggerKinds.ClockFirstInput, TriggerKinds.Index(TriggerKinds.FirstInput(), true));
            Assert.Equal(TriggerKinds.ClockItem, TriggerKinds.Index(Change(1), true));
            Trigger ev;
            TriggerParser.Parse("event hold-interact", out ev);
            Assert.Equal(TriggerKinds.ClockEvent, TriggerKinds.Index(ev, true));

            Trigger manual, zone;
            TriggerParser.Parse("manual", out manual);
            TriggerParser.Parse("zone 1 2 3 4", out zone);
            Assert.Equal(-1, TriggerKinds.Index(manual, true));   // an old key start: none lit
            Assert.Equal(-1, TriggerKinds.Index(zone, true));
            Assert.Equal(-1, TriggerKinds.Index(new Trigger(), true));

            Assert.True(TriggerKinds.Picked(zone, true, TriggerKinds.ClockFirstInput).IsFirstInput);
            Assert.True(TriggerKinds.Picked(zone, true, TriggerKinds.ClockItem).IsItemChange);
            Trigger picked = TriggerKinds.Picked(TriggerKinds.FirstInput(), true, TriggerKinds.ClockEvent);
            Assert.Equal(TriggerKind.Event, picked.Kind);
            Assert.False(picked.IsFirstInput);                    // EVENT lights, not FIRST INPUT
            Assert.Equal(TriggerKinds.ClockEvent, TriggerKinds.Index(picked, true));
            Assert.Equal(TriggerKind.Zone, TriggerKinds.Picked(zone, true, 3).Kind);   // no fourth word
        }

        [Fact]
        public void ASplitsKindsAreItemAndEvent()
        {
            Trigger manual, zone;
            TriggerParser.Parse("manual", out manual);
            TriggerParser.Parse("box 1 2 3 4 5 6", out zone);
            Assert.Equal(-1, TriggerKinds.Index(manual, false));       // an old key split lights none (T-1356)
            Assert.Equal(-1, TriggerKinds.Index(zone, false));
            Assert.Equal(TriggerKinds.SplitEvent, TriggerKinds.Index(TriggerKinds.FirstInput(), false));

            Assert.True(TriggerKinds.Picked(zone, false, TriggerKinds.SplitItem).IsItemChange);
            Assert.Equal(TriggerKind.Event, TriggerKinds.Picked(zone, false, TriggerKinds.SplitEvent).Kind);
            Assert.Equal(TriggerKind.Zone, TriggerKinds.Picked(zone, false, 2).Kind);     // no third word
            Assert.Equal(TriggerKind.Manual, TriggerKinds.Picked(manual, false, 2).Kind);
            // an old key split reads and writes as it did
            Assert.Equal("manual", TriggerParser.Write(manual));
        }

        [Fact]
        public void PickingAnItemReplacesAnOldRule()
        {
            Trigger t;
            TriggerParser.Parse("item 210 >= +3", out t);
            Assert.Equal("3 or more over the start", TriggerKinds.OldItemRule(t));
            TriggerKinds.PickItem(ref t, 210);
            Assert.Equal("item 210 change", TriggerParser.Write(t));
            Assert.Equal("", TriggerKinds.OldItemRule(t));

            TriggerParser.Parse("item 48 <= 0", out t);
            Assert.Equal("0 or fewer", TriggerKinds.OldItemRule(t));
            TriggerParser.Parse("item 48 == 2", out t);
            Assert.Equal("exactly 2", TriggerKinds.OldItemRule(t));
            TriggerParser.Parse("item 48 >= 1", out t);
            Assert.Equal("1 or more", TriggerKinds.OldItemRule(t));
        }

        [Fact]
        public void ARowsTriggerIsSetByItsSlot()
        {
            Segment s = new Segment();
            s.Checkpoints.Add(Zone(1f, 1f));
            Assert.True(TriggerKinds.Set(s, -2, TriggerKinds.FirstInput()));
            Assert.True(TriggerKinds.Set(s, -3, Change(5)));
            Assert.True(TriggerKinds.Set(s, 0, Change(6)));
            Assert.True(s.Start.IsFirstInput);
            Assert.Equal(5, s.End.ItemId);
            Assert.Equal(6, s.Checkpoints[0].ItemId);
            Assert.False(TriggerKinds.Set(s, 1, Change(7)));   // the row was removed meanwhile
            Assert.False(TriggerKinds.Set(null, 0, Change(7)));
        }

        [Fact]
        public void TheAutosplitListTakesTheHandsComingBackAsTheyAre()
        {
            Trigger auto;
            TriggerParser.Parse("event " + Segment.AutoSplitEvent, out auto);
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), auto, auto);
            SegmentFormat.SetAutoSplit(r.Seg, LssAutoSplit.ItemFirst + "80 " + LssAutoSplit.ItemChange + "48");
            r.Start();                            // hands empty for now
            r.Timer.ItemsSettling = true;
            r.Step(Far);
            r.Items.Set(80, 1).Set(48, 1);        // the axe and the lighter come back
            r.Step(Far);
            r.Timer.ItemsSettling = false;
            r.Step(Far);
            r.Step(Far);
            Assert.Empty(r.Sink.Rows);

            r.Items.Set(48, 0);                   // the runner's own change
            r.Step(Far);
            Assert.Single(r.Sink.Rows);
        }

        // The owner reads the flag in Update; the last equip lands in a coroutine after it and
        // can end the restore in the same step: the count moves a frame after the flag went off.
        [Fact]
        public void TheHandsLandingAFrameAfterTheRestoreSaidDoneAreNoChange()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Change(80));
            r.Start();
            r.Timer.ItemsSettling = true;
            r.Step(Far);
            r.Timer.ItemsSettling = false;        // done, said before this frame's read
            r.Items.Set(80, 1);                   // the equip of that same step
            r.Step(Far);
            for (int i = 0; i < 5; i++) r.Step(Far);
            Assert.Empty(r.Sink.Rows);

            r.Items.Set(80, 0);                   // later: the runner's
            r.Step(Far);
            Assert.Single(r.Sink.Rows);
        }

        [Fact]
        public void AResumedRunsHandsLandingAFrameLateAreNoChange()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Zone(50f, 2f), Change(80));
            r.Timer.Arm(r.Seg, "route", Origin, r.Items, 0, r.Sink);
            List<KeyValuePair<int, int>> marks = new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(80, 1) };
            r.Timer.Resume(0, 5f, new[] { 5f }, null, marks, null, Origin, r.Items);
            r.Timer.ItemsSettling = true;
            r.Step(Far);
            r.Timer.ItemsSettling = false;
            r.Items.Set(80, 1);
            r.Step(Far);
            for (int i = 0; i < 5; i++) r.Step(Far);
            Assert.Empty(r.Sink.Rows);
        }

        [Fact]
        public void TheAutosplitListsHandsLandingAFrameLateSplitNothing()
        {
            Trigger auto;
            TriggerParser.Parse("event " + Segment.AutoSplitEvent, out auto);
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), auto);
            SegmentFormat.SetAutoSplit(r.Seg, LssAutoSplit.ItemFirst + "80");
            r.Start();
            r.Timer.ItemsSettling = true;
            r.Step(Far);
            r.Timer.ItemsSettling = false;
            r.Items.Set(80, 1);
            r.Step(Far);
            for (int i = 0; i < 5; i++) r.Step(Far);
            Assert.Empty(r.Sink.Rows);
        }

        // The end of a replay arms the spot with the loaded start's bag; the watcher's own bag is
        // back frames later (T-1349).
        private static void BagBack(Rig r, int id, int count)
        {
            r.Timer.BagReturning = r.Timer.ItemsSettling = true;
            for (int i = 0; i < 5; i++) r.Step(Far);
            r.Items.Set(id, count);
            r.Step(Far);
            r.Timer.BagReturning = r.Timer.ItemsSettling = false;
            for (int i = 0; i < 5; i++) r.Step(Far);
        }

        [Theory]
        [InlineData("item 90 change")]
        [InlineData("item 90 >= +2")]
        [InlineData("item 90 >= 3")]
        public void AReplaysBagComingBackStartsNoClock(string start)
        {
            Trigger t;
            Assert.True(TriggerParser.Parse(start, out t));
            Rig r = new Rig(t, Zone(100f, 2f));
            r.Timer.Arm(r.Seg, "route", Origin, r.Items, 0, r.Sink);
            BagBack(r, 90, 5);
            Assert.Equal(RunRecorder.RunState.Armed, r.Timer.Recorder.State);

            r.Items.Set(90, start.EndsWith("3") ? 1 : 7);   // the runner's own
            r.Step(Far);
            Assert.Equal(RunRecorder.RunState.Running, r.Timer.Recorder.State);
        }

        [Theory]
        [InlineData("item 90 change", 6)]
        [InlineData("item 90 >= +2", 7)]
        public void AReplaysBagComingBackSplitsNothing(string split, int own)
        {
            Trigger t;
            Assert.True(TriggerParser.Parse(split, out t));
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), t);
            r.Start();                                      // the first input came before the bag
            BagBack(r, 90, 5);
            Assert.Empty(r.Sink.Rows);
            r.Items.Set(90, own);
            r.Step(Far);
            Assert.Single(r.Sink.Rows);
        }

        [Theory]
        [InlineData("item 90 change")]
        [InlineData("item 90 >= +2")]
        public void AClockStartedAfterTheBagIsBackCountsFromIt(string split)
        {
            Trigger t;
            Assert.True(TriggerParser.Parse(split, out t));
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), t);
            r.Timer.Arm(r.Seg, "route", Origin, r.Items, 0, r.Sink);
            BagBack(r, 90, 5);
            r.Timer.StartNow(Far, r.Items);
            for (int i = 0; i < 5; i++) r.Step(Far);
            Assert.Empty(r.Sink.Rows);
        }

        // Another replay played on while the bag came back: no frame of the timer saw it.
        [Theory]
        [InlineData("item 90 change", 6)]
        [InlineData("item 90 >= +2", 7)]
        public void ABagBackUnderAnotherReplayIsTheStartCount(string text, int own)
        {
            Trigger t;
            Assert.True(TriggerParser.Parse(text, out t));

            Rig start = new Rig(t, Zone(100f, 2f));
            start.Timer.Arm(start.Seg, "route", Origin, start.Items, 0, start.Sink);
            start.Timer.BagReturningUnseen();
            start.Items.Set(90, 5);
            for (int i = 0; i < 5; i++) start.Step(Far);
            Assert.Equal(RunRecorder.RunState.Armed, start.Timer.Recorder.State);
            start.Items.Set(90, own);
            start.Step(Far);
            Assert.Equal(RunRecorder.RunState.Running, start.Timer.Recorder.State);

            Rig split = new Rig(Zone(0f, 1f), Zone(100f, 2f), t);
            split.Timer.Arm(split.Seg, "route", Origin, split.Items, 0, split.Sink);
            split.Timer.BagReturningUnseen();
            split.Items.Set(90, 5);
            split.Step(Far);
            split.Timer.StartNow(Far, split.Items);
            for (int i = 0; i < 5; i++) split.Step(Far);
            Assert.Empty(split.Sink.Rows);
        }

        [Fact]
        public void TheSettlingEndsAfterItsTail()
        {
            Rig r = new Rig(Zone(0f, 1f), Zone(100f, 2f), Change(80));
            r.Start();
            r.Timer.ItemsSettling = true;
            r.Step(Far);
            r.Timer.ItemsSettling = false;
            for (int i = 0; i < RunTimer.SettleTail; i++) r.Step(Far);
            r.Items.Set(80, 1);                   // past the tail: the runner's pickup
            r.Step(Far);
            Assert.Single(r.Sink.Rows);
        }

        [Fact]
        public void ASpotThatStartsOnAnyLogChangeArmsAndStarts()
        {
            // the gate's spot of T-2514 step 10, as its file had it: two carried logs in its start state
            List<string> warnings = new List<string>();
            List<Segment> spots = SegmentFormat.ParseAll(new[]
            {
                "[segment]", "id       = e2e-g-i1", "name     = e2e-g-i1", "category = e2e",
                "spawn    = 650.00 95.15 -693.00 270 0", "start    = item 78 change",
                "end      = box 638 95.05 -693.00 3 60 60", "",
            }, delegate(int line, string why) { warnings.Add(why); });
            Assert.Empty(warnings);
            Assert.True(spots[0].IsTimed);

            Rig r = new Rig(spots[0].Start, spots[0].End);
            r.Timer.Arm(r.Seg, "route", Origin, r.Items, 0, r.Sink);
            Assert.Equal(RunRecorder.RunState.Armed, r.Timer.State);
            r.Timer.ItemsSettling = true;
            r.Step(Far);
            r.Items.Set(78, 2);                   // the restore lifts them
            r.Step(Far);
            r.Timer.ItemsSettling = false;
            for (int i = 0; i < RunTimer.SettleTail + 2; i++) r.Step(Far);
            Assert.Equal(0, r.Sink.Starts);

            r.Items.Set(78, 1);                   // the runner drops one
            r.Step(Far);
            Assert.Equal(1, r.Sink.Starts);
        }

        [Fact]
        public void RemovingAStartZonePutsTheClockOnTheFirstInput()
        {
            Segment s = new Segment();
            s.Start = Zone(0f, 3f);
            Assert.True(TriggerKinds.RemoveStartZone(s));
            Assert.True(s.Start.IsFirstInput);
            Assert.False(TriggerKinds.RemoveStartZone(s));   // nothing to remove
            TriggerParser.Parse("manual", out s.Start);
            Assert.False(TriggerKinds.RemoveStartZone(s));
            Assert.Equal(TriggerKind.Manual, s.Start.Kind);
        }
    }
}
