using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // How long each piece of meat in the bag still has (T-2290, I-1198).
    // The game keeps two moments for a piece: when it turns (its command in
    // LocalPlayer.ItemDecayMachine._commands, sorted) and when its stage
    // began (_decayStartTime of the view). An item given back from a copy
    // gets both anew, made from an age the game brings up to date only as it
    // saves (IL, tasks/notes/T-2290-il.md). PlayerKeep reads both here as
    // WATCH takes the bag, and sets them as it gives it back: at once, and
    // again once the hands are filled (a piece put in the hand starts its
    // stage anew). All of the game's own setting happens in the call itself.
    // One command a view; none for what is spoilt or dried.
    // ------------------------------------------------------------------
    public static class MeatClock
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public struct Left
        {
            public float Turns;    // seconds until it turns
            public float Began;    // seconds since its stage began
        }

        private static FieldInfo _commands, _time, _view, _start;

        private static FieldInfo Field(Type t, string name)
        {
            for (; t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, Any);
                if (f != null) return f;
            }
            return null;
        }

        // Null: no meat in the bag.
        private static IList Commands()
        {
            object machine = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "ItemDecayMachine");
            if ((machine as UnityEngine.Object) == null) return null;
            if (_commands == null) _commands = Need(machine.GetType(), "_commands");
            IList all = _commands.GetValue(machine) as IList;
            if (all == null) throw new MissingFieldException(machine.GetType().Name, "_commands as a list");
            object first = null;
            for (int i = 0; i < all.Count && first == null; i++) first = all[i];
            if (first == null) return null;
            if (_start == null)
            {
                _time = Need(first.GetType(), "_decayTime");
                _view = Need(first.GetType(), "_diiv");
                _start = Need(_view.FieldType, "_decayStartTime");
            }
            return all;
        }

        private static FieldInfo Need(Type t, string name)
        {
            FieldInfo f = Field(t, name);
            if (f == null) throw new MissingFieldException(t.Name, name);
            return f;
        }

        /// By view, for each piece that will still turn.
        public static Dictionary<object, Left> Read()
        {
            Dictionary<object, Left> d = new Dictionary<object, Left>();
            IList all = Commands();
            for (int i = 0; all != null && i < all.Count; i++)
            {
                object view = all[i] != null ? _view.GetValue(all[i]) : null;
                if (view == null) continue;
                Left l;
                l.Turns = (float)_time.GetValue(all[i]) - Time.time;
                l.Began = Time.time - (float)_start.GetValue(view);
                d[view] = l;
            }
            return d;
        }

        /// Sets those in `want` as they are `since` seconds later; how many of them have no command now.
        /// `again`: set before, so one whose time ran out in between has turned and goes on from there.
        public static int Write(Dictionary<object, Left> want, float since, bool again)
        {
            if (want.Count == 0) return 0;
            IList all = Commands();
            int set = 0;
            try
            {
                for (int i = 0; all != null && i < all.Count; i++)
                {
                    object one = all[i], view = one != null ? _view.GetValue(one) : null;
                    Left l;
                    if (view == null || !want.TryGetValue(view, out l)) continue;
                    if (again && SortByTime.TurnedSince(l.Turns, since)) { set++; continue; }
                    _time.SetValue(one, Time.time + l.Turns - since);
                    all[i] = one;   // a copy until then, if it is a struct
                    _start.SetValue(view, Time.time - l.Began - since);
                    set++;
                }
            }
            finally
            {
                // The game looks at the first alone: in order also when one failed halfway.
                if (set > 0) SortByTime.Sort(all, delegate(object one) { return one != null ? (float)_time.GetValue(one) : float.MaxValue; });
            }
            return want.Count - set;
        }
    }
}
