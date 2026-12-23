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
    // Far things in a replay (T-1226). The game picks the near or far look
    // of trees, bushes, rocks and pickups, and which zones of small plants
    // show, by PlayerCamLocation.PlayerLoc, which stays at the watcher
    // while the replay camera flies. Lend writes the camera's place there
    // each frame; the watcher's body does not move.
    //
    // The zones' seeds and taken plants are in the watcher's save, and the
    // zones the replay wakes change them (60 of 1,688 on a long run, three
    // taken plants stood again; PC 2026-12-23). So they are kept from the
    // start (Data/ZoneLoan) and given back once the zones are away again,
    // which the PC proved to leave every one as it was, through a save and
    // a load too.
    //
    // A save written meanwhile gets what was kept: the postfix on the
    // manager's OnSerializing, after the game has written its own marks.
    //
    // Not kept: Random.seed, which each zone sets as it shows. So it does
    // wherever a player walks, no run can count on it.
    // ------------------------------------------------------------------
    public sealed class FarViews
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const float ReturnFor = 10f;     // game seconds in which the runner's zones go away
        private const int ChecksAFrame = 120;

        private struct Zones
        {
            public Component Manager;
            public Array All;
            public int First;
        }

        private static FarViews _one;            // the patches' way here

        private readonly ManualLogSource _log;
        private Harmony _harmony;
        private FieldInfo _place, _all, _seed, _states, _plants, _shows;
        private Func<object, object> _zoneOf;    // a zone's data -> the zone standing for it, null while its scene is away
        private PropertyInfo _dataOf;
        private MethodInfo _despawn, _clone;

        private readonly List<Zones> _managers = new List<Zones>();
        private readonly Dictionary<object, int> _index = new Dictionary<object, int>();
        private ZoneLoan _loan;
        private bool _lent;
        private float _until;
        private int _next, _back, _restores;
        private Vector3 _own;

        public string Status { get; private set; }

        public FarViews(ManualLogSource log)
        {
            _log = log;
            Status = "not installed";
        }

        /// The game looks from the replay camera.
        public bool Lent { get { return _lent; } }

        public void Install(string harmonyId)
        {
            try
            {
                Type loc = GameBridge.FindGameType("PlayerCamLocation"), manager = GameBridge.FindGameType("GreebleZonesManager"), zone = GameBridge.FindGameType("GreebleZone");
                _place = loc != null ? loc.GetField("PlayerLoc", Any) : null;
                _all = Field(manager, "_greebleZonesData");
                _dataOf = zone != null ? zone.GetProperty("Data", Any) : null;
                Type data = _dataOf != null ? _dataOf.PropertyType : null;
                _seed = Field(data, "_seed");
                _states = Field(data, "_instancesState");
                _plants = Field(zone, "InstanceData");
                _shows = Field(zone, "currentlyVisible");
                FieldInfo standsF = Field(data, "GZ");
                PropertyInfo standsP = data != null && standsF == null ? data.GetProperty("GZ", Any) : null;
                if (standsF != null) _zoneOf = standsF.GetValue;
                else if (standsP != null) _zoneOf = delegate(object d) { return standsP.GetValue(d, null); };
                _despawn = zone != null ? zone.GetMethod("Despawn", Any, null, Type.EmptyTypes, null) : null;
                _clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo saves = manager != null ? manager.GetMethod("OnSerializing", Any, null, Type.EmptyTypes, null) : null;
                if (_place == null || _all == null || _seed == null || _states == null || _plants == null || _shows == null || _zoneOf == null || _despawn == null || saves == null)
                {
                    Status = "members not found (" + (_place == null ? "PlayerLoc " : "") + (_all == null ? "zones " : "") + (_seed == null || _states == null || _zoneOf == null ? "data " : "") +
                             (_plants == null || _shows == null || _despawn == null ? "zone " : "") + (saves == null ? "OnSerializing" : "") + ")";
                    _log.LogWarning("Replay far views: " + Status + ", far things look as they do from where the watcher stands.");
                    return;
                }
                _harmony = new Harmony(harmonyId + ".farviews");
                const BindingFlags own = BindingFlags.Static | BindingFlags.NonPublic;
                _harmony.Patch(_despawn, null, new HarmonyMethod(typeof(FarViews).GetMethod("Hidden", own)));
                _harmony.Patch(saves, null, new HarmonyMethod(typeof(FarViews).GetMethod("Saving", own)));
                _one = this;
                Status = "hooked";
            }
            catch (Exception e)
            {
                Uninstall();
                Status = e.GetType().Name + ": " + e.Message;
                _log.LogWarning("Replay far views: " + Status + ".");
            }
        }

        public void Uninstall()
        {
            if (_lent) Return(false);
            Finish();
            _one = null;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
        }

        private static FieldInfo Field(Type t, string name)
        {
            for (; t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
                if (f != null) return f;
            }
            return null;
        }

        // --- a replay ----------------------------------------------------------------

        /// Every frame of a replay, once its camera stands: the game looks from there.
        public void Lend(Vector3 camera)
        {
            if (_one != this) return;
            if (!_lent)
            {
                // Another replay before the last one's zones were all back: what was kept then still holds.
                if (_loan == null || Gone()) Take();
                _own = (Vector3)_place.GetValue(null);
                _lent = true;
            }
            _place.SetValue(null, camera);
        }

        /// A restore begins, during a replay or right after one: everything is put back before it touches the
        /// world, zones that show too. What it keeps loaded is then as it was, what it loads it sets itself.
        public void BackNow()
        {
            if (_lent)
            {
                _lent = false;
                _place.SetValue(null, _own);
            }
            if (_loan == null) return;
            try
            {
                if (!Elsewhere()) for (int i = 0; i < _loan.Count; i++) PutBack(i, true);
                _log.LogInfo("Replay far views: " + _back + " of " + _loan.Count + " plant zone(s) put back as they were, a restore begins.");
            }
            catch (Exception e) { Say(e); }
            Finish();
        }

        /// The replay is over: the game looks from the watcher again, and the zones are put back as they
        /// go away (Tick). `loaded`: another level has been loaded since.
        public void Return(bool loaded)
        {
            if (!_lent) return;
            _lent = false;
            _place.SetValue(null, _own);   // the game's own script goes on from the next frame
            if (loaded) { Finish(); return; }
            _until = Time.time + ReturnFor;
            _next = 0;
        }

        /// Every frame, a replay or not.
        public void Tick()
        {
            if (_lent || _loan == null) return;
            if (Gone()) { Finish(); return; }
            for (int n = Mathf.Min(ChecksAFrame, _loan.Count); n > 0; n--)
            {
                if (_next >= _loan.Count) _next = 0;
                try { PutBack(_next++, false); }
                catch (Exception e) { Say(e); Finish(); return; }
            }
            if (Time.time < _until) return;
            _log.LogInfo("Replay far views: " + _back + " of " + _loan.Count + " plant zone(s) put back as they were.");
            Finish();
        }

        // Another world since: a load, a restore, the title.
        private bool Gone() { return ReplayEnemies.Restores != _restores || GameLoading.Now || PlayerRef.AtTitleScreen || Elsewhere(); }

        // The zones kept are no longer the game's.
        private bool Elsewhere()
        {
            for (int i = 0; i < _managers.Count; i++) if (_managers[i].Manager == null || !ReferenceEquals(_all.GetValue(_managers[i].Manager), _managers[i].All)) return true;
            return false;
        }

        private void Finish()
        {
            _loan = null;
            _managers.Clear();
            _index.Clear();
        }

        private void Take()
        {
            Finish();
            _back = 0;
            _restores = ReplayEnemies.Restores;
            int count = 0;
            UnityEngine.Object[] found = UnityEngine.Object.FindObjectsOfType(_all.DeclaringType);
            for (int i = 0; i < found.Length; i++)
            {
                Zones z;
                z.Manager = found[i] as Component;
                z.All = _all.GetValue(found[i]) as Array;
                z.First = count;
                if (z.Manager == null || z.All == null) continue;
                _managers.Add(z);
                count += z.All.Length;
            }
            ZoneLoan loan = new ZoneLoan(count);
            for (int m = 0; m < _managers.Count; m++)
                for (int i = 0; i < _managers[m].All.Length; i++)
                {
                    object data = _managers[m].All.GetValue(i);
                    if (data == null) continue;
                    int at = _managers[m].First + i;
                    _index[data] = at;
                    Component zone = _zoneOf(data) as Component;
                    bool shows = zone != null && (bool)_shows.GetValue(zone);
                    loan.Take(at, shows, (int)_seed.GetValue(data), shows ? null : StatesOf(data), shows ? null : PlantsOf(zone));
                }
            _loan = loan;
        }

        // --- one zone -------------------------------------------------------------------

        private object DataAt(int at)
        {
            for (int m = _managers.Count - 1; m >= 0; m--)
                if (at >= _managers[m].First) return _managers[m].All.GetValue(at - _managers[m].First);
            return null;
        }

        private byte[] StatesOf(object data)
        {
            byte[] all = _states.GetValue(data) as byte[];
            return all != null ? (byte[])all.Clone() : null;
        }

        // The zone's own list, with when a plant that grows again was taken: the save has no such time.
        private object PlantsOf(Component zone) { return zone != null ? Copy(_plants.GetValue(zone) as Array) : null; }

        private Array Copy(Array of)
        {
            if (of == null) return null;
            Array all = (Array)of.Clone();
            if (of.GetType().GetElementType().IsValueType) return all;
            for (int i = 0; i < all.Length; i++)
            {
                object one = all.GetValue(i);
                if (one != null) all.SetValue(_clone.Invoke(one, null), i);
            }
            return all;
        }

        // `now`: one that shows goes too; the game shows it again where the watcher is near.
        private void PutBack(int at, bool now)
        {
            object data = DataAt(at);
            if (data == null) return;
            Component zone = _zoneOf(data) as Component;
            bool shows = zone != null && (bool)_shows.GetValue(zone);
            if (!_loan.Returns(at, shows && !now, (int)_seed.GetValue(data), _states.GetValue(data) as byte[])) return;
            _back++;
            if (zone != null)
            {
                _despawn.Invoke(zone, null);
                if (shows) _shows.SetValue(zone, false);
                _plants.SetValue(zone, Copy(_loan.Plants(at) as Array));   // null: made anew from the bytes as it shows
            }
            _seed.SetValue(data, _loan.Seed(at));
            _states.SetValue(data, _loan.States(at));
        }

        // --- the game's own moments --------------------------------------------------------

        // A zone was hidden: what was taken from it is written down now.
        private static void Hidden(object __instance)
        {
            FarViews f = _one;
            if (f == null || f._loan == null) return;
            try
            {
                object data = f._dataOf.GetValue(__instance, null);
                int at;
                if (data == null || !f._index.TryGetValue(data, out at) || !f._loan.Unread(at)) return;
                f._loan.Read(at, (int)f._seed.GetValue(data), f.StatesOf(data), f.PlantsOf(__instance as Component));
            }
            catch (Exception e) { f.Say(e); }
        }

        // The game has written its zones' marks for a save: what a replay changed is no part of it.
        private static void Saving(object __instance)
        {
            FarViews f = _one;
            if (f == null || f._loan == null || !f._lent && (Time.time >= f._until || f.Gone())) return;
            try
            {
                int set = 0;
                for (int m = 0; m < f._managers.Count; m++)
                {
                    Zones z = f._managers[m];
                    if (!ReferenceEquals(z.Manager, __instance) || !ReferenceEquals(f._all.GetValue(__instance), z.All)) continue;
                    for (int i = 0; i < z.All.Length; i++)
                    {
                        object data = z.All.GetValue(i);
                        int at = z.First + i;
                        if (data == null || !f._loan.Writes(at, (int)f._seed.GetValue(data), f._states.GetValue(data) as byte[])) continue;
                        f._seed.SetValue(data, f._loan.Seed(at));
                        f._states.SetValue(data, f._loan.States(at));
                        set++;
                    }
                }
                f._log.LogInfo("Replay far views: a save during or right after a replay, " + set + " plant zone(s) written as they were before it.");
            }
            catch (Exception e) { f.Say(e); }
        }

        private bool _said;

        private void Say(Exception e)
        {
            if (_said) return;
            _said = true;
            if (e.InnerException != null) e = e.InnerException;
            _log.LogWarning("Replay far views: plant zones not all kept, " + e.GetType().Name + ": " + e.Message);
        }
    }
}
