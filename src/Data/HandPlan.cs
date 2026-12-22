using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What an in-place restore does with the held items (T-1047): which
    // hand is emptied before the load, and which items are equipped the
    // moment it ends - decided from plain ids so it can be tested. The
    // game's own step does it 1.5 s after the load and hides both hands
    // first (Game/SavestateBridge.EquipCaptured has the why). Pure.
    // ------------------------------------------------------------------
    public static class HandPlan
    {
        /// One item to equip. `Slot` is the save's equipment slot, or -1 for
        /// an item the save has in the bag (a capture with the book open).
        public struct Step
        {
            public int Slot;
            public int Id;
            public bool FromBag { get { return Slot < 0; } }
        }

        /// A hand holding `live` is emptied before the load: it holds
        /// something the capture did not (`wanted` null: not known).
        public static bool PutAway(int live, List<int> wanted)
        {
            return live > 0 && (wanted == null || !wanted.Contains(live));
        }

        /// The items to equip after the load: the save's slots (`saved`,
        /// null when it has none), then what the capture held that those
        /// slots lack; whatever is held already is left alone.
        public static List<Step> Build(int[] saved, List<int> wanted, List<int> held)
        {
            List<Step> steps = new List<Step>();
            if (saved != null)
                for (int i = 0; i < saved.Length; i++) Add(steps, i, saved[i], held);
            if (wanted != null)
                for (int i = 0; i < wanted.Count; i++) Add(steps, -1, wanted[i], held);
            return steps;
        }

        /// How many of an item the bag holds too many once the hands are
        /// back. `bagAtLoad` = in the bag as the load left it, `inSlot` = the
        /// save has one in a slot beside those, `now` = bag and hands. What
        /// a hand held through the load, or put away after it, came from
        /// the bag of before the load, so it is one more than the save has.
        public static int TooMany(int bagAtLoad, bool inSlot, int now)
        {
            int extra = now - bagAtLoad - (inSlot ? 1 : 0);
            return extra > 0 ? extra : 0;
        }

        private static void Add(List<Step> steps, int slot, int id, List<int> held)
        {
            if (id <= 0 || (held != null && held.Contains(id))) return;
            for (int i = 0; i < steps.Count; i++) if (steps[i].Id == id) return;
            Step s;
            s.Slot = slot;
            s.Id = id;
            steps.Add(s);
        }
    }
}
