using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // 28. A save load's half-second wait at full speed (T-0793, T-0534 row 1).
    //
    // WHY (IL + bridge, T-0534, docs/game-notes.md *Loads and frame time for
    // official runs: the profile*): LoadSave.LevelSerializer_Progress("Done")
    // sets Time.timeScale 0.1 and starts Activation(true). With no game-mode
    // prefab (the Standard game) Activation yields
    // YieldPresets.WaitPointFiveSeconds (the iterator's state 9) and only the
    // step after it (OnGameStart) sets timeScale 1. WaitForSeconds counts
    // scaled time, so the 0.5 s wait lasts 5.0 s of real time on every
    // Standard save load: Continue, the death reload, a Full load. Hand-set
    // timeScale 1 over the bridge: Continue 11.61 -> 7.31 / 7.52 s.
    //
    // WHAT: a postfix on the iterator's MoveNext. When it has just yielded
    // WaitPointFiveSeconds at state 9 with timeScale 0.1, in single player,
    // set timeScale 1 - what the game's own next step does anyway. The same
    // game time (0.5 s) and physics steps (25) pass; ~125 rendered frames
    // instead of ~1250, 0.5 s of real time instead of 5.
    //
    // NOT FOR RUNS YET: the streamed scenes (MainSceneGreebles,
    // MainSceneWorldStorySpots, cave props) load during those seconds on
    // real time, so the world at hand-over may differ. T-0533's parity
    // sampler decides; until it passes the switch exists in the Dev build
    // only, off by default (decisions.md *No Performance page*).
    // ------------------------------------------------------------------
    public static class LoadWaitSpeed
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        /// The iterator's state while it waits on WaitPointFiveSeconds (LoadTiming.ActName 9).
        public const int WaitState = 9;

        private static ManualLogSource _log;
        private static MethodInfo _moveNext;
        private static FieldInfo _pc, _current;
        private static object _wait;                    // YieldPresets.WaitPointFiveSeconds
        private static Func<bool> _boltRunning;

        /// Waits sped up this launch (the bridge reads it).
        public static int Raised { get; private set; }

        public static string Apply(Harmony harmony, ManualLogSource log)
        {
            _log = log;
            Type it = LoadTiming.ActivationIterator();
            if (it == null) return "LoadSave.Activation not found";
            _pc = it.GetField("$PC", Inst);
            _current = it.GetField("$current", Inst) ?? it.GetField("<>2__current", Inst);
            _moveNext = it.GetMethod("MoveNext", Inst, null, Type.EmptyTypes, null);
            if (_pc == null || _pc.FieldType != typeof(int) || _current == null || _moveNext == null)
                return "Activation's iterator fields not found (game updated?)";

            Type presets = GameBridge.FindGameType("YieldPresets");
            if (presets == null) return "YieldPresets not found";
            FieldInfo wf = presets.GetField("WaitPointFiveSeconds", Stat);
            PropertyInfo wp = wf == null ? presets.GetProperty("WaitPointFiveSeconds", Stat) : null;
            try { _wait = wf != null ? wf.GetValue(null) : (wp != null ? wp.GetValue(null, null) : null); }
            catch (Exception) { _wait = null; }
            if (_wait == null) return "YieldPresets.WaitPointFiveSeconds not found";

            Type bolt = null;
            Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < asms.Length && bolt == null; i++)
            {
                try { bolt = asms[i].GetType("BoltNetwork", false); }
                catch (Exception) { }
            }
            PropertyInfo running = bolt != null ? bolt.GetProperty("isRunning", Stat) : null;
            if (running == null || running.PropertyType != typeof(bool)) return "BoltNetwork.isRunning not found";
            _boltRunning = FastField.StaticProperty<bool>(running);

            harmony.Patch(_moveNext, postfix: new HarmonyMethod(typeof(LoadWaitSpeed).GetMethod("Postfix", Stat)));
            return "";
        }

        public static void Remove(Harmony harmony)
        {
            if (_moveNext != null) harmony.Unpatch(_moveNext, typeof(LoadWaitSpeed).GetMethod("Postfix", Stat));   // this postfix only: LoadCleanups' flush stays
        }

        private static void Postfix(object __instance, bool __result)
        {
            if (!__result) return;
            try
            {
                if ((int)_pc.GetValue(__instance) != WaitState) return;
                if (!ReferenceEquals(_current.GetValue(__instance), _wait)) return;
                if (!Data.LoadWait.ShouldRaise(Time.timeScale, _boltRunning())) return;
                Time.timeScale = 1f;
                Raised++;
                if (_log != null) _log.LogInfo("Performance: the save load's 0.5 s wait runs at full speed (timeScale 0.1 -> 1).");
            }
            catch (Exception) { }
        }
    }
}
