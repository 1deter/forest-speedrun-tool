using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What a run spot starts from (T-0469): its start state file read for
    // the game's own load, not for a savestate restore.
    //
    // A preset save (the file's `resume` line, SavestateFile.Resume) is the
    // game's own save as shipped - a slot's `__RESUME__` text, a base64
    // SaveEntry - and loads through LevelSerializer.Resume itself (Game/
    // RunStartLoad), which sets the difficulty from the save's name. A
    // capture (no `resume` line) loads its `data` through the same menu
    // load, with Resume's rule applied from the file's `difficulty` line
    // (LoadDifficulty below). Neither gets the savestate fix-ups (enemies,
    // pickups, greebles...): what the save holds is what the game loads
    // (T-0468: identical on every load for a preset).
    //
    // The hash a run reports is SHA-256 of what loads: the preset save's
    // text, else the data (SavestateFile.HashedText).
    // ------------------------------------------------------------------
    public sealed class RunPreset
    {
        /// The game's own save text (a slot's `__RESUME__`); "" for a capture.
        public string Save = "";

        /// The level data a capture loads; for a preset, the save's own
        /// data copied into the file (practice restores read it).
        public string Data = "";

        /// The file's `difficulty` line: the save's name the game way
        /// ("Creative" or a difficulty), "" when unknown.
        public string Mode = "";

        /// The file's `name` line, for the log.
        public string Name = "";

        /// SHA-256 of what loads (64 hex digits).
        public string Hash = "";

        /// A capture's old FNV-1a (eight hex digits), only when the spot
        /// names its start state that way (T-0414 D4); "" otherwise.
        public string Legacy = "";

        public bool IsPreset { get { return Save.Length > 0; } }

        /// The text the game's load takes: the save for a preset, else the data.
        public string LoadText { get { return IsPreset ? Save : Data; } }

        /// From a start state file; `named` is the spot's `startstate`.
        public static RunPreset From(SavestateFile f, string named)
        {
            RunPreset p = new RunPreset();
            if (f == null) return p;
            p.Save = f.Resume ?? "";
            p.Data = f.Data ?? "";
            p.Mode = f.Difficulty ?? "";
            p.Name = f.Name ?? "";
            p.Hash = f.StateHash();
            if (!p.IsPreset && Segment.IsLegacyStateHash(named)) p.Legacy = Segment.HashText(p.Data);
            return p;
        }

        /// LevelSerializer.Resume's rule (IL, 2026-12-02): the difficulty
        /// a save loads at, from its SaveEntry.Name - Peaceful, Hard and
        /// HardSurvival as named, Creative = Peaceful under the Creative
        /// game type, anything else (Normal, unknown, none) = Normal. A
        /// capture's `difficulty` line is the same name (SaveGame's own:
        /// the difficulty, or "Creative").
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

        /// One line for the log: "preset save Normal, 1a2b3c4d5e6f" /
        /// "capture Creative, ...".
        public string Describe()
        {
            bool creative;
            string diff = LoadDifficulty(Mode, out creative);
            return (IsPreset ? "preset save" : "capture") + " " + (creative ? "Creative (Peaceful)" : diff) +
                   ", " + (Hash.Length >= 12 ? Hash.Substring(0, 12) : Hash);
        }
    }
}
