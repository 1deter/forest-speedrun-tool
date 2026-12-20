using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The bridge's `setting` command, its words (T-0958; decisions.md
    // *Settings registry*): any declared setting is listed, read and set by
    // its id, and the first value a session changed is kept for `restore`,
    // as `asked` and `uploads` do. Pure: what the arguments ask for and how
    // a typed value reads for each kind of row. The reading and writing is
    // Core/SettingsRegistry's (the same path a click takes).
    // ------------------------------------------------------------------
    public static class SettingText
    {
        public const int Bad = -1, List = 0, Read = 1, Set = 2, Restore = 3, RestoreAll = 4;

        public const string Usage = "setting [prefix]  |  setting <id> [value|restore]  |  setting restore";

        /// What `args` ask for. `id` is the setting's id (or the list's prefix, "" for every one);
        /// `value` is the words to set, joined by single spaces (a choice can be two words).
        public static int Parse(IList<string> args, out string id, out string value)
        {
            id = "";
            value = null;
            if (args == null || args.Count == 0) return List;
            string first = args[0].Trim();
            if (args.Count == 1 && string.Equals(first, "restore", StringComparison.OrdinalIgnoreCase)) return RestoreAll;
            id = first;
            if (args.Count == 1) return id.EndsWith(".", StringComparison.Ordinal) || id.EndsWith("*", StringComparison.Ordinal) ? ListPrefix(ref id) : Read;
            string[] rest = new string[args.Count - 1];
            for (int i = 1; i < args.Count; i++) rest[i - 1] = args[i].Trim();
            value = string.Join(" ", rest).Trim();
            if (value.Length == 0) return Bad;
            return string.Equals(value, "restore", StringComparison.OrdinalIgnoreCase) ? Restore : Set;
        }

        private static int ListPrefix(ref string id)
        {
            id = id.TrimEnd('*');
            return List;
        }

        /// A choice's word as typed: the word itself (any case), or its place counted from 0.
        public static bool TryWord(string text, string[] words, out int index)
        {
            index = -1;
            if (text == null || words == null) return false;
            string t = text.Trim();
            for (int i = 0; i < words.Length; i++)
                if (string.Equals(words[i], t, StringComparison.OrdinalIgnoreCase)) { index = i; return true; }
            int n;
            if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n >= 0 && n < words.Length)
            {
                index = n;
                return true;
            }
            return false;
        }

        /// A stepper's step: up / + / 1 is 1, down / - / -1 is -1.
        public static bool TryStep(string text, out int step)
        {
            step = 0;
            if (text == null) return false;
            switch (text.Trim().ToLowerInvariant())
            {
                case "up": case "+": case "+1": case "1": step = 1; return true;
                case "down": case "-": case "-1": step = -1; return true;
            }
            return false;
        }

        /// An action row's word: click / run / do.
        public static bool IsClick(string text)
        {
            if (text == null) return false;
            string t = text.Trim().ToLowerInvariant();
            return t == "click" || t == "run" || t == "do";
        }

        /// The listing's prefix test: "" lists every setting; "game." the ones whose id starts so.
        public static bool Listed(string id, string prefix)
        {
            return string.IsNullOrEmpty(prefix) || (id != null && id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }
    }
}
