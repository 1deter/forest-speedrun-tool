using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Each runner's best run on one route, as the website hands it to the
    // plugin (v0.24.155): other runners' PBs as split comparisons in game.
    // Text, not JSON - the plugin has no JSON parser and the site links
    // this file, so both ends share one writer and one reader.
    //
    //   GET /api/spots/{id}/{route}/board.txt
    //
    //   forest-board 1
    //   pb|<run id>|<runner id>|<duration s>|<cum split s>;...;|<name>
    //
    // Splits are cumulative seconds, one per row (checkpoints, then the
    // end); "-" = unknown (a run saved before split times were). The name
    // is last, so a '|' in it survives. The full run (path for the ghost)
    // is GET /api/runs/{run id}/file, an ordinary .run text.
    // ------------------------------------------------------------------
    public sealed class BoardEntry
    {
        public long RunId;
        public string RunnerId = "";
        public string Name = "";
        public float Duration;
        public float[] Splits = new float[0];
    }

    public static class SiteBoard
    {
        public const string Header = "forest-board 1";

        /// `runnerId` = the asking install's: its own row then carries that id, also
        /// when the site knows the runner by two installs (T-1059).
        public static string Url(string baseUrl, string segmentId, string route, string runnerId = null)
        {
            return SiteProtocol.TrimUrl(baseUrl) + "/api/spots/" + Uri.EscapeDataString(segmentId ?? "") +
                   "/" + Uri.EscapeDataString(route ?? "") + "/board.txt" +
                   (string.IsNullOrEmpty(runnerId) ? "" : "?runner=" + Uri.EscapeDataString(runnerId));
        }

        /// Asked for packed (Data/RunPack, T-1230): a site from before that sends the text,
        /// and WebRequest hands on the text either way.
        public static string RunFileUrl(string baseUrl, long runId)
        {
            return SiteProtocol.TrimUrl(baseUrl) + "/api/runs/" + runId.ToString(CultureInfo.InvariantCulture) + "/file?packed=1";
        }

        public static string Write(IList<BoardEntry> entries)
        {
            StringBuilder sb = new StringBuilder(Header).Append('\n');
            for (int i = 0; i < entries.Count; i++)
            {
                BoardEntry e = entries[i];
                sb.Append("pb|").Append(e.RunId.ToString(CultureInfo.InvariantCulture))
                  .Append('|').Append(Clean(e.RunnerId))
                  .Append('|').Append(Num(e.Duration)).Append('|');
                for (int s = 0; s < e.Splits.Length; s++)
                {
                    if (s > 0) sb.Append(';');
                    sb.Append(Num(e.Splits[s]));
                }
                sb.Append('|').Append(Clean(e.Name)).Append('\n');
            }
            return sb.ToString();
        }

        /// The entries, in the site's order (fastest first); null when the
        /// text is not a board (an error page, another format version).
        public static List<BoardEntry> Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines[0].Trim() != Header) return null;

            List<BoardEntry> list = new List<BoardEntry>();
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i];
                if (!line.StartsWith("pb|")) continue;
                string[] p = line.Split('|');
                if (p.Length < 6) continue;

                BoardEntry e = new BoardEntry();
                if (!long.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out e.RunId)) continue;
                e.RunnerId = p[2];
                e.Duration = Read(p[3]);
                if (float.IsNaN(e.Duration)) continue;

                string[] s = p[4].Length > 0 ? p[4].Split(';') : new string[0];
                e.Splits = new float[s.Length];
                for (int k = 0; k < s.Length; k++) e.Splits[k] = Read(s[k]);

                e.Name = string.Join("|", p, 5, p.Length - 5);
                list.Add(e);
            }
            return list;
        }

        /// The other runners Compare to offers: the website's and the imported files', none with
        /// Online off (I-0461; "Spots and times from other runners").
        public static List<BoardEntry> Offered(bool online, List<BoardEntry> site, List<BoardEntry> local)
        {
            return online ? AttemptOwners.Merge(site, local) : new List<BoardEntry>();
        }

        /// The entries a runner compares against: the same number of rows,
        /// never their own (theirs is their PB: ApplyOwn).
        public static List<BoardEntry> Others(List<BoardEntry> board, string ownRunnerId, int rows)
        {
            List<BoardEntry> list = new List<BoardEntry>();
            if (board == null) return list;
            for (int i = 0; i < board.Count; i++)
            {
                BoardEntry e = board[i];
                if (e.RunnerId == ownRunnerId) continue;
                if (e.Splits.Length != rows) continue;
                list.Add(e);
            }
            return list;
        }

        /// The runner's own row (their best on the website, any install of theirs: the site answers with
        /// the asking id), or null.
        public static BoardEntry Own(List<BoardEntry> board, string ownRunnerId)
        {
            if (board == null || string.IsNullOrEmpty(ownRunnerId)) return null;
            BoardEntry own = null;
            for (int i = 0; i < board.Count; i++)
                if (board[i].RunnerId == ownRunnerId && board[i].Duration > 0f && (own == null || board[i].Duration < own.Duration)) own = board[i];
            return own;
        }

        /// The website's own best beats the best run saved on this PC (NaN = none saved), to the
        /// millisecond the site keeps: the same run on both sides is not faster.
        public static bool OwnIsFaster(BoardEntry own, float localBest)
        {
            return own != null && own.Duration > 0f &&
                   (float.IsNaN(localBest) || Math.Round(own.Duration * 1000.0) < Math.Round(localBest * 1000.0));
        }

        /// The runner's own best on the website joins stats built from this PC's runs (T-1320: a
        /// reinstall or a second PC has none of them, and every finish read PERSONAL BEST): the PB when
        /// it is faster, and its segments as golds. Attempts, last and average stay this PC's. True
        /// when anything changed.
        public static bool ApplyOwn(SplitStats st, BoardEntry own)
        {
            if (st == null || st.Rows <= 0 || own == null || !(own.Duration > 0f)) return false;
            float[] cum = SplitStats.Filled(st.Rows);
            if (own.Splits != null && own.Splits.Length == st.Rows)
                for (int i = 0; i < st.Rows - 1; i++)
                    if (!float.IsInfinity(own.Splits[i])) cum[i] = own.Splits[i];
            cum[st.Rows - 1] = own.Duration;

            bool changed = false;
            for (int i = 0; i < st.Rows; i++)
            {
                float seg = SplitStats.SegmentAt(cum, i);
                if (float.IsNaN(seg) || seg <= 0f || (!float.IsNaN(st.BestSegments[i]) && seg >= st.BestSegments[i])) continue;
                st.BestSegments[i] = seg;
                st.BestSegmentSetUtc[i] = default(DateTime);   // the board has no date
                changed = true;
            }
            if (changed)
            {
                st.BestSegmentSplits = SplitStats.Cumulative(st.BestSegments);
                st.SumOfBest = st.BestSegmentSplits[st.Rows - 1];
            }
            if (OwnIsFaster(own, st.Pb))
            {
                st.Pb = own.Duration;
                st.PbSplits = cum;
                st.PbSetUtc = default(DateTime);
                changed = true;
            }
            if (changed) st.Version++;
            return changed;
        }

        private static string Num(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return "-";
            return v.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static float Read(string s)
        {
            float v;
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : float.NaN;
        }

        private static string Clean(string s)
        {
            return (s ?? "").Replace('\n', ' ').Replace('\r', ' ');
        }
    }
}
