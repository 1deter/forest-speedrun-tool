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
    // COUNTS: Apply also finds every other game method that calls
    // Camera.main (an IL scan of Assembly-CSharp, the 65 of ILScan's list)
    // and counts its calls without caching them (Camera.main as vanilla).
    // A Dev log line every LogSeconds while on gives calls a frame by
    // reader, cached or not, and lookups a frame: whether the five explain
    // the 0.25 ms.
    //
    // UNPROVED: Mono may have inlined the small currentCamera getter into
    // callers JIT-compiled before the patch; their calls then miss the
    // cache (the count shows it).
    // ------------------------------------------------------------------
    public static class MainCameraCache
    {
        /// The per-frame readers that get the cache, from ILScan `refs
        /// Camera::get_main` (tasks/notes/perf-measure-2026-12-17.md T-0798).
        private static readonly string[][] Cached =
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
        private static readonly List<MethodBase> _patched = new List<MethodBase>();
        private static readonly Dictionary<MethodBase, int> _index = new Dictionary<MethodBase, int>();
        private static readonly List<string> _labels = new List<string>();
        private static readonly List<bool> _cachedList = new List<bool>();
        private static bool[] _cached = new bool[0];
        private static int[] _calls = new int[0];
        private static int _lookups, _frame = -1, _sinceFrame = -1, _patchFound;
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
            _index.Clear();
            _labels.Clear();
            _cachedList.Clear();
            List<string> missing = new List<string>();
            List<MethodBase> targets = new List<MethodBase>();
            for (int i = 0; i < Cached.Length; i++)
            {
                Type t = FindType(Cached[i][0]);
                MethodInfo m = t == null ? null :
                    t.GetMethod(Cached[i][1], BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                                null, Type.EmptyTypes, null);
                if (m == null) { missing.Add(Cached[i][0] + "." + Cached[i][1] + " not found"); continue; }
                Add(targets, m, true);
            }
            int cachedFound = targets.Count;
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            List<MethodBase> others = OtherReaders();
            for (int i = 0; i < others.Count; i++) Add(targets, others[i], false);
            double scanMs = (System.Diagnostics.Stopwatch.GetTimestamp() - start) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            _cached = _cachedList.ToArray();
            _calls = new int[_labels.Count];

            HarmonyMethod tr = new HarmonyMethod(typeof(MainCameraCache).GetMethod("Transpiler", BindingFlags.Static | BindingFlags.NonPublic));
            int cachedPatched = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                MethodBase m = targets[i];
                _patchFound = 0;
                try { harmony.Patch(m, transpiler: tr); }
                catch (Exception e) { if (_cached[_index[m]]) missing.Add(_labels[_index[m]] + ": " + e.Message); continue; }
                if (_patchFound == 0)
                {
                    // Not the code this was written for: the game's own code back.
                    harmony.Unpatch(m, tr.method);   // this transpiler only: other .perf fixes on the method stay
                    if (_cached[_index[m]]) missing.Add(_labels[_index[m]] + " reads no Camera.main (game updated?)");
                    continue;
                }
                _patched.Add(m);
                if (_cached[_index[m]]) cachedPatched++;
            }
            if (cachedPatched == 0)
            {
                Remove(harmony);
                return "no reader patched: " + string.Join("; ", missing.ToArray());
            }
            _lookups = 0;
            Calls = 0;
            Lookups = 0;
            _cam = null;
            _frame = -1;
            _since = -1f;
            _on = true;
            _log.LogInfo("Performance: one Camera.main lookup a frame for " + cachedPatched + " of " + Cached.Length + " readers" +
                         (missing.Count > 0 ? " (" + string.Join("; ", missing.ToArray()) + ")" : "") + "; " +
                         (_patched.Count - cachedPatched) + " other readers counted, not cached (IL scan " + scanMs.ToString("0") + " ms, scan and patches " +
                         ((System.Diagnostics.Stopwatch.GetTimestamp() - start) * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString("0") + " ms).");
            return "";
        }

        private static void Add(List<MethodBase> targets, MethodBase m, bool cached)
        {
            if (_index.ContainsKey(m)) return;
            _index[m] = _labels.Count;
            _labels.Add((m.DeclaringType != null ? m.DeclaringType.Name : "?") + "." + m.Name);
            _cachedList.Add(cached);
            targets.Add(m);
        }

        /// Every non-generic method body in Assembly-CSharp with a `call`
        /// whose token resolves to Camera.get_main (the transpiler confirms
        /// each one; a false byte match is unpatched again).
        private static List<MethodBase> OtherReaders()
        {
            List<MethodBase> found = new List<MethodBase>();
            MethodInfo getMain = typeof(Camera).GetProperty("main", BindingFlags.Static | BindingFlags.Public).GetGetMethod();
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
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
                Dictionary<int, bool> isMain = new Dictionary<int, bool>();
                for (int ti = 0; ti < types.Length; ti++)
                {
                    Type t = types[ti];
                    if (t == null || t.IsGenericTypeDefinition) continue;
                    List<MethodBase> ms = new List<MethodBase>();
                    try { ms.AddRange(t.GetMethods(all)); ms.AddRange(t.GetConstructors(all)); }
                    catch (Exception) { continue; }
                    for (int mi = 0; mi < ms.Count; mi++)
                    {
                        MethodBase m = ms[mi];
                        if (m.IsGenericMethodDefinition || m.IsAbstract || (m.IsConstructor && m.IsStatic)) continue;   // a type initializer has run already
                        byte[] il;
                        try { MethodBody body = m.GetMethodBody(); il = body == null ? null : body.GetILAsByteArray(); }
                        catch (Exception) { continue; }
                        if (il == null) continue;
                        for (int i = 0; i + 4 < il.Length; i++)
                        {
                            if (il[i] != 0x28) continue;
                            int token = il[i + 1] | (il[i + 2] << 8) | (il[i + 3] << 16) | (il[i + 4] << 24);
                            bool hit;
                            if (!isMain.TryGetValue(token, out hit))
                            {
                                try { hit = Equals(m.Module.ResolveMethod(token), getMain); }
                                catch (Exception) { hit = false; }
                                isMain[token] = hit;
                            }
                            if (hit) { found.Add(m); break; }
                        }
                    }
                }
            }
            return found;
        }

        public static void Remove(Harmony harmony)
        {
            _on = false;
            _cam = null;
            MethodInfo tr = typeof(MainCameraCache).GetMethod("Transpiler", BindingFlags.Static | BindingFlags.NonPublic);
            for (int i = 0; i < _patched.Count; i++) harmony.Unpatch(_patched[i], tr);   // this transpiler only
            _patched.Clear();
            _index.Clear();
        }

        /// What a patched reader calls instead of Camera.main.
        public static Camera Main(int caller)
        {
            int[] calls = _calls;
            bool cached = caller >= 0 && caller < calls.Length && caller < _cached.Length && _cached[caller];
            if (caller >= 0 && caller < calls.Length) calls[caller]++;
            Calls++;
            if (!cached) { _lookups++; Lookups++; return Camera.main; }   // counted only: vanilla's lookup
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
                if (_calls[i] > 0) parts.Add(_labels[i] + (_cached[i] ? "" : " (not cached)") + " " + ((float)_calls[i] / frames).ToString("0.0"));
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
        /// (labels and blocks move to the ldc). The caller's number comes
        /// from the method being patched, so a re-run of this transpiler by
        /// another patch on the same method (CameraTrim's grass switch)
        /// keeps it.
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            int caller;
            if (original == null || !_index.TryGetValue(original, out caller)) caller = -1;
            MethodInfo getMain = typeof(Camera).GetProperty("main", BindingFlags.Static | BindingFlags.Public).GetGetMethod();
            MethodInfo main = typeof(MainCameraCache).GetMethod("Main", BindingFlags.Static | BindingFlags.Public);
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].opcode != OpCodes.Call || !Equals(list[i].operand as MethodInfo, getMain)) continue;
                CodeInstruction ld = new CodeInstruction(OpCodes.Ldc_I4, caller);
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
