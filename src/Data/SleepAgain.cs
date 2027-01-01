namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Whether a captured sleeper woke while its restore is fresh (T-2279).
    // The names are the game's states (docs/fsm/
    // mutant-action_sleepingFSM.txt, mutant-global_brainFSM.txt).
    //
    // `toNoise` takes a sleeper out of "sleeping" into "randomWait" and on,
    // for up to some 9 s, to "switchToAttack", which hands it to the brain;
    // the brain chooses its mood by its own `sleepBool`, which the first of
    // those steps cleared.
    //
    // Not "gotHit" and "wakeUp2": a hit and the game's own waking are meant.
    // ------------------------------------------------------------------
    public static class SleepAgain
    {
        public static bool Woke(string sleep, string brain)
        {
            switch (sleep ?? "")
            {
                case "randomWait":
                case "enableVision":
                case "checkGravity":
                case "setGravity1":
                case "setParams":
                case "heardPlayerNoise 2":
                case "heardPlayerNoise 3":
                case "setToPlayer":
                case "walkToNoiseSource":
                case "stop2":
                    return true;
                case "":
                case "disabled":
                case "sleeping":
                    return Awake(brain);
            }
            return false;
        }

        public const float Every = 0.4f;     // s of game time between two tries: the brain takes 0.2 s
        public const int Most = 6;           // tries for one

        /// A hit or the game's own waking: no longer looked after, or the brain would be ordered back to sleep.
        public static bool Meant(string sleep) { return sleep == "gotHit" || sleep == "wakeUp2"; }

        // A body just spawned is in `base`, `wait` or `chooseMood` on its way to sleep: left alone.
        private static bool Awake(string brain)
        {
            switch (brain ?? "")
            {
                case "searching":
                case "setSearching":
                case "aggressive":
                case "setAggressive":
                case "passive":
                case "setPassive":
                case "fearful":
                case "setFearful":
                    return true;
            }
            return false;
        }

        public const float For = 1.2f;       // s of game time since the placement, as the place and the turn are held
        public const float Longest = 3f;     // and before a wait for the first move, until it stands

        /// Whether noises are still kept from waking them. `waits`: a wait for the first move is coming or stands; one
        /// woken in the last frame before the world stood is seen only then, and the world runs on for it.
        public static bool Fresh(float sincePlaced, bool waits)
        {
            return sincePlaced >= 0f && (sincePlaced < For || waits && sincePlaced < Longest);
        }
    }
}
