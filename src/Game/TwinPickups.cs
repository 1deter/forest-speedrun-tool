using System;
using System.Collections.Generic;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A pickup a restore puts back stands once (T-2263).
    //
    // WHY (live, tester-1, 2026-12-30): a mushroom taken, its place left for
    // 8 s, a RESTART from before the take: two stand there, after a second
    // round three. All are the pool's own objects, given out, none free.
    // PickupKeeper only hides a taken one; the game then puts up another at
    // the same place and forgets the hidden one (that the scene object lets go
    // of it as the player leaves is not read live).
    //
    // WHAT: nothing is decided from who holds what. Only where a second object
    // of the same prefab is seen active at the very place, with the same item
    // to take, the one we put back is hidden again, and its past goes over to
    // the game's own. Looked at as a restore puts one back, and a few of the
    // pool's objects each frame after it, since the game's own can come later.
    // The other way round, one gone at the capture: what the game puts up in its
    // place within 10 s of the load is taken too (T-2266).
    // ------------------------------------------------------------------
    internal static class TwinPickups
    {
        private const float Same = 0.1f;        // m; both stand where the scene object or the zone's seed says
        private const int AFrame = 30;
        public const float GoneFor = 10f;      // s after a restore: later it is the game's own way of putting plants up again
        private const int Most = 256;           // the oldest go: they stand as before then

        private sealed class Back
        {
            public Component Pickup;
            public GameObject Target;
            public Transform Pool;
            public Vector3 Place;
            public float Until = -1f;       // a hidden one that must stay gone: watched until then (game time)
        }

        private struct Standing
        {
            public Transform Root;
            public Vector3 At;
        }

        private static readonly List<Back> Backs = new List<Back>();
        private static readonly Dictionary<Transform, List<Standing>> Pools = new Dictionary<Transform, List<Standing>>();
        private static readonly List<Transform> Turns = new List<Transform>();   // the pools with one put back, each once
        private static Transform _pool;         // the one Tick is in
        private static int _next, _last;
        private static bool _failed;

        /// The pool whose own object this is; null for a scene's thing, or a part of one (a bush's berry).
        private static Transform PoolOf(GameObject target)
        {
            Transform t = target.transform, pool = t.parent;
            return pool != null && pool.parent != null && pool.parent == t.root && t.root.name == PickupMatch.PoolRoot ? pool : null;
        }

        public static void Forget()
        {
            Backs.Clear();
            Pools.Clear();
            Turns.Clear();
            _pool = null;
        }

        /// Before a restore's first Of: what stands is read anew.
        public static void Begin()
        {
            Pools.Clear();
            for (int i = Backs.Count - 1; i >= 0; i--) if (Backs[i].Until >= 0f) Backs.RemoveAt(i);
        }

        /// The game's own at this one's place; null when there is none.
        public static Component Of(Component pickup, GameObject target)
        {
            Transform pool = PoolOf(target);
            if (pool == null) return null;
            List<Standing> all;
            if (!Pools.TryGetValue(pool, out all))
            {
                Pools[pool] = all = new List<Standing>();
                for (int i = 0; i < pool.childCount; i++)
                {
                    Transform c = pool.GetChild(i);
                    if (c.gameObject.activeSelf) all.Add(new Standing { Root = c, At = c.position });
                }
            }
            Vector3 at = target.transform.position;
            for (int i = 0; i < all.Count; i++)
            {
                if ((all[i].At - at).sqrMagnitude > Same * Same) continue;
                Component own = Twin(all[i].Root, pickup, target);
                if (own != null) return own;
            }
            return null;
        }

        /// This one was put back: watched for a second one.
        public static void Shown(Component pickup, GameObject target)
        {
            Transform pool = PoolOf(target);
            if (pool == null) return;
            Vector3 at = target.transform.position;
            List<Standing> all;
            if (Pools.TryGetValue(pool, out all)) all.Add(new Standing { Root = target.transform, At = at });
            Watch(pickup, target, pool, -1f);
        }

        /// This hidden one was gone at the capture: one the game puts up in its place goes too (T-2266).
        public static void Gone(Component pickup, GameObject target, float until)
        {
            Transform pool = PoolOf(target);
            if (pool != null) Watch(pickup, target, pool, until);
        }

        private static void Watch(Component pickup, GameObject target, Transform pool, float until)
        {
            for (int i = Backs.Count - 1; i >= 0; i--) if (ReferenceEquals(Backs[i].Target, target)) Backs.RemoveAt(i);
            if (Backs.Count >= Most) Backs.RemoveAt(0);
            Backs.Add(new Back { Pickup = pickup, Target = target, Pool = pool, Place = target.transform.position, Until = until });
        }

        private static Component Twin(Transform root, Component pickup, GameObject target)
        {
            if (root == null || root == target.transform || !root.gameObject.activeInHierarchy) return null;
            return PickupMatch.SamePrefab(root.name, target.name) ? PickupKeeper.SameItemIn(root.gameObject, pickup) : null;
        }

        // Still what was noted: there where a restore put it back, or hidden for as long as that is watched.
        private static bool Stands(Back b)
        {
            if (b.Pickup == null || b.Target == null || (b.Target.transform.position - b.Place).sqrMagnitude > Same * Same) return false;
            return b.Until < 0f ? b.Target.activeInHierarchy : !b.Target.activeSelf && Time.time <= b.Until;
        }

        /// Each frame; nothing to do while no pool's object stands that a restore put back.
        public static void Tick(ManualLogSource log)
        {
            if (Backs.Count == 0 || _failed) return;
            try { Step(log); }
            catch (Exception e)
            {
                _failed = true;
                log.LogWarning("TwinPickups: looking for pickups that stand twice failed, " + e.GetType().Name + ": " + e.Message);
            }
        }

        private static void Step(ManualLogSource log)
        {
            if (_pool == null || _next >= _pool.childCount)
            {
                // Those taken again, moved or gone with their world are nobody's twin.
                for (int i = Backs.Count - 1; i >= 0; i--)
                {
                    Back b = Backs[i];
                    if (b.Pool == null || !Stands(b)) Backs.RemoveAt(i);
                }
                _next = 0;
                _pool = null;
                if (Backs.Count == 0) return;
                Turns.Clear();
                for (int i = 0; i < Backs.Count; i++) if (!Turns.Contains(Backs[i].Pool)) Turns.Add(Backs[i].Pool);
                if (++_last >= Turns.Count) _last = 0;
                _pool = Turns[_last];
            }
            for (int n = 0; n < AFrame && _next < _pool.childCount; n++, _next++)
            {
                Transform c = _pool.GetChild(_next);
                if (!c.gameObject.activeSelf) continue;
                Vector3 at = c.position;
                for (int i = Backs.Count - 1; i >= 0; i--)
                {
                    Back b = Backs[i];
                    float dx = b.Place.x - at.x;
                    if (dx > Same || dx < -Same || (b.Place - at).sqrMagnitude > Same * Same) continue;
                    if (!Stands(b)) continue;
                    Component own = Twin(c, b.Pickup, b.Target);
                    if (own == null) continue;
                    Backs.RemoveAt(i);
                    if (b.Until >= 0f)
                    {
                        if (PickupKeeper.TakeInstead(b.Pickup, own, b.Until))
                            log.LogInfo("TwinPickups: " + c.name + ", put up anew by the game after a restore, is away again, gone at the capture.");
                        continue;
                    }
                    b.Target.SetActive(false);
                    PickupKeeper.HandOver(b.Pickup, own);
                    log.LogInfo("TwinPickups: " + b.Target.name + " put back by a restore is hidden, the game put up its own (" + c.name + ") at the same place.");
                }
            }
        }
    }
}
