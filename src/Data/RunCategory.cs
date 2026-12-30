using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Run categories (run mode phase 4; docs/run-mode.md *Categories*).
    //
    // The moderators define them on the site's /admin (seeded from
    // speedrun.com's categories and rules); the plugin fetches the
    // published ones as text (/api/categories.txt) and keeps a copy for
    // offline starts. A category says what a run allows: the game it is
    // played in (difficulty, Creative, multiplayer), every overlay feature
    // (author, 2026-10-02: "every option customisable for the moderators",
    // the obvious ones off by default) - locked, allowed (the runner's
    // choice) or forced on (manhunt: logs in the inventory for everyone,
    // unchangeable) - whether the anti-splice codes are used, whether an
    // offline (amber) attempt counts, the banned moves and the rules.
    //
    // Every save on the site bumps `version`; each attempt's report names
    // the category and version it ran under, so a later edit never changes
    // how an old attempt reads. Linked into the site, so pure and tested.
    //
    //   [category]
    //   id = any-normal
    //   name = Any% - Normal
    //   version = 3
    //   status = published            draft / published / hidden
    //   difficulty = normal           any / peaceful / normal / hard, or
    //                                 "normal, hard": either of the two (100%)
    //   creative = no                 any / yes / no
    //   multiplayer = no              any / yes / no
    //   spot = s-0123456789ab         the community run spot (optional)
    //   spawn = planecrashPos14       the moderators' suggested plane spawn
    //                                 (a PlaneSites marker; optional, T-0545):
    //                                 preselected and marked in the Runs tab
    //   start = newgame               newgame / hand: how an attempt starts
    //                                 (newgame: the game's own new game at
    //                                 the category's difficulty and the
    //                                 runner's plane spawn, T-0539; hand,
    //                                 the default, not written: Start run
    //                                 mode in the game as it is)
    //   clock = control               first-input / control: when a new-game
    //                                 run's clock starts (T-0536) - the
    //                                 runner's first input (a key held when
    //                                 control arrives counts; the default,
    //                                 not written) or the frame control
    //                                 arrives (Bathrobe%, Shark%)
    //   end = event megan-to-machine  the game event that ends the run
    //                                 (T-0536; the default, not written:
    //                                 event end-button, the frame the end
    //                                 button's second press starts either
    //                                 ending). Only a game event the tool
    //                                 records (Data/EventNames): a zone, an
    //                                 item count, a manual end or an unknown
    //                                 name is refused
    //   requires = 100-percent        what the run must also hold at its end
    //                                 (T-0645; the default, not written: nothing).
    //                                 100-percent: the community ruling's items
    //                                 and the To Do List (Data/HundredPercent);
    //                                 a finished run missing any is red
    //   difficulty default = creative the difficulty a new-game start offers
    //                                 first (T-0695; the default, not written:
    //                                 Normal where allowed). creative / peaceful
    //                                 / normal / hard; the others the category
    //                                 allows stay offered, and a runner's own
    //                                 pick for the category wins. One the
    //                                 category does not allow is ignored
    //                                 (Bathrobe%, Shark%: creative)
    //   antisplice = on
    //   amber = accepted              accepted / not accepted
    //   feature godmode = locked      one line per feature not at its default
    //   logcap = 10                   the log cap when "logs" is forced on (1-99)
    //   cap Rock = 50                 an item cap (the game's item name) when
    //                                 "itemcaps" is forced on (1-9999)
    //   move bomb-boost = banned     allowed / banned, one line per move the
    //                                 tool detects and a moderator decided on
    //                                 (T-2619; no line: undecided). Banned:
    //                                 its rule is shown and a detected one is
    //                                 pointed out to the moderator
    //   banned = The explosives glitch  any other banned move, in words
    //   rule = -Time starts when player movement occurs
    //   src = xk9jypgd/abc123         speedrun.com category / subcategory value
    // ------------------------------------------------------------------
    public sealed class RunCategory
    {
        public const string Locked = "locked";
        public const string Allowed = "allowed";
        public const string Forced = "forced";

        /// A feature the moderators set per category. Actions (a teleport,
        /// a restore) can be allowed but never forced on.
        public sealed class Feature
        {
            public readonly string Key;
            public readonly string Label;
            public readonly bool Toggle;      // a switch that can be forced on
            public readonly string Default;
            public readonly string[] Marks;   // PracticeState.Mark reasons it covers (prefixes)

            public Feature(string key, string label, bool toggle, string def, params string[] marks)
            {
                Key = key; Label = label; Toggle = toggle; Default = def; Marks = marks;
            }
        }

        /// Every feature, in the order /admin and the Runs tab show them.
        public static readonly Feature[] Features =
        {
            // "reload" (Reload save on death) left in T-0759: a client choice no category sets or forbids (author, 2026-12-13).
            new Feature("go", "Go (teleport to a spot)", false, Locked, "teleport"),
            new Feature("restart", "Restart other spots (F7)", false, Locked, "restart"),
            new Feature("savestates", "Savestates (Quick load / Full load)", false, Locked, "savestate"),
            new Feature("revive", "Practice revive at a spot on death", false, Locked, "death revive"),
            new Feature("godmode", "God mode", true, Locked, "god mode"),
            new Feature("nostagger", "No blood / no stagger", true, Locked, "no blood", "no stagger"),
            new Feature("itemcaps", "Item caps", true, Locked, "item caps"),
            new Feature("logs", "Logs in the inventory", true, Locked, "logs in the inventory"),
            new Feature("fastbuild", "Fast building", true, Locked, "fast building"),
            new Feature("freecam", "Freecam", false, Locked, "freecam"),
            new Feature("noclip", "Noclip", false, Locked, "noclip"),
            new Feature("fullbright", "Fullbright", false, Locked, "fullbright"),
            new Feature("aerial", "Aerial capture", false, Locked, "aerial capture"),
            new Feature("trajectory", "Trajectory preview", false, Locked, "trajectory preview"),
            new Feature("replaycam", "Replay camera", false, Locked, "replay camera"),
            new Feature("bridge", "Test bridge (dev tool)", false, Locked, "test bridge"),
        };

        public const string MoveBanned = "banned";

        /// A move the tool detects (Data/MoveDetector's kinds, by value: the
        /// site does not link it) as a moderator's tick: one answer gives the
        /// rule in words and the detection (author with the speedrun.com
        /// admin, 2026-12-23). A detected move is never a verdict.
        public sealed class Move
        {
            public readonly string Key;       // the detector's kind
            public readonly string Rule;      // the rule in words when banned
            public readonly string Detects;   // what the tool sees, for the moderators
            public readonly string[] Stems;   // a written "No <stem>" says it already
            public readonly string[] Words;   // words that name it in a written rule (a hint only)

            public Move(string key, string rule, string detects, string[] stems, params string[] words)
            {
                Key = key; Rule = rule; Detects = detects; Stems = stems; Words = words;
            }
        }

        /// Every move with a tick, in the order /admin shows them. Huge speed
        /// has none: it is a number, not a move.
        public static readonly Move[] Moves =
        {
            new Move("bomb-boost", "No bomb boosts", "The game paused while an explosion throws the player.", new[] { "bomb boost", "explosives glitch" }, "bomb", "explosi", "knockback"),
            new Move("cave-force-load", "No cave force loads", "A cave loaded from outside, by cutting its entrance's animation short.", new[] { "cave force load" }, "cave"),
            new Move("fall-damage-cancel", "No fall damage cancels", "A landing fast enough to hurt that did no damage.", new[] { "fall damage cancel" }, "fall damage", "fall-damage", "fall cancel", "slide cancel"),
            new Move("lift", "No log or wall boosts", "The player lifted or launched by something they built.", new[] { "log or wall boost" }, "log boost", "logboost", "log-boost", "wall boost", "depenetrat"),
            new Move("clip", "No clipping through walls", "The player on the other side of a solid after an axe smash or beside something they built.", new[] { "clipping through walls" }, "clip"),
        };

        public static Move FindMove(string key)
        {
            for (int i = 0; i < Moves.Length; i++)
                if (Moves[i].Key == key) return Moves[i];
            return null;
        }

        public static Feature FindFeature(string key)
        {
            for (int i = 0; i < Features.Length; i++)
                if (Features[i].Key == key) return Features[i];
            return null;
        }

        /// The feature a practice mark's reason belongs to (null: none).
        public static Feature FeatureOfMark(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return null;
            for (int i = 0; i < Features.Length; i++)
                for (int j = 0; j < Features[i].Marks.Length; j++)
                    if (reason.StartsWith(Features[i].Marks[j], StringComparison.Ordinal)) return Features[i];
            return null;
        }

        public string Id = "";
        public string Name = "";
        public int Version;
        public string Status = "draft";
        public string Difficulty = "any";
        public string Creative = "any";
        public string Multiplayer = "any";
        public string Spot = "";
        /// The SHA-256 (64 hex digits, lower case) of the official run
        /// spot's start state - the only start a `spot =` category's attempt
        /// counts from on the site (T-0453); "" = none set yet, so nothing
        /// counts. Set by an admin (later by T-0598's accept step).
        public string StartHash = "";
        /// The moderators' suggested plane spawn: a PlaneSites marker, ""
        /// when none (T-0545). An unknown marker is dropped when read.
        public string Spawn = "";
        public const string StartNewGame = "newgame";
        public const string StartByHand = "hand";
        /// How an attempt starts: StartNewGame or StartByHand (the default).
        public string Start = StartByHand;
        public const string ClockFirstInput = "first-input";
        public const string ClockControl = "control";
        /// When a new-game run's clock starts: ClockFirstInput (the default)
        /// or ClockControl, the frame control arrives (T-0536).
        public string Clock = ClockFirstInput;
        /// The default end: Data/EndgameEvents.EndButton (by value - the site
        /// deploys on this file).
        public const string DefaultEndEvent = "end-button";
        /// The game event that ends the run (T-0536): official runs have no
        /// zones and no manual end, so this is always an event's name.
        public string EndEvent = DefaultEndEvent;
        public const string RequiresHundred = "100-percent";
        /// What the run must also hold at its end: "" (nothing) or
        /// RequiresHundred (T-0645).
        public string Requires = "";
        /// The new-game difficulty offered first (T-0695): "" (Normal where
        /// allowed) or one of DefaultDifficulties. A runner's remembered pick
        /// wins; a value the category does not allow is ignored.
        public string DefaultDifficulty = "";
        public static readonly string[] DefaultDifficulties = { "creative", "peaceful", "normal", "hard" };
        /// The default as the game's start name ("Creative", "Hard"), "" when none
        /// or not one NewGameDifficulties offers.
        public string DefaultNewGameDifficulty
        {
            get
            {
                if (DefaultDifficulty.Length == 0) return "";
                string[] list = NewGameDifficulties();
                for (int i = 0; i < list.Length; i++)
                    if (string.Equals(list[i], DefaultDifficulty, StringComparison.OrdinalIgnoreCase)) return list[i];
                return "";
            }
        }
        public bool NeedsHundredPercent { get { return Requires == RequiresHundred; } }
        /// `clock` / `end` lines the reader refused, in plain words (a zone
        /// as the end, an unknown clock): the field keeps its default, and
        /// the site's save answers with these instead of saving, and the
        /// plugin does not start a run of the category (a newer site may name
        /// an event this version does not know; Data/NewGamePick). Not written.
        public readonly List<string> Refused = new List<string>();
        public bool AntiSplice = true;
        public bool AmberAccepted = true;
        public string Source = "";
        /// The log cap a forced "logs" uses (0: not set - the game's mod default).
        public int LogCap;
        /// The item caps a forced "itemcaps" uses: item name (the game's
        /// database name) -> cap, in the moderators' order (author,
        /// 2026-10-02: a manhunt host sets the numbers).
        public readonly List<KeyValuePair<string, int>> ItemCaps = new List<KeyValuePair<string, int>>();
        public const int LogCapMax = 99, ItemCapMax = 9999;
        public const int DefaultLogCap = 5;
        public readonly List<string> Banned = new List<string>();
        public readonly List<string> Rules = new List<string>();
        private readonly Dictionary<string, string> _features = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _moves = new Dictionary<string, string>();

        /// A move's answer: MoveBanned, Allowed, or "" - neither speedrun.com's
        /// rules (the site's SettleMoves) nor a moderator settled it.
        public string MovePolicy(string key)
        {
            string v;
            return _moves.TryGetValue(key ?? "", out v) ? v : "";
        }

        /// "" (undecided) takes the answer back. False for an unknown move or value.
        public bool SetMove(string key, string value)
        {
            if (FindMove(key) == null) return false;
            if (string.IsNullOrEmpty(value)) { _moves.Remove(key); return true; }
            if (value != Allowed && value != MoveBanned) return false;
            _moves[key] = value;
            return true;
        }

        /// The rules of the banned moves ("No bomb boosts"), without the ones
        /// the written rules say in the same words. A written banned move does
        /// not count: the game's rules panel shows the rule lines alone.
        public List<string> MoveRules()
        {
            List<string> list = new List<string>();
            for (int i = 0; i < Moves.Length; i++)
                if (MovePolicy(Moves[i].Key) == MoveBanned && RuleBanning(Moves[i].Key) == null) list.Add(Moves[i].Rule);
            return list;
        }

        /// The written rule that bans the move by its name ("-No explosives
        /// glitch"), or null.
        public string RuleBanning(string key)
        {
            Move m = FindMove(key);
            if (m == null) return null;
            for (int i = 0; i < Rules.Count; i++)
                for (int j = 0; j < m.Stems.Length; j++)
                    if (Rules[i].IndexOf("no " + m.Stems[j], StringComparison.OrdinalIgnoreCase) >= 0) return Rules[i];
            return null;
        }

        /// The written banned move that may mean `key` (by its words), or
        /// null: a hint for a move nobody decided on.
        public string BannedTextFor(string key)
        {
            Move m = FindMove(key);
            if (m == null) return null;
            for (int i = 0; i < Banned.Count; i++)
                for (int j = 0; j < m.Words.Length; j++)
                    if (Banned[i].IndexOf(m.Words[j], StringComparison.OrdinalIgnoreCase) >= 0) return Banned[i];
            return null;
        }

        /// locked / allowed / forced (a feature not listed: its default).
        public string Policy(string key)
        {
            string v;
            if (_features.TryGetValue(key, out v)) return v;
            Feature f = FindFeature(key);
            return f == null ? Locked : f.Default;
        }

        /// False for an unknown feature, or forced on an action.
        public bool SetPolicy(string key, string value)
        {
            Feature f = FindFeature(key);
            if (f == null) return false;
            if (value != Locked && value != Allowed && value != Forced) return false;
            if (value == Forced && !f.Toggle) return false;
            if (value == f.Default) _features.Remove(key); else _features[key] = value;
            return true;
        }

        /// Sets an item's cap (a name already listed is replaced, case
        /// ignored). False for an empty name; the cap is clamped.
        public bool SetItemCap(string name, int cap)
        {
            name = ItemName(name);
            if (name.Length == 0) return false;
            cap = Math.Max(1, Math.Min(ItemCapMax, cap));
            for (int i = 0; i < ItemCaps.Count; i++)
                if (string.Equals(ItemCaps[i].Key, name, StringComparison.OrdinalIgnoreCase))
                {
                    ItemCaps[i] = new KeyValuePair<string, int>(name, cap);
                    return true;
                }
            ItemCaps.Add(new KeyValuePair<string, int>(name, cap));
            return true;
        }

        /// The log cap a forced "logs" applies.
        public int EffectiveLogCap { get { return LogCap > 0 ? LogCap : DefaultLogCap; } }

        /// An item name as the format keeps it: one line, no '=' (the
        /// key / value separator), trimmed.
        public static string ItemName(string s)
        {
            return OneLine(s).Replace("=", "").Trim();
        }

        public bool IsLocked(string key) { return Policy(key) == Locked; }
        public bool IsForced(string key) { return Policy(key) == Forced; }

        /// "Any% - Normal (v3)".
        public string Label { get { return Name + " (v" + Version + ")"; } }

        // ------------------------------------------------------------------
        // The game the category is played in, against GameSetup's values
        // (Difficulty: Peaceful / Normal / Hard; Game: Standard / Creative).

        /// `difficulty` for either of the two (100%'s "Normal or Hardmode").
        public const string NormalOrHard = "normal, hard";

        /// The difficulty in words: "Normal", "Normal or Hard"; "" for any.
        public string DifficultyText
        {
            get { return Difficulty == "any" ? "" : Difficulty == NormalOrHard ? "Normal or Hard" : Capital(Difficulty); }
        }

        /// The ways `difficulty`, `creative` and `multiplayer` do not match
        /// the game as the report found it; empty when they all do.
        public List<string> GameMismatch(string difficulty, bool creative, bool multiplayer)
        {
            List<string> bad = new List<string>();
            if (Difficulty != "any" && !SameDifficulty(Difficulty, difficulty))
                bad.Add("the category is played on " + DifficultyText + ", the game was " + (string.IsNullOrEmpty(difficulty) ? "not read" : difficulty));
            if (Creative == "yes" && !creative) bad.Add("the category is played in Creative, the game was not");
            if (Creative == "no" && creative) bad.Add("the category is not played in Creative, the game was");
            if (Multiplayer == "yes" && !multiplayer) bad.Add("the category is multiplayer, the game was single player");
            if (Multiplayer == "no" && multiplayer) bad.Add("the category is single player, the game was multiplayer");
            return bad;
        }

        /// The category's attempts start as the game's own new game.
        public bool StartsAsNewGame { get { return Start == StartNewGame; } }

        /// The clock starts when control arrives, not on the first input.
        public bool StartsAtControl { get { return Clock == ClockControl; } }

        /// The end as a trigger's text (Data/TriggerParser): "event end-button".
        public string EndTrigger { get { return "event " + EndEvent; } }

        /// Reads a `clock` value. False with why when it is neither.
        public static bool ParseClock(string value, out string clock, out string error)
        {
            clock = ClockFirstInput;
            error = null;
            string v = (value ?? "").Trim().ToLowerInvariant();
            if (v == ClockFirstInput || v == ClockControl) { clock = v; return true; }
            error = "clock: '" + OneLine(value ?? "").Trim() + "' is not a start - first-input or control";
            return false;
        }

        /// Reads an `end` value: `event <name>` and nothing else (author,
        /// 2026-12-02: official runs without zones; 2026-12-12: game events
        /// only). False with why for a zone, an item count, a manual end or
        /// a name that is not an event's (Data/EventNames.IsKnown: the names
        /// the tool records, patterns like clothing-<id> included).
        public static bool ParseEnd(string value, out string eventName, out string error)
        {
            eventName = DefaultEndEvent;
            error = null;
            string[] p = (value ?? "").Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            string kind = p.Length > 0 ? p[0].ToLowerInvariant() : "";
            const string only = " - a run ends on a game event: event <name>, e.g. event end-button";
            if (kind == "event" && p.Length == 2 && ValidId(p[1].ToLowerInvariant()))
            {
                // A name nothing fires would make a category no run can finish.
                string name = p[1].ToLowerInvariant();
                if (EventNames.IsKnown(name)) { eventName = name; return true; }
                error = "end: '" + name + "' is not a game event the tool knows" + only;
                return false;
            }
            if (kind == "zone" || kind == "box" || kind == "poly") error = "end: a zone cannot end an official run" + only;
            else if (kind == "item") error = "end: an item count cannot end an official run" + only;
            else if (kind == "manual") error = "end: a manual end cannot end an official run" + only;
            else if (kind == "event") error = "end: an event name is lowercase letters, digits and dashes" + only;
            else error = "end: '" + OneLine(value ?? "").Trim() + "' is not an end" + only;
            return false;
        }

        /// The game's difficulties (Game/NewGameStart's names) a new-game
        /// start may pick for this category, in the title screen's order -
        /// the same ones GameMismatch accepts (Hard takes Hard Survival).
        ///
        /// "Creative" (T-0695) is a game type the game starts as Peaceful
        /// (RunPreset.LoadDifficulty): `creative = yes` offers only it,
        /// `any` adds it where Peaceful is allowed, `no` never. A Creative
        /// category whose difficulty is Normal or Hard can never match
        /// (CreativeUnmeetable), so it keeps its difficulty list and
        /// NewGamePick.BlockedReason stops the start.
        public string[] NewGameDifficulties()
        {
            bool peacefulOk = Difficulty == "any" || Difficulty == "peaceful";
            if (Creative == "yes" && peacefulOk) return new[] { "Creative" };
            string[] list;
            switch (Difficulty)
            {
                case "peaceful": list = new[] { "Peaceful" }; break;
                case "normal": list = new[] { "Normal" }; break;
                case "hard": list = new[] { "Hard", "HardSurvival" }; break;
                case NormalOrHard: list = new[] { "Normal", "Hard", "HardSurvival" }; break;
                default: list = new[] { "Peaceful", "Normal", "Hard", "HardSurvival" }; break;
            }
            if (Creative == "any" && peacefulOk)
            {
                string[] more = new string[list.Length + 1];
                list.CopyTo(more, 0);
                more[list.Length] = "Creative";
                return more;
            }
            return list;
        }

        /// A Creative game always reads Peaceful, so a category played in
        /// Creative on Normal or Hard cannot be met by any start.
        public bool CreativeUnmeetable { get { return Creative == "yes" && Difficulty != "any" && Difficulty != "peaceful"; } }

        private static bool SameDifficulty(string category, string game)
        {
            if (string.IsNullOrEmpty(game)) return false;
            string g = game.ToLowerInvariant();
            if (g == "hardsurvival" || g == "hardmode") g = "hard";
            return g == category || (category == NormalOrHard && (g == "normal" || g == "hard"));
        }

        // ------------------------------------------------------------------
        // Text.

        public static List<RunCategory> Parse(string text)
        {
            List<RunCategory> list = new List<RunCategory>();
            if (string.IsNullOrEmpty(text)) return list;
            RunCategory c = null;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.Length > 0 && line[0] == '﻿') line = line.Substring(1);
                if (line.Trim() == "[category]") { c = new RunCategory(); list.Add(c); continue; }
                if (c == null || line.Length == 0 || line[0] == '#') continue;
                int eq = line.IndexOf(" =");
                if (eq < 0) continue;
                string key = line.Substring(0, eq).Trim();
                string value = eq + 2 < line.Length ? line.Substring(eq + 2) : "";
                if (value.StartsWith(" ")) value = value.Substring(1);
                if (key.StartsWith("feature "))
                {
                    c.SetPolicy(key.Substring(8).Trim(), value.Trim());
                    continue;
                }
                if (key.StartsWith("move "))
                {
                    c.SetMove(key.Substring(5).Trim(), value.Trim());
                    continue;
                }
                if (key.StartsWith("cap "))
                {
                    int cap;
                    if (int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out cap) && cap > 0)
                        c.SetItemCap(key.Substring(4), cap);
                    continue;
                }
                switch (key)
                {
                    case "id": c.Id = value.Trim(); break;
                    case "name": c.Name = value.Trim(); break;
                    case "version": int.TryParse(value.Trim(), out c.Version); break;
                    case "status": c.Status = OneOf(value, "draft", "draft", "published", "hidden"); break;
                    case "difficulty": c.Difficulty = OneOf(value, "any", "any", "peaceful", "normal", "hard", NormalOrHard); break;
                    case "creative": c.Creative = OneOf(value, "any", "any", "yes", "no"); break;
                    case "multiplayer": c.Multiplayer = OneOf(value, "any", "any", "yes", "no"); break;
                    case "spot": c.Spot = value.Trim(); break;
                    case "starthash":
                    {
                        string h = value.Trim().ToLowerInvariant();
                        if (IsStateHash(h)) c.StartHash = h;
                        else if (h.Length > 0) c.Refused.Add("starthash must be the start state's SHA-256 (64 hex digits)");
                        break;
                    }
                    case "spawn": c.Spawn = PlaneSites.Find(value.Trim()) != null ? value.Trim() : ""; break;
                    case "start": c.Start = OneOf(value, StartByHand, StartByHand, StartNewGame); break;
                    case "clock":
                    {
                        string clock, why;
                        if (ParseClock(value, out clock, out why)) c.Clock = clock; else c.Refused.Add(why);
                        break;
                    }
                    case "end":
                    {
                        string end, why;
                        if (ParseEnd(value, out end, out why)) c.EndEvent = end; else c.Refused.Add(why);
                        break;
                    }
                    case "requires":
                    {
                        string v = value.Trim().ToLowerInvariant();
                        if (v == RequiresHundred) c.Requires = v;
                        else c.Refused.Add("requires: '" + OneLine(value ?? "").Trim() + "' is not a requirement - 100-percent");
                        break;
                    }
                    case "difficulty default":
                    {
                        string v = value.Trim().ToLowerInvariant();
                        if (Array.IndexOf(DefaultDifficulties, v) >= 0) c.DefaultDifficulty = v;
                        else if (v.Length > 0) c.Refused.Add("difficulty default: '" + OneLine(value ?? "").Trim() + "' is not a difficulty - creative, peaceful, normal or hard");
                        break;
                    }
                    case "antisplice": c.AntiSplice = value.Trim() != "off"; break;
                    case "amber": c.AmberAccepted = value.Trim() != "not accepted"; break;
                    case "src": c.Source = value.Trim(); break;
                    case "logcap":
                        int logs;
                        if (int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out logs) && logs > 0)
                            c.LogCap = Math.Min(LogCapMax, logs);
                        break;
                    case "banned": if (value.Trim().Length > 0) c.Banned.Add(value.Trim()); break;
                    case "rule": c.Rules.Add(value.TrimEnd()); break;
                }
            }
            list.RemoveAll(x => !ValidId(x.Id));
            return list;
        }

        public static string Format(IList<RunCategory> list)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                list[i].AppendTo(sb);
            }
            return sb.ToString();
        }

        public string Format()
        {
            StringBuilder sb = new StringBuilder();
            AppendTo(sb);
            return sb.ToString();
        }

        private void AppendTo(StringBuilder sb)
        {
            sb.Append("[category]\n");
            Line(sb, "id", Id);
            Line(sb, "name", Name);
            Line(sb, "version", Version.ToString());
            Line(sb, "status", Status);
            Line(sb, "difficulty", Difficulty);
            Line(sb, "creative", Creative);
            if (DefaultDifficulty.Length > 0) Line(sb, "difficulty default", DefaultDifficulty);
            Line(sb, "multiplayer", Multiplayer);
            if (Spot.Length > 0) Line(sb, "spot", Spot);
            if (StartHash.Length > 0) Line(sb, "starthash", StartHash);
            if (Spawn.Length > 0) Line(sb, "spawn", Spawn);
            if (Start != StartByHand) Line(sb, "start", Start);
            if (Clock != ClockFirstInput) Line(sb, "clock", Clock);
            if (EndEvent != DefaultEndEvent) Line(sb, "end", EndTrigger);
            if (Requires.Length > 0) Line(sb, "requires", Requires);
            Line(sb, "antisplice", AntiSplice ? "on" : "off");
            Line(sb, "amber", AmberAccepted ? "accepted" : "not accepted");
            for (int i = 0; i < Features.Length; i++)
            {
                string v;
                if (_features.TryGetValue(Features[i].Key, out v)) Line(sb, "feature " + Features[i].Key, v);
            }
            if (LogCap > 0) Line(sb, "logcap", LogCap.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < ItemCaps.Count; i++)
                Line(sb, "cap " + ItemName(ItemCaps[i].Key), ItemCaps[i].Value.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < Moves.Length; i++)
                if (MovePolicy(Moves[i].Key).Length > 0) Line(sb, "move " + Moves[i].Key, MovePolicy(Moves[i].Key));
            for (int i = 0; i < Banned.Count; i++) Line(sb, "banned", Banned[i]);
            for (int i = 0; i < Rules.Count; i++) Line(sb, "rule", Rules[i]);
            if (Source.Length > 0) Line(sb, "src", Source);
        }

        private static void Line(StringBuilder sb, string key, string value)
        {
            sb.Append(key).Append(" = ").Append(OneLine(value)).Append('\n');
        }

        /// Text as one line of the format (newlines and control characters out).
        public static string OneLine(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++) sb.Append(char.IsControl(s[i]) ? ' ' : s[i]);
            return sb.ToString();
        }

        /// Ids are lowercase letters, digits and dashes, 1-60.
        public static bool ValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 60) return false;
            for (int i = 0; i < id.Length; i++)
            {
                char ch = id[i];
                if (!(ch >= 'a' && ch <= 'z') && !(ch >= '0' && ch <= '9') && ch != '-') return false;
            }
            return true;
        }

        /// "Any% (No Explosive Glitch) - Normal" -> "any-no-explosive-glitch-normal".
        public static string Slug(string name)
        {
            StringBuilder sb = new StringBuilder();
            bool dash = false;
            foreach (char raw in (name ?? "").ToLowerInvariant())
            {
                char ch = raw == '%' ? ' ' : raw;
                if ((ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9')) { if (dash && sb.Length > 0) sb.Append('-'); sb.Append(ch); dash = false; }
                else dash = true;
            }
            string s = sb.ToString();
            return s.Length > 60 ? s.Substring(0, 60).TrimEnd('-') : s;
        }

        /// The category a run spot names (`run = Any% - Normal`): by id, then by name.
        public static RunCategory Find(IList<RunCategory> list, string idOrName)
        {
            if (list == null || string.IsNullOrEmpty(idOrName)) return null;
            string want = idOrName.Trim();
            for (int i = 0; i < list.Count; i++) if (list[i].Id == want) return list[i];
            for (int i = 0; i < list.Count; i++)
                if (string.Equals(list[i].Name, want, StringComparison.OrdinalIgnoreCase)) return list[i];
            return null;
        }

        /// A start state's SHA-256 as `starthash` holds it: 64 lower-case hex digits.
        public static bool IsStateHash(string s)
        {
            if (s == null || s.Length != 64) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (!((ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f'))) return false;
            }
            return true;
        }

        private static string OneOf(string value, string fallback, params string[] allowed)
        {
            string v = value.Trim().ToLowerInvariant();
            for (int i = 0; i < allowed.Length; i++) if (allowed[i] == v) return v;
            return fallback;
        }

        private static string Capital(string s)
        {
            return s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
        }
    }
}
