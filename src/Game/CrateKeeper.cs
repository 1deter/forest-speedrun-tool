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
    // The world's crates after a Quick load (T-2631).
    //
    // WHY (PC, 2026-12-27): a crate broken since the capture stayed broken. It
    // is a scene object with the same script as a stalagmite (BreakCrate):
    // ExplosionReal puts the prefab `Broken` in its place and destroys it (IL).
    // The save does not hold it, and BreakableKeeper is for the pool's
    // stalagmites alone. A Full load should have them whole (not tried yet).
    //
    // WHAT: as Game/PanelKeeper does for panels. Just before a crate breaks, a
    // copy of it is laid by under an inactive holder, where nothing of it
    // wakes. A Quick load of a capture made before the break puts the copy in
    // the crate's place and removes what the break left. One made
    // while it was broken leaves it so, and breaks one put back since, unless
    // its cave has gone and come back meanwhile: the scene brings a whole one.
    //
    // A crate hit without breaking holds less than it did: what its script's own
    // numbers were before the first hit is noted, and the copy gets them.
    //
    // HEADS ON STAKES (T-2173, IL): CutEffigy.CutDown switches the child `Loot`
    // on, lets it go to the scene's root and destroys the rest; one hit is
    // enough. Kept the same way. Its loot is laid by with a restore, not
    // destroyed, and each break's own: a capture made after one of them gets
    // that one's back where it lay (LayLoot, before the pickups are put back,
    // as those taken from it are hidden one by one).
    // One with "(Clone)" in its name was made in play (cannibals put some up):
    // no scene's object, so it is left alone.
    // ------------------------------------------------------------------
    public sealed class CrateKeeper
    {
        private const float LeftNear = 0.5f;   // what a break leaves comes where the crate stood

        private sealed class Kept
        {
            public GameObject Spare;
            public Transform Parent;
            public bool HadParent;             // and it is gone: its scene unloaded
            public Vector3 P, S, At;
            public Quaternion Q;
            public Type Script;
            public string Left;                // the name of what the break left
            public Loot Loot;                  // of a head on a stake; null for a crate
            public int Broke;                  // PickupKeeper.Now()
            public TakenSpans Gone;            // its earlier breaks that a restore undid
            public object[] Unhurt;            // Numbers before the first hit; null = none seen
        }

        private sealed class Back
        {
            public Component Crate;
            public TakenSpans Gone;
            public Loot Loot;
        }

        /// What each break of one head on a stake let go.
        private sealed class Loot
        {
            public readonly List<GameObject> Of = new List<GameObject>();
            public readonly BreakSpans When = new BreakSpans();
        }

        private static readonly List<Kept> Broken = new List<Kept>();
        private static readonly Dictionary<int, Back> Backs = new Dictionary<int, Back>();
        private static readonly HashSet<int> Copied = new HashSet<int>();   // broken twice before it is gone: one copy
        private static readonly Dictionary<int, object[]> Hurt = new Dictionary<int, object[]>();   // crate -> its numbers before the first hit
        private static readonly List<FieldInfo> Numbers = new List<FieldInfo>();
        private static ManualLogSource _log;
        private static GameObject _holder;
        private static FieldInfo _left, _loot;
        private static int _captured = -1;     // the newest capture's mark
        private Harmony _harmony;

        public void Install(string harmonyId, ManualLogSource log)
        {
            _log = log;
            Type crate = GameBridge.FindGameType("BreakCrate");
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            _left = crate != null ? crate.GetField("Broken", inst) : null;
            MethodInfo breaks = crate != null ? crate.GetMethod("ExplosionReal", inst, null, Type.EmptyTypes, null) : null;
            if (breaks == null || _left == null) { log.LogWarning("CrateKeeper: BreakCrate's members not found; a broken crate stays broken after a Quick load."); return; }
            try
            {
                _harmony = new Harmony(harmonyId + ".crates");
                _harmony.Patch(breaks, new HarmonyMethod(typeof(CrateKeeper).GetMethod("Breaks", BindingFlags.Static | BindingFlags.NonPublic)));
                Numbers.Clear();
                FieldInfo[] fields = crate.GetFields(inst | BindingFlags.DeclaredOnly);
                for (int i = 0; i < fields.Length; i++)
                    if (fields[i].FieldType == typeof(int) || fields[i].FieldType == typeof(float)) Numbers.Add(fields[i]);
                MethodInfo[] all = crate.GetMethods(inst | BindingFlags.DeclaredOnly);
                for (int i = 0; i < all.Length; i++)
                    if (all[i].Name == "Hit") _harmony.Patch(all[i], new HarmonyMethod(typeof(CrateKeeper).GetMethod("Hits", BindingFlags.Static | BindingFlags.NonPublic)));
            }
            catch (Exception e) { log.LogWarning("CrateKeeper: a broken crate stays broken after a Quick load, " + e.GetType().Name + ": " + e.Message); }

            Type stake = GameBridge.FindGameType("CutEffigy");
            _loot = stake != null ? stake.GetField("Loot", inst) : null;
            MethodInfo falls = stake != null ? stake.GetMethod("CutDown", inst, null, Type.EmptyTypes, null) : null;
            if (_harmony == null || falls == null || _loot == null) { log.LogWarning("CrateKeeper: CutEffigy's members not found; a broken head on a stake stays broken after a Quick load."); return; }
            try { _harmony.Patch(falls, new HarmonyMethod(typeof(CrateKeeper).GetMethod("Falls", BindingFlags.Static | BindingFlags.NonPublic))); }
            catch (Exception e) { log.LogWarning("CrateKeeper: a broken head on a stake stays broken after a Quick load, " + e.GetType().Name + ": " + e.Message); }
        }

        public void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
            Broken.Clear();
            Forget();
        }

        /// A load: the world's crates are new ones, and the copies went with the old world.
        public void Forget()
        {
            Backs.Clear();
            Copied.Clear();
            Hurt.Clear();
            for (int i = Broken.Count - 1; i >= 0; i--) if (Broken[i].Spare == null) Broken.RemoveAt(i);
        }

        // Before the game's break. Never throws into the game.
        private static void Breaks(object __instance)
        {
            if (!PickupKeeper.Armed) return;
            try
            {
                Component c = __instance as Component;
                if (c == null || c.transform.root.name == "Pooling") return;   // a stalagmite: BreakableKeeper
                Keep(c, null);
            }
            catch (Exception e) { _log.LogWarning("CrateKeeper: a crate that broke was not kept, " + e.GetType().Name + ": " + e.Message); }
        }

        // Before the game breaks a head on a stake. Never throws into the game.
        private static void Falls(object __instance)
        {
            if (!PickupKeeper.Armed) return;
            try
            {
                Component c = __instance as Component;
                if (c == null || c.transform.root.name == "Pooling" || c.name.Contains("(Clone)")) return;
                GameObject loot = _loot.GetValue(c) as GameObject;
                // Without a loot of its own the game leaves it standing, and a copy would share another's.
                if (loot == null || loot == c.gameObject || !loot.transform.IsChildOf(c.transform)) return;
                Back back;
                Loot all = Backs.TryGetValue(c.GetInstanceID(), out back) ? back.Loot : new Loot();
                Kept k = Keep(c, all);
                if (k == null) return;
                all.Of.Add(loot);
                all.When.Broke(k.Broke);
            }
            catch (Exception e) { _log.LogWarning("CrateKeeper: a head on a stake that broke was not kept, " + e.GetType().Name + ": " + e.Message); }
        }

        /// A capture was made, with this mark.
        public void Captured(int mark)
        {
            if (mark > _captured) _captured = mark;
        }

        /// Of a capture being put back, before its pickups are: of each head on a stake the loot that lay there
        /// at it is there, every other break's is laid by.
        public void LayLoot(int mark)
        {
            for (int i = 0; i < Broken.Count; i++) Lay(Broken[i].Loot, mark);
            foreach (Back b in Backs.Values) Lay(b.Loot, mark);
        }

        private static void Lay(Loot loot, int mark)
        {
            if (loot == null) return;
            int at = loot.When.At(mark);
            GameObject there = at >= 0 ? loot.Of[at] : null;
            for (int i = 0; i < loot.Of.Count; i++)
                if (loot.Of[i] != null && loot.Of[i] != there && loot.Of[i].activeSelf) loot.Of[i].SetActive(false);
            if (there != null && !there.activeSelf) there.SetActive(true);
        }

        // Before the game counts a hit. Never throws into the game.
        private static void Hits(object __instance)
        {
            if (!PickupKeeper.Armed) return;
            try
            {
                Component c = __instance as Component;
                if (c == null || Hurt.ContainsKey(c.GetInstanceID()) || c.transform.root.name == "Pooling") return;
                object[] now = new object[Numbers.Count];
                for (int i = 0; i < now.Length; i++) now[i] = Numbers[i].GetValue(c);
                Hurt[c.GetInstanceID()] = now;
            }
            catch (Exception e) { _log.LogWarning("CrateKeeper: a crate that was hit was not read, " + e.GetType().Name + ": " + e.Message); }
        }

        private static Kept Keep(Component crate, Loot loot)
        {
            if (!Copied.Add(crate.GetInstanceID())) return null;
            if (_holder == null)
            {
                _holder = new GameObject("ForestOverlay_CrateSpares");
                _holder.SetActive(false);
            }
            Transform t = crate.transform;
            GameObject left = _left.DeclaringType.IsInstanceOfType(crate) ? _left.GetValue(crate) as GameObject : null;
            Kept k = new Kept();
            k.Spare = UnityEngine.Object.Instantiate(crate.gameObject, _holder.transform) as GameObject;
            if (k.Spare == null) return null;
            k.Spare.name = crate.gameObject.name;
            k.Script = crate.GetType();
            k.Loot = loot;
            k.Parent = t.parent;
            k.HadParent = t.parent != null;
            k.P = t.localPosition;
            k.Q = t.localRotation;
            k.S = t.localScale;
            k.At = t.position;
            k.Left = left != null ? left.name + "(Clone)" : null;
            k.Broke = PickupKeeper.Now();
            if (Hurt.TryGetValue(crate.GetInstanceID(), out k.Unhurt)) Hurt.Remove(crate.GetInstanceID());
            Back back;
            if (Backs.TryGetValue(crate.GetInstanceID(), out back))
            {
                k.Gone = back.Gone;
                Backs.Remove(crate.GetInstanceID());
            }
            Broken.Add(k);
            return k;
        }

        /// After a Quick load. A note for its line, "" when there was nothing to do.
        public string Restore()
        {
            if (_harmony == null || Broken.Count + Backs.Count == 0) return "";
            int mark = PickupKeeper.RestoredMark, whole = 0, again = 0, dropped = 0;

            List<int> ids = new List<int>(Backs.Keys);
            for (int i = 0; i < ids.Count; i++)
            {
                Back b = Backs[ids[i]];
                if (b.Crate == null) { Backs.Remove(ids[i]); continue; }
                if (!b.Gone.Covers(mark)) continue;
                Kept k = Keep(b.Crate, b.Loot);
                if (k == null) continue;
                if (k.Loot != null) k.Loot.When.BrokenAgain(mark, k.Broke);
                UnityEngine.Object.Destroy(b.Crate.gameObject);   // without the pieces: they are long gone
                again++;
            }

            List<GameObject> roots = null;
            for (int i = Broken.Count - 1; i >= 0; i--)
            {
                Kept k = Broken[i];
                if (k.Spare == null) { Broken.RemoveAt(i); continue; }
                if (k.HadParent && k.Parent == null)
                {
                    // Its scene went; when that is back, its own crate stands there.
                    UnityEngine.Object.Destroy(k.Spare);
                    Broken.RemoveAt(i);
                    dropped++;
                    continue;
                }
                if (!CrateRule.WholeAt(mark, k.Broke, k.Gone))
                {
                    if (k.Loot != null) k.Loot.When.BrokenAgain(mark, PickupKeeper.Now());
                    continue;
                }
                if (k.Left != null)
                {
                    if (roots == null) roots = new List<GameObject>(SceneManager.GetActiveScene().GetRootGameObjects());
                    for (int r = 0; r < roots.Count; r++)
                        if (roots[r] != null && roots[r].name == k.Left && (roots[r].transform.position - k.At).sqrMagnitude < LeftNear * LeftNear) UnityEngine.Object.Destroy(roots[r]);
                }
                Transform t = k.Spare.transform;
                t.SetParent(k.Parent, false);
                t.localPosition = k.P;
                t.localRotation = k.Q;
                t.localScale = k.S;
                Component crate = k.Spare.GetComponent(k.Script);
                if (crate != null)
                {
                    for (int n = 0; k.Unhurt != null && n < k.Unhurt.Length; n++) Numbers[n].SetValue(crate, k.Unhurt[n]);
                    Back b = new Back();
                    b.Crate = crate;
                    b.Loot = k.Loot;
                    b.Gone = k.Gone ?? new TakenSpans();
                    int now = PickupKeeper.Now();
                    b.Gone.Add(k.Broke, now);
                    int unasked = b.Loot != null ? b.Loot.When.Whole(now, _captured) : -1;
                    if (unasked >= 0) UnityEngine.Object.Destroy(b.Loot.Of[unasked]);
                    Backs[crate.GetInstanceID()] = b;
                }
                Broken.RemoveAt(i);
                whole++;
            }
            if (whole + again + dropped == 0) return "";
            return "crates and heads on stakes: " + whole + " put back whole, " + again + " broken again, " + dropped + " spare cop" + (dropped == 1 ? "y" : "ies") + " dropped";
        }
    }
}
