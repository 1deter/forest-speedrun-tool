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
    // difficulty from the save's name. No savestate fix-ups (enemies,
    // pickups, greebles...): what the save holds is what the game loads
    // (T-0468: identical on every load).
    //
    // A spot is a run spot only once configured (author, 2026-12-02,
    // round 2): a Run category AND the game's own save as its start state
    // (the game saves into its slot, that file becomes the start state;
    // made over the bridge since T-0544 - run spots are configured in the
    // run file, T-0598). A capture is never a run's start ("close to
    // vanilla" is what runs must avoid): a spot with a category over a
    // capture restarts as a plain practice spot.
    //
    // The hash a run reports is SHA-256 of the save's text as shipped
    // (SavestateFile.HashedText).
    //
    // THE NEW-GAME KIND (T-0595, author 2026-12-09, T-0547 option A): a
    // standard category's run starts as the game's own new game at a
    // difficulty with a plane spawn (Game/NewGameStart) - no save at all.
    // Its start is (difficulty, spawn marker, NewGameMechanism); the hash
    // is SHA-256 of that line, so two runs from the same start report the
    // same hash and a change to how the start is made (the skip, the
    // fast-forward, what the runner holds at control) gets a new one by
    // raising NewGameMechanism.
    // ------------------------------------------------------------------
    public sealed class RunPreset
    {
        /// A run spot: a category and the game's own save.
        public static bool IsRunSpot(string runCategory, bool hasGameSave)
        {
            return hasGameSave && !string.IsNullOrEmpty(runCategory);
        }

        /// A run spot: a category and a start - the game's own save, or a
        /// new game (difficulty + plane spawn, T-0595).
        public static bool IsRunSpot(string runCategory, bool hasGameSave, bool newGame)
        {
            return IsRunSpot(runCategory, hasGameSave || newGame);
        }

        /// How a new-game start is made (Game/NewGameStart); part of its
        /// hash. Raise it when the skip, the fast-forward or what the start
        /// gives changes.
        /// 2 (T-0623): the fast-forward caps the frame step, so the game
        /// clock and the time of day at control are within half a second
        /// of a vanilla start's (1 reached control 7.5-11 s of game time
        /// later). 3 (T-0790): the fast-forward runs at x3, not x10 - x10
        /// left 113 spawned trees at control at site 4 where vanilla and x3
        /// have 127, so a mechanism-2 start is a different world.
        /// 4 (T-0790 round 4): a forwarded frame moves the game at most the
        /// game's own maximumDeltaTime up to 0.3333 s - vanilla's in a fresh
        /// process (was 0.1667 s).
        /// 5 (T-0831 / T-0832): x1 from the skip until the plane is down,
        /// then x3 - the camera's pass over the forest on the way in spawns
        /// what vanilla spawns (the greeble zones; the trees after a save
        /// load are the suspect, the tester decides).
        /// 6 (T-0838): x1 also 0.5 s of game time after the plane is down -
        /// site 5's 21 far greeble zones spawn then (498 slots at 0, 1198 =
        /// vanilla's at 0.5).
        /// 7 (T-1061): the plane axe is given at control, as a category
        /// save's load gives it - a mechanism-6 start had none, so it is a
        /// different start.
        public const int NewGameMechanism = 7;

        /// The mechanisms whose starts a report may still name (T-1061): the
        /// current one first, then the earlier ones that made the same world.
        /// 6 differs from 7 only in the axe - the runner took it in the plane,
        /// as in the unmodded game - so a run from a tool version before the
        /// axe is judged by the start it had, not flagged. 1-5 made another
        /// world (the notes above) and stay out. Drop 6 when no run from
        /// v0.24.486 or older should count any more (the author's call).
        public static readonly int[] AcceptedMechanisms = { NewGameMechanism, 6 };

        /// A co-op new game (T-2806, Game/CoopRunStart): the game's own lobby
        /// and opening, only the site pinned and the plane axe given.
        public const int CoopMechanism = 1;

        /// A new-game start at Creative (T-0695): the game type, named as a
        /// difficulty in the log, the report and the hash (the save-name form
        /// LoadDifficulty reads). The game starts it as Peaceful under the
        /// Creative game type.
        public const string CreativeName = "Creative";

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

        /// The new-game kind's difficulty ("Normal") and plane spawn
        /// (marker name); "" for a preset save.
        public string NewGameDifficulty = "";
        public string NewGameSpawn = "";

        /// A new game hosted through the game's own lobby.
        public bool Coop;

        /// ... by another player: this one joined their lobby.
        public bool Joined;

        /// Co-op: the line the host's lobby carries (Data/CoopInvite), and the team's word in it.
        public string Invite = "";
        public string Team = "";

        public bool IsNewGame { get { return NewGameDifficulty.Length > 0 && NewGameSpawn.Length > 0; } }

        /// What the hash of a new-game start covers.
        public static string NewGameIdentity(string difficulty, string spawn)
        {
            return NewGameIdentity(difficulty, spawn, NewGameMechanism);
        }

        /// The same under mechanism `mechanism` (an earlier tool version's start).
        public static string NewGameIdentity(string difficulty, string spawn, int mechanism)
        {
            return "newgame " + difficulty + " " + spawn + " mechanism " + mechanism;
        }

        public static string CoopIdentity(string difficulty, string spawn)
        {
            return "coop newgame " + difficulty + " " + spawn + " mechanism " + CoopMechanism;
        }

        /// A co-op new game: the host's start, and a teammate's from what the lobby says.
        public static RunPreset CoopGame(string name, string difficulty, string spawn)
        {
            RunPreset p = NewGame(name, difficulty, spawn);
            p.Coop = true;
            p.Hash = Segment.StateHash(CoopIdentity(p.NewGameDifficulty, p.NewGameSpawn));
            return p;
        }

        /// A new-game start (T-0595): `name` the spot's, for the log.
        public static RunPreset NewGame(string name, string difficulty, string spawn)
        {
            RunPreset p = new RunPreset();
            p.Name = name ?? "";
            p.NewGameDifficulty = difficulty ?? "";
            p.NewGameSpawn = spawn ?? "";
            p.Mode = p.NewGameDifficulty;
            p.Hash = Segment.StateHash(NewGameIdentity(p.NewGameDifficulty, p.NewGameSpawn));
            return p;
        }

        /// From a start state file (a preset: f.IsPreset).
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
            if (IsNewGame)
                return (Coop ? "co-op " : "") + "new game " + NewGameDifficulty + ", plane spawn " + NewGameSpawn + ", " +
                       (Hash.Length >= 12 ? Hash.Substring(0, 12) : Hash);
            bool creative;
            string diff = LoadDifficulty(Mode, out creative);
            return "preset save " + (creative ? "Creative (Peaceful)" : diff) +
                   ", " + (Hash.Length >= 12 ? Hash.Substring(0, 12) : Hash);
        }
    }
}
