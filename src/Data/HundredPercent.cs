using System;
using System.Collections.Generic;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The 100% category's requirement check (T-0645). The rule is the
    // community ruling (decisions.md *100% lives by the community
    // ruling*), as collectibles/100-percent.txt maps it onto item ids,
    // plus the To Do List. A 100% run ends at the plane panel
    // (end-button-crash); what it held then is judged here:
    //
    //   - an item counts when the player holds it NOW - the inventory's
    //     count at the end, never the 100% tab's once-seen latch (author,
    //     2026-12-12: an item got rid of does not count);
    //   - the to-do list counts when every task is done.
    //
    // Not checked (rule 7: how the game keeps them once used is not
    // confirmed): the flintlock parts, the toy pieces and the Timmy
    // drawings - parts the game merges into another item or places. They
    // are named in the run log's line as "not checked", so a tester or a
    // moderator can see them; the Flintlock Pistol, the To Do List and
    // every whole item are checked.
    //
    // The result is one `hundred` event line in the run log at the end:
    //   hundred | <n> missing[: a, b, c][; not checked: x, y]
    //   hundred | cannot check: <why>   (the list or the book did not read:
    //                                    the site judges it red)
    // and the site judges the attempt red "not 100%" for n > 0, or for a
    // finished run of a 100% category with no such line. Pure, tested.
    // ------------------------------------------------------------------
    public static class HundredPercent
    {
        /// The run log's event kind.
        public const string EventKind = "hundred";

        /// The categories of collectibles/100-percent.txt whose "held"
        /// reading is not confirmed (merged or placed parts).
        public static readonly string[] NotChecked = { "Flintlock parts", "Toy pieces", "Timmy drawings" };

        /// Most names written in the line (the rest as "and N more").
        public const int MaxNames = 12;

        public sealed class Result
        {
            public readonly List<string> Missing = new List<string>();
            public readonly List<string> Unchecked = new List<string>();
            /// Set when the check could not run (the list or the book did
            /// not read): no verdict, never read as "0 missing".
            public string Failed;
            public bool Complete { get { return Failed == null && Missing.Count == 0; } }
        }

        public static bool IsNotChecked(string category)
        {
            for (int i = 0; i < NotChecked.Length; i++)
                if (string.Equals(NotChecked[i], category, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// `heldNow(itemId)` is what the inventory holds right now.
        /// `todoTotal` / `todoNotDone`: the survival book's To Do List
        /// (a total of 0 means the book could not be read: the check fails).
        public static Result Evaluate(IList<CollectionEntry> entries, Func<int, int> heldNow,
                                      int todoTotal, IList<string> todoNotDone)
        {
            Result r = new Result();
            if (entries == null || entries.Count == 0) { r.Failed = "the 100% item list is empty"; return r; }
            if (todoTotal <= 0) { r.Failed = "the To Do List could not be read"; return r; }
            int resolved = 0;
            for (int i = 0; i < entries.Count; i++) if (entries[i].ItemId >= 0) resolved++;
            if (resolved == 0) { r.Failed = "the game's item list could not be read"; return r; }
            for (int i = 0; i < entries.Count; i++)
            {
                CollectionEntry e = entries[i];
                if (IsNotChecked(e.Category))
                {
                    if (!r.Unchecked.Contains(e.Category)) r.Unchecked.Add(e.Category);
                    continue;
                }
                if (e.ItemId < 0)
                {
                    r.Unchecked.Add(e.Name + " (not found in the item list)");
                    continue;
                }
                if (heldNow(e.ItemId) < e.Required) r.Missing.Add(e.Name);
            }
            if (todoNotDone != null)
                for (int i = 0; i < todoNotDone.Count; i++) r.Missing.Add("To Do: " + todoNotDone[i]);
            return r;
        }

        /// The run log's detail: "2 missing: Katana, Map; not checked: Toy pieces".
        public static string Detail(Result r)
        {
            if (r.Failed != null) return "cannot check: " + r.Failed;
            StringBuilder sb = new StringBuilder();
            sb.Append(r.Missing.Count).Append(" missing");
            if (r.Missing.Count > 0)
            {
                sb.Append(": ");
                int shown = Math.Min(MaxNames, r.Missing.Count);
                for (int i = 0; i < shown; i++) sb.Append(i == 0 ? "" : ", ").Append(r.Missing[i]);
                if (r.Missing.Count > shown) sb.Append(" and ").Append(r.Missing.Count - shown).Append(" more");
            }
            if (r.Unchecked.Count > 0)
            {
                sb.Append("; not checked: ");
                for (int i = 0; i < r.Unchecked.Count; i++) sb.Append(i == 0 ? "" : ", ").Append(r.Unchecked[i]);
            }
            return sb.ToString();
        }

        /// Reads Detail's text: the number missing and the text after it
        /// (the names). False when it is not such a line.
        public static bool Parse(string detail, out int missing, out string rest)
        {
            missing = 0;
            rest = "";
            if (string.IsNullOrEmpty(detail)) return false;
            int sp = detail.IndexOf(' ');
            if (sp <= 0 || !int.TryParse(detail.Substring(0, sp), out missing) || missing < 0) return false;
            rest = detail.Substring(sp + 1);
            if (!rest.StartsWith("missing", StringComparison.Ordinal)) return false;
            rest = rest.Substring("missing".Length).TrimStart(':', ' ');
            return true;
        }
    }
}
