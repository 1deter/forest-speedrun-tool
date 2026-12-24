using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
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
    // THE END: the grid is asked at once, in the same frame. What the
    // replay woke far off is asked again bit by bit (Data/CellTrail).
    //
    // A pickup the watcher owns or took is taken away by the game as soon as
    // its cell is asked. That is no business of a replay, and the run may
    // still have found it there: not asked for under a lent place.
    // ------------------------------------------------------------------
    public sealed class FarCells
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private const float Step = 2f;     // metres the camera goes before its place is handed over anew

        private sealed class Place
        {
            public readonly Vector3 P;
            public Place(Vector3 p) { P = p; }
        }

        private static volatile Place _asked;   // null: the body's
        private static bool _drawn;             // the grid goes by _eye
        private static Vector3 _eye;
        private static Component _grid;
        private static int _reads;

        private readonly ManualLogSource _log;
        private readonly CellTrail _trail = new CellTrail();
        private Harmony _harmony;
        private MethodInfo _draw;
        private bool _cells, _lent;

        public FarCells(ManualLogSource log) { _log = log; }

        /// Called in each frame in which the grid has switched renderers by the replay camera, before they are drawn.
        public static Action AfterDraw;

        public void Install(string harmonyId)
        {
            string missing = "";
            try
            {
                _harmony = new Harmony(harmonyId + ".farcells");
                missing += Cells(PartTable.FindType("WorkScheduler"));
                missing += Grid(PartTable.FindType("CullingGrid"));
                missing += Pickups(PartTable.FindType("PickUp"));
            }
            catch (Exception e) { missing += " " + e.GetType().Name + ": " + e.Message; }
            if (missing.Length > 0) _log.LogWarning("Replay far views: not all stands far from the watcher, not found:" + missing + ".");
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

        private string Pickups(Type t)
        {
            int n = 0;
            MethodInfo[] all = t != null ? t.GetMethods(Any) : new MethodInfo[0];
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].Name != "OwnershipCheck" || all[i].ReturnType != typeof(void)) continue;
                _harmony.Patch(all[i], Own("Owned"));
                n++;
            }
            return n > 0 ? "" : " PickUp.OwnershipCheck";
        }

        public void Uninstall()
        {
            _asked = null;
            _drawn = false;
            AfterDraw = null;
            _grid = null;
            _trail.Clear();
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            _cells = _lent = false;
            _draw = null;
        }

        // --- a replay ----------------------------------------------------------------

        /// Every frame of a replay, with FarViews.Lend.
        public void Lend(Vector3 camera)
        {
            _lent = true;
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
            _lent = false;
            _asked = null;
            bool drew = _drawn;
            _drawn = false;
            _trail.Begin(Time.time);
            if (GameLoading.Now || PlayerRef.AtTitleScreen) { _trail.Clear(); return; }
            if (!drew || _grid == null) return;
            // Else the watcher sees one frame without their trees.
            try { _draw.Invoke(_grid, null); }
            catch (Exception e) { _log.LogWarning("Replay far views: the trees round the watcher come a frame later, " + (e.InnerException ?? e).Message); }
        }

        /// Every frame, a replay or not: what it woke is asked again.
        public void Tick(Vector3 body)
        {
            if (_lent) return;
            if (_trail.Count == 0) { _asked = null; return; }
            if (GameLoading.Now || PlayerRef.AtTitleScreen) { _trail.Clear(); _asked = null; return; }
            Vector3 spot;
            _asked = _trail.Next(Time.time, body, out spot) ? new Place(spot) : null;
            if (_trail.Count == 0) _log.LogInfo("Replay far views: all places of the replay asked again.");
        }

        // --- the game's own moments --------------------------------------------------------

        private static void Area(ref Vector3 __0)
        {
            Place p = _asked;
            if (p != null) __0 = p.P;
        }

        private static bool Owned() { return _asked == null; }

        private static void Drew(Component __instance)
        {
            _grid = __instance;
            Action after = AfterDraw;
            if (!_drawn || after == null) return;
            try { after(); }
            catch (Exception) { AfterDraw = null; }
        }

        private static Vector3 EyeOf(Transform player) { return _drawn ? _eye : player.position; }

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
