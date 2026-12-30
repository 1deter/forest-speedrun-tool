using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The scripts of the types a WATCH and a restore ask the world for,
    // noted as the game wakes them (T-2616), as Game/StandStill does for food.
    //
    // WHY: one FindObjectsOfType takes 16 to 18 ms in a large base and up to
    // 55 ms where thousands match (LOD_Base); the frame a replay begins in had
    // about a dozen of them (PC, 2026-12-27, "Replay start:"). One search for
    // every script instead is no way out: it is the matches that cost.
    //
    // WHAT: a script's Awake runs once, before any search would give it, and
    // also when the script itself is switched off. A type of which one class
    // has no Awake is searched for as before: All() says the same either way.
    // Only the order can differ.
    // Harmony hooks sit in the game's own call, so nothing is noted twice and nothing is asked each frame.
    // ------------------------------------------------------------------
    public static class WakeNotes
    {
        private static readonly Dictionary<Type, KnownOnes<MonoBehaviour>> Noted = new Dictionary<Type, KnownOnes<MonoBehaviour>>();
        // A script's own class -> the lists it goes into: asked at every wake.
        private static readonly Dictionary<Type, KnownOnes<MonoBehaviour>[]> Lists = new Dictionary<Type, KnownOnes<MonoBehaviour>[]>();
        private static readonly List<MonoBehaviour> Living = new List<MonoBehaviour>();
        private static readonly List<UnityEngine.Object> Active = new List<UnityEngine.Object>();
        private static readonly Predicate<MonoBehaviour> Gone = delegate(MonoBehaviour one) { return one == null; };
        private static Harmony _harmony;

        /// All that a WATCH and a restore ask the world for. Once, before a world is loaded.
        public static void Install(string harmonyId, ManualLogSource log)
        {
            List<Type> types = new List<Type>(), enabled = new List<Type>();
            List<PartKind> kinds = PartTable.All();
            for (int i = 0; i < kinds.Count; i++) if (!types.Contains(kinds[i].Type)) types.Add(kinds[i].Type);
            foreach (string name in new[] { "GreebleZone", "GreebleZonesManager", "TheForest.Items.World.PickUp", WorldWatch.ClothingType, "LOD_Base", "animalHealth", "lb_BirdController", "gooseController", "TheForest.UI.VirtualCursor", "MultiThrowerItemHolder" })
            {
                Type t = PartTable.FindType(name);
                if (t != null && !types.Contains(t)) types.Add(t);
                if (t != null && name == "GreebleZone") enabled.Add(t);   // its OnEnable sets up its data (IL, game-notes *Greebles*)
            }
            Install(harmonyId, types, enabled, log);
        }

        /// `enabled`: of these OnEnable will do where there is no Awake.
        private static void Install(string harmonyId, List<Type> types, List<Type> enabled, ManualLogSource log)
        {
            Uninstall();
            string searched = "";
            int hooks = 0;
            try
            {
                float began = Time.realtimeSinceStartup;
                _harmony = new Harmony(harmonyId + ".wakenotes");
                HarmonyMethod woke = new HarmonyMethod(typeof(WakeNotes).GetMethod("Woke", BindingFlags.Static | BindingFlags.NonPublic));
                Dictionary<Type, List<Type>> made = WakeHooks.Made(types, PartTable.GameTypes(), typeof(MonoBehaviour));
                HashSet<MethodBase> hooked = new HashSet<MethodBase>();
                foreach (KeyValuePair<Type, List<Type>> of in made)
                {
                    List<MethodInfo> all = WakeHooks.For(of.Value, typeof(MonoBehaviour), "Awake");
                    if (all == null && enabled.Contains(of.Key)) all = WakeHooks.For(of.Value, typeof(MonoBehaviour), "OnEnable");
                    bool good = all != null;
                    for (int i = 0; good && i < all.Count; i++)
                    {
                        if (hooked.Contains(all[i])) continue;
                        try { _harmony.Patch(all[i], woke); hooked.Add(all[i]); }
                        catch (Exception) { good = false; }
                    }
                    if (good) Noted[of.Key] = new KnownOnes<MonoBehaviour>();
                    else searched += (searched.Length > 0 ? ", " : "") + of.Key.Name;
                }
                hooks = hooked.Count;
                SceneManager.sceneLoaded += OnLoaded;
                log.LogInfo("Wake notes: " + Noted.Count + " kind(s) of the game's scripts are noted as they wake, by " + hooks + " hook(s) in " + ((Time.realtimeSinceStartup - began) * 1000f).ToString("0") + " ms; still searched for: " + (searched.Length > 0 ? searched : "none") + ".");
            }
            catch (Exception e)
            {
                Uninstall();
                log.LogWarning("Wake notes: off, WATCH and a restore search the world as before, " + e.GetType().Name + ": " + e.Message);
            }
        }

        public static void Uninstall()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            Noted.Clear();
            Lists.Clear();
        }

        // The old world must not stay in memory through the notes. Not at a scene that comes and goes in play.
        private static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (StreamedScenes.KeepsLookups(scene.name)) return;
            foreach (KnownOnes<MonoBehaviour> k in Noted.Values) k.Prune(Gone);
        }

        // The prefix of the wakes. Never throws into the game.
        private static void Woke(MonoBehaviour __instance)
        {
            if (ReferenceEquals(__instance, null)) return;
            Type t = __instance.GetType();
            KnownOnes<MonoBehaviour>[] into;
            if (!Lists.TryGetValue(t, out into))
            {
                List<KnownOnes<MonoBehaviour>> all = new List<KnownOnes<MonoBehaviour>>();
                KnownOnes<MonoBehaviour> of;
                for (Type b = t; b != null && b != typeof(MonoBehaviour); b = b.BaseType) if (Noted.TryGetValue(b, out of)) all.Add(of);
                Lists[t] = into = all.ToArray();
            }
            if (into.Length == 0) return;
            int id = __instance.GetInstanceID();
            for (int i = 0; i < into.Length; i++) into[i].Add(id, __instance);
        }

        /// What UnityEngine.Object.FindObjectsOfType(t) would give now, in any order.
        public static UnityEngine.Object[] All(Type t)
        {
            KnownOnes<MonoBehaviour> known;
            if (!Noted.TryGetValue(t, out known)) return UnityEngine.Object.FindObjectsOfType(t);
            known.Living(Living, Gone);
            Active.Clear();
            for (int i = 0; i < Living.Count; i++) if (Living[i].gameObject.activeInHierarchy) Active.Add(Living[i]);
            UnityEngine.Object[] all = Active.ToArray();
            Active.Clear();
            Living.Clear();
            return all;
        }

        /// The first of them, or null.
        public static UnityEngine.Object One(Type t)
        {
            UnityEngine.Object[] all = All(t);
            return all.Length > 0 ? all[0] : null;
        }

        /// For the test: the notes against a search, kind by kind, and what each took.
        public static string Check()
        {
            int same = 0;
            string off = "";
            float noted = 0f, searched = 0f;
            foreach (Type t in new List<Type>(Noted.Keys))
            {
                float a = Time.realtimeSinceStartup;
                UnityEngine.Object[] mine = All(t);
                float b = Time.realtimeSinceStartup;
                UnityEngine.Object[] real = UnityEngine.Object.FindObjectsOfType(t);
                searched += Time.realtimeSinceStartup - b;
                noted += b - a;
                HashSet<int> ids = new HashSet<int>();
                for (int i = 0; i < mine.Length; i++) ids.Add(mine[i].GetInstanceID());
                int missing = 0;
                for (int i = 0; i < real.Length; i++) if (!ids.Remove(real[i].GetInstanceID())) missing++;
                if (missing == 0 && ids.Count == 0) same++;
                else off += " " + t.Name + " " + missing + " missing, " + ids.Count + " too many of " + real.Length + ";";
            }
            return same + " of " + Noted.Count + " same, " + (noted * 1000f).ToString("0.0") + " ms, search " + (searched * 1000f).ToString("0") + " ms." + off;
        }
    }
}
