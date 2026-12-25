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

        /// The first equipment slot that is worn, not held (Item.EquipmentSlot: right hand, left hand, chest, feet).
        public const int FirstWorn = 2;

        /// The longest a restore's own equip is waited for (seconds from its start): its longest
        /// path, ReEquip after a cutscene start, ends by about 2.6 s, EquipCaptured's retries by 2.5 s. Lifting logs after
        /// them counts anew at each of its own waits (SavestateBridge.LiftAgain).
        public const float EquipWaitMax = 5f;

        /// Does the replay's put-back still wait for a restore's own equip (T-1142)? While one runs
        /// (`running` > 0), up to EquipWaitMax after it began: one dropped unfinished does not hold
        /// the hands for good.
        public static bool EquipWait(int running, float since)
        {
            return running > 0 && since < EquipWaitMax;
        }

        /// The worn slots to empty: those with something the capture did not have on (T-1081).
        /// `slots` = the item id in every equipment slot now, 0 for none; `wanted` null: not known.
        public static List<int> TakeOff(List<int> slots, List<int> wanted)
        {
            List<int> off = new List<int>();
            for (int i = FirstWorn; slots != null && i < slots.Count; i++)
                if (PutAway(slots[i], wanted)) off.Add(i);
            return off;
        }

        /// Is `id` worn now (chest, feet)? After a Full load what the capture had on is on already, put
        /// there by the game's load: its Equip is refused every time, and trying again for 2 s held the
        /// first-move wait back (T-2520). Not for the hands: an item on its way out is in its slot still.
        /// `slots` = the item id in every equipment slot now, 0 for none.
        public static bool IsWorn(List<int> slots, int id)
        {
            for (int i = FirstWorn; id > 0 && slots != null && i < slots.Count; i++)
                if (slots[i] == id) return true;
            return false;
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

        /// The carried logs to come down to before the hands are filled again (T-2510): none when something
        /// has still to be put on, since the game refuses that while logs are carried (the ones to carry are
        /// lifted after it); else no more than `kept`. `stored`: with Logs in the inventory on they are not in
        /// the arms and nothing is refused.
        public static int LogsBefore(int kept, bool toEquip, bool stored)
        {
            return toEquip && !stored ? 0 : kept;
        }

        /// The most the arms carry; the game's Lift refuses more.
        public const int MostLogs = 2;

        /// The logs a load has in the arms (T-2514), from what its log controller read: the most of several
        /// readings (the first can hand the game 0), never more than the arms take.
        public static int LogsLoaded(int seen, int now)
        {
            int n = now > seen ? now : seen;
            return n > MostLogs ? MostLogs : n;
        }

        /// A step the game refuses while logs are carried: any but the left hand's (slot 1; -1 = not known).
        public static bool RefusedOverLogs(List<Step> steps)
        {
            for (int i = 0; i < steps.Count; i++) if (steps[i].Slot != 1) return true;
            return false;
        }

        /// Pieces a load makes on each holder of a weapon's receiver (T-2511): its count, or -1 for none made
        /// (the list is shorter than the count, or the count was not read), and then what is there stays.
        public static int PiecesMade(int list, int count)
        {
            return count < 0 || list < count ? -1 : count;
        }

        /// Of a holder's children, the ones that were there before the load: the first so many.
        public static int OlderPieces(int children, int wanted)
        {
            return wanted < 0 || children <= wanted ? 0 : children - wanted;
        }

        /// What an item's count is off by once the hands are back: 1 too
        /// many, -1 missing, 0 right. `savedBag` = in the save's bag,
        /// `inSlot` = the save has one in a slot beside those, `now` = bag
        /// and hands. An item held through the load, or put away after it,
        /// came from the bag of before the load: one more than the save
        /// has. One pulled out of the loaded bag and dropped by the equip
        /// that follows: one less.
        public static int Off(int savedBag, bool inSlot, int now)
        {
            int d = now - savedBag - (inSlot ? 1 : 0);
            return d > 0 ? 1 : d < 0 ? -1 : 0;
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
