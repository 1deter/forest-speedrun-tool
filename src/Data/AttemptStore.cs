using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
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
    //
    // On disk a run is `<name>.run` (the text) or `<name>.run.fpk` (the
    // same text packed by Data/RunPack, a tenth of the size, T-1231). Save
    // writes the text at once, so a time is never at risk, and PackSome
    // puts the packed copy in its place over the next seconds.
    // Everything outside this class names a run by its `.run` path. An
    // older plugin does not see the packed ones; tools/RunUnpack turns one
    // back into text. A longer run is packed while it is played
    // (Data/LiveRunPack) and never stands as text (T-1234).
    // ------------------------------------------------------------------
    public sealed class AttemptStore
    {
        public const string PackedSuffix = ".fpk";
        /// Smaller texts stay as they are (a run without its recording is a few hundred bytes).
        public const int PackFrom = 8 * 1024;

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
                List<string> files = RunFiles(dir);
                for (int i = 0; i < files.Count; i++)
                {
                    Attempt a = Load(files[i]);
                    if (a == null || !goes(a)) continue;
                    Remove(files[i]);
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
            HashSet<string> pins;
            TryLoadPins(anchorLabel, out pins);
            return pins;
        }

        /// False (logged) when the file stands but could not be read: which attempts are pinned is not known then.
        public bool TryLoadPins(string anchorLabel, out HashSet<string> pins)
        {
            pins = new HashSet<string>();
            try
            {
                string path = Path.Combine(FolderFor(anchorLabel), "pinned.txt");
                SafeFile.RecoverToRead(path);
                if (File.Exists(path)) PinFile.Parse(File.ReadAllText(path), pins);
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not read the pinned attempts: " + ex.Message);
                return false;
            }
            return true;
        }

        /// Pins or unpins one run file (by its name); false (logged) when the file could not be written.
        public bool SetPinned(string anchorLabel, string fileName, bool pinned)
        {
            try
            {
                string dir = FolderFor(anchorLabel);
                HashSet<string> pins;
                if (!TryLoadPins(anchorLabel, out pins)) return false;
                if (pinned) pins.Add(fileName); else pins.Remove(fileName);
                string path = Path.Combine(dir, "pinned.txt");
                if (pins.Count == 0) { SafeFile.Delete(path); return true; }
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                SafeFile.WriteAllText(path, PinFile.Write(pins), new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not write the pinned attempts of " + anchorLabel + ": " + ex.Message);
                return false;
            }
        }

        /// Rewrites one attempt's file without its recording (RecordingDrop.Strip, T-0915): the times stay.
        /// Written from the attempt, never read from its file: this runs in the frame of a finish, and
        /// unpacking an old run there froze it, the longer the run the longer (T-1236).
        /// False (logged) when the file is missing or could not be rewritten.
        public bool DropRecording(Attempt attempt)
        {
            string path = FileFor(attempt);
            try
            {
                if (!Exists(path)) return false;
                string text = RecordingDrop.Strip(attempt);
                if (text == null) return false;
                SafeFile.WriteAllText(path, text, Encoding.UTF8);
                if (File.Exists(path + PackedSuffix)) File.Delete(path + PackedSuffix);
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
                SafeFile.Delete(Path.Combine(FolderFor(anchorLabel), "pinned.txt"));
            }
            catch (Exception ex) { _log.LogWarning("Could not clear the pinned attempts of " + anchorLabel + ": " + ex.Message); }
        }

        /// The golds' files ClearGolds removes.
        public static readonly string[] GoldFiles = { "checkpoint-segments.txt", "unfinished.txt" };

        public bool Save(Attempt attempt)
        {
            string text;
            return Save(attempt, out text);
        }

        /// `text` = the run's text, also when it could not be saved (null with nothing to save):
        /// the upload sends the same, and writing it out is most of a save's time.
        public bool Save(Attempt attempt, out string text)
        {
            text = null;
            if (attempt == null || attempt.Samples.Count == 0) return false;
            text = AttemptFormat.Write(attempt);

            try
            {
                string dir = FolderFor(attempt.AnchorLabel);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string path = FileFor(attempt);
                byte[] bytes = new byte[3 + Encoding.UTF8.GetByteCount(text)];
                bytes[0] = 0xEF; bytes[1] = 0xBB; bytes[2] = 0xBF;   // the mark these files always began with
                Encoding.UTF8.GetBytes(text, 0, text.Length, bytes, 3);
                File.WriteAllBytes(path, bytes);
                SwapReady();   // the file is written in this frame anyway: the ones waiting for such a moment too
                if (text.Length >= PackFrom) _toPack.Enqueue(new Packing { Path = path, Text = bytes });
                return true;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not save attempt: " + ex.Message);
                return false;
            }
        }

        /// Saves a run that was packed while it was played: its last seconds are packed here and the file is
        /// written. The parts are what the upload sends (null with false: then Save writes the text).
        public bool Save(LiveRunPack live, out RunParts parts)
        {
            parts = null;
            Attempt attempt = live.Run;
            try
            {
                RunParts made = live.Finish();
                List<byte[]> packed = made.Pieces();
                string dir = FolderFor(attempt.AnchorLabel);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string path = FileFor(attempt);
                WritePacked(path, packed);
                _toPack.Enqueue(new Packing { Path = path, Pieces = packed, Run = attempt });
                parts = made;
                return true;
            }
            catch (Exception ex)
            {
                live.Drop();
                _log.LogWarning("Could not save " + AttemptFormat.FileName(attempt) + " packed, writing its text: " + ex.Message);
                return false;
            }
        }

        // --- packed files (T-1231) ------------------------------------------------

        private sealed class Packing
        {
            public Attempt Run;         // packed while it was played: only the reading back is left
            public string Path;
            public byte[] Text;         // the text file's, as it was written
            public RunPack Work;        // null = not begun
            public byte[] Packed;       // done, and then read back
            public List<byte[]> Pieces; // Run's, as they were written
        }

        private readonly Queue<Packing> _toPack = new Queue<Packing>();
        private readonly List<Packing> _ready = new List<Packing>();   // packed, their files not swapped yet

        private readonly Queue<string> _texts = new Queue<string>();   // saved earlier and still text (LoadAll met them)

        /// Whether PackSome has something to do in a frame that is (not) `free`.
        public bool PackingWaits(bool free) { return _toPack.Count > 0 || (free && (_ready.Count > 0 || _texts.Count > 0)); }

        /// Works on the saved runs waiting to be packed for about `ms`; false when there is nothing (more)
        /// to do now. Called every frame. `free`: nobody plays this frame (paused, a load), so files may be
        /// written; without it the packed ones wait for such a frame, the next save or the game's end. A run
        /// still waiting when the game ends stays text until its spot is opened again.
        public bool PackSome(double ms, bool free)
        {
            if (free && _ready.Count > 0) { SwapReady(); return true; }
            if (_toPack.Count == 0)
            {
                if (!free || _texts.Count == 0) return false;
                string path = _texts.Dequeue();
                try { if (File.Exists(path)) _toPack.Enqueue(new Packing { Path = path, Text = File.ReadAllBytes(path) }); }
                catch (Exception ex) { _log.LogWarning("Could not pack " + Path.GetFileName(path) + " (it stays as text): " + ex.Message); }
                return true;
            }
            Packing p = _toPack.Peek();
            try
            {
                if (p.Work == null) p.Work = p.Run != null ? RunPack.Reading(p.Pieces, delegate { }) : RunPack.Packing(p.Text);
                if (!p.Work.Go(ms)) return true;
                if (p.Run != null)
                {
                    _toPack.Dequeue();
                    if (p.Work.Error != null) TextInstead(p);
                    return true;
                }
                if (p.Packed == null)
                {
                    // Read back before the text goes: over the text itself, its checksum is in the packed one.
                    p.Packed = p.Work.Result;
                    p.Work = RunPack.Unpacking(p.Packed, p.Text.Length, p.Text);
                    return true;
                }
                _toPack.Dequeue();
                if (p.Work.Error != null) throw new FormatException("the packed copy does not read back: " + p.Work.Error);
                _ready.Add(p);
            }
            catch (Exception ex)
            {
                if (_toPack.Count > 0 && ReferenceEquals(_toPack.Peek(), p)) _toPack.Dequeue();
                _log.LogWarning("Could not pack " + Path.GetFileName(p.Path) + " (it stays as text): " + ex.Message);
            }
            return true;
        }

        /// The packed file does not read back: the run, still in memory, is written as text.
        private void TextInstead(Packing p)
        {
            _log.LogWarning("The packed copy of " + Path.GetFileName(p.Path) + " does not read back (" + p.Work.Error + "): written as text.");
            string text;
            if (File.Exists(p.Path + PackedSuffix) && Save(p.Run, out text)) File.Delete(p.Path + PackedSuffix);
        }

        /// Notes the runs that still stand as text (saved before T-1231, or the game ended first).
        private void PackLater(List<string> files)
        {
            for (int i = 0; i < files.Count; i++)
            {
                FileInfo f = new FileInfo(files[i]);
                if (f.Exists && f.Length >= PackFrom && !Waiting(files[i])) _texts.Enqueue(files[i]);
            }
        }

        private bool Waiting(string path)
        {
            foreach (Packing p in _toPack) if (p.Path == path) return true;
            for (int i = 0; i < _ready.Count; i++) if (_ready[i].Path == path) return true;
            return _texts.Contains(path);
        }

        /// Puts the packed runs that are done in their texts' place.
        public void SwapReady()
        {
            for (int i = 0; i < _ready.Count; i++)
            {
                try { Swap(_ready[i]); }
                catch (Exception ex) { _log.LogWarning("Could not write " + Path.GetFileName(_ready[i].Path) + " packed (it stays as text): " + ex.Message); }
            }
            _ready.Clear();
        }

        private static void Swap(Packing p)
        {
            FileInfo now = new FileInfo(p.Path);
            if (!now.Exists || now.Length != p.Text.Length) return;   // deleted, or its recording dropped, meanwhile
            WritePacked(p.Path, p.Packed);
            File.Delete(p.Path);   // refused while someone reads it: then both stand, and are one run
        }

        private static void WritePacked(string path, byte[] packed)
        {
            string tmp = path + PackedSuffix + SafeFile.TempSuffix;
            File.WriteAllBytes(tmp, packed);
            PutPacked(path, tmp);
        }

        private static void WritePacked(string path, List<byte[]> pieces)
        {
            string tmp = path + PackedSuffix + SafeFile.TempSuffix;
            RunParts.WriteFile(tmp, pieces);
            PutPacked(path, tmp);
        }

        private static void PutPacked(string path, string tmp)
        {
            string to = path + PackedSuffix;
            if (File.Exists(to)) File.Delete(to);
            File.Move(tmp, to);
        }

        /// The runs in a folder by their `.run` paths, packed or not, each once.
        private static List<string> RunFiles(string dir)
        {
            List<string> files = new List<string>(Directory.GetFiles(dir, "*.run"));
            string[] packed = Directory.GetFiles(dir, "*.run" + PackedSuffix);
            HashSet<string> had = packed.Length > 0 ? new HashSet<string>(files) : null;
            for (int i = 0; i < packed.Length; i++)
            {
                string plain = packed[i].Substring(0, packed[i].Length - PackedSuffix.Length);
                if (had.Add(plain)) files.Add(plain);
            }
            return files;
        }

        private static bool Exists(string path) { return File.Exists(path) || File.Exists(path + PackedSuffix); }

        private static void Remove(string path)
        {
            if (File.Exists(path + PackedSuffix)) File.Delete(path + PackedSuffix);
            if (File.Exists(path)) File.Delete(path);
        }

        /// The file as it stands, text or packed. The text first: when they are swapped (OwnRunsReader reads
        /// on a pool thread) it goes only after the packed copy stands.
        private static byte[] ReadBytes(string path)
        {
            if (File.Exists(path))
            {
                try { return File.ReadAllBytes(path); }
                catch (FileNotFoundException) { }
            }
            return File.ReadAllBytes(path + PackedSuffix);
        }

        /// A run's text, or at least its first `head` bytes (0 = all).
        private static string ReadText(string path, int head)
        {
            // The text first: when they are swapped (OwnRunsReader reads on a pool thread) it goes only after the packed copy stands.
            if (File.Exists(path))
            {
                try
                {
                    using (StreamReader r = new StreamReader(path, Encoding.UTF8))
                    {
                        if (head <= 0) return r.ReadToEnd();
                        char[] some = new char[head];
                        return new string(some, 0, r.ReadBlock(some, 0, head));
                    }
                }
                catch (FileNotFoundException) { }
            }
            byte[] packed = File.ReadAllBytes(path + PackedSuffix);
            byte[] text = head > 0 ? RunPack.Head(packed, head) : RunPack.Unpack(packed, int.MaxValue);
            int bom = text.Length >= 3 && text[0] == 0xEF && text[1] == 0xBB && text[2] == 0xBF ? 3 : 0;
            return Encoding.UTF8.GetString(text, bom, text.Length - bom);
        }

        private static string ReadText(string path) { return ReadText(path, 0); }

        /// How many runs of this anchor were started (finished or not),
        /// kept in its folder as started.txt (v0.24.196; runners: failed
        /// attempts should count, as LiveSplit's do). -1 = not counted yet.
        public int Started(string anchorLabel)
        {
            try
            {
                int n = ReadStarted(anchorLabel);
                int since;
                if (n >= 0 && _startedUnread.TryGetValue(anchorLabel, out since)) n += since;
                return n;
            }
            catch (Exception ex)
            {
                if (!_startedUnread.ContainsKey(anchorLabel))
                {
                    _startedUnread[anchorLabel] = 0;
                    _log.LogWarning("Could not read the attempt count: " + ex.Message);
                }
                return -1;
            }
        }

        // Spots whose started.txt was there but could not be read (another program had it open), with the runs
        // started since: the count in memory lacks the file's, so the file is read before it is written over.
        private readonly Dictionary<string, int> _startedUnread = new Dictionary<string, int>();

        // -1 = no file, or no number in it; throws when it cannot be read.
        private int ReadStarted(string anchorLabel)
        {
            string path = Path.Combine(FolderFor(anchorLabel), "started.txt");
            SafeFile.Recover(path);
            if (!File.Exists(path)) return -1;
            int n;
            return int.TryParse(File.ReadAllText(path).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : -1;
        }

        /// One more run started, `count` in all as the caller knows it. Returns the count: more than
        /// `count` when the file could not be read before and can be now.
        public int SetStarted(string anchorLabel, int count)
        {
            try
            {
                int since;
                if (_startedUnread.TryGetValue(anchorLabel, out since))
                {
                    _startedUnread[anchorLabel] = ++since;
                    count = Math.Max(count, ReadStarted(anchorLabel) + since);   // still held: thrown, nothing written
                }
                string dir = FolderFor(anchorLabel);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                SafeFile.WriteAllText(Path.Combine(dir, "started.txt"), count.ToString(CultureInfo.InvariantCulture), new UTF8Encoding(false));
                _startedUnread.Remove(anchorLabel);
            }
            catch (Exception ex) { _log.LogWarning("Could not count the attempt: " + ex.Message); }
            return count;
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

        /// The anchor's runs by their .run paths (packed ones too), oldest first
        /// (the names start with the time), none read - a list that parses one
        /// only when it is opened (the recorder's recordings, T-0344).
        public List<string> ListFiles(string anchorLabel)
        {
            List<string> files = new List<string>();
            try
            {
                string dir = FolderFor(anchorLabel);
                if (!Directory.Exists(dir)) return files;
                files = RunFiles(dir);
                files.Sort(StringComparer.Ordinal);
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
                Remove(path);
                return true;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not delete " + Path.GetFileName(path) + ": " + ex.Message);
                return false;
            }
        }

        /// `helpers`: read on several threads at once. Only from the main thread, which waits for them.
        public List<Attempt> LoadAll(string anchorLabel, bool helpers)
        {
            int unread;
            return LoadAll(anchorLabel, helpers, out unread);
        }

        /// The same; `unread`: the saved runs that are there but could not be read (each one logged),
        /// so a caller that shows a best can say the list is not whole instead of leaving them out unsaid.
        public List<Attempt> LoadAll(string anchorLabel, bool helpers, out int unread)
        {
            unread = 0;
            List<Attempt> result = new List<Attempt>();

            try
            {
                string dir = FolderFor(anchorLabel);
                if (!Directory.Exists(dir)) return result;

                List<string> files = RunFiles(dir);
                Attempt[] read = LoadMany(files, helpers);
                if (helpers) PackLater(files);
                for (int i = 0; i < read.Length; i++) { if (read[i] != null) result.Add(read[i]); else unread++; }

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

                List<string> files = RunFiles(dir);
                for (int i = 0; i < files.Count; i++)
                {
                    string r;
                    try { r = RouteOf(files[i]); }
                    catch (Exception) { continue; }   // damaged: no time of it counts anywhere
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
                return Directory.Exists(dir) ? RunFiles(dir).Count : 0;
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
                List<string> files = RunFiles(dir);
                files.Sort(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < files.Count; i++)
                {
                    // A damaged one is left out alone, as Load leaves it.
                    try { texts.Add(ReadText(files[i])); }
                    catch (Exception ex) { _log.LogWarning("Could not read " + Path.GetFileName(files[i]) + ": " + ex.Message); }
                }
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not read attempts for export: " + ex.Message);
            }
            return texts;
        }

        private static string RouteOf(string path)
        {
            // Enough for the lines in front of the route line: anchor, recorded, duration.
            using (StringReader r = new StringReader(ReadText(path, 4096)))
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

        private const int LoadHelpers = 3;

        /// The files read and parsed by this thread and up to LoadHelpers pool threads: arming a spot
        /// waits for this, and a long recording takes tens of milliseconds to unpack and parse (T-1231).
        /// The caller takes files too and waits only for ones a helper has begun, so it is safe with no pool
        /// thread free. With the main thread waiting here no scene can load meanwhile, which is when another
        /// thread's garbage is a danger (T-0612). Null where a file could not be read.
        private Attempt[] LoadMany(List<string> files, bool withHelpers)
        {
            Attempt[] read = new Attempt[files.Count];
            int next = -1, done = 0;
            object gate = new object();
            WaitCallback work = delegate
            {
                int i;
                while ((i = Interlocked.Increment(ref next)) < read.Length)
                {
                    Attempt a = Load(files[i]);
                    lock (gate) { read[i] = a; done++; Monitor.PulseAll(gate); }
                }
            };
            int helpers = !withHelpers ? 0 : Math.Min(LoadHelpers, Math.Min(files.Count - 1, Environment.ProcessorCount - 1));
            for (int h = 0; h < helpers; h++) ThreadPool.QueueUserWorkItem(work);
            work(null);
            lock (gate) while (done < read.Length) Monitor.Wait(gate);
            return read;
        }

        private Attempt Load(string path)
        {
            try
            {
                return AttemptReader.Read(ReadBytes(path), int.MaxValue);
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
