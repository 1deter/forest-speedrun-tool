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
    // began (_decayStartTime of the view). What it writes with the item is
    // brought up to date only by a save (IL, tasks/notes/T-2151-answers.md
    // 4), so an item given back from a copy forgets the time since the last
    // one. PlayerKeep reads both here as WATCH takes the bag, and sets them
    // as it gives it back.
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
            if (all == null || all.Count == 0) return null;
            if (_start == null)
            {
                _time = Need(all[0].GetType(), "_decayTime");
                _view = Need(all[0].GetType(), "_diiv");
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
                object view = _view.GetValue(all[i]);
                if (view == null) continue;
                Left l;
                l.Turns = (float)_time.GetValue(all[i]) - Time.time;
                l.Began = Time.time - (float)_start.GetValue(view);
                d[view] = l;
            }
            return d;
        }

        /// Sets those in `want`; how many of them have no command now.
        public static int Write(Dictionary<object, Left> want)
        {
            if (want.Count == 0) return 0;
            IList all = Commands();
            int set = 0;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                object one = all[i], view = _view.GetValue(one);
                Left l;
                if (view == null || !want.TryGetValue(view, out l)) continue;
                _time.SetValue(one, Time.time + l.Turns);
                all[i] = one;   // a copy until then, if it is a struct
                _start.SetValue(view, Time.time - l.Began);
                set++;
            }
            if (set > 0) SortByTime.Sort(all, delegate(object one) { return (float)_time.GetValue(one); });
            return want.Count - set;
        }
    }
}
