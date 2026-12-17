using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // 30. One Camera.main lookup a frame for the game's per-frame readers
    //     (T-0798, Dev build, off).
    //
    // WHY (T-0534 stack samples; tester 2026-12-17 afternoon,
    // tasks/notes/perf-measure-2026-12-17.md): Camera.main is
    // FindMainCamera -> FindGameObjectsWithTag every call, 0.25-0.29 ms a
    // frame (6.7-8.7% of the main thread). ILScan `refs Camera::get_main`
    // names the per-frame readers; live instances at three places:
    // mutantVis 9 active (Update), AfsGrassDisplacementController 1
    // (Update), VirtualCursor 1 (LateUpdate), animalController 99 active
    // (the currentCamera getter, read by its own code), creatureVis 0
    // active (Update). About 11 calls a frame, up to about 110.
    //
    // WHAT: a transpiler on those five methods swaps `call Camera::get_main`
    // for Main(caller): the first call in a frame looks Camera.main up; the
    // rest of that frame get the same camera while it is still alive,
    // active and enabled and still tagged MainCamera, else they look up
    // again. So a reader sees the camera vanilla would give it, except in
    // the frame where a second MainCamera-tagged camera turns on while the
    // first stays on (vanilla's pick between two is Unity's own order);
    // from the next frame they agree again. The parity sampler decides.
    //
    // COUNTS: a Dev log line every LogSeconds while on - calls a frame by
    // caller and lookups a frame - so the tester reads the real caller set.
    //
    // UNPROVED: Mono may have inlined the small currentCamera getter into
    // callers JIT-compiled before the patch; their calls then miss the
    // cache (the count shows it).
    // ------------------------------------------------------------------
    public static class MainCameraCache
    {
        /// The per-frame readers, from ILScan `refs Camera::get_main`
        /// (tasks/notes/perf-measure-2026-12-17.md T-0798).
        private static readonly string[][] Callers =
        {
            new[] { "mutantVis", "Update" },
            new[] { "creatureVis", "Update" },
            new[] { "animalController", "get_currentCamera" },
            new[] { "AfsGrassDisplacementController", "Update" },
            new[] { "TheForest.UI.VirtualCursor", "LateUpdate" },
        };

        /// Seconds between two count lines (bridge-tunable).
        public static float LogSeconds = 30f;

        private static ManualLogSource _log;
        private static readonly List<MethodInfo> _patched = new List<MethodInfo>();
        private static readonly int[] _calls = new int[Callers.Length];
        private static int _lookups, _frame = -1, _sinceFrame = -1, _patchIndex, _patchFound;
        private static float _since = -1f;
        private static Camera _cam;
        private static bool _on;

        /// Calls and lookups since the switch went on (the bridge reads them).
        public static long Calls { get; private set; }
        public static long Lookups { get; private set; }

        public static string Apply(Harmony harmony, ManualLogSource log)
        {
            _log = log;
            _patched.Clear();
            List<string> missing = new List<string>();
            HarmonyMethod tr = new HarmonyMethod(typeof(MainCameraCache).GetMethod("Transpiler", BindingFlags.Static | BindingFlags.NonPublic));
            for (int i = 0; i < Callers.Length; i++)
            {
                string label = Callers[i][0] + "." + Callers[i][1];
                Type t = FindType(Callers[i][0]);
                MethodInfo m = t == null ? null :
                    t.GetMethod(Callers[i][1], BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                                null, Type.EmptyTypes, null);
                if (m == null) { missing.Add(label + " not found"); continue; }
                _patchIndex = i;
                _patchFound = 0;
                try { harmony.Patch(m, transpiler: tr); }
                catch (Exception e) { missing.Add(label + ": " + e.Message); continue; }
                if (_patchFound == 0)
                {
                    // Not the code this was written for: the game's own code back.
                    harmony.Unpatch(m, HarmonyPatchType.Transpiler, harmony.Id);
                    missing.Add(label + " reads no Camera.main (game updated?)");
                    continue;
                }
                _patched.Add(m);
            }
            if (_patched.Count == 0) return "no reader patched: " + string.Join("; ", missing.ToArray());
            for (int i = 0; i < _calls.Length; i++) _calls[i] = 0;
            _lookups = 0;
            Calls = 0;
            Lookups = 0;
            _cam = null;
            _frame = -1;
            _since = -1f;
            _on = true;
            _log.LogInfo("Performance: one Camera.main lookup a frame for " + _patched.Count + " of " + Callers.Length + " readers" +
                         (missing.Count > 0 ? " (" + string.Join("; ", missing.ToArray()) + ")" : "") + ".");
            return "";
        }

        public static void Remove(Harmony harmony)
        {
            _on = false;
            _cam = null;
            for (int i = 0; i < _patched.Count; i++) harmony.Unpatch(_patched[i], HarmonyPatchType.Transpiler, harmony.Id);
            _patched.Clear();
        }

        /// What a patched reader calls instead of Camera.main.
        public static Camera Main(int caller)
        {
            if (caller >= 0 && caller < _calls.Length) _calls[caller]++;
            Calls++;
            int f = Time.frameCount;
            if (f == _frame && Valid(_cam)) return _cam;
            _cam = Camera.main;
            _frame = f;
            _lookups++;
            Lookups++;
            return _cam;
        }

        private static bool Valid(Camera c)
        {
            try { return c != null && c.isActiveAndEnabled && c.CompareTag("MainCamera"); }
            catch (Exception) { return false; }
        }

        /// Once a frame (PerfPatches.Tick): the count line.
        public static void Tick()
        {
            if (!_on) return;
            float now = Time.realtimeSinceStartup;
            if (_since < 0f) { _since = now; _sinceFrame = Time.frameCount; return; }
            if (now - _since < LogSeconds) return;
            int frames = Mathf.Max(1, Time.frameCount - _sinceFrame);
            List<string> parts = new List<string>();
            int total = 0;
            for (int i = 0; i < _calls.Length; i++)
            {
                total += _calls[i];
                if (_calls[i] > 0) parts.Add(Callers[i][0] + " " + ((float)_calls[i] / frames).ToString("0.0"));
                _calls[i] = 0;
            }
            _log.LogInfo("Main camera cache: " + ((float)total / frames).ToString("0.0") + " calls a frame (" +
                         (parts.Count > 0 ? string.Join(", ", parts.ToArray()) : "none") + "), " +
                         ((float)_lookups / frames).ToString("0.00") + " lookups a frame, " + frames + " frames.");
            _lookups = 0;
            _since = now;
            _sinceFrame = Time.frameCount;
        }

        /// `call Camera::get_main` -> `ldc.i4 caller; call Main(int)`
        /// (labels and blocks move to the ldc).
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo getMain = typeof(Camera).GetProperty("main", BindingFlags.Static | BindingFlags.Public).GetGetMethod();
            MethodInfo main = typeof(MainCameraCache).GetMethod("Main", BindingFlags.Static | BindingFlags.Public);
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].opcode != OpCodes.Call || !Equals(list[i].operand as MethodInfo, getMain)) continue;
                CodeInstruction ld = new CodeInstruction(OpCodes.Ldc_I4, _patchIndex);
                ld.labels.AddRange(list[i].labels);
                list[i].labels.Clear();
                ld.blocks.AddRange(list[i].blocks);
                list[i].blocks.Clear();
                list[i].operand = main;
                list.Insert(i, ld);
                i++;
                _patchFound++;
            }
            return list;
        }

        private static Type FindType(string name)
        {
            Type t = GameBridge.FindGameType(name);
            if (t != null || name.IndexOf('.') >= 0) return t;
            Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
            for (int a = 0; a < asms.Length; a++)
            {
                string n;
                try { n = asms[a].GetName().Name; }
                catch (Exception) { continue; }
                if (!n.StartsWith("Assembly-CSharp")) continue;
                Type[] types;
                try { types = asms[a].GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types; }
                catch (Exception) { continue; }
                for (int i = 0; i < types.Length; i++)
                    if (types[i] != null && types[i].Name == name) return types[i];
            }
            return null;
        }
    }
}
