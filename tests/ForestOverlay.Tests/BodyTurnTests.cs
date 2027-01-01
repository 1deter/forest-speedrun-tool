using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Which way captured cannibals faced (T-2278), in a file an older
    // version still reads the cannibals from.
    // ------------------------------------------------------------------
    public class BodyTurnTests
    {
        private const string Awake = "0:mutant_male/0/L@1,2,3/0/130";
        private const string Asleep = Awake + "/s";
        private const string Posed = Asleep + "/262.5/1/77,0.25";

        [Theory]
        [InlineData(200f, 0f, -160f)]
        [InlineData(10f, 350f, 20f)]
        [InlineData(350f, 10f, -20f)]
        [InlineData(90f, 90f, 0f)]
        [InlineData(float.NaN, 0f, 0f)]
        public void DegreesFromTheRoot(float body, float root, float want)
        {
            Assert.Equal(want, BodyTurn.Of(body, root), 3);
        }

        [Theory]
        [InlineData(Awake, false)]
        [InlineData(Asleep, true)]
        public void AnEntryCarriesItsTurn(string plain, bool asleep)
        {
            EnemyRecord r;
            Assert.True(EnemyRecord.TryDecode(plain + "/b-69.9", out r));
            Assert.Equal(-69.9f, r.Turn.Value, 3);
            Assert.Equal(asleep, r.Asleep);
            Assert.Equal(130, r.Health);
            Assert.Equal(plain + "/b-69.9", r.Encode());
            Assert.True(EnemyRecord.TryDecode(plain, out r));
            Assert.Null(r.Turn);
            Assert.True(EnemyRecord.TryDecode(plain + "/bad", out r));   // costs the turn only
            Assert.Null(r.Turn);
        }

        [Fact]
        public void AKindThatLooksLikeATurnIsLeftAlone()
        {
            EnemyRecord r;
            Assert.True(EnemyRecord.TryDecode("0:a/b5@1,2,3/0/91", out r));
            Assert.Equal("a/b5", r.Type);
            Assert.Null(r.Turn);
            float? turn;
            Assert.Equal("0:a/b5", BodyTurn.Cut("0:a/b5", out turn));
            Assert.Null(turn);
        }

        [Fact]
        public void TheFileKeepsTurnsOnALineOfTheirOwn()
        {
            SavestateFile s = new SavestateFile();
            s.Data = "AAAA";
            s.Enemies = new List<string> { Awake + "/b0", Posed, Asleep + "/b12.5", Awake };
            string text = s.Write();
            Assert.Contains("enemies = " + Awake + ";" + Asleep + ";" + Asleep + ";" + Awake + "\n", text);
            Assert.Contains("sleepers = 1=262.5/1/77,0.25\n", text);
            Assert.Contains("turns = 0=0;2=12.5\n", text);
            string error;
            Assert.Equal(s.Enemies, SavestateFile.Parse(text, out error).Enemies);
            Assert.Null(error);

            s.Enemies = new List<string> { Awake };
            Assert.DoesNotContain("turns", s.Write());
        }

        [Fact]
        public void WhatDoesNotReadIsLeftOut()
        {
            List<string> e = new List<string> { Awake, Awake + "/b5" };
            BodyTurn.Together(e, "7=1;0=x;nothing;-1=3;1=9");
            Assert.Equal(new[] { Awake, Awake + "/b5" }, e);
            BodyTurn.Together(null, "0=1");
        }
    }
}
