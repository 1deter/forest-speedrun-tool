using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Cannibals recorded at a capture are put back by moving the game's
    // own respawned ones. A wrong match splits a family (a leader without
    // its followers) or moves the wrong kind of enemy.
    // ------------------------------------------------------------------
    public class EnemyRecordTests
    {
        private static EnemyRecord Cap(int family, string type)
        {
            EnemyRecord r = new EnemyRecord();
            r.Family = family;
            r.Type = type;
            r.Position = new Vector3(1f, 2f, 3f);
            r.Health = 100;
            return r;
        }

        private static EnemyRecord.Live L(int family, string type)
        {
            EnemyRecord.Live l;
            l.Family = family;
            l.Type = type;
            return l;
        }

        [Fact]
        public void RoundTrip()
        {
            EnemyRecord r = new EnemyRecord();
            r.Family = 3;
            r.Type = "regularMale";
            r.Position = new Vector3(524.13f, -54.4f, 0.2f);
            r.Yaw = 90.5f;
            r.Health = 130;
            string text = r.Encode();
            Assert.Equal("3:regularMale@524.13,-54.4,0.2/90.5/130", text);

            EnemyRecord back;
            Assert.True(EnemyRecord.TryDecode(text, out back));
            Assert.Equal(3, back.Family);
            Assert.Equal("regularMale", back.Type);
            Assert.Equal(-54.4f, back.Position.y, 3);
            Assert.Equal(90.5f, back.Yaw, 3);
            Assert.Equal(130, back.Health);
        }

        [Fact]
        public void AsleepAndKindWithSlashesRoundTrip()
        {
            EnemyRecord r = new EnemyRecord();
            r.Family = 0;
            r.Type = "mutant_male/0/L";
            r.Position = new Vector3(1f, 2f, 3f);
            r.Health = 130;
            r.Asleep = true;
            string text = r.Encode();
            Assert.Equal("0:mutant_male/0/L@1,2,3/0/130/s", text);

            EnemyRecord back;
            Assert.True(EnemyRecord.TryDecode(text, out back));
            Assert.Equal("mutant_male/0/L", back.Type);
            Assert.True(back.Asleep);
            Assert.Equal(130, back.Health);

            Assert.True(EnemyRecord.TryDecode("0:mutant_male/0@1,2,3/0/91", out back));
            Assert.False(back.Asleep);
        }

        [Theory]
        [InlineData("")]
        [InlineData("1:regularMale@1,2,3/0/1/x")]
        [InlineData("regularMale@1,2,3/0/1")]
        [InlineData("x:regularMale@1,2,3/0/1")]
        [InlineData("1:@1,2,3/0/1")]
        [InlineData("1:regularMale@1,2/0/1")]
        [InlineData("1:regularMale@1,2,3/0")]
        public void BadEntriesAreRefused(string text)
        {
            EnemyRecord r;
            Assert.False(EnemyRecord.TryDecode(text, out r));
        }

        [Fact]
        public void FamilyRoundTrip()
        {
            FamilyRecord f = new FamilyRecord();
            f.Index = 2;
            f.Position = new Vector3(522.9f, 56.74f, -10.7f);
            f.Yaw = 45f;
            f.List = "allRegularSpawns";
            f.Settings.Add(new KeyValuePair<string, string>("amount_male", "2"));
            f.Settings.Add(new KeyValuePair<string, string>("leader", "True"));
            f.Settings.Add(new KeyValuePair<string, string>("range", "1.5"));
            string text = f.Encode();
            Assert.Equal("2|522.9,56.74,-10.7|45|allRegularSpawns|amount_male=2,leader=True,range=1.5", text);

            FamilyRecord back;
            Assert.True(FamilyRecord.TryDecode(text, out back));
            Assert.Equal(2, back.Index);
            Assert.Equal(-10.7f, back.Position.z, 3);
            Assert.Equal("allRegularSpawns", back.List);
            Assert.Equal(3, back.Settings.Count);
            Assert.Equal("leader", back.Settings[1].Key);
            Assert.Equal("True", back.Settings[1].Value);
        }

        [Theory]
        [InlineData("")]
        [InlineData("0|1,2,3|0|list")]
        [InlineData("x|1,2,3|0|list|a=1")]
        [InlineData("0|1,2|0|list|a=1")]
        [InlineData("0|1,2,3|0|list|=1")]
        public void BadFamiliesAreRefused(string text)
        {
            FamilyRecord f;
            Assert.False(FamilyRecord.TryDecode(text, out f));
        }

        [Fact]
        public void FamilyWithNoSettingsIsValid()
        {
            FamilyRecord f;
            Assert.True(FamilyRecord.TryDecode("0|1,2,3|0|allCaveSpawns|", out f));
            Assert.Empty(f.Settings);
        }

        [Fact]
        public void AMissingCaveCannibalIsStoodInForByItsFamily()
        {
            // The gate of v0.24.518: one captured, two of another kind came.
            List<EnemyRecord> cap = new List<EnemyRecord> { Cap(0, "pale/1/p") };
            List<EnemyRecord.Live> live = new List<EnemyRecord.Live> { L(0, "pale/0/L"), L(0, "pale/0") };
            int whole;
            int[] m = EnemyRecord.Match(cap, live, out whole);
            Assert.Equal(-1, m[0]);
            Assert.True(EnemyRecord.StandIns(cap, live, new[] { true, true }, m)[0]);
            Assert.Equal(0, m[0]);
        }

        [Fact]
        public void TheSameKindWithoutTheLeadersMarkComesFirstAndIsNoStandIn()
        {
            List<EnemyRecord> cap = new List<EnemyRecord> { Cap(0, "x"), Cap(0, "m/L"), Cap(0, "f") };
            List<EnemyRecord.Live> live = new List<EnemyRecord.Live> { L(0, "f"), L(0, "m"), L(0, "y"), L(0, "z") };
            int whole;
            int[] m = EnemyRecord.Match(cap, live, out whole);
            bool[] standIn = EnemyRecord.StandIns(cap, live, new[] { true, true, false, true }, m);
            Assert.Equal(new[] { 3, 1, 0 }, m);          // the third, a baby, takes no place
            Assert.Equal(new[] { true, false, false }, standIn);
        }

        [Fact]
        public void WithNobodyFreeAMissingOneStaysMissing()
        {
            List<EnemyRecord> cap = new List<EnemyRecord> { Cap(0, "m"), Cap(0, "m") };
            List<EnemyRecord.Live> live = new List<EnemyRecord.Live> { L(0, "m") };
            int whole;
            int[] m = EnemyRecord.Match(cap, live, out whole);
            Assert.Equal(new bool[2], EnemyRecord.StandIns(cap, live, new[] { true }, m));
            Assert.Equal(new[] { 0, -1 }, m);
        }

        [Fact]
        public void OfTwoSpawnersAtOnePlaceTheOneWithTheFamilysSettingsWins()
        {
            Assert.True(FamilyRecord.Closer(5, 1f, 4, 0f));
            Assert.False(FamilyRecord.Closer(4, 0f, 5, 1f));
            Assert.True(FamilyRecord.Closer(5, 0f, 5, 1f));
            Assert.False(FamilyRecord.Closer(5, 1f, 5, 1f));
        }

        // I-1339: a family that had lost one came back one short.
        [Theory]
        [InlineData("amount_pale", 1, 2)]
        [InlineData("amount_pale", 0, 2)]
        [InlineData("amount_pale", 2, null)]
        [InlineData("amount_pale", 3, null)]
        [InlineData("amount_male", 0, null)]
        [InlineData("amount_gone", 0, null)]
        [InlineData("range", 0, null)]
        public void ACaveFamilysNumberIsGivenBackNeverLowered(string name, int now, int? want)
        {
            FamilyRecord f;
            Assert.True(FamilyRecord.TryDecode("0|1,2,3|0|allCaveSpawns|amount_pale=2,amount_male=0,range=5", out f));
            Assert.Equal(want, f.MoreThan(name, now));
        }

        // T-2284: which live spawner is a captured family's own.
        private static FamilyRecord Fam(float x, string settings)
        {
            FamilyRecord f;
            Assert.True(FamilyRecord.TryDecode("0|" + x + ",0,0|0|allCaveSpawns|" + settings, out f));
            return f;
        }

        private const string Skinny = "amount_skinny_pale=1,amount_pale=0,pale=True", Pale = "amount_skinny_pale=0,amount_pale=2,pale=True";

        [Fact]
        public void TheSpawnerBesideADestroyedOneIsLeftToItsOwnFamily()
        {
            FamilyRecord skinny = Fam(0f, Skinny), pale = Fam(1.9f, Pale);
            FamilyRecord[] live = { Fam(1.9f, Pale.Replace("amount_pale=2", "amount_pale=1")) };
            Assert.Equal(-1, skinny.Pick(live, new[] { pale }));
            Assert.Equal(0, pale.Pick(live, new[] { skinny }));
            Assert.Equal(0, pale.Pick(live, new FamilyRecord[0]));
        }

        [Fact]
        public void WithBothThereEachGetsItsOwn()
        {
            FamilyRecord skinny = Fam(0f, Skinny), pale = Fam(1.9f, Pale);
            FamilyRecord[] live = { Fam(1.9f, Pale), Fam(0f, Skinny) };
            Assert.Equal(1, skinny.Pick(live, new[] { pale }));
            Assert.Equal(0, pale.Pick(live, new[] { skinny }));
            Assert.Equal(0, pale.Pick(new[] { live[0], null }, new FamilyRecord[0]));
        }

        [Fact]
        public void WithOneToSpareAnotherKindStandsIn()
        {
            FamilyRecord skinny = Fam(0f, Skinny), pale = Fam(1.9f, Pale);
            FamilyRecord[] live = { Fam(1.9f, Pale), Fam(0f, Pale) };   // the game drew another kind for the skinny one's
            Assert.Equal(1, skinny.Pick(live, new[] { pale }));
            Assert.Equal(0, pale.Pick(new[] { live[0], null }, new FamilyRecord[0]));
        }

        [Fact]
        public void AtOnePlaceTheSettingsTell()
        {
            FamilyRecord skinny = Fam(0f, Skinny), pale = Fam(0f, Pale);
            Assert.Equal(-1, skinny.Pick(new[] { Fam(0f, Pale) }, new[] { pale }));
            FamilyRecord[] live = { Fam(0f, Pale), Fam(0f, Pale) };     // one to spare: its members stand in
            Assert.Equal(0, skinny.Pick(live, new[] { pale }));
            Assert.Equal(-1, skinny.Pick(live, new[] { pale, pale }));  // two families, two spawners: none
        }

        [Theory]
        [InlineData("amount_pale=1", "amount_pale=2")]
        [InlineData("amount_skinny=1,amount_baby=3", "amount_pale=1,amount_baby=3")]
        public void ANeighbourWithAKindInCommonKeepsItsSpawnerToo(string dead, string alive)
        {
            FamilyRecord gone = Fam(0f, dead), there = Fam(1.9f, alive);
            FamilyRecord[] live = { Fam(1.9f, alive) };
            Assert.Equal(-1, gone.Pick(live, new[] { there }));
            Assert.Equal(0, there.Pick(live, new[] { gone }));
        }

        [Fact]
        public void AThirdFamilysSpawnerIsNotOneToSpare()
        {
            FamilyRecord dead = Fam(0f, Skinny), second = Fam(1.5f, Pale), third = Fam(3.3f, Pale);
            FamilyRecord[] live = { Fam(1.5f, Pale), Fam(3.3f, Pale) };
            Assert.Equal(-1, dead.Pick(live, new[] { second, third }));
            Assert.Equal(0, second.Pick(live, new[] { dead, third }));
            Assert.Equal(1, third.Pick(live, new[] { dead, second }));
            Assert.Equal(0, second.Pick(live, new[] { third, dead }));
            FamilyRecord[] more = { live[0], live[1], Fam(1.5f, Pale) };   // nobody's: now there is one
            Assert.NotEqual(-1, dead.Pick(more, new[] { second, third }));
        }

        [Fact]
        public void ADeadNeighbourDoesNotTakeWhatIsItsOwn()
        {
            FamilyRecord own = Fam(0f, Skinny), dead = Fam(1.5f, Pale);
            FamilyRecord[] live = { Fam(0f, Skinny) };
            Assert.Equal(0, own.Pick(live, new[] { dead }));
            Assert.Equal(-1, dead.Pick(live, new[] { own }));
        }

        [Fact]
        public void ASpawnerOfOtherKindsWillDoWhenNobodyElseClaimsIt()
        {
            FamilyRecord skinny = Fam(0f, Skinny);
            Assert.Equal(0, skinny.Pick(new[] { Fam(0f, Pale) }, new FamilyRecord[0]));
            Assert.Equal(0, skinny.Pick(new[] { Fam(0f, Pale) }, new[] { Fam(40f, Pale) }));   // its like is elsewhere
            Assert.Equal(-1, skinny.Pick(new[] { Fam(2.1f, Skinny) }, new FamilyRecord[0]));   // not at its place
        }

        [Fact]
        public void ASettingIsReadByItsName()
        {
            FamilyRecord f;
            Assert.True(FamilyRecord.TryDecode("0|1,2,3|0|allCaveSpawns|amount_pale=2,leader=True", out f));
            Assert.Equal("2", f.Setting("amount_pale"));
            Assert.Null(f.Setting("amount"));
        }

        [Fact]
        public void WholeFamiliesKeepTheirMembersTogether()
        {
            // Captured: family 0 = two males, family 1 = male + female.
            List<EnemyRecord> cap = new List<EnemyRecord> { Cap(0, "m"), Cap(1, "m"), Cap(0, "m"), Cap(1, "f") };
            // Live: family 7 = male + female, family 9 = two males.
            List<EnemyRecord.Live> live = new List<EnemyRecord.Live> { L(9, "m"), L(7, "f"), L(9, "m"), L(7, "m") };

            int whole;
            int[] m = EnemyRecord.Match(cap, live, out whole);
            Assert.Equal(2, whole);
            Assert.Equal(9, live[m[0]].Family);
            Assert.Equal(9, live[m[2]].Family);
            Assert.Equal(7, live[m[1]].Family);
            Assert.Equal("m", live[m[1]].Type);
            Assert.Equal(1, m[3]);
            Assert.NotEqual(m[0], m[2]);
        }

        [Fact]
        public void LeftoversMatchByTypeAndNeverReuse()
        {
            // No live family has the captured make-up; take by type.
            List<EnemyRecord> cap = new List<EnemyRecord> { Cap(0, "m"), Cap(0, "f"), Cap(0, "pale") };
            List<EnemyRecord.Live> live = new List<EnemyRecord.Live> { L(1, "m"), L(2, "f"), L(2, "m") };

            int whole;
            int[] m = EnemyRecord.Match(cap, live, out whole);
            Assert.Equal(0, whole);
            Assert.Equal(0, m[0]);
            Assert.Equal(1, m[1]);
            Assert.Equal(-1, m[2]);
        }

        [Fact]
        public void LiveFamiliesMatchedWholeAreNotRaidedForLeftovers()
        {
            List<EnemyRecord> cap = new List<EnemyRecord> { Cap(0, "m"), Cap(1, "m") };
            List<EnemyRecord.Live> live = new List<EnemyRecord.Live> { L(5, "m") };

            int whole;
            int[] m = EnemyRecord.Match(cap, live, out whole);
            Assert.Equal(1, whole);
            Assert.Equal(0, m[0]);
            Assert.Equal(-1, m[1]);
        }

        [Theory]
        [InlineData("allCaveSpawns", true)]
        [InlineData("allPaleSpawns+allCaveSpawns", true)]
        [InlineData("allSkinnySpawns", false)]
        [InlineData("", false)]
        public void AFamilyIsACavesByItsList(string list, bool cave)
        {
            FamilyRecord f = new FamilyRecord();
            f.List = list;
            Assert.Equal(cave, f.InCave);
        }
    }
}
