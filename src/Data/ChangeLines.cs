using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    /// One changelog line for the Updates tab (T-0760): a grey tag (NEW,
    /// CHANGED, FIXED, or none) and its text.
    public sealed class ChangeLine
    {
        public readonly string Tag;
        public readonly string Text;
        public ChangeLine(string tag, string text) { Tag = tag; Text = text; }
    }

    /// The release notes (ReleaseJson.PlainNotes) as tagged lines, New first,
    /// then Changed, then Fixed, then anything untagged (docs/mocks/T-0712-updates.html).
    /// A pre-release bullet carries its tag ("- Fixed: ..."); a stable
    /// release groups bullets under a New / Changed / Fixed heading
    /// (CHANGELOG.md's header). Built once per notes text, never per frame.
    public static class ChangeLines
    {
        public const string New = "NEW", Changed = "CHANGED", Fixed = "FIXED";

        public static List<ChangeLine> Parse(string notes)
        {
            List<ChangeLine> outLines = new List<ChangeLine>();
            if (string.IsNullOrEmpty(notes)) return outLines;

            string[] raw = notes.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            List<ChangeLine>[] groups = { new List<ChangeLine>(), new List<ChangeLine>(), new List<ChangeLine>(), new List<ChangeLine>() };
            string heading = null;
            ChangeLine last = null;
            int lastGroup = -1;

            for (int i = 0; i < raw.Length; i++)
            {
                string line = raw[i].Trim();
                if (line.Length == 0) { last = null; continue; }

                bool bullet = line.StartsWith("- ", StringComparison.Ordinal) || line.StartsWith("* ", StringComparison.Ordinal);
                if (!bullet)
                {
                    string head = line.TrimStart('#').Trim().TrimEnd(':');
                    string asTag = TagOf(head);
                    if (asTag != null && head.Length == asTag.Length) { heading = asTag; last = null; continue; }
                    // A wrapped bullet's next line joins it; any other plain line is a heading or note left out.
                    if (last != null && !raw[i].StartsWith("#", StringComparison.Ordinal) && char.IsWhiteSpace(raw[i], 0))
                    {
                        last = new ChangeLine(last.Tag, last.Text + " " + line);
                        groups[lastGroup][groups[lastGroup].Count - 1] = last;
                        continue;
                    }
                    if (line.StartsWith("#", StringComparison.Ordinal)) { last = null; continue; }
                    // A plain sentence (an older release's prose): kept untagged.
                    last = Add(groups, null, line, out lastGroup);
                    continue;
                }

                string body = line.Substring(2).Trim();
                string tag = heading;
                int colon = body.IndexOf(':');
                if (colon > 0)
                {
                    string own = TagOf(body.Substring(0, colon));
                    if (own != null) { tag = own; body = body.Substring(colon + 1).Trim(); }
                }
                if (body.Length == 0) continue;
                last = Add(groups, tag, body, out lastGroup);
            }

            for (int g = 0; g < groups.Length; g++) outLines.AddRange(groups[g]);
            return outLines;
        }

        private static ChangeLine Add(List<ChangeLine>[] groups, string tag, string text, out int group)
        {
            group = tag == New ? 0 : tag == Changed ? 1 : tag == Fixed ? 2 : 3;
            ChangeLine c = new ChangeLine(tag, text);
            groups[group].Add(c);
            return c;
        }

        /// NEW / CHANGED / FIXED for "New", "changed", "Fix", "Fixes"...; null otherwise.
        public static string TagOf(string word)
        {
            if (word == null) return null;
            string w = word.Trim();
            if (w.Equals("new", StringComparison.OrdinalIgnoreCase) || w.Equals("added", StringComparison.OrdinalIgnoreCase)) return New;
            if (w.Equals("changed", StringComparison.OrdinalIgnoreCase) || w.Equals("change", StringComparison.OrdinalIgnoreCase) ||
                w.Equals("changes", StringComparison.OrdinalIgnoreCase)) return Changed;
            if (w.Equals("fixed", StringComparison.OrdinalIgnoreCase) || w.Equals("fix", StringComparison.OrdinalIgnoreCase) ||
                w.Equals("fixes", StringComparison.OrdinalIgnoreCase)) return Fixed;
            return null;
        }
    }
}
