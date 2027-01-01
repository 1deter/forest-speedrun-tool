namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What to do about a captured sleeper that is not asleep while its
    // restore is fresh (T-2279). The names are the game's states and events
    // (docs/fsm/mutant-action_sleepingFSM.txt, mutant-global_brainFSM.txt).
    //
    // `toNoise` takes a sleeper out of "sleeping" into "randomWait" and on,
    // for 0.1 s to some 9 s, to "switchToAttack", which hands it to the
    // brain. Until then the brain is still at setSleeping and the way back
    // is its own: toDisableFSM, then toActivateFSM. Once the brain has it,
    // only the order to go and sleep is left.
    //
    // Not out of "gotHit" and "wakeUp2": a hit and the game's own waking
    // are meant.
    // ------------------------------------------------------------------
    public static class SleepAgain
    {
        public enum Step { None, Disable, Activate, Order }

        public static Step Next(string sleep, string brain, bool disabledByUs, bool ordered)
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
                    return Step.Disable;
                case "":
                case "disabled":
                    if (disabledByUs) return Step.Activate;
                    return !ordered && Awake(brain) ? Step.Order : Step.None;
            }
            return Step.None;
        }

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

        /// Whether noises are still kept from waking them.
        public static bool Fresh(float sincePlaced, bool waitComes)
        {
            return sincePlaced >= 0f && (sincePlaced < For || waitComes && sincePlaced < Longest);
        }
    }
}
