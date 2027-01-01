using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The sticks and rocks around trees after a restore (fix list 3:
    // "pickups move" - the "not at capture" lines listed Stick / Rock).
    //
    // WHY (bridge + IL, 2026-09-25; game-notes *Greebles*): a greeble zone
    // on a pooled tree (`Pooling/Pool_Trees/...(Clone)00N/Greeb`) keeps its
    // own GZData on the pool object: the seed fixed by the first tree that
    // object served, and its taken flags. Which pool object serves a tree
    // changes whenever the player leaves and comes back, so a restore
    // after a trip showed other sticks around the same tree (three layouts
    // in three visits, the captured sticks inactive). Vanilla behaviour -
    // a restore only makes it visible.
    //
    // WHAT (author, 2026-09-25: restore-only; normal play untouched):
    // capture writes each live pooled zone's place, seed and state bytes
    // (`greebles`). A restore puts them back on the zone standing there:
    // at once for a live zone (despawn, set, spawn), and for one that
    // spawns later - walking up, or during a Full load - from a prefix on
    // GreebleZone.Spawn. Each record acts once; after that the zone is the
    // game's again (walk off and back and it re-rolls, as in vanilla).
    // Zones in GreebleZonesManager are in the save already and left alone.
    //
    // A REPLAY is such a trip too (T-1226, Game/FarViews): the watcher's
    // trees go to the pool while the game looks from the runner. Lend reads
    // the zones that stand (each again as the game first hides it, which is
    // when what was taken from it is written down) and puts the waiting
    // records aside, so no tree by the runner uses them up; Return gives
    // both back the way a restore does.
    // ------------------------------------------------------------------
    public sealed class GreebleKeeper
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static ManualLogSource _log;
        private static Type _zone;
        private static PropertyInfo _data;
        private static FieldInfo _seed, _states, _instanceData;
        private static MethodInfo _despawn, _spawn;

        // Records not yet given back, and how many acted late (in Spawn).
        private static readonly List<GreebleRecord> Pending = new List<GreebleRecord>();
        private static int _late;
        private static bool _applying;

        private Harmony _harmony;

        public string Status { get; private set; }

        public GreebleKeeper(ManualLogSource log)
        {
            _log = log;
            Status = "not installed";
        }

        public void Install(string harmonyId)
        {
            _zone = GameBridge.FindGameType("GreebleZone");
            _data = _zone != null ? _zone.GetProperty("Data", Inst) : null;
            Type gz = _data != null ? _data.PropertyType : null;
            _seed = gz != null ? gz.GetField("_seed", Inst) : null;
            _states = gz != null ? gz.GetField("_instancesState", Inst) : null;
            _instanceData = _zone != null ? _zone.GetField("InstanceData", Inst) : null;
            _despawn = _zone != null ? _zone.GetMethod("Despawn", Inst, null, Type.EmptyTypes, null) : null;
            _spawn = _zone != null ? _zone.GetMethod("Spawn", Inst, null, Type.EmptyTypes, null) : null;
            if (_seed == null || _states == null || _instanceData == null || _despawn == null || _spawn == null)
            {
                Status = "GreebleZone members not found";
                _log.LogWarning("GreebleKeeper: " + Status);
                return;
            }

            try
            {
                _harmony = new Harmony(harmonyId + ".greebles");
                _harmony.Patch(_spawn, new HarmonyMethod(typeof(GreebleKeeper).GetMethod("SpawnPrefix", BindingFlags.Static | BindingFlags.NonPublic)));
                Status = "hooked";
            }
            catch (Exception ex)
            {
                Status = "Harmony: " + ex.Message;
            }
            _log.LogInfo("GreebleKeeper: " + Status + ".");
        }

        public void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            Clear();
        }

        /// Nothing waits once the game is left.
        public void Clear()
        {
            Pending.Clear();
            _lent = null;
        }

        /// The live pooled zones as GreebleRecord entries; null when the
        /// type is missing (the file then has no line, as an old one).
        public List<string> Capture()
        {
            if (_zone == null || _seed == null) return null;
            List<string> list = new List<string>();
            UnityEngine.Object[] zones = WakeNotes.All(_zone);
            for (int i = 0; i < zones.Length; i++)
            {
                Component z = zones[i] as Component;
                if (!Pooled(z)) continue;
                object data = _data.GetValue(z, null);
                if (data == null) continue;
                int seed = (int)_seed.GetValue(data);
                if (seed == -1) continue;   // never spawned: nothing drawn yet
                byte[] states = _states.GetValue(data) as byte[];
                Vector3 p = z.transform.position;
                GreebleRecord r = new GreebleRecord();
                r.X = p.x; r.Y = p.y; r.Z = p.z;
                r.Seed = seed;
                r.States = states != null ? (byte[])states.Clone() : new byte[0];
                list.Add(r.Format());
            }
            return list;
        }

        /// Arms the file's records and gives them back to the live zones
        /// now (`live` false before a Full load: nothing live to keep).
        /// Returns a note for the restore line, "" when the file has none.
        public string Restore(List<string> entries, bool live)
        {
            Pending.Clear();
            _late = 0;
            if (entries == null || _zone == null) return "";
            int bad;
            Pending.AddRange(GreebleRecord.ParseAll(entries, out bad));
            if (!live) return "";

            int matched, set = GiveLive(out matched);
            return "greebles: " + set + " tree zone(s) re-drawn as captured, " + matched + " already matched, " +
                   Pending.Count + " waiting to spawn" + (bad > 0 ? ", " + bad + " unreadable" : "");
        }

        // The waiting records that have their zone standing act now.
        private static int GiveLive(out int matched)
        {
            int set = 0;
            matched = 0;
            UnityEngine.Object[] zones = WakeNotes.All(_zone);
            for (int i = 0; i < zones.Length; i++)
            {
                Component z = zones[i] as Component;
                if (!Pooled(z)) continue;
                GreebleRecord r = Take(z.transform.position);
                if (r == null) continue;
                try
                {
                    if (Apply(z, r, true)) set++;
                    else matched++;
                }
                catch (Exception ex) { _log.LogWarning("GreebleKeeper: zone at " + z.transform.position + " failed: " + ex.Message); }
            }
            return set;
        }

        // --- a replay ------------------------------------------------------------------

        private sealed class LentZone
        {
            public readonly GreebleRecord Record = new GreebleRecord();
            public bool Read;   // hidden since, its taken ones written down
        }

        private static Dictionary<int, LentZone> _lent;   // by the zone's instance id; null: no replay
        private static readonly List<GreebleRecord> Aside = new List<GreebleRecord>();

        /// The game looks from elsewhere from now on.
        public static void Lend()
        {
            if (_zone == null || _spawn == null) return;
            _lent = new Dictionary<int, LentZone>();
            UnityEngine.Object[] zones = WakeNotes.All(_zone);
            for (int i = 0; i < zones.Length; i++)
            {
                Component z = zones[i] as Component;
                if (!Pooled(z)) continue;
                LentZone l = new LentZone();
                Vector3 p = z.transform.position;
                l.Record.X = p.x; l.Record.Y = p.y; l.Record.Z = p.z;
                _lent[z.GetInstanceID()] = l;
            }
            Aside.Clear();
            Aside.AddRange(Pending);
            Pending.Clear();
        }

        /// The game has just hidden this zone.
        public static void Hidden(Component z)
        {
            LentZone l;
            if (_lent == null || z == null || !_lent.TryGetValue(z.GetInstanceID(), out l) || l.Read) return;
            object data = _data.GetValue(z, null);
            if (data == null) return;
            byte[] states = _states.GetValue(data) as byte[];
            l.Record.Seed = (int)_seed.GetValue(data);
            l.Record.States = states != null ? (byte[])states.Clone() : new byte[0];
            l.Read = l.Record.Seed != -1;   // -1: nothing was drawn yet
        }

        /// It looks from the watcher again: the zones it hid meanwhile get their sticks and rocks back, now
        /// or as their tree comes in. How many wait or were drawn again.
        public static int Return()
        {
            if (_lent == null) return 0;
            Pending.Clear();
            foreach (KeyValuePair<int, LentZone> one in _lent) if (one.Value.Read) Pending.Add(one.Value.Record);
            int read = Pending.Count, matched;
            _lent = null;
            // One still waiting for a restore wins: its zone has drawn nothing since, what was read is the pool's.
            for (int i = 0; i < Aside.Count; i++)
            {
                int at = GreebleRecord.IndexAt(Pending, Aside[i].X, Aside[i].Y, Aside[i].Z);
                if (at < 0) Pending.Add(Aside[i]);
                else Pending[at] = Aside[i];
            }
            Aside.Clear();
            GiveLive(out matched);
            return read;
        }

        /// Another world since: nothing of the old one waits.
        public static void Drop()
        {
            _lent = null;
            Aside.Clear();
        }

        /// How many waiting records acted as their zone spawned since the
        /// last Restore.
        public static int Late { get { return _late; } }

        private static bool Pooled(Component z)
        {
            return z != null && z.gameObject.activeInHierarchy && z.transform.root.name == "Pooling";
        }

        private static GreebleRecord Take(Vector3 p)
        {
            int i = GreebleRecord.IndexAt(Pending, p.x, p.y, p.z);
            if (i < 0) return null;
            GreebleRecord r = Pending[i];
            Pending.RemoveAt(i);
            return r;
        }

        /// Gives the record's seed and taken flags to the zone. `respawn`:
        /// the zone is live - clear it, set, spawn again. Otherwise the
        /// game's Spawn follows (the prefix). False when it already matched.
        private static bool Apply(Component z, GreebleRecord r, bool respawn)
        {
            object data = _data.GetValue(z, null);
            if (data == null) return false;
            byte[] states = _states.GetValue(data) as byte[];
            if (r.Matches((int)_seed.GetValue(data), states)) return false;

            // Despawn while InstanceData is intact, so the old instances go
            // back to the pool; it marks missing ones taken - overwritten.
            PoolFade.Begin();   // it spawns again right after
            try { _despawn.Invoke(z, null); }
            finally { PoolFade.End(); }
            _seed.SetValue(data, r.Seed);
            _states.SetValue(data, (byte[])r.States.Clone());
            // Spawn rebuilds InstanceData (the Destroyed flags) from the
            // state bytes only when it is missing or the wrong length.
            _instanceData.SetValue(z, null);
            if (respawn)
            {
                _applying = true;
                try { _spawn.Invoke(z, null); }
                finally { _applying = false; }
            }
            return true;
        }

        // Before the game spawns a zone's greebles. Never throws into the
        // game; never skips the original.
        private static void SpawnPrefix(object __instance)
        {
            if (_applying || Pending.Count == 0) return;
            try
            {
                Component z = __instance as Component;
                if (z == null || z.transform.root.name != "Pooling") return;
                GreebleRecord r = Take(z.transform.position);
                if (r == null) return;
                if (Apply(z, r, false))
                {
                    _late++;
                    _log.LogInfo("GreebleKeeper: tree zone at " + z.transform.position + " spawned with its captured sticks (seed " + r.Seed + ").");
                }
            }
            catch (Exception ex)
            {
                _log.LogWarning("GreebleKeeper: spawn prefix failed: " + ex.Message);
            }
        }
    }
}
