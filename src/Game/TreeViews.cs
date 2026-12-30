using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Trees that stand with no model after a load (T-2647).
    //
    // WHY (PC, 2026-12-30): after a new start a state with felled trees was
    // loaded, then one from before the felling. NatureKeeper stood the trees
    // up again, but two or three of the three were not to be seen: their
    // LOD_Trees said `currentLOD` 1 with `isSpawned` off and no
    // `CurrentLodTransform`. The game asks the pool for a model only when the
    // step changes (IL), so such a tree stays unseen.
    //
    // LIKELY, not proved: as a load fells the trees on its list, the game
    // destroys each one's model and then hands it back to its pool, which
    // later gives the destroyed one to the next tree that asks.
    //
    // WHAT: destroyed models are taken out of the trees' pool, and a tree at a
    // step that has a model, with none, is set to "no step" (-1, as the
    // game's own OnDisable leaves it) and refreshed again. For the trees a
    // restore stands up at once; for all trees a little after a load, since a
    // tree that was never felled asks the same pool.
    // ------------------------------------------------------------------
    internal static class TreeViews
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const int MostTries = 8;
        // Seconds after a load. The game fells the listed trees in a frame after the restore's.
        private static readonly float[] Looks = { 0.3f, 1.5f, 4f };

        private static ManualLogSource _log;
        private static Func<object, bool> _spawned, _dontSpawn;
        private static Func<object, int> _step;
        private static FieldInfo _view, _stepField;
        private static MethodInfo _refresh;
        private static FieldInfo _poolsField, _despawned, _prefabPoolsField;
        private static PropertyInfo _poolsProp, _prefabPoolsProp;
        private static Behaviour[] _trees;
        private static float _from;
        private static int _look;
        private static bool _failed, _noPool;

        public static void Install(Type lodBase, ManualLogSource log)
        {
            _log = log;
            _spawned = Bool(lodBase, "isSpawned");
            _dontSpawn = Bool(lodBase, "DontSpawn");
            _stepField = lodBase.GetField("currentLOD", Inst);
            _step = _stepField != null && _stepField.FieldType == typeof(int) ? FastField.Instance<int>(_stepField) : null;
            _view = lodBase.GetField("CurrentLodTransform", Inst);
            _refresh = lodBase.GetMethod("RefreshLODs", Inst, null, Type.EmptyTypes, null);
            Type manager = GameBridge.FindGameType("PathologicalGames.PoolManager");
            Type pool = GameBridge.FindGameType("PathologicalGames.SpawnPool");
            Type prefabPool = GameBridge.FindGameType("PathologicalGames.PrefabPool");
            if (manager != null)
            {
                _poolsField = manager.GetField("Pools", Stat);
                if (_poolsField == null) _poolsProp = manager.GetProperty("Pools", Stat);
            }
            if (pool != null)
            {
                _prefabPoolsProp = pool.GetProperty("prefabPools", Inst);
                if (_prefabPoolsProp == null) _prefabPoolsField = pool.GetField("prefabPools", Inst);
            }
            _despawned = prefabPool != null ? prefabPool.GetField("_despawned", Inst) : null;
            if (!Ready) log.LogWarning("TreeViews: LOD_Base's members not found; a tree that comes back with no model stays unseen.");
        }

        private static Func<object, bool> Bool(Type t, string name)
        {
            FieldInfo f = t.GetField(name, Inst);
            return f != null && f.FieldType == typeof(bool) ? FastField.Instance<bool>(f) : null;
        }

        private static bool Ready { get { return _spawned != null && _dontSpawn != null && _step != null && _view != null && _refresh != null; } }

        /// The world goes: its trees with it.
        public static void Forget() { _trees = null; }

        /// All trees are looked at a little later, after a load.
        public static void LookLater(Behaviour[] trees)
        {
            _trees = trees;
            _from = Time.realtimeSinceStartup;
            _look = 0;
        }

        /// Each frame; does nothing but at the few moments after a load.
        public static void Tick()
        {
            if (_trees == null) return;
            // Another scene load began meanwhile: these are the old world's trees, and there is no pool for a while (T-2800).
            if (GameLoading.OperationRunning) { _trees = null; return; }
            if (Time.realtimeSinceStartup - _from < Looks[_look]) return;
            if (Ready && !_failed) LookNow();
            if (++_look >= Looks.Length) _trees = null;
        }

        private static void LookNow()
        {
            Stopwatch sw = Stopwatch.StartNew();
            int dead = 0, bare = 0, mended = 0;
            try
            {
                dead = Dead();
                for (int i = 0; i < _trees.Length; i++)
                {
                    if (!Bare(_trees[i])) continue;
                    bare++;
                    if (AskAgain(_trees[i])) mended++;
                }
            }
            catch (Exception e) { Fail(e); }
            if (dead > 0 || bare > 0)
                _log.LogInfo("TreeViews: " + dead + " destroyed model(s) taken out of the trees' pool, " + bare + " tree(s) stood with no model, " +
                             mended + " have one now (" + sw.Elapsed.TotalMilliseconds.ToString("0.0") + " ms).");
        }

        // Once: what fails here would fail at every load.
        private static void Fail(Exception e)
        {
            _failed = true;
            if (e is TargetInvocationException && e.InnerException != null) e = e.InnerException;
            _log.LogWarning("TreeViews: looking for trees with no model failed, " + e.GetType().Name + ": " + e.Message);
        }

        /// Does the tree stand where a model belongs, and has none? The two reads that rule out nearly all come first.
        private static bool Bare(Behaviour tree)
        {
            if (ReferenceEquals(tree, null) || !ChoppedTree.StepHasModel(_step(tree)) || _spawned(tree) || _dontSpawn(tree)) return false;
            return tree != null && tree.isActiveAndEnabled && (_view.GetValue(tree) as Transform) == null;
        }

        /// A tree a restore has just stood up: 1 when it had no model and was asked again, and whether it has one now.
        public static int StoodUp(Behaviour tree, out bool shown)
        {
            shown = true;
            if (!Ready || _failed) return 0;
            try
            {
                if (!Bare(tree)) return 0;
                shown = AskAgain(tree);
                return 1;
            }
            catch (Exception e) { Fail(e); return 0; }
        }

        private static bool AskAgain(Behaviour tree)
        {
            for (int n = 0; n < MostTries; n++)
            {
                _stepField.SetValue(tree, -1);
                _refresh.Invoke(tree, null);
                // Still at the "no step" set here: the refresh did not take it, so it has no model either.
                if (_step(tree) != -1 && !Bare(tree)) return true;
            }
            return false;
        }

        /// The pool's own waiting list without the models that are destroyed; how many there were.
        public static int DropDead()
        {
            if (_failed) return 0;
            try { return Dead(); }
            catch (Exception e) { Fail(e); return 0; }
        }

        private static int Dead()
        {
            if (_despawned == null || (_poolsField == null && _poolsProp == null) || (_prefabPoolsField == null && _prefabPoolsProp == null)) return 0;
            object trees = TreePool();
            if (trees == null)
            {
                if (!_noPool) _log.LogWarning("TreeViews: the trees' pool was not found; destroyed models stay in it.");
                _noPool = true;
                return 0;
            }
            object all = _prefabPoolsProp != null ? _prefabPoolsProp.GetValue(trees, null) : _prefabPoolsField.GetValue(trees);
            IDictionary byName = all as IDictionary;
            IEnumerable each = byName != null ? byName.Values : all as IEnumerable;
            if (each == null) return 0;
            int dead = 0;
            foreach (object prefabPool in each)
            {
                IList waiting = prefabPool != null ? _despawned.GetValue(prefabPool) as IList : null;
                for (int i = waiting != null ? waiting.Count - 1 : -1; i >= 0; i--)
                {
                    if ((waiting[i] as UnityEngine.Object) != null) continue;
                    waiting.RemoveAt(i);
                    dead++;
                }
            }
            return dead;
        }

        private static object TreePool()
        {
            object pools = _poolsField != null ? _poolsField.GetValue(null) : _poolsProp.GetValue(null, null);
            IEnumerable each = pools as IEnumerable;
            if (each == null) return null;
            foreach (object e in each)
            {
                Component pool = e as Component;
                if (pool == null && e != null)
                {
                    PropertyInfo v = e.GetType().GetProperty("Value");
                    pool = v != null ? v.GetValue(e, null) as Component : null;
                }
                if (pool != null && pool.name == "Pool_Trees") return pool;
            }
            return null;
        }
    }
}
