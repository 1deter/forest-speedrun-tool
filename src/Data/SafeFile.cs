using System;
using System.IO;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A text file replaced so a crash mid-write cannot leave it half
    // written (T-0217: the Practice spot file is written on every edit
    // now). No BepInEx or Unity here, so it is tested against real temp
    // folders, as patcher/PendingSwap is.
    //
    //   1. the new text   -> <file>.tmp   (the old file untouched)
    //   2. <file>         -> <file>.bak
    //   3. <file>.tmp     -> <file>
    //   4. <file>.bak deleted
    //
    // Delete + Move, as the savestate writer and the updater do: those
    // already run on the game's Mono; File.Replace is not proved there.
    // Recover puts the newest whole copy back after a crash at any step:
    // a .bak exists only once the .tmp is complete, so a .tmp beside a
    // .bak is whole, and a lone .tmp beside its file is a broken step 1.
    //
    // A write that throws has changed nothing, one that returns is on disk
    // (T-1562: a read-only file was swapped, then its .bak could not be
    // deleted - "not saved" was said of a saved file). So a read-only file
    // is refused before anything moves, and a .bak left in step 4 is not a
    // failure: the next write or Recover takes it.
    // ------------------------------------------------------------------
    public static class SafeFile
    {
        public const string TempSuffix = ".tmp";
        public const string BackupSuffix = ".bak";

        public static void WriteAllText(string path, string text, Encoding encoding)
        {
            string tmp = path + TempSuffix;
            string bak = path + BackupSuffix;

            RefuseReadOnly(path);

            try { File.WriteAllText(tmp, text, encoding); }
            catch (Exception)
            {
                try { File.Delete(tmp); } catch (Exception) { }   // half a copy on a full disk helps nobody
                throw;
            }

            if (File.Exists(path))
            {
                try
                {
                    if (File.Exists(bak)) Drop(bak);
                    File.Move(path, bak);
                }
                catch (Exception)
                {
                    try { File.Delete(tmp); } catch (Exception) { }
                    throw;
                }
            }

            try { File.Move(tmp, path); }
            catch (Exception)
            {
                // The old copy goes back rather than leaving no file.
                if (!File.Exists(path) && File.Exists(bak)) File.Move(bak, path);
                throw;
            }

            try { if (File.Exists(bak)) Drop(bak); }
            catch (Exception) { }   // the new file is in place: written
        }

        /// Deletes the file with what a write left beside it: a .bak still there
        /// would be put back as the file by the next Recover. For a caller that
        /// has read the file: on an Unfinished one the .bak is the content.
        public static void Delete(string path)
        {
            RefuseReadOnly(path);
            if (File.Exists(path + TempSuffix)) Drop(path + TempSuffix);
            if (File.Exists(path + BackupSuffix)) Drop(path + BackupSuffix);
            if (File.Exists(path)) File.Delete(path);
        }

        // Moving a read-only file away works on Windows: it is asked first.
        private static void RefuseReadOnly(string path)
        {
            if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReadOnly) != 0)
                throw new UnauthorizedAccessException("the file is read-only: " + path);
        }

        // A leftover of ours, also one an older version left read-only.
        private static void Drop(string leftover)
        {
            FileAttributes a = File.GetAttributes(leftover);
            if ((a & FileAttributes.ReadOnly) != 0) File.SetAttributes(leftover, a & ~FileAttributes.ReadOnly);
            File.Delete(leftover);
        }

        /// The file (ending in `extension`) that a leftover .tmp or .bak belongs to; null for any other file.
        public static string TargetOf(string leftover, string extension)
        {
            string suffix = leftover.EndsWith(extension + TempSuffix, StringComparison.OrdinalIgnoreCase) ? TempSuffix
                          : leftover.EndsWith(extension + BackupSuffix, StringComparison.OrdinalIgnoreCase) ? BackupSuffix : null;
            return suffix == null ? null : leftover.Substring(0, leftover.Length - suffix.Length);
        }

        /// The file is missing and its only whole copy is the .bak: Recover has
        /// to go through before it is read, or its content is written over.
        public static bool Unfinished(string path)
        {
            return !File.Exists(path) && File.Exists(path + BackupSuffix);
        }

        /// Recover for a caller about to read the file: a leftover that cannot
        /// be removed beside a whole file does not stop it; a file still in
        /// pieces does (the exception goes on).
        public static string RecoverToRead(string path)
        {
            try { return Recover(path); }
            catch (Exception)
            {
                if (Unfinished(path)) throw;
                return "";
            }
        }

        /// Tidies what a crash mid-write left beside `path`. Returns what
        /// it did ("" for nothing), for the caller's log line.
        public static string Recover(string path)
        {
            string tmp = path + TempSuffix;
            string bak = path + BackupSuffix;
            bool hasTmp = File.Exists(tmp), hasBak = File.Exists(bak);
            if (!hasTmp && !hasBak) return "";

            if (!File.Exists(path))
            {
                if (hasTmp && hasBak)
                {
                    // Crashed between steps 2 and 3: the .tmp is whole and newer.
                    File.Move(tmp, path);
                    Drop(bak);
                    return "finished an interrupted write";
                }
                if (hasBak)
                {
                    File.Move(bak, path);
                    return "put the previous copy back";
                }
                // A first write that never finished: nothing older to lose.
                File.Delete(tmp);
                return "dropped an unfinished first write";
            }

            // The file is whole: crashed in step 1 (the .tmp may be cut
            // short) or step 4 (the .bak is the older copy).
            if (hasTmp) File.Delete(tmp);
            if (hasBak) Drop(bak);
            return "removed a leftover " + (hasTmp ? TempSuffix : BackupSuffix);
        }
    }
}
