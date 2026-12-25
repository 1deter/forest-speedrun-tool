using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // How many logs the state being loaded has in the arms (T-2514).
    //
    // WHY (IL): LogControler.OnDeserialized sets the loaded count to 0 and
    // calls Lift() that many times. Lift refuses in the water, and a
    // restore from a swim still counts as swimming there: the logs were
    // gone, with no trace of how many. In a Full load the lift comes before
    // the load's inventory step, whose HideAllEquiped drops what is carried
    // (seen on the PC 2026-12-25: 0 logs after either, three of three; that
    // it is this step is from IL, not watched).
    //
    // WHAT: a prefix on OnDeserialized reads the count before it is set to
    // 0. In a Full load it also hands the game 0, so nothing is lifted to be
    // dropped in front of the player. The restore's own put-back lifts what
    // is missing once the hands are filled (SavestateBridge.LiftAgain).
    // Only while one of our restores is armed: a slot the game loads itself
    // is untouched, and so is Logs in the inventory (its count is a store).
    // ------------------------------------------------------------------
    public static class CarriedLogs
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const float ArmedFor = 180f;   // a Full load's own limit (SavestateModule.LoadTimingTimeout)

        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static FieldInfo _logs;        // LogControler._logs
        private static bool _armed, _full;
        private static float _armedAt;
        private static int _count = -1;

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            try
            {
                Type ctrl = GameBridge.FindGameType("TheForest.Items.Special.LogControler");
                _logs = ctrl != null ? ctrl.GetField("_logs", Inst) : null;
                MethodInfo loaded = _logs != null ? ctrl.GetMethod("OnDeserialized", Inst, null, Type.EmptyTypes, null) : null;
                if (loaded == null)
                {
                    _log.LogWarning("CarriedLogs: LogControler.OnDeserialized not found - a restart out of the water, or with a Full load, leaves a start's carried logs out.");
                    return;
                }
                _harmony = new Harmony(harmonyId + ".carriedlogs");
                _harmony.Patch(loaded, prefix: new HarmonyMethod(typeof(CarriedLogs).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic)));
            }
            catch (Exception ex) { _log.LogWarning("CarriedLogs: " + ex.Message); }
        }

        public static void Uninstall()
        {
            Disarm();
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
        }

        /// Right before one of our loads begins. `full`: a Full load.
        public static void Arm(bool full)
        {
            _armed = true;
            _full = full;
            _armedAt = Time.realtimeSinceStartup;
            _count = -1;
        }

        public static void Disarm() { _armed = false; _count = -1; }

        /// The logs the load just through had in the arms, 0 for none or not read. Ends the arming.
        public static int Take()
        {
            int n = _count;
            Disarm();
            return n > 0 ? n : 0;
        }

        // Never throws into the game.
        private static void Prefix(object __instance)
        {
            if (!_armed || LogStore.Active || Time.realtimeSinceStartup - _armedAt > ArmedFor) return;
            try
            {
                _count = HandPlan.LogsLoaded(_count, (int)_logs.GetValue(__instance));
                if (_full) _logs.SetValue(__instance, 0);
            }
            catch (Exception) { }
        }
    }
}
