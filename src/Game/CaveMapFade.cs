using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The held map's fade without garbage (T-1711).
    //
    // WHY (IL + bridge, T-0951): a cell of the map fades in through one
    // CaveMapDrawer.RevealMapRoutine, which for 1 s of game time asks every
    // frame `_mesh.colors.Length != _mesh.vertices.Length`: two copies of
    // the mesh's 441 vertices, 12.3 KB, for two numbers. A cave door makes
    // the map redraw every visited cell at once (3.8 MB a frame with a full
    // map), and the collections that sets off froze the game 3-4 times for
    // 0.1 s after an exit, 1-3 times after an entry. A cell found while
    // running costs the same second once (3.7 MB at 300 fps).
    //
    // WHAT: the two numbers come from Mesh.vertexCount. A mesh has as many
    // colours as vertices from the first time any are set, so the colours
    // are counted by a real read until that is seen, once a mesh. The fade's
    // own code runs on: same colours, same frames.
    // ------------------------------------------------------------------
    public static class CaveMapFade
    {
        private static MethodInfo _step;
        private static int _found;
        private static int _counted;      // the mesh (instance id) whose colours are known to be full
        private static bool _haveCounted;

        public static string Apply(Harmony harmony)
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            Type t = GameBridge.FindGameType("TheForest.Items.World.CaveMapDrawer");
            if (t == null) return "CaveMapDrawer not found";
            Type routine = null;
            Type[] nested = t.GetNestedTypes(any);
            for (int i = 0; i < nested.Length; i++)
                if (nested[i].Name.IndexOf("<RevealMapRoutine>", StringComparison.Ordinal) >= 0 && typeof(IEnumerator).IsAssignableFrom(nested[i])) routine = nested[i];
            MethodInfo step = routine != null ? routine.GetMethod("MoveNext", any) : null;
            if (step == null) return "CaveMapDrawer.RevealMapRoutine not found";
            _found = 0;
            harmony.Patch(step, transpiler: new HarmonyMethod(typeof(CaveMapFade).GetMethod("Transpiler", any)));
            if (_found == 3) { _step = step; return ""; }
            // Not the code this was written for: the game's own back.
            harmony.Unpatch(step, HarmonyPatchType.Transpiler, harmony.Id);
            return "expected three length reads, found " + _found + " (game updated?)";
        }

        public static void Remove(Harmony harmony)
        {
            if (_step != null) harmony.Unpatch(_step, HarmonyPatchType.Transpiler, harmony.Id);
            _step = null;
            _haveCounted = false;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> code = new List<CodeInstruction>(instructions);
            _found = LengthCalls.Replace(code, typeof(Mesh).GetProperty("colors").GetGetMethod(), typeof(CaveMapFade).GetMethod("ColorCount")) +
                     LengthCalls.Replace(code, typeof(Mesh).GetProperty("vertices").GetGetMethod(), typeof(CaveMapFade).GetMethod("VertexCount"));
            return code;
        }

        /// mesh.vertices.Length
        public static int VertexCount(Mesh mesh) { return mesh.vertexCount; }

        /// mesh.colors.Length
        public static int ColorCount(Mesh mesh)
        {
            int vertices = mesh.vertexCount;
            int id = mesh.GetInstanceID();
            if (_haveCounted && id == _counted) return vertices;
            int n = mesh.colors.Length;
            if (n == vertices) { _counted = id; _haveCounted = true; }
            return n;
        }
    }
}
