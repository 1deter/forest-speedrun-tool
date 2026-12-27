using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Automatic problem reports (T-0549): the pure parts. A problem is a
    // logged ERROR line (or a native crash found at the next launch); the
    // same problem is told apart by a fingerprint of its first line with the
    // numbers taken out. The tool uploads a report zip for the first
    // UploadsPerProblem times a problem happens on an install and only counts
    // the repeats. Modules/ProblemReportModule does the files and the
    // requests; the site's side is POST /api/problems (docs/website.md).
    //
    // Reports made while the runner has not agreed are held on this PC (up
    // to HeldMax from the last HeldDays days, UploadsPerProblem per problem)
    // and offered once when the runner turns reports on.
    // ------------------------------------------------------------------
    public enum ProblemOutcome
    {
        Sent,       // 200: the site has it - drop the files
        Refused,    // 400 / 413 / 422: the site will never take this zip
        RetryLater, // 429 / 503 / no answer / anything else
    }

    public sealed class ZipItem
    {
        public string Name;
        public byte[] Data;
        /// A log: may be cut from its start to fit the cap (its tail stays).
        public bool Trimmable;

        public ZipItem(string name, byte[] data, bool trimmable)
        {
            Name = name; Data = data; Trimmable = trimmable;
        }
    }

    public static class ProblemRules
    {
        public const int UploadsPerProblem = 3;
        public const int HeldMax = 20;
        public const int HeldDays = 30;
        public const int ZipCapBytes = 8 * 1024 * 1024;
        public const int MaxSummary = 200;
        public const int MaxFingerprint = 64;
        private const int MinTail = 4096;
        private const int ZipOverheadPerItem = 160;

        /// What to do with a pending zip after the site's answer.
        public static ProblemOutcome Classify(long code)
        {
            if (code >= 200 && code < 300) return ProblemOutcome.Sent;
            if (code == 400 || code == 413 || code == 422) return ProblemOutcome.Refused;
            return ProblemOutcome.RetryLater;
        }

        /// The game's own line at every start of its exe while Steam cannot be
        /// reached: nothing of ours, and nothing to mend (author, 2026-12-27,
        /// T-2616). Only this one: any other Steam error is reported.
        private const string SteamUnreachable = "Unity: [Error] [Steamworks.NET] SteamAPI_Init() failed";

        /// The held reports that say nothing else (made before T-2616).
        public static List<string> HeldOnlySteamUnreachable(List<ProblemMeta> held)
        {
            List<string> found = new List<string>();
            for (int i = 0; i < held.Count; i++)
            {
                List<ProblemEntry> all = held[i].Entries();
                int k = 0;
                while (k < all.Count && all[k].Summary != null && all[k].Summary.IndexOf(SteamUnreachable, StringComparison.Ordinal) >= 0) k++;
                if (k == all.Count) found.Add(held[i].File);
            }
            return found;
        }

        /// True for a log line that is a problem: an ERROR / FATAL line of
        /// our own source, or one of the Unity errors UnityErrorLog writes
        /// into our log ("Unity: [Error] ...", "[Exception]", "[Assert]").
        public static bool IsProblem(string level, string source, string pluginSource, string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (text.StartsWith(SteamUnreachable, StringComparison.Ordinal)) return false;
            if (text.StartsWith("Unity: [Error]", StringComparison.Ordinal) ||
                text.StartsWith("Unity: [Exception]", StringComparison.Ordinal) ||
                text.StartsWith("Unity: [Assert]", StringComparison.Ordinal)) return source == pluginSource;
            bool error = string.Equals(level, "Error", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(level, "Fatal", StringComparison.OrdinalIgnoreCase);
            if (source != pluginSource) return false;
            if (error) return true;
            return string.Equals(level, "Warning", StringComparison.OrdinalIgnoreCase) && IsFeatureFailure(text);
        }

        /// WARNING lines that mean a feature failed (the author: failed
        /// restores / loads and tool failures are problems, T-0549). A line
        /// starts with one of these and says it failed; a plain network
        /// warning (Upload: not sent, register failed, update check) is not here.
        public static readonly string[] FailurePrefixes = new string[]
        {
            "AnimalKeeper:", "AreaKeeper:", "BreakableKeeper:", "ElevatorKeeper:", "EnemyKeeper:", "FireKeeper:",
            "GreebleKeeper:", "KeypadDoorKeeper:", "NatureKeeper:", "PanelKeeper:", "PickupKeeper:", "SlidingDoorKeeper:",
            "WeatherKeeper:", "Megan:", "Book page", "Cave state", "Checkpoint state", "Savestate", "Game save:",
            "New game start:", "Run start:", "TitleLoad:", "Quick-load", "Location load", "Segment load", "GotoCave",
            "Could not save segments", "Could not save attempt", "Could not keep", "Death:", "BossHold:",
            "Practice: import", "Practice: export", "Practice: LiveSplit import",
            "Pathfinding:", "Plane wreck:", "Run timer:", "Run mode:", "Ending the fall", "Holding the body",
            "Releasing the body", "PathPoolCleanup:", "LeakedThreads:", "StaleSubscribers:", "GameEvents:",
            "DeathHooks:", "PauseEntry:", "Performance:", "TAS:",
        };

        /// Only a refusal the site made for good counts for these.
        private static readonly string[] RefusedOnlyPrefixes = new string[] { "Upload:", "Attempts:" };
        private static readonly string[] FailureWords = new string[]
        {
            " failed", "could not", "cannot", "threw", "refused", "not found", "not all found",
        };

        public static bool IsFeatureFailure(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < RefusedOnlyPrefixes.Length; i++)
                if (text.StartsWith(RefusedOnlyPrefixes[i], StringComparison.Ordinal))
                    return text.IndexOf(" refused - ", StringComparison.Ordinal) > 0;
            for (int i = 0; i < FailurePrefixes.Length; i++)
            {
                if (!text.StartsWith(FailurePrefixes[i], StringComparison.Ordinal)) continue;
                for (int w = 0; w < FailureWords.Length; w++)
                    if (text.IndexOf(FailureWords[w], StringComparison.Ordinal) > 0) return true;
                return false;
            }
            return false;
        }

        private static readonly Regex HeldBackTail = new Regex(@" - \d+ other lines? held back \(over \d+ a minute\)$");
        private static readonly Regex RepeatTail = new Regex(@" - \d+ more times? since the last line$");
        private const string OffThreadTail = " (off the main thread)";

        /// UnityLogFilter.Next's tails (how many repeats came in between, how
        /// many lines were held back, which thread) say nothing about the
        /// problem: one Unity error is one fingerprint.
        public static string StripUnityTails(string line)
        {
            if (line == null) return "";
            string t = line.TrimEnd();
            for (int guard = 0; guard < 6; guard++)
            {
                string before = t;
                t = HeldBackTail.Replace(t, "");
                t = RepeatTail.Replace(t, "");
                if (t.EndsWith(OffThreadTail, StringComparison.Ordinal)) t = t.Substring(0, t.Length - OffThreadTail.Length);
                if (t == before) break;
            }
            return t;
        }

        /// What the problem is told apart by: its message (the first line,
        /// whose prefix names the source) and the first stack frame when
        /// there is one, with the Unity tails, paths, handles, hex ids and
        /// numbers taken out. Cut at 300 per part.
        public static string Normalize(string text)
        {
            if (text == null) return "";
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            string message = NormalizeLine(StripUnityTails(lines[0]));
            for (int i = 1; i < lines.Length; i++)
            {
                string t = lines[i].Trim();
                if (t.StartsWith("at ", StringComparison.Ordinal)) return message + " @ " + NormalizeLine(t);
            }
            return message;
        }

        private static string NormalizeLine(string line)
        {
            string[] tokens = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            StringBuilder sb = new StringBuilder(Math.Min(line.Length, 320));
            for (int t = 0; t < tokens.Length && sb.Length < 300; t++)
            {
                if (sb.Length > 0) sb.Append(' ');
                string core = tokens[t].Trim('(', ')', '[', ']', '\'', '"', ',', ';', '.', ':');
                if (IsPath(core)) { sb.Append("<path>"); continue; }
                if (IsHexId(core)) { sb.Append('#'); continue; }
                AppendNumbersOut(sb, tokens[t]);
            }
            return sb.ToString();
        }

        // Digit runs, 0x addresses and #n handles become '#'.
        private static void AppendNumbersOut(StringBuilder sb, string token)
        {
            for (int i = 0; i < token.Length; i++)
            {
                char c = token[i];
                if (c == '0' && i + 2 < token.Length && (token[i + 1] == 'x' || token[i + 1] == 'X') && Uri.IsHexDigit(token[i + 2]))
                {
                    i += 2;
                    while (i + 1 < token.Length && Uri.IsHexDigit(token[i + 1])) i++;
                    sb.Append("0x#");
                }
                else if ((c >= '0' && c <= '9') || (c == '#' && i + 1 < token.Length && token[i + 1] >= '0' && token[i + 1] <= '9'))
                {
                    while (i + 1 < token.Length && token[i + 1] >= '0' && token[i + 1] <= '9') i++;
                    sb.Append('#');
                }
                else sb.Append(c);
            }
        }

        /// A drive path (C:\x, C:/x), a rooted slash path (/a/b) or anything with backslashes or two slashes.
        public static bool IsPath(string t)
        {
            if (t.Length < 3) return false;
            if (char.IsLetter(t[0]) && t[1] == ':' && (t[2] == '\\' || t[2] == '/')) return true;
            if (t[0] == '/' && t.IndexOf('/', 1) > 0) return true;
            if (t.IndexOf('\\') > 0) return true;
            int slashes = 0;
            for (int i = 0; i < t.Length; i++) if (t[i] == '/') slashes++;
            return slashes >= 2;
        }

        /// 6 or more hex digits with a digit among them, or 8 or more of any (an id, a hash).
        public static bool IsHexId(string t)
        {
            if (t.Length < 6) return false;
            bool digit = false;
            for (int i = 0; i < t.Length; i++)
            {
                if (!Uri.IsHexDigit(t[i])) return false;
                if (t[i] >= '0' && t[i] <= '9') digit = true;
            }
            return digit || t.Length >= 8;
        }

        /// 16 hex digits (FNV-1a, 64 bit) of the normalised line.
        public static string Fingerprint(string text)
        {
            string n = Normalize(text);
            ulong h = 14695981039346656037UL;
            byte[] bytes = Encoding.UTF8.GetBytes(n);
            for (int i = 0; i < bytes.Length; i++)
            {
                h ^= bytes[i];
                h *= 1099511628211UL;
            }
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }

        /// One line, at most `max` characters.
        public static string OneLine(string text, int max)
        {
            if (text == null) return "";
            StringBuilder sb = new StringBuilder(Math.Min(text.Length, max));
            for (int i = 0; i < text.Length && sb.Length < max; i++)
            {
                char c = text[i];
                if (c == '\r' || c == '\n') break;
                sb.Append(c < ' ' ? ' ' : c);
            }
            return sb.ToString().Trim();
        }

        /// "ERROR Savestates: restore failed: ..." (the level word, then the line).
        public static string Summary(string levelWord, string text)
        {
            return OneLine(levelWord + " " + (text ?? ""), MaxSummary);
        }

        /// The header value: UTF-8, percent-encoded.
        public static string EncodeSummary(string summary)
        {
            return PercentEncode(OneLine(summary, MaxSummary));
        }

        /// Any text, UTF-8, everything but letters, digits and - _ . ~ as %XX
        /// (a tab is %09, a new line %0A).
        public static string PercentEncode(string s)
        {
            StringBuilder sb = new StringBuilder(s.Length * 2);
            byte[] bytes = Encoding.UTF8.GetBytes(s);
            for (int i = 0; i < bytes.Length; i++)
            {
                byte b = bytes[i];
                bool plain = (b >= 'a' && b <= 'z') || (b >= 'A' && b <= 'Z') || (b >= '0' && b <= '9') ||
                             b == '-' || b == '_' || b == '.' || b == '~';
                if (plain) sb.Append((char)b);
                else sb.Append('%').Append(b.ToString("X2", CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        /// The headers of a one-problem upload (see the bundle overload).
        public static string[] UploadHeaders(string installId, string runnerToken, string fingerprint, int count,
                                             string summary, string pluginVersion)
        {
            List<ProblemEntry> one = new List<ProblemEntry>();
            one.Add(new ProblemEntry(fingerprint, count, summary));
            return UploadHeaders(installId, runnerToken, one, pluginVersion);
        }

        public const int MaxBundleProblems = 30;

        /// X-Problems: the bundle's problems, one per line ("\n"), each
        /// "<fingerprint>\t<count>\t<summary>", the whole value percent-encoded
        /// UTF-8, at most MaxBundleProblems lines.
        public const int HeaderSummary = 100;
        public const int HeaderMaxBytes = 7000;

        public static string BundleHeader(List<ProblemEntry> problems)
        {
            // Proxies refuse a header line over ~8 KB: each summary is cut, and
            // lines are dropped from the end until the encoded value fits (the
            // whole list is in the zip's problem.txt files).
            int count = Math.Min(problems.Count, MaxBundleProblems);
            while (true)
            {
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < count; i++)
                {
                    ProblemEntry e = problems[i];
                    if (i > 0) sb.Append('\n');
                    sb.Append(Clip(e.Fingerprint)).Append('\t').Append(Math.Max(1, e.Count).ToString(CultureInfo.InvariantCulture))
                      .Append('\t').Append(OneLine(e.Summary, HeaderSummary));
                }
                string value = PercentEncode(sb.ToString());
                if (value.Length <= HeaderMaxBytes || count <= 1) return value;
                count--;
            }
        }

        private static string Clip(string fp)
        {
            fp = fp ?? "";
            return fp.Length > MaxFingerprint ? fp.Substring(0, MaxFingerprint) : fp;
        }

        /// The request headers (name, value, ...) of one upload: the install,
        /// the runner token when there is one, the bundle's problems
        /// (X-Problems) and, for a site that reads one problem, the first
        /// problem's own three headers too.
        public static string[] UploadHeaders(string installId, string runnerToken, List<ProblemEntry> problems, string pluginVersion)
        {
            List<string> h = new List<string>();
            h.Add("X-Install-Id"); h.Add(installId ?? "");
            if (!string.IsNullOrEmpty(runnerToken)) { h.Add("X-Runner-Token"); h.Add(runnerToken); }
            if (problems.Count > 0)
            {
                ProblemEntry first = problems[0];
                h.Add("X-Problem-Fingerprint"); h.Add(Clip(first.Fingerprint));
                h.Add("X-Problem-Count"); h.Add(Math.Max(1, first.Count).ToString(CultureInfo.InvariantCulture));
                h.Add("X-Problem-Summary"); h.Add(EncodeSummary(first.Summary));
                h.Add("X-Problems"); h.Add(BundleHeader(problems));
            }
            h.Add("X-Plugin-Version"); h.Add(pluginVersion ?? "");
            return h.ToArray();
        }

        /// Groups of problem numbers (in order) whose own files add up to
        /// at most `budget` bytes each, so a bundle never goes over the zip
        /// cap with the shared logs; one problem bigger than the budget gets
        /// a group alone.
        public static List<List<int>> SplitProblems(List<long> sizes, long budget)
        {
            List<List<int>> groups = new List<List<int>>();
            List<int> cur = new List<int>();
            long total = 0;
            for (int i = 0; i < sizes.Count; i++)
            {
                if (cur.Count > 0 && (total + sizes[i] > budget || cur.Count >= MaxBundleProblems))
                {
                    groups.Add(cur);
                    cur = new List<int>();
                    total = 0;
                }
                cur.Add(i);
                total += sizes[i];
            }
            if (cur.Count > 0) groups.Add(cur);
            return groups;
        }

        /// The config's secrets: the site token and the runner's speedrun.com key (T-1010).
        public static readonly string[] SecretKeys = { "Token", "SpeedrunKey" };

        /// The config text with the secrets' values taken out.
        public static string RedactConfig(string cfg)
        {
            if (string.IsNullOrEmpty(cfg)) return cfg ?? "";
            string[] lines = cfg.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string t = lines[i].TrimStart();
                int eq = t.IndexOf('=');
                if (eq <= 0) continue;
                string name = t.Substring(0, eq).Trim();
                if (Array.IndexOf(SecretKeys, name) >= 0) lines[i] = name + " = <removed>";
            }
            return string.Join("\n", lines);
        }

        /// The tail of `data` (from a line start when one is near), with a
        /// marker line saying what was cut.
        public static byte[] TrimStart(byte[] data, int keep)
        {
            if (data.Length <= keep) return data;
            int from = data.Length - keep;
            for (int i = from; i < data.Length && i < from + 1024; i++)
                if (data[i] == (byte)'\n') { from = i + 1; break; }
            byte[] marker = Encoding.UTF8.GetBytes("[... trimmed by the tool: the first " + from + " of " + data.Length + " bytes are left out ...]\n");
            byte[] result = new byte[marker.Length + data.Length - from];
            Buffer.BlockCopy(marker, 0, result, 0, marker.Length);
            Buffer.BlockCopy(data, from, result, marker.Length, data.Length - from);
            return result;
        }

        /// Cuts the biggest trimmable items from their start until the zip
        /// fits `cap`. False when it still does not (nothing left to cut).
        public static bool Fit(List<ZipItem> items, long cap)
        {
            for (int guard = 0; guard < 1000; guard++)
            {
                long total = Total(items);
                if (total <= cap) return true;
                ZipItem biggest = null;
                for (int i = 0; i < items.Count; i++)
                    if (items[i].Trimmable && items[i].Data.Length > MinTail && (biggest == null || items[i].Data.Length > biggest.Data.Length))
                        biggest = items[i];
                if (biggest == null) return false;
                long excess = total - cap + 256;   // the marker line
                int keep = (int)Math.Max(MinTail, biggest.Data.Length - excess);
                biggest.Data = TrimStart(biggest.Data, keep);
                biggest.Trimmable = biggest.Data.Length > MinTail + 200;
            }
            return false;
        }

        public static long Total(List<ZipItem> items)
        {
            long total = 22;
            for (int i = 0; i < items.Count; i++)
                total += items[i].Data.Length + ZipOverheadPerItem + items[i].Name.Length * 2;
            return total;
        }

        /// The held reports to delete: older than HeldDays, then each problem
        /// beyond UploadsPerProblem (oldest first), then the oldest beyond HeldMax.
        public static List<string> HeldToDelete(List<ProblemMeta> held, DateTime nowUtc)
        {
            List<ProblemMeta> sorted = new List<ProblemMeta>(held);
            sorted.Sort(delegate(ProblemMeta a, ProblemMeta b) { return a.CreatedUtc.CompareTo(b.CreatedUtc); });
            List<string> delete = new List<string>();
            List<ProblemMeta> keep = new List<ProblemMeta>();
            for (int i = 0; i < sorted.Count; i++)
            {
                if (nowUtc - sorted[i].CreatedUtc > TimeSpan.FromDays(HeldDays)) delete.Add(sorted[i].File);
                else keep.Add(sorted[i]);
            }
            // Per problem: the newest UploadsPerProblem stay.
            Dictionary<string, int> seen = new Dictionary<string, int>();
            for (int i = keep.Count - 1; i >= 0; i--)
            {
                int n;
                seen.TryGetValue(keep[i].Fingerprint, out n);
                seen[keep[i].Fingerprint] = n + 1;
                if (n >= UploadsPerProblem) { delete.Add(keep[i].File); keep.RemoveAt(i); }
            }
            while (keep.Count > HeldMax) { delete.Add(keep[0].File); keep.RemoveAt(0); }
            return delete;
        }

        public const int PendingMaxFiles = 30;
        public const long PendingMaxBytes = 64L * 1024 * 1024;

        /// A report file waiting to be sent.
        public sealed class PendingFile
        {
            public string File;
            public long Bytes;
            public PendingFile(string file, long bytes) { File = file; Bytes = bytes; }
        }

        /// The oldest pending reports to delete so a site that stays down
        /// cannot fill the disk: at most `maxFiles` files and `maxBytes` in
        /// all (the newest one always stays). `oldestFirst` is in the order
        /// they were made.
        public static List<string> PendingToDrop(List<PendingFile> oldestFirst, int maxFiles, long maxBytes)
        {
            List<string> drop = new List<string>();
            long total = 0;
            for (int i = 0; i < oldestFirst.Count; i++) total += oldestFirst[i].Bytes;
            int count = oldestFirst.Count;
            for (int i = 0; i < oldestFirst.Count && (count > maxFiles || total > maxBytes) && count > 1; i++)
            {
                drop.Add(oldestFirst[i].File);
                total -= oldestFirst[i].Bytes;
                count--;
            }
            return drop;
        }

        /// "1 problem report", "2 problem reports".
        public static string Plural(int n, string noun)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + noun + (n == 1 ? "" : "s");
        }

        /// A summary ("ERROR Savestates: restore failed", "CRASH native crash")
        /// in a runner's words, no level tag.
        public static string PlainWords(string summary)
        {
            string s = (summary ?? "").Trim();
            if (s.StartsWith("CRASH", StringComparison.Ordinal)) return "The tool crashed last time";
            string[] tags = new string[] { "ERROR ", "FATAL ", "WARNING ", "UNITY " };
            for (int i = 0; i < tags.Length; i++)
                if (s.StartsWith(tags[i], StringComparison.Ordinal)) { s = s.Substring(tags[i].Length); break; }
            if (s.StartsWith("Unity: [", StringComparison.Ordinal))
            {
                int close = s.IndexOf("] ", StringComparison.Ordinal);
                if (close > 0) s = s.Substring(close + 2);
            }
            return "A tool error: " + s;
        }

        /// The offer's lines: each problem once, with how many reports of it
        /// are held; at most `shown` of them, then "and n more".
        public static List<string> OfferLines(List<ProblemMeta> held, int shown)
        {
            List<string> order = new List<string>();
            Dictionary<string, int> counts = new Dictionary<string, int>();
            Dictionary<string, string> words = new Dictionary<string, string>();
            for (int i = 0; i < held.Count; i++)
            {
                string fp = held[i].Fingerprint;
                if (!counts.ContainsKey(fp)) { order.Add(fp); counts[fp] = 0; words[fp] = held[i].Summary; }
                counts[fp]++;
            }
            List<string> lines = new List<string>();
            for (int i = 0; i < order.Count && i < shown; i++)
                lines.Add(OneLine(PlainWords(words[order[i]]), 90) + (counts[order[i]] > 1 ? " (" + counts[order[i]] + " times)" : ""));
            if (order.Count > shown) lines.Add("and " + (order.Count - shown) + " more");
            return lines;
        }
    }

    /// One problem of a bundle as the site is told: fingerprint, how many
    /// times it has happened on this install, its one-line summary.
    public sealed class ProblemEntry
    {
        public string Fingerprint, Summary;
        public int Count;

        public ProblemEntry(string fingerprint, int count, string summary)
        {
            Fingerprint = fingerprint ?? ""; Count = count; Summary = summary ?? "";
        }
    }

    /// A problem waiting in a bundle (or to be held): what is known when it
    /// happened. `Report` is its problem.txt, written on the game thread.
    public sealed class ProblemItem
    {
        public string Fingerprint, Summary, Text, Level, CrashDir;
        public int Count;
        public byte[] Report;
    }

    /// The bundle of problems being collected (T-0619, author 2026-12-11):
    /// the first problem opens it, it is sent Seconds later or when the game
    /// closes, whichever comes first, and at MaxProblems at once. A problem
    /// already in it is only counted (the count is read when it is sent).
    public sealed class ProblemBundle
    {
        public const double Seconds = 600.0;
        public const int MaxProblems = ProblemRules.MaxBundleProblems;
        /// What a bundle file is read up to: problems put back or found at a
        /// launch may take it past MaxProblems (T-0621); it then goes in
        /// batches of MaxProblems (TakeBatch).
        public const int MaxKept = 4 * MaxProblems;

        public readonly List<ProblemItem> Problems = new List<ProblemItem>();
        /// Time.unscaledTime of the first problem.
        public double OpenedAt;

        public bool Open { get { return Problems.Count > 0; } }
        public bool Full { get { return Problems.Count >= MaxProblems; } }

        public bool Has(string fingerprint)
        {
            for (int i = 0; i < Problems.Count; i++) if (Problems[i].Fingerprint == fingerprint) return true;
            return false;
        }

        /// False when the problem is in the bundle already or it is full.
        public bool Add(ProblemItem item, double now)
        {
            if (Full || Has(item.Fingerprint)) return false;
            if (Problems.Count == 0) OpenedAt = now;
            Problems.Add(item);
            return true;
        }

        /// Takes over the problems of `other` that are not here yet (a closing
        /// bundle put back, or found at the next launch); how many came in.
        /// Past MaxProblems too: these problems were made already, and a full
        /// bundle must not drop them (T-0621); new problems still stop at Full.
        public int Absorb(ProblemBundle other, double now)
        {
            int added = 0;
            for (int i = 0; i < other.Problems.Count; i++)
            {
                ProblemItem p = other.Problems[i];
                if (Has(p.Fingerprint)) continue;
                if (Problems.Count == 0) OpenedAt = now;
                Problems.Add(p);
                added++;
            }
            return added;
        }

        /// The first MaxProblems problems, taken out to be sent (all of them
        /// when there are no more); the rest stay, due at once, and go next.
        public ProblemBundle TakeBatch()
        {
            ProblemBundle batch = new ProblemBundle();
            batch.OpenedAt = OpenedAt;
            int n = Math.Min(Problems.Count, MaxProblems);
            for (int i = 0; i < n; i++) batch.Problems.Add(Problems[i]);
            Problems.RemoveRange(0, n);
            if (Problems.Count > 0) OpenedAt -= Seconds;   // the rest was due with them: it stays due
            return batch;
        }

        /// A closing bundle whose zip could not be made comes back: its problems
        /// join this one, due again after a wait that grows with `failures`
        /// (a minute each, at most ten) - never later than this bundle's own time.
        public void PutBack(ProblemBundle closing, double now, int failures)
        {
            bool wasOpen = Open;
            double earlier = OpenedAt;
            Absorb(closing, now);
            double retry = now - Seconds + Math.Min(60.0 * Math.Max(1, failures), 600.0);
            OpenedAt = wasOpen ? Math.Min(earlier, retry) : retry;
        }

        public bool Due(double now, bool closing)
        {
            return Problems.Count > 0 && (closing || Full || now - OpenedAt >= Seconds);
        }

        /// The open bundle as text, one problem a line (fingerprint, count,
        /// summary, level, crash folder, problem.txt in base 64, tab-separated),
        /// kept on disk so a crash does not lose it.
        public string Write()
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < Problems.Count; i++)
            {
                ProblemItem p = Problems[i];
                sb.Append(p.Fingerprint).Append('\t').Append(p.Count.ToString(CultureInfo.InvariantCulture)).Append('\t')
                  .Append(ProblemRules.OneLine(p.Summary, ProblemRules.MaxSummary)).Append('\t').Append(p.Level ?? "").Append('\t')
                  .Append((p.CrashDir ?? "").Replace('\t', ' ')).Append('\t')
                  .Append(p.Report != null ? Convert.ToBase64String(p.Report) : "").Append('\n');
            }
            return sb.ToString();
        }

        /// A bundle read back (its clock is the caller's); broken lines are skipped.
        public static ProblemBundle Parse(string text)
        {
            ProblemBundle b = new ProblemBundle();
            if (string.IsNullOrEmpty(text)) return b;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length && b.Problems.Count < MaxKept; i++)
            {
                string[] f = lines[i].Split('\t');
                int n;
                if (f.Length != 6 || f[0].Length == 0 || f[0].Length > ProblemRules.MaxFingerprint ||
                    !int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1 || b.Has(f[0])) continue;
                ProblemItem p = new ProblemItem();
                p.Fingerprint = f[0]; p.Count = n; p.Summary = f[2]; p.Level = f[3];
                p.CrashDir = f[4].Length > 0 ? f[4] : null;
                try { p.Report = f[5].Length > 0 ? Convert.FromBase64String(f[5]) : null; }
                catch (FormatException) { continue; }
                p.Text = "";
                b.Problems.Add(p);
            }
            return b;
        }

        /// Seconds left until it is sent (0 when due; -1 when none is open).
        public double DueIn(double now)
        {
            if (Problems.Count == 0) return -1.0;
            return Full ? 0.0 : Math.Max(0.0, Seconds - (now - OpenedAt));
        }
    }

    /// The sidecar of one report zip (<name>.meta): what the upload headers
    /// need and when it was made.
    public sealed class ProblemMeta
    {
        public string File = "";
        public string Fingerprint = "";
        public string Summary = "";
        public int Count = 1;
        public string Version = "";
        public DateTime CreatedUtc = DateTime.MinValue;
        /// The bundle's problems (a v0.24.453 single report has none here: Entries()).
        public readonly List<ProblemEntry> Problems = new List<ProblemEntry>();

        private const string Stamp = "yyyy-MM-dd HH:mm:ss";

        /// Every problem of the zip; a one-problem meta gives its one.
        public List<ProblemEntry> Entries()
        {
            if (Problems.Count > 0) return Problems;
            List<ProblemEntry> one = new List<ProblemEntry>();
            one.Add(new ProblemEntry(Fingerprint, Count, Summary));
            return one;
        }

        public string Write()
        {
            string first = Problems.Count > 0 ? Problems[0].Fingerprint : Fingerprint;
            string firstSummary = Problems.Count > 0 ? Problems[0].Summary : Summary;
            int firstCount = Problems.Count > 0 ? Problems[0].Count : Count;
            StringBuilder sb = new StringBuilder();
            sb.Append("fingerprint: ").Append(first).Append('\n');
            sb.Append("summary: ").Append(ProblemRules.OneLine(firstSummary, ProblemRules.MaxSummary)).Append('\n');
            sb.Append("count: ").Append(firstCount.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("version: ").Append(Version).Append('\n');
            sb.Append("created: ").Append(CreatedUtc.ToString(Stamp, CultureInfo.InvariantCulture)).Append('\n');
            for (int i = 0; i < Problems.Count; i++)
                sb.Append("problem: ").Append(Problems[i].Fingerprint).Append('\t')
                  .Append(Problems[i].Count.ToString(CultureInfo.InvariantCulture)).Append('\t')
                  .Append(ProblemRules.OneLine(Problems[i].Summary, ProblemRules.MaxSummary)).Append('\n');
            return sb.ToString();
        }

        /// Never null: a missing or broken field stays at its default.
        public static ProblemMeta Parse(string text, string file)
        {
            ProblemMeta m = new ProblemMeta();
            m.File = file ?? "";
            if (text == null) return m;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                int c = lines[i].IndexOf(": ", StringComparison.Ordinal);
                if (c <= 0) continue;
                string key = lines[i].Substring(0, c), value = lines[i].Substring(c + 2).Trim();
                if (key == "fingerprint") m.Fingerprint = value.Length > ProblemRules.MaxFingerprint ? value.Substring(0, ProblemRules.MaxFingerprint) : value;
                else if (key == "summary") m.Summary = value;
                else if (key == "problem")
                {
                    string[] parts = lines[i].Substring(c + 2).Split(new char[] { '\t' }, 3);
                    int n;
                    if (parts.Length == 3 && parts[0].Trim().Length > 0 && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n > 0)
                        m.Problems.Add(new ProblemEntry(parts[0].Trim(), n, parts[2].Trim()));
                }
                else if (key == "version") m.Version = value;
                else if (key == "count") { int n; if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n > 0) m.Count = n; }
                else if (key == "created")
                {
                    DateTime d;
                    if (DateTime.TryParseExact(value, Stamp, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) m.CreatedUtc = d;
                }
            }
            return m;
        }
    }

    /// How many times each problem has happened on this install and how many
    /// reports were made of it (kept in problems/ledger.txt, one row a line:
    /// fingerprint|seen|made|last yyyy-MM-dd|summary).
    public sealed class ProblemLedger
    {
        private sealed class Row
        {
            public string Fingerprint;
            public int Seen, Made;
            public string Last = "";
            public string Summary = "";
        }

        private const int MaxRows = 500;
        private readonly Dictionary<string, Row> _rows = new Dictionary<string, Row>();

        public int Rows { get { return _rows.Count; } }

        /// Counts one more time the problem happened; the new total.
        public int Seen(string fingerprint, string summary, DateTime nowUtc)
        {
            Row r;
            if (!_rows.TryGetValue(fingerprint, out r))
            {
                if (_rows.Count >= MaxRows) DropOldest();
                r = new Row();
                r.Fingerprint = fingerprint;
                _rows[fingerprint] = r;
            }
            r.Seen++;
            r.Last = nowUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (!string.IsNullOrEmpty(summary)) r.Summary = ProblemRules.OneLine(summary, ProblemRules.MaxSummary);
            return r.Seen;
        }

        public int SeenCount(string fingerprint)
        {
            Row r;
            return _rows.TryGetValue(fingerprint, out r) ? r.Seen : 0;
        }

        public int MadeCount(string fingerprint)
        {
            Row r;
            return _rows.TryGetValue(fingerprint, out r) ? r.Made : 0;
        }

        /// A report may still be made of this problem.
        public bool CanMake(string fingerprint)
        {
            return MadeCount(fingerprint) < ProblemRules.UploadsPerProblem;
        }

        public void Made(string fingerprint)
        {
            Row r;
            if (_rows.TryGetValue(fingerprint, out r)) r.Made++;
        }

        /// A report that could not be built gives its count back.
        public void Unmake(string fingerprint)
        {
            Row r;
            if (_rows.TryGetValue(fingerprint, out r) && r.Made > 0) r.Made--;
        }

        private void DropOldest()
        {
            string oldest = null, oldestLast = null;
            foreach (KeyValuePair<string, Row> kv in _rows)
                if (oldest == null || string.CompareOrdinal(kv.Value.Last, oldestLast) < 0) { oldest = kv.Key; oldestLast = kv.Value.Last; }
            if (oldest != null) _rows.Remove(oldest);
        }

        public string Write()
        {
            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<string, Row> kv in _rows)
                sb.Append(kv.Key).Append('|').Append(kv.Value.Seen).Append('|').Append(kv.Value.Made).Append('|')
                  .Append(kv.Value.Last).Append('|').Append(kv.Value.Summary).Append('\n');
            return sb.ToString();
        }

        public static ProblemLedger Parse(string text)
        {
            ProblemLedger l = new ProblemLedger();
            if (string.IsNullOrEmpty(text)) return l;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length && l._rows.Count < MaxRows; i++)
            {
                string[] p = lines[i].Split(new char[] { '|' }, 5);
                if (p.Length < 4 || p[0].Length == 0 || p[0].Length > ProblemRules.MaxFingerprint) continue;
                Row r = new Row();
                r.Fingerprint = p[0];
                if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.Seen) || r.Seen < 0) continue;
                if (!int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.Made) || r.Made < 0) continue;
                r.Last = p[3];
                r.Summary = p.Length > 4 ? p[4] : "";
                l._rows[r.Fingerprint] = r;
            }
            return l;
        }
    }
}
