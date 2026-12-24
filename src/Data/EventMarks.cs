using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Which of the game's named events (Game/GameEvents, WorldEvents, the
    // bus events from Game/AuditWatch) a run records as a marker, under the
    // run audit's kind (Data/RunAudit), so labels and groups are shared with
    // the attempt log. In the run file: official runs record them too
    // (T-1690); what a replay does with them is Data/ReplayMarks. Tested in
    // ReplayMarksTests.
    // ------------------------------------------------------------------
    public static class EventMarks
    {
        // The endgame's named events (GameEvents.Hooks) and the doors.
        private static readonly string[] Endgame =
        {
            "keycard-door", "red-elevator", "timmy-pickup", "megan-transform", "megan-pickup",
            "megan-to-machine", "end-crash", "end-shutdown", "timmy-goodbye", "raft-out-of-world",
        };

        /// The marker kind for a game event name, or null when it is not
        /// one (a run start trigger, the specific copy of a general event -
        /// crafted-bomb-timed beside crafted - or something unknown).
        /// `text` is the marker's detail: the event's own, or one made
        /// from the name (clothing-<id>, the endgame area).
        public static string KindFor(string name, string detail, out string text)
        {
            text = detail ?? "";
            if (string.IsNullOrEmpty(name)) return null;
            switch (name)
            {
                case "cave-enter": case "cave-exit": case "passenger": case "rope-grab": case "rope-leave":
                    return name;
                case BusEvents.Built: return RunAudit.Built;
                case BusEvents.Crafted: return RunAudit.Crafted;
                case BusEvents.Used: return RunAudit.Used;
                case BusEvents.KillEnemy: return RunAudit.Kill;
                case BusEvents.KillAnimal: return RunAudit.Animal;
                case BusEvents.HitByEnemy: return RunAudit.Hit;
                case BusEvents.TreeCut: return RunAudit.Tree;
                case BusEvents.Bomb: return RunAudit.Bomb;
                case BusEvents.Slept: return RunAudit.Sleep;
                case BusEvents.Story: return RunAudit.Story;
                case BusEvents.RideStart: return RunAudit.RideStart;
                case BusEvents.RideEnd: return RunAudit.RideEnd;
                case BusEvents.EndgameEnter:
                    if (text.Length == 0) text = BusEvents.EndgameEnteredText;
                    return RunAudit.Endgame;
                case BusEvents.EndgameLeave:
                    if (text.Length == 0) text = "left the endgame area";
                    return RunAudit.Endgame;
            }
            if (name.StartsWith("clothing-", StringComparison.Ordinal) && name.Length > 9)
            {
                if (text.Length == 0) text = name.Substring(9);
                return "clothing";
            }
            for (int i = 0; i < Endgame.Length; i++)
                if (name == Endgame[i]) return name;
            return null;
        }
    }
}
