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
    // WHAT A BROKEN BUILDING LETS FALL (T-2607): a weapon on a rack is a loose
    // pickup once the rack is broken (live, round38-missing-things.md); which call
    // makes it, and when, is not known. So for a moment after a break the
    // scene's newest roots are looked through for new pickups near it, at most
    // ten times a second and only when the number of roots has changed; each
    // new root is asked once.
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

        private const float BreakFor = 4f;        // game seconds; the emptied building is destroyed a second after the break, a foundation lets go for about two (IL)
        private const float BreakReach = 15f;
        private const int LastRoots = 400;        // a cabin's logs are roots of their own as they fly
        private const int MaxBreaks = 8;
        private static readonly List<Vector3> Breaks = new List<Vector3>();
        private static int _breakMark, _breakRoots;
        private static float _breakUntil, _breakNext;
        private static int _fell;                 // since the first of these breaks
        private static long _slowest;             // ticks of the slowest look
        private static readonly HashSet<int> Asked = new HashSet<int>();
        private static Type _pickUp;
        private static bool _warm, _warming;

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
                Marked("slingShotController", "fireProjectile", "ThingsPostfix", yes, no);   // its stone never goes by the bag (IL, PC 2027-01-01)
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
                _pickUp = GameBridge.FindGameType("TheForest.Items.World.PickUp");
                if (_pickUp != null)
                {
                    Broken("BuildingHealth", "Collapse", yes, no);
                    Broken("BuildingHealthChunk", "CollapseReal", yes, no);
                    Broken("FoundationHealth", "Collapse", yes, no);
                }
                else no.Add("PickUp");
                After("TheForest.Items.World.MultiThrowerProjectile", "InitProjectile", "ShotPostfix", yes, no);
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
            Breaks.Clear();
        }

        private static HarmonyMethod Own(string name)
        {
            return new HarmonyMethod(typeof(ThrowWatch).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));
        }

        // Every overload of its own; one that runs on over later frames
        // (a coroutine) makes nothing inside the call and can't be marked.
        private static void Marked(string type, string method, string after, List<string> yes, List<string> no)
        {
            Type t = PartTable.FindType(type);   // the namespace of some is not in the notes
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

        // Every overload, a coroutine too: only that it is called counts.
        private static void Broken(string type, string method, List<string> yes, List<string> no)
        {
            Type t = PartTable.FindType(type);   // they have a namespace
            int n = 0;
            if (t != null)
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != method || m.IsAbstract || m.IsGenericMethodDefinition) continue;
                    _harmony.Patch(m, Own("BrokePrefix"));
                    n++;
                }
            (n > 0 ? yes : no).Add(type + "." + method);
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
            (n > 0 ? yes : no).Add(type.Substring(type.LastIndexOf('.') + 1) + "." + method);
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
                    if (pieces) BodyWatch.MetPiece(g.transform);
                    else PropWatch.Follow(g.transform);
                }
            }
            catch (Exception e) { Fail(e); }
            Roots.Clear();
        }

        private static void BrokePrefix(object __instance)
        {
            if (!PropWatch.Recording) return;
            try
            {
                Component c = __instance as Component;
                if (c != null) Broke(c.transform.position);
            }
            catch (Exception e) { Fail(e); }
        }

        private static void Broke(Vector3 p)
        {
            if (Breaks.Count == 0)
            {
                GameObject mark = new GameObject("ForestOverlay_Mark");
                _breakMark = mark.GetInstanceID();
                UnityEngine.Object.Destroy(mark);
                _breakRoots = -1;
                _breakNext = 0f;
                _fell = 0;
                _slowest = 0;
                Asked.Clear();
            }
            _breakUntil = Time.time + BreakFor;
            for (int i = 0; i < Breaks.Count; i++) if ((Breaks[i] - p).sqrMagnitude < 1f) return;
            if (Breaks.Count < MaxBreaks) Breaks.Add(p);
        }

        /// Each frame while no run goes: what the first break of a game start would have to do for the
        /// first time is done now, once (T-2610: 0.6 to 0.83 ms in the run then, 0.1 at every later one).
        public static void Prepare(PlayerRef player)
        {
            if (_warm || _harmony == null || _pickUp == null || PropWatch.Recording || player == null || !player.Found || PlayerRef.AtTitleScreen) return;
            _warm = true;
            GameObject thing = null;
            try
            {
                float began = Time.realtimeSinceStartup;
                _warming = true;
                SceneWatch.Compile(new[] { typeof(ThrowWatch) });
                Vector3 here = player.Transform.position;
                Broke(here);
                thing = new GameObject("Warm(Clone)");   // gone before this frame is drawn
                thing.transform.position = here;
                thing.AddComponent<Rigidbody>().isKinematic = true;
                GameObject seen = new GameObject("a");
                seen.transform.parent = thing.transform;
                seen.AddComponent<MeshRenderer>();
                Look();                                  // among the scene's own roots
                thing.GetComponentInChildren<Animator>(true);   // Fell asks it only of a pickup
                PropWatch.Warm(thing);
                _breakUntil = -1f;
                Look();                                  // the last one, without its line
                if (_log != null) _log.LogInfo("Replay things: ready for a run in " + ((Time.realtimeSinceStartup - began) * 1000f).ToString("0.0") + " ms.");
            }
            catch (Exception e)
            {
                if (_log != null) _log.LogWarning("Replay things: getting ready failed, " + e.GetType().Name + ": " + e.Message);
            }
            _warming = false;
            Breaks.Clear();
            Roots.Clear();
            if (thing != null) UnityEngine.Object.DestroyImmediate(thing);
        }

        /// Another run: nothing is looked for any more.
        public static void Reset() { Breaks.Clear(); }

        /// At every reading of a run, before the things' places are read.
        public static void Look()
        {
            if (Breaks.Count == 0) return;
            try
            {
                bool last = Time.time > _breakUntil;
                if (!last && Time.time < _breakNext) return;
                _breakNext = Time.time + 0.1f;
                long began = System.Diagnostics.Stopwatch.GetTimestamp();
                Scene scene = SceneManager.GetActiveScene();
                int count = scene.rootCount;
                if (count != _breakRoots || last)
                {
                    _breakRoots = count;
                    scene.GetRootGameObjects(Roots);
                    for (int i = Roots.Count - 1; i >= 0 && i >= Roots.Count - LastRoots; i--)
                    {
                        GameObject g = Roots[i];
                        int id = g != null ? g.GetInstanceID() : 0;
                        if (id >= _breakMark || !g.activeInHierarchy || !Asked.Add(id)) continue;
                        if (!NearBreak(g.transform.position) || !Fell(g) || PropWatch.Follows(g)) continue;
                        PropWatch.Follow(g.transform);
                        if (PropWatch.Follows(g)) _fell++;   // not a bomb, a body, nor one too many
                    }
                    Roots.Clear();
                }
                long took = System.Diagnostics.Stopwatch.GetTimestamp() - began;
                if (took > _slowest) _slowest = took;
                if (!last) return;
                string ms = (_slowest * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                if (_log != null && !_warming)
                    _log.LogInfo("Replay things: " + Breaks.Count + " building(s) broke, " + _fell + " loose thing(s) fell from them; looking for them took " + ms + " ms at the most in a frame.");
                Breaks.Clear();
            }
            catch (Exception e)
            {
                Fail(e);
                Roots.Clear();
                Breaks.Clear();
            }
        }

        private static bool NearBreak(Vector3 p)
        {
            for (int i = 0; i < Breaks.Count; i++) if ((Breaks[i] - p).sqrMagnitude <= BreakReach * BreakReach) return true;
            return false;
        }

        // A loose item made from a prefab (a building's own pieces fly too: PartWatch has those); an animal or a body can carry a pickup too, and moves by its Animator. A building has the recorder of its own (SceneWatch).
        private static bool Fell(GameObject g)
        {
            string name = g.name;
            if (!name.EndsWith("(Clone)", StringComparison.Ordinal) || name.StartsWith("ForestOverlay", StringComparison.Ordinal) || SceneWatch.IsBuilding(name)) return false;
            return g.GetComponentInChildren(_pickUp, true) != null && g.GetComponentInChildren<Animator>(true) == null;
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
                Transform thing = PropWatch.Thrown(c);
                if (!PropWatch.Within(thing)) PropWatch.Follow(thing);   // a multi-thrower's is told of by its shot
            }
            catch (Exception e) { Fail(e); }
        }

        /// The multi-thrower's rock, skull or molotov rides in a shell; the ammo itself
        /// is what is seen: `__args[1]` when the shot was given one, else made in the call. Its bombs come by their fuse.
        private static void ShotPostfix(object __instance, object[] __args)
        {
            try
            {
                Component c = __instance as Component;
                if (c == null) return;
                Transform given = __args != null && __args.Length > 1 ? __args[1] as Transform : null;
                if (given != null && given != c.transform && given.IsChildOf(c.transform)) { PropWatch.Follow(given); return; }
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
