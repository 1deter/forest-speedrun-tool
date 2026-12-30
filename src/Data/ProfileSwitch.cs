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

        /// Set in the environment of a game the relaunch script started itself with Steam's ids:
        /// that game says so at the title when it has no Steam (StartedWithoutSteam).
        public const string RelaunchVariable = "FORESTOVERLAY_RELAUNCH";
        public const string RelaunchByExe = "exe";
        /// The script's own arguments for its two windows: the game is not running, the old one never closed.
        private const string LostArgument = "lost", HungArgument = "hung";

        /// The notice of a relaunched game with no Steam: it reads another saves folder, so the
        /// runner's slots look empty.
        public const string WithoutSteamWhat = "STARTED WITHOUT STEAM";
        public const string WithoutSteamWhy = "your saves don't show, close the game, restart Steam and start it there";

        /// Whether that notice is due: the script started this game (`relaunch` = the variable's
        /// value) and the game says Steam is not there. Unknown (null) shows nothing.
        public static bool StartedWithoutSteam(string relaunch, bool? steam)
        {
            return relaunch == RelaunchByExe && steam == false;
        }

        /// The log line of a game the script started itself.
        public static string RelaunchedLine(bool? steam)
        {
            return "Update: the restart started the game itself, not through Steam; Steam in the game: " +
                   (steam == null ? "unknown" : steam.Value ? "yes" : "NO (the saves folder is another one)") + ".";
        }

        /// Where the game finds a running Steam: `pid` is 0 while no Steam is there for it.
        public const string SteamProcessKey = @"HKCU\Software\Valve\Steam\ActiveProcess";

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

        /// The grey line under the Tool row when the practice file is there
        /// but did not load (T-0637): PRACTICE is dim, this says why.
        public static string NotLoadedText(string error)
        {
            return "The practice file did not load: " + (string.IsNullOrEmpty(error) ? "no reason given" : error);
        }

        /// The switch box (T-0760, docs/mocks/T-0712-updates.html): its title.
        public static string BoxTitle(bool toRace)
        {
            return toRace ? "Switch to the run tool" : "Switch to the practice tool";
        }

        /// The box's ENTER answer: the download is said here, not in a line of its own.
        public static string BoxGo(bool toRace, bool needsDownload)
        {
            return !toRace && needsDownload ? "DOWNLOAD AND RESTART" : "RESTART";
        }

        /// The box's dim lines; "Your run ends" is the caller's red line (runActive).
        public static string BoxLines(bool toRace)
        {
            return toRace ? "The game restarts" : "The game restarts\nNo official runs while it is loaded";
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
        /// Steam no longer marks the app running (up to 15 s), and asks Steam
        /// to start it. It starts the exe itself when
        ///  - Steam still marks the closed game running after those 15 s: Steam
        ///    refuses every start then ("Game already running") until it is
        ///    restarted, so it is not asked (T-1750). A game the runner started
        ///    by hand meanwhile is left alone;
        ///  - the game is not up 90 s after the ask;
        ///  - Steam is not running 10 s after the ask.
        /// In the first two the exe gets SteamAppId / SteamGameId, as Steam
        /// gives them: without them (or a steam_appid.txt, which is never
        /// written) the game asks Steam again, is refused and ends. In the
        /// third it does not: the game then starts Steam by itself, and with
        /// them it would run without Steam and read another saves folder.
        /// Nor does it get RelaunchVariable, which that Steam would hand on to
        /// every later game.
        /// No exe start with the two variables while SteamProcessKey's pid is
        /// 0: that game would have no Steam and can miss the runner's saves, so
        /// the "not running" window opens instead (T-2645).
        /// After an exe start it watches until the game has been up for 20 s;
        /// not so within 60 s (180 s where the game has to start Steam), a
        /// window says what to do. An old game still there after the first
        /// minute gets its own window and nothing is started beside it.
        /// Deletes itself. CRLF on every OS; the caller writes it as UTF-8
        /// without a BOM, read after `chcp 65001` (a non-ASCII exe path).
        ///
        /// `hidden` (T-0990): a .vbs run by wscript started it with no
        /// window (RelaunchVbs), so the "reopen minimized" line is left out;
        /// without it (the fallback) the script reopens itself minimized.
        public static string RelaunchScript(int pid, string exePath, bool hidden = false)
        {
            string exe = exePath ?? "";
            string name, dir;
            SplitWindowsPath(exe, out dir, out name);
            string[] lines = new string[]
            {
                "@echo off",
                "chcp 65001 >nul",
                "if \"%~1\"==\"" + LostArgument + "\" goto saylost",
                "if \"%~1\"==\"" + HungArgument + "\" goto sayhung",
                hidden ? "rem started hidden" : "if not \"%~1\"==\"min\" (start \"\" /min cmd /c \"\"%~f0\" min\" & exit /b)",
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
                "if %n% geq 60 goto hung",
                "ping -n 2 127.0.0.1 >nul",
                "goto wait",
                ":hung",
                "start \"Forest Overlay\" cmd /c \"\"%~f0\" " + HungArgument + "\"",
                "exit /b",
                ":gone",
                "set w=180",
                "set n=0",
                ":idle",
                "reg query \"" + SteamAppKey + "\" /v Running 2>nul | find \"0x1\" >nul",
                "if errorlevel 1 goto steam",
                "set /a n+=1",
                "if %n% geq 15 goto stuck",
                "ping -n 2 127.0.0.1 >nul",
                "goto idle",
                ":stuck",
                "tasklist /fi \"IMAGENAME eq steam.exe\" /nh | find /i \"steam.exe\" >nul",
                "if errorlevel 1 goto steam",
                "tasklist /fi \"IMAGENAME eq " + name + "\" /nh | find /i \"" + name + "\" >nul",
                "if errorlevel 1 goto exe",
                "goto done",
                ":steam",
                "start \"\" " + RelaunchUrl,
                "set n=0",
                ":up",
                "ping -n 2 127.0.0.1 >nul",
                "tasklist /fi \"IMAGENAME eq " + name + "\" /nh | find /i \"" + name + "\" >nul",
                "if not errorlevel 1 goto done",
                "set /a n+=1",
                "if %n% equ 10 (tasklist /fi \"IMAGENAME eq steam.exe\" /nh | find /i \"steam.exe\" >nul || goto plain)",
                "if %n% geq 90 goto exe",
                "goto up",
                ":exe",
                "reg query \"" + SteamProcessKey + "\" /v pid 2>nul | find \"0x0\" >nul",
                "if not errorlevel 1 goto lost",
                "set SteamAppId=" + SteamAppId,
                "set SteamGameId=" + SteamAppId,
                "set " + RelaunchVariable + "=" + RelaunchByExe,
                "set w=60",
                ":plain",
                "cd /d \"" + dir + "\"",
                "start \"\" \"" + exe + "\"",
                "set n=0",
                "set s=0",
                ":watch",
                "ping -n 2 127.0.0.1 >nul",
                "set /a s+=1",
                "tasklist /fi \"IMAGENAME eq " + name + "\" /nh | find /i \"" + name + "\" >nul",
                "if errorlevel 1 set s=0",
                "if %s% geq 20 goto done",
                "set /a n+=1",
                "if %n% lss %w% goto watch",
                ":lost",
                "start \"Forest Overlay\" cmd /c \"\"%~f0\" " + LostArgument + "\"",
                "exit /b",
                ":sayhung",
                "echo.",
                "echo   The Forest did not close, so it was not restarted.",
                "echo.",
                "echo   1. End The Forest in Task Manager: Ctrl + Shift + Esc.",
                "echo   2. Start The Forest from your Steam library.",
                "goto say",
                ":saylost",
                "echo.",
                "echo   The Forest is not running after the restart.",
                "echo.",
                "echo   1. Close Steam: Steam menu, Exit.",
                "echo   2. Open Steam and start The Forest from your library.",
                ":say",
                "echo.",
                "echo   Press any key to close this window.",
                "pause >nul",
                ":done",
                "del \"%~f0\"",
                ""
            };
            return string.Join("\r\n", lines);
        }

        /// The tiny script that starts the relaunch .cmd with no console
        /// window (T-0990): `wscript <file>.vbs` runs it with window style 0
        /// and deletes itself. The caller hands this file to explorer, and
        /// writes it with VbsBytes (UTF-16LE with a BOM, which wscript
        /// reads whatever the path holds). A quote in the path is doubled.
        public static string RelaunchVbs(string cmdPath)
        {
            string p = (cmdPath ?? "").Replace("\"", "\"\"");
            string[] lines = new string[]
            {
                "On Error Resume Next",
                "CreateObject(\"WScript.Shell\").Run \"\"\"" + p + "\"\"\", 0, False",
                "CreateObject(\"Scripting.FileSystemObject\").DeleteFile WScript.ScriptFullName",
                ""
            };
            return string.Join("\r\n", lines);
        }

        /// UTF-16LE with a BOM: the encoding wscript reads for a .vbs with a non-ASCII path.
        public static byte[] VbsBytes(string text)
        {
            byte[] body = new System.Text.UnicodeEncoding(false, false).GetBytes(text ?? "");
            byte[] all = new byte[body.Length + 2];
            all[0] = 0xFF; all[1] = 0xFE;
            System.Array.Copy(body, 0, all, 2, body.Length);
            return all;
        }

        /// Why the hidden .vbs route is NOT safe, or null when it is very
        /// likely to run. Inputs are plain values read by the caller (null =
        /// not found / not set): a missing wscript.exe or VBScript engine (vbscript.dll, its COM
        /// class), Windows Script Host
        /// switched off (Enabled = 0 under HKCU or HKLM), or a .vbs that does
        /// not open with wscript / cscript would leave the game closed and
        /// never reopened, so any of them means the .cmd route.
        public static string VbsRouteSkipReason(bool wscriptExists, bool vbscriptEngine, int? hostEnabledUser, int? hostEnabledMachine, string openCommand)
        {
            if (!wscriptExists) return "wscript.exe was not found";
            if (!vbscriptEngine) return "the VBScript engine is not installed";
            if (hostEnabledUser == 0 || hostEnabledMachine == 0) return "Windows Script Host is turned off";
            string c = (openCommand ?? "").ToLowerInvariant();
            if (c.Length == 0) return "the .vbs file type has no open command";
            if (c.IndexOf("wscript") < 0 && c.IndexOf("cscript") < 0) return "a .vbs file does not open with wscript";
            return null;
        }

        /// The tail of the route log line ("Update: relaunch route - ...").
        public static string RelaunchRouteLine(bool hidden, string skipReason)
        {
            if (hidden) return "the script runs hidden through wscript (no console window).";
            return "the script runs as a .cmd through explorer (" + (skipReason ?? "the .vbs could not be written") + ").";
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

    /// Where the Updates tab's switch box sits (T-0907; mock T-0712-updates .box, measured at 1920 x 1080):
    /// 640 px wide, its top at 400 px of the screen.
    public static class SwitchBox
    {
        /// 640 mock px in menu units.
        public static readonly float WidthUnits = MenuFrame.Units(640f);

        /// The box's top in the tab's area: the mock's 400 px from the screen's top, the area starting
        /// at the frame's ContentTop plus the tab's body offset; on a short area it centres (40 %).
        public static float Top(float areaH, float boxH, float bodyTop)
        {
            float top = MenuFrame.Units(400f) - MenuFrame.ContentTop - bodyTop;
            if (top < 0f || top + boxH > areaH) top = (areaH - boxH) * 0.4f;
            return top < 0f ? 0f : top;
        }
    }
}
