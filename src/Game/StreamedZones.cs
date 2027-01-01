using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Core;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What was taken from the small zones of the two scenes each capture
    // and Quick load unloads stays taken (T-2856).
    //
    // WHY (PC 2027-01-01): some 40 zones there (the snow camp's meds and
    // coins, a flare case, lake plants) are outside GreebleZonesManager's
    // list and so in no save. They come back as new objects, and all that
    // was taken stood again 5 s after a capture, and after a Quick load.
    //
    // WHAT: a zone in sight has not written down what was taken from it, the
    // game does that as it hides it (the PC read unchanged marks beside taken
    // things). So just before a capture's unload the ones in sight are
    // hidden, in the frame in which their scene is told to go, and then read.
    // The capture gives the marks back to the new zones, its file keeps them
    // (`campzones`), and a restore of the file gives those. A file without
    // the line restores as before.
    //
    // A new zone gets its marks as the game first fills it, before anything
    // stands, so nothing the player takes is undone. One not filled by the
    // time its scene has stayed a second gets them then (Data/SceneReturn:
    // at a cave door the scene goes twice). In a cave the scenes stay away
    // and nothing waits: the game makes these zones anew at every way out.
    // ------------------------------------------------------------------
    public static class StreamedZones
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static Type _zone, _manager;
        private static PropertyInfo _data;
        private static FieldInfo _listed, _seed, _states, _plants, _shows, _next, _nextUp;
        private static MethodInfo _hide;

        private static List<ZoneMarks> _pending = new List<ZoneMarks>();
        private static SceneReturn _greebles, _story;   // null: their scenes are not waited for
        private static bool _inLoad;                    // a Full load is bringing the zones: the title and the loading are its own, no reason to forget
        private static int _given;

        public static string Status { get; private set; }

        public static void Install(string harmonyId, ManualLogSource log)
        {
            _log = log;
            Status = "not installed";
            try
            {
                _zone = GameBridge.FindGameType("GreebleZone");
                _manager = GameBridge.FindGameType("GreebleZonesManager");
                _data = _zone != null ? _zone.GetProperty("Data", Any) : null;
                Type data = _data != null ? _data.PropertyType : null;
                _seed = data != null ? data.GetField("_seed", Any) : null;
                _states = data != null ? data.GetField("_instancesState", Any) : null;
                _listed = _manager != null ? _manager.GetField("_greebleZonesData", Any) : null;
                _plants = _zone != null ? _zone.GetField("InstanceData", Any) : null;
                _shows = _zone != null ? _zone.GetField("currentlyVisible", Any) : null;
                _next = _zone != null ? _zone.GetField("nextVisible", Any) : null;
                _nextUp = _zone != null ? _zone.GetField("scheduledSpawnIndex", Any) : null;
                _hide = _zone != null ? _zone.GetMethod("Despawn", Any, null, Type.EmptyTypes, null) : null;
                MethodInfo fill = _zone != null ? _zone.GetMethod("Spawn", Any, null, Type.EmptyTypes, null) : null;
                if (_seed == null || _states == null || _listed == null || _plants == null || _shows == null || _nextUp == null || _hide == null || fill == null)
                {
                    Status = "members not found";
                    _log.LogWarning("Camp zones: the game's zone members not found, what was taken at the snow camp stands again after a capture or Quick load.");
                    return;
                }
                _harmony = new Harmony(harmonyId + ".campzones");
                _harmony.Patch(fill, new HarmonyMethod(typeof(StreamedZones).GetMethod("Fills", BindingFlags.Static | BindingFlags.NonPublic)));
                Status = "hooked";
            }
            catch (Exception e)
            {
                Uninstall();
                Status = e.GetType().Name + ": " + e.Message;
                _log.LogWarning("Camp zones: " + Status + ".");
            }
        }

        public static void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            Forget();
        }

        /// Nothing waits any longer.
        public static void Forget()
        {
            _pending.Clear();
            _greebles = _story = null;
            _inLoad = false;
            _given = 0;
        }

        // --- a capture -----------------------------------------------------------------

        /// Right before a capture unloads their scenes: the zones' lines for its file, null when they can't be read.
        /// Those in sight are hidden by it.
        public static List<string> Take()
        {
            if (_harmony == null) return null;
            try
            {
                _greebles = _story = null;   // until Landed
                FarViews.Captured();
                List<ZoneMarks> all = new List<ZoneMarks>();
                List<Component> zones = Zones();
                for (int i = 0; i < zones.Count; i++)
                {
                    ZoneMarks waits = Waiting(zones[i]);
                    // One that has yet to get its marks is as they say, not as it is.
                    if (waits != null && waits.GivenTo != zones[i].GetInstanceID()) continue;
                    if (waits != null) _pending.Remove(waits);
                    try
                    {
                        ZoneMarks m = Read(zones[i]);
                        if (m != null) all.Add(m);
                    }
                    catch (Exception e) { Say(e); }
                }
                all.AddRange(_pending);      // and those whose scene is still away
                List<string> lines = new List<string>();
                int gone = 0;
                for (int i = 0; i < all.Count; i++)
                {
                    lines.Add(all[i].Format());
                    gone += all[i].Gone;
                }
                // Until Landed, and after it: one that is filled meanwhile gets them too.
                for (int i = 0; i < all.Count; i++) all[i].GivenTo = 0;
                _pending = all;
                if (all.Count > 0) _log.LogInfo("Camp zones: " + all.Count + " read before their scene goes, " + gone + " thing(s) of them not there.");
                return lines;
            }
            catch (Exception e)
            {
                Say(e);
                Forget();
                return null;
            }
        }

        /// A restore lets the scenes come back: their zones get these. Null (an older file, or not read): none.
        public static void Release(List<string> lines)
        {
            Forget();
            if (_harmony == null || lines == null || lines.Count == 0) return;
            _pending = ZoneMarks.ParseAll(lines);
            Landed();
        }

        /// A Full load is about to bring the whole world anew: as its zones fill they get these.
        public static void BeforeLoad(List<string> lines)
        {
            Forget();
            if (_harmony == null || lines == null) return;
            _pending = ZoneMarks.ParseAll(lines);
            _inLoad = _pending.Count > 0;
        }

        /// The scenes are on their way, or there: after a capture what Take read is given back.
        public static void Landed()
        {
            if (_pending.Count == 0) return;
            _greebles = new SceneReturn(RanClock.Now);
            _story = new SceneReturn(RanClock.Now);
        }

        /// Every frame: costs a compare while nothing waits.
        public static void Tick()
        {
            if (_pending.Count == 0) return;
            if (PlayerRef.AtTitleScreen || GameLoading.Now)
            {
                if (!_inLoad) Forget();
                return;
            }
            if (_greebles == null) return;
            _inLoad = false;
            float now = RanClock.Now;
            SceneReturn.Is a = _greebles.Step(now, Loaded(StreamedScenes.Greebles)), b = _story.Step(now, Loaded(StreamedScenes.StorySpots));
            if (a == SceneReturn.Is.Waiting || b == SceneReturn.Is.Waiting) return;
            int filled = _given;
            GiveRest();
            _log.LogInfo("Camp zones: " + _given + " zone(s) have what was taken from them again, " + filled + " as the game filled them.");
            Forget();
        }

        /// The zones that are there and were not filled yet, far off: as they are asked to show they have their marks.
        /// Also as a replay begins, which keeps what each zone is like (Game/FarViews).
        public static void GiveRest()
        {
            if (_pending.Count == 0) return;
            try
            {
                List<Component> zones = Zones();
                for (int i = 0; i < zones.Count; i++)
                {
                    ZoneMarks m = Waiting(zones[i]);
                    if (m == null || m.GivenTo == zones[i].GetInstanceID()) continue;
                    if ((bool)_shows.GetValue(zones[i])) Hide(zones[i]);
                    if (Give(zones[i], m)) _given++;
                }
            }
            catch (Exception e) { Say(e); }
        }

        // --- one zone ------------------------------------------------------------------

        // The game puts a zone's things up. Never throws into it.
        private static void Fills(object __instance)
        {
            if (_pending.Count == 0) return;
            try
            {
                Component zone = __instance as Component;
                ZoneMarks m = zone != null ? Waiting(zone) : null;
                if (m == null || m.GivenTo == zone.GetInstanceID()) return;
                if (Give(zone, m)) _given++;
            }
            catch (Exception e)
            {
                Say(e);
                Forget();
            }
        }

        private static bool Give(Component zone, ZoneMarks m)
        {
            object data = _data.GetValue(zone, null);
            if (data == null) return false;
            _seed.SetValue(data, m.At.Seed);
            _states.SetValue(data, (byte[])m.At.States.Clone());
            _plants.SetValue(zone, null);   // made anew from the marks
            m.GivenTo = zone.GetInstanceID();
            return true;
        }

        // Null: never filled, nothing can have been taken.
        private static ZoneMarks Read(Component zone)
        {
            object data = _data.GetValue(zone, null);
            if (data == null) return null;
            if ((bool)_shows.GetValue(zone))
            {
                // What is still to be put up must not count as taken (as in FarViews).
                byte[] before = _states.GetValue(data) as byte[];
                if (before != null) before = (byte[])before.Clone();
                int next = (int)_nextUp.GetValue(zone);
                Hide(zone);
                ZoneLoan.Unmark(_states.GetValue(data) as byte[], before, next);
                _plants.SetValue(zone, null);
            }
            int seed = (int)_seed.GetValue(data);
            byte[] states = _states.GetValue(data) as byte[];
            if (seed == -1 || states == null) return null;
            ZoneMarks m = new ZoneMarks();
            Vector3 p = zone.transform.position;
            m.Name = ZoneMarks.Plain(zone.name);
            m.At.X = p.x; m.At.Y = p.y; m.At.Z = p.z;
            m.At.Seed = seed;
            m.At.States = (byte[])states.Clone();
            return m;
        }

        private static void Hide(Component zone)
        {
            PoolFade.Begin();   // it is filled again soon
            try { _hide.Invoke(zone, null); }
            finally { PoolFade.End(); }
            _shows.SetValue(zone, false);
            if (_next != null) _next.SetValue(zone, false);
        }

        private static ZoneMarks Waiting(Component zone)
        {
            if (_pending.Count == 0) return null;
            Vector3 p = zone.transform.position;
            return ZoneMarks.Of(_pending, zone.name, p.x, p.y, p.z);
        }

        // Those of the two scenes that the manager's save leaves out.
        private static List<Component> Zones()
        {
            List<Component> zones = new List<Component>();
            Scene a = SceneManager.GetSceneByName(StreamedScenes.Greebles), b = SceneManager.GetSceneByName(StreamedScenes.StorySpots);
            bool first = a.isLoaded, second = b.isLoaded;
            if (!first && !second) return zones;
            UnityEngine.Object[] found = WakeNotes.All(_zone);
            for (int i = 0; i < found.Length; i++)
            {
                Component z = found[i] as Component;
                if (z == null) continue;
                Scene of = z.gameObject.scene;
                if (first && of == a || second && of == b) zones.Add(z);
            }
            HashSet<object> listed = new HashSet<object>();
            UnityEngine.Object[] managers = WakeNotes.All(_manager);
            for (int i = 0; i < managers.Length; i++)
            {
                Array all = _listed.GetValue(managers[i]) as Array;
                for (int k = 0; all != null && k < all.Length; k++)
                {
                    object one = all.GetValue(k);
                    if (one != null) listed.Add(one);
                }
            }
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                object data = _data.GetValue(zones[i], null);
                if (data == null || listed.Contains(data)) zones.RemoveAt(i);
            }
            return zones;
        }

        // A new number at every load, 0 = not loaded.
        private static int Loaded(string scene)
        {
            Scene s = SceneManager.GetSceneByName(scene);
            return s.isLoaded ? s.GetHashCode() : 0;
        }

        private static void Say(Exception e)
        {
            e = e.InnerException ?? e;
            _log.LogWarning("Camp zones: " + e.GetType().Name + ": " + e.Message);
        }
    }
}
