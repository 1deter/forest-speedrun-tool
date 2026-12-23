using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Runners' spots on the website, fetchable in game (author, 2026-10-05:
    // "less manual downloading"). Text, like Data/SiteBoard - the plugin has
    // no JSON parser and the site links this file.
    //
    //   GET /api/spots.txt               the list (runners' spots, not community)
    //   GET /api/spots/{id}/foseg        one spot: its current route as a .foseg
    //                                    (the segment, its start state when the
    //                                    site keeps one - T-0194 - and no attempts)
    //       ?state=<sha-256>             the newest route holding that start state
    //                                    (a run-spot category's save, T-0638)
    //
    //   forest-spots 1
    //   spot|<id>|<runs>|<best s or ->|<by>|<name>
    //   owner|<id>|<runner id>
    //   version|<id>|<version>
    //
    // The name is last so a '|' in it survives; an id with a '|' is skipped.
    // The owner line (T-0265) names the runner who first uploaded on the
    // spot (the one whose token can change or delete it); plugins before it
    // skip the line. Runner ids are public already (the board's lines).
    // The version line (I-0330) is an opaque word that changes when the
    // spot's .foseg (without ?state=) does, its `exported` time aside. The
    // parser does not read it yet; every plugin so far skips the line.
    // ------------------------------------------------------------------
    public sealed class SiteSpot
    {
        public string Id = "";
        public string Name = "";
        public string By = "";
        /// The owner's runner id; "" when the site did not say.
        public string Owner = "";
        /// Written by the site (I-0330); Parse does not read it yet.
        public string Version = "";
        public int Runs;
        public float Best = float.NaN;
    }

    public static class SiteSpots
    {
        public const string Header = "forest-spots 1";
        public const string Category = "Website";
        public const string SegmentFile = "website.txt";
        /// What the site keeps of a spot's name and category (Runs.Upload).
        public const int MaxName = 80, MaxCategory = 40;

        public static string ListUrl(string baseUrl)
        {
            return SiteProtocol.TrimUrl(baseUrl) + "/api/spots.txt";
        }

        /// `state`: a run-spot category's `starthash` - the route that holds that
        /// start state, not the newest (T-0638).
        public static string FileUrl(string baseUrl, string segmentId, string state)
        {
            return FileUrl(baseUrl, segmentId) + (string.IsNullOrEmpty(state) ? "" : "?state=" + Uri.EscapeDataString(state));
        }

        public static string FileUrl(string baseUrl, string segmentId)
        {
            return SiteProtocol.TrimUrl(baseUrl) + "/api/spots/" + Uri.EscapeDataString(segmentId ?? "") + "/foseg";
        }

        public static string Write(IList<SiteSpot> spots)
        {
            StringBuilder sb = new StringBuilder(Header).Append('\n');
            for (int i = 0; i < spots.Count; i++)
            {
                SiteSpot s = spots[i];
                if (string.IsNullOrEmpty(s.Id) || s.Id.IndexOf('|') >= 0) continue;
                sb.Append("spot|").Append(Clean(s.Id)).Append('|').Append(s.Runs.ToString(CultureInfo.InvariantCulture))
                  .Append('|').Append(float.IsNaN(s.Best) || float.IsInfinity(s.Best) ? "-" : s.Best.ToString("0.###", CultureInfo.InvariantCulture))
                  .Append('|').Append(Clean(s.By).Replace('|', ' ')).Append('|').Append(Clean(s.Name)).Append('\n');
                if (!string.IsNullOrEmpty(s.Owner) && s.Owner.IndexOf('|') < 0)
                    sb.Append("owner|").Append(Clean(s.Id)).Append('|').Append(Clean(s.Owner)).Append('\n');
                if (!string.IsNullOrEmpty(s.Version) && s.Version.IndexOf('|') < 0)
                    sb.Append("version|").Append(Clean(s.Id)).Append('|').Append(Clean(s.Version)).Append('\n');
            }
            return sb.ToString();
        }

        /// The spots; null when the text is not a list (an error page,
        /// another format version).
        public static List<SiteSpot> Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines[0].Trim() != Header) return null;

            List<SiteSpot> list = new List<SiteSpot>();
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("owner|"))
                {
                    string[] o = lines[i].Split('|');
                    if (o.Length >= 3)
                        for (int j = list.Count - 1; j >= 0; j--)
                            if (list[j].Id == o[1]) { list[j].Owner = o[2].Trim(); break; }
                    continue;
                }
                if (!lines[i].StartsWith("spot|")) continue;
                string[] p = lines[i].Split('|');
                if (p.Length < 6 || p[1].Length == 0) continue;
                SiteSpot s = new SiteSpot();
                s.Id = p[1];
                int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out s.Runs);
                float best;
                s.Best = float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out best) ? best : float.NaN;
                s.By = p[4];
                s.Name = string.Join("|", p, 5, p.Length - 5);
                list.Add(s);
            }
            return list;
        }

        /// The site's spot is this runner's own: they first uploaded on it,
        /// so their token's uploads change it (T-0265).
        public static bool IsOwner(SiteSpot spot, string runnerId)
        {
            return spot != null && !string.IsNullOrEmpty(spot.Owner) && !string.IsNullOrEmpty(runnerId) &&
                   string.Equals(spot.Owner, runnerId, StringComparison.Ordinal);
        }

        /// The website's copy of a spot says the same as the runner's own
        /// (T-0218): the segment as the site keeps it - name and category
        /// clipped, trimmed - with the start state hash left out, since the
        /// runner's own start state is kept when they take the site's copy.
        public static bool SameAsOwn(Segment site, Segment own)
        {
            if (site == null || own == null) return false;
            return SegmentText(site) == SegmentText(own);
        }

        /// A downloaded copy (website.txt, category Website) says the same as the website's spot now
        /// (T-0983): the same compare as SameAsOwn with the category left out, and the start state's hash
        /// too (a copy keeps the site's). False = the copy is stale. A start state that came late with the
        /// same hash is CopyNeedsStore's.
        public static bool SameAsCopy(Segment site, Segment copy)
        {
            if (site == null || copy == null) return false;
            return SegmentText(site, true) == SegmentText(copy, true) &&
                   string.Equals(site.StartState ?? "", copy.StartState ?? "", StringComparison.Ordinal);
        }

        /// The downloaded copy must be written again (T-0983): the segment differs, or the website sent a
        /// start state (`siteState`, null = none) that can be kept (it parses and is the route's: the same
        /// rule the write applies) and the one kept here (`localState`, null = missing) is missing or
        /// differs - a state can reach the site after the download with the same hash. `canReadLocal` false
        /// (no savestate module) = no reason to store for the state half.
        public static bool CopyNeedsStore(Segment site, Segment copy, string siteState, string localState, bool canReadLocal)
        {
            if (copy == null || !SameAsCopy(site, copy)) return true;
            if (!canReadLocal || siteState == null) return false;
            string perr;
            SavestateFile f = SavestateFile.Parse(siteState, out perr);
            if (f == null || !f.StateMatches(site.StartState)) return false;
            return !string.Equals(siteState, localState, StringComparison.Ordinal);
        }

        private static string SegmentText(Segment s) { return SegmentText(s, false); }

        private static string SegmentText(Segment s, bool noCategory)
        {
            StringBuilder sb = new StringBuilder();
            SegmentFormat.WriteSegment(sb, s, "\n");
            string[] lines = sb.ToString().Split('\n');
            StringBuilder o = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                string l = lines[i];
                if (l.StartsWith("startstate =")) continue;
                if (l.StartsWith("name     = ")) l = "name     = " + Clip(s.Name, MaxName);
                else if (l.StartsWith("category = ")) l = noCategory ? "category = " : "category = " + Clip(s.Category, MaxCategory);
                o.Append(l).Append('\n');
            }
            return o.ToString();
        }

        private static string Clip(string s, int n)
        {
            s = (s ?? "").Trim();
            return s.Length > n ? s.Substring(0, n) : s;
        }

        /// The website segment file's text: every segment under the Website
        /// category (read-only in the editor, like the community's).
        public static string SegmentFileText(IList<Segment> segments)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("# ForestOverlay website spots - written by the plugin from the spots\n");
            sb.Append("# you added from the website; any edit here is replaced on the next update.\n");
            sb.Append("# Duplicate an entry in the Practice tab to make an editable copy.\n");
            for (int i = 0; i < segments.Count; i++)
            {
                Segment s = segments[i];
                string own = s.Category;
                s.Category = Category;
                SegmentFormat.WriteSegment(sb, s, "\n");
                s.Category = own;
            }
            return sb.ToString();
        }

        private static string Clean(string s)
        {
            return (s ?? "").Replace('\n', ' ').Replace('\r', ' ');
        }
    }
}
