namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What Game/TitleLoad hands the game while a load of its own is
    // pending (T-0469, checker fault 1): pure so the fail-safe is tested.
    //
    // A run start owns its pending load: it never expires on TitleLoad's
    // clock, only when the run start ends it (Game/RunStartLoad's one
    // timeout). And while a run start loads, a read of the slot's save that
    // is not answered by the preset gets nothing - never the runner's own
    // slot (Resume with an empty read loads nothing; the run start then
    // fails on its timeout and says so).
    // ------------------------------------------------------------------
    public enum ResumeRead
    {
        /// The game reads the slot's file as usual.
        Slot,
        /// The pending text is handed over.
        Pending,
        /// Nothing: an empty read / Resume skipped.
        Nothing
    }

    public static class PresetServe
    {
        /// A pending load past its time: practice loads (not owned) expire
        /// after `timeout` seconds; a run start's never does here.
        public static bool Expired(bool owned, float since, float now, float timeout)
        {
            return !owned && now - since > timeout;
        }

        /// PlayerPrefsFile.GetString of the save's key (`isResumeKey`): the
        /// preset while a save is served, nothing while a run start loads
        /// without one, else the slot.
        public static ResumeRead Read(bool isResumeKey, bool serving, bool servingSave, bool runStartLoading)
        {
            if (!isResumeKey) return ResumeRead.Slot;
            if (serving && servingSave) return ResumeRead.Pending;
            return runStartLoading ? ResumeRead.Nothing : ResumeRead.Slot;
        }

        /// A call to LevelSerializer.Resume: level data served = loaded in
        /// its place (Pending); a save served = the game's own Resume runs
        /// and reads it (Slot, answered by Read); nothing served during a
        /// run start = skipped (Nothing); else the game's own.
        public static ResumeRead Resume(bool serving, bool servingSave, bool runStartLoading)
        {
            if (serving) return servingSave ? ResumeRead.Slot : ResumeRead.Pending;
            return runStartLoading ? ResumeRead.Nothing : ResumeRead.Slot;
        }
    }
}
