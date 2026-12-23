using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Hears of each thing that is thrown, shot, dropped, put down or torn
    // off near the runner, and hands it to the recorder that follows it:
    // things to Game/PropWatch, pieces of bodies to Game/BodyWatch
    // (T-1195). Read-only.
    //
    // HOW: the game makes them inside a few of its methods and most do not
    // hand the new object out. Two facts (live, game-notes *Dropped copies
    // and instance ids*, *Thrown things are scene roots too*): the new
    // object is a root of the scene, and an object made later has a lower
    // instance id. So an empty object made before the call marks the
    // moment, and the roots below its id after the call are the new ones.
    // That walks the scene's roots once a throw, never per frame.
    //
    // A method the game has not got is said once in the log line at the
    // start and its things are left out.
    // ------------------------------------------------------------------
    public static class ThrowWatch
    {
        public static string Status = "not installed";

        private const int MaxNew = 32;   // of one call

        private static readonly List<GameObject> Roots = new List<GameObject>();
        private static Harmony _harmony;
        private static ManualLogSource _log;
        private static bool _failed;

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            try
            {
                _harmony = new Harmony(harmonyId + ".throwwatch");
                List<string> yes = new List<string>(), no = new List<string>();
                const string bag = "TheForest.Items.Inventory.PlayerInventory";
                Marked(bag, "ThrowProjectile", "ThingsPostfix", yes, no);
                Marked(bag, "FireRangedWeapon", "ThingsPostfix", yes, no);
                Marked(bag, "FakeDrop", "ThingsPostfix", yes, no);
                Marked("TheForest.Items.Special.LogControler", "PutDown", "ThingsPostfix", yes, no);
                Marked("animalHealth", "Explosion", "PiecesPostfix", yes, no);
                Marked("animalAI", "goBurntRagdoll", "PiecesPostfix", yes, no);
                Marked("EnemyHealth", "dieExplode", "PiecesPostfix", yes, no);
                Marked("DamageCorpse", "CutDown", "PiecesPostfix", yes, no);
                Told("TheForest.Items.Inventory.InventoryItemView", new[] { "OnItemDropped" }, "DroppedPrefix", new[] { typeof(GameObject) }, yes, no);
                // Also the ones a cannibal throws.
                Told("Molotov", new[] { "Start", "OnEnable", "Awake" }, "BodyPrefix", Type.EmptyTypes, yes, no);
                Told("FlareWeapon", new[] { "Start", "OnEnable", "Awake" }, "BodyPrefix", Type.EmptyTypes, yes, no);
                Told("logChecker", new[] { "enableSpawnedfromTree" }, "BodyPrefix", Type.EmptyTypes, yes, no);
                After("MultiThrowerProjectile", "InitProjectile", "ShotPostfix", yes, no);
                Status = "watching " + string.Join(", ", yes.ToArray()) + (no.Count > 0 ? "; not found: " + string.Join(", ", no.ToArray()) : "");
            }
            catch (Exception e) { Status = "error: " + e.Message; }
            if (log != null) log.LogInfo("Replay things: " + Status + ".");
        }

        public static void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            Roots.Clear();
        }

        private static HarmonyMethod Own(string name)
        {
            return new HarmonyMethod(typeof(ThrowWatch).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));
        }

        // Every overload of its own; one that runs on over later frames
        // (a coroutine) makes nothing inside the call and can't be marked.
        private static void Marked(string type, string method, string after, List<string> yes, List<string> no)
        {
            Type t = GameBridge.FindGameType(type);
            int n = 0;
            if (t != null)
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != method || m.IsAbstract || m.IsGenericMethodDefinition || typeof(System.Collections.IEnumerator).IsAssignableFrom(m.ReturnType)) continue;
                    _harmony.Patch(m, Own("MarkPrefix"), Own(after));
                    n++;
                }
            (n > 0 ? yes : no).Add(method);
        }

        private static void Told(string type, string[] methods, string before, Type[] args, List<string> yes, List<string> no)
        {
            Type t = GameBridge.FindGameType(type);
            if (t != null)
                foreach (string method in methods)
                {
                    MethodInfo m = t.GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, args, null);
                    if (m == null) continue;
                    _harmony.Patch(m, Own(before));
                    yes.Add(type.Substring(type.LastIndexOf('.') + 1) + "." + method);
                    return;
                }
            no.Add(type.Substring(type.LastIndexOf('.') + 1));
        }

        private static void After(string type, string method, string after, List<string> yes, List<string> no)
        {
            Type t = GameBridge.FindGameType(type);
            int n = 0;
            if (t != null)
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != method) continue;
                    _harmony.Patch(m, null, Own(after));
                    n++;
                }
            (n > 0 ? yes : no).Add(type + "." + method);
        }

        // --- the patches: read-only, never throw into the game ---------------------

        /// 0 = no mark: runtime-made objects have negative ids.
        private static void MarkPrefix(ref int __state)
        {
            __state = 0;
            try
            {
                GameObject mark = new GameObject("ForestOverlay_Mark");
                __state = mark.GetInstanceID();
                // Not at once: some of these calls come from a physics message, where that is refused.
                UnityEngine.Object.Destroy(mark);
            }
            catch (Exception e) { Fail(e); }
        }

        private static void ThingsPostfix(int __state) { New(__state, false); }

        private static void PiecesPostfix(int __state) { New(__state, true); }

        private static void New(int mark, bool pieces)
        {
            if (mark >= 0) return;
            try
            {
                SceneManager.GetActiveScene().GetRootGameObjects(Roots);
                int left = MaxNew;
                for (int i = Roots.Count - 1; i >= 0 && left > 0; i--)
                {
                    GameObject g = Roots[i];
                    if (g == null || g.GetInstanceID() >= mark || g.name.StartsWith("ForestOverlay", StringComparison.Ordinal)) continue;
                    if (g.GetComponentInChildren<Rigidbody>(true) == null) continue;   // a splash, a sound
                    left--;
                    if (pieces) BodyWatch.Met(g.transform);
                    else PropWatch.Follow(g.transform);
                }
            }
            catch (Exception e) { Fail(e); }
            Roots.Clear();
        }

        private static void DroppedPrefix(object[] __args)
        {
            try
            {
                GameObject g = __args[0] as GameObject;
                if (g != null) PropWatch.Follow(g.transform);
            }
            catch (Exception e) { Fail(e); }
        }

        /// What the physics moves is the thing (PropWatch.Thrown): a felled tree's log hangs
        /// on its pool, a trap's molotov in its trap. Not one in somebody's hand.
        private static void BodyPrefix(object __instance)
        {
            try
            {
                Component c = __instance as Component;
                Rigidbody body = c != null ? c.GetComponentInParent<Rigidbody>() : null;
                if (body == null || body.GetComponentInParent<Animator>() != null || body.GetComponentInChildren<Animator>() != null) return;
                PropWatch.Follow(PropWatch.Thrown(c));
            }
            catch (Exception e) { Fail(e); }
        }

        /// The multi-thrower's rock or skull rides in a shell; the ammo itself
        /// is what is seen. Its bombs come by their fuse.
        private static void ShotPostfix(object __instance)
        {
            try
            {
                Component c = __instance as Component;
                if (c == null) return;
                Transform[] all = c.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] == c.transform || all[i].name.IndexOf("(Clone)", StringComparison.Ordinal) <= 0) continue;
                    PropWatch.Follow(all[i]);
                    return;
                }
            }
            catch (Exception e) { Fail(e); }
        }

        private static void Fail(Exception e)
        {
            if (!_failed && _log != null) _log.LogWarning("Replay things: one could not be followed (the first): " + e.GetType().Name + ": " + e.Message);
            _failed = true;
        }
    }
}
