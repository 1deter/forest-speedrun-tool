using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The SHA-256 of every DLL a release ships (T-0475, author 2026-12-08:
    // the updater refuses a download whose hash differs or has none).
    //
    // CI writes SHA256SUMS.txt beside the DLLs (the `sha256sum` format:
    // "<64 hex>  <file>", a '*' before the name in binary mode) and puts
    // the same lines in the release's notes under a "SHA-256" heading.
    // The updater fetches the file by the release's download address
    // (github.com, no API call) and checks each DLL before staging it.
    // ------------------------------------------------------------------
    public static class ReleaseHashes
    {
        public const string File = "SHA256SUMS.txt";
        /// The notes' heading over the hash lines; ReleaseJson.PlainNotes stops there.
        public const string NotesHeading = "SHA-256";

        /// The hash list of release `version` ("0.24.440"), from its download address.
        public static string Url(string repo, string version)
        {
            return "https://github.com/" + repo + "/releases/download/v" + version + "/" + File;
        }

        /// file name -> lower-case hex; lines that are not a hash line are skipped.
        public static Dictionary<string, string> Parse(string text)
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(text)) return map;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length < 66) continue;
                string hex = line.Substring(0, 64);
                if (!IsHex(hex) || (line[64] != ' ' && line[64] != '\t')) continue;
                string name = line.Substring(65).Trim();
                if (name.StartsWith("*", StringComparison.Ordinal)) name = name.Substring(1);
                if (name.Length == 0) continue;
                map[name] = hex.ToLowerInvariant();
            }
            return map;
        }

        public static string Sha256Hex(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(data);
                StringBuilder sb = new StringBuilder(64);
                for (int i = 0; i < h.Length; i++) sb.Append(h[i].ToString("x2"));
                return sb.ToString();
            }
        }

        /// Null when `data` is the `file` the list names, else why not
        /// (words for the Updates tab and the log).
        public static string Check(Dictionary<string, string> sums, string file, byte[] data)
        {
            string want;
            if (sums == null || !sums.TryGetValue(file, out want))
                return "the release publishes no SHA-256 for " + file;
            if (data == null) return "nothing downloaded";
            string got = Sha256Hex(data);
            return got == want ? null
                : file + " does not match the release's SHA-256 (got " + got.Substring(0, 12) + "..., want " + want.Substring(0, 12) + "...)";
        }

        public enum Verdict { Accept, Wait, Refuse }

        /// The updater's gate for one downloaded DLL (UpdateChecker.Download
        /// and FetchPracticeFile): Wait while the list itself still answers
        /// 404 and `listMayCome` (a release published a moment ago), Refuse
        /// on a mismatch or a list that names no hash for it, else Accept.
        /// `why` is the log's reason (null on Accept).
        public static Verdict Gate(Dictionary<string, string> sums, long listStatus, bool listMayCome,
                                   string file, byte[] data, out string why)
        {
            if ((sums == null || sums.Count == 0) && listStatus == 404 && listMayCome)
            {
                why = "its " + File + " is not downloadable yet (404)";
                return Verdict.Wait;
            }
            why = Check(sums, file, data);
            return why == null ? Verdict.Accept : Verdict.Refuse;
        }

        private static bool IsHex(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'))) return false;
            }
            return true;
        }
    }
}
