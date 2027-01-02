using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class FireFoodTests
    {
        private static FireFood.Piece At(float x, string name = "MeatCook", char state = FireFood.Raw)
        {
            return new FireFood.Piece { Place = new Vector3(x, 76.25f, -4.5f), Turn = new Vector3(0f, 120.5f, 0f), Decay = 2, State = state, Age = 2.625f, Calls = 3, Name = name };
        }

        [Fact]
        public void ALineComesBackAsItWasAndIgnoresCulture()
        {
            var old = System.Threading.Thread.CurrentThread.CurrentCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            try
            {
                string line = FireFood.Write(new List<FireFood.Piece> { At(431.125f), At(2f, "Rabbit Cook", FireFood.Burnt) });
                List<FireFood.Piece> back = FireFood.Parse(line);
                Assert.Equal(2, back.Count);
                Assert.Equal(431.125f, back[0].Place.x);
                Assert.Equal(120.5f, back[0].Turn.y);
                Assert.Equal(2, back[0].Decay);
                Assert.Equal(FireFood.Raw, back[0].State);
                Assert.Equal(2.625f, back[0].Age);
                Assert.Equal(FireFood.CookedToCome | FireFood.BurntToCome, back[0].Calls);
                Assert.Equal("Rabbit Cook", back[1].Name);
                Assert.Equal(FireFood.Burnt, back[1].State);
            }
            finally { System.Threading.Thread.CurrentThread.CurrentCulture = old; }
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("nonsense;1,2|3")]
        [InlineData("1,2,3|0,0,0|0|x|1|3|Meat")]
        [InlineData("1,2,3|0,0,0|0|r|NaN|3|Meat")]
        [InlineData("1,2,3|0,0,0|0|r|-1|3|Meat")]
        [InlineData("1,2,3|0,0,0|0|r|1|3|")]
        [InlineData("1,2,3|0,0,0|0|r|1|z|Meat")]
        public void WhatCannotBeReadIsLeftOut(string line) { Assert.Empty(FireFood.Parse(line)); }

        [Fact]
        public void ANameThatWouldBreakTheLineIsLeftOut()
        {
            Assert.Equal("", FireFood.Write(new List<FireFood.Piece> { At(1f, "a;b"), At(1f, "a|b"), At(1f, "") }));
        }

        [Fact]
        public void APieceIsToldByNameAndPlaceTheNearestFirst()
        {
            List<FireFood.Piece> wanted = new List<FireFood.Piece> { At(1f), At(1.04f), At(5f) };
            List<FireFood.Piece> live = new List<FireFood.Piece> { At(1.041f), At(1.001f), At(5f, "FishCook"), At(5.2f) };
            Assert.Equal(new[] { 1, 0, -1 }, FireFood.Match(wanted, live));
            Assert.Empty(FireFood.Match(new List<FireFood.Piece>(), live));
            Assert.Equal(new[] { 0, -1 }, FireFood.Match(new List<FireFood.Piece> { At(1f), At(1f) }, new List<FireFood.Piece> { At(1f) }));
        }

        [Fact]
        public void FoodOnlyGoesOnFromRawToBurnt()
        {
            Assert.True(FireFood.CanBecome(FireFood.Raw, FireFood.Raw));
            Assert.True(FireFood.CanBecome(FireFood.Raw, FireFood.Burnt));
            Assert.True(FireFood.CanBecome(FireFood.Cooked, FireFood.Burnt));
            Assert.False(FireFood.CanBecome(FireFood.Cooked, FireFood.Raw));
            Assert.False(FireFood.CanBecome(FireFood.Burnt, FireFood.Cooked));
            Assert.True(FireFood.CanBecome(FireFood.Raw, FireFood.Stopped));
            Assert.True(FireFood.CanBecome(FireFood.Stopped, FireFood.Stopped));
            Assert.False(FireFood.CanBecome(FireFood.Stopped, FireFood.Raw));
            Assert.False(FireFood.CanBecome(FireFood.Stopped, FireFood.Cooked));
            Assert.Equal(FireFood.Stopped, FireFood.Parse(FireFood.Write(new List<FireFood.Piece> { At(1f, "Meat", FireFood.Stopped) }))[0].State);
        }

        [Fact]
        public void ACallHasWhatItHadLeftAndNeverNothing()
        {
            Assert.Equal(22.5f, FireFood.Left(25f, 2.5f), 3);
            Assert.Equal(0.01f, FireFood.Left(25f, 30f), 3);
        }

        [Fact]
        public void TheNoteSaysNothingWhenThereWasNothing()
        {
            Assert.Equal("", FireFood.Describe(0, 0, 0, 0));
            Assert.Equal("food on fires: 1 as old as at the capture, 2 put on anew, 1 taken off", FireFood.Describe(1, 2, 1, 0));
            Assert.EndsWith("1 not put back (no such fire or food here)", FireFood.Describe(0, 0, 0, 1));
        }

        // T-2860: a pot has its two times behind the name; food beside it reads as before.
        [Fact]
        public void APotKeepsWhenItIsDone()
        {
            FireFood.Piece pot = At(3f, "Cooking_WaterPot");
            pot.Pot = true;
            pot.Age = 11.5f;
            pot.CookFor = 30f;
            pot.BurnFor = 600f;
            string line = FireFood.Write(new List<FireFood.Piece> { At(1f), pot });
            Assert.EndsWith("|Cooking_WaterPot|30|600", line);
            List<FireFood.Piece> back = FireFood.Parse(line), pots = FireFood.TakePots(back);
            Assert.Equal("MeatCook", Assert.Single(back).Name);
            Assert.False(back[0].Pot);
            FireFood.Piece one = Assert.Single(pots);
            Assert.True(one.Pot);
            Assert.Equal(18.5f, FireFood.Left(one.CookFor, one.Age), 3);
            Assert.Equal(588.5f, FireFood.Left(one.BurnFor, one.Age), 3);
        }

        [Theory]
        [InlineData("1,2,3|0,0,0|0|r|1|3|Pot|30")]
        [InlineData("1,2,3|0,0,0|0|r|1|3|Pot|30|x")]
        [InlineData("1,2,3|0,0,0|0|r|1|3|Pot|0|600")]
        public void APotWithoutItsTimesIsLeftOut(string line) { Assert.Empty(FireFood.Parse(line)); }

        [Fact]
        public void TheLogSaysWhatBecameOfThePots()
        {
            Assert.Equal("pots: 1 as long on the fire as at the capture", FireFood.DescribePots(1, 0, 0));
            Assert.Equal("pots: 0 as long on the fire as at the capture, 2 further on already and left, 1 not there", FireFood.DescribePots(0, 2, 1));
        }

        // The load cooks at 25 or 30 s and burns at 60 or 600 s, by its own count.
        [Theory]
        [InlineData('r', 45f, 0f)]
        [InlineData('c', 12f, 31f)]
        [InlineData('c', 40f, 31f)]
        [InlineData('c', 300f, 31f)]
        [InlineData('b', 70f, 600f)]
        [InlineData('b', 900f, 900f)]
        public void ASavedPotTimeChangesNoLook(char state, float age, float want) { Assert.Equal(want, FireFood.SavedPotTime(state, age)); }

        // T-2888: food on a rack is told apart, and only what the game can't take back is made anew.
        [Fact]
        public void FoodOnARackIsToldApart()
        {
            FireFood.Piece hung = At(3f, "Dry_GenericMeat");
            hung.RackId = "a1-b2";
            hung.Age = 412.5f;
            string line = FireFood.Write(new List<FireFood.Piece> { At(1f), hung });
            Assert.EndsWith("|Dry_GenericMeat|rack:a1-b2", line);
            List<FireFood.Piece> back = FireFood.Parse(line), racks = FireFood.TakeRacks(back);
            Assert.Equal("MeatCook", Assert.Single(back).Name);
            Assert.False(back[0].Rack);
            FireFood.Piece one = Assert.Single(racks);
            Assert.Equal("a1-b2", one.RackId);
            Assert.False(one.Pot);
            Assert.Equal(412.5f, one.Age);
            Assert.Empty(FireFood.Parse("1,2,3|0,0,0|0|r|1|3|Meat|shelf"));
            Assert.Empty(FireFood.Parse("1,2,3|0,0,0|0|r|1|3|Meat|rack:"));
        }

        private static FireFood.Piece Hung(string id, float x, char state = FireFood.Raw)
        {
            FireFood.Piece p = At(x, "Dry_Cod", state);
            p.RackId = id;
            return p;
        }

        [Fact]
        public void OnlyWhatDriedSinceIsMadeAnew()
        {
            // By its id, wherever it is now: "a" rode off on a raft; what hangs in the place of "d" is another.
            var was = new List<FireFood.Piece> { Hung("a", 1f), Hung("b", 2f), Hung("c", 3f, FireFood.Cooked), Hung("d", 4f) };
            var now = new List<FireFood.Piece> { Hung("c", 3f, FireFood.Cooked), Hung("b", 2f), Hung("a", 90f, FireFood.Cooked), Hung("e", 4f, FireFood.Burnt) };
            Assert.Equal(new[] { 2, 1, 0, -1 }, FireFood.MatchRacks(was, now));
            Assert.Equal(new List<int> { 2 }, FireFood.FurtherOn(was, now));
        }

        [Fact]
        public void TheLogSaysWhatBecameOfTheRacks()
        {
            Assert.Equal("food on racks: 2 as old as at the capture", FireFood.DescribeRacks(2, 0, 0));
            Assert.Equal("food on racks: 0 as old as at the capture, 1 further on already and left, 3 not there", FireFood.DescribeRacks(0, 1, 3));
        }
    }
}
