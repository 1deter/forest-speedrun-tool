using System;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The endgame's event names (Game/GameEvents fires them): the route
    // order the editor's picker lists, the labels, and end-button - the
    // run's end by the rules (T-0536).
    // ------------------------------------------------------------------
    public class EndgameEventsTests
    {
        [Fact]
        public void EndButton_SitsBeforeTheFlagsEndEventsInRouteOrder()
        {
            string[] order = EndgameEvents.RouteOrder;
            int button = Array.IndexOf(order, "end-button");
            Assert.True(button >= 0);
            Assert.Equal(Array.IndexOf(order, "red-elevator") + 1, button);
            Assert.Equal(button + 1, Array.IndexOf(order, "game-end"));
            Assert.True(button < Array.IndexOf(order, "end-crash"));
            Assert.True(button < Array.IndexOf(order, "end-shutdown"));
        }

        [Fact]
        public void RouteOrder_KeepsEveryEarlierName_EachOnce()
        {
            string[] before =
            {
                "vault-door", "timmy-pickup", "megan-transform", "megan-pickup", "megan-to-machine",
                "gold-door", "red-elevator", "game-end", "end-crash", "end-shutdown",
                "endgame-cutscene", "keycard-door", "timmy-goodbye", "raft-out-of-world",
            };
            string[] order = EndgameEvents.RouteOrder;
            Assert.Equal(before.Length + 1, order.Length);
            int last = -1;
            for (int i = 0; i < before.Length; i++)
            {
                int at = Array.IndexOf(order, before[i]);
                Assert.True(at > last, before[i]);   // there, and in the same order as before
                last = at;
            }
            Assert.Equal(order.Length, new System.Collections.Generic.HashSet<string>(order).Count);
        }

        [Fact]
        public void Labels()
        {
            Assert.Equal("End button pressed (either ending)", EndgameEvents.Label("end-button"));
            Assert.Equal("End button pressed (either ending)", EndgameEvents.Label("END-BUTTON"));
            Assert.Equal("Game end (either ending)", EndgameEvents.Label("game-end"));
            Assert.Equal("Gold keycard: red elevator", EndgameEvents.Label("red-elevator"));
            Assert.Equal("Any endgame cutscene (what the autosplitter used)", EndgameEvents.Label("endgame-cutscene"));
            Assert.Null(EndgameEvents.Label("timmy-pickup"));   // a hook's own label (Game/GameEvents)
            Assert.Null(EndgameEvents.Label("cave-enter"));
            Assert.Null(EndgameEvents.Label(null));
        }

        [Fact]
        public void EndingOf_NamesTheEndingAnEndRoutineStarts()
        {
            Assert.Equal("crash", EndgameEvents.EndingOf("end-crash"));
            Assert.Equal("shutdown", EndgameEvents.EndingOf("end-shutdown"));
            Assert.Null(EndgameEvents.EndingOf("game-end"));
            Assert.Null(EndgameEvents.EndingOf("megan-to-machine"));
            Assert.Null(EndgameEvents.EndingOf(null));
        }

        [Fact]
        public void TheAuditFilesEndButtonUnderProgress()
        {
            Assert.Equal("progress", RunAudit.Group("end-button"));
            Assert.Equal("End button pressed", RunAudit.Label("end-button"));
            Assert.True(RunAudit.InReport("end-button"));
        }
    }
}
