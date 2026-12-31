using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What stands round the runner of a replay far from the watcher
    // (T-2010), beside Game/FarViews, which says how near a thing counts.
    // Two more of the game's scripts go by the player's BODY (IL and live,
    // tasks/notes/T-2010.md, pc-2026-12-24-tester-1db):
    //
    // - WorkScheduler.ProcessArea asks only the cells round it (5 x 5 of
    //   250 m) for plants, bushes, rocks and trees. While a replay plays it
    //   gets the replay camera's place instead. The scheduler has a thread
    //   of its own: the place is handed over as one reference to something
    //   that never changes, and the prefix calls nothing.
    // - CullingGrid.Update draws the large trees only within some 350 m of
    //   it. The one place it reads is the camera's then, by a transpiler:
    //   LocalPlayer.Transform itself is never touched.
    //
    // And one switch of near and far looks does so by a setting of its own
    // (T-2846): LOD_GroupToggle with _mpCheckAllPlayers on, the waterfalls and
    // their rocks, measures from the nearest player instead of PlayerLoc
    // (IL and live, tasks/notes/pc-2026-12-31-tester-2-ak/run.md). While a
    // replay lends its place the setting reads as off. It is never written:
    // there is nothing to give back, and one that a cave brings meanwhile
    // goes by the camera too. Read on the scheduler's thread as well.
    // GreebleZone.MpSync is the same for 83 zones, suitcases and flare cases
    // among them (T-2847). Those that show as the replay begins keep their own
    // measure: one the watcher has opened is not to be put up anew by it.
    // (It is where the body is moved away, for a run that goes into a cave.)
    //
    // THE END: the grid is asked at once, in the same frame. What the
    // replay woke far off is asked again bit by bit (Data/CellTrail).
    //
    // A pickup the watcher owns or took is taken away by the game as soon as
    // its cell is asked. That is no business of a replay, and the run may
    // still have found it there: not asked for under a lent place. A rain
    // collector far off neither: in the watcher's own rain it would fill.
    // Both are asked in the scheduler's Update, so the place says whose turn it is.
    // ------------------------------------------------------------------
    public sealed class FarCells
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private const string ForAll = "_mpCheckAllPlayers", Synced = "MpSync";
        private const float Step = 2f;     // metres the camera goes before its place is handed over anew

        private sealed class Place
        {
            public readonly Vector3 P;
            public Place(Vector3 p) { P = p; }
        }

        private static volatile Place _asked;   // null: the body's
        private static volatile bool _byLoc;    // looks go by PlayerLoc alone, which has the camera's place
        private static volatile Dictionary<object, bool> _stay;   // zones that go on as they are; never changed once it is here
        private static bool _drawn;             // the grid goes by _eye
        private static Vector3 _eye;
        private static Component _grid;
        private static int _reads, _asks;
        private static ManualLogSource _log;

        private readonly CellTrail _trail = new CellTrail();
        private Harmony _harmony;
        private MethodInfo _draw;
        private Type _zone;       // null: its switch is not read otherwise
        private Func<object, bool> _synced, _shows;
        private Dictionary<object, bool> _woken;   // zones the replay that ended at _endedAt put up: no watcher's
        private float _endedAt;
        private const float Woken = 3f;            // seconds: by then the game has hidden them again
        private bool _cells, _lent;
        private Place _again;     // the trail's, kept while it asks one place

        public FarCells(ManualLogSource log) { _log = log; }

        /// Called in each frame in which the grid has switched renderers by the replay camera, before they are drawn.
        public static Action AfterDraw;

        public void Install(string harmonyId)
        {
            _harmony = new Harmony(harmonyId + ".farcells");
            string missing = Each(Grid, "CullingGrid") + Each(delegate(Type t) { return Reads(t, ForAll, "ByLoc"); }, "LOD_GroupToggle") + Each(Zones, "GreebleZone");
            // The game destroys pickups the watcher owns as their cell is asked: without that held back, no cell is lent.
            string pickups = Each(delegate(Type t) { return Skipped(t, "PickUp", "OwnershipCheck"); }, "PickUp");
            missing += pickups;
            if (pickups.Length == 0) missing += Each(delegate(Type t) { return Skipped(t, "RainCollector", "RainCheck"); }, "RainCollector") + Each(Cells, "WorkScheduler");
            if (missing.Length > 0) _log.LogWarning("Replay far views: not all stands far from the watcher, not found:" + missing + ".");
        }

        // Each by itself: one that fails leaves the others.
        private static string Each(Func<Type, string> part, string type)
        {
            try { return part(PartTable.FindType(type)); }
            catch (Exception e) { return " " + type + " (" + e.GetType().Name + ": " + e.Message + ")"; }
        }

        private static HarmonyMethod Own(string name) { return new HarmonyMethod(typeof(FarCells).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)); }

        private string Cells(Type t)
        {
            MethodInfo found = null;
            MethodInfo[] all = t != null ? t.GetMethods(Any) : new MethodInfo[0];
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].Name != "ProcessArea") continue;
                ParameterInfo[] p = all[i].GetParameters();
                if (found != null || p.Length == 0 || p[0].ParameterType != typeof(Vector3)) return " WorkScheduler.ProcessArea as expected";
                found = all[i];
            }
            if (found == null) return " WorkScheduler.ProcessArea";
            _harmony.Patch(found, Own("Area"));
            _cells = true;
            return "";
        }

        private string Grid(Type t)
        {
            MethodInfo m = t != null ? t.GetMethod("Update", Any, null, Type.EmptyTypes, null) : null;
            if (m == null) return " CullingGrid.Update";
            _reads = 0;
            _harmony.Patch(m, null, Own("Drew"), Own("FromEye"));
            if (_reads != 1)
            {
                _harmony.Unpatch(m, HarmonyPatchType.All, _harmony.Id);
                return " CullingGrid.Update's one place (" + _reads + ")";
            }
            _draw = m;
            return "";
        }

        private string Reads(Type t, string field, string patch)
        {
            MethodInfo m = t != null ? t.GetMethod("ThreadedRefresh", Any, null, Type.EmptyTypes, null) : null;
            if (m == null) return " ThreadedRefresh with " + field;
            _asks = 0;
            _harmony.Patch(m, null, null, Own(patch));
            if (_asks > 0) return "";
            _harmony.Unpatch(m, HarmonyPatchType.All, _harmony.Id);
            return " " + t.Name + "." + field;
        }

        private string Zones(Type t)
        {
            _synced = t != null ? FastField.Instance<bool>(t.GetField(Synced, Any)) : null;
            _shows = t != null ? FastField.Instance<bool>(t.GetField("currentlyVisible", Any)) : null;
            if (_synced == null || _shows == null) return " GreebleZone's switches";
            string missing = Reads(t, Synced, "ZoneByLoc");
            if (missing.Length == 0) _zone = t;
            return missing;
        }

        private Dictionary<object, bool> Showing()
        {
            Dictionary<object, bool> all = new Dictionary<object, bool>(new Same());
            if (_zone == null) return all;
            UnityEngine.Object[] zones = WakeNotes.All(_zone);
            for (int i = 0; i < zones.Length; i++) if (_synced(zones[i]) && _shows(zones[i])) all[zones[i]] = true;
            return all;
        }

        // Another run picked while one is watched begins in the same frame: what the first put up still stands.
        private Dictionary<object, bool> WatchersOwn()
        {
            Dictionary<object, bool> all = Showing();
            if (_woken != null && Time.unscaledTime - _endedAt < Woken)
                foreach (object zone in _woken.Keys) all.Remove(zone);
            _woken = null;
            return all;
        }

        private void Remember(Dictionary<object, bool> own)
        {
            _woken = Showing();
            if (own != null) foreach (object zone in own.Keys) _woken.Remove(zone);
            _endedAt = Time.unscaledTime;
        }

        // Asked on the scheduler's thread: none of Unity's own Equals there.
        private sealed class Same : IEqualityComparer<object>
        {
            bool IEqualityComparer<object>.Equals(object a, object b) { return ReferenceEquals(a, b); }
            int IEqualityComparer<object>.GetHashCode(object a) { return RuntimeHelpers.GetHashCode(a); }
        }

        // Left out while a place is lent.
        private string Skipped(Type t, string type, string method)
        {
            int n = 0;
            MethodInfo[] all = t != null ? t.GetMethods(Any) : new MethodInfo[0];
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].Name != method || all[i].ReturnType != typeof(void)) continue;
                _harmony.Patch(all[i], Own("Goes"));
                n++;
            }
            return n > 0 ? "" : " " + type + "." + method;
        }

        public void Uninstall()
        {
            Drop();
            AfterDraw = null;
            _grid = null;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            _cells = false;
            _draw = null;
        }

        /// The game goes by the body from now on, and nothing is asked again.
        public void Drop()
        {
            _asked = null;
            _again = null;
            _drawn = _lent = _byLoc = false;
            _stay = _woken = null;
            _trail.Clear();
        }

        // --- a replay ----------------------------------------------------------------

        /// Every frame of a replay, with FarViews.Lend.
        public void Lend(Vector3 camera)
        {
            bool begins = !_lent;
            _lent = true;
            if (begins) _stay = WatchersOwn();   // before the scheduler's thread reads the switches otherwise
            _byLoc = true;
            if (_cells)
            {
                Place was = _asked;
                if (was == null || (was.P - camera).sqrMagnitude > Step * Step) _asked = new Place(camera);
                _trail.Pass(camera);
            }
            _eye = camera;
            _drawn = _draw != null;
        }

        /// The replay is over: the game goes by the body again.
        public void Return()
        {
            if (!_lent) return;
            _lent = _byLoc = false;
            Dictionary<object, bool> own = _stay;
            _stay = null;
            _asked = null;
            bool drew = _drawn;
            _drawn = false;
            _trail.Begin(Time.time);
            if (GameLoading.Now || PlayerRef.AtTitleScreen) { _trail.Clear(); return; }
            if (drew) DrawNow();
            Remember(own);   // before FarViews hides any
        }

        /// By where the body stands now: else the watcher sees one frame without their trees.
        public void DrawNow()
        {
            if (_lent || _draw == null || _grid == null) return;
            try { _draw.Invoke(_grid, null); }
            catch (Exception e) { _log.LogWarning("Replay far views: the trees round the watcher come a frame later, " + (e.InnerException ?? e).Message); }
        }

        /// Every frame, a replay or not: what it woke is asked again.
        public void Tick(Vector3 body)
        {
            if (_lent) return;
            if (_woken != null && Time.unscaledTime - _endedAt >= Woken) _woken = null;
            if (_trail.Count == 0) { _asked = _again = null; return; }
            if (GameLoading.Now || PlayerRef.AtTitleScreen) { Drop(); return; }
            Vector3 spot;
            if (!_trail.Next(Time.time, body, out spot)) _asked = null;
            else
            {
                if (_again == null || _again.P != spot) _again = new Place(spot);
                _asked = _again;
            }
            if (_trail.Count == 0) _log.LogInfo("Replay far views: all places of the replay asked again.");
        }

        // --- the game's own moments --------------------------------------------------------

        private static void Area(ref Vector3 __0)
        {
            Place p = _asked;
            if (p != null) __0 = p.P;
        }

        private static bool Goes() { return _asked == null; }

        private static void Drew(Component __instance)
        {
            _grid = __instance;
            Action after = AfterDraw;
            if (!_drawn || after == null) return;
            try { after(); }
            catch (Exception e)
            {
                AfterDraw = null;
                if (_log != null) _log.LogWarning("Replay far views: felled trees may stand again far off, " + e.GetType().Name + ": " + e.Message);
            }
        }

        private static Vector3 EyeOf(Transform player) { return _drawn ? _eye : player.position; }

        private static bool AsksAll(bool own) { return own && !_byLoc; }

        private static IEnumerable<CodeInstruction> ByLoc(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            _asks = SwitchReads.Through(list, ForAll, typeof(FarCells).GetMethod("AsksAll", BindingFlags.Static | BindingFlags.NonPublic), false);
            return list;
        }

        private static bool ZoneAsksAll(bool own, object zone)
        {
            if (!own || !_byLoc) return own;
            Dictionary<object, bool> stay = _stay;
            return stay == null || stay.ContainsKey(zone);
        }

        private static IEnumerable<CodeInstruction> ZoneByLoc(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            _asks = SwitchReads.Through(list, Synced, typeof(FarCells).GetMethod("ZoneAsksAll", BindingFlags.Static | BindingFlags.NonPublic), true);
            return list;
        }

        private static IEnumerable<CodeInstruction> FromEye(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            MethodInfo place = typeof(Transform).GetProperty("position").GetGetMethod(), ours = typeof(FarCells).GetMethod("EyeOf", BindingFlags.Static | BindingFlags.NonPublic);
            int at = -1;
            _reads = 0;
            for (int i = 0; i < list.Count; i++)
                if ((list[i].operand as MethodInfo) == place) { _reads++; at = i; }
            if (_reads == 1) list[at] = new CodeInstruction(OpCodes.Call, ours) { labels = list[at].labels, blocks = list[at].blocks };
            return list;
        }
    }
}
