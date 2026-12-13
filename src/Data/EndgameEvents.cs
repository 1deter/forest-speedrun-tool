using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The endgame's event names, their order on the route and the labels
    // of the ones no hook carries (Game/GameEvents fires them; the hooks'
    // own labels sit with the game's method names there). Pure, so the
    // category format (RunCategory's `end = event end-button`), the audit
    // and the tests name them without the game.
    //
    // end-button (T-0536): the frame the end button's second press starts
    // either ending - the E prompt goes off in that frame, which is where
    // speedrun.com's rule ends the run ("Time ends when the "E" interact
    // disappears from the screen"). game-end / end-crash / end-shutdown
    // come later, on the cutscene flag (the autosplitter's moment): 1
    // frame to seconds after, by how long the animation takes to load on
    // that PC (tasks/notes/T-0536.md 2 B). An official run ends on
    // end-button; practice segments and LiveSplit comparisons keep the
    // flag's events and their times.
    //
    // Event names are stable ids used in segment and category files.
    // ------------------------------------------------------------------
    public static class EndgameEvents
    {
        public const string AnyCutscene = "endgame-cutscene";
        public const string GameEnd = "game-end";
        public const string KeycardDoor = "keycard-door";
        public const string RedElevator = "red-elevator";
        public const string EndButton = "end-button";
        /// The end button's name for each ending (T-0645): the specific name
        /// first, end-button its companion in the same frame - so 100% can
        /// ask for the plane's button alone, every other category for either.
        public const string EndButtonCrash = "end-button-crash";
        public const string EndButtonShutdown = "end-button-shutdown";
        /// The shark's ragdoll, 3.3 s after its kill (Shark%'s end, T-0645).
        public const string SharkRagdoll = "shark-ragdoll";
        public const string EndCrash = "end-crash";
        public const string EndShutdown = "end-shutdown";

        /// Every nameable event in route order, for the segment editor's
        /// picker. keycard-door-<id> is also valid but open-ended.
        public static readonly string[] RouteOrder =
        {
            "vault-door", "timmy-pickup", "megan-transform", "megan-pickup", "megan-to-machine",
            "gold-door", RedElevator, EndButton, EndButtonCrash, EndButtonShutdown, GameEnd, EndCrash, EndShutdown,
            AnyCutscene, KeycardDoor, "timmy-goodbye", "raft-out-of-world", SharkRagdoll,
        };

        /// Which ending an end routine's event starts, as end-button's
        /// detail: "crash" / "shutdown"; null for any other event.
        public static string EndingOf(string evt)
        {
            if (evt == EndCrash) return "crash";
            if (evt == EndShutdown) return "shutdown";
            return null;
        }

        /// The specific end-button name of an ending ("crash" / "shutdown"),
        /// null for anything else.
        public static string EndButtonOf(string ending)
        {
            if (ending == "crash") return EndButtonCrash;
            if (ending == "shutdown") return EndButtonShutdown;
            return null;
        }

        /// The label of an endgame event no hook carries; null for any
        /// other name (the hooks', the world's).
        public static string Label(string evt)
        {
            if (evt == null) return null;
            if (string.Equals(evt, AnyCutscene, StringComparison.OrdinalIgnoreCase))
                return "Any endgame cutscene (what the autosplitter used)";
            if (string.Equals(evt, EndButton, StringComparison.OrdinalIgnoreCase))
                return "End button pressed (either ending)";
            if (string.Equals(evt, EndButtonCrash, StringComparison.OrdinalIgnoreCase))
                return "End button pressed: the plane crash";
            if (string.Equals(evt, EndButtonShutdown, StringComparison.OrdinalIgnoreCase))
                return "End button pressed: the computer shutdown";
            if (string.Equals(evt, GameEnd, StringComparison.OrdinalIgnoreCase))
                return "Game end (either ending)";
            if (string.Equals(evt, RedElevator, StringComparison.OrdinalIgnoreCase))
                return "Gold keycard: red elevator";
            return null;
        }
    }
}
