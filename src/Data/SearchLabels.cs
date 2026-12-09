using System.Text;

namespace ForestOverlay.Data
{
    // Runner-facing words for the search menu's rows (T-0482).
    public static class SearchLabels
    {
        /// "ShowTotalSpeed" -> "Show Total Speed".
        public static string SplitCamel(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < key.Length; i++)
            {
                char c = key[i];
                if (i > 0 && char.IsUpper(c) && (char.IsLower(key[i - 1]) || (i + 1 < key.Length && char.IsLower(key[i + 1]) && char.IsUpper(key[i - 1]))))
                    sb.Append(' ');
                sb.Append(c);
            }
            return sb.ToString();
        }

        /// A setting the search leaves out: one kept only for the migration
        /// ("Replaced by ..."), bookkeeping the runner never sets (a "leave it"
        /// marker, the one-time question's answer, window reference sizes) and
        /// the website token (a secret).
        public static bool IsHidden(string section, string key, string description)
        {
            if (section == "Site" && (key == "Token" || key == "AskedToSend")) return true;
            if (section == "Updates" && key == "PracticeFileChecked") return true;
            if (section == "HUD" && (key == "ReferenceWidth" || key == "ReferenceHeight")) return true;
            if (string.IsNullOrEmpty(description)) return false;
            return description.StartsWith("Replaced by", System.StringComparison.Ordinal) ||
                   description.StartsWith("Set once", System.StringComparison.Ordinal) ||
                   description.IndexOf("leave it", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// The tab a setting of this config section lives in, by tab title:
        /// where Enter takes a runner for a setting the search does not flip
        /// itself (the same side effects as the tab's own control). Settings
        /// for the rest.
        public static string TabFor(string section)
        {
            switch (section)
            {
                case "Runs":
                case "Site": return "Runs";
                case "Deaths": return "Deaths";
                case "Inventory": return "Inventory";
                case "Map": return "Map";
                case "Practice": return "Practice";
                default: return "Settings";
            }
        }

        /// A description without its parentheses: the mechanism stays out of the row.
        public static string StripParentheses(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            StringBuilder sb = new StringBuilder();
            int depth = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '(') depth++;
                else if (c == ')') { if (depth > 0) depth--; }
                else if (depth == 0) sb.Append(c);
            }
            return sb.ToString().Replace("  ", " ").Trim();
        }
    }
}
