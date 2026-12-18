using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The 100% lines under the clock (T-0752): the total ("FOUND 120 / 195")
    // or any block or group ("<BLOCK> n / t"), ticked in Edit HUD on the
    // Timer's options. A line is a key: TOTAL, B:<block>, G:<block>/<group>;
    // the saved text is the keys joined by "|" (names may hold commas).
    // Pure: the module resolves a key against the blocks it just built.
    // ------------------------------------------------------------------
    public sealed class HundredChoice
    {
        public string Key = "";
        public string Label = "";
        /// A group under its block: drawn indented.
        public bool Indented;
    }

    public static class HundredTimerLines
    {
        /// The Timer page's 100% LINES chooser has no row in any T-0712 mock (author, 2026-12-17: "any feature not in a
        /// mock is cut"): while on, Edit HUD does not offer the block. The lines themselves are in the lists mock
        /// (T-0712-lists.html, under the clock), so the timer still draws the saved ones (default FOUND). The code and
        /// the choices stay; the held review is T-0919.
        public static readonly bool ChooserCutToMock = true;

        public const string Total = "TOTAL";
        public const string TotalLabel = "FOUND";

        public static string BlockKey(string block) { return "B:" + block; }
        public static string GroupKey(string block, string group) { return "G:" + block + "/" + group; }

        public static List<string> Parse(string text)
        {
            List<string> keys = new List<string>();
            if (string.IsNullOrEmpty(text)) return keys;
            string[] parts = text.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                string k = parts[i].Trim();
                if (k.Length > 0 && !keys.Contains(k)) keys.Add(k);
            }
            return keys;
        }

        public static string Format(IList<string> keys)
        {
            return string.Join("|", new List<string>(keys).ToArray());
        }

        /// Ticks / unticks `key`; true when it is on afterwards.
        public static bool Toggle(List<string> keys, string key)
        {
            int at = keys.IndexOf(key);
            if (at >= 0) { keys.RemoveAt(at); return false; }
            keys.Add(key);
            return true;
        }

        /// The line's label and counts from the blocks; false when the block or
        /// group is not in them (an edited list): the line then shows nothing.
        public static bool Resolve(string key, IList<HundredBlock> blocks, out string label, out int found, out int total)
        {
            label = ""; found = 0; total = 0;
            if (key == Total)
            {
                for (int b = 0; b < blocks.Count; b++)
                {
                    int f, t;
                    HundredLayout.Tally(blocks[b], out f, out t);
                    found += f; total += t;
                }
                label = TotalLabel;
                return total > 0;
            }
            for (int b = 0; b < blocks.Count; b++)
            {
                HundredBlock block = blocks[b];
                if (key == BlockKey(block.Name))
                {
                    HundredLayout.Tally(block, out found, out total);
                    label = block.Name.ToUpperInvariant();
                    return total > 0;
                }
                for (int g = 0; g < block.Groups.Count; g++)
                {
                    HundredGroup group = block.Groups[g];
                    if (group.Name.Length == 0 || key != GroupKey(block.Name, group.Name)) continue;
                    HundredLayout.Tally(group, out found, out total);
                    label = group.Name.ToUpperInvariant();
                    return total > 0;
                }
            }
            return false;
        }

        /// What Edit HUD offers: the total, then each block with its groups
        /// (a block of one group, or none named, offers the block alone).
        public static List<HundredChoice> Choices(IList<HundredBlock> blocks)
        {
            List<HundredChoice> list = new List<HundredChoice>();
            list.Add(new HundredChoice { Key = Total, Label = TotalLabel });
            for (int b = 0; b < blocks.Count; b++)
            {
                HundredBlock block = blocks[b];
                int f, t;
                HundredLayout.Tally(block, out f, out t);
                if (t == 0) continue;
                list.Add(new HundredChoice { Key = BlockKey(block.Name), Label = block.Name.ToUpperInvariant() });
                int named = 0;
                for (int g = 0; g < block.Groups.Count; g++)
                    if (block.Groups[g].Name.Length > 0 && block.Groups[g].Items.Count > 0) named++;
                if (named < 2) continue;
                for (int g = 0; g < block.Groups.Count; g++)
                {
                    HundredGroup group = block.Groups[g];
                    if (group.Name.Length == 0 || group.Items.Count == 0) continue;
                    list.Add(new HundredChoice
                    {
                        Key = GroupKey(block.Name, group.Name), Label = group.Name.ToUpperInvariant(), Indented = true,
                    });
                }
            }
            return list;
        }
    }
}
