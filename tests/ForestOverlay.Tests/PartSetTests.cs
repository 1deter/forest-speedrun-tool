using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class PartSetTests
    {
        private static readonly Vector3 Here = new Vector3(1f, 2f, 3f);

        private static PartSet ThroughTheFile(PartSet set)
        {
            Attempt a = new Attempt();
            a.Samples.Add(new RunSample());
            a.Parts = set;
            return AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n')).Parts;
        }

        // T-2613: every built fire's script is on a "Trigger".
        [Fact]
        public void Another_kind_of_building_in_the_same_place_has_its_own_track()
        {
            PartSet s = new PartSet();
            PartTrack old = s.Begin(0f, PartTrack.Switch, "Fire2", "FlamesAll", "Fire(Clone)/Trigger", Here, Turn.None);
            Assert.Null(s.Find(PartTrack.Switch, "Fire2", "FlamesAll", "FireRockPit(Clone)/Trigger", Here));
            Assert.Same(old, s.Find(PartTrack.Switch, "Fire2", "FlamesAll", "Fire(Clone)/Trigger", Here));
            Assert.Same(old, s.Find(PartTrack.Switch, "Fire2", "FlamesAll", "Raft(Clone)/Fire(Clone)/Trigger", Here));
            Assert.Same(old, s.Find(PartTrack.Switch, "Fire2", "FlamesAll", null, Here));
            Assert.False(PartSet.SameKind("Fire/Trigger", "CampFire/Trigger"));
        }

        [Fact]
        public void Every_sort_goes_through_the_file()
        {
            PartSet s = new PartSet();
            PartTrack door = s.Begin(1f, PartTrack.Share, "Door", "_alpha", "A/B", Here, Turn.None);
            for (int i = 0; i <= 30; i++) door.Line.Add(1f + i / 30f, i / 30f);
            PartTrack piece = s.Begin(2f, PartTrack.Piece, "Crate", "Broken*Planks:3", "C", Here, Turn.None);
            for (int i = 0; i <= 30; i++) piece.Way.Add(2f + i / 30f, new Vector3(i, i % 7, 0f), Turn.None);
            piece.Until = 9f;
            PartTrack lid = s.Begin(3f, PartTrack.Clip, "Case", "Lid", "D", Here, Turn.None);
            lid.AddClip(3f, "open", 0f, 2f);
            PartTrack lamp = s.Begin(4f, PartTrack.Switch, "Lamp", "go", "E", Here, Turn.None);
            lamp.AddStep(4f, 0);
            lamp.AddStep(5f, 2);
            s.End();

            PartSet r = ThroughTheFile(s);
            Assert.Equal(4, r.Parts.Count);
            float v;
            Assert.True(r.Parts[0].Line.At(1.5f, out v));
            Assert.InRange(v, 0.48f, 0.52f);
            Assert.Equal("Broken*Planks:3", r.Parts[1].Key);
            Assert.True(r.Parts[1].Shown(8.9f));
            Assert.False(r.Parts[1].Shown(9f));
            Assert.False(r.Parts[1].Shown(1.9f));
            Vector3 p;
            Turn q;
            Assert.True(r.Parts[1].Way.At(3f, out p, out q));
            Assert.Equal(30f, p.x, 2);
            string state;
            float at;
            Assert.True(r.Parts[2].ClipAt(4f, out state, out at));
            Assert.Equal("open", state);
            Assert.Equal(0.5f, at, 2);
            Assert.Equal(0, r.Parts[3].StepAt(4.5f));
            Assert.Equal(2, r.Parts[3].StepAt(5f));
        }

        [Fact]
        public void A_scale_that_grows_goes_through_the_file_as_a_way()
        {
            PartSet s = new PartSet();
            PartTrack water = s.Begin(1f, PartTrack.Size, "RainCollector", "_waterGO", "A", Here, Turn.None);
            for (int i = 0; i <= 60; i++) water.Way.Add(1f + i / 30f, new Vector3(1f, i / 60f, 1f), Turn.None);
            s.End();

            PartTrack r = ThroughTheFile(s).Parts[0];
            Assert.True(r.Known);
            Vector3 p;
            Turn q;
            Assert.True(r.Way.At(2f, out p, out q));
            Assert.InRange(p.y, 0.45f, 0.55f);
            Assert.Equal(1f, p.x, 2);
        }

        [Fact]
        public void Two_sorts_of_one_member_are_each_found_again()
        {
            PartSet s = new PartSet();
            PartTrack on = s.Begin(1f, PartTrack.Switch, "TreesapSource", "_fillRenderer", "A", Here, Turn.None);
            PartTrack size = s.Begin(1f, PartTrack.Size, "TreesapSource", "_fillRenderer", "A", Here, Turn.None);
            Assert.Same(on, s.Find(PartTrack.Switch, "TreesapSource", "_fillRenderer", null, Here));
            Assert.Same(size, s.Find(PartTrack.Size, "TreesapSource", "_fillRenderer", null, Here));
            Assert.Null(s.Find(PartTrack.Move, "TreesapSource", "_fillRenderer", null, Here));
        }

        [Fact]
        public void A_door_that_opens_and_shuts_later_stands_open_between()
        {
            PartTrack door = new PartSet().Begin(1f, PartTrack.Share, "Door", "_alpha", "", Here, Turn.None);
            for (int i = 0; i <= 10; i++) door.Line.Add(1f + i / 10f, i / 10f);
            door.Line.Add(60f, 1f);     // read again as the next move begins
            for (int i = 1; i <= 10; i++) door.Line.Add(60f + i / 10f, 1f - i / 10f);
            door.End();
            float v;
            door.Line.At(30f, out v);
            Assert.InRange(v, 0.98f, 1.02f);
            door.Line.At(61f, out v);
            Assert.InRange(v, -0.02f, 0.02f);
        }

        [Fact]
        public void An_animation_that_runs_evenly_takes_two_keys_at_most()
        {
            PartTrack lid = new PartTrack(PartTrack.Clip);
            for (int i = 0; i < 60; i++) lid.AddClip(i / 30f, "7", i / 60f, 1f);   // at half its speed
            Assert.InRange(lid.Keys, 1, 3);
            string state;
            float at;
            lid.ClipAt(1.5f, out state, out at);
            Assert.InRange(at, 0.7f, 0.8f);
        }

        [Fact]
        public void An_animation_that_runs_backwards_ends_at_its_start_and_the_next_one_plays()
        {
            // A spike trap set at 0 s and sprung at 5 s.
            PartTrack trap = new PartTrack(PartTrack.Clip);
            for (int i = 0; i <= 15; i++) trap.AddClip(i / 30f, "trapSet", 1f - i / 15f, 1f);
            trap.HoldClip(16 / 30f);
            for (int i = 0; i <= 15; i++) trap.AddClip(5f + i / 30f, "trapSpring", i / 15f, 1f);
            string state;
            float at;
            trap.ClipAt(0.25f, out state, out at);
            Assert.InRange(at, 0.4f, 0.6f);
            trap.ClipAt(4f, out state, out at);
            Assert.Equal("trapSet", state);
            Assert.InRange(at, 0f, 0.06f);
            trap.ClipAt(5.25f, out state, out at);
            Assert.Equal("trapSpring", state);
            Assert.InRange(at, 0.4f, 0.6f);
        }

        [Fact]
        public void An_animation_that_stops_stays_there()
        {
            PartTrack lid = new PartTrack(PartTrack.Clip);
            for (int i = 0; i <= 30; i++) lid.AddClip(i / 30f, "7", i / 30f, 1f);
            for (int i = 31; i <= 90; i++) lid.AddClip(i / 30f, "7", 1f, 1f);
            string state;
            float at;
            lid.ClipAt(100f, out state, out at);
            Assert.InRange(at, 0.94f, 1.06f);
            Assert.InRange(lid.Keys, 2, 4);
        }

        [Fact]
        public void A_part_met_again_is_the_same_one_but_a_piece_never()
        {
            PartSet s = new PartSet();
            PartTrack door = s.Begin(1f, PartTrack.Share, "Door", "_alpha", "", Here, Turn.None);
            s.Begin(1f, PartTrack.Piece, "Crate", "Cut1:0", "", Here, Turn.None);
            Assert.Same(door, s.Find(PartTrack.Share, "Door", "_alpha", null, Here));
            Assert.Null(s.Find(PartTrack.Share, "Door", "_alpha", null, new Vector3(9f, 2f, 3f)));
            Assert.Null(s.Find(PartTrack.Piece, "Crate", "Cut1:0", null, Here));
        }

        [Fact]
        public void A_switch_read_in_the_frame_of_its_change_is_as_found_before_it()
        {
            PartSet s = new PartSet();   // a fire lit in the frame of a reading (I-1729)
            PartTrack p = s.Begin(12.3456f, PartTrack.Switch, "Fire2", "FlamesAll", "FireBuilt(Clone)/Trigger", Here, Turn.None);
            p.AddStep(12.3456f, 0);
            p.AddStep(12.3456f, 1);
            Assert.Equal(p.Steps[0].T, p.Steps[1].T);
            Assert.Equal(0, p.StepAt(5f));
            Assert.Equal(0f, p.OnFor(5f));
            Assert.Equal(1, p.StepAt(p.From));
            Assert.Equal(1, p.StepAt(20f));

            PartSet r = new PartSet();   // the same from a file
            r.Parse("wp|0|on|Fire2|FlamesAll|FireBuilt(Clone)/Trigger|12.345|1|2|3".Split('|'));
            r.Parse("wk|0|12.345|0".Split('|'));
            r.Parse("wk|0|12.345|1".Split('|'));
            Assert.Equal(0, r.Parts[0].StepAt(5f));
            Assert.Equal(1, r.Parts[0].StepAt(13f));
        }

        [Fact]
        public void A_sort_of_a_later_version_and_a_broken_line_leave_the_rest_whole()
        {
            PartSet s = new PartSet();
            s.Parse("wp|0|glow|Lamp|x|p|1|0|0|0".Split('|'));
            s.Parse("wk|0|1|5".Split('|'));
            s.Parse("wp|1|on|Lamp|y|p|1|0|0|0".Split('|'));
            s.Parse("wk|1|1|1".Split('|'));
            s.Parse("wk|1|x|1".Split('|'));
            s.Parse("wk|7|1|1".Split('|'));
            s.Parse("wp|5|on|Lamp|y|p|1|0|0|0".Split('|'));
            Assert.Equal(2, s.Parts.Count);
            Assert.False(s.Parts[0].Known);
            Assert.Equal(1, s.Parts[1].StepAt(2f));
        }
    }
}
