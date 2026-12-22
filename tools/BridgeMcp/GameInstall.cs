using System;
using System.Collections.Generic;
using System.IO;

namespace ForestOverlay.BridgeMcp
{
    // ------------------------------------------------------------------
    // Which install this server drives, and which TheForest.exe is that
    // install's (T-0641: several games at once). A checkout aimed at a test
    // copy holds `.forest-root` in its top folder: line 1 the game folder
    // (scripts/game_root.py, scripts/game-copy.py). No file = the author's
    // install, as before.
    // ------------------------------------------------------------------
    internal static class GameInstall
    {
        public const string RootFile = ".forest-root";
        public const string CopyMarker = "forest-test-copy.txt";

        /// The game folder the checkout's .forest-root names, or null.
        public static string RootFromFile(string checkout)
        {
            if (checkout == null) return null;
            string path = Path.Combine(checkout, RootFile);
            if (!File.Exists(path)) return null;
            foreach (string line in File.ReadAllLines(path))
                if (line.Trim().Length > 0) return line.Trim();
            return null;
        }

        /// A test copy: Steam only starts its own install, so a copy is started from its exe.
        public static bool IsCopy(string root) { return File.Exists(Path.Combine(root, CopyMarker)); }

        /// The process of the install at `root`: pid 0 when none runs. `folder`
        /// is each process's own folder, null when Windows would not say. Such
        /// a process counts only when it is the single one and the install is
        /// not a copy: `game close` must never close somebody else's game.
        public static int Pick(IList<(int pid, string folder)> running, string root, bool isCopy)
        {
            foreach (var p in running)
                if (p.folder != null && SameFolder(p.folder, root)) return p.pid;
            if (!isCopy && running.Count == 1 && running[0].folder == null) return running[0].pid;
            return 0;
        }

        /// A game of another folder runs. Steam counts any of them as The
        /// Forest and then does not start its own install (PC, 2026-12-22).
        public static bool OtherRuns(IList<(int pid, string folder)> running, string root, bool isCopy)
        {
            int mine = Pick(running, root, isCopy);
            foreach (var p in running)
                if (p.pid != mine) return true;
            return false;
        }

        public static bool SameFolder(string a, string b)
        {
            return string.Equals(Full(a), Full(b), StringComparison.OrdinalIgnoreCase);
        }

        // Links resolved at every level: FOREST_ROOT may go through a junction,
        // while Windows names a process by its real folder.
        private static string Full(string path)
        {
            string full = Path.GetFullPath(path);
            string at = Path.GetPathRoot(full);
            foreach (string part in full.Substring(at.Length).Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                                                                    StringSplitOptions.RemoveEmptyEntries))
            {
                at = Path.Combine(at, part);
                try { at = Directory.ResolveLinkTarget(at, true)?.FullName ?? at; }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return Path.TrimEndingDirectorySeparator(at);
        }
    }
}
