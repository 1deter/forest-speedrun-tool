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
            new[] { "the test bridge is on", "Test bridge on" },
            new[] { "a game cheat is on", "Game cheat on" },
            new[] { "practice action during the run", "Practice tool used" },
        };

        // What fixes it, for the PLAY warning box (only reasons known before a run).
        private static readonly string[][] Fixes =
        {
            new[] { AttemptFormat.ModApiFlag, "REMOVE MODAPI AND RESTART THE GAME" },
            new[] { ExternalMods.FlagPrefix, "REMOVE IT AND RESTART THE GAME" },
            new[] { "the test bridge is on", "THE DEV BUILD'S BRIDGE: USE A RELEASE" },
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

        /// The code box's second line: "RUN 3" and, once flagged, " - NOT VALID".
        public static string Sub(int attempt, bool flagged)
        {
            string run = "RUN " + attempt.ToString(CultureInfo.InvariantCulture);
            return flagged ? run + " - " + NotValid : run;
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
            List<string> flags = new List<string>();
            if (modApi) flags.Add(AttemptFormat.ModApiFlag);
            if (!string.IsNullOrEmpty(mods)) flags.Add(ExternalMods.Flag(mods));
            if (bridgeOnAndLocked) flags.Add("the test bridge is on");
            return flags;
        }
    }
}
