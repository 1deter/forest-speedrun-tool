using System.Text;

namespace ForestOverlay.Data
{
    // Runner-facing words for the search menu's rows (T-0482).
    public static class SearchLabels
    {
        // The search menu's row kinds (T-0582): what Enter does on the row.
        public const int KindTab = 0, KindKey = 1, KindHud = 2, KindSetting = 3, KindAction = 4, KindHelp = 5;

        /// The small tag at a row's right: whether Enter opens a tab, does
        /// what a key does, shows / hides a HUD value, opens a setting or
        /// runs an action.
        public static string Tag(int kind)
        {
            switch (kind)
            {
                case KindTab: return "TAB";
                case KindKey: return "KEY";
                case KindHud: return "HUD";
                case KindSetting: return "SETTING";
                case KindAction: return "ACTION";
                case KindHelp: return "HELP";
            }
            return "";
        }

        /// The help's line for a tag: what Enter does on such a row.
        public static string TagMeaning(int kind)
        {
            switch (kind)
            {
                case KindTab: return "opens the tab";
                case KindKey: return "does what the key does";
                case KindHud: return "shows or hides the value on the HUD";
                case KindSetting: return "opens the tab where it is set";
                case KindAction: return "does it";
                case KindHelp: return "this list";
            }
            return "";
        }

        /// A tab row's line in the help.
        public static string TabLine(string title) { return "Opens the " + title + " tab."; }

        /// A key's row: what it does, then its key after a dash (a bracket
        /// key in brackets read "[[]"); `keyName` "" when no key is set.
        public static string KeyRow(string description, string keyName)
        {
            string label = StripParentheses(description);
            return string.IsNullOrEmpty(keyName) ? label : label + " - " + keyName;
        }

        /// A key row's line in the help: where it works.
        public static string KeyLine(string keyName)
        {
            return string.IsNullOrEmpty(keyName) ? "No key set - Enter here does it." : "Its key: " + keyName + " (or Enter here).";
        }

        /// A description cut to its first sentence and at most `max`
        /// characters ("..", at a word where it can), for the help's one
        /// line per command - never a wall of text.
        public static string OneLine(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string t = text.Replace('\n', ' ').Trim();
            int dot = t.IndexOf(". ", System.StringComparison.Ordinal);
            if (dot > 0) t = t.Substring(0, dot + 1);
            if (t.Length <= max) return t;
            int cut = t.LastIndexOf(' ', System.Math.Max(0, max - 2));
            if (cut < max / 2) cut = max - 2;
            return t.Substring(0, cut).TrimEnd(',', ';', ':', ' ') + "..";
        }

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

        /// A key that only acts while held: ENTER on it would do nothing, so the search leaves it
        /// out (I-0460). Settings > KEYS still lists it.
        public static bool IsHoldKey(string id)
        {
            return id == "paint.paint" || id == "paint.erase" || id == "collectibles.peek" || id == "live.click";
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
            if (IsCut(section, key)) return true;
            if (string.IsNullOrEmpty(description)) return false;
            return description.StartsWith("Replaced by", System.StringComparison.Ordinal) ||
                   description.StartsWith("Set once", System.StringComparison.Ordinal) ||
                   description.IndexOf("leave it", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// A setting cut from the 1.0 UI (author, 2026-12-16, T-0782 keep or cut): its stored value
        /// loads and is kept, nothing offers it - the HUD title's tick (the title is fixed), the
        /// possible time save column, the replay bar's values chooser; and the Map tab's settings,
        /// as there is no Map tab in 1.0 (author, 2026-12-17, T-0786).
        public static bool IsCut(string section, string key)
        {
            if (section == "HUD" && key == "ShowTitle") return true;
            if (section == "Splits" && key == "ColumnTimeSave") return true;
            if (section == "Runs" && key == "ReplayValues") return true;
            if (section == "Map") return true;
            return false;
        }

        /// The words a declared setting's search row is found by, before its label: "settings", its
        /// page and its group (T-0958).
        public static string SettingWords(string page, string group)
        {
            return "settings " + page + " " + (group ?? "");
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
