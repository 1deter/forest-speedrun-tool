using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ActorPlayTests
    {
        private static ActorTrack Track(string kind, float from, float gone)
        {
            ActorTrack t = new ActorTrack();
            t.Kind = kind;
            t.From = from;
            if (gone >= 0f)
            {
                ActorMark m;
                m.T = gone;
                m.What = ActorMark.Gone;
                m.Value = 0;
                t.Marks.Add(m);
            }
            return t;
        }

        [Fact]
        public void ALookKeepsTheBlockAndItsDamage()
        {
            // clean (a block, white, damage 0), wounded, a block with neither, no block.
            ActorLookParts p = ActorLookParts.Parse("2;1;skin=EnemySkin_Male2@ffffff,arm=EnemySkin_Male2@ffffff@ff808000,hair=Hair@,club=Club;");
            Assert.NotNull(p);
            Assert.True(p.Blocked[0]); Assert.True(p.Tinted[0]);
            Assert.Equal(0f, p.Damage[0]); Assert.Equal(0f, p.Damage[2]);
            Assert.True(p.Blocked[1]); Assert.True(p.Tinted[1]);
            Assert.Equal(1f, p.Damage[4]);
            Assert.True(System.Math.Abs(p.Damage[5] - 0.5f) < 0.01f);
            Assert.Equal(0f, p.Damage[7]);
            Assert.True(p.Blocked[2]); Assert.False(p.Tinted[2]);
            Assert.Equal("Hair", p.Materials[2]);
            Assert.False(p.Blocked[3]); Assert.False(p.Tinted[3]);
            Assert.Equal("EnemySkin_Male2", p.Materials[1]);
        }

        [Fact]
        public void DamageWithoutATintAndABadDamagePart()
        {
            ActorLookParts p = ActorLookParts.Parse("2;1;skin=Skin@@00ff0000,arm=Skin@ffffff@xyz;");
            Assert.NotNull(p);
            Assert.True(p.Blocked[0]); Assert.False(p.Tinted[0]);
            Assert.Equal(1f, p.Damage[1]);
            Assert.True(p.Blocked[1]); Assert.True(p.Tinted[1]);
            Assert.Equal(0f, p.Damage[4]);
        }

        [Fact]
        public void ALook_IsTakenApart()
        {
            ActorLookParts p = ActorLookParts.Parse("2;1.03;char_male_mesh=EnemySkin_MalePale@9cbacf,club=Club,Sphere#1=;0:0,100,37");
            Assert.NotNull(p);
            Assert.Equal(1.03f, p.Scale, 3);
            Assert.Equal(new[] { "char_male_mesh", "club", "Sphere#1" }, p.Renderers);
            Assert.Equal(new[] { "EnemySkin_MalePale", "Club", "" }, p.Materials);
            Assert.Equal(new[] { true, false, false }, p.Tinted);
            Assert.Equal(0x9c / 255f, p.R[0], 4);
            Assert.Equal(0xba / 255f, p.G[0], 4);
            Assert.Equal(0xcf / 255f, p.B[0], 4);
            Assert.Equal(0, p.Shaped);
            Assert.Equal(new[] { 0f, 100f, 37f }, p.Weights);
            Assert.True(p.AnyShown);
        }

        [Theory]
        [InlineData("")]
        [InlineData("2;1.00")]
        [InlineData("2;1.00;")]
        [InlineData("2;abc;a=b;")]
        [InlineData("2;0.00;a=b;")]
        [InlineData("2;NaN;a=b;")]
        [InlineData("2;1.00;nomaterialsign;")]
        [InlineData("1.03;5a;EnemySkin_MaleSkinny,Club;0,100,37")]   // the first, numbered format: never released
        public void ABrokenLook_IsNoLook(string look)
        {
            Assert.Null(ActorLookParts.Parse(look));
        }

        [Fact]
        public void ALook_WithNoShapes_StillReads_ABadTintIsNoTint_AndAHugeOneIsCapped()
        {
            ActorLookParts p = ActorLookParts.Parse("2;1.25;body=Skin@zzzzzz;");
            Assert.NotNull(p);
            Assert.Equal("Skin", p.Materials[0]);
            Assert.False(p.Tinted[0]);
            Assert.Equal(-1, p.Shaped);
            Assert.Empty(p.Weights);
            // Weights for an entry that is not there are dropped.
            Assert.Equal(-1, ActorLookParts.Parse("2;1.00;body=Skin;7:1,2,3").Shaped);

            System.Text.StringBuilder many = new System.Text.StringBuilder("2;1.00;");
            for (int i = 0; i < 500; i++) many.Append(i > 0 ? "," : "").Append("r").Append(i).Append("=m");
            many.Append(";0:");
            for (int i = 0; i < 1000; i++) many.Append(i > 0 ? "," : "").Append('5');
            ActorLookParts big = ActorLookParts.Parse(many.ToString());
            Assert.Equal(ActorLookParts.MaxShown, big.Renderers.Length);
            Assert.Equal(ActorLookParts.MaxWeights, big.Weights.Length);
        }

        [Fact]
        public void RendererKeys_NumberOnlyTheirOwnName_SoAMissingOneShiftsNothingElse()
        {
            string[] prefab = ActorSet.RendererKeys(new[] { "body", "Sphere", "Sphere", "mask", "hair (Instance)", "a|b;c,d=e@f#g:h" });
            Assert.Equal(new[] { "body", "Sphere", "Sphere#1", "mask", "hair", "a b c d e f g h" }, prefab);
            // The live body lacks one Sphere: the mask and the hair keep their keys.
            string[] live = ActorSet.RendererKeys(new[] { "body", "Sphere", "mask", "hair" });
            Assert.Equal(new[] { "body", "Sphere", "mask", "hair" }, live);
            Assert.Equal("", ActorSet.CleanName(null));
        }

        [Fact]
        public void AKind_GetsAsManyCopiesAsWereOnAtOnce()
        {
            List<ActorTrack> a = new List<ActorTrack>
            {
                Track("mutant_male", 0f, 10f),
                Track("mutant_male", 5f, 20f),
                Track("mutant_male", 10f, 30f),    // the first left as this one came: 2 at once, not 3
                Track("mutant_female", 1f, -1f),   // never left
                Track("mutant_female", 100f, 110f),
                Track("boss:girlMutant", 50f, 60f),
            };
            List<string> kinds = new List<string>();
            List<int> most = new List<int>();
            ActorPlay.Kinds(a, kinds, most);
            Assert.Equal(new[] { "mutant_male", "mutant_female", "boss:girlMutant" }, kinds);
            Assert.Equal(new[] { 2, 2, 1 }, most);
        }

        [Fact]
        public void KindsOfAVeryLongRun_AreCountedAsEachAgainstEach()
        {
            System.Random r = new System.Random(4);
            List<ActorTrack> a = new List<ActorTrack>();
            for (int i = 0; i < 300; i++)
            {
                float from = r.Next(0, 200);                                      // many at the same moment
                a.Add(Track(i % 3 == 0 ? "mutant_male" : "mutant_female", from, from + r.Next(0, 9)));
            }
            List<string> kinds = new List<string>();
            List<int> most = new List<int>();
            ActorPlay.Kinds(a, kinds, most);
            for (int k = 0; k < kinds.Count; k++)
            {
                int want = 0;
                foreach (ActorTrack x in a)
                    want = System.Math.Max(want, a.FindAll(delegate(ActorTrack o) { return o.Kind == kinds[k] && o.From <= x.From && x.From < o.GoneAt; }).Count);
                Assert.Equal(System.Math.Min(want, ActorPlay.MaxCopiesPerKind), most[k]);
            }
        }

        [Fact]
        public void OnlyARunWithEnemies_HidesTheLiveOnes()
        {
            List<ActorTrack> a = new List<ActorTrack>();
            Assert.False(ActorPlay.HasEnemies(null));
            Assert.False(ActorPlay.HasEnemies(a));
            a.Add(Track(ActorTrack.AnimalPrefix + "deerGo", 0f, 100f));
            Assert.False(ActorPlay.HasEnemies(a));
            Assert.True(ActorPlay.HasAnimals(a));
            a.Add(Track("mutant_male", 0f, 100f));
            Assert.True(ActorPlay.HasEnemies(a));
            Assert.True(ActorPlay.HasAnimals(a));
            a.RemoveAt(0);
            Assert.False(ActorPlay.HasAnimals(a));
            Assert.False(ActorPlay.HasAnimals(null));
        }

        [Fact]
        public void CopiesOfAKind_AreCapped()
        {
            List<ActorTrack> a = new List<ActorTrack>();
            for (int i = 0; i < 40; i++) a.Add(Track("mutant_male", i * 0.1f, 100f));
            List<string> kinds = new List<string>();
            List<int> most = new List<int>();
            ActorPlay.Kinds(a, kinds, most);
            Assert.Equal(ActorPlay.MaxCopiesPerKind, most[0]);
        }

        [Fact]
        public void TheNearestShown_ArePicked_NearestFirst()
        {
            float[] dist = { 9f, 1f, 4f, 0.5f, 16f, 2f };
            bool[] shown = { true, true, true, false, true, true };
            int[] picked = new int[3];
            int n = ActorPlay.Nearest(dist, shown, 6, picked, 3);
            Assert.Equal(3, n);
            Assert.Equal(new[] { 1, 5, 2 }, picked);
            Assert.Equal(2, ActorPlay.Nearest(dist, new[] { false, false, true, false, true, false }, 6, picked, 3));
            Assert.Equal(2, picked[0]);
            Assert.Equal(4, picked[1]);
            Assert.Equal(0, ActorPlay.Nearest(dist, new bool[6], 6, picked, 3));
        }

        [Fact]
        public void BreaksDue_AreThoseAtOrBeforeTheTime()
        {
            List<WorldBreak> b = new List<WorldBreak>();
            foreach (float t in new[] { 2f, 5f, 5f, 9f })
            {
                WorldBreak w = new WorldBreak();
                w.T = t;
                w.Kind = WorldBreak.Panel;
                b.Add(w);
            }
            Assert.Equal(0, ActorPlay.BreaksUpTo(b, 1.9f));
            Assert.Equal(1, ActorPlay.BreaksUpTo(b, 2f));
            Assert.Equal(3, ActorPlay.BreaksUpTo(b, 5f));
            Assert.Equal(4, ActorPlay.BreaksUpTo(b, 100f));
            Assert.Equal(0, ActorPlay.BreaksUpTo(new List<WorldBreak>(), 5f));
        }
    }
}
