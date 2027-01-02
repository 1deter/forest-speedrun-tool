using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Is a loose thing one that the watcher's own cannibals or birds dropped,
    // for a replay to leave out of its picture (Game/DeadDrops, T-2840)? Pure.
    //
    // By its name (seen in game: the club a cannibal carried, PC 2026-12-31;
    // the teeth a hit knocks out, PC 2026-12-22; a bird's feather, which
    // falls slowly through the picture, PC 2027-01-02, T-2892: with "(Clone)"
    // near birds that live, without near one just killed). A club the watcher dropped
    // themselves can't be told from it, and was not in the run either.
    // What was there when the world was last loaded or restored belongs to
    // the start the run had: it stays. So does what the run itself took.
    // ------------------------------------------------------------------
    public static class DeadDrop
    {
        /// Metres between a thing here and the place the run took one from (as Game/WorldStage finds it, and some).
        public const float TakenReach = 1f;

        public static bool IsName(string root)
        {
            return string.Equals(root, "Club_Dynamic(Clone)", StringComparison.Ordinal) ||
                   string.Equals(root, "TeethPickup_Dynamic(Clone)", StringComparison.Ordinal) ||
                   string.Equals(root, "Feather_High(Clone)", StringComparison.Ordinal) ||
                   string.Equals(root, "Feather_High", StringComparison.Ordinal);
        }

        /// `mark`: the instance id handed out as the world was last put in place (SpawnMark; Unknown = none seen).
        public static bool LeaveOut(string root, int instanceId, int mark, Vector3 at, List<Vector3> takenByTheRun)
        {
            if (!SpawnMark.IsAfter(instanceId, mark) || !IsName(root)) return false;
            for (int i = 0; takenByTheRun != null && i < takenByTheRun.Count; i++)
                if ((takenByTheRun[i] - at).sqrMagnitude <= TakenReach * TakenReach) return false;
            return true;
        }
    }
}
