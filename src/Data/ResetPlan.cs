using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What an animation reset (Game/AnimReset.Cancel) does to the player's
    // animator, decided from plain values so it can be tested (T-0487).
    //
    // The rest it blends back to is learned whenever the arms settle in a
    // held / idling state - including with the book open or a blueprint
    // out. Hands that changed since (the axe coming back after placement,
    // the lighter after the book) must never have their flags switched off
    // against that older rest: the item stays in its slot, lowered and
    // unusable. Pure: linked into the tests.
    // ------------------------------------------------------------------
    public static class ResetPlan
    {
        /// The hands are as at rest: every bool on then is still on, and
        /// the same item views fill both hand slots. `logs` = the place of the bool that is
        /// on while logs are carried (-1 = not found): they fill no slot, so a load that lifts them
        /// onto empty hands showed by it alone, and was taken for an action's flag (T-2512).
        public static bool SameHands(bool[] rest, bool[] now, bool sameViews, int logs = -1)
        {
            if (!sameViews) return false;
            if (logs >= 0 && logs < rest.Length && logs < now.Length && rest[logs] != now[logs]) return false;
            int n = Math.Min(rest.Length, now.Length);
            for (int i = 0; i < n; i++)
                if (rest[i] && !now[i]) return false;
            return true;
        }

        /// A layer is blended back to its rest state.
        public static bool CrossFade(bool action, bool fullBodyOn, bool offRest, bool resting, bool sameHands)
        {
            return action || fullBodyOn || (offRest && (sameHands || !resting));
        }

        /// A bool that was off at rest and is on now is switched off - only
        /// when the hands are the same ones (an action's flag, not an item).
        public static bool SwitchOff(bool restOn, bool nowOn, bool sameHands)
        {
            return sameHands && !restOn && nowOn;
        }

        /// The hands while the book or the inventory has put them away: the
        /// hand items of `before` ("slot:id", the inventory's memory of them)
        /// that `held` lacks are put at its front. Says how many.
        public static int AddPutAway(List<int> held, List<string> before)
        {
            List<int> hands = HandIds(before);
            int added = 0;
            for (int k = 0; k < hands.Count; k++)
                if (!held.Contains(hands[k])) held.Insert(added++, hands[k]);
            return added;
        }

        /// The right hand's entry (slot 0) of `before`, if it has one.
        public static List<string> RightHandOnly(List<string> before)
        {
            List<string> right = new List<string>();
            for (int k = 0; before != null && k < before.Count; k++)
                if (before[k] != null && before[k].StartsWith("0:", System.StringComparison.Ordinal)) right.Add(before[k]);
            return right;
        }

        /// The item ids of the hand slots (0 and 1) in "slot:id" entries
        /// (SavestateFile.HeldBefore); other slots (clothes) are skipped.
        public static List<int> HandIds(List<string> entries)
        {
            List<int> ids = new List<int>();
            if (entries == null) return ids;
            for (int k = 0; k < entries.Count; k++)
            {
                string e = entries[k];
                int colon = e == null ? -1 : e.IndexOf(':');
                int slot, id;
                if (colon <= 0 || !int.TryParse(e.Substring(0, colon), out slot) || !int.TryParse(e.Substring(colon + 1), out id)) continue;
                if (slot < 0 || slot > 1 || id <= 0 || ids.Contains(id)) continue;
                ids.Add(id);
            }
            return ids;
        }
    }
}
