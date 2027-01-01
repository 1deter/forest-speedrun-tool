using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A savestate on disk: a few header lines, then the game's own level
    // serialization (LevelSerializer.SerializeLevel - base64 on a single
    // line) as `data = ...`.
    //
    //   ForestOverlay savestate 1
    //   name = Plane crash start
    //   level = ForestMain_v07
    //   difficulty = Normal
    //   created = 2026-09-23 21:04:11
    //   plugin = 0.20.0
    //   position = -1000.50 90.25 550.13
    //   look = 270.00 -12.50
    //   cave = 0
    //   streaming = unloaded
    //   pickups = 210@1283.2,-70.2,615.0;...
    //   book = 23:00000100000000000000001
    //   held = 53
    //   panels = 30@120.5,-80.1,33.0;...
    //   enemies = 0:mutant_male/0@524.1,54.4,0.2/90/130;...
    //   families = 0|522.9,56.74,-10.7|0|allRegularSpawns|amount_male=2,...;...
    //   cutscene = megan-transform@12.40
    //   megan = seated -397.90 -352.04 396.48 180.00
    //   elevators = Sections/HellCorridor/Elevator_01a/Trigger_Elevator|0|-714.8,-433.32,967|0,90,0;...
    //   activearea = none
    //   keypaddoor = EndgameEntrance/keypadDoor_animate/doorTrigger
    //   stance = crouched
    //   rope = Caves/CaveRopeClimbDowns/Cave4Rope
    //   ride = zipline 395.89,73.88,-28.38 0.65,-7.3,24.67
    //   bushes = 3f2a9c1e-41234:7
    //   cutbushes = Nature_Spawned/GreenBush_40@426.3,76.09,-6.78;...
    //   fires = Cave_FiresAll/C6_Fires/Cave_FireBuilt(Clone)/Trigger@891.2,46.1,73.4;...
    //   chopped = 2543:3:1=2,3=0,4=0;...   (CoopTreeId:Health:chunk=damage,...)
    //   greebles = 501.23,76.37,90.30:11525:fdfdfdfd;...
    //   broken = 1230.8,-33.9,525.2;...
    //   weather = state=Raining type=Heavy dice=4,1,0 overcast=1,1 ... fog=300,300
    //   areas = caves no, endgame yes, overlook no | scenes: ... | streamed: ...
    //   resume = <base64>   (a run preset only: the game's own save, T-0469)
    //   data = <base64>
    //
    // `streaming` says whether streamed content was force-unloaded around
    // the capture; a restore must do the same or it would duplicate or
    // delete streamed objects. Files from v0.20.0 have no line: "kept".
    // `pickups` lists the world pickups present at capture (see
    // PickupKey); absent in v0.20.0 files, which then restore every pickup
    // taken since. `book` is the survival book's open page (BookPageState);
    // absent before v0.24.0, and then the page is left as it is. `held`
    // lists the item ids in the equipment slots (hands first), re-equipped
    // after an in-place restore; absent before v0.24.1. `panels` lists
    // every cave wooden panel's health as "health@x,y,z" (PickupKey's
    // format); absent before v0.24.2. `cutscene` names the endgame
    // cutscene running at capture (a GameEvents event) and how far into it
    // (game seconds from the cutscene flag's rising edge); absent when none.
    // `areas` is Game/AreaReport's line at capture - for the log, so a
    // restore can say what differs (v0.24.4). `enemies` lists the live
    // cannibals at capture (EnemyRecord), put back after an in-place
    // restore; absent before v0.24.16. `families` their spawners
    // (FamilyRecord), rebuilt by the restore; absent before v0.24.17.
    // `megan` is the endgame boss at capture (Game/MeganKeeper: `seated`
    // with her seat, `transformed`, `gone`); absent outside the endgame and
    // before v0.24.35. `elevators` the loaded endgame elevators' cars and
    // use counts (Game/ElevatorKeeper); absent before v0.24.40. `doors` the
    // endgame's sliding doors (Game/SlidingDoorKeeper: path|open 0-1|state|
    // locked); absent before v0.24.226. `rafts` where rafts and log sleds
    // stood (DriftState); absent without one and before T-1214. `activearea`
    // the endgame's active area (Game/AreaKeeper: a path or `none`); absent
    // outside the endgame and before v0.24.41. `bushes` marks which bush /
    // sapling cuts came before the capture (Game/NatureKeeper: world, then
    // the last cut's number); absent before v0.24.62, and then every cut
    // bush comes back. `cutbushes` the bushes / saplings cut this scene
    // and still cut at capture, "scene path@x,y,z" (the LOD object); a
    // Full load cuts them again, since a load regrows every bush; absent
    // before v0.24.65. `campzones` what was taken from the small zones no save
    // holds (ZoneMarks: name, place, seed, one byte a thing); absent before
    // T-2856, and then all of it stands again. `greebles` the greeble zones on pooled trees near
    // the player (Data/GreebleRecord: place, seed, taken flags), given
    // back by Game/GreebleKeeper; absent before v0.24.70, and then the
    // sticks around trees are whatever the pool draws. `broken` the
    // breakable greebles (cave stalagmites) broken at capture, by where
    // they stood (SpotKey; Game/BreakableKeeper breaks them again and
    // puts back whole the ones broken since); absent when none was, and
    // in files before T-0273 (then every one comes back whole). `fires` the
    // built and cave fires lit at the capture (Data/LitFires, Game/FireKeeper:
    // the ones lit since go out); empty when none was, absent before T-0419.
    // `food` what lay on them and how long it had cooked (Data/FireFood,
    // Game/FoodKeeper); empty when nothing did, absent before T-2296.
    // `sleepers` how the cannibals asleep in `enemies` lay, by their number
    // there (Data/SleepPose); absent when none slept, and before T-1254 (then
    // they lie down by themselves, seconds after a restore). `turns` which
    // way the bodies of the others faced (Data/BodyTurn); absent before T-2278
    // (then an awake cannibal faces the way its new body was spawned).
    // `animals` each live animal's health, hurt skin and poison (Data/
    // AnimalStates, Game/AnimalKeeper); absent when none, and before T-0425
    // (then animals are left as they are). `animalposes`, `animalzones`,
    // `animalcounts` where the zone animals stood, each zone's cap and the
    // scene counters (Data/AnimalSpawns, T-0428); absent before it (then
    // animals are not moved, brought back or removed, counters left).
    // `weather` the rain,
    // clouds and fog distance (Data/WeatherState, Game/WeatherKeeper); absent
    // before it was added, and then the weather is left as it is. None of these is
    // in the start-state hash (only
    // `data` is - or `resume`, for a preset).
    //
    // `resume` (T-0469) is a run preset: the game's own save as shipped -
    // a slot's `__RESUME__` file text verbatim (a base64 SaveEntry) - which
    // a run spot loads through the game's own Resume (Data/RunPreset,
    // Game/RunStartLoad). Its hash is the start-state hash then. `data`
    // still holds the save's level data (SaveEntry.Data), so older
    // versions and the practice restore read the file as before; they
    // ignore the unknown line.
    //
    // Pure so the round trip is tested: a savestate is meant to be shared
    // beside a segment, and a writer/parser disagreement would corrupt
    // everyone's copy. The header is for people and the panel; only
    // `data` is handed to the game.
    // ------------------------------------------------------------------
    public sealed class SavestateFile
    {
        public const string Magic = "ForestOverlay savestate 1";
        public const string Extension = ".fosave";

        public string Name = "";

        /// In memory only, never written: the player's own game on its way back after a replay (T-2518).
        public bool OwnGame;

        public string Level = "";
        public string Difficulty = "";

        /// The game's difficulty underneath (Peaceful, Normal, Hard...);
        /// "" before v0.24.211. `Difficulty` names the mode the way the
        /// game's own save does - "Creative" for any Creative game - so a
        /// Creative capture needs this to load with its own enemies.
        public string BaseDifficulty = "";

        public string Created = "";
        public string PluginVersion = "";
        public float X, Y, Z;
        /// The view at capture (T-0571): yaw in degrees and pitch as
        /// Unity's euler x, positive looking down. Files before it have no
        /// `look` line: HasLook false, the view is left as it is.
        public bool HasLook;
        public float Yaw, Pitch;
        public bool InCave;
        public bool StreamingUnloaded;

        /// Null when the file has no pickups line (v0.20.0), which is not
        /// the same as a capture that saw no pickups.
        public List<string> Pickups;

        /// BookPageState's value; "" when not captured.
        public string Book = "";

        /// Null when the file has no held line (before v0.24.1).
        public List<int> Held;

        /// The inventory's "previously equipped" memory at capture,
        /// "slot:itemId" entries (PlayerInventory._equipmentSlotsPrevious);
        /// null before v0.24.28. A cutscene stores the held weapon there
        /// and re-equips it at its end.
        public List<string> HeldBefore;

        /// Null when the file has no panels line (before v0.24.2).
        public List<string> Panels;

        /// Null when the file has no enemies line (before v0.24.16);
        /// EnemyRecord entries.
        public List<string> Enemies;

        /// Null when the file has no families line (before v0.24.17);
        /// FamilyRecord entries.
        public List<string> Families;

        /// The cutscene running at capture, "" for none; CutsceneAt is how
        /// far into it, in game seconds (-1 for none).
        public string Cutscene = "";
        public float CutsceneAt = -1f;

        /// Game/MeganKeeper's value at capture; "" when absent.
        public string Megan = "";

        /// Game/ElevatorKeeper's value at capture; "" when absent.
        public string Elevators = "";

        /// Game/SlidingDoorKeeper's value at capture; "" when absent.
        public string SlidingDoors = "";
        /// Where rafts and log sleds stood (DriftState); "" when there were none.
        public string Rafts = "";

        /// Game/AreaKeeper's value at capture; "" when absent.
        public string ActiveArea = "";

        /// The keypad door whose cutscene ran at capture (a path; "" when
        /// none or older files) - replayed by KeypadDoorKeeper.
        public string KeypadDoor = "";

        /// Game/NatureKeeper's capture mark; "" when absent.
        public string Bushes = "";

        /// Data/SpawnMark: world and instance id at the capture; "" when absent.
        public string Spawned = "";

        /// Data/DroppedPoses: where loose world items lay at the capture
        /// (T-0416); "" when absent.
        public string Dropped = "";

        /// Null when the file has no cutbushes line (before v0.24.65).
        public List<string> CutBushes;

        /// Data/LitFires: the built / cave fires lit at the capture
        /// (T-0419); "" when none was, null when the file has no fires line
        /// (older files).
        public string Fires;

        /// Data/FireFood: the food on fires at the capture, how long it had
        /// cooked (T-2296); "" when none was, null when the file has no food
        /// line (older files: the food is left as it is).
        public string Food;

        /// Data/AnimalStates: each live animal's health, hurt skin and
        /// poison at the capture (T-0425); null when the file has none
        /// (older files, or no animal): the animals are left as they are.
        public string Animals;

        /// T-0428 (Data/AnimalSpawns): null when the file has none.
        public string AnimalPoses, AnimalZones, AnimalCounts;

        /// Trees half-chopped at capture, ChoppedTree records; null when the
        /// file has no chopped line (before T-0067).
        public List<string> Chopped;

        /// Null when the file has no greebles line (before v0.24.70);
        /// GreebleRecord entries.
        public List<string> Greebles;

        /// Null when the file has no campzones line (before T-2856);
        /// ZoneMarks entries.
        public List<string> CampZones;

        /// Null when nothing breakable was broken at capture (or the file
        /// predates the line); SpotKey entries (Game/BreakableKeeper).
        public List<string> Broken;

        /// The blueprint out at capture (Game/BuildMode, a BuildingTypes
        /// name); "" for none.
        public string Blueprint = "";

        /// Game/Stance's value at capture (`crouched` / `standing`); ""
        /// before v0.24.102, and then the stance is left as it is.
        public string Stance = "";

        /// Logs stored by Game/LogStore at capture; -1 when it was off or
        /// before v0.24.135 (the count is then left as it is).
        public int Logs = -1;

        /// Game/RopeClimb's rope at capture (a scene path); "" when not
        /// on a rope or before v0.24.104.
        public string Rope = "";

        /// Game/RideModes' zipline / sled / glider / cliff climb at capture
        /// (Data/RideState); "" when on none or before v0.24.201.
        public string Ride = "";

        /// Game/BlueprintKeeper's placed blueprints at capture
        /// (Data/BlueprintState); "" for none, null before v0.24.203.
        public string Blueprints;

        /// Game/WeatherKeeper's weather at capture (Data/WeatherState); ""
        /// when absent (older files: the weather is left as it is).
        public string Weather = "";

        /// AreaReport.Describe() at capture; "" before v0.24.4.
        public string Areas = "";

        public string Data = "";

        /// A run preset's own save (`resume`): a slot's `__RESUME__` text as
        /// shipped; "" for a capture.
        public string Resume = "";

        /// A run preset (it holds the game's own save).
        public bool IsPreset { get { return Resume.Length > 0; } }

        /// What the start-state hash covers: the preset's save as shipped,
        /// else the data (T-0469).
        public string HashedText { get { return IsPreset ? Resume : Data; } }

        /// SHA-256 of HashedText - how a spot names this state.
        public string StateHash() { return Segment.StateHash(HashedText); }

        /// True when a spot's `startstate` names this state (SHA-256, or
        /// the old FNV-1a of a capture's data named before T-0414).
        public bool StateMatches(string named) { return Segment.StateMatches(HashedText, named); }

        /// Captured in a Creative game.
        public bool IsCreative { get { return Difficulty == "Creative"; } }

        /// The difficulty the game runs at once this file is loaded the
        /// game's way: LevelSerializer.Resume sets Peaceful under Creative
        /// (a new Creative game is Peaceful too), else the save's own.
        public string LoadDifficulty { get { return LoadDifficultyOf(Difficulty, BaseDifficulty); } }

        /// LoadDifficulty for a header's `difficulty` / `basedifficulty`;
        /// "" when unknown.
        public static string LoadDifficultyOf(string difficulty, string baseDifficulty)
        {
            if (difficulty == "Creative") return "Peaceful";
            if (!string.IsNullOrEmpty(difficulty)) return difficulty;
            return baseDifficulty ?? "";
        }

        /// Why a Quick load here would not give the game this file was
        /// captured in, or null. `hereMode` is the live game in the
        /// `difficulty` line's form ("Creative" or the difficulty),
        /// `hereBase` GameSetup.Difficulty. The game mode and the
        /// difficulty are set up as a game loads (enemy spawns, damage and
        /// survival settings, Creative's cheats) and are not in the save,
        /// so only a Full load switches them (bridge, 2026-10-04: a Normal
        /// capture Quick-loaded in a Hard game stayed Hard, in a Peaceful
        /// game had no cannibals).
        public string ModeMismatch(string hereMode, string hereBase)
        {
            if (string.IsNullOrEmpty(hereMode) || string.IsNullOrEmpty(Difficulty)) return null;
            if ((hereMode == "Creative") != IsCreative)
                return "captured in a " + Difficulty + " game, this one is " + hereMode + " - the load switches the mode";
            string want = LoadDifficulty;
            if (want.Length == 0 || string.IsNullOrEmpty(hereBase) || want == hereBase) return null;
            return IsCreative
                ? "captured in Creative (Peaceful underneath, as the game loads it), this Creative game is " + hereBase + " underneath - the load sets the difficulty"
                : "captured in a " + Difficulty + " game, this one is " + hereBase + " - the load sets the difficulty";
        }

        /// A copy that shares nothing a caller can change: every list is
        /// its own (strings are immutable, so the ~0.5 MB data line is
        /// shared). Lets a parsed file be kept between restores (T-0202)
        /// while each restore gets lists of its own.
        public SavestateFile Copy()
        {
            SavestateFile c = (SavestateFile)MemberwiseClone();
            c.Pickups = Pickups != null ? new List<string>(Pickups) : null;
            c.Held = Held != null ? new List<int>(Held) : null;
            c.HeldBefore = HeldBefore != null ? new List<string>(HeldBefore) : null;
            c.Panels = Panels != null ? new List<string>(Panels) : null;
            c.Enemies = Enemies != null ? new List<string>(Enemies) : null;
            c.Families = Families != null ? new List<string>(Families) : null;
            c.Spawned = Spawned;
            c.Dropped = Dropped;
            c.Fires = Fires;
            c.Food = Food;
            c.Animals = Animals;
            c.AnimalPoses = AnimalPoses; c.AnimalZones = AnimalZones; c.AnimalCounts = AnimalCounts;
            c.CutBushes = CutBushes != null ? new List<string>(CutBushes) : null;
            c.Chopped = Chopped != null ? new List<string>(Chopped) : null;
            c.Greebles = Greebles != null ? new List<string>(Greebles) : null;
            c.CampZones = CampZones != null ? new List<string>(CampZones) : null;
            c.Broken = Broken != null ? new List<string>(Broken) : null;
            return c;
        }

        public string Write()
        {
            StringBuilder sb = new StringBuilder(Data.Length + Resume.Length + 256);
            sb.Append(Magic).Append('\n');
            Line(sb, "name", Name);
            Line(sb, "level", Level);
            Line(sb, "difficulty", Difficulty);
            if (BaseDifficulty.Length > 0) Line(sb, "basedifficulty", BaseDifficulty);
            Line(sb, "created", Created);
            Line(sb, "plugin", PluginVersion);
            Line(sb, "position", F(X) + " " + F(Y) + " " + F(Z));
            if (HasLook) Line(sb, "look", F(Yaw) + " " + F(Pitch));
            Line(sb, "cave", InCave ? "1" : "0");
            Line(sb, "streaming", StreamingUnloaded ? "unloaded" : "kept");
            if (Pickups != null) Line(sb, "pickups", string.Join(";", Pickups.ToArray()));
            if (Book.Length > 0) Line(sb, "book", Book);
            if (Held != null)
            {
                string[] ids = new string[Held.Count];
                for (int i = 0; i < Held.Count; i++) ids[i] = Held[i].ToString(CultureInfo.InvariantCulture);
                Line(sb, "held", string.Join(",", ids));
            }
            if (HeldBefore != null) Line(sb, "heldbefore", string.Join(";", HeldBefore.ToArray()));
            if (Panels != null) Line(sb, "panels", string.Join(";", Panels.ToArray()));
            if (Enemies != null)
            {
                string sleepers, turns;
                Line(sb, "enemies", string.Join(";", SleepPose.Apart(BodyTurn.Apart(Enemies, out turns), out sleepers)));
                if (sleepers.Length > 0) Line(sb, "sleepers", sleepers);
                if (turns.Length > 0) Line(sb, "turns", turns);
            }
            if (Families != null) Line(sb, "families", string.Join(";", Families.ToArray()));
            if (Areas.Length > 0) Line(sb, "areas", Areas);
            if (Cutscene.Length > 0 && CutsceneAt >= 0f)
                Line(sb, "cutscene", Cutscene + "@" + CutsceneAt.ToString("0.00", CultureInfo.InvariantCulture));
            if (Megan.Length > 0) Line(sb, "megan", Megan);
            if (Elevators.Length > 0) Line(sb, "elevators", Elevators);
            if (SlidingDoors.Length > 0) Line(sb, "doors", SlidingDoors);
            if (Rafts.Length > 0) Line(sb, "rafts", Rafts);
            if (ActiveArea.Length > 0) Line(sb, "activearea", ActiveArea);
            if (KeypadDoor.Length > 0) Line(sb, "keypaddoor", KeypadDoor);
            if (Blueprint.Length > 0) Line(sb, "blueprint", Blueprint);
            if (Stance.Length > 0) Line(sb, "stance", Stance);
            if (Logs >= 0) Line(sb, "logs", Logs.ToString(CultureInfo.InvariantCulture));
            if (Rope.Length > 0) Line(sb, "rope", Rope);
            if (Ride.Length > 0) Line(sb, "ride", Ride);
            if (Blueprints != null) Line(sb, "blueprints", Blueprints);
            if (Weather.Length > 0) Line(sb, "weather", Weather);
            if (Bushes.Length > 0) Line(sb, "bushes", Bushes);
            if (Spawned.Length > 0) Line(sb, "spawned", Spawned);
            if (Dropped.Length > 0) Line(sb, "dropped", Dropped);
            if (CutBushes != null) Line(sb, "cutbushes", string.Join(";", CutBushes.ToArray()));
            if (Fires != null) Line(sb, "fires", Fires);
            if (Food != null) Line(sb, "food", Food);
            if (!string.IsNullOrEmpty(Animals)) Line(sb, "animals", Animals);
            if (!string.IsNullOrEmpty(AnimalPoses)) Line(sb, "animalposes", AnimalPoses);
            if (!string.IsNullOrEmpty(AnimalZones)) Line(sb, "animalzones", AnimalZones);
            if (!string.IsNullOrEmpty(AnimalCounts)) Line(sb, "animalcounts", AnimalCounts);
            if (Chopped != null && Chopped.Count > 0) Line(sb, "chopped", string.Join(";", Chopped.ToArray()));
            if (Greebles != null) Line(sb, "greebles", string.Join(";", Greebles.ToArray()));
            if (CampZones != null) Line(sb, "campzones", string.Join(";", CampZones.ToArray()));
            if (Broken != null && Broken.Count > 0) Line(sb, "broken", string.Join(";", Broken.ToArray()));
            if (Resume.Length > 0) Line(sb, "resume", Resume);
            Line(sb, "data", Data);
            return sb.ToString();
        }

        /// Returns null and sets `error` when the text is not a savestate
        /// this version can read. Unknown keys are ignored, so a later
        /// version can add header lines without breaking older readers.
        /// Whether a file holds the game's own save (a `resume` line before
        /// `data`), read from its header only - for the editor and the
        /// restart's run-spot check, without parsing the whole file.
        public static bool HeaderIsPreset(System.IO.TextReader r)
        {
            string line = r.ReadLine();
            if (line == null || line.TrimEnd('\r') != Magic) return false;
            while ((line = r.ReadLine()) != null)
            {
                int eq = line.IndexOf('=');
                if (eq < 0) continue;
                string key = line.Substring(0, eq).Trim();
                if (key == "data") return false;   // `resume` comes before it
                if (key == "resume") return line.Substring(eq + 1).Trim().Length > 0;
            }
            return false;
        }

        public static SavestateFile Parse(string text, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(text)) { error = "empty file"; return null; }

            string[] lines = text.Split('\n');
            if (lines[0].TrimEnd('\r') != Magic)
            {
                error = "not a ForestOverlay savestate (first line: '" + Clip(lines[0].TrimEnd('\r')) + "')";
                return null;
            }

            SavestateFile s = new SavestateFile();
            string sleepers = null, turns = null;
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                if (line.Length == 0) continue;

                int eq = line.IndexOf('=');
                if (eq < 0) continue;
                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();

                switch (key)
                {
                    case "name": s.Name = value; break;
                    case "level": s.Level = value; break;
                    case "difficulty": s.Difficulty = value; break;
                    case "basedifficulty": s.BaseDifficulty = value; break;
                    case "created": s.Created = value; break;
                    case "plugin": s.PluginVersion = value; break;
                    case "cave": s.InCave = value == "1"; break;
                    case "streaming": s.StreamingUnloaded = value == "unloaded"; break;
                    case "pickups":
                        {
                            s.Pickups = new List<string>();
                            string[] keys = value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int k = 0; k < keys.Length; k++) s.Pickups.Add(keys[k].Trim());
                            break;
                        }
                    case "book": s.Book = value; break;
                    case "areas": s.Areas = value; break;
                    case "megan": s.Megan = value; break;
                    case "elevators": s.Elevators = value; break;
                    case "doors": s.SlidingDoors = value; break;
                    case "rafts": s.Rafts = value; break;
                    case "activearea": s.ActiveArea = value; break;
                    case "keypaddoor": s.KeypadDoor = value; break;
                    case "blueprint": s.Blueprint = value; break;
                    case "stance": s.Stance = value; break;
                    case "logs":
                        {
                            int n;
                            if (int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) s.Logs = n;
                            break;
                        }
                    case "rope": s.Rope = value; break;
                    case "ride": s.Ride = value; break;
                    case "blueprints": s.Blueprints = value; break;
                    case "weather": s.Weather = value; break;
                    case "bushes": s.Bushes = value; break;
                    case "spawned": s.Spawned = value; break;
                    case "dropped": s.Dropped = value; break;
                    case "fires": s.Fires = value; break;
                    case "food": s.Food = value; break;
                    case "animals": s.Animals = value; break;
                    case "animalposes": s.AnimalPoses = value; break;
                    case "animalzones": s.AnimalZones = value; break;
                    case "animalcounts": s.AnimalCounts = value; break;
                    case "cutscene":
                        {
                            int at = value.LastIndexOf('@');
                            float t;
                            if (at > 0 && TryF(value.Substring(at + 1), out t) && t >= 0f)
                            {
                                s.Cutscene = value.Substring(0, at).Trim();
                                s.CutsceneAt = t;
                            }
                            break;
                        }
                    case "cutbushes":
                        {
                            s.CutBushes = new List<string>();
                            string[] keys = value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int k = 0; k < keys.Length; k++) s.CutBushes.Add(keys[k].Trim());
                            break;
                        }
                    case "chopped":
                        {
                            s.Chopped = new List<string>();
                            string[] recs = value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int k = 0; k < recs.Length; k++)
                            {
                                ChoppedTree t;
                                if (ChoppedTree.TryParse(recs[k], out t)) s.Chopped.Add(t.Format());
                            }
                            break;
                        }
                    case "greebles":
                        {
                            s.Greebles = new List<string>();
                            string[] keys = value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int k = 0; k < keys.Length; k++) s.Greebles.Add(keys[k].Trim());
                            break;
                        }
                    case "campzones":
                        {
                            s.CampZones = new List<string>();
                            string[] keys = value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int k = 0; k < keys.Length; k++) s.CampZones.Add(keys[k].Trim());
                            break;
                        }
                    case "broken":
                        {
                            s.Broken = new List<string>();
                            string[] keys = value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int k = 0; k < keys.Length; k++) s.Broken.Add(keys[k].Trim());
                            break;
                        }
                    case "panels":
                        {
                            s.Panels = new List<string>();
                            string[] keys = value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int k = 0; k < keys.Length; k++) s.Panels.Add(keys[k].Trim());
                            break;
                        }
                    case "families":
                        {
                            s.Families = new List<string>();
                            string[] keys = value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int k = 0; k < keys.Length; k++) s.Families.Add(keys[k].Trim());
                            break;
                        }
                    case "heldbefore":
                        {
                            s.HeldBefore = new List<string>();
                            string[] keys = value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int k = 0; k < keys.Length; k++) s.HeldBefore.Add(keys[k].Trim());
                            break;
                        }
                    case "sleepers": sleepers = value; break;
                    case "turns": turns = value; break;
                    case "enemies":
                        {
                            s.Enemies = new List<string>();
                            string[] keys = value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int k = 0; k < keys.Length; k++) s.Enemies.Add(keys[k].Trim());
                            break;
                        }
                    case "held":
                        {
                            s.Held = new List<int>();
                            string[] ids = value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int k = 0; k < ids.Length; k++)
                            {
                                int id;
                                if (int.TryParse(ids[k].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) s.Held.Add(id);
                            }
                            break;
                        }
                    case "data": s.Data = value; break;
                    case "resume": s.Resume = value; break;
                    case "look":
                        {
                            string[] p = value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                            s.HasLook = p.Length == 2 && TryF(p[0], out s.Yaw) && TryF(p[1], out s.Pitch);
                            break;
                        }
                    case "position":
                        {
                            string[] p = value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                            if (p.Length == 3)
                            {
                                TryF(p[0], out s.X);
                                TryF(p[1], out s.Y);
                                TryF(p[2], out s.Z);
                            }
                            break;
                        }
                }
            }

            SleepPose.Together(s.Enemies, sleepers);
            BodyTurn.Together(s.Enemies, turns);
            if (s.Data.Length == 0) { error = "no data line"; return null; }
            return s;
        }

        /// Identifies a world pickup across a restore - it has no save
        /// identifier, so item id plus position (0.1 m) is what there is.
        /// Positions are rounded to one decimal, so jitter below 5 cm does
        /// not change the key.
        public static string PickupKey(int itemId, float x, float y, float z)
        {
            return itemId.ToString(CultureInfo.InvariantCulture) + "@" + K(x) + "," + K(y) + "," + K(z);
        }

        /// A place as PickupKey writes it, without the item: "x,y,z" to
        /// 0.1 m (PositionKey.TryParse reads it back as a number).
        public static string SpotKey(float x, float y, float z)
        {
            return K(x) + "," + K(y) + "," + K(z);
        }

        // Rounded first so -0.04 reads "0.0", not "-0.0".
        private static string K(float v)
        {
            double r = Math.Round(v, 1);
            if (r == 0) r = 0;
            return r.ToString("0.0", CultureInfo.InvariantCulture);
        }

        /// A name safe as a file name on Windows: invalid characters become
        /// '-', runs are collapsed, and an empty result becomes "savestate".
        public static string SafeFileName(string name)
        {
            if (name == null) name = "";
            const string invalid = "<>:\"/\\|?*";

            StringBuilder sb = new StringBuilder(name.Length);
            bool lastDash = false;
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                bool bad = c < 32 || invalid.IndexOf(c) >= 0;
                if (bad || c == ' ')
                {
                    if (!lastDash && sb.Length > 0) { sb.Append('-'); lastDash = true; }
                    continue;
                }
                sb.Append(c);
                lastDash = false;
            }

            string s = sb.ToString().Trim('-', '.');
            return s.Length == 0 ? "savestate" : s;
        }

        // Header values are single-line: a newline would end the value and
        // start a bogus key.
        private static void Line(StringBuilder sb, string key, string value)
        {
            if (value == null) value = "";
            value = value.Replace('\r', ' ').Replace('\n', ' ');
            sb.Append(key).Append(" = ").Append(value).Append('\n');
        }

        private static string F(float v)
        {
            return v.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static bool TryF(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }

        private static string Clip(string s)
        {
            return s.Length > 40 ? s.Substring(0, 40) + "..." : s;
        }
    }
}
