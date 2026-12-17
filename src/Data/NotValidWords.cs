using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Why a run is not valid, in a runner's few words (author, 2026-12-13,
    // T-0740; mock docs/mocks/T-0712-hud.html rev 3). Run mode's flags are
    // full sentences for the report ("the game's speed was changed (time
    // scale 2)"); the HUD has room for a few words:
    //   - the code box's third line: the newest reason, capitals, cut to the
    //     box's width (Box);
    //   - the PLAY warning box: each reason known before the run and what
    //     fixes it (Words, Fix);
    //   - the results panel: every reason and when it happened (Words, When).
    // The report keeps the full text. Pure; tested.
    // ------------------------------------------------------------------
    public static class NotValidWords
    {
        /// Run mode's flags whose words live here, so the words below match
        /// the code that raises them (Core/RunMode, Modules/RunModeModule).
        public const string BridgeFlag = "the test bridge is on";
        public static string CheatFlag(string cheat) { return "a game cheat is on: " + cheat; }
        public static string PracticeFlag(string reason) { return "practice action during the run: " + reason; }

        /// The code box's second line once a flag is up.
        public const string NotValid = "NOT VALID";

        /// Characters the code box's third line holds at most (the six-
        /// character code at its size is about this many at a third of it).
        public const int BoxChars = 20;

        // The flag's start -> its few words (sentence case). First match wins.
        private static readonly string[][] Known =
        {
            new[] { AttemptFormat.ModApiFlag, "ModAPI loaded" },
            new[] { ExternalMods.FlagPrefix, "Mods loaded" },
            new[] { "other code loaded during the attempt", "Mods loaded mid-run" },
            new[] { "other code changed during the attempt", "Mods changed mid-run" },
            new[] { "the game's speed was changed", "Game speed changed" },
            new[] { "the game's clock ran faster", "Game clock sped up" },
            new[] { "the game's clock was locked", "Game clock locked" },
            new[] { "the player's run speed was changed", "Run speed changed" },
            new[] { "the game's movement values were changed", "Movement changed" },
            new[] { "the run spot's start state", "Wrong start save" },
            new[] { BridgeFlag, "Test bridge on" },
            new[] { "a game cheat is on", "Game cheat on" },
            new[] { "practice action during the run", "Practice tool used" },
            // The report's own NOT OK lines that are no run flag (FromReport).
            new[] { "The game's code is not the Steam game's", "Game code changed" },
            new[] { "The game's code could not be checked", "Game code not checked" },
        };

        // What fixes it, for the PLAY warning box (only reasons known before a run).
        private static readonly string[][] Fixes =
        {
            new[] { AttemptFormat.ModApiFlag, "REMOVE MODAPI AND RESTART THE GAME" },
            new[] { ExternalMods.FlagPrefix, "REMOVE IT AND RESTART THE GAME" },
            new[] { BridgeFlag, "THE DEV BUILD'S BRIDGE: USE A RELEASE" },
            new[] { "a game cheat is on", "TURN IT OFF FIRST" },
        };

        /// The few words for a flag, sentence case ("Game speed changed");
        /// an unknown flag is its own short form (HudLines.HudReason).
        public static string Words(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return "";
            for (int i = 0; i < Known.Length; i++)
                if (flag.StartsWith(Known[i][0], StringComparison.Ordinal)) return Known[i][1];
            string r = HudLines.HudReason(flag);
            return r.Length == 0 ? r : char.ToUpperInvariant(r[0]) + r.Substring(1);
        }

        /// The words with what the flag names after its colon, for the
        /// results panel and the warning box ("Mods loaded: UltimateCheatmenu").
        public static string Detail(string flag)
        {
            string w = Words(flag);
            if (string.IsNullOrEmpty(flag)) return w;
            int colon = flag.IndexOf(": ", StringComparison.Ordinal);
            if (colon < 0) return w;
            string rest = flag.Substring(colon + 2).Trim();
            return rest.Length == 0 ? w : w + ": " + rest;
        }

        /// The code box's third line: capitals, never longer than max
        /// characters (cut with "..").
        public static string Box(string flag, int max)
        {
            string w = Words(flag).ToUpperInvariant();
            if (max < 4 || w.Length <= max) return w;
            return w.Substring(0, max - 2).TrimEnd() + "..";
        }

        /// The code box's second line: none while the run is valid, NOT VALID
        /// once flagged. No run number (author, 2026-12-16, T-0712 round 4,
        /// T-0779): the attempts count is the finish panel's and an Edit HUD value.
        public static string Sub(bool flagged)
        {
            return flagged ? NotValid : "";
        }

        /// The code box's second line between attempts (audit r3 I-0263): what
        /// the next attempt takes, in capitals with the bound key ("F7 STARTS A
        /// NEW RUN"; a run spot: "F7 RESTARTS THE RUN"); no key bound: none.
        public static string NextRun(string keyName, bool newGame)
        {
            string words = newGame ? "STARTS A NEW RUN" : "RESTARTS THE RUN";
            if (string.IsNullOrEmpty(keyName)) return "";
            return keyName.ToUpperInvariant() + " " + words;
        }

        /// The bind that starts the next attempt (checker on T-0866): the run file's
        /// run.startNewGame (a new game or the run spot) while official runs are
        /// allowed; with the practice file loaded its practice.goToSpot.
        public static string NextRunKey(bool officialRunsAllowed)
        {
            return officialRunsAllowed ? "run.startNewGame" : "practice.goToSpot";
        }

        /// What fixes a reason known before the run ("" when nothing does).
        public static string Fix(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return "";
            for (int i = 0; i < Fixes.Length; i++)
                if (flag.StartsWith(Fixes[i][0], StringComparison.Ordinal)) return Fixes[i][1];
            return "";
        }

        /// When a flag came, for the results panel: a flag the session
        /// brought (ModAPI, mods) or one before the clock ran is FROM THE
        /// START; else the run's time ("AT 1:27").
        public static string When(bool session, long timerMs)
        {
            if (session || timerMs <= 0) return "FROM THE START";
            long s = timerMs / 1000, h = s / 3600, m = s / 60 % 60, sec = s % 60;
            CultureInfo c = CultureInfo.InvariantCulture;
            string t = h > 0 ? h.ToString(c) + ":" + m.ToString("00", c) : m.ToString(c);
            return "AT " + t + ":" + sec.ToString("00", c);
        }

        /// The flags a run would start with, known before PLAY (the warning
        /// box): ModAPI, other mods, the Dev build's test bridge when the
        /// category locks it. Run mode's own Begin adds the first two.
        public static List<string> BeforeRun(bool modApi, string mods, bool bridgeOnAndLocked)
        {
            return BeforeRun(modApi, mods, bridgeOnAndLocked, null);
        }

        /// With the game's cheats on right now (Game/RunIntegrity.ReadCheats):
        /// each would be flagged once the attempt runs.
        public static List<string> BeforeRun(bool modApi, string mods, bool bridgeOnAndLocked, IList<string> cheats)
        {
            List<string> flags = new List<string>();
            if (modApi) flags.Add(AttemptFormat.ModApiFlag);
            if (!string.IsNullOrEmpty(mods)) flags.Add(ExternalMods.Flag(mods));
            if (bridgeOnAndLocked) flags.Add(BridgeFlag);
            if (cheats != null) for (int i = 0; i < cheats.Count; i++) flags.Add(CheatFlag(cheats[i]));
            return flags;
        }

        /// The results panel's reasons for an attempt's flags, in order: a
        /// second mods flag (a mod turned up mid-run; flags only grow) says so.
        public static List<string> Reasons(IList<string> flags)
        {
            List<string> r = new List<string>();
            if (flags == null) return r;
            bool mods = false;
            for (int i = 0; i < flags.Count; i++)
            {
                string f = flags[i] ?? "";
                if (f.StartsWith(ExternalMods.FlagPrefix, StringComparison.Ordinal))
                {
                    string names = f.Substring(ExternalMods.FlagPrefix.Length).Trim();
                    r.Add((mods ? "Mods loaded mid-run" : "Mods loaded") + (names.Length > 0 ? ": " + names : ""));
                    mods = true;
                }
                else r.Add(Detail(f));
            }
            return r;
        }

        /// The report's NOT OK findings (without the "NOT OK  " word) that no
        /// flag already says: the game's own code changed or not checked. The
        /// rest (cheats, other mods, patchers, foreign code) are flags.
        public static List<string> FromReport(IList<string> notOk)
        {
            List<string> r = new List<string>();
            if (notOk == null) return r;
            for (int i = 0; i < notOk.Count; i++)
            {
                string f = notOk[i] ?? "";
                if (f.StartsWith("The game's code", StringComparison.Ordinal)) r.Add(Words(f));
            }
            return r;
        }
    }
}
