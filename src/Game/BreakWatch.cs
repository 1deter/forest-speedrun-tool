using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The moment a cave's wooden panel breaks during a timed run, for the
    // replay (T-1074; Data/WorldBreak). A read-only prefix: it looks at
    // the panel before the game breaks it and changes nothing.
    //
    // WHAT (IL, game-notes *Cave wooden panels*): a panel is
    // BreakWoodSimple; at health 0 Hit calls CutDown, which frees the
    // pieces and destroys the panel - whoever dealt the hit, the player or
    // a cannibal. CutDown runs twice per break (a swing hits both of the
    // panel's colliders in one physics step), so a panel counts once, by
    // its instance id. Every panel is in CoopWoodPlanks.Instance.Planks:
    // its index there goes in the line beside its place.
    //
    // Game/PanelKeeper (the practice file) patches the same method for its
    // own reason; the two do not know each other.
    // ------------------------------------------------------------------
    public static class BreakWatch
    {
        public struct Broke
        {
            public Vector3 P;
            public int Index;
        }

        /// Set while a timed run records. Off, the prefix returns at once.
        public static bool Recording;

        /// Caught since the module last took them (main thread).
        public static readonly List<Broke> Pending = new List<Broke>();

        public static string Status = "not installed";

        private const int MaxPending = 64;

        private static Harmony _harmony;
        private static FieldInfo _instance;   // static CoopWoodPlanks.Instance
        private static FieldInfo _planks;     // CoopWoodPlanks.Planks
        private static readonly HashSet<int> Seen = new HashSet<int>();

        public static void Install(ManualLogSource log, string harmonyId)
        {
            try
            {
                const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                Type wood = GameBridge.FindGameType("BreakWoodSimple");
                Type planks = GameBridge.FindGameType("CoopWoodPlanks");
                MethodInfo cutDown = wood != null ? wood.GetMethod("CutDown", inst, null, Type.EmptyTypes, null) : null;
                if (planks != null)
                {
                    _instance = planks.GetField("Instance", stat);
                    _planks = planks.GetField("Planks", inst);
                }
                if (cutDown == null) Status = "BreakWoodSimple.CutDown not found";
                else
                {
                    _harmony = new Harmony(harmonyId + ".breakwatch");
                    _harmony.Patch(cutDown, new HarmonyMethod(typeof(BreakWatch).GetMethod("CutDownPrefix", BindingFlags.Static | BindingFlags.NonPublic)));
                    Status = "watching panels" + (_instance != null && _planks != null ? "" : " (no index: CoopWoodPlanks not found)");
                }
            }
            catch (Exception e) { Status = "error: " + e.Message; }
            if (log != null) log.LogInfo("Replay breaks: " + Status + ".");
        }

        public static void Uninstall()
        {
            Recording = false;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
        }

        /// A new run: nothing carries over.
        public static void Reset()
        {
            Pending.Clear();
            Seen.Clear();
        }

        // Read-only; never throws into the game.
        private static void CutDownPrefix(object __instance)
        {
            if (!Recording || Pending.Count >= MaxPending) return;
            try
            {
                Component wood = __instance as Component;
                if (wood == null || !Seen.Add(wood.GetInstanceID())) return;
                Broke b;
                b.P = wood.transform.position;
                b.Index = IndexOf(wood);
                Pending.Add(b);
            }
            catch (Exception) { }
        }

        private static int IndexOf(Component wood)
        {
            if (_instance == null || _planks == null) return -1;
            object owner = _instance.GetValue(null);
            if ((owner as UnityEngine.Object) == null) return -1;
            Array planks = _planks.GetValue(owner) as Array;
            if (planks == null) return -1;
            for (int i = 0; i < planks.Length; i++)
                if (ReferenceEquals(planks.GetValue(i), wood)) return i;
            return -1;
        }
    }
}
