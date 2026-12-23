using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Loads segment definitions from text files.
    //
    // WHY A BLOCK FORMAT RATHER THAN THE PIPE FORMAT LOCATIONS USE
    // A location is a fixed set of fields, so one line works. A segment
    // has a variable number of checkpoints and several kinds of trigger,
    // and cramming that onto one line would make it unreadable and
    // unmergeable - the opposite of why the text format was chosen. So
    // segments use key = value lines under a [segment] header: still
    // diffable, still hand-editable, still no serialiser.
    //
    //   [segment]
    //   id       = plane-to-cave5
    //   name     = Plane Crash -> Cave 5
    //   category = Main route
    //   spawn    = -1000.5 90.2 550.1 180 0
    //   start    = zone -1000.5 90.2 550.1 3
    //   check    = zone 120 40 600 5
    //   check    = item 78 >= 1
    //   end      = zone 123 45 678 5
    //   notes    = drop down on the left
    //
    // Trigger syntax:
    //   zone  <x> <y> <z> <radius>
    //   item  <id> <op> <amount>        op is >=, <= or ==
    //   event <name>
    //   manual
    // ------------------------------------------------------------------
    public sealed class SegmentLibrary
    {
        private readonly IDataLog _log;
        private readonly string _folder;

        private readonly List<Segment> _all = new List<Segment>();

        // Files that could not be read (another program had them open): what is in
        // them is not in memory, so they are read before anything is written over.
        private readonly List<string> _unread = new List<string>();

        public IList<Segment> All { get { return _all; } }
        public string Folder { get { return _folder; } }
        public string Status { get; private set; }

        public SegmentLibrary(IDataLog log, string configDirectory)
        {
            _log = log;
            _folder = Path.Combine(configDirectory, "segments");
            Status = "(not loaded)";
        }

        public void Reload()
        {
            _all.Clear();
            _unread.Clear();

            try
            {
                if (!Directory.Exists(_folder))
                {
                    Directory.CreateDirectory(_folder);
                    WriteReadme();
                }

                RecoverWrites();

                string[] files = Directory.GetFiles(_folder, "*.txt");
                int fileCount = 0;

                // The runner's own file first: an id in two files is kept from the
                // one read first, and a copy beside it ("my-segments - Copy.txt", a
                // friend's file with the spot in it) must not stand in for his own,
                // which the next save would then write without it.
                for (int i = 1; i < files.Length; i++)
                    if (string.Equals(Path.GetFileName(files[i]), UserFileName, StringComparison.OrdinalIgnoreCase))
                    {
                        string own = files[i];
                        Array.Copy(files, 0, files, 1, i);
                        files[0] = own;
                        break;
                    }

                for (int i = 0; i < files.Length; i++)
                {
                    // Our own README sits in this folder and is not data.
                    if (string.Equals(Path.GetFileName(files[i]), "README.txt", StringComparison.OrdinalIgnoreCase)) continue;
                    // The retired community packs' file (T-0563): left on disk, never read.
                    if (string.Equals(Path.GetFileName(files[i]), RetiredCommunityFile, StringComparison.OrdinalIgnoreCase)) continue;
                    if (LoadFile(files[i])) fileCount++;
                }

                fileCount += ImportLegacySpots();

                _all.Sort(Compare);

                Status = _all.Count + " segments / " + fileCount + " file(s)";
                _log.LogInfo("Segments: " + Status + " from " + _folder);
            }
            catch (Exception ex)
            {
                Status = "load failed - see log";
                _log.LogWarning("Segment load failed: " + ex.Message);
            }
        }

        /// A crash mid-write (Data/SafeFile) left a .tmp or .bak beside a
        /// segment file: put the newest whole copy in place before loading.
        private void RecoverWrites()
        {
            string[] files = Directory.GetFiles(_folder);
            for (int i = 0; i < files.Length; i++)
            {
                string target = SafeFile.TargetOf(files[i], ".txt");
                if (target != null) Tidy(target);
            }
        }

        // The same in locations/ (RemoveLegacyLine writes there). Never marked
        // unread: _unread holds names of segments/, where one may be the same.
        // False when an old file is still only in its .bak.
        private bool RecoverLegacy(string legacy)
        {
            bool whole = true;
            string[] files = Directory.GetFiles(legacy);
            for (int i = 0; i < files.Length; i++)
            {
                string target = SafeFile.TargetOf(files[i], ".txt");
                if (target == null) continue;
                string name = "locations/" + Path.GetFileName(target);
                try
                {
                    string done = SafeFile.Recover(target);
                    if (done.Length > 0) _log.LogWarning("Segments: " + name + ": " + done + ".");
                }
                catch (Exception ex)
                {
                    _log.LogWarning("Segments: could not tidy after an interrupted write of " + name + ": " + ex.Message);
                    if (SafeFile.Unfinished(target)) whole = false;
                }
            }
            return whole;
        }

        // False when the file's spots are still only in its .bak: it is unread
        // then, so nothing is written over it before they are back (T-1565).
        private bool Tidy(string path)
        {
            string fileName = Path.GetFileName(path);
            try
            {
                string done = SafeFile.Recover(path);
                if (done.Length > 0) _log.LogWarning("Segments: " + fileName + ": " + done + ".");
                return true;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Segments: could not tidy after an interrupted write of " + fileName + ": " + ex.Message);
                if (!SafeFile.Unfinished(path)) return true;
                if (!IsUnread(fileName)) _unread.Add(fileName);
                return false;
            }
        }

        private void ForgetUnread(string fileName)
        {
            _unread.RemoveAll(delegate(string f) { return string.Equals(f, fileName, StringComparison.OrdinalIgnoreCase); });
        }

        // ------------------------------------------------------------------
        // Legacy import.
        //
        // Spots used to live in their own folder and format before spots
        // and segments were recognised as the same thing. Those files are
        // still read, as spawn-only entries, so a runner's old personal
        // captures (my-spots.txt) are not silently lost. They are marked
        // read-only-ish by keeping their source file, so saving writes
        // back where they came from.
        private int ImportLegacySpots()
        {
            string legacy = Path.Combine(Path.GetDirectoryName(_folder), "locations");
            if (!Directory.Exists(legacy)) return 0;

            int files = 0;
            RecoverLegacy(legacy);

            foreach (string path in Directory.GetFiles(legacy, "*.txt"))
            {
                string name = Path.GetFileName(path);
                if (string.Equals(name, "README.txt", StringComparison.OrdinalIgnoreCase)) continue;
                if (IsUnread(name)) continue;   // its newer copy in segments/ is held: the old lines must not stand in for it

                string[] lines;
                try { lines = File.ReadAllLines(path); }
                catch (Exception) { continue; }

                int added = 0;

                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line[0] == (char)35) continue;

                    Segment s = ParseLegacySpot(line);
                    if (s == null) continue;

                    s.SourceFile = name;

                    // Already migrated: saving from the Practice tab writes
                    // legacy spots into segments/ under the same id, and the
                    // old file stays. Not a conflict - skip without warning.
                    if (ById(s.Id) != null) continue;

                    if (Commit(s, name)) added++;
                }

                if (added > 0) files++;
            }

            return files;
        }

        /// category | name | x | y | z | yaw | notes | pitch
        private static Segment ParseLegacySpot(string line)
        {
            string[] p = line.Split((char)124);
            if (p.Length < 5) return null;

            float x, y, z;
            if (!TriggerParser.F(p[2], out x)) return null;
            if (!TriggerParser.F(p[3], out y)) return null;
            if (!TriggerParser.F(p[4], out z)) return null;

            Segment s = new Segment();
            s.Category = p[0].Trim();
            s.Name = p[1].Trim();
            if (s.Name.Length == 0) return null;
            if (s.Category.Length == 0) s.Category = "Spots";

            s.SpawnPosition = new Vector3(x, y, z);
            s.HasSpawn = true;
            if (p.Length > 5) TriggerParser.F(p[5], out s.SpawnYaw);
            if (p.Length > 6) s.Notes = p[6].Trim();
            if (p.Length > 7) TriggerParser.F(p[7], out s.SpawnPitch);

            // Legacy spots had no id; derive a stable one from the name so
            // times recorded against it survive a reload.
            s.Id = "spot." + Slug(s.Category) + "." + Slug(s.Name);
            return s;
        }

        private static string Slug(string text)
        {
            StringBuilder sb = new StringBuilder(text.Length);

            for (int i = 0; i < text.Length; i++)
            {
                char c = char.ToLowerInvariant(text[i]);

                if ((c >= (char)97 && c <= (char)122) || (c >= (char)48 && c <= (char)57)) sb.Append(c);
                else if (sb.Length > 0 && sb[sb.Length - 1] != (char)45) sb.Append((char)45);
            }

            string slug = sb.ToString().Trim((char)45);
            return slug.Length == 0 ? "unnamed" : slug;
        }

        /// Category, then name, both ignoring case and surrounding spaces -
        /// the Practice list groups by the same rule (SameCategory).
        public static int Compare(Segment a, Segment b)
        {
            int c = string.Compare(CategoryKey(a.Category), CategoryKey(b.Category), StringComparison.OrdinalIgnoreCase);
            if (c != 0) return c;
            return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        }

        public static string CategoryKey(string category)
        {
            return category == null ? "" : category.Trim();
        }

        public static bool SameCategory(string a, string b)
        {
            return string.Equals(CategoryKey(a), CategoryKey(b), StringComparison.OrdinalIgnoreCase);
        }

        public Segment ById(string id)
        {
            for (int i = 0; i < _all.Count; i++)
                if (string.Equals(_all[i].Id, id, StringComparison.OrdinalIgnoreCase)) return _all[i];
            return null;
        }

        // ------------------------------------------------------------------
        /// Re-reads one file: its segments are dropped and loaded again,
        /// every other file's (and their unsaved edits) left alone - how
        /// a community update lands under an open editor. A segment that reads
        /// the same stays the object it was: the timer, the selection and the
        /// auto-restart hold on to it, and another spot's update is not theirs.
        public void ReloadFile(string fileName)
        {
            List<Segment> old = new List<Segment>();
            for (int i = _all.Count - 1; i >= 0; i--)
                if (string.Equals(_all[i].SourceFile, fileName, StringComparison.OrdinalIgnoreCase)) { old.Add(_all[i]); _all.RemoveAt(i); }
            string path = Path.Combine(_folder, fileName);
            bool whole = Tidy(path);
            if (!File.Exists(path)) { if (whole) ForgetUnread(fileName); }
            else LoadFile(path);
            if (IsUnread(fileName)) _all.AddRange(old);   // held just now: what was read before stands
            for (int k = 0; k < old.Count; k++)
                for (int i = 0; i < _all.Count; i++)
                    if (string.Equals(_all[i].SourceFile, fileName, StringComparison.OrdinalIgnoreCase) && SameText(_all[i], old[k])) { _all[i] = old[k]; break; }
            _all.Sort(Compare);
        }

        private static bool SameText(Segment a, Segment b)
        {
            if (!string.Equals(a.Id, b.Id, StringComparison.OrdinalIgnoreCase)) return false;
            StringBuilder ta = new StringBuilder(), tb = new StringBuilder();
            SegmentFormat.WriteSegment(ta, a, "\n");
            SegmentFormat.WriteSegment(tb, b, "\n");
            return string.Equals(ta.ToString(), tb.ToString(), StringComparison.Ordinal);
        }

        /// The community packs' segment file, retired (T-0563): an install
        /// may still have it; it is skipped on load.
        public const string RetiredCommunityFile = "community.txt";

        /// A website spot a runner added (Data/SiteSpots): read-only.
        public static bool IsCommunity(Segment s)
        {
            return s != null && string.Equals(s.SourceFile, SiteSpots.SegmentFile, StringComparison.OrdinalIgnoreCase);
        }

        /// `own`: a spot of this file takes the place of the same spot read from another file (SaveFile's late read).
        private bool LoadFile(string path, bool own = false)
        {
            string fileName = Path.GetFileName(path);
            ForgetUnread(fileName);

            string[] lines;
            try { lines = File.ReadAllLines(path); }
            catch (Exception ex)
            {
                _unread.Add(fileName);
                _log.LogWarning("Could not read " + fileName + ": " + ex.Message);
                return false;
            }

            List<Segment> parsed = SegmentFormat.ParseAll(lines,
                delegate(int line, string message) { Warn(fileName, line, message); });

            int added = 0;
            for (int i = 0; i < parsed.Count; i++)
            {
                parsed[i].SourceFile = fileName;
                Segment other = own && parsed[i].IsValid ? ById(parsed[i].Id) : null;
                if (other != null && !string.Equals(other.SourceFile, fileName, StringComparison.OrdinalIgnoreCase)) _all.Remove(other);
                if (Commit(parsed[i], fileName)) added++;
            }

            return added > 0;
        }

        private bool Commit(Segment s, string fileName)
        {
            if (s == null) return false;

            if (!s.IsValid)
            {
                _log.LogWarning("Segments: " + fileName + ": segment (" +
                                (s.Id.Length > 0 ? s.Id : "no id") +
                                ") skipped - needs id, start and end.");
                return false;
            }

            if (ById(s.Id) != null)
            {
                _log.LogWarning("Segments: " + fileName + ": duplicate segment id " + s.Id + " skipped.");
                return false;
            }

            if (s.Name.Length == 0) s.Name = s.Id;
            _all.Add(s);
            return true;
        }

        private void Warn(string file, int line, string message)
        {
            _log.LogWarning("Segments: " + file + ":" + line + " " + message);
        }

        // ------------------------------------------------------------------
        // Editing.
        //
        // The editor works on the in-memory list and then rewrites whole
        // files, rather than appending. Appending cannot express an edit or
        // a delete, and a half-updated route file is worse than none.
        //
        // A segment remembers the file it came from, so editing a
        // contributed set writes back to that set; anything new lands in
        // the user's own file and is never mixed into a shared one.
        // ------------------------------------------------------------------
        public const string UserFileName = "my-segments.txt";

        public void Add(Segment s)
        {
            if (s == null) return;
            if (s.SourceFile == null || s.SourceFile.Length == 0) s.SourceFile = UserFileName;
            _all.Add(s);
        }

        /// A removed entry whose removal was not written goes back where it was.
        public void PutBack(Segment s, int index)
        {
            if (s == null || _all.Contains(s)) return;
            _all.Insert(Math.Max(0, Math.Min(index, _all.Count)), s);
        }

        public void Remove(Segment s)
        {
            if (s == null) return;
            _all.Remove(s);
        }

        /// A deleted spot of the old locations folder is still in its old file, and
        /// came back at every start: its line is made a comment there, in every file
        /// that has it. After the delete itself is written; false = it comes back.
        public bool RemoveLegacy(Segment s)
        {
            if (s == null) return true;
            string legacy = Path.Combine(Path.GetDirectoryName(_folder), "locations");
            bool all = true;
            try
            {
                if (!Directory.Exists(legacy)) return true;
                all = RecoverLegacy(legacy);   // a line still in a .bak would come back with it
                foreach (string path in Directory.GetFiles(legacy, "*.txt")) all &= RemoveLegacyLine(path, s);
            }
            catch (Exception ex)
            {
                _log.LogWarning("Segments: could not look for '" + s.Id + "' in locations/: " + ex.Message);
                return false;
            }
            return all;
        }

        private bool RemoveLegacyLine(string path, Segment s)
        {
            try
            {
                string[] lines = File.ReadAllLines(path);
                bool found = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line[0] == '#') continue;
                    Segment old = ParseLegacySpot(line);
                    if (old == null || !string.Equals(old.Id, s.Id, StringComparison.OrdinalIgnoreCase)) continue;
                    lines[i] = "# deleted: " + line;
                    found = true;
                }
                if (found) SafeFile.WriteAllText(path, string.Join(Environment.NewLine, lines) + Environment.NewLine, Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Segments: '" + s.Id + "' not taken out of locations/" + Path.GetFileName(path) + ", it comes back at the next start: " + ex.Message);
                return false;
            }
        }

        /// True when the id is free (or already belongs to `owner`).
        public bool IsIdAvailable(string id, Segment owner)
        {
            if (string.IsNullOrEmpty(id)) return false;

            for (int i = 0; i < _all.Count; i++)
            {
                if (ReferenceEquals(_all[i], owner)) continue;
                if (string.Equals(_all[i].Id, id, StringComparison.OrdinalIgnoreCase)) return false;
            }
            return true;
        }

        /// Rewrites one file from whatever is currently in memory for it.
        /// Passing a file with no segments left deletes it, which is how a
        /// delete of the last segment tidies up after itself.
        public bool SaveFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) fileName = UserFileName;

            try
            {
                if (!Directory.Exists(_folder)) Directory.CreateDirectory(_folder);
                string path = Path.Combine(_folder, fileName);

                if (IsUnread(fileName))
                {
                    if (!Tidy(path)) return false;   // still held: the caller says so and tries again
                    if (File.Exists(path))
                    {
                        LoadFile(path, true);
                        if (IsUnread(fileName)) return false;
                        _all.Sort(Compare);
                        _log.LogInfo("Segments: " + fileName + " read now, before it is written.");
                    }
                    else ForgetUnread(fileName);
                }

                List<Segment> mine = new List<Segment>();
                for (int i = 0; i < _all.Count; i++)
                    if (string.Equals(_all[i].SourceFile, fileName, StringComparison.OrdinalIgnoreCase))
                        mine.Add(_all[i]);

                if (mine.Count == 0)
                {
                    SafeFile.Delete(path);
                    return true;
                }

                StringBuilder sb = new StringBuilder();
                sb.Append("# ForestOverlay segments").Append(Environment.NewLine);
                sb.Append("# Written by the in-game editor. Hand-editing is fine;").Append(Environment.NewLine);
                sb.Append("# see README.txt for the format.").Append(Environment.NewLine);

                for (int i = 0; i < mine.Count; i++)
                    SegmentFormat.WriteSegment(sb, mine[i], Environment.NewLine);

                // Rewritten on every editor change (T-0217): a crash
                // mid-write must not cost the runner the whole file.
                SafeFile.WriteAllText(path, sb.ToString(), Encoding.UTF8);
                _log.LogInfo("Wrote " + mine.Count + " segment(s) to " + fileName);
                return true;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not save segments: " + ex.Message);
                return false;
            }
        }

        private bool IsUnread(string fileName)
        {
            for (int i = 0; i < _unread.Count; i++)
                if (string.Equals(_unread[i], fileName, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private void WriteReadme()
        {
            string nl = Environment.NewLine;
            File.WriteAllText(Path.Combine(_folder, "README.txt"),
                "ForestOverlay - practice segments" + nl +
                "=================================" + nl + nl +
                "A segment is a named piece of run to practise: a start, an end, and" + nl +
                "optional checkpoints that split. Every .txt file here is loaded and" + nl +
                "merged, so a shared route set is just a file you drop in." + nl + nl +
                "  [segment]" + nl +
                "  id       = plane-to-cave5" + nl +
                "  name     = Plane Crash -> Cave 5" + nl +
                "  category = Main route" + nl +
                "  spawn    = -1000.5 90.2 550.1 180 0" + nl +
                "  start    = zone -1000.5 90.2 550.1 3" + nl +
                "  check    = zone 120 40 600 5" + nl +
                "  end      = zone 123 45 678 5" + nl +
                "  notes    = drop down on the left" + nl + nl +
                "id must be unique - it is what run comparisons are keyed on, so" + nl +
                "keep it stable once people have times against it." + nl + nl +
                "Triggers:" + nl +
                "  zone  <x> <y> <z> <radius>     entering the sphere fires it" + nl +
                "  item  <id> <op> <amount>       op is >=, <= or ==" + nl +
                "  event <name>                   a named game event" + nl +
                "  manual                         only fires on the hotkey" + nl + nl +
                "spawn is optional: x y z [yaw] [pitch]. Without it the segment can" + nl +
                "still be timed, just not practised from a teleport." + nl + nl +
                "Use a dot for decimals, never a comma." + nl,
                Encoding.UTF8);

            _log.LogInfo("Wrote segments README to " + _folder);
        }
    }
}
