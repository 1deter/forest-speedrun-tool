using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A tracked item as an Edit HUD value (T-0752; replaces the Inventory
    // tab's pins). A fixed pool of slots stands behind them - HudLines
    // carries one line per slot ("ShowItem1".."ShowItem12": its tick,
    // place and text around it are any value's) and the profile one text
    // per slot ("ItemValue1".., the item's name and whether it hides at
    // 0). Pure: the slots' keys, that text, the value's words.
    // ------------------------------------------------------------------
    public static class ItemValues
    {
        public const int MaxSlots = 12;

        /// The slot's HudLines config key / HudBuilder label.
        public static string ShowKey(int slot) { return "ShowItem" + (slot + 1); }
        public static string Label(int slot) { return "Item" + (slot + 1); }
        /// The profile entry holding the slot's item.
        public static string NameKey(int slot) { return "ItemValue" + (slot + 1); }

        /// Whether a [HUD] config key belongs to a slot (kept out of the search).
        public static bool IsSlotKey(string key)
        {
            if (key == null) return false;
            for (int s = 0; s < MaxSlots; s++)
                if (string.Equals(key, ShowKey(s), StringComparison.Ordinal) || string.Equals(key, NameKey(s), StringComparison.Ordinal)) return true;
            return false;
        }

        private const string HideMark = "|0";

        /// The saved text: the item's name, "|0" after it when it hides at 0; "" = the slot is free.
        public static string Format(string name, bool hideAtZero)
        {
            if (string.IsNullOrEmpty(name)) return "";
            return hideAtZero ? name + HideMark : name;
        }

        public static void Parse(string text, out string name, out bool hideAtZero)
        {
            name = "";
            hideAtZero = false;
            if (string.IsNullOrEmpty(text)) return;
            if (text.EndsWith(HideMark, StringComparison.Ordinal))
            {
                hideAtZero = true;
                text = text.Substring(0, text.Length - HideMark.Length);
            }
            name = text.Trim();
            if (name.Length == 0) hideAtZero = false;
        }

        /// What the value shows: the count, 0 included; null when it hides at 0 and the count is 0.
        public static string Text(int count, bool hideAtZero)
        {
            if (count < 0) count = 0;
            if (count == 0 && hideAtZero) return null;
            return count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        /// The value as the HUD shows it (the text before and after it are the runner's).
        public static string Line(string before, int count, bool hideAtZero, string after)
        {
            string t = Text(count, hideAtZero);
            return t == null ? null : HudLayout.Decorate(before, t, after);
        }

        /// The first slot with no item, or -1 when all are used.
        public static int FreeSlot(IList<string> names)
        {
            for (int i = 0; i < MaxSlots; i++)
                if (names == null || i >= names.Count || string.IsNullOrEmpty(names[i])) return i;
            return -1;
        }

        /// The slot tracking `name` (case ignored), or -1.
        public static int SlotOf(IList<string> names, string name)
        {
            if (names == null || string.IsNullOrEmpty(name)) return -1;
            for (int i = 0; i < names.Count; i++)
                if (string.Equals(names[i], name, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        /// The text before a new item's value starts with: its name and a space.
        public static string DefaultBefore(string name)
        {
            return HudLayout.CleanText(name) + " ";
        }
    }
}
