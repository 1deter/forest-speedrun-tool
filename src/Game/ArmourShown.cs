using System;
using System.Reflection;
using BepInEx.Logging;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Armour pieces of before a Quick load, off the body (T-2511).
    //
    // WHY (IL, tasks/notes/replay-leave-il.md on claude/project-thread-mwyu9h):
    // PlayerStats.OnDeserialized switches the loaded pieces on (ToggleArmorPiece)
    // and passes every empty place by. A Quick load keeps the body, so a piece
    // worn before it and not in the loaded state stayed to be seen, protecting
    // nothing. After a replay that was the start's armour on the watcher.
    //
    // WHAT: the places are read before the load; after it, what stood in a place
    // that has something else now is switched off, then the place's own piece on
    // again (two kinds can share a model). Only what is seen: the game's numbers
    // and the bag are the load's.
    // ------------------------------------------------------------------
    public sealed class ArmourShown
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly ManualLogSource _log;
        private Array _before;
        private bool _said;

        public ArmourShown(ManualLogSource log) { _log = log; }

        /// Before the load.
        public void Before()
        {
            _before = null;
            try
            {
                Array now = Worn(HeldFx.Local("Stats"));
                _before = now != null ? (Array)now.Clone() : null;
            }
            catch (Exception ex) { Say(ex.Message); }
        }

        /// Once the load is through. How many pieces went.
        public int After()
        {
            Array before = _before;
            _before = null;
            if (before == null) return 0;
            int off = 0;
            try
            {
                object stats = HeldFx.Local("Stats");
                Array now = Worn(stats);
                MethodInfo toggle = null;
                Array sets = null;
                MethodInfo index = null;
                for (int i = 0; now != null && i < before.Length; i++)
                {
                    object was = before.GetValue(i), has = i < now.Length ? now.GetValue(i) : null;
                    if (!IsPiece(was) || was.Equals(has)) continue;
                    if (toggle == null)
                    {
                        toggle = stats.GetType().GetMethod("ToggleArmorPiece", Any);
                        FieldInfo f = stats.GetType().GetField("ArmorSets", Any);
                        sets = f != null ? f.GetValue(stats) as Array : null;
                        index = stats.GetType().GetMethod("GetArmorSetIndex", Any);
                        if (toggle == null || sets == null || index == null) { Say("ToggleArmorPiece / ArmorSets / GetArmorSetIndex not found"); return 0; }
                    }
                    if (!Toggle(stats, toggle, SetOf(stats, sets, index, was), i, false)) continue;
                    off++;
                    if (IsPiece(has)) Toggle(stats, toggle, SetOf(stats, sets, index, has), i, true);
                }
            }
            catch (Exception ex) { Say((ex.InnerException ?? ex).Message); }
            return off;
        }

        private static Array Worn(object stats)
        {
            FieldInfo f = stats != null ? stats.GetType().GetField("CurrentArmorTypes", Any) : null;
            return f != null ? f.GetValue(stats) as Array : null;
        }

        // The suit is a model of its own, which the load sets either way.
        private static bool IsPiece(object type)
        {
            string name = type != null ? type.ToString() : "None";
            return name != "None" && name != "Warmsuit";
        }

        // By the game's own table (IL: it never reads a set's own Type).
        private object SetOf(object stats, Array sets, MethodInfo index, object type)
        {
            int at = (int)index.Invoke(stats, new[] { type });
            if (at >= 0 && at < sets.Length) return sets.GetValue(at);
            Say("no armour set for " + type);
            return null;
        }

        private bool Toggle(object stats, MethodInfo toggle, object set, int index, bool on)
        {
            if (set == null) return false;
            Type t = set.GetType();
            FieldInfo m1 = t.GetField("ModelType", Any), m2 = t.GetField("ModelType2", Any), a1 = t.GetField("Mat", Any), a2 = t.GetField("Mat2", Any);
            if (m1 == null || m2 == null || a1 == null || a2 == null) { Say("an armour set's models not found"); return false; }
            toggle.Invoke(stats, new object[] { m1.GetValue(set), a1.GetValue(set), index, on });
            toggle.Invoke(stats, new object[] { m2.GetValue(set), a2.GetValue(set), index, on });
            return true;
        }

        private void Say(string what)
        {
            if (_said) return;
            _said = true;
            _log.LogWarning("Savestate: armour worn before a Quick load can stay to be seen - " + what + ".");
        }
    }
}
