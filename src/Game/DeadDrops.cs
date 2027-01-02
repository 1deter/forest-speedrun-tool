using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What the watcher's own cannibals and birds dropped (T-2840, T-2892):
    // clubs lay in every replay where they had fallen (PC 2026-12-31), a
    // feather fell through one (PC 2027-01-02). They are roots of the
    // scene of their own, no part of a body. Found only while a replay
    // shows, by a look at the scene's roots (none made in play is asked
    // for twice); Game/ReplayAnimals does not draw them. Read-only: which
    // ones is Data/DeadDrop.
    //
    // The run's own are not in its replay: nothing records what a cannibal
    // drops (I-1700).
    // ------------------------------------------------------------------
    public static class DeadDrops
    {
        private static readonly List<GameObject> _roots = new List<GameObject>(1024);
        private static readonly HashSet<int> _asked = new HashSet<int>();
        private static readonly List<Vector3> _taken = new List<Vector3>();
        private static int _mark = SpawnMark.Unknown;
        private static int _count = -1;
        private const int LastRoots = 400;   // new ones come last (Game/ThrowWatch); all of them at an `again`

        /// The world is loaded or a state is back in place: what lies there now is the start's, not the watcher's.
        public static void WorldInPlace()
        {
            try
            {
                GameObject probe = new GameObject("ForestOverlay_Mark");
                _mark = probe.GetInstanceID();
                UnityEngine.Object.Destroy(probe);
            }
            catch (Exception) { _mark = SpawnMark.Unknown; }   // then nothing is left out
        }

        /// A replay of a run begins; `world` is what that run changed (null = not recorded).
        public static void Begin(WorldSet world)
        {
            _asked.Clear();
            _count = -1;
            _taken.Clear();
            for (int i = 0; world != null && i < world.Marks.Count; i++)
                if (world.Marks[i].Kind == WorldMark.Pickup) _taken.Add(world.Marks[i].P);
        }

        /// The ones not told of yet, added to `into`. Asked before every camera: a number is compared
        /// unless the scene has another count of roots than last time (`again`: look anyway, one may
        /// have come as another went).
        public static void New(List<GameObject> into, bool again)
        {
            Scene scene = SceneManager.GetActiveScene();
            int count = scene.rootCount;
            if (count == _count && !again) return;
            _count = count;
            scene.GetRootGameObjects(_roots);
            for (int i = _roots.Count - 1; i >= 0 && (again || i >= _roots.Count - LastRoots); i--)
            {
                GameObject g = _roots[i];
                if (g == null) continue;
                int id = g.GetInstanceID();
                if (!SpawnMark.IsAfter(id, _mark) || !_asked.Add(id)) continue;   // no name is asked for twice
                if (DeadDrop.LeaveOut(g.name, id, _mark, g.transform.position, _taken)) into.Add(g);
            }
            _roots.Clear();
        }
    }
}
