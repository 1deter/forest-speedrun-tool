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
