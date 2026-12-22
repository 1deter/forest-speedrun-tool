using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The held map drawn at once after a savestate restore (T-1046).
    //
    // WHY (IL + profiler, 2026-12-22): a restore makes CaveMapDrawer redraw
    // its map. Reload -> ToggleMeshAt starts one RevealMapRoutine per
    // visited cell, and each reads _mesh.colors and _mesh.vertices every
    // frame for 1 s only to compare their lengths: 12.3 KB a cell a frame,
    // ~3.8 MB a frame with a full map (game-notes *The held map redraws
    // itself*). The collections that sets off were the two ~180 ms frames
    // in the second after every restart.
    //
    // WHAT: for ArmedFor seconds after a restore, a Reload writes every
    // visited cell in the colour its fade would end on and gives the mesh
    // the colours once. The map ends the same; only the 1 s fade-in is
    // gone. A cell walked into later still fades in, and a cave door's own
    // redraw outside the window is the game's.
    // ------------------------------------------------------------------
    public static class CaveMapRedraw
    {
        // CheckMaterialToggle looks every 2 s for a cave change.
        private const float ArmedFor = 5f;

        private static ManualLogSource _log;
        private static MethodInfo _reload, _toggle;
        private static FieldInfo _mesh, _colors, _toColor, _gridSize;
        private static float _until = -1f;
        private static int _reloadFrame = -1;   // Time.frameCount of the redraw under way
        private static int _cells;

        /// A restore starts: its map redraws are done at once.
        public static void Arm()
        {
            if (_reload != null) _until = Time.realtimeSinceStartup + ArmedFor;
        }

        public static string Apply(Harmony harmony, ManualLogSource log)
        {
            _log = log;
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags own = BindingFlags.Static | BindingFlags.NonPublic;
            Type t = GameBridge.FindGameType("TheForest.Items.World.CaveMapDrawer");
            if (t == null) return "CaveMapDrawer not found";
            _mesh = t.GetField("_mesh", inst);
            _colors = t.GetField("_colors", inst);
            _toColor = t.GetField("_toColor", inst);
            _gridSize = t.GetField("_gridSize", inst);
            MethodInfo reload = t.GetMethod("Reload", inst, null, Type.EmptyTypes, null);
            MethodInfo toggle = t.GetMethod("ToggleMeshAt", inst, null, new[] { typeof(int), typeof(int) }, null);
            if (reload == null || toggle == null || _mesh == null || _mesh.FieldType != typeof(Mesh) ||
                _colors == null || _colors.FieldType != typeof(Color[]) || _toColor == null || _toColor.FieldType != typeof(Color) ||
                _gridSize == null || _gridSize.FieldType != typeof(int))
                return "CaveMapDrawer changed";
            harmony.Patch(toggle, new HarmonyMethod(typeof(CaveMapRedraw).GetMethod("TogglePrefix", own)));
            harmony.Patch(reload, new HarmonyMethod(typeof(CaveMapRedraw).GetMethod("ReloadPrefix", own)),
                          new HarmonyMethod(typeof(CaveMapRedraw).GetMethod("ReloadPostfix", own)));
            _toggle = toggle;
            _reload = reload;
            return "";
        }

        public static void Remove(Harmony harmony)
        {
            if (_reload != null) harmony.Unpatch(_reload, HarmonyPatchType.All, harmony.Id);
            if (_toggle != null) harmony.Unpatch(_toggle, HarmonyPatchType.All, harmony.Id);
            _reload = _toggle = null;
            _until = -1f;
            _reloadFrame = -1;
        }

        private static void ReloadPrefix()
        {
            _reloadFrame = Time.realtimeSinceStartup < _until ? Time.frameCount : -1;
            _cells = 0;
        }

        // ToggleMeshAt(x, y): the cell's vertex is x * (grid + 1) + y (IL).
        private static bool TogglePrefix(object __instance, int __0, int __1)
        {
            // The frame: a Reload that threw must not leave this on.
            if (_reloadFrame != Time.frameCount) return true;
            try
            {
                Color[] colors = _colors.GetValue(__instance) as Color[];
                int index = __0 * ((int)_gridSize.GetValue(__instance) + 1) + __1;
                if (colors == null || index < 0 || index >= colors.Length) return true;
                colors[index] = (Color)_toColor.GetValue(__instance);
                _cells++;
                return false;
            }
            catch (Exception) { return true; }
        }

        private static void ReloadPostfix(object __instance)
        {
            if (_reloadFrame != Time.frameCount) return;
            _reloadFrame = -1;
            if (_cells == 0) return;
            try
            {
                Mesh mesh = _mesh.GetValue(__instance) as Mesh;
                if (mesh != null) mesh.colors = _colors.GetValue(__instance) as Color[];
                _log.LogInfo("Savestate: the held map drawn at once (" + _cells + " cells).");
            }
            catch (Exception ex) { _log.LogWarning("Savestate: the held map could not be drawn at once: " + ex.Message); }
        }
    }
}
