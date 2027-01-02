using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // A run's sounds (Data/SoundTrack, T-1196).
    // ------------------------------------------------------------------
    public class SoundTrackTests
    {
        private const string Step = "event:/player/foots/foot_rock";
        private const string Cry = "event:/mutants/mutant_jack/meta_list/mutant_running";

        private static Attempt Run(SoundSet set)
        {
            Attempt a = new Attempt();
            a.AnchorLabel = "x";
            a.Duration = 60f;
            RunSample s;
            s.T = 0f; s.P = Vector3.zero; s.Speed = 0f;
            a.Samples.Add(s);
            a.Sounds = set;
            return a;
        }

        [Theory]
        [InlineData("event:/ambient/water/surf", true)]
        [InlineData("event:/ambient/wind/wind_trees", true)]
        [InlineData("event:/ambient/fauna/songbirds", true)]
        [InlineData("event:/ambient/fauna/ambient_creatures/deer/deer_silka", false)]   // recorded: it would sound twice
        [InlineData("event:/combat/bombs/tick", false)]
        [InlineData("event:/music/cave", false)]
        [InlineData(null, false)]
        public void What_the_watchers_world_makes_is_not_what_is_recorded(string path, bool world)
        {
            Assert.Equal(world, SoundSet.WorldMakes(path));
            if (world) Assert.False(SoundSet.Wanted(path));
        }

        [Theory]
        [InlineData(Step, true)]
        [InlineData(Cry, true)]
        [InlineData("event:/combat/bombs/explosion", true)]
        [InlineData("event:/ui/ingame/notebook/notebook_open", true)]
        [InlineData("event:/ambient/fauna/ambient_creatures/deer/deer_silka", true)]
        [InlineData("event:/ambient/wind/wind_trees", false)]
        [InlineData("event:/ambient/fauna/birds/bird_large_flap", false)]
        [InlineData("event:/music/caves", false)]
        [InlineData("event:/endgame/music_endgame/boss", false)]
        [InlineData("event:/ui/menu/click", false)]
        [InlineData("snapshot:/Inventory Pause", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void WhatIsKept(string path, bool kept)
        {
            Assert.Equal(kept, SoundSet.Wanted(path));
        }

        [Theory]
        [InlineData("event:/ambient/fauna/ambient_creatures/deer/deer_silka", false)]
        [InlineData("event:/ambient/fauna/ambient_creatures/boars/boars_screech", false)]
        [InlineData("event:/combat/bombs/tick", true)]
        [InlineData(Cry, true)]
        public void AfterAJumpARunningSoundIsTakenUpButNotAnAnimalsOldCall(string path, bool taken)
        {
            SoundSet set = new SoundSet();
            int sound = set.Add(3f, path, true, Vector3.zero);
            Assert.True(set.Begins(sound, 2.99f));    // the clock plays over its start
            Assert.Equal(taken, set.Begins(sound, 3f));
            Assert.Equal(taken, set.Begins(sound, 40f));
        }

        [Fact]
        public void TheLinesComeBackAndOlderReadersLoseNothing()
        {
            SoundSet set = new SoundSet();
            Assert.Equal(0, set.Add(1.2345f, Step, false, new Vector3(650.34f, -70.4f, 0.04f)));
            int cry = set.Add(2f, Cry, true, new Vector3(10f, 0f, 0f));
            set.Add(2.5f, Step, false, Vector3.zero);
            set.Move(cry, 3f, new Vector3(10.5f, 0f, 0f));   // under a metre: not kept
            set.Move(cry, 4f, new Vector3(20f, 0f, 0f));
            set.Stop(cry, 5f);
            string text = AttemptFormat.Write(Run(set));

            Attempt b = AttemptFormat.Parse(text.Split('\n'));
            Assert.Equal(text, AttemptFormat.Write(b));
            Assert.Equal(3, b.Sounds.Sounds.Count);
            Assert.Equal(new[] { Step, Cry }, b.Sounds.Names);
            RunSound s = b.Sounds.Sounds[1];
            Assert.True(s.Runs);
            Assert.Equal(5f, s.Until);
            Assert.Equal(15f, s.At(3f).x, 3);
            Assert.Equal(20f, s.At(4.5f).x, 3);
            Assert.Equal(10f, s.At(1f).x, 3);

            List<string> old = new List<string>();
            foreach (string line in text.Split('\n')) if (!SoundSet.IsLine(line.Split('|')[0])) old.Add(line);
            Assert.Equal(AttemptFormat.Write(Run(null)), string.Join("\n", old.ToArray()));
        }

        [Fact]
        public void TheSameSoundTwiceInAMomentIsOne()
        {
            SoundSet set = new SoundSet();
            Assert.Equal(0, set.Add(1f, Step, false, Vector3.zero));
            Assert.Equal(-1, set.Add(1.01f, Step, false, new Vector3(0.1f, 0f, 0f)));
            Assert.Equal(1, set.Add(1.01f, Step, false, new Vector3(3f, 0f, 0f)));   // another one's
            Assert.Equal(2, set.Add(1.3f, Step, false, Vector3.zero));
        }

        [Fact]
        public void ALongFightLeavesRoomForTheRunner()
        {
            SoundSet set = new SoundSet();
            for (int i = 0; i < SoundSet.MaxMutant + 5; i++) set.Add(i * 0.0625f, "event:/mutants/foots/foot_mutant_run", false, Vector3.zero);
            Assert.Equal(SoundSet.MaxMutant, set.Sounds.Count);
            Assert.True(set.Add(16000f, Step, false, Vector3.zero) >= 0);
        }

        [Fact]
        public void AMinuteOfAFightIsSmall()
        {
            SoundSet set = new SoundSet();
            for (int i = 0; i < 1800; i++) set.Add(600f + i / 30f, i % 2 == 0 ? Step : "event:/mutants/foots/foot_mutant_run", false, new Vector3(-1297.3f + i % 40, 92.7f, -688.1f));
            Assert.InRange(AttemptFormat.Write(Run(set)).Length, 1800 * 20, 1800 * 36);
        }

        [Fact]
        public void TheNextSoundIsFound()
        {
            SoundSet set = new SoundSet();
            foreach (float t in new[] { 1f, 2f, 3f }) set.Add(t, Step, false, Vector3.zero);
            Assert.Equal(0, set.FirstAfter(0f));
            Assert.Equal(1, set.FirstAfter(1f));
            Assert.Equal(3, set.FirstAfter(3f));
        }

        [Fact]
        public void ABrokenLineIsSkippedAndNoEndGoesToTheWrongSound()
        {
            SoundSet set = new SoundSet();
            foreach (string line in new[] { "yn|" + Cry + "|1", "yn|broken", "y|1|0|0|0|0", "y|NaN|0|0|0|0", "y|2|9|0|0|0", "y|3|0|1|1|1", "ye|1|4", "yp|77|1|1|1|1" })
                set.Parse(line.Split('|'));
            Assert.Equal(2, set.Sounds.Count);
            Assert.Equal(float.MaxValue, set.Sounds[1].Until);
        }

        // Stand-ins for FMOD's: an event that puts out its description, which puts out its name.
        private sealed class Description
        {
            public int GetPath(out string path) { path = Step; return 0; }
        }

        private sealed class Instance
        {
            public int GetDescription(out Description d) { d = new Description(); return 0; }
            public int GetState(out DayOfWeek state) { state = DayOfWeek.Friday; return 7; }
            public DayOfWeek GetId(out Guid id) { id = Id; return DayOfWeek.Monday; }
            public int GetPlace(out Attributes a) { a = new Attributes(); a.velocity.x = 9; a.position.x = 1; a.position.y = 2; a.position.z = X; return 3; }
            public int Fails(out Guid id) { throw new InvalidOperationException(); }
            public int Two(int a, out int b) { b = a; return 0; }
            public static int NoOne(out int b) { b = 1; return 0; }
            public long Long(out int b) { b = 1; return 0; }
            public float X = 3;
            public static readonly Guid Id = new Guid("0f8fad5b-d9cb-469f-a165-70867728950e");
        }

        private struct Vector { public float x, y, z; }
        private struct Attributes { public Vector velocity, position; public int more; }

        // The same calls with no garbage (T-1424).
        [Fact]
        public void TheEmittedCallsSayWhatTheReflectedOnesSay()
        {
            Type t = typeof(Instance);
            Instance one = new Instance();
            OutValue<object> description = FastOut.Value<object>(t.GetMethod("GetDescription"));
            OutValue<int> state = FastOut.Value<int>(t.GetMethod("GetState"));
            OutValue<Guid> id = FastOut.Value<Guid>(t.GetMethod("GetId"));
            OutPlace place = FastOut.Place(t.GetMethod("GetPlace"), "position");
            object d;
            int s = 0;
            Guid g = Guid.Empty;
            float x = 0, y = 0, z = 0;
            Assert.Equal(0, description(one, out d));
            Assert.IsType<Description>(d);
            Assert.Equal(7, state(one, out s));
            Assert.Equal((int)DayOfWeek.Friday, s);
            Assert.Equal((int)DayOfWeek.Monday, id(one, out g));
            Assert.Equal(Instance.Id, g);
            Assert.Equal(3, place(one, out x, out y, out z));
            Assert.Equal(new Vector3(1, 2, 3), new Vector3(x, y, z));
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) { state(one, out s); id(one, out g); place(one, out x, out y, out z); }
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        [Fact]
        public void WhatDoesNotFitIsLeftToReflection()
        {
            Type t = typeof(Instance);
            Assert.Null(FastOut.Value<int>(null));
            Assert.Null(FastOut.Value<int>(t.GetMethod("GetId")));
            Assert.Null(FastOut.Value<object>(t.GetMethod("GetId")));
            Assert.Null(FastOut.Value<int>(t.GetMethod("Two")));
            Assert.Null(FastOut.Value<int>(t.GetMethod("NoOne")));
            Assert.Null(FastOut.Value<int>(t.GetMethod("Long")));
            Assert.Null(FastOut.Place(t.GetMethod("GetId"), "position"));
            Assert.Null(FastOut.Place(t.GetMethod("GetPlace"), "nothing"));
            Assert.Null(FastOut.Place(t.GetMethod("GetPlace"), "more"));
            Guid g;
            Assert.Throws<InvalidOperationException>(() => FastOut.Value<Guid>(t.GetMethod("Fails"))(new Instance(), out g));
        }

        // What the copy in the hand asks before it plays a strike or a fire itself (T-1216, merge).
        [Fact]
        public void ARunKnowsWhichEventsItHas()
        {
            SoundSet s = new SoundSet();
            Assert.False(s.Has(Step));
            s.Add(1f, Step, false, Vector3.zero);
            Assert.True(s.Has(Step));
            Assert.True(s.Has(Step.ToUpperInvariant()));
            Assert.False(s.Has("event:/fire/fire_built_start"));
            Assert.False(s.Has(null));
            SoundSet read = new SoundSet();
            read.Parse(new[] { "yn", Step, "0" });
            Assert.False(read.HasBy(Step, 100f));   // a name with no start plays nothing
            read.Parse(new[] { "y", "5", "0", "1", "2", "3" });
            Assert.True(read.Has(Step));
            Assert.False(read.HasBy(Step, 4.9f));   // it sounded before only if it ran already
            Assert.True(read.HasBy(Step, 5f));
        }

        [Fact]
        public void OutCallsOfDifferentTypesFollowEachOther()
        {
            OutCall description = new OutCall(typeof(Instance).GetMethod("GetDescription"));
            OutCall path = new OutCall(typeof(Description).GetMethod("GetPath"));
            OutCall state = new OutCall(typeof(Instance).GetMethod("GetState"));
            Instance one = new Instance();
            for (int i = 0; i < 3; i++)
            {
                Assert.Equal(Step, path.On(description.On(one)));
                Assert.Equal(DayOfWeek.Friday, state.On(one));
                Assert.Equal(7, state.Result);
            }
        }
    }
}
