using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The watcher's own things over a replay that loads a start (T-2510, T-2511).
    public class OwnGameTests
    {
        private enum Kind { None, Some }

#pragma warning disable 0649, 0169, 0414
        private sealed class Inner
        {
            public float Current;
            private bool _on;
            public Inner Deeper;
            public List<int> Days = new List<int>();
            public Inner(float c, bool on) { Current = c; _on = on; }
            public bool On { get { return _on; } }
        }

        private sealed class Stats
        {
            public float Battery;
            private int _count;
            public Kind Mode;
            public string Name;
            public Inner Fuel;
            public int[] Array = { 1, 2 };
            public float NotAsked;
            public int CountOf { get { return _count; } set { _count = value; } }
        }
#pragma warning restore 0649, 0169, 0414

        private static readonly string[] Names = { "Battery", "_count", "Mode", "Name", "Fuel", "Array", "Nowhere" };

        [Fact]
        public void TheNamedFieldsComeBackAndTheRestStays()
        {
            Stats s = new Stats { Battery = 80f, CountOf = 3, Mode = Kind.Some, Name = "mine", Fuel = new Inner(5f, true), NotAsked = 1f };
            OwnValues own = new OwnValues();
            Assert.Equal("Nowhere", own.Take(s, Names));

            Inner fuel = s.Fuel;
            s.Battery = 10f; s.CountOf = 9; s.Mode = Kind.None; s.Name = null; s.NotAsked = 2f;
            s.Fuel.Current = 0f;
            Assert.Equal(5, own.Put(s));

            Assert.Equal(80f, s.Battery);
            Assert.Equal(3, s.CountOf);
            Assert.Equal(Kind.Some, s.Mode);
            Assert.Equal("mine", s.Name);
            Assert.Equal(2f, s.NotAsked);
            Assert.Same(fuel, s.Fuel);
            Assert.Equal(5f, s.Fuel.Current);
        }

        [Fact]
        public void AnObjectTheLoadReplacedGetsTheValues()
        {
            Stats s = new Stats { Fuel = new Inner(5f, true) };
            OwnValues own = new OwnValues();
            own.Take(s, Names);
            Inner loaded = new Inner(1f, false);
            s.Fuel = loaded;
            own.Put(s);
            Assert.Same(loaded, s.Fuel);
            Assert.Equal(5f, loaded.Current);
            Assert.True(loaded.On);

            s.Fuel = null;
            Assert.Equal(0, own.Put(s));
        }

        [Fact]
        public void NothingChangedWritesNothing()
        {
            Stats s = new Stats { Battery = 80f, Fuel = new Inner(5f, true) };
            OwnValues own = new OwnValues();
            own.Take(s, Names);
            Assert.Equal(0, own.Put(s));
            s.Array[0] = 7;   // arrays are not taken
            Assert.Equal(0, own.Put(s));
            Assert.Equal(7, s.Array[0]);
        }

        [Theory]
        [InlineData(2, true, false, 0)]    // two carried, the start's two up as well: all down, the suit goes on
        [InlineData(2, false, false, 2)]   // nothing to put on: only the start's extra ones
        [InlineData(0, false, false, 0)]
        [InlineData(0, true, false, 0)]
        [InlineData(40, true, true, 40)]   // stored in the inventory: not in the arms
        [InlineData(-1, false, false, -1)]
        public void LogsComeDownWhenSomethingIsPutOn(int kept, bool toEquip, bool stored, int to)
        {
            Assert.Equal(to, HandPlan.LogsBefore(kept, toEquip, stored));
        }

        [Theory]
        [InlineData(false, true, true, false, ReplayWorld.BeforeMove.GiveBack)]   // Go in a replay
        [InlineData(false, true, true, true, ReplayWorld.BeforeMove.GoOn)]        // a restart loads its own start
        [InlineData(false, true, false, false, ReplayWorld.BeforeMove.GoOn)]      // nothing kept: the single put-backs
        [InlineData(false, false, true, false, ReplayWorld.BeforeMove.GoOn)]      // no replay
        [InlineData(true, false, false, false, ReplayWorld.BeforeMove.Wait)]      // F7 right after ESC
        [InlineData(true, false, false, true, ReplayWorld.BeforeMove.Wait)]
        public void AMoveWaitsForTheOwnGame(bool giving, bool on, bool kept, bool loads, ReplayWorld.BeforeMove step)
        {
            Assert.Equal(step, ReplayWorld.MoveStep(giving, on, kept, loads));
        }

        [Theory]
        [InlineData(true, false, false, false, true)]
        [InlineData(false, false, false, false, false)]   // switched off
        [InlineData(true, true, false, false, false)]     // from the title: no game of theirs
        [InlineData(true, false, true, true, false)]      // a second replay: the first one's capture stays
        [InlineData(true, false, false, true, false)]     // refused for the first: never the start's as theirs
        public void OnlyTheirOwnGameIsKept(bool wanted, bool fromTitle, bool kept, bool startLoaded, bool captures)
        {
            Assert.Equal(captures, ReplayWorld.CapturesFirst(wanted, fromTitle, kept, startLoaded));
        }

        [Theory]
        [InlineData(6, 3, 3, 3)]    // a Quick load to the same axe: laid on twice, one set goes
        [InlineData(7, 2, 2, 5)]    // the replay's start had 5 on it, the player's own has 2
        [InlineData(5, 0, 0, 5)]    // the loaded axe has none
        [InlineData(3, 3, 3, 0)]    // a Full load: once only
        [InlineData(3, 0, 3, 0)]    // the game made none (its list is short): what is there stays
        [InlineData(3, 3, -1, 0)]   // not read
        public void OnlyTheLoadedPiecesStay(int children, int list, int count, int off)
        {
            Assert.Equal(off, HandPlan.OlderPieces(children, HandPlan.PiecesMade(list, count)));
        }
    }
}
