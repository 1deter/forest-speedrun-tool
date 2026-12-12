using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The names an event can have (T-0536): a category's end is checked
    // against them, so a typed name nothing fires is refused.
    // ------------------------------------------------------------------
    public class EventNamesTests
    {
        [Fact]
        public void EveryEndgameNameIsKnown()
        {
            foreach (string name in EndgameEvents.RouteOrder) Assert.True(EventNames.IsKnown(name), name);
            Assert.True(EventNames.IsKnown("end-button"));
            Assert.True(EventNames.IsKnown("keycard-door-210"));
            Assert.False(EventNames.IsKnown("keycard-door-gold"));
            Assert.False(EventNames.IsKnown("keycard-door-"));
        }

        [Fact]
        public void TheAutosplittersNames_CavesByTheGamesList_NumbersWhereTheGameGivesAnId()
        {
            foreach (string name in new[] { "cave-enter", "cave-exit", "passenger", "hold-interact", "first-input", "rope-grab", "rope-leave" })
                Assert.True(EventNames.IsKnown(name), name);
            foreach (string cave in EventNames.Caves)
            {
                Assert.True(EventNames.IsKnown("cave-enter-" + cave), cave);
                Assert.True(EventNames.IsKnown("cave-exit-" + cave), cave);
            }
            Assert.Equal(15, EventNames.Caves.Length);
            Assert.False(EventNames.IsKnown("cave-enter-cave11"));
            Assert.False(EventNames.IsKnown("cave-enter-"));

            Assert.True(EventNames.IsKnown("clothing-30"));      // the bathrobe
            Assert.False(EventNames.IsKnown("clothing"));        // only with an id
            Assert.False(EventNames.IsKnown("clothing-bathrobe"));

            Assert.True(EventNames.IsKnown("passenger-1"));
            Assert.True(EventNames.IsKnown("passenger-" + EventNames.Passengers));
            Assert.False(EventNames.IsKnown("passenger-0"));
            Assert.False(EventNames.IsKnown("passenger-" + (EventNames.Passengers + 1)));
        }

        [Fact]
        public void TheBusAndTheRides_EveryNameThePickerOffers()
        {
            foreach (string name in BusEvents.FightEvents()) Assert.True(EventNames.IsKnown(name), name);
            foreach (string name in BusEvents.RideEvents()) Assert.True(EventNames.IsKnown(name), name);
            foreach (string name in new[] { "built", "crafted", "used", "tree-cut", "slept", "story", "endgame-area-enter", "endgame-area-leave" })
                Assert.True(EventNames.IsKnown(name), name);
            Assert.True(EventNames.IsKnown("kill-shark"));
            Assert.False(EventNames.IsKnown("kill-dragon"));
            Assert.False(EventNames.IsKnown("kill"));
            Assert.True(EventNames.IsKnown("cliff-climb-start"));
            Assert.False(EventNames.IsKnown("raft-start"));

            // The game's own names made readable: any, in BusEvents.Slug's shape.
            Assert.True(EventNames.IsKnown(BusEvents.Specific(BusEvents.Built, "LogCabinMed")));
            Assert.True(EventNames.IsKnown(BusEvents.ItemEvent(BusEvents.Crafted, 29, "BombTimed")));
            Assert.True(EventNames.IsKnown(BusEvents.ItemEvent(BusEvents.Used, 77, null)));   // a number when the name is not known
            Assert.True(EventNames.IsKnown("story-found-climbing-wall"));
            Assert.False(EventNames.IsKnown("built-"));
            Assert.False(EventNames.IsKnown("built--cabin"));
            Assert.False(EventNames.IsKnown("crafted-bomb-"));
        }

        [Theory]
        [InlineData("end-buton")]        // a typo
        [InlineData("endbutton")]
        [InlineData("End-Button")]       // names are lower case
        [InlineData("manual")]           // trigger kinds are not events
        [InlineData("zone")]
        [InlineData("item")]
        [InlineData("event")]
        [InlineData("autosplit")]        // a LiveSplit import's stand-in
        [InlineData("shark-ragdoll")]    // not recorded (yet)
        [InlineData("game-end-now")]
        [InlineData("")]
        [InlineData(null)]
        public void AnythingElseIsNotAnEvent(string name)
        {
            Assert.False(EventNames.IsKnown(name));
        }
    }
}
