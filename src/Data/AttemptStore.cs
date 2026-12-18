using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Persists attempts so a best time survives a restart, and so saved
    // run lines can be raced later.
    //
    // A line-oriented text format,
    // because these files are meant to be shareable and diffable, and
    // net35 has no framework JSON. One file per attempt, grouped in a
    // folder per anchor, so a folder is a "track" and can be zipped and
    // sent to someone else as-is.
    //
    // The file format itself is Data/AttemptFormat (pure, tested).
    // ------------------------------------------------------------------
    public sealed class AttemptStore
    {
        private readonly IDataLog _log;
        private readonly string _root;

        public string Root { get { return _root; } }

        public AttemptStore(IDataLog log, string configDirectory)
        {
            _log = log;
            _root = Path.Combine(configDirectory, "runs");
        }

        private string FolderFor(string anchorLabel)
        {
            return Path.Combine(_root, Sanitise(anchorLabel));
        }

        /// A spot's whole folder: its saved runs, started count, practice
        /// segments and unfinished attempts (the bridge's delspot, T-0500).
        /// Returns how many files went; -1 when it could not (logged).
        public int DeleteFolder(string anchorLabel)
        {
            try
            {
                string dir = FolderFor(anchorLabel);
                if (!Directory.Exists(dir)) return 0;
                int n = Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length;
                Directory.Delete(dir, true);
                return n;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not delete the saved runs of " + anchorLabel + ": " + ex.Message);
                return -1;
            }
        }

        /// Deletes the anchor's saved attempts for which `goes` is true, and nothing else in its folder
        /// (imported runs, started.txt, checkpoint-segments.txt stay). Returns how many files went;
        /// -1 when one could not be removed (logged).
        public int DeleteWhere(string anchorLabel, Predicate<Attempt> goes)
        {
            int n = 0;
            try
            {
                string dir = FolderFor(anchorLabel);
                if (!Directory.Exists(dir)) return 0;
                string[] files = Directory.GetFiles(dir, "*.run");
                for (int i = 0; i < files.Length; i++)
                {
                    Attempt a = Load(files[i]);
                    if (a == null || !goes(a)) continue;
                    File.Delete(files[i]);
                    n++;
                }
                return n;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not delete the attempts of " + anchorLabel + ": " + ex.Message);
                return -1;
            }
        }

        /// The files a spot's golds come from beside its saved runs: the checkpoint practice
        /// segments (checkpoint-segments.txt) and the unfinished runs (unfinished.txt). CLEAR TIMES
        /// clears them with the attempts (author, 2026-12-17, T-0840). Returns how many files went;
        /// -1 when one could not be removed (logged).
        public int ClearGolds(string anchorLabel)
        {
            int n = 0;
            try
            {
                string dir = FolderFor(anchorLabel);
                if (!Directory.Exists(dir)) return 0;
                for (int i = 0; i < GoldFiles.Length; i++)
                {
                    string path = Path.Combine(dir, GoldFiles[i]);
                    if (!File.Exists(path)) continue;
                    File.Delete(path);
                    n++;
                }
                return n;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not clear the golds of " + anchorLabel + ": " + ex.Message);
                return -1;
            }
        }

        /// Whether the spot has a golds' file (checkpoint segments, unfinished runs) to clear
        /// (T-0843: CLEAR TIMES is live for golds alone).
        public bool HasGolds(string anchorLabel) { return GoldsStamp(anchorLabel) > 0; }

        /// 0 with no golds' file; otherwise a number that changes when one is added to or
        /// removed (each file's length plus one), so TIMES reads the golds again (T-0844).
        public long GoldsStamp(string anchorLabel)
        {
            long stamp = 0;
            try
            {
                string dir = FolderFor(anchorLabel);
                if (!Directory.Exists(dir)) return 0;
                for (int i = 0; i < GoldFiles.Length; i++)
                {
                    FileInfo f = new FileInfo(Path.Combine(dir, GoldFiles[i]));
                    if (f.Exists) stamp += f.Length + 1;
                }
            }
            catch (Exception) { }
            return stamp;
        }

        // --- pinned attempts (T-0897): runs/<id>/pinned.txt, one run file name a line ---------------

        /// The file names of the spot's pinned attempts (empty with none).
        public HashSet<string> LoadPins(string anchorLabel)
        {
            HashSet<string> pins = new HashSet<string>();
            try
            {
                string path = Path.Combine(FolderFor(anchorLabel), "pinned.txt");
                if (File.Exists(path)) PinFile.Parse(File.ReadAllText(path), pins);
            }
            catch (Exception ex) { _log.LogWarning("Could not read the pinned attempts: " + ex.Message); }
            return pins;
        }

        /// Pins or unpins one run file (by its name); false (logged) when the file could not be written.
        public bool SetPinned(string anchorLabel, string fileName, bool pinned)
        {
            try
            {
                string dir = FolderFor(anchorLabel);
                HashSet<string> pins = LoadPins(anchorLabel);
                if (pinned) pins.Add(fileName); else pins.Remove(fileName);
                string path = Path.Combine(dir, "pinned.txt");
                if (pins.Count == 0) { if (File.Exists(path)) File.Delete(path); return true; }
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, PinFile.Write(pins));
                return true;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not write the pinned attempts of " + anchorLabel + ": " + ex.Message);
                return false;
            }
        }

        /// Rewrites one attempt's file without its recording (RecordingDrop.Strip, T-0915): the times stay.
        /// False (logged) when the file is missing or could not be rewritten.
        public bool DropRecording(Attempt attempt)
        {
            string path = FileFor(attempt);
            try
            {
                if (!File.Exists(path)) return false;
                string text = RecordingDrop.Strip(File.ReadAllLines(path, Encoding.UTF8));
                if (text == null) return false;
                SafeFile.WriteAllText(path, text, Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not drop the recording of " + Path.GetFileName(path) + ": " + ex.Message);
                return false;
            }
        }

        /// CLEAR TIMES takes the pins with the attempts they name.
        public void ClearPins(string anchorLabel)
        {
            try
            {
                string path = Path.Combine(FolderFor(anchorLabel), "pinned.txt");
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception ex) { _log.LogWarning("Could not clear the pinned attempts of " + anchorLabel + ": " + ex.Message); }
        }

        /// The golds' files ClearGolds removes.
        public static readonly string[] GoldFiles = { "checkpoint-segments.txt", "unfinished.txt" };

        public bool Save(Attempt attempt)
        {
            if (attempt == null || attempt.Samples.Count == 0) return false;

            try
            {
                string dir = FolderFor(attempt.AnchorLabel);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(FileFor(attempt), AttemptFormat.Write(attempt), Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not save attempt: " + ex.Message);
                return false;
            }
        }

        /// How many runs of this anchor were started (finished or not),
        /// kept in its folder as started.txt (v0.24.196; runners: failed
        /// attempts should count, as LiveSplit's do). -1 = not counted yet.
        public int Started(string anchorLabel)
        {
            try
            {
                string path = Path.Combine(FolderFor(anchorLabel), "started.txt");
                if (!File.Exists(path)) return -1;
                int n;
                return int.TryParse(File.ReadAllText(path).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : -1;
            }
            catch (Exception) { return -1; }
        }

        public void SetStarted(string anchorLabel, int count)
        {
            try
            {
                string dir = FolderFor(anchorLabel);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "started.txt"), count.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception ex) { _log.LogWarning("Could not count the attempt: " + ex.Message); }
        }

        /// Segments run live after a "Restart from checkpoint" (gold
        /// candidates, Data/CheckpointStates): checkpoint-segments.txt.
        public List<PracticeSegment> LoadPracticeSegments(string anchorLabel)
        {
            try
            {
                string path = Path.Combine(FolderFor(anchorLabel), "checkpoint-segments.txt");
                if (File.Exists(path)) return PracticeSegment.ParseAll(File.ReadAllText(path));
            }
            catch (Exception ex) { _log.LogWarning("Could not read checkpoint practice segments: " + ex.Message); }
            return new List<PracticeSegment>();
        }

        public void AddPracticeSegment(string anchorLabel, PracticeSegment segment)
        {
            try
            {
                string dir = FolderFor(anchorLabel);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "checkpoint-segments.txt"), segment.Write() + "\n");
            }
            catch (Exception ex) { _log.LogWarning("Could not keep the checkpoint practice segment: " + ex.Message); }
        }

        /// Runs that started and never finished (v0.24.204): one line each
        /// in unfinished.txt (Data/RunHistory). Empty when there are none.
        public List<UnfinishedAttempt> LoadUnfinished(string anchorLabel)
        {
            try
            {
                string path = Path.Combine(FolderFor(anchorLabel), "unfinished.txt");
                if (File.Exists(path)) return UnfinishedAttempt.ParseAll(File.ReadAllText(path));
            }
            catch (Exception ex) { _log.LogWarning("Could not read unfinished attempts: " + ex.Message); }
            return new List<UnfinishedAttempt>();
        }

        public void AddUnfinished(string anchorLabel, UnfinishedAttempt attempt)
        {
            try
            {
                string dir = FolderFor(anchorLabel);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "unfinished.txt"), attempt.Write() + "\n");
            }
            catch (Exception ex) { _log.LogWarning("Could not keep the unfinished attempt: " + ex.Message); }
        }

        /// The file Save writes the attempt to.
        public string FileFor(Attempt attempt)
        {
            return Path.Combine(FolderFor(attempt.AnchorLabel), AttemptFormat.FileName(attempt));
        }

        /// The anchor's .run files, oldest first (the names start with the
        /// time), none read - a list that parses one only when it is
        /// opened (the recorder's recordings, T-0344).
        public List<string> ListFiles(string anchorLabel)
        {
            List<string> files = new List<string>();
            try
            {
                string dir = FolderFor(anchorLabel);
                if (!Directory.Exists(dir)) return files;
                string[] paths = Directory.GetFiles(dir, "*.run");
                Array.Sort(paths, StringComparer.Ordinal);
                files.AddRange(paths);
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not list attempts: " + ex.Message);
            }
            return files;
        }

        /// One .run file read, or null (logged) when it cannot be.
        public Attempt LoadFile(string path)
        {
            return Load(path);
        }

        /// Deletes one attempt's file; false (logged) when it could not.
        public bool DeleteFile(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
                return true;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not delete " + Path.GetFileName(path) + ": " + ex.Message);
                return false;
            }
        }

        public List<Attempt> LoadAll(string anchorLabel)
        {
            List<Attempt> result = new List<Attempt>();

            try
            {
                string dir = FolderFor(anchorLabel);
                if (!Directory.Exists(dir)) return result;

                string[] files = Directory.GetFiles(dir, "*.run");
                for (int i = 0; i < files.Length; i++)
                {
                    Attempt a = Load(files[i]);
                    if (a != null) result.Add(a);
                }

                result.Sort(CompareByTime);
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not list attempts: " + ex.Message);
            }

            return result;
        }

        /// How many saved attempts count for `route` - what changing the
        /// route would retire. Reads only each file's header, not its
        /// samples. No route line counts as current, as in LoadAll's caller.
        public int CountOnRoute(string anchorLabel, string route)
        {
            int n = 0;
            try
            {
                string dir = FolderFor(anchorLabel);
                if (!Directory.Exists(dir)) return 0;

                string[] files = Directory.GetFiles(dir, "*.run");
                for (int i = 0; i < files.Length; i++)
                {
                    string r = RouteOf(files[i]);
                    if (r.Length == 0 || r == route) n++;
                }
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not count attempts: " + ex.Message);
            }
            return n;
        }

        /// How many attempt files the segment has, any route.
        public int CountFiles(string anchorLabel)
        {
            try
            {
                string dir = FolderFor(anchorLabel);
                return Directory.Exists(dir) ? Directory.GetFiles(dir, "*.run").Length : 0;
            }
            catch (Exception) { return 0; }
        }

        /// The saved attempt files' texts, oldest name first - for a
        /// segment export (Data/SegmentBundle).
        public List<string> RunTexts(string anchorLabel)
        {
            List<string> texts = new List<string>();
            try
            {
                string dir = FolderFor(anchorLabel);
                if (!Directory.Exists(dir)) return texts;
                string[] files = Directory.GetFiles(dir, "*.run");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < files.Length; i++) texts.Add(File.ReadAllText(files[i], Encoding.UTF8));
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not read attempts for export: " + ex.Message);
            }
            return texts;
        }

        /// Writes an imported attempt under its own name. False when a file
        /// of that name is there already (the same attempt) - never replaced.
        public bool ImportRun(string anchorLabel, string fileName, string text)
        {
            string dir = FolderFor(anchorLabel);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, Sanitise(fileName));
            if (File.Exists(path)) return false;
            File.WriteAllText(path, text, Encoding.UTF8);
            return true;
        }

        private static string RouteOf(string path)
        {
            using (StreamReader r = new StreamReader(path, Encoding.UTF8))
            {
                string line;
                while ((line = r.ReadLine()) != null)
                {
                    if (line.StartsWith("route|")) return line.Substring(6).Trim();
                    if (line.StartsWith("s|") || line.StartsWith("v|")) break;   // header over
                }
            }
            return "";
        }

        private static int CompareByTime(Attempt a, Attempt b)
        {
            return a.RecordedUtc.CompareTo(b.RecordedUtc);
        }

        private Attempt Load(string path)
        {
            try
            {
                return AttemptFormat.Parse(File.ReadAllLines(path));
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not read " + Path.GetFileName(path) + ": " + ex.Message);
                return null;
            }
        }

        // Anchor labels become folder names, and they come from
        // user-authored location files, so they can contain anything.
        private static string Sanitise(string s)
        {
            if (string.IsNullOrEmpty(s)) return "unnamed";

            char[] bad = Path.GetInvalidFileNameChars();
            StringBuilder sb = new StringBuilder(s.Length);

            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                bool ok = true;
                for (int b = 0; b < bad.Length; b++)
                    if (c == bad[b]) { ok = false; break; }

                sb.Append(ok ? c : '_');
            }

            string cleaned = sb.ToString().Trim();
            return cleaned.Length == 0 ? "unnamed" : cleaned;
        }
    }
}
