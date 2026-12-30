using System;
using System.Globalization;
using System.IO;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The run reports this computer kept (config/ForestOverlay/run-reports/,
    // written by Modules/RunModeModule): one attempt's, by its id, and the
    // difficulty it was played on, for the speedrun.com box (T-1033).
    // Apart from RunReport, which the website is built from.
    // ------------------------------------------------------------------
    public static class RunReportFiles
    {
        /// The difficulty to show for a run: the category's own, or, for one played on any (or on either of two), what this run was played on
        /// ("Hard Survival"). "" when neither says.
        public static string DifficultyWord(string category, RunReport played)
        {
            if (!string.IsNullOrEmpty(category) && category != "any" && category != RunCategory.NormalOrHard) return char.ToUpperInvariant(category[0]) + category.Substring(1);
            if (played == null) return "";
            if (played.NewGameDifficulty.Length > 0) return RunsBoard.DifficultyName(played.NewGameDifficulty);
            return played.Creative ? "Creative" : RunsBoard.DifficultyName(played.Difficulty);
        }

        private const int FindMost = 500;   // files opened at most: every restart leaves one
        private const int HeadLines = 12;   // the id is among a report's first lines; the rest is read for the one that has it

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
                if (HasLine(files[i], want)) return RunReport.Parse(File.ReadAllText(files[i]));
            }
            return null;
        }

        private static bool HasLine(string file, string want)
        {
            using (StreamReader r = new StreamReader(file))
            {
                for (int i = 0; i < HeadLines; i++)
                {
                    string line = r.ReadLine();
                    if (line == null) return false;
                    if (line == want) return true;
                }
            }
            return false;
        }
    }
}
