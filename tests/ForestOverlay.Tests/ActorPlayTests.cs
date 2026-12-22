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
        public void ALook_IsTakenApart()
        {
            ActorLookParts p = ActorLookParts.Parse("1.03;5a;EnemySkin_MaleSkinny,Club (Instance);0,100,37");
            Assert.NotNull(p);
            Assert.Equal(1.03f, p.Scale, 3);
            // '5' = renderers 0 and 2, 'a' = 5 and 7.
            Assert.Equal(new[] { true, false, true, false, false, true, false, true }, p.Shown);
            Assert.Equal(new[] { "EnemySkin_MaleSkinny", "Club" }, p.Materials);
            Assert.Equal(new[] { 0f, 100f, 37f }, p.Weights);
            Assert.True(p.AnyShown);
        }

        [Theory]
        [InlineData("")]
        [InlineData("1.00")]
        [InlineData("abc;5a;;")]
        [InlineData("1.00;5g;;")]
        [InlineData("0.00;5a;;")]
        [InlineData("NaN;5a;;")]
        public void ABrokenLook_IsNoLook(string look)
        {
            Assert.Null(ActorLookParts.Parse(look));
        }

        [Fact]
        public void ALook_WithNoMaterialsOrShapes_StillReads_AndAHugeOneIsCapped()
        {
            ActorLookParts p = ActorLookParts.Parse("1.25;0f");
            Assert.NotNull(p);
            Assert.Empty(p.Materials);
            Assert.Empty(p.Weights);
            ActorLookParts big = ActorLookParts.Parse("1.00;" + new string('f', 5000) + ";;" + string.Join(",", new string[1000]).Replace(",", "5,") + "5");
            Assert.Equal(ActorLookParts.MaxRenderers, big.Shown.Length);
            Assert.Equal(ActorLookParts.MaxWeights, big.Weights.Length);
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

        [Fact]
        public void ARenderer_KeepsItsMaterial_OrTakesTheRecordedOneNamedLikeIt()
        {
            string[] recorded = { "EnemySkin_MaleSkinny", "Club" };
            string[] onCopy = { "EnemySkin_Male", "Club", "Hair" };
            Assert.Null(ActorPlay.MaterialFor("Club", recorded, onCopy));                       // recorded: kept
            Assert.Null(ActorPlay.MaterialFor("Club (Instance)", recorded, onCopy));
            Assert.Equal("EnemySkin_MaleSkinny", ActorPlay.MaterialFor("EnemySkin_Male", recorded, onCopy));
            Assert.Null(ActorPlay.MaterialFor("Hair", recorded, onCopy));                       // nothing named like it
            Assert.Null(ActorPlay.MaterialFor("", recorded, onCopy));
            Assert.Null(ActorPlay.MaterialFor("EnemySkin_Male", null, onCopy));
            // A recorded name another renderer of the copy already wears is not handed out.
            Assert.Null(ActorPlay.MaterialFor("EnemySkin_Male", new[] { "EnemySkin_MaleB" }, new[] { "EnemySkin_Male", "EnemySkin_MaleB" }));
        }
    }
}
