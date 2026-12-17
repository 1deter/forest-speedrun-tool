using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Every address the updater asks (T-0864). With no base (every
    // Release build) they are GitHub's, exactly as before: the API's
    // release endpoints and the release's download addresses.
    //
    // The Dev build can point them all at another base (cfg
    // [Network] DevUpdateBaseUrl), laid out like GitHub's:
    //   <base>/releases/latest
    //   <base>/releases?per_page=1
    //   <base>/releases/download/v<version>/<file>
    // so a rig (T-0612 arm U: the startup update check on, ~500 first
    // loads) can run the check against a local server without polling
    // api.github.com (CLAUDE.md rule 4). tools/GcHammer/fake-release.py
    // answers those paths.
    // ------------------------------------------------------------------
    public static class UpdateUrls
    {
        public const string ApiRoot = "https://api.github.com/repos/";
        public const string DownloadRoot = "https://github.com/";

        /// The stable channel's release (an object).
        public static string Latest(string repo, string baseUrl)
        {
            return (baseUrl ?? ApiRoot + repo) + "/releases/latest";
        }

        /// The newest release, pre-releases included (an array of one).
        public static string Newest(string repo, string baseUrl)
        {
            return (baseUrl ?? ApiRoot + repo) + "/releases?per_page=1";
        }

        /// A file of release `version` ("0.24.440"), from its download address.
        public static string Asset(string repo, string baseUrl, string version, string file)
        {
            return (baseUrl ?? DownloadRoot + repo) + "/releases/download/v" + version + "/" + file;
        }

        /// The cfg value as a base: null when empty (GitHub), else the
        /// trimmed address without a trailing '/'. A value that is not a
        /// plain http(s) address is null with `why` set, so the caller
        /// logs it and stays on GitHub.
        public static string Normalize(string raw, out string why)
        {
            why = null;
            if (raw == null) return null;
            string s = raw.Trim();
            if (s.Length == 0) return null;
            while (s.EndsWith("/", StringComparison.Ordinal)) s = s.Substring(0, s.Length - 1);
            bool scheme = s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                          s.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            if (!scheme) { why = "not an http:// or https:// address"; return null; }
            int host = s.IndexOf("://", StringComparison.Ordinal) + 3;
            if (s.Length <= host) { why = "no host"; return null; }
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c <= ' ' || c == '?' || c == '#') { why = "a space, '?' or '#' in it"; return null; }
            }
            return s;
        }
    }
}
