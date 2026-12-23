using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What ran during a run attempt, in plain words (run mode, phase 1).
    //
    // Gathered by Modules/RunModeModule: the game's code (file hashes
    // against the known Steam build), the other mods BepInEx loaded, any
    // other code loaded from outside the game, every Harmony patch whose
    // owner is not ForestOverlay, the game's own cheat switches, and run
    // mode's flags. Findings() turns them into the lines a verifier reads
    // (author, 2026-10-02: plain words, never code); Format() is the file
    // written beside the runs. Pure, so it is tested.
    // ------------------------------------------------------------------
    public sealed class RunReport
    {
        /// Assembly-CSharp.dll of the Steam build (the game's last update;
        /// hashed from the author's install, 2026-10-02).
        public static readonly string[] KnownGameHashes =
        {
            "3fcb3958d5c6a04c16b010a056bc0798ec4e1a4705cdc1e974d70ba2fb5c1c59",
        };

        /// Run mode's flag on every attempt of a session with ModAPI loaded
        /// (T-0295; the author's words, 2026-10-10). The site marks the
        /// attempt by it.
        public const string ModApiFlag = "ModAPI Detected";

        /// Other mods in the session (T-0308): "Mods Detected: A, B" (the same
        /// prefix as Data/ExternalMods, which the site does not link).
        public const string ModsFlagPrefix = "Mods Detected: ";

        /// The names of the last mods flag ("" when none; a mod seen mid-attempt
        /// appends a longer list).
        public static string ModsOf(IList<string> flags)
        {
            if (flags == null) return "";
            for (int i = flags.Count - 1; i >= 0; i--)
                if (flags[i] != null && flags[i].StartsWith(ModsFlagPrefix, System.StringComparison.Ordinal))
                    return flags[i].Substring(ModsFlagPrefix.Length);
            return "";
        }

        public static bool HasModApi(IList<string> flags)
        {
            if (flags == null) return false;
            for (int i = 0; i < flags.Count; i++)
                if (flags[i] == ModApiFlag) return true;
            return false;
        }

        public int Attempt;
        public string Started = "";       // "Normal", "Hard, multiplayer", ...
        public string StartedAt = "";     // local time, "2026-10-02 14:03:11"
        public string PluginVersion = "";
        public string AttemptId = "";     // run mode's log and link (phase 2)

        /// The category the attempt ran under (phase 4): its id and version
        /// ("" / 0 when none was known - an old plugin, a category the site
        /// does not have), and the game as GameSetup said at the start.
        public string Category = "";
        public int CategoryVersion;
        public string Difficulty = "";    // Peaceful / Normal / Hard
        public bool Creative;
        /// In Creative, the game's own "allow enemies" option
        /// (PlayerPreferences.AllowEnemiesCreative, off by default): "yes"
        /// when it was on at any point of the attempt, "no", "" unread or
        /// not Creative (author, 2026-12-13, T-0708: recorded, never
        /// forced or refused; enemies on is not the standard Creative run).
        public string CreativeEnemies = "";
        public bool Multiplayer;
        /// Features the category allowed and the runner used ("godmode").
        public readonly List<string> Used = new List<string>();

        /// A new-game start (T-0539): the difficulty the new game was made
        /// at (Game/NewGameStart's name: Peaceful / Normal / Hard /
        /// HardSurvival), the plane spawn's marker and the start hash the
        /// run used (RunPreset.NewGameIdentity's SHA-256). "" when the
        /// attempt did not start as a new game. One line:
        /// `newgame = Normal planecrashPos14 <hash>`.
        public string NewGameDifficulty = "";
        public string NewGameSpawn = "";
        public string NewGameHash = "";

        public bool IsNewGame { get { return NewGameSpawn.Length > 0; } }

        /// The hash a new-game start at the reported difficulty and spawn
        /// has under the current mechanism; null when the spawn is not one
        /// of PlaneSites.All or the difficulty not one of its Difficulties.
        public string ExpectedNewGameHash()
        {
            if (PlaneSites.Find(NewGameSpawn) == null) return null;
            if (System.Array.IndexOf(PlaneSites.Difficulties, NewGameDifficulty) < 0 && NewGameDifficulty != RunPreset.CreativeName) return null;
            return Segment.StateHash(RunPreset.NewGameIdentity(NewGameDifficulty, NewGameSpawn));
        }

        /// The new-game start is one its difficulty and spawn make, under
        /// the current mechanism or an earlier accepted one (true when the
        /// attempt was not a new game).
        public bool NewGameHashOk()
        {
            return !IsNewGame || NewGameMechanismUsed() > 0;
        }

        /// Which of RunPreset.AcceptedMechanisms made the reported hash
        /// (T-1061: a run from before the plane axe at control is judged by
        /// the start it had); 0 when none did or the attempt was not a new game.
        public int NewGameMechanismUsed()
        {
            if (!IsNewGame || ExpectedNewGameHash() == null) return 0;
            for (int i = 0; i < RunPreset.AcceptedMechanisms.Length; i++)
            {
                int m = RunPreset.AcceptedMechanisms[i];
                if (Segment.StateHash(RunPreset.NewGameIdentity(NewGameDifficulty, NewGameSpawn, m)) == NewGameHash) return m;
            }
            return 0;
        }

        /// SHA-256 of Assembly-CSharp.dll; "" while not read, "error: ..." when unreadable.
        public string GameHash = "";

        /// The game's file on disk, written only when it differs from GameHash
        /// (the loaded code): the file was changed, or changed and put back (T-0111).
        public string GameFileHash = "";

        /// Only when the loaded code could not be read and GameHash is the
        /// file's: why ("32-bit game", ...). "" when GameHash is the loaded image.
        public string GameFrom = "";

        public readonly List<string> OtherPlugins = new List<string>();   // "Name 1.0 (file.dll)"
        public readonly List<string> OtherPatchers = new List<string>();  // file names
        public readonly List<string> OtherCode = new List<string>();      // assemblies loaded from elsewhere
        public readonly List<string> ForeignPatches = new List<string>(); // "Type.Method (by owner)"
        public int OwnPatchedMethods;
        public readonly List<string> Cheats = new List<string>();         // the game's cheat switches seen on
        public readonly List<string> Flags = new List<string>();          // run mode's flags
        public bool ModApi { get { return HasModApi(Flags); } }
        public string Mods { get { return ModsOf(Flags); } }
        /// Only when the game's file hash is not a known build: "<top-level
        /// type> <16 hex>" per type of the loaded game code (Game/RunIntegrity.HashTypes),
        /// so the site can name what changed (phase 3). Not a finding here.
        public readonly List<string> TypeHashes = new List<string>();
        public string PracticeBefore = "";                                // a practice action earlier this session

        /// The practice file (T-0474): PackNotInstalled or PackNotLoaded
        /// (there, but the Race profile, another version or build, or it
        /// failed); "" in a report from before the split. Never PackLoaded
        /// in an attempt's report: with the practice file loaded no official
        /// run starts (author, 2026-12-08). Not part of Clean.
        public string PracticePack = "";
        public const string PackLoaded = "loaded";
        public const string PackNotInstalled = "not installed";
        public const string PackNotLoaded = "installed, not loaded";

        /// True when a loaded image's header looks like a PE file: "MZ" first,
        /// "PE\0\0" at e_lfanew (PeOffset of head), 1 MB to 256 MB long
        /// (T-0111). head is the first 64+ bytes, peSig the 4 bytes at e_lfanew.
        public static bool PlausibleImage(byte[] head, long length, byte[] peSig)
        {
            if (head == null || head.Length < 64 || length < 1024 * 1024 || length > 256L * 1024 * 1024) return false;
            if (head[0] != (byte)'M' || head[1] != (byte)'Z') return false;
            long lfanew = PeOffset(head);
            if (lfanew <= 0 || lfanew + 4 > length) return false;
            return peSig != null && peSig.Length >= 4 && peSig[0] == (byte)'P' && peSig[1] == (byte)'E' && peSig[2] == 0 && peSig[3] == 0;
        }

        /// e_lfanew of a PE header (0 when head is too short).
        public static long PeOffset(byte[] head)
        {
            if (head == null || head.Length < 64) return 0;
            return (long)head[60] | ((long)head[61] << 8) | ((long)head[62] << 16) | ((long)head[63] << 24);
        }

        /// A message on one line, at most 120 characters, so it cannot break
        /// the report's line format.
        public static string OneLine(string s)
        {
            if (s == null) return "";
            s = s.Replace('\r', ' ').Replace('\n', ' ').Trim();
            return s.Length > 120 ? s.Substring(0, 120) : s;
        }

        public static bool IsKnownGame(string hash)
        {
            if (string.IsNullOrEmpty(hash)) return false;
            for (int i = 0; i < KnownGameHashes.Length; i++)
                if (string.Equals(KnownGameHashes[i], hash, System.StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// True when nothing in the report makes the attempt not valid.
        public bool Clean
        {
            get
            {
                return IsKnownGame(GameHash) && OtherPlugins.Count == 0 && OtherPatchers.Count == 0 &&
                       OtherCode.Count == 0 && ForeignPatches.Count == 0 && Cheats.Count == 0 && Flags.Count == 0;
            }
        }

        /// The plain-words lines: "OK  ..." for each check passed,
        /// "NOT OK  ..." for each problem, "Note  ..." for what is only
        /// worth knowing.
        public List<string> Findings()
        {
            List<string> lines = new List<string>();

            if (GameHash.Length == 0) lines.Add("Note  The game's files are still being checked.");
            else if (GameHash.StartsWith("error")) lines.Add("NOT OK  The game's code could not be checked (" + GameHash + ").");
            else if (IsKnownGame(GameHash)) lines.Add("OK  The game's code is the unmodified Steam game.");
            else lines.Add("NOT OK  The game's code is not the Steam game's - it was changed or is another version (" + Short(GameHash) + ").");
            if (GameFileHash.Length > 0)
                lines.Add("Note  The game's file on disk is not the code that was loaded (" + Short(GameFileHash) + ").");
            if (GameFrom.Length > 0)
                lines.Add("Note  The game's code was checked from its file, not from memory (" + GameFrom + ").");

            if (OtherPlugins.Count == 0 && OtherPatchers.Count == 0 && OtherCode.Count == 0)
                lines.Add("OK  No other mods loaded.");
            for (int i = 0; i < OtherPlugins.Count; i++) lines.Add("NOT OK  Another mod is loaded: " + OtherPlugins[i] + ".");
            for (int i = 0; i < OtherPatchers.Count; i++) lines.Add("NOT OK  Another BepInEx patcher is installed: " + OtherPatchers[i] + ".");
            for (int i = 0; i < OtherCode.Count; i++) lines.Add("NOT OK  Code from outside the game is loaded: " + OtherCode[i] + ".");

            if (ForeignPatches.Count == 0) lines.Add("OK  Nothing else changes the game's code while it runs.");
            for (int i = 0; i < ForeignPatches.Count; i++) lines.Add("NOT OK  Another mod changes the game's code: " + ForeignPatches[i] + ".");

            if (Cheats.Count == 0) lines.Add(Creative ? "OK  The game's own cheats are off, apart from the ones Creative mode turns on itself." : "OK  The game's own cheats are off.");   // T-0697
            if (Creative && CreativeEnemies == "yes") lines.Add("Note  Enemies were on in Creative (the game's own option).");   // T-0708
            for (int i = 0; i < Cheats.Count; i++) lines.Add("NOT OK  A game cheat is on: " + Cheats[i] + ".");

            if (Flags.Count == 0) lines.Add("OK  No practice feature was used during the run.");
            // A cheat is also a run flag (the HUD says it): said once.
            for (int i = 0; i < Flags.Count; i++)
            {
                string line = "NOT OK  " + Capital(Flags[i]) + ".";
                if (!lines.Contains(line)) lines.Add(line);
            }

            for (int i = 0; i < Used.Count; i++)
            {
                RunCategory.Feature f = RunCategory.FindFeature(Used[i]);
                lines.Add("Note  Used, allowed by the category: " + (f != null ? f.Label : Used[i]) + ".");
            }

            if (PracticeBefore.Length > 0)
                lines.Add("Note  Practice was used before this attempt (" + PracticeBefore + "); the attempt started clean.");

            // The practice file is a statement by the client, not a check (REVIEW.md).
            if (PracticePack == PackNotInstalled || PracticePack == PackNotLoaded) lines.Add("OK  Practice pack: " + PracticePack + ".");
            else if (PracticePack.Length > 0) lines.Add("Note  Practice pack: " + PracticePack + ".");
            return lines;
        }

        /// The difficulty to show for a run: the category's own, or, for one played on any, what this run was played on
        /// ("Hard Survival"). "" when neither says.
        public static string DifficultyWord(string category, RunReport played)
        {
            if (!string.IsNullOrEmpty(category) && category != "any") return Capital(category);
            if (played == null) return "";
            if (played.NewGameDifficulty.Length > 0) return RunsBoard.DifficultyName(played.NewGameDifficulty);
            return played.Creative ? "Creative" : RunsBoard.DifficultyName(played.Difficulty);
        }

        private const int FindMost = 500;   // files read at most: every restart leaves one

        /// The report of attempt `id` among the folder's attempt-<yyyyMMdd_HHmmss>.txt files, newest first from
        /// a day after `endedMs` (unix ms; the two clocks may differ, the names are local time). Null when none has it.
        public static RunReport Find(string folder, string id, long endedMs)
        {
            if (string.IsNullOrEmpty(id) || !Directory.Exists(folder)) return null;
            string[] files = Directory.GetFiles(folder, "attempt-*.txt");
            Array.Sort(files, StringComparer.Ordinal);
            string last = "attempt-" + new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(endedMs).AddDays(1)
                .ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".txt";
            string want = "id = " + id;
            int read = 0;
            for (int i = files.Length - 1; i >= 0 && read < FindMost; i--)
            {
                if (string.CompareOrdinal(Path.GetFileName(files[i]), last) > 0) continue;
                read++;
                string text = File.ReadAllText(files[i]).Replace("\r\n", "\n");
                if (text.IndexOf("\n" + want + "\n", StringComparison.Ordinal) >= 0) return Parse(text);
            }
            return null;
        }

        /// The report file's text.
        public string Format()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("[runreport]\n");
            sb.Append("attempt = ").Append(Attempt).Append('\n');
            sb.Append("started = ").Append(Started).Append('\n');
            sb.Append("at = ").Append(StartedAt).Append('\n');
            sb.Append("plugin = ").Append(PluginVersion).Append('\n');
            if (AttemptId.Length > 0) sb.Append("id = ").Append(AttemptId).Append('\n');
            if (Category.Length > 0) sb.Append("category = ").Append(Category).Append(" v").Append(CategoryVersion).Append('\n');
            if (Difficulty.Length > 0)
            {
                sb.Append("difficulty = ").Append(Difficulty).Append('\n');
                sb.Append("creative = ").Append(Creative ? "yes" : "no").Append('\n');
                if (Creative && CreativeEnemies.Length > 0) sb.Append("creativeenemies = ").Append(CreativeEnemies).Append('\n');
                sb.Append("multiplayer = ").Append(Multiplayer ? "yes" : "no").Append('\n');
            }
            if (IsNewGame) sb.Append("newgame = ").Append(NewGameDifficulty).Append(' ').Append(NewGameSpawn).Append(' ').Append(NewGameHash).Append('\n');
            sb.Append("game = ").Append(GameHash).Append('\n');
            if (GameFileHash.Length > 0 && GameFileHash != GameHash) sb.Append("gamefile = ").Append(GameFileHash).Append('\n');
            if (GameFrom.Length > 0) sb.Append("gamefrom = ").Append(GameFrom).Append('\n');
            sb.Append("verdict = ").Append(Clean ? "clean" : "not valid").Append('\n');
            sb.Append("ownpatches = ").Append(OwnPatchedMethods).Append('\n');
            if (PracticePack.Length > 0) sb.Append("practicepack = ").Append(PracticePack).Append('\n');
            List(sb, "otherplugin", OtherPlugins);
            List(sb, "otherpatcher", OtherPatchers);
            List(sb, "othercode", OtherCode);
            List(sb, "foreignpatch", ForeignPatches);
            List(sb, "cheat", Cheats);
            List(sb, "flag", Flags);
            List(sb, "used", Used);
            if (PracticeBefore.Length > 0) sb.Append("practicebefore = ").Append(PracticeBefore).Append('\n');
            List(sb, "typehash", TypeHashes);
            sb.Append('\n');
            List<string> f = Findings();
            for (int i = 0; i < f.Count; i++) sb.Append("# ").Append(f[i]).Append('\n');
            return sb.ToString();
        }

        /// Format()'s text back (the site reads the report after an
        /// attempt log's `[report]`). Unknown keys are skipped; the findings
        /// after the blank line are not read - Findings() makes them again.
        public static RunReport Parse(string text)
        {
            RunReport r = new RunReport();
            if (string.IsNullOrEmpty(text)) return r;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line == "[runreport]") continue;
                if (line.Length == 0) break;
                int eq = line.IndexOf(" = ");
                string key = eq < 0 ? line.TrimEnd(' ', '=') : line.Substring(0, eq);
                string value = eq < 0 ? "" : line.Substring(eq + 3);
                switch (key)
                {
                    case "attempt": int.TryParse(value, out r.Attempt); break;
                    case "started": r.Started = value; break;
                    case "at": r.StartedAt = value; break;
                    case "plugin": r.PluginVersion = value; break;
                    case "id": r.AttemptId = value; break;
                    case "category":
                    {
                        int v = value.LastIndexOf(" v");
                        if (v > 0 && int.TryParse(value.Substring(v + 2), out r.CategoryVersion)) r.Category = value.Substring(0, v);
                        else r.Category = value;
                        break;
                    }
                    case "difficulty": r.Difficulty = value; break;
                    case "newgame":
                    {
                        string[] p = value.Split(' ');
                        if (p.Length == 3) { r.NewGameDifficulty = p[0]; r.NewGameSpawn = p[1]; r.NewGameHash = p[2]; }
                        break;
                    }
                    case "creative": r.Creative = value == "yes"; break;
                    case "creativeenemies": r.CreativeEnemies = value; break;
                    case "multiplayer": r.Multiplayer = value == "yes"; break;
                    case "used": r.Used.Add(value); break;
                    case "game": r.GameHash = value; break;
                    case "gamefile": r.GameFileHash = value; break;
                    case "gamefrom": r.GameFrom = value; break;
                    case "ownpatches": int.TryParse(value, out r.OwnPatchedMethods); break;
                    case "otherplugin": r.OtherPlugins.Add(value); break;
                    case "otherpatcher": r.OtherPatchers.Add(value); break;
                    case "othercode": r.OtherCode.Add(value); break;
                    case "foreignpatch": r.ForeignPatches.Add(value); break;
                    case "cheat": r.Cheats.Add(value); break;
                    case "flag": r.Flags.Add(value); break;
                    case "practicebefore": r.PracticeBefore = value; break;
                    case "practicepack": r.PracticePack = value; break;
                    case "typehash": r.TypeHashes.Add(value); break;
                }
            }
            return r;
        }

        /// One log line: the verdict and what is wrong.
        public string Summary()
        {
            if (Clean) return "clean (Steam game, no other mods, no cheats)";
            List<string> bad = new List<string>();
            List<string> f = Findings();
            for (int i = 0; i < f.Count; i++)
                if (f[i].StartsWith("NOT OK  ")) bad.Add(f[i].Substring(8).TrimEnd('.'));
            if (bad.Count == 0) return "checks pending";
            return "NOT VALID: " + string.Join("; ", bad.ToArray());
        }

        private static void List(StringBuilder sb, string key, List<string> items)
        {
            for (int i = 0; i < items.Count; i++) sb.Append(key).Append(" = ").Append(items[i]).Append('\n');
        }

        private static string Short(string hash)
        {
            return hash.Length > 12 ? hash.Substring(0, 12) : hash;
        }

        private static string Capital(string s)
        {
            return s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
        }
    }
}
