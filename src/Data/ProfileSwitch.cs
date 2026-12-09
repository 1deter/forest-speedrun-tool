using System;

namespace ForestOverlay.Data
{
    /// The one-click switch between the run tool (Race profile) and the
    /// practice tool (Practice profile) in the Updates tab (T-0562): what the
    /// button says, whether the practice file must be fetched first, what the
    /// confirm says. Pure; tested. Wording: placeholder, the author reviews
    /// it at a milestone (docs/decisions.md *Refactor and race build*).
    public static class ProfileSwitch
    {
        /// Steam's id for The Forest, for the relaunch.
        public const string SteamAppId = "242760";
        public const string RelaunchUrl = "steam://rungameid/" + SteamAppId;

        public static string Current(bool race)
        {
            return race ? "Run tool (official runs, no practice tools)"
                        : "Practice tool (every tool, no official runs)";
        }

        public static string ButtonText(bool race, bool needsDownload)
        {
            if (!race) return "Switch to the run tool";
            return needsDownload ? "Get the practice tool" : "Switch to the practice tool";
        }

        /// Whether the practice file must be downloaded before switching to
        /// it: not installed, or left at another version. A file that failed
        /// to load or is another build is not replaced by a release one.
        public static bool NeedsDownload(PackState s, bool sameVersion)
        {
            if (s == PackState.NotInstalled || s == PackState.OtherVersion) return true;
            if (s == PackState.RaceProfile) return !sameVersion;
            return false;
        }

        public static string ConfirmText(bool toRace, bool needsDownload, bool runActive)
        {
            string s = "This restarts the game";
            if (!toRace && needsDownload) s += " after downloading the practice file";
            s += " in the " + (toRace ? "run tool" : "practice tool") + ". Your settings stay.";
            if (runActive) s += " Your run in progress ends.";
            return s;
        }

        public static string LogLine(bool toRace, bool downloaded, bool runActive)
        {
            return "Profile switch: to " + (toRace ? "Race" : "Practice") +
                   (downloaded ? " (practice file downloaded first)" : "") +
                   (runActive ? ", a run was in progress" : "") + "; restarting the game through Steam.";
        }

        /// The cmd.exe arguments that wait for this game to exit and then
        /// start it through Steam: Steam would not launch a game still running.
        public static string RelaunchArguments(int waitSeconds)
        {
            return "/c ping -n " + (waitSeconds + 1) + " 127.0.0.1 >nul & start \"\" " + RelaunchUrl;
        }
    }
}
