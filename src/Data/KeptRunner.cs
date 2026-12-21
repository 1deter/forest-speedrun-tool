using System;
using System.Collections.Generic;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Who this PC's runner is on a website, kept outside the game folder
    // (T-1059). The runner id and the token that proves it lived only in
    // BepInEx/config, so a reinstall lost both and the first finished run
    // registered a second runner under the same name; the site cannot tell
    // the two are one person, since the id is random (T-0478).
    //
    // One line per website address, so a test site's runner never replaces
    // the real one:
    //
    //   runner|<site url>|<runner id>|<token>|<linked speedrun.com name>
    //
    // Pure: the text only (RunUploadModule reads and writes the file).
    // ------------------------------------------------------------------
    public sealed class KeptRunner
    {
        public const string FolderName = "ForestOverlay";
        public const string FileName = "runner.txt";

        public string Url = "", RunnerId = "", Token = "", LinkedName = "";

        /// The runner kept for `url`, or null: none, or a line that is not whole.
        public static KeptRunner Find(string text, string url)
        {
            List<KeptRunner> all = Parse(text);
            for (int i = 0; i < all.Count; i++) if (all[i].Url == Key(url)) return all[i];
            return null;
        }

        /// The text with `keep` as its site's runner; the other sites' lines stay.
        public static string With(string text, KeptRunner keep)
        {
            List<KeptRunner> all = Others(text, keep.Url);
            all.Add(keep);
            return Write(all);
        }

        /// The text without the site's runner.
        public static string Without(string text, string url) { return Write(Others(text, url)); }

        /// The file's next text for an install holding `token`, which `issuer`
        /// (a site address) gave it. The same text back = nothing to write.
        /// While the config points at another site than the issuer (a test
        /// on a local one) nothing changes: that site's refusal says nothing
        /// about the token, and its line is not this token's.
        public static string Next(string text, string url, string issuer, string token, string runnerId, string linkedName, bool refused)
        {
            text = text ?? "";
            if (string.IsNullOrEmpty(token) || Key(url) != Key(issuer)) return text;
            KeptRunner had = Find(text, url);
            if (refused) return had != null && had.Token == token ? Without(text, url) : text;
            if (!IsRunnerId(runnerId)) return text;
            if (had != null && had.Token == token && had.RunnerId == runnerId && had.LinkedName == Clean(linkedName)) return text;
            KeptRunner k = new KeptRunner();
            k.Url = url; k.RunnerId = runnerId; k.Token = token; k.LinkedName = linkedName;
            return With(text, k);
        }

        private static List<KeptRunner> Others(string text, string url)
        {
            List<KeptRunner> all = Parse(text);
            string key = Key(url);
            for (int i = all.Count - 1; i >= 0; i--) if (all[i].Url == key) all.RemoveAt(i);
            return all;
        }

        private static List<KeptRunner> Parse(string text)
        {
            List<KeptRunner> all = new List<KeptRunner>();
            string[] lines = (text ?? "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string[] p = lines[i].TrimEnd('\r').Split('|');
                if (p.Length != 5 || p[0] != "runner" || p[1].Length == 0 || !IsRunnerId(p[2]) || p[3].Length == 0) continue;
                KeptRunner k = new KeptRunner();
                k.Url = Key(p[1]); k.RunnerId = p[2]; k.Token = p[3]; k.LinkedName = p[4];
                all.Add(k);
            }
            return all;
        }

        private static string Write(List<KeptRunner> all)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("# ForestOverlay: who this PC's runner is on the website, so a reinstall stays the same runner. Keep it private.\n");
            for (int i = 0; i < all.Count; i++)
                sb.Append("runner|").Append(Key(all[i].Url)).Append('|').Append(Clean(all[i].RunnerId)).Append('|')
                  .Append(Clean(all[i].Token)).Append('|').Append(Clean(all[i].LinkedName)).Append('\n');
            return sb.ToString();
        }

        /// The site's own form of an id: `r-` + 16 lowercase hex digits.
        public static bool IsRunnerId(string id)
        {
            if (id == null || id.Length != 18 || !id.StartsWith("r-", StringComparison.Ordinal)) return false;
            for (int i = 2; i < id.Length; i++)
                if (!((id[i] >= '0' && id[i] <= '9') || (id[i] >= 'a' && id[i] <= 'f'))) return false;
            return true;
        }

        private static string Key(string url) { return Clean(SiteProtocol.TrimUrl(url)).ToLowerInvariant(); }

        private static string Clean(string s) { return (s ?? "").Replace('|', ' ').Replace('\n', ' ').Replace('\r', ' ').Trim(); }
    }
}
