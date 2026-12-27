using System.Globalization;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // The buildings of a run as they were drawn (Data/SceneSet, T-1588).
    public class SceneSetTests
    {
        private static Attempt Made()
        {
            Attempt a = new Attempt();
            a.Samples.Add(new RunSample());
            SceneSet s = a.Scene = new SceneSet();
            int mesh = s.Mesh("Log|low", 282, new Vector3(0.5f, 4.25f, 0.5f)), look = s.Look(new[] { "MainLog", "Tip+2" }, 21, 1, true);
            SceneThing n = s.Begin("Raft", 1.5f, true, new Vector3(1, 2, 3), Turn.None);
            int g = s.Group(n.Id, new Vector3(1, 2, 3), new[] { 20f, 70f });
            int p = s.Piece(n.Id, mesh, g, 1);
            s.Key(new SceneKey { T = 1.5f, Piece = p, Look = look, P = new Vector3(0, 1, 0), R = new Turn(0, 1, 0, 0), S = new Vector3(1, 2, 1),
                Bones = new[] { new HungBone { P = new Vector3(0, 0.5f, 0), Euler = new Vector3(0, 90, 0), Scale = new Vector3(1, 1, 1) } } });
            s.Key(new SceneKey { T = 2.5f, Piece = p, Look = -1 });
            n.Way.Add(1.5f, new Vector3(1, 2, 3), Turn.None);
            n.Way.Add(3f, new Vector3(9, 2, 3), Turn.None);
            s.Gone(n, 4f);
            return a;
        }

        private static Attempt Read(string text) { return AttemptFormat.Parse(text.Split('\n')); }

        [Fact]
        public void ComesBackAsItWasKept()
        {
            string text = AttemptFormat.Write(Made());
            SceneSet s = Read(text).Scene;
            Assert.Equal("Log low", s.Meshes[0].Name);
            Assert.Equal(new Vector3(0.5f, 4.25f, 0.5f), s.Meshes[0].Size);
            Assert.Equal(2, s.Looks[0].Materials.Length);
            Assert.True(s.Looks[0].Receives);
            Assert.Equal(21, s.Looks[0].Layer);
            Assert.Equal(1.5f, s.Things[0].From);
            Assert.Equal(4f, s.Things[0].Until);
            Assert.False(s.Things[0].ShownAt(1f));
            Assert.True(s.Things[0].ShownAt(3.9f));
            Assert.False(s.Things[0].ShownAt(4f));
            Assert.Equal(new[] { 20f, 70f }, s.Groups[0].Far);
            Assert.Equal(1, s.Pieces[0].Level);
            Assert.Equal(new Vector3(1, 2, 1), s.Keys[0].S);
            Assert.Equal(90f, s.Keys[0].Bones[0].Euler.y);
            Assert.Equal(-1, s.Keys[1].Look);
            Vector3 p;
            Turn r;
            Assert.True(s.Things[0].Way.At(3f, out p, out r));
            Assert.Equal(9f, p.x);
            Assert.Equal(text, AttemptFormat.Write(Read(text)));
        }

        // T-2519, I-1561: a mannequin's near look ends at 10 m and the game switches metres late: at 10 to 15 m
        // the run still drew the near one, its replay the far one.
        [Fact]
        public void NearABorderTheRunSaysWhichLevelWasDrawn()
        {
            SceneSet s = new SceneSet();
            SceneThing n = s.Begin("ArmorMannequinBuilt", 0f, false, Vector3.zero, Turn.None);
            int other = s.Group(n.Id, Vector3.zero, new[] { 20f, 70f }), g = s.Group(n.Id, Vector3.zero, new[] { 10f, 70f });
            Assert.Equal(1, s.LevelSeen(g, 10.5f, 5f, 6f));   // an older run says nothing: by the distance

            s = Read(AttemptFormat.Write(With(s, g))).Scene;
            Assert.Equal(-1, s.DrawnAt(other, 5f));
            Assert.Equal(0, s.LevelSeen(g, 10.5f, 0f, 6f));    // met then, read a moment later
            Assert.Equal(0, s.LevelSeen(g, 10.5f, 5f, 6f));
            Assert.Equal(1, s.LevelSeen(g, 17f, 5f, 6f));      // away from the border the distance is sure
            Assert.Equal(1, s.LevelSeen(g, 9f, 12f, 6f));      // on the way back the far one stays for a while
            Assert.Equal(1, s.LevelSeen(g, 71f, 15f, 6f));
            Assert.Equal(2, s.LevelSeen(g, 69f, 25f, 6f));     // from beyond: none yet
            Assert.Equal(0, s.LevelSeen(g, 9f, 25f, 6f));      // what was drawn at another border says nothing here
        }

        private static Attempt With(SceneSet s, int g)
        {
            s.Level(g, 0.2f, 0);
            s.Level(g, 10f, 1);
            s.Level(g, 20f, 2);
            Attempt a = new Attempt();
            a.Samples.Add(new RunSample());
            a.Scene = s;
            return a;
        }

        [Fact]
        public void ALevelMetLongAfterItsBuildingIsNotFromTheStart()
        {
            SceneSet s = new SceneSet();
            int g = s.Group(s.Begin("Hut", 0f, false, Vector3.zero, Turn.None).Id, Vector3.zero, new[] { 10f, 70f });
            s.Level(g, 8f, 0);
            Assert.Equal(-1, s.DrawnAt(g, 7f));
            Assert.Equal(0, s.DrawnAt(g, 8f));
        }

        [Fact]
        public void NoneIsDrawnOnlyOnceNoneOfThemWasForAWhile()
        {
            NoneWait w = new NoneWait();
            Assert.False(w.Read(5f, false));       // met with nothing drawn, as from afar
            Assert.False(w.Read(5.5f, false));
            Assert.True(w.Read(6f, false));
            Assert.False(w.Read(6.1f, true));      // one of them is on
            Assert.False(w.Read(6.9f, false));     // another is off by itself
            Assert.False(w.Read(20f, false));      // the runner was away meanwhile
            Assert.False(w.Read(1f, false));       // another run

            SceneGroup g = new SceneGroup { Far = new[] { 20f, 70f } };
            Assert.True(g.AtTheEnd(66f, 6f));
            Assert.True(g.AtTheEnd(75.5f, 6f));
            Assert.False(g.AtTheEnd(20f, 6f));
            Assert.False(new SceneGroup { Far = new[] { 20f, 0f } }.AtTheEnd(3f, 6f));
        }

        // T-2519, I-1562.
        [Fact]
        public void FoamIsAMeshOfNoVertices()
        {
            Attempt a = Made();
            a.Scene.Mesh("RaftFoamFX", SceneMesh.Foam, Vector3.zero);
            SceneSet s = Read(AttemptFormat.Write(a)).Scene;
            Assert.True(s.Meshes[1].IsFoam);
            Assert.Equal("RaftFoamFX", s.Meshes[1].Name);
            Assert.False(s.Meshes[0].IsFoam);
        }

        // T-1630: flames go with the fire that is broken.
        [Fact]
        public void ABuildingStandsUntilItsEndAndAgainAfterALoad()
        {
            SceneSet s = new SceneSet();
            SceneThing fire = s.Begin("FireBuilt", 1f, true, new Vector3(5, 0, 0), Turn.None), beside = s.Begin("FireBuilt", 1f, true, new Vector3(7, 0, 0), Turn.None);
            Assert.True(s.Stands(fire.Id, 100f, 0.5f));
            s.Gone(fire, 10f);
            Assert.True(s.Stands(fire.Id, 9.9f, 0.5f));
            Assert.False(s.Stands(fire.Id, 10f, 0.5f));
            Assert.False(s.Stands(fire.Id, 20f, 5f));   // the one beside it stood already
            s.Begin("Ghost_Fire", 11f, true, new Vector3(5, 0, 0), Turn.None);
            Assert.False(s.Stands(fire.Id, 20f, 0.5f));
            SceneThing again = s.Begin("FireBuilt", 30f, false, new Vector3(5.1f, 0, 0), Turn.None);
            Assert.False(s.Stands(fire.Id, 29f, 0.5f));
            Assert.True(s.Stands(fire.Id, 31f, 0.5f));
            s.Gone(again, 40f);
            Assert.False(s.Stands(fire.Id, 41f, 0.5f));
            Assert.True(s.Stands(beside.Id, 41f, 0.5f));
        }

        // T-2613: a fire built where one from before the run broke is another fire, of its own kind or not.
        [Fact]
        public void WhatIsBuiltWhereOneBrokeIsNotThatOne()
        {
            SceneSet s = new SceneSet();
            SceneThing old = s.Begin("Fire", 0f, false, Vector3.zero, Turn.None);
            s.Gone(old, 10f);
            SceneThing pit = s.Begin("FireRockPit", 19f, true, Vector3.zero, Turn.None), again = s.Begin("Fire", 30f, true, Vector3.zero, Turn.None), off = s.Begin("Fire", 31f, true, new Vector3(3, 0, 0), Turn.None);
            s.MarkBuilt(pit.Id);
            s.MarkBuilt(again.Id);
            s.MarkBuilt(off.Id);
            Assert.False(s.TookPlace(pit.Id, 0.3f));      // its kind tells them apart
            Assert.True(s.TookPlace(again.Id, 0.3f));
            Assert.False(s.TookPlace(off.Id, 0.3f));
            Assert.False(s.TookPlace(old.Id, 0.3f));
            Assert.True(s.GoneBefore("Fire", Vector3.zero, 19f, 0.3f));
            Assert.False(s.GoneBefore("Fire", Vector3.zero, 9f, 0.3f));
            Assert.False(s.GoneBefore("FireRockPit", Vector3.zero, 19f, 0.3f));
            Assert.True(s.Stands(old.Id, 32f, 0.5f));     // within 5 cm the run keeps one track for both of a kind, and it goes on
            Assert.Equal(again.Id, s.ThingAt("Fire", Vector3.zero, 33f, 40f));
        }

        // The run says of the first only that it was lit, never that it went out as it broke.
        [Theory]
        [InlineData(0.03f, true)]     // one track for both
        [InlineData(0.15f, false)]    // one each: this is the first one's
        public void TheFirstOnesFlamesDoNotComeBackWithTheSecondFire(float off, bool shared)
        {
            SceneSet s = new SceneSet();
            SceneThing old = s.Begin("Fire", 0f, false, Vector3.zero, Turn.None);
            PartTrack flames = new PartTrack(PartTrack.Switch);
            flames.AddStep(0f, 1);
            s.Gone(old, 10f);
            s.MarkBuilt(s.Begin("Fire", 20f, true, new Vector3(off, 0, 0), Turn.None).Id);
            if (shared) { flames.AddStep(29.9f, 0); flames.AddStep(30f, 1); }
            float[] at = { 5f, 15f, 25f, 35f };
            bool[] on = { true, false, false, shared };
            for (int i = 0; i < at.Length; i++) Assert.Equal(on[i], flames.StepAt(at[i]) > 0 && s.GoesOn(old.Id, at[i], 0.5f, flames.SteppedAt(at[i])));
        }

        [Fact]
        public void ARepairIsTheSameBuildingAndSoIsOneALoadBringsBack()
        {
            SceneSet s = new SceneSet();
            SceneThing old = s.Begin("Fire", 0f, false, Vector3.zero, Turn.None);
            s.Gone(old, 10f);
            SceneThing repaired = s.Begin("Fire", 10.2f, true, Vector3.zero, Turn.None);
            s.MarkBuilt(repaired.Id);
            Assert.True(s.GoesOn(old.Id, 11f, 0.5f, 3f));
            Assert.False(s.TookPlace(repaired.Id, 0.3f));
            Assert.True(s.Stands(old.Id, 11f, 0.5f));
            s.Gone(repaired, 20f);
            SceneThing loaded = s.Begin("Fire", 25f, true, Vector3.zero, Turn.None);
            Assert.False(s.TookPlace(loaded.Id, 0.3f));
            Assert.True(s.Stands(old.Id, 26f, 0.5f));
        }

        // I-0890: a broken fire stood there again from its break on, not from the load on.
        [Fact]
        public void ABrokenBuildingIsBackWithTheLoadAndNotBefore()
        {
            SceneSet s = new SceneSet();
            SceneThing fire = s.Begin("FireBuilt", 0f, true, Vector3.zero, Turn.None), hut = s.Begin("HutBuilt", 0f, true, new Vector3(9, 0, 0), Turn.None);
            Assert.Equal(-1f, s.BackSince("FireBuilt", Vector3.zero, 5f, -1f));
            s.Gone(fire, 21f);
            Assert.Equal(27.6f, s.BackSince("FireBuilt", Vector3.zero, 27.6f, -1f));   // it alone came back
            Assert.Equal(200f, s.BackSince("FireBuilt", Vector3.zero, 200f, -1f));
            Assert.Equal(21f, s.BackSince("FireBuilt", Vector3.zero, 21.3f, -1f));   // another was put in its place: a repair
            s.Gone(hut, 26f);
            Assert.Equal(26f, s.BackSince("HutBuilt", new Vector3(9, 0, 0), 28f, 26f));    // it went with all of them: no gap
            Assert.Equal(26f, s.BackSince("FireBuilt", Vector3.zero, 28f, 26f));
            Assert.Equal(-1f, s.BackSince("FireBuilt", new Vector3(1, 0, 0), 28f, 26f));
            Assert.Equal(-1f, s.BackSince("HutBuilt", Vector3.zero, 28f, 26f));
        }

        // T-1890: the flames stay until the last of a broken building goes.
        [Fact]
        public void TheLastOfABrokenBuildingGoesWhenTheRunSawItGo()
        {
            SceneSet s = new SceneSet();
            SceneThing pit = s.Begin("FireRockPit", 0f, false, Vector3.zero, Turn.None), raft = s.Begin("RaftBuilt", 0f, true, Vector3.zero, Turn.None);
            s.Gone(pit, 11.9f);
            Assert.Equal(11.9f, s.OverAt(pit.Id, 10f), 2);
            Assert.Equal(6f, s.OverAt(pit.Id, 5f), 2);      // it still stood long after: something on it was broken
            Assert.Equal(11f, s.OverAt(raft.Id, 10f), 2);   // a fire on it: the raft stays
            Assert.Equal(11f, s.OverAt(-1, 10f), 2);
        }

        // A raft is looked for where it was last, not where it was built.
        [Fact]
        public void OneThatSailedIsFoundWhereItWent()
        {
            SceneSet s = new SceneSet();
            SceneThing raft = s.Begin("RaftBuilt", 0f, true, Vector3.zero, Turn.None);
            raft.Way.Add(1f, Vector3.zero, Turn.None);
            raft.Way.Add(5f, new Vector3(100, 0, 0), Turn.None);
            s.Gone(raft, 6f);
            s.Begin("RaftBuilt", 6f, false, new Vector3(90, 0, 5), Turn.None);
            Assert.True(s.Stands(raft.Id, 7f, 30f));
            Assert.False(s.Stands(raft.Id, 7f, 0.5f));
        }

        // A fire lit on a raft and broken after the raft has turned and gone on is one fire.
        [Fact]
        public void WhatStandsOnARaftGoesAlong()
        {
            SceneSet s = new SceneSet();
            SceneThing raft = s.Begin("RaftBuilt", 0f, true, new Vector3(10, 0, 0), Turn.None), hut = s.Begin("Hut", 0f, true, Vector3.zero, Turn.None);
            float h = (float)System.Math.Sqrt(0.5);
            Turn quarter = new Turn(0f, h, 0f, h);   // about up: what was ahead (z) is to the right (x)
            raft.Way.Add(1f, new Vector3(10, 0, 0), Turn.None);
            raft.Way.Add(5f, new Vector3(50, 1, 0), quarter);
            raft.Way.End();
            Vector3 p = new Vector3(10, 0.5f, 2);
            Turn r = Turn.None;
            Assert.True(s.Carry(raft.Id, 0.5f, raft.Id, 6f, 0.5f, ref p, ref r));
            Assert.Equal(52f, p.x, 2);
            Assert.Equal(1.5f, p.y, 2);
            Assert.Equal(0f, p.z, 2);
            Assert.Equal(1f, Turn.Dot(r, quarter), 3);
            Assert.True(s.Carry(raft.Id, 6f, raft.Id, 0.5f, 0.5f, ref p, ref r));
            Assert.Equal(2f, p.z, 2);
            Assert.False(s.Carry(hut.Id, 0f, hut.Id, 6f, 0.5f, ref p, ref r));
            Assert.True(s.Sails(raft.Id));
            Assert.False(s.Sails(hut.Id));
            hut.Way.Add(1f, Vector3.zero, Turn.None);
            hut.Way.Add(2f, new Vector3(0, 0.02f, 0), Turn.None);
            hut.Way.End();
            Assert.False(s.Sails(hut.Id));
        }

        // After a load it stands on the raft that came back, not where the old one had gone.
        [Fact]
        public void WhatStoodOnARaftComesBackWithIt()
        {
            SceneSet s = new SceneSet();
            SceneThing raft = s.Begin("RaftBuilt", 0f, true, Vector3.zero, Turn.None);
            raft.Way.Add(1f, Vector3.zero, Turn.None);
            raft.Way.Add(5f, new Vector3(20, 0, 0), Turn.None);
            raft.Way.End();
            s.Gone(raft, 30f);
            SceneThing back = s.Begin("RaftBuilt", 32f, false, new Vector3(3, 0, 0), Turn.None);
            Vector3 p = new Vector3(20, 0, 1);
            Turn r = Turn.None;
            Assert.True(s.Carry(raft.Id, 10f, raft.Id, 40f, 30f, ref p, ref r));
            Assert.Equal(3f, p.x, 2);
            Assert.Equal(1f, p.z, 2);
            back.Way.Add(41f, new Vector3(3, 0, 0), Turn.None);
            back.Way.Add(45f, new Vector3(3, 0, 8), Turn.None);
            back.Way.End();
            p = new Vector3(20, 0, 1);
            Assert.True(s.Carry(raft.Id, 10f, raft.Id, 45f, 30f, ref p, ref r));
            Assert.Equal(9f, p.z, 2);
            // The game lights it before the raft is met again.
            p = new Vector3(20, 0, 1);
            Assert.True(s.Carry(raft.Id, 10f, back.Id, 31f, 30f, ref p, ref r));
            Assert.Equal(3f, p.x, 2);
            Assert.Equal(1f, p.z, 2);
            // The same save loaded again: on the raft of now, not where the first one back had gone.
            s.Gone(back, 50f);
            s.Begin("RaftBuilt", 51f, false, new Vector3(3, 0, 0), Turn.None);
            p = new Vector3(20, 0, 1);
            Assert.True(s.Carry(raft.Id, 10f, back.Id, 55f, 30f, ref p, ref r));
            Assert.Equal(1f, p.z, 2);
            // Rowed far away before the load: saved on its way.
            SceneSet far = new SceneSet();
            SceneThing gone = far.Begin("RaftBuilt", 0f, true, Vector3.zero, Turn.None);
            gone.Way.Add(1f, Vector3.zero, Turn.None);
            gone.Way.Add(5f, new Vector3(100, 0, 0), Turn.None);
            gone.Way.End();
            far.Gone(gone, 30f);
            far.Begin("RaftBuilt", 32f, false, new Vector3(20, 0, 0.1f), Turn.None);
            Assert.True(far.Stands(gone.Id, 40f, 30f));
            Assert.False(far.Stands(gone.Id, 31f, 30f));
            p = new Vector3(0, 0, 1);
            Assert.True(far.Carry(gone.Id, 0.5f, gone.Id, 40f, 30f, ref p, ref r));
            Assert.Equal(20f, p.x, 2);
            far = new SceneSet();
            gone = far.Begin("RaftBuilt", 0f, true, Vector3.zero, Turn.None);
            gone.Way.Add(1f, Vector3.zero, Turn.None);
            gone.Way.Add(5f, new Vector3(100, 0, 0), Turn.None);
            gone.Way.End();
            far.Gone(gone, 30f);
            far.Begin("RaftBuilt", 32f, false, new Vector3(20, 0, 9), Turn.None);
            Assert.False(far.Stands(gone.Id, 40f, 30f));   // another one, off its way
            // Another of that kind, nearer to the list's start but further off, is not taken for it.
            SceneSet two = new SceneSet();
            SceneThing old = two.Begin("RaftBuilt", 0f, true, Vector3.zero, Turn.None);
            two.Gone(old, 30f);
            two.Begin("RaftBuilt", 32f, false, new Vector3(12, 0, 0), Turn.None);
            two.Begin("RaftBuilt", 32f, false, new Vector3(3, 0, 0), Turn.None).Way.Add(33f, new Vector3(3, 0, 0), Turn.None);
            p = Vector3.zero;
            Assert.True(two.Carry(old.Id, 10f, old.Id, 40f, 30f, ref p, ref r));
            Assert.Equal(3f, p.x, 2);
        }

        [Fact]
        public void ACommaCultureWritesTheSame()
        {
            string here = AttemptFormat.Write(Made());
            CultureInfo was = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                Assert.Equal(here, AttemptFormat.Write(Made()));
                Assert.Equal(4.25f, Read(here).Scene.Meshes[0].Size.y);
            }
            finally { CultureInfo.CurrentCulture = was; }
        }

        [Theory]
        [InlineData("nk|7|1.000|0|0|0|0|0|0|0|1|1")]       // no such piece
        [InlineData("nk|0|1.000|5|0|0|0|0|0|0|1|1")]       // no such look
        [InlineData("nk|0|1.000|0|0|0|0|0|0|0|1")]         // cut short
        [InlineData("nk|0|NaN|0|0|0|0|0|0|0|1|1")]
        [InlineData("nk|0|1.000|0|0|0|0|0|0|0|1|1|1 2")]   // a broken bone
        [InlineData("np|1|3|0|-1|0")]                      // no such building
        [InlineData("np|4|0|0|-1|0")]                      // a number left out
        [InlineData("ng|1|0|0|0|0|x")]
        [InlineData("nm|5|a|1|1|1|1")]
        [InlineData("ne|9|1.000")]
        [InlineData("nw|0|1.000|1")]
        [InlineData("nz|0|1.000|1")]
        [InlineData("nt")]
        public void ABrokenLineIsSkipped(string line)
        {
            string text = AttemptFormat.Write(Made());
            Assert.Equal(text, AttemptFormat.Write(Read(text + line + "\n")));
        }

        [Fact]
        public void EachPiecesKeysComeByTimeAndThoseOfOneMomentInTheirOrder()
        {
            SceneSet s = new SceneSet();
            s.Begin("Cross_Built", 1f, false, new Vector3(0, 0, 0), Turn.None);
            for (int i = 0; i < 3; i++) s.Piece(0, 0, -1, 0);
            float[] t = { 3f, 1f, 2f, 3f, 2f, 5f };
            int[] of = { 2, 0, 2, 2, 2, 0 };
            for (int i = 0; i < t.Length; i++) s.Key(new SceneKey { T = t[i], Piece = of[i] });
            int[] start, order;
            s.ByPiece(out start, out order);
            Assert.Equal(new[] { 0, 2, 2, 6 }, start);
            Assert.Equal(new[] { 1, 5, 2, 4, 0, 3 }, order);
            Assert.True(s.Found(s.Keys[1]));
            Assert.False(s.Found(s.Keys[2]));
        }

        [Fact]
        public void ABuildingIsFoundWhereItStoodThen()
        {
            SceneSet s = Read(AttemptFormat.Write(Made())).Scene;
            Assert.Equal(0, s.ThingAt("Raft", new Vector3(9, 2, 3), 3f, 1f));
            Assert.Equal(-1, s.ThingAt("Raft", new Vector3(1, 2, 3), 3f, 1f));
            Assert.Equal(0, s.ThingAt(null, new Vector3(1, 2, 3), 1.5f, 1f));
            Assert.Equal(-1, s.ThingAt("Cross_Built", new Vector3(1, 2, 3), 1.5f, 1f));
            Assert.Equal(-1, s.ThingAt("Raft", new Vector3(9, 2, 3), 6f, 1f));      // gone by then
        }

        [Fact]
        public void PastTheLastLevelNothingIsDrawn()
        {
            SceneGroup g = new SceneGroup { Far = new[] { 20f, 70f } };
            Assert.Equal(0, g.LevelAt(5));
            Assert.Equal(1, g.LevelAt(20));
            Assert.Equal(1, g.LevelAt(69.9f));
            Assert.Equal(2, g.LevelAt(70));
            Assert.Equal(2, g.LevelAt(900));
            Assert.Equal(2, SceneGroup.Known(2, new[] { true, true }));
            Assert.Equal(1, new SceneGroup { Far = new[] { 20f, 0f } }.LevelAt(900));   // its last distance was not read
        }

        /// The game's switch comes 5 m late, either way: inside that nothing that is off is believed.
        [Theory]
        [InlineData(5, 0)]
        [InlineData(13.9, 0)]
        [InlineData(14.1, -1)]
        [InlineData(25.9, -1)]
        [InlineData(26.1, 1)]
        [InlineData(65, -1)]
        [InlineData(80, 2)]
        public void ALevelIsSureOnlyAwayFromItsBorder(double distance, int level)
        {
            Assert.Equal(level, new SceneGroup { Far = new[] { 20f, 70f } }.Sure((float)distance, 6f));
        }

        /// A blueprint and the building made of it stand in one place, for a moment both.
        [Fact]
        public void AFinishedBuildingIsNotItsBlueprint()
        {
            Vector3 p = new Vector3(1, 2, 3);
            SceneSet s = new SceneSet();
            SceneThing blueprint = s.Begin("Ghost_Cross", 5f, true, p, Turn.None);
            s.Gone(blueprint, 20.03f);
            Assert.Equal(0, s.ThingAt(null, p, 5f, 0.3f, false));
            Assert.Equal(-1, s.ThingAt(null, p, 20f, 0.3f, true));      // the finished one is not in the run
            blueprint.From = 19.8f;                                      // placed and finished at once
            Assert.Equal(-1, s.ThingAt(null, p, 20f, 0.3f, true));
            blueprint.From = 5f;
            blueprint.Until = float.MaxValue;
            Assert.Equal(-1, s.ThingAt(null, p, 20f, 0.3f, true));      // nor when the recording stopped before
            s.Gone(blueprint, 20.03f);
            s.Begin("Cross_Built", 20f, true, p, Turn.None);
            Assert.Equal(1, s.ThingAt(null, p, 20f, 0.3f, true));
        }

        [Fact]
        public void ALevelTheRunNeverSawIsTheNextFinerOne()
        {
            Assert.Equal(1, SceneGroup.Known(1, new[] { true, true }));
            Assert.Equal(0, SceneGroup.Known(1, new[] { true, false }));
            Assert.Equal(2, SceneGroup.Known(0, new[] { false, false, true }));
            Assert.Equal(0, SceneGroup.Known(0, new[] { false }));
        }

        // A fire's border is at 10 m: lit from 5 m, its unlit sticks stayed in the replay (T-2611).
        [Theory]
        [InlineData(5, true, false)]
        [InlineData(5, false, true)]
        [InlineData(3, false, false)]
        [InlineData(25, true, false)]
        [InlineData(25, false, true)]
        public void AMeshWhoseObjectIsOffIsGoneHoweverNearABorderHeStands(double distance, bool gone, bool byDistance)
        {
            SceneGroup fire = new SceneGroup { Far = new[] { 10f, 40f } };
            Assert.Equal(byDistance, SceneGroup.OffByDistance(gone, fire.Sure((float)distance, 6f), 0));
        }

        // A fire lit from 5 m: the burning wood of its far look comes on out of sight.
        [Theory]
        [InlineData(true, true, false, true)]
        [InlineData(true, false, true, true)]       // it went out again: the unlit sticks are back
        [InlineData(false, true, false, false)]
        [InlineData(true, false, false, false)]     // in the run already, or off by itself
        public void WhatComesInAnotherLevelIsThere(bool on, bool never, bool back, bool there) { Assert.Equal(there, SceneGroup.IsThere(on, never, back)); }

        // The game switches a building's looks a moment after the runner has crossed the border.
        [Fact]
        public void AMeshIsOffOnceItHasStayedOff()
        {
            OffWait w = new OffWait();
            float from;
            Assert.False(w.Off(10f, out from));
            Assert.False(w.Off(10.7f, out from));
            w.On(11f, true);                          // the switch only came late
            Assert.False(w.Off(12f, out from));
            Assert.False(w.Off(12.9f, out from));
            Assert.True(w.Off(13.1f, out from));
            Assert.Equal(12f, from);                  // it went then, not a second later
            Assert.False(w.Off(14f, out from));       // the next one anew
        }

        // Destroyed, knocked off or left behind at the border while it waits.
        [Fact]
        public void WhatGoesForGoodWhileItWaitsWentAsItWasFoundOff()
        {
            OffWait w = new OffWait();
            float from;
            Assert.Equal(9f, w.Went(9f, 3f));         // it was on
            w.Off(10f, out from);
            Assert.Equal(10f, w.Went(10.6f, 3f));
            Assert.False(w.Waiting);
            Assert.Equal(11f, w.Went(11f, 10f));
            w.Off(12f, out from);
            Assert.Equal(12.1f, w.Went(12.6f, 12.1f));   // never before its latest key
        }

        // Turned round at the border, or jumped out and back, before the game had switched: nothing went.
        [Fact]
        public void AMeshNotYetSwitchedOnAsItsLevelIsLeftAgainHasNotGone()
        {
            OffWait w = new OffWait();
            float from;
            w.On(9f, false);                          // still on past its border
            w.Off(10f, out from);
            Assert.False(w.Left());
            Assert.False(w.Waiting);
            w.On(11f, true);
            Assert.False(w.Left());                   // on, and out of its level: the game's switch comes
            w.Off(11.5f, out from);                   // back, not switched on again yet
            Assert.False(w.Left());
        }

        [Fact]
        public void AMeshTakenOffJustBeforeItsLevelIsLeftHasGone()
        {
            OffWait w = new OffWait();
            float from;
            w.On(9.8f, true);
            w.Off(10f, out from);
            Assert.True(w.Left());
            Assert.Equal(10f, w.Went(10.4f, 3f));
            w.On(12f, true);
            w.Off(20f, out from);                     // not looked at in between: it may have been out and back
            Assert.False(w.Left());
        }

        // Away for a while and back: that it was off before is no news of now.
        [Fact]
        public void AMeshNotLookedAtForAWhileStartsAnew()
        {
            OffWait w = new OffWait();
            float from;
            Assert.False(w.Off(10f, out from));
            Assert.False(w.Off(20f, out from));
            Assert.True(w.Off(21f, out from));
            Assert.Equal(20f, from);
            Assert.False(w.Off(5f, out from));        // another run
        }

        /// A trap beside a church where something moves too is read whole each time.
        [Fact]
        public void ASmallBuildingIsNotKeptWaitingByALargeOne()
        {
            Assert.Equal(2, SceneSet.Share(350, 2, 2));
            Assert.Equal(174, SceneSet.Share(348, 2, 433));
            Assert.Equal(348, SceneSet.Share(348, 1, 433));
            Assert.Equal(1, SceneSet.Share(3, 9, 40));
        }

        /// Three numbers of a turn say as much as four, whichever is left out and whatever its sign; the first runs' four are read too.
        [Theory]
        [InlineData(0.8, -0.2, 0.3, 0.1)]
        [InlineData(0.1, -0.9, 0.3, -0.2)]
        [InlineData(0.5, 0.5, -0.5, 0.5)]
        [InlineData(0.1, 0.2, -0.9, 0.3)]
        [InlineData(0, 0, 0, -1)]
        [InlineData(0.7071, 0, 0, 0.7071)]
        public void ATurnComesBackFromThreeNumbers(double x, double y, double z, double w)
        {
            Turn r = new Turn((float)x, (float)y, (float)z, (float)w).Unit();
            Attempt a = new Attempt();
            a.Samples.Add(new RunSample());
            SceneSet s = a.Scene = new SceneSet();
            s.Begin("Wall", 0f, false, Vector3.zero, Turn.None);
            s.Piece(0, s.Mesh("Log", 8, new Vector3(1, 1, 1)), -1, 0);
            s.Look(new[] { "Wood" }, 0, 1, true);
            s.Key(new SceneKey { R = r, S = new Vector3(-1, 1, 1) });
            string text = AttemptFormat.Write(a);
            SceneKey k = Read(text).Scene.Keys[0];
            Assert.True(System.Math.Abs(Turn.Dot(r, k.R)) > 0.999999f);
            Assert.Equal(-1f, k.S.x);
            Assert.Equal(text, AttemptFormat.Write(Read(text)));
            string first = string.Format(CultureInfo.InvariantCulture, "nk|0|0.000|0|0|0|0|{0:0.0000}|{1:0.0000}|{2:0.0000}|{3:0.0000}|1", r.X, r.Y, r.Z, r.W);
            int at = text.IndexOf("nk|"), end = text.IndexOf('\n', at);
            Assert.True(System.Math.Abs(Turn.Dot(r, Read(text.Substring(0, at) + first + text.Substring(end)).Scene.Keys[0].R)) > 0.999999f);
        }

        [Fact]
        public void WhatNeverRestsCostsLessAndLess()
        {
            Assert.Equal(0f, SceneSet.Apart(10, 10, false));
            Assert.Equal(0f, SceneSet.Apart(100, 0, false));    // the fifth opening like the first
            Assert.True(SceneSet.Apart(100, 60, false) > SceneSet.Apart(20, 20, false));
            Assert.Equal(0.05f, SceneSet.Apart(60, 60, true));
            Assert.True(SceneSet.Apart(3000, 0, false) > SceneSet.Apart(700, 0, false));
        }

        /// A raft that rocks where it lies: its end 4 m out stays within 3 cm.
        [Fact]
        public void ARockingRaftKeepsItsRocking()
        {
            SceneThing n = new SceneSet().Begin("Raft", 0f, false, new Vector3(0, 0, 0), Turn.None);
            System.Func<float, double> lean = t => 2.5 * System.Math.PI / 180 * System.Math.Sin(t * System.Math.PI / 2);
            for (int i = 0; i < 1800; i++) n.Way.Add(i / 30f, new Vector3(0, 0, 0), new Turn((float)System.Math.Sin(lean(i / 30f) / 2), 0, 0, (float)System.Math.Cos(lean(i / 30f) / 2)));
            n.Way.End();
            double worst = 0;
            for (int i = 0; i < 1790; i++)
            {
                Vector3 p;
                Turn r;
                n.Way.At(i / 30f, out p, out r);
                worst = System.Math.Max(worst, System.Math.Abs(2 * System.Math.Asin(r.X) - lean(i / 30f)) * 4);
            }
            Assert.True(worst < 0.03, worst + " m");
            Assert.True(n.Way.Keys.Count < 60 * 8, n.Way.Keys.Count + " keys");
        }

        [Fact]
        public void ARepairGoesAndComesInOneMoment()
        {
            // 237 logs thrown away and put up again, a hundred of the new ones found at a reading (I-1191).
            const float first = 10f, tick = 1f / 30f;
            Assert.Equal(first, SceneSet.WentAt(first, first - tick, first + 20 * tick));   // the last of the old ones, read late on a raft that sails
            for (int i = 1; i <= 8; i++) Assert.Equal(first, SceneSet.SwapAt(first, first + i * tick, SceneSet.CameWith));
            // A log put in later, or with none gone before: as it is found.
            Assert.Equal(11f, SceneSet.SwapAt(first, 11f, SceneSet.CameWith));
            Assert.Equal(5f, SceneSet.SwapAt(-1f, 5f, SceneSet.CameWith));
            Assert.Equal(0.1f, SceneSet.SwapAt(-1f, 0.1f, SceneSet.CameWith));
            Assert.Equal(10.03f, SceneSet.WentAt(first, first, 10.03f));   // still there as the first was gone
            // One log after another, seen in between: each at its own time.
            Assert.Equal(10.1f, SceneSet.WentAt(first, 10.07f, 10.1f));
            Assert.Equal(20f, SceneSet.WentAt(first, 9f, 20f));

            // The swap through the set: gone and there again at the same time, with later keys written before it.
            SceneSet s = new SceneSet();
            int mesh = s.Mesh("log", 10, new Vector3(1f, 1f, 1f)), look = s.Look(new[] { "m" }, 0, 1, true);
            s.Begin("CabinBuilt", 0f, false, Vector3.zero, Turn.None);
            int old = s.Piece(0, mesh, -1, 0), other = s.Piece(0, mesh, -1, 0), now = s.Piece(0, mesh, -1, 0);
            Assert.True(s.Key(new SceneKey { T = 0f, Piece = old, Look = look }) && s.Key(new SceneKey { T = 10.2f, Piece = other, Look = look }) &&
                        s.Key(new SceneKey { T = first, Piece = old, Look = -1 }) && s.Key(new SceneKey { T = first, Piece = now, Look = look }));
            int[] start, order;
            s.ByPiece(out start, out order);
            Assert.Equal(-1, s.Keys[order[start[old + 1] - 1]].Look);
            Assert.Equal(s.Keys[order[start[old + 1] - 1]].T, s.Keys[order[start[now]]].T);
            Assert.False(s.Found(s.Keys[order[start[now]]]));
        }
    }
}
