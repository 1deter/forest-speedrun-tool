using System;

namespace ForestOverlay.Data
{
    /// The one-click switch between the run tool (Race profile) and the
    /// practice tool (Practice profile) in the Updates tab (T-0562): what the
    /// button says, whether the practice file must be fetched first, what the
    /// confirm says. Pure; tested. Wording: placeholder, the author reviews
    /// it at a milestone (docs/decisions.md *Refactor and race build*).
    public enum SwitchOffer { ToRun, ToPractice, GetPractice, None }

    public static class ProfileSwitch
    {
        /// Steam's id for The Forest, for the relaunch.
        public const string SteamAppId = "242760";
        public const string RelaunchUrl = "steam://rungameid/" + SteamAppId;
        /// Where Steam keeps the app's Running flag (1 while it counts the
        /// game as running, the game's child processes included).
        public const string SteamAppKey = @"HKCU\Software\Valve\Steam\Apps\" + SteamAppId;

        /// The tool actually running: the run tool unless the practice file
        /// is loaded - the Practice profile without it (not installed,
        /// another version, failed) runs as the run tool (T-0637).
        public static bool RunToolRunning(bool raceProfile, bool packLoaded)
        {
            return raceProfile || !packLoaded;
        }

        /// What the Updates tab offers (T-0637): the practice tool running ->
        /// switch to the run tool; the run tool running -> get the practice
        /// file when it is missing or another version, else switch to it;
        /// nothing when the file is there but did not load (failed, another
        /// build): a restart comes back the same, so the tab shows why instead.
        public static SwitchOffer Offer(bool raceProfile, PackState state, bool sameVersion)
        {
            if (!RunToolRunning(raceProfile, state == PackState.Loaded)) return SwitchOffer.ToRun;
            if (state == PackState.Failed || state == PackState.OtherBuild) return SwitchOffer.None;
            return NeedsDownload(state, sameVersion) ? SwitchOffer.GetPractice : SwitchOffer.ToPractice;
        }

        public static string NotLoadedText(string error)
        {
            return "The practice file is there but did not load (" + (string.IsNullOrEmpty(error) ? "no reason given" : error) +
                   "); the run tool is running.";
        }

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

        /// The batch file that relaunches the game (T-0562, T-0606). The game
        /// hands it to explorer (`explorer.exe <file>`) so that it is not the
        /// game's child: Steam counts the app as running while any child of
        /// the game lives and drops a launch asked meanwhile, and the game's
        /// environment carries DOORSTOP_DISABLE=TRUE (Doorstop sets it for
        /// child processes), which starts a game without the plugin (both
        /// proved live 2026-12-09, docs/game-notes.md *Restarting the game*).
        /// It reopens itself minimized, clears the Doorstop variables anyway,
        /// waits (up to a minute) until process `pid` is gone, then until
        /// Steam no longer marks the app running (up to 15 s), asks Steam to
        /// start it, and starts the exe itself only when the game is not up
        /// 90 s later, or when Steam is not running 10 s after the ask.
        /// Deletes itself. CRLF on every OS; the caller writes it as UTF-8
        /// without a BOM, read after `chcp 65001` (a non-ASCII exe path).
        public static string RelaunchScript(int pid, string exePath)
        {
            string exe = exePath ?? "";
            string name, dir;
            SplitWindowsPath(exe, out dir, out name);
            string[] lines = new string[]
            {
                "@echo off",
                "chcp 65001 >nul",
                "if not \"%~1\"==\"min\" (start \"\" /min cmd /c \"\"%~f0\" min\" & exit /b)",
                "set DOORSTOP_DISABLE=",
                "set DOORSTOP_INITIALIZED=",
                "set DOORSTOP_INVOKE_DLL_PATH=",
                "set DOORSTOP_PROCESS_PATH=",
                "set DOORSTOP_MANAGED_FOLDER_DIR=",
                "set DOORSTOP_DLL_SEARCH_DIRS=",
                "set n=0",
                ":wait",
                "tasklist /fi \"PID eq " + pid + "\" /nh | find \" " + pid + " \" >nul",
                "if errorlevel 1 goto gone",
                "set /a n+=1",
                "if %n% geq 60 goto gone",
                "ping -n 2 127.0.0.1 >nul",
                "goto wait",
                ":gone",
                "set n=0",
                ":idle",
                "reg query \"" + SteamAppKey + "\" /v Running 2>nul | find \"0x1\" >nul",
                "if errorlevel 1 goto steam",
                "set /a n+=1",
                "if %n% geq 15 goto steam",
                "ping -n 2 127.0.0.1 >nul",
                "goto idle",
                ":steam",
                "start \"\" " + RelaunchUrl,
                "set n=0",
                ":up",
                "ping -n 2 127.0.0.1 >nul",
                "tasklist /fi \"IMAGENAME eq " + name + "\" /nh | find /i \"" + name + "\" >nul",
                "if not errorlevel 1 goto done",
                "set /a n+=1",
                "if %n% equ 10 (tasklist /fi \"IMAGENAME eq steam.exe\" /nh | find /i \"steam.exe\" >nul || goto exe)",
                "if %n% geq 90 goto exe",
                "goto up",
                ":exe",
                "cd /d \"" + dir + "\"",
                "start \"\" \"" + exe + "\"",
                ":done",
                "del \"%~f0\"",
                ""
            };
            return string.Join("\r\n", lines);
        }

        /// A Windows path's folder and file name, split at the last \ or /
        /// (System.IO.Path does not split at \ off Windows: CI runs Linux).
        /// A drive root keeps its backslash ("C:\").
        public static void SplitWindowsPath(string path, out string dir, out string name)
        {
            path = path ?? "";
            int cut = path.LastIndexOfAny(new char[] { '\\', '/' });
            name = cut < 0 ? path : path.Substring(cut + 1);
            dir = cut < 0 ? "" : path.Substring(0, cut);
            if (dir.Length == 2 && dir[1] == ':') dir += "\\";
        }
    }
}
