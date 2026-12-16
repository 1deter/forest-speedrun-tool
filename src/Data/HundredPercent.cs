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
    //   - the to-do list counts when every task is done;
    //   - the nature guide counts when every entry is ticked, and the
    //     passenger manifest when all its seats are found (T-0752: both are
    //     in speedrun.com's 100% rules).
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

        /// What the run log names as not checked: the parts of
        /// collectibles/100-percent.txt whose "held" reading is not
        /// confirmed (merged or placed parts). The groups are Toy and Timmy
        /// drawings; in Flintlock pistol only the gun parts (the pistol is checked).
        public static readonly string[] NotChecked = { "Flintlock parts", "Toy pieces", "Timmy drawings" };

        /// The NotChecked name an entry falls under, or null when it is checked.
        public static string NotCheckedName(CollectionEntry e)
        {
            if (string.Equals(e.Category, "Toy", StringComparison.OrdinalIgnoreCase)) return "Toy pieces";
            if (string.Equals(e.Category, "Timmy drawings", StringComparison.OrdinalIgnoreCase)) return "Timmy drawings";
            if (string.Equals(e.Category, "Flintlock pistol", StringComparison.OrdinalIgnoreCase)
                && e.Name.StartsWith("Gun part", StringComparison.OrdinalIgnoreCase)) return "Flintlock parts";
            return null;
        }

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

        /// `heldNow(itemId)` is what the inventory holds right now.
        /// `todoTotal` / `todoNotDone`: the survival book's To Do List
        /// (a total of 0 means the book could not be read: the check fails).
        /// `natureTotal` / `natureLeft`: the nature guide's entries and the
        /// ones not ticked; `passengerTotal` / `passengersLeft`: the manifest's
        /// seats and the ones not found. A total of 0 is a failed read.
        public static Result Evaluate(IList<CollectionEntry> entries, Func<int, int> heldNow,
                                      int todoTotal, IList<string> todoNotDone,
                                      int natureTotal, int natureLeft, int passengerTotal, int passengersLeft)
        {
            Result r = new Result();
            if (entries == null || entries.Count == 0) { r.Failed = "the 100% item list is empty"; return r; }
            if (todoTotal <= 0) { r.Failed = "the To Do List could not be read"; return r; }
            int resolved = 0;
            for (int i = 0; i < entries.Count; i++) if (entries[i].ItemId >= 0) resolved++;
            if (natureTotal <= 0) { r.Failed = "the nature guide could not be read"; return r; }
            if (passengerTotal <= 0) { r.Failed = "the passenger manifest could not be read"; return r; }
            if (resolved == 0) { r.Failed = "the game's item list could not be read"; return r; }
            for (int i = 0; i < entries.Count; i++)
            {
                CollectionEntry e = entries[i];
                string notChecked = NotCheckedName(e);
                if (notChecked != null)
                {
                    if (!r.Unchecked.Contains(notChecked)) r.Unchecked.Add(notChecked);
                    continue;
                }
                if (e.ItemId < 0)
                {
                    r.Unchecked.Add(e.Name + " (not found in the item list)");
                    continue;
                }
                if (heldNow(e.ItemId) < e.Required) r.Missing.Add(e.Category + ": " + e.Name);   // "Photos: Cache 3": the names alone repeat
            }
            if (todoNotDone != null)
                for (int i = 0; i < todoNotDone.Count; i++) r.Missing.Add("To Do: " + todoNotDone[i]);
            if (natureLeft > 0) r.Missing.Add("Nature guide: " + natureLeft + " left");
            if (passengersLeft > 0) r.Missing.Add("Passengers: " + passengersLeft + " left");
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
