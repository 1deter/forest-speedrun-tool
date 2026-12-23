using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The website's side of a run upload (forest.deter.cloud, site/ in this
    // repo): what to send, and what each answer means. Pure, so the
    // decisions are tested; the requests are Modules/RunUploadModule's.
    //
    //   POST /api/register  {"runner":"r-...","name":"..."}  -> {"token":"ft_..."}
    //                       409 = the id is registered already (its token
    //                       was lost - the author can reset it)
    //   POST /api/runs      a .foseg (segment + [attempt]s), Bearer token
    //                       200 stored (or already there), 400 / 422 refused
    //                       (another route version, not a bundle), 401 the
    //                       token is not known, 429 too many. With
    //                       ?discord=1 (the runner's Discord posts switch,
    //                       T-0479) the site may post a new PB to Discord;
    //                       POST /api/held/release takes the same
    //   POST /api/submissions  a .foseg (segment + start state, no
    //                       attempts), Bearer token -> {"id":n,"replaced":b}:
    //                       a spot for the author to approve as a community
    //                       spot; a runner's second submit of the same spot
    //                       replaces the one still waiting
    //   DELETE /api/spots/<id>  Bearer token -> {"runs":n}: the runner's own
    //                       spot off the site (they first uploaded on it);
    //                       403 not theirs / a community spot, 404 not on
    //                       the site, 409 other runners have runs on it
    //   POST /api/attempts  {"attempt":"a-...","category":"...","spot":"..."},
    //                       Bearer -> {"nonce":"..."}: a run mode attempt
    //                       starts (docs/run-mode.md phase 2)
    //   POST /api/attempts/<id>/checkpoints  {"step":n,"head":"<64 hex>"},
    //                       about once a minute; 429 = too soon
    //   POST /api/attempts/<id>/log  the attempt's log (Data/AttemptChain)
    //                       -> {"verdict":"green|amber|red","why":[...]};
    //                       409 = a different log is in already
    // ------------------------------------------------------------------
    public enum UploadOutcome
    {
        Done,        // stored (or already on the site) - drop the file
        Refused,     // the site will never take this file - set it aside
        TokenBad,    // stop until the token is sorted out
        RetryLater,  // network, rate limit, server trouble
    }

    public static class SiteProtocol
    {
        /// Why nothing goes up, with where to change it (the run file's and
        /// the practice file's upload lines).
        public const string SendingOff = "sending is off (Settings > GENERAL)";

        /// The answer to "Upload this spot's saved runs" once `count` runs
        /// are queued (I-0063: with sending off they wait, and it says so).
        public static string SavedRunsQueued(int count, string spotName, bool sendOn)
        {
            string s = count.ToString(CultureInfo.InvariantCulture) + (count == 1 ? " run" : " runs");
            return sendOn ? "sending " + s : s + (count == 1 ? " waits: " : " wait: ") + SendingOff;
        }

        public const string DefaultUrl = "https://forest.deter.cloud";

        /// What to do with a pending upload after this answer. `code` 0 =
        /// no answer (network error).
        public static UploadOutcome Classify(long code)
        {
            if (code >= 200 && code < 300) return UploadOutcome.Done;
            if (code == 401) return UploadOutcome.TokenBad;
            if (code == 400 || code == 413 || code == 422) return UploadOutcome.Refused;
            return UploadOutcome.RetryLater;
        }

        /// The same for an attempt's log: 409 = another log of that attempt is in
        /// (never replaced) or its id is someone else's, so no retry helps.
        public static UploadOutcome ClassifyLog(long code)
        {
            return Classify(code == 409 ? 422 : code);
        }

        /// Seconds to wait before retry n (1-based): 30 s doubling to 15 min.
        public static float RetryDelay(int failures)
        {
            float d = 30f;
            for (int i = 1; i < failures && d < 900f; i++) d *= 2f;
            return Math.Min(d, 900f);
        }

        public static string RegisterBody(string runnerId, string name)
        {
            return "{\"runner\":" + JsonString(runnerId) + ",\"name\":" + JsonString(name) + "}";
        }

        /// Where a run bundle goes: `?discord=1` when the runner switched on
        /// Discord posts of their PBs (T-0479: the runner's choice, off by
        /// default; the site posts none for an upload without it).
        public static string RunsUrl(string baseUrl, bool postPbs)
        {
            return TrimUrl(baseUrl) + "/api/runs" + (postPbs ? "?discord=1" : "");
        }

        /// The move to a random runner id (T-0478): POST /api/runner/rekey with the token.
        public static string RekeyBody(string newRunnerId)
        {
            return "{\"runner\":" + JsonString(newRunnerId) + "}";
        }

        /// A string field of a flat JSON object ("token", "error"); null
        /// when missing. Enough for the site's small answers.
        public static string Field(string json, string name)
        {
            if (string.IsNullOrEmpty(json)) return null;
            string key = "\"" + name + "\"";
            int k = json.IndexOf(key, StringComparison.Ordinal);
            if (k < 0) return null;
            int colon = json.IndexOf(':', k + key.Length);
            if (colon < 0) return null;
            int q = colon + 1;
            while (q < json.Length && json[q] == ' ') q++;
            if (q >= json.Length || json[q] != '"') return null;

            StringBuilder sb = new StringBuilder();
            for (int i = q + 1; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '"') return sb.ToString();
                if (c == '\\' && i + 1 < json.Length)
                {
                    char e = json[++i];
                    if (e == 'n') sb.Append('\n');
                    else if (e == 't') sb.Append('\t');
                    else if (e == 'u' && i + 4 < json.Length)
                    {
                        int cp;
                        if (int.TryParse(json.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out cp))
                            sb.Append((char)cp);
                        i += 4;
                    }
                    else sb.Append(e);
                }
                else sb.Append(c);
            }
            return null;
        }

        /// The numbers of a JSON array field ("added": [12, 13]).
        public static List<long> Ids(string json, string name)
        {
            List<long> ids = new List<long>();
            if (string.IsNullOrEmpty(json)) return ids;
            int k = json.IndexOf("\"" + name + "\"", StringComparison.Ordinal);
            if (k < 0) return ids;
            int open = json.IndexOf('[', k);
            int close = open < 0 ? -1 : json.IndexOf(']', open);
            if (close < 0) return ids;
            string[] parts = json.Substring(open + 1, close - open - 1).Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                long v;
                if (long.TryParse(parts[i].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) ids.Add(v);
            }
            return ids;
        }

        /// A whole-number field of a flat JSON object ("id": 12); -1 when
        /// missing.
        public static long Number(string json, string name)
        {
            if (string.IsNullOrEmpty(json)) return -1;
            string key = "\"" + name + "\"";
            int k = json.IndexOf(key, StringComparison.Ordinal);
            int colon = k < 0 ? -1 : json.IndexOf(':', k + key.Length);
            if (colon < 0) return -1;
            int a = colon + 1;
            while (a < json.Length && json[a] == ' ') a++;
            int b = a;
            while (b < json.Length && char.IsDigit(json[b])) b++;
            long v;
            return b > a && long.TryParse(json.Substring(a, b - a), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : -1;
        }

        /// Why a spot cannot be submitted as a community spot; null = it can.
        /// Community ids must be the hidden random kind (`s-` + hex, v0.24.74):
        /// an old id (`spot.my.new-spot-3`) is shared by many runners' first
        /// spots, and the plugin skips a pack entry whose id a runner has.
        public static string SubmitRefusal(string segmentId, bool hasAttempts)
        {
            if (!IsRandomId(segmentId))
                return "This entry has an old-style id that other runners' spots share. Duplicate it, Save the copy and submit that.";
            if (hasAttempts) return "A community spot carries no times - submit it without attempts.";
            return null;
        }

        /// The upload to send again with the route's start state after the
        /// site answered `"startstate": "wanted"` (T-0194): the same bundle
        /// plus `stateText` (the spot's .fosave here). Null, with why, when
        /// there is nothing right to send - the bundle already carried one
        /// (the site refused it: never loop), the segment has no startstate
        /// line, there is no state here, or it is not the one the route was
        /// timed from.
        public static string StartStateResend(string bundleText, string stateText, out string why)
        {
            string error;
            SegmentBundle b = SegmentBundle.Parse(bundleText, out error, null);
            if (b == null) { why = "the queued file is unreadable (" + error + ")"; return null; }
            if (b.StartState != null) { why = "the site did not keep the start state sent"; return null; }
            if (string.IsNullOrEmpty(b.Segment.StartState)) { why = "the spot has no start state"; return null; }
            if (stateText == null) { why = "no start state for it on this PC"; return null; }
            SavestateFile f = SavestateFile.Parse(stateText, out error);
            if (f == null) { why = "the start state here is unreadable (" + error + ")"; return null; }
            if (!f.StateMatches(b.Segment.StartState)) { why = "the start state here is not the one the route was timed from"; return null; }
            b.StartState = stateText;
            why = null;
            return b.Write();
        }

        /// `s-` + 12 to 32 hex digits (PracticeModule.NewId).
        public static bool IsRandomId(string id)
        {
            if (id == null || id.Length < 14 || id.Length > 34 || !id.StartsWith("s-", StringComparison.Ordinal)) return false;
            for (int i = 2; i < id.Length; i++)
                if (!Uri.IsHexDigit(id[i])) return false;
            return true;
        }

        /// How many of `texts` from `from` on go into one upload: at least one, at most `most`, and no
        /// further one once they hold `chars` together.
        public static int BundleCount(IList<string> texts, int from, int most, int chars)
        {
            int n = 0;
            long size = 0;
            while (from + n < texts.Count && n < most)
            {
                size += texts[from + n].Length;
                if (n > 0 && size > chars) break;
                n++;
            }
            return n;
        }

        /// The `runner|<id>|<name>` line of a .run text; false when absent.
        public static bool RunnerOf(string runText, out string id, out string name)
        {
            id = null; name = null;
            if (string.IsNullOrEmpty(runText)) return false;
            string[] lines = runText.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("s|") || line.StartsWith("v|")) break;
                if (!line.StartsWith("runner|")) continue;
                string[] p = line.Split('|');
                if (p.Length < 2 || p[1].Length == 0) return false;
                id = p[1];
                name = p.Length > 2 ? p[2] : "";
                return true;
            }
            return false;
        }

        public static string AttemptStartBody(string attemptId, string category, string spot)
        {
            return AttemptStartBody(attemptId, category, spot, false);
        }

        /// With `hold` (T-0292): the runner holds their runs back, so the site keeps the attempt off its lists until released.
        public static string AttemptStartBody(string attemptId, string category, string spot, bool hold)
        {
            return "{\"attempt\":" + JsonString(attemptId) + ",\"category\":" + JsonString(category) +
                   ",\"spot\":" + JsonString(spot) + (hold ? ",\"hold\":true" : "") + "}";
        }

        /// An attempt's log goes here; `?hold=1` when the attempt was held (an
        /// attempt started offline has only its log to carry the mark; the mark
        /// is never in the chained log itself, T-0292).
        public static string AttemptLogUrl(string baseUrl, string attemptId, bool hold)
        {
            return TrimUrl(baseUrl) + "/api/attempts/" + attemptId + "/log" + (hold ? "?hold=1" : "");
        }

        // --- hold back (T-0292) -------------------------------------------------------

        /// GET (Bearer) -> { runs, attempts }: how many of the runner's uploads are held.
        public static string HeldUrl(string baseUrl)
        {
            return TrimUrl(baseUrl) + "/api/held";
        }

        /// POST (Bearer) shows every held run and attempt -> { runs, attempts }.
        /// `?discord=1` when the runner has Discord posts on: the site posts the
        /// personal bests on release only with it.
        public static string ReleaseUrl(string baseUrl, bool postPbs)
        {
            return TrimUrl(baseUrl) + "/api/held/release" + (postPbs ? "?discord=1" : "");
        }

        /// The two counts of a /api/held or release answer; false when it is not one.
        public static bool HeldCounts(string json, out int runs, out int attempts)
        {
            long r = Number(json, "runs"), a = Number(json, "attempts");
            runs = r < 0 ? 0 : (int)Math.Min(r, int.MaxValue);
            attempts = a < 0 ? 0 : (int)Math.Min(a, int.MaxValue);
            return r >= 0 && a >= 0;
        }

        private static string RunsWord(int n)
        {
            return n + (n == 1 ? " run" : " runs");
        }

        /// The line under the switch while it is on; `held` < 0 = not asked yet.
        public static string HeldStatusWords(int held)
        {
            return held > 0 ? "Held back: " + RunsWord(held) + " on the website, not shown yet."
                            : "Held back: the next runs will not be shown.";
        }

        /// The button's words after one click on the checked switch; `held` < 0 = unknown.
        public static string HeldConfirmWords(int held)
        {
            return held > 0 ? "Click again to show " + held + (held == 1 ? " held run" : " held runs")
                            : "Click again to show the held runs";
        }

        public const string HeldWaitingWords = "Sending the held runs first - then they are shown.";

        public static string HeldShownWords(int shown)
        {
            return "Shown: " + (shown == 1 ? "1 run is" : shown + " runs are") + " on the website's lists now.";
        }

        public static string CheckpointBody(int step, string head)
        {
            return "{\"step\":" + step.ToString(CultureInfo.InvariantCulture) + ",\"head\":" + JsonString(head) + "}";
        }

        /// The site's sign-in page for a one-time code the site gave this
        /// install (T-0652): the code rides in the fragment, so it reaches no
        /// server log. Null when the code is not one ("fs_" + hex).
        public static string SignInUrl(string baseUrl, string code)
        {
            if (string.IsNullOrEmpty(code) || code.Length < 4 || code.Length > 64 || !code.StartsWith("fs_", StringComparison.Ordinal)) return null;
            for (int i = 3; i < code.Length; i++)
            {
                char c = code[i];
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return null;
            }
            return TrimUrl(baseUrl) + "/signin#" + code;
        }

        /// The speedrun.com account name in the site's GET /api/runner/src answer (T-0750): "" when the
        /// install is not linked, null when the answer is not one. Control characters go and the name is
        /// held to 40 characters (it is drawn in Settings and stamped on runs).
        public static string LinkedName(string json)
        {
            if (string.IsNullOrEmpty(json) || json.IndexOf("\"linked\"", StringComparison.Ordinal) < 0) return null;
            bool linked = json.IndexOf("\"linked\":true", StringComparison.Ordinal) >= 0 || json.IndexOf("\"linked\": true", StringComparison.Ordinal) >= 0;
            if (!linked) return "";
            string name = Field(json, "name");
            if (name == null) return null;
            StringBuilder sb = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length && sb.Length < 40; i++) if (!char.IsControl(name[i])) sb.Append(name[i]);
            return sb.ToString().Trim();
        }

        /// The site's page for a run mode attempt (the link a runner shares).
        public static string AttemptUrl(string baseUrl, string attemptId)
        {
            return TrimUrl(baseUrl) + "/attempt/" + Uri.EscapeDataString(attemptId ?? "");
        }

        /// The site's page for a spot.
        public static string SpotUrl(string baseUrl, string segmentId)
        {
            return TrimUrl(baseUrl) + "/spot/" + Uri.EscapeDataString(segmentId ?? "");
        }

        /// DELETE here removes the runner's own spot (docs/website.md).
        public static string DeleteSpotUrl(string baseUrl, string segmentId)
        {
            return TrimUrl(baseUrl) + "/api/spots/" + Uri.EscapeDataString(segmentId ?? "");
        }

        /// What the runner reads under "Delete from the website" after the
        /// site's answer (`code` 0 = no answer; `body` the JSON).
        public static string DeleteSpotMessage(long code, string body, string error)
        {
            string why = Field(body, "error");
            if (code >= 200 && code < 300)
            {
                long runs = Number(body, "runs");
                // short (T-1068): the tick follows the website's list a moment later, so the answer is said once
                return "Off the website" + (runs >= 0 ? ", " + runs + (runs == 1 ? " run" : " runs") : "") + ".";
            }
            if (code == 401) return "Not deleted: the website does not know this install.";
            if (code == 404) return "Not on the website.";
            if (code == 403 || code == 409) return "Not deleted: " + (why ?? "HTTP " + code) + ".";
            if (code == 429) return "Not deleted: too many requests, try again later.";
            if (code == 0) return "Not deleted: the website did not answer (" + (error ?? "no answer") + ").";
            return "Not deleted: website error (HTTP " + code + ").";
        }

        public static string TrimUrl(string url)
        {
            return (url ?? "").Trim().TrimEnd('/');
        }

        private static string JsonString(string s)
        {
            StringBuilder sb = new StringBuilder("\"");
            string t = s ?? "";
            for (int i = 0; i < t.Length; i++)
            {
                char c = t[i];
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            return sb.Append('"').ToString();
        }
    }
}
