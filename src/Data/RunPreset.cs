using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What a run spot starts from (T-0469): its start state file read for
    // the game's own load, not for a savestate restore.
    //
    // Only a preset save starts a run: the file's `resume` line
    // (SavestateFile.Resume) is the game's own save as shipped - a slot's
    // `__RESUME__` text, a base64 SaveEntry - which loads through
    // LevelSerializer.Resume itself (Game/RunStartLoad); Resume sets the
    // difficulty from the save's name. A run spot whose start state is a
    // capture refuses (author, 2026-12-02: "close to vanilla" is what runs
    // must avoid) until the Practice tab's "Use this slot's save" replaces
    // it. No savestate fix-ups (enemies, pickups, greebles...): what the
    // save holds is what the game loads (T-0468: identical on every load).
    //
    // The hash a run reports is SHA-256 of the save's text as shipped
    // (SavestateFile.HashedText).
    // ------------------------------------------------------------------
    public sealed class RunPreset
    {
        /// Why a run spot's Restart is refused when its start state is a
        /// capture: what to do about it, in the Start state section's words.
        public const string NoSaveRefusal = "This spot has no slot save - Use this slot's save first.";

        /// The game's own save text (a slot's `__RESUME__`).
        public string Save = "";

        /// The file's `difficulty` line: the save's name the game way
        /// ("Creative" or a difficulty), "" when unknown. For the log.
        public string Mode = "";

        /// The file's `name` line, for the log.
        public string Name = "";

        /// SHA-256 of the save (64 hex digits).
        public string Hash = "";

        public bool IsPreset { get { return Save.Length > 0; } }

        /// Null when `f` can start a run, else why not (NoSaveRefusal for
        /// a capture).
        public static string StartRefusal(SavestateFile f)
        {
            if (f == null) return "the start state could not be read";
            return f.IsPreset ? null : NoSaveRefusal;
        }

        /// From a start state file (a preset: StartRefusal is null).
        public static RunPreset From(SavestateFile f)
        {
            RunPreset p = new RunPreset();
            if (f == null) return p;
            p.Save = f.Resume ?? "";
            p.Mode = f.Difficulty ?? "";
            p.Name = f.Name ?? "";
            p.Hash = f.StateHash();
            return p;
        }

        /// LevelSerializer.Resume's rule (IL, 2026-12-02): the difficulty
        /// a save loads at, from its SaveEntry.Name - Peaceful, Hard and
        /// HardSurvival as named, Creative = Peaceful under the Creative
        /// game type, anything else (Normal, unknown, none) = Normal. Used
        /// for a preset file's `basedifficulty` line and the log; the load
        /// itself is the game's own Resume.
        public static string LoadDifficulty(string saveName, out bool creative)
        {
            creative = saveName == "Creative";
            switch (saveName)
            {
                case "Peaceful": return "Peaceful";
                case "Hard": return "Hard";
                case "HardSurvival": return "HardSurvival";
                case "Creative": return "Peaceful";
                default: return "Normal";
            }
        }

        /// One line for the log: "preset save Normal, 1a2b3c4d5e6f".
        public string Describe()
        {
            bool creative;
            string diff = LoadDifficulty(Mode, out creative);
            return "preset save " + (creative ? "Creative (Peaceful)" : diff) +
                   ", " + (Hash.Length >= 12 ? Hash.Substring(0, 12) : Hash);
        }
    }
}
