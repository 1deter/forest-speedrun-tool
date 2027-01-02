using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Flames on a cannibal or an animal, for the replay's actors: whether a
    // live body burns (the recorder) and the same flame on its copy.
    //
    // WHY (game-notes *A creature's burn length*; IL notes
    // tasks/notes/pc-2026-12-22-il/enemies.md *Flames*; live T-0424):
    // `EnemyHealth.Fire[]` and `animalHealth.Fire` (`AnimalFireGo`) are only
    // markers under a bone. Switched on, a marker's `spawnParticleController`
    // instantiates its `go` (live: `EnemyFireBody`, `EnemyCreepyFireBody`,
    // `AnimalFire1`) with no parent, kept in `spawnedPrefab`; a script on the
    // flame follows the marker. On a cannibal the flame outlives `onFire` by
    // about 7 s, on an animal it goes with the marker, and the flame is
    // visibly out (no particles) seconds before its object goes. So
    // "burning" for a replay is "a marker's spawnedPrefab still has
    // particles" (Burning below), and a copy (PC 2026-12-24:
    // burning cannibals had no flames in the replay) gets an instance of the
    // same `go` at its own marker's place.
    //
    // This file is the recorder's half (the run file). The copy's flames are
    // Game/ActorFlames (the practice file).
    // ------------------------------------------------------------------
    public static class ActorFire
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static bool _bound;
        private static Type _enemyHealth, _animalHealth, _spawner;
        private static FieldInfo _enemyFires, _animalFire;
        public static FieldInfo Prefab;
        private static Func<object, object> _spawned;
        private static bool _said;
        public static readonly List<Component> Found = new List<Component>();
        /// The game's flame objects on bodies the recorder saw burning: at a death the game
        /// hangs the same objects on the dead body, where Game/BodyWatch finds them (T-2271).
        public static readonly List<GameObject> Live = new List<GameObject>();
        /// Whose body each of them burns on, in the same order.
        public static readonly List<GameObject> LiveOn = new List<GameObject>();
        private const int MaxLive = 128;   // 16 followed cannibals with 8 markers each

        /// A body burns: its flames are remembered. At each reading of a burning body
        /// (a field read and a look through at most 128 a marker, no allocation).
        public static void Note(Component[] spawners, GameObject body)
        {
            try
            {
                for (int i = 0; i < spawners.Length; i++)
                {
                    if (spawners[i] == null) continue;
                    object v = _spawned(spawners[i]);
                    GameObject g = v as GameObject;
                    Component c = v as Component;
                    if (g == null && c != null) g = c.gameObject;
                    // One with a parent has moved to a dead body already (the marker still names it):
                    // it is that body's, not to be found a second time.
                    if (g == null || g.transform.parent != null || Live.Contains(g)) continue;
                    if (Live.Count >= MaxLive) Forget(0);
                    Live.Add(g);
                    LiveOn.Add(body);
                }
            }
            catch (Exception) { }
        }

        public static void Forget(int i)
        {
            Live.RemoveAt(i);
            LiveOn.RemoveAt(i);
        }

        public static bool Bind()
        {
            if (_bound) return _spawner != null;
            _bound = true;
            try
            {
                _enemyHealth = GameBridge.FindGameType("EnemyHealth");
                _animalHealth = GameBridge.FindGameType("animalHealth");
                _spawner = GameBridge.FindGameType("spawnParticleController");
                if (_enemyHealth != null) _enemyFires = _enemyHealth.GetField("Fire", Inst);
                if (_animalHealth != null) _animalFire = _animalHealth.GetField("Fire", Inst);
                if (_spawner != null)
                {
                    Prefab = _spawner.GetField("go", Inst);
                    FieldInfo sp = _spawner.GetField("spawnedPrefab", Inst);
                    if (sp != null) _spawned = FastField.Instance<object>(sp);
                }
                if (Prefab == null || _spawned == null) _spawner = null;
            }
            catch (Exception) { _spawner = null; }
            return _spawner != null;
        }

        /// How it bound, for the log (once a session).
        private static void Say(ManualLogSource log)
        {
            if (_said || log == null) return;
            _said = true;
            log.LogInfo("Replay actors: reading fire - cannibals:" + (_spawner != null && _enemyFires != null) +
                        " animals:" + (_spawner != null && _animalFire != null) + ".");
        }

        // The fire markers' objects of a body (live or a copy before its strip).
        public static void MarkersOf(GameObject body, List<Component> into)
        {
            into.Clear();
            if (_enemyHealth != null && _enemyFires != null)
            {
                Component h = body.GetComponentInChildren(_enemyHealth);
                if (h == null) h = FirstInactive(body, _enemyHealth);
                Array fires = h != null ? _enemyFires.GetValue(h) as Array : null;
                if (fires != null)
                    for (int i = 0; i < fires.Length; i++) Add(fires.GetValue(i) as GameObject, into);
            }
            if (into.Count == 0 && _animalHealth != null && _animalFire != null)
            {
                Component h = body.GetComponentInChildren(_animalHealth);
                if (h == null) h = FirstInactive(body, _animalHealth);
                if (h != null) Add(_animalFire.GetValue(h) as GameObject, into);
            }
        }

        private static Component FirstInactive(GameObject body, Type t)
        {
            Component[] all = body.GetComponentsInChildren(t, true);
            return all.Length > 0 ? all[0] : null;
        }

        private static void Add(GameObject marker, List<Component> into)
        {
            if (marker == null) return;
            Component s = marker.GetComponent(_spawner);
            if (s != null) into.Add(s);
        }

        /// The game's live flame object at one fire marker, null while there is none
        /// (one field read, no allocation).
        public static GameObject FlameOf(Component spawner)
        {
            try { return _spawned != null && spawner != null ? _spawned(spawner) as GameObject : null; }
            catch (Exception) { return null; }
        }

        /// A live body's fire spawners, read once when the recorder takes it; null = none.
        public static Component[] Spawners(GameObject body, ManualLogSource log)
        {
            try
            {
                bool ok = Bind();
                Say(log);
                if (!ok || body == null) return null;
                MarkersOf(body, Found);
                return Found.Count > 0 ? Found.ToArray() : null;
            }
            catch (Exception) { return null; }
        }

        /// A flame of the game's at one of them still shows. Not "the flame object exists":
        /// it stops making particles when the burn ends and they fade in about 3.4 s, while the
        /// object lives on for 7 s and more (PC 2026-12-24, I-1200: a singed cannibal's flames
        /// were out at 17.4 s in the run and at 20.6 s in the replay). `seen` and `spent`, one
        /// entry a marker, are the caller's: the flame that had particles, the one that ran out.
        /// A few field reads and one component look-up a marker, no allocation.
        public static bool Burning(Component[] spawners, GameObject[] seen, GameObject[] spent)
        {
            bool any = false;
            try
            {
                for (int i = 0; i < spawners.Length; i++)
                {
                    if (spawners[i] == null) continue;
                    object v = _spawned(spawners[i]);
                    GameObject g = v as GameObject;
                    Component c = v as Component;
                    if (g == null && c != null) g = c.gameObject;
                    if (g == null || spent[i] == g) continue;
                    ParticleSystem ps = g.GetComponent<ParticleSystem>();
                    if (ps == null || ps.particleCount > 0) { seen[i] = g; any = true; }
                    else if (seen[i] == g) spent[i] = g;   // it had particles and has none now: out
                    else any = true;                       // just made, none yet
                }
            }
            catch (Exception) { }
            return any;
        }
    }
}
