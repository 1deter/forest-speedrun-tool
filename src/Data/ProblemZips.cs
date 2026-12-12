using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // How a problem bundle's zips are put together (T-0619), without the
    // files: the module reads the files and writes the result, this decides
    // what goes in which zip - so the layout, the logs once per bundle, the
    // split over the cap and the merge of held reports are tested.
    //
    //   bundle.txt                       the index of this zip
    //   problems/<n>-<fp8>/problem.txt   one folder per problem (+ crash/...)
    //   logs/... unity/... config/...    once, at the root
    // ------------------------------------------------------------------
    public sealed class ProblemOwn
    {
        public ProblemEntry Entry;
        /// The problem's own files, named relative to its folder ("problem.txt", "crash/error.log").
        public List<ZipItem> Files = new List<ZipItem>();

        public ProblemOwn(ProblemEntry entry) { Entry = entry; }

        public long Bytes
        {
            get
            {
                long n = 0;
                for (int i = 0; i < Files.Count; i++) n += Files[i].Data.Length;
                return n;
            }
        }
    }

    /// One zip of a bundle, ready to be written.
    public sealed class AssembledZip
    {
        /// "" for a bundle in one zip, "_p1of3", "_p2of3"... for a split one
        /// (added to the file name; the count tells a launch whether every part was written).
        public string Suffix = "";
        public List<ZipItem> Items = new List<ZipItem>();
        public ProblemMeta Meta = new ProblemMeta();
        /// False when the zip is still over the cap with the logs cut.
        public bool Fits = true;
    }

    public static class ProblemZips
    {
        /// Room kept in a zip for the logs' tails when problems are split into zips.
        public const long SharedReserve = 1024 * 1024;

        public static string Fp8(string fp)
        {
            fp = fp ?? "";
            return fp.Length > 8 ? fp.Substring(0, 8) : fp;
        }

        /// The zips of a bundle: the problems split into groups that fit the
        /// cap with the shared files (the logs), each zip with its own copy of
        /// the shared items (cut to fit) and its own folders numbered from 1.
        public static List<AssembledZip> Assemble(List<ProblemOwn> problems, List<ZipItem> shared, string installId,
                                                  string pluginVersion, DateTime nowUtc, string why, long cap)
        {
            List<long> sizes = new List<long>();
            for (int i = 0; i < problems.Count; i++) sizes.Add(problems[i].Bytes);
            List<List<int>> groups = ProblemRules.SplitProblems(sizes, cap - SharedReserve);
            List<AssembledZip> zips = new List<AssembledZip>();
            for (int g = 0; g < groups.Count; g++)
            {
                AssembledZip z = new AssembledZip();
                z.Suffix = groups.Count > 1 ? ProblemFiles.PartSuffix(g + 1, groups.Count) : "";
                StringBuilder index = new StringBuilder();
                index.Append("Problem bundle\nPlugin: v").Append(pluginVersion).Append("\nInstall: ").Append(installId)
                     .Append("\nMade (UTC): ").Append(nowUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))
                     .Append("\nSent because: ").Append(why)
                     .Append("\nPart ").Append(g + 1).Append(" of ").Append(groups.Count)
                     .Append("\nProblems: ").Append(groups[g].Count).Append('\n');
                for (int m = 0; m < groups[g].Count; m++)
                {
                    ProblemOwn p = problems[groups[g][m]];
                    string folder = "problems/" + (m + 1) + "-" + Fp8(p.Entry.Fingerprint) + "/";
                    for (int a = 0; a < p.Files.Count; a++)
                        z.Items.Add(new ZipItem(folder + p.Files[a].Name, p.Files[a].Data, p.Files[a].Trimmable));
                    index.Append("  ").Append(folder).Append(" - ").Append(p.Entry.Summary).Append('\n');
                    z.Meta.Problems.Add(new ProblemEntry(p.Entry.Fingerprint, p.Entry.Count, p.Entry.Summary));
                }
                z.Items.Insert(0, new ZipItem("bundle.txt", new UTF8Encoding(false).GetBytes(index.ToString()), false));
                for (int a = 0; a < shared.Count; a++) z.Items.Add(new ZipItem(shared[a].Name, shared[a].Data, shared[a].Trimmable));
                z.Fits = ProblemRules.Fit(z.Items, cap);
                z.Meta.Version = pluginVersion;
                z.Meta.CreatedUtc = nowUtc;
                z.Meta.Fingerprint = z.Meta.Problems[0].Fingerprint;
                z.Meta.Summary = z.Meta.Problems[0].Summary;
                z.Meta.Count = z.Meta.Problems[0].Count;
                zips.Add(z);
            }
            return zips;
        }

        /// A held report's zip taken apart for the merge: its problem's own
        /// files into `own` (named relative to the problem's folder; the old
        /// single-report layout "report.txt" / "problem.txt" + "crash/..." is
        /// read too), everything else into `shared` - only when `newest`, so
        /// the logs of the newest held zip are the ones kept.
        public static void FromHeldZip(List<ZipItem> all, bool newest, List<ZipItem> own, List<ZipItem> shared)
        {
            for (int a = 0; a < all.Count; a++)
            {
                string name = all[a].Name;
                if (name.StartsWith("problems/", StringComparison.Ordinal))
                {
                    int slash = name.IndexOf('/', 9);
                    if (slash > 0) own.Add(new ZipItem(name.Substring(slash + 1), all[a].Data, !name.EndsWith("/problem.txt", StringComparison.Ordinal)));
                }
                else if (name == "problem.txt" || name == "report.txt") own.Add(new ZipItem("problem.txt", all[a].Data, false));
                else if (name.StartsWith("crash/", StringComparison.Ordinal)) own.Add(new ZipItem(name, all[a].Data, true));
                else if (newest && name != "bundle.txt") shared.Add(new ZipItem(name, all[a].Data, !name.StartsWith("config/", StringComparison.Ordinal)));
            }
        }
    }

    /// The files that keep a bundle safe from a crash or a quit (T-0619): a
    /// bundle being made lives in closing-<stem>.txt until its zip is in
    /// pending, so the next launch finds it, and skips it when the zip is
    /// already there.
    public static class ProblemFiles
    {
        public const string ClosingPrefix = "closing-";
        public const string ClosingSuffix = ".txt";

        public static string ClosingName(string stem) { return ClosingPrefix + stem + ClosingSuffix; }

        /// The bundle's stem of a closing file name; null for another file.
        public static string StemOf(string fileName)
        {
            if (fileName == null || !fileName.StartsWith(ClosingPrefix, StringComparison.Ordinal) ||
                !fileName.EndsWith(ClosingSuffix, StringComparison.Ordinal) || fileName.Length <= ClosingPrefix.Length + ClosingSuffix.Length) return null;
            return fileName.Substring(ClosingPrefix.Length, fileName.Length - ClosingPrefix.Length - ClosingSuffix.Length);
        }

        public static string PartSuffix(int part, int parts)
        {
            return "_p" + part.ToString(CultureInfo.InvariantCulture) + "of" + parts.ToString(CultureInfo.InvariantCulture);
        }

        /// Its zip, or every part of a split one, is in pending already (names
        /// of the files there). Some parts only (a worker stopped by a quit
        /// between two parts, T-0621) is not done: the bundle is made again,
        /// and StrayParts names the parts to delete so none goes twice. A
        /// part named "_pN" by v0.24.459 and older carries no count and counts as done.
        public static bool IsDone(string stem, IEnumerable<string> pendingNames)
        {
            int parts = 0;
            List<int> seen = new List<int>();
            foreach (string n in pendingNames)
            {
                if (n == stem + ".zip") return true;
                int part, of;
                if (!ParsePart(stem, n, out part, out of)) continue;
                if (of == 0) return true;   // the old naming
                parts = of;
                if (!seen.Contains(part)) seen.Add(part);
            }
            return parts > 0 && seen.Count >= parts;
        }

        /// The part zips of `stem` in pending (names), for a bundle that is made again.
        public static List<string> StrayParts(string stem, IEnumerable<string> pendingNames)
        {
            List<string> found = new List<string>();
            foreach (string n in pendingNames)
            {
                int part, of;
                if (ParsePart(stem, n, out part, out of)) found.Add(n);
            }
            return found;
        }

        /// "<stem>_p<part>of<of>.zip" (or "<stem>_p<part>.zip", of = 0).
        private static bool ParsePart(string stem, string name, out int part, out int of)
        {
            part = 0; of = 0;
            string head = stem + "_p";
            if (name == null || !name.StartsWith(head, StringComparison.Ordinal) || !name.EndsWith(".zip", StringComparison.Ordinal)) return false;
            string mid = name.Substring(head.Length, name.Length - head.Length - 4);
            int at = mid.IndexOf("of", StringComparison.Ordinal);
            string a = at < 0 ? mid : mid.Substring(0, at);
            if (!int.TryParse(a, NumberStyles.None, CultureInfo.InvariantCulture, out part) || part < 1) return false;
            if (at < 0) return true;
            return int.TryParse(mid.Substring(at + 2), NumberStyles.None, CultureInfo.InvariantCulture, out of) && of >= part;
        }
    }
}
