using System.Collections.Generic;
using System.Text;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class WorldPlayTests
    {
        private static readonly Vector3 Here = new Vector3(1f, 2f, 3f), There = new Vector3(40f, 2f, 3f);

        private static WorldSet Run()
        {
            WorldSet s = new WorldSet();
            s.Add(1f, WorldMark.Pickup, Here, "57", WorldMark.Gone);
            s.Add(2f, WorldMark.Tree, There, "12", "1,0,0,0");
            s.Add(3f, WorldMark.Tree, There, "12", "2,0,0,0");
            s.Add(9f, WorldMark.Tree, There, "12", TreeLook.Fallen);
            return s;
        }

        [Fact]
        public void The_changes_go_through_the_file()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(EveryKind.LinesOf(new Attempt { World = Run() }));
            WorldSet r = new WorldSet();
            foreach (string line in sb.ToString().Split('\n'))
                if (WorldSet.IsLine(line.Split('|')[0])) r.Parse(line.Split('|'));
            Assert.Equal(4, r.Marks.Count);
            Assert.Equal("57", r.Marks[0].Name);
            Assert.Equal(WorldMark.Gone, r.Marks[0].Value);
            Assert.Equal(There, r.Marks[3].P);
            Assert.Equal(9f, r.Marks[3].T);
        }

        [Fact]
        public void A_taken_berry_says_which_of_its_bush_it_was()
        {
            string one = WorldMark.GoneAs("Twinberries_01", true), two = WorldMark.GoneAs("Twinberries_02", true);
            Assert.Equal("gone Twinberries_01", one);
            Assert.True(WorldMark.OtherPart(one, two));
            Assert.False(WorldMark.OtherPart(one, one));
            // A thing of its own, and a run from before: any of its kind there may stand for it.
            Assert.Equal(WorldMark.Gone, WorldMark.GoneAs("Rock_High(Clone)001", true));
            Assert.Equal(WorldMark.Gone, WorldMark.GoneAs("Stick", false));
            Assert.False(WorldMark.OtherPart(WorldMark.Gone, two));
            Assert.False(WorldMark.OtherPart(one, WorldMark.Gone));

            // Read from the file it is the live thing's own name still, whatever the game put into it.
            WorldSet odd = new WorldSet();
            odd.Add(1f, WorldMark.Pickup, Here, "49", WorldMark.GoneAs(" Me|ds ", true));
            Assert.True(WorldMark.NamesPart(odd.Marks[0].Value));
            Assert.False(WorldMark.OtherPart(odd.Marks[0].Value, WorldMark.GoneAs(" Me|ds ", true)));

            WorldSet s = new WorldSet();
            s.Add(1f, WorldMark.Pickup, Here, "112", one);
            s.Add(2f, WorldMark.Pickup, Here, "112", two);
            WorldSet r = new WorldSet();
            foreach (string line in EveryKind.LinesOf(new Attempt { World = s }).Split('\n'))
                if (WorldSet.IsLine(line.Split('|')[0])) r.Parse(line.Split('|'));
            WorldPlay p = new WorldPlay(r);
            Assert.Equal(2, p.Things.Count);
            Assert.Equal(one, p.Things[0].First);
            Assert.Equal(two, p.Things[1].First);
        }

        [Fact]
        public void A_broken_line_or_one_out_of_order_is_skipped()
        {
            WorldSet s = Run();
            s.Parse("wm|pickup|1|gone|4|0|0|0".Split('|'));
            s.Parse("wm|pickup|1|gone|x|0|0|0".Split('|'));
            s.Parse("wm|pickup|1".Split('|'));
            Assert.Equal(4, s.Marks.Count);
        }

        [Fact]
        public void A_change_told_late_never_lands_before_the_one_ahead()
        {
            WorldSet s = Run();
            s.Add(8.9f, WorldMark.Bush, Here, "a", WorldMark.Gone);
            Assert.Equal(9f, s.Marks[4].T);
        }

        [Fact]
        public void Any_way_to_a_time_shows_the_same()
        {
            WorldPlay p = new WorldPlay(Run());
            Assert.Equal(2, p.Things.Count);
            List<int> changed = new List<int>();
            p.Go(20f, changed);
            Assert.Equal(new[] { 0, 1 }, changed);
            Assert.Equal(TreeLook.Fallen, p.StateOf(1));
            p.Go(2.5f, changed);
            Assert.Equal(new[] { 1 }, changed);
            Assert.Equal("1,0,0,0", p.StateOf(1));
            Assert.Equal(WorldMark.Gone, p.StateOf(0));
            p.Go(2.6f, changed);
            Assert.Empty(changed);
            p.Go(0f, changed);
            Assert.Equal(2, changed.Count);
            Assert.Null(p.StateOf(0));
            Assert.Null(p.StateOf(1));
        }

        [Fact]
        public void A_chopped_tree_reads_back()
        {
            int[] d = new int[4];
            Assert.True(TreeLook.TryRead(TreeLook.Write(new[] { 0, 3, 7, 2 }), d));
            Assert.Equal(new[] { 0, 3, 4, 2 }, d);
            Assert.False(TreeLook.TryRead(TreeLook.Fallen, d));
            Assert.False(TreeLook.TryRead("1,2", d));
            Assert.Equal(1, TreeLook.Picture(0));
            Assert.Equal(4, TreeLook.Picture(3));
            Assert.Equal(0, TreeLook.Picture(4));
        }

        [Fact]
        public void Two_of_one_kind_taken_from_one_spot_are_two_things()
        {
            WorldSet s = Run();
            s.Add(10f, WorldMark.Pickup, Here, "57", WorldMark.Gone);
            Assert.Equal(3, new WorldPlay(s).Things.Count);
        }

        [Fact]
        public void A_reader_that_does_not_know_a_line_skips_it()
        {
            // How a version before these lines reads a new run: the same reader, a name it has not.
            Attempt a = new Attempt();
            a.Samples.Add(new RunSample());
            a.World = Run();
            string text = AttemptFormat.Write(a).Replace("wm|", "zz|");
            Attempt b = AttemptFormat.Parse(text.Split('\n'));
            Assert.Single(b.Samples);
            Assert.True(b.World == null || b.World.Empty);
        }

        [Fact]
        public void A_run_keeps_its_changes_through_its_file()
        {
            Attempt a = new Attempt();
            for (int i = 0; i < 3; i++)
            {
                RunSample s = new RunSample();
                s.T = i;
                a.Samples.Add(s);
            }
            a.World = Run();
            Assert.Equal(4, AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n')).World.Marks.Count);
        }
    }
}
