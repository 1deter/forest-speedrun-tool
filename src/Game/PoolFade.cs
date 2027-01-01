using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What the game puts away while it is about to be put up again goes at
    // once, without its fade (T-2274).
    //
    // WHY (live + IL, 2026-12-31; game-notes *Greebles*): a thing that fades
    // out (TimedStippling, TimedStippling_Pool: a suitcase) lies on, solid,
    // for a second after the pool took it back. A Quick load fills its zone
    // again after half of that; each new suitcase is cast down on the old one
    // at its own place, on the zone's KillMask, and none is put up. The game
    // does not try again. So every second Quick load had no suitcases.
    //
    // HOW: the fade's own OnDespawned asks the pool to wait by a mark,
    // SpawnPool.DelayNextDisable, which the pool reads right after. Taken off
    // again in between, the pool switches the thing off its other way, at
    // once: nothing of the pool's lists is touched. Only while one of our own
    // steps has things put away and up again; in play the game fades as ever.
    // Costs nothing between: a compare at each thing that goes.
    // ------------------------------------------------------------------
    public static class PoolFade
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly string[] Fades = { "TheForest.Utils.TimedStippling", "TheForest.Utils.TimedStippling_Pool" };

        private static readonly CutWindow Window = new CutWindow();
        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static Type _pool;
        private static FieldInfo _markField;
        private static PropertyInfo _markProperty;
        private static bool _off;
        private static bool _ofAll;          // one mark for all pools, not one each
        private static readonly object No = false;

        /// Things that went without their fade since the game began.
        public static int Cut { get; private set; }

        public static void Install(string harmonyId, ManualLogSource log)
        {
            _log = log;
            try
            {
                _pool = PartTable.FindType("PathologicalGames.SpawnPool") ?? PartTable.FindType("SpawnPool");
                _markField = _pool != null ? _pool.GetField("DelayNextDisable", Any) : null;
                _markProperty = _pool != null && _markField == null ? _pool.GetProperty("DelayNextDisable", Any) : null;
                MethodInfo set = _markProperty != null ? _markProperty.GetSetMethod(true) : null;
                if (_markField == null && set == null)
                {
                    log.LogWarning("Pool fades: SpawnPool.DelayNextDisable not found, suitcases near you can be missing after a Quick load.");
                    return;
                }
                _ofAll = _markField != null ? _markField.IsStatic : set.IsStatic;
                _harmony = new Harmony(harmonyId + ".poolfade");
                HarmonyMethod after = new HarmonyMethod(typeof(PoolFade).GetMethod("Asked", BindingFlags.Static | BindingFlags.NonPublic));
                string missing = "";
                for (int i = 0; i < Fades.Length; i++)
                {
                    Type t = PartTable.FindType(Fades[i]) ?? PartTable.FindType(Fades[i].Substring(Fades[i].LastIndexOf('.') + 1));
                    MethodInfo m = t != null ? t.GetMethod("OnDespawned", Any) : null;
                    if (m == null) missing += " " + Fades[i] + ".OnDespawned";
                    else _harmony.Patch(m, null, after);
                }
                if (missing.Length > 0) log.LogWarning("Pool fades: not found:" + missing + ". Things near you can be missing after a Quick load.");
                else log.LogInfo("Pool fades: hooked, " + (_ofAll ? "one mark for all pools." : "a mark on each pool."));
            }
            catch (Exception ex)
            {
                log.LogWarning("Pool fades: not hooked, suitcases near you can be missing after a Quick load, " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        public static void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            Window.Close();
        }

        /// From now on for so many seconds: the game puts away and up again by itself.
        public static void CutFor(float seconds) { Window.For(Time.realtimeSinceStartup, seconds); }

        /// No longer than so many seconds from now, whatever was asked before.
        public static void CutUntil(float seconds) { Window.Until(Time.realtimeSinceStartup, seconds); }

        /// Round a call of ours that puts away what is put up again right after it.
        public static void Begin() { Window.Begin(); }
        public static void End() { Window.End(); }

        // After a thing's own OnDespawned, before the pool looks at the mark.
        private static void Asked(Component __instance)
        {
            try
            {
                if (_off || !Window.Open(Time.realtimeSinceStartup)) return;
                object of = _ofAll ? null : __instance.GetComponentInParent(_pool);
                if (of == null && !_ofAll) return;
                if (_markField != null) _markField.SetValue(of, No);
                else _markProperty.SetValue(of, No, null);
                Cut++;
            }
            catch (Exception ex)
            {
                _off = true;   // the fade stays the game's
                _log.LogWarning("Pool fades: off, " + ex.GetType().Name + ": " + ex.Message);
            }
        }
    }
}
