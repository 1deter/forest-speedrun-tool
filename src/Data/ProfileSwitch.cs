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

        /// The batch file that relaunches the game: waits (up to a minute)
        /// until process `pid` is gone, starts it through Steam, and if it is
        /// not running 20 seconds later (Steam closed or unreachable) starts
        /// its exe directly. Deletes itself.
        public static string RelaunchScript(int pid, string exePath)
        {
            string name = System.IO.Path.GetFileName(exePath ?? "");
            string dir = System.IO.Path.GetDirectoryName(exePath ?? "") ?? "";
            string[] lines = new string[]
            {
                "@echo off",
                "set n=0",
                ":wait",
                "tasklist /fi \"PID eq " + pid + "\" /nh | find \" " + pid + " \" >nul",
                "if errorlevel 1 goto go",
                "set /a n+=1",
                "if %n% geq 60 goto go",
                "ping -n 2 127.0.0.1 >nul",
                "goto wait",
                ":go",
                "start \"\" " + RelaunchUrl,
                "ping -n 21 127.0.0.1 >nul",
                "tasklist /fi \"IMAGENAME eq " + name + "\" /nh | find /i \"" + name + "\" >nul",
                "if errorlevel 1 (cd /d \"" + dir + "\" & start \"\" \"" + exePath + "\")",
                "del \"%~f0\"",
                ""
            };
            return string.Join(Environment.NewLine, lines);
        }
    }
}
