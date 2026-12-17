using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // 31. A save load's forced clean-ups held back to one of each (T-0794,
    //     Dev build, off).
    //
    // WHY (T-0534 stack samples, game-notes *Forced collections and asset
    // sweeps in a load*): a save load forces several GC.Collect
    // (LevelLoader.Load, LevelSerializer.Resume / LoadSavedLevel) and
    // several Resources.UnloadUnusedAssets sweeps (LevelLoader.Load,
    // ResourcesHelper); mono.dll is 48% of the ~3 s activation, the sweeps'
    // liveness walks ~0.75 s. Those calls are direct (a Continue's log has
    // no `Load timing: ... by` line inside the load), so LoadTiming never
    // named them.
    //
    // WHAT: Apply finds every game method that calls GC.Collect() or
    // Resources.UnloadUnusedAssets() (GameIl, an IL scan) and swaps each
    // call for Collect(caller) / Unload(caller). Outside a save load they
    // are the game's own call. A save load = GameLoading.Now outside the
    // title scene after LevelSerializer.LevelLoadingOperation was seen
    // under way (a new game never sets it; Quick load is no GameLoading load). Inside
    // one, Data/CleanupDefer holds every forced GC.Collect and every sweep
    // after the first (a held sweep gets the first sweep's AsyncOperation,
    // a real one, so any use of it is safe) until the flush point: the
    // activation iterator reaching its 0.5 s wait (state 9, the load's last
    // stretch), where one sweep and one collection run - the contract's
    // "keep the last", still inside the load, after the deserialization's
    // garbage. A load with no such wait flushes at its end (logged).
    //
    // NOT SEEN: a GC.Collect in LevelSerializer.Resume / LoadSavedLevel
    // before LoadSavedLevel sets the operation is neither held nor counted
    // (IL order not confirmed here); the A/B's line shows only what ran
    // after the latch. A flush 'at the load's end' lands in play's first
    // frame: the A/B quotes each load's flush note.
    //
    // MEASURE: with Skip false (bridge) nothing is held back and the load's
    // line still lists every forced clean-up by caller and its time - the
    // A/B's 'before' on the same build. One line per load: `Load
    // clean-ups:`.
    // ------------------------------------------------------------------
    public static class LoadCleanups
    {
        /// False: count and time only, skip nothing (bridge-tunable).
        public static bool Skip = true;

        private static ManualLogSource _log;
        private static MethodInfo _gc, _sweep, _tr;
        private static readonly List<MethodBase> _patched = new List<MethodBase>();
        private static readonly Dictionary<MethodBase, int> _gcNo = new Dictionary<MethodBase, int>();
        private static readonly Dictionary<MethodBase, int> _swNo = new Dictionary<MethodBase, int>();
        private static readonly List<string> _labels = new List<string>();
        private static readonly List<bool> _isGcList = new List<bool>();
        private static bool[] _isGc = new bool[0];
        private static int[] _ran = new int[0], _skipped = new int[0];
        private static double[] _ms = new double[0];
        private static bool _on, _inLoad, _saveLoad;
        private static AsyncOperation _firstSweep;
        private static readonly Data.CleanupDefer _defer = new Data.CleanupDefer();
        private static MethodInfo _moveNext;
        private static FieldInfo _pc;
        private static string _flushNote = "";
        private static int _patchFound;

        /// Clean-ups held back this launch (the bridge reads it).
        public static int Skipped { get; private set; }

        public static string Apply(Harmony harmony, ManualLogSource log)
        {
            _log = log;
            _gc = typeof(GC).GetMethod("Collect", BindingFlags.Static | BindingFlags.Public, null, Type.EmptyTypes, null);
            _sweep = typeof(Resources).GetMethod("UnloadUnusedAssets", BindingFlags.Static | BindingFlags.Public, null, Type.EmptyTypes, null);
            _tr = typeof(LoadCleanups).GetMethod("Transpiler", BindingFlags.Static | BindingFlags.NonPublic);
            if (_gc == null || _sweep == null || _sweep.ReturnType != typeof(AsyncOperation)) return "GC.Collect() / Resources.UnloadUnusedAssets() not found";
            Type it = LoadTiming.ActivationIterator();
            _pc = it != null ? it.GetField("$PC", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) : null;
            _moveNext = it != null ? it.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null) : null;
            if (_pc == null || _pc.FieldType != typeof(int) || _moveNext == null) return "LoadSave.Activation's iterator not found (the flush point)";
            _patched.Clear();
            _gcNo.Clear();
            _swNo.Clear();
            _labels.Clear();
            _isGcList.Clear();
            long start = Stopwatch.GetTimestamp();
            List<MethodBase> targets = new List<MethodBase>();
            List<MethodBase> gcCallers = GameIl.Callers(_gc);
            List<MethodBase> sweepCallers = GameIl.Callers(_sweep);
            // One number per (method, kind): a method that calls both gets two.
            for (int i = 0; i < gcCallers.Count; i++) AddLabel(targets, gcCallers[i], true);
            for (int i = 0; i < sweepCallers.Count; i++) AddLabel(targets, sweepCallers[i], false);
            _isGc = _isGcList.ToArray();
            _ran = new int[_labels.Count];
            _skipped = new int[_labels.Count];
            _ms = new double[_labels.Count];
            HarmonyMethod tr = new HarmonyMethod(_tr);
            List<string> refused = new List<string>();
            for (int i = 0; i < targets.Count; i++)
            {
                MethodBase m = targets[i];
                _patchFound = 0;
                try { harmony.Patch(m, transpiler: tr); }
                catch (Exception e) { refused.Add(Label(m) + ": " + e.Message); continue; }
                if (_patchFound == 0) { harmony.Unpatch(m, _tr); continue; }   // a false byte match: the game's own code back
                _patched.Add(m);
            }
            if (_patched.Count == 0) return "no game method calls GC.Collect() or Resources.UnloadUnusedAssets()" +
                                           (refused.Count > 0 ? " (" + string.Join("; ", refused.ToArray()) + ")" : "");
            harmony.Patch(_moveNext, postfix: new HarmonyMethod(typeof(LoadCleanups).GetMethod("FlushPostfix", BindingFlags.Static | BindingFlags.NonPublic)));
            Reset();
            _inLoad = false;
            _on = true;
            _log.LogInfo("Performance: a save load's repeated clean-ups - " + gcCallers.Count + " GC.Collect and " + sweepCallers.Count +
                         " UnloadUnusedAssets callers, " + _patched.Count + " methods patched in " +
                         ((Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency).ToString("0") + " ms" +
                         (refused.Count > 0 ? " (" + string.Join("; ", refused.ToArray()) + ")" : "") + ".");
            return "";
        }

        public static void Remove(Harmony harmony)
        {
            if (_on && !_defer.Flushed && (_defer.PendingGc || _defer.PendingSweep)) Flush("as the switch went off");   // nothing held is dropped
            _on = false;
            if (_moveNext != null) harmony.Unpatch(_moveNext, typeof(LoadCleanups).GetMethod("FlushPostfix", BindingFlags.Static | BindingFlags.NonPublic));
            for (int i = 0; i < _patched.Count; i++) harmony.Unpatch(_patched[i], _tr);   // this transpiler only
            _patched.Clear();
            _gcNo.Clear();
            _swNo.Clear();
            _firstSweep = null;
        }

        private static void AddLabel(List<MethodBase> targets, MethodBase m, bool gc)
        {
            _labels.Add(Label(m) + (gc ? " GC.Collect" : " sweep"));
            _isGcList.Add(gc);
            if (!_gcNo.ContainsKey(m) && !_swNo.ContainsKey(m)) targets.Add(m);
            (gc ? _gcNo : _swNo)[m] = _labels.Count - 1;
        }

        private static string Label(MethodBase m)
        {
            Type t = m.DeclaringType;
            // An iterator's MoveNext: name its outer method's type (`LevelLoader.<Load>c__Iterator0` -> `LevelLoader.<Load>`).
            if (t != null && t.DeclaringType != null && t.Name.StartsWith("<"))
            {
                int end = t.Name.IndexOf('>');
                return t.DeclaringType.Name + "." + (end > 0 ? t.Name.Substring(0, end + 1) : t.Name);
            }
            return (t != null ? t.Name : "?") + "." + m.Name;
        }

        private static bool InLoad()
        {
            return _on && GameLoading.Now && !PlayerRef.AtTitleScreen;
        }

        private static bool InSaveLoad()
        {
            if (!_saveLoad && GameLoading.SaveLoadUnderWay) _saveLoad = true;
            return _saveLoad && InLoad();
        }

        /// What a patched method calls instead of GC.Collect().
        public static void Collect(int caller)
        {
            bool saveLoad = InSaveLoad();
            if (Skip && !_defer.OnCall(false, saveLoad, _firstSweep != null)) { Count(caller, true, 0); return; }
            long t0 = Stopwatch.GetTimestamp();
            GC.Collect();
            if (saveLoad) Count(caller, false, (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency);
        }

        /// What a patched method calls instead of Resources.UnloadUnusedAssets().
        public static AsyncOperation Unload(int caller)
        {
            bool saveLoad = InSaveLoad();
            if (Skip && !_defer.OnCall(true, saveLoad, _firstSweep != null)) { Count(caller, true, 0); return _firstSweep; }
            long t0 = Stopwatch.GetTimestamp();
            AsyncOperation op = Resources.UnloadUnusedAssets();
            if (!saveLoad) return op;
            if (_firstSweep == null) _firstSweep = op;
            Count(caller, false, (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency);
            return op;
        }

        /// LoadSave.Activation's MoveNext: at its 0.5 s wait, the held-back clean-ups run.
        private static void FlushPostfix(object __instance, bool __result)
        {
            try
            {
                if (!_on || !__result || _defer.Flushed || (int)_pc.GetValue(__instance) != LoadWaitSpeed.WaitState) return;
                if (!InSaveLoad()) return;
                Flush("at the 0.5 s wait");
            }
            catch (Exception) { }
        }

        private static void Flush(string where)
        {
            bool gc, sweep;
            _defer.Flush(out gc, out sweep);
            if (!gc && !sweep) { _flushNote = ""; return; }
            long t0 = Stopwatch.GetTimestamp();
            if (sweep) Resources.UnloadUnusedAssets();
            if (gc) GC.Collect();
            _flushNote = "; ran " + (sweep ? "a sweep" : "") + (sweep && gc ? " and " : "") + (gc ? "a GC.Collect" : "") + " " + where + " (" +
                         ((Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency).ToString("0") + " ms)";
        }

        private static void Count(int caller, bool skipped, double ms)
        {
            if (caller < 0 || caller >= _ran.Length) return;
            if (skipped) { _skipped[caller]++; Skipped++; }
            else { _ran[caller]++; _ms[caller] += ms; }
        }

        /// Once a frame (PerfPatches.Tick): the load's line when it ends.
        public static void Tick()
        {
            if (!_on) return;
            if (!_saveLoad && GameLoading.SaveLoadUnderWay) _saveLoad = true;
            bool load = InLoad();
            if (load == _inLoad) return;
            _inLoad = load;
            if (load) return;
            if (!_saveLoad) { Reset(); return; }   // a new game: nothing held, no line
            if (!_defer.Flushed) Flush("at the load's end (no 0.5 s wait seen)");
            List<string> parts = new List<string>();
            int gcRan = 0, gcSkipped = 0, swRan = 0, swSkipped = 0;
            double gcMs = 0, swMs = 0;
            for (int i = 0; i < _ran.Length; i++)
            {
                if (_ran[i] == 0 && _skipped[i] == 0) continue;
                if (_isGc[i]) { gcRan += _ran[i]; gcSkipped += _skipped[i]; gcMs += _ms[i]; }
                else { swRan += _ran[i]; swSkipped += _skipped[i]; swMs += _ms[i]; }
                parts.Add(_labels[i] + " " + _ran[i] + (_skipped[i] > 0 ? " (+" + _skipped[i] + " held)" : "") + " " + _ms[i].ToString("0") + " ms");
            }
            _log.LogInfo("Load clean-ups: GC.Collect ran " + gcRan + " (" + gcMs.ToString("0") + " ms), held " + gcSkipped +
                         "; sweeps ran " + swRan + " (" + swMs.ToString("0") + " ms to start), held " + swSkipped + _flushNote +
                         (Skip ? "" : " (counting only)") + (parts.Count > 0 ? " - " + string.Join(", ", parts.ToArray()) : "") + ".");
            Reset();
        }

        private static void Reset()
        {
            for (int i = 0; i < _ran.Length; i++) { _ran[i] = 0; _skipped[i] = 0; _ms[i] = 0; }
            _defer.Reset();
            _saveLoad = false;
            _firstSweep = null;
            _flushNote = "";
        }

        /// `call GC.Collect()` -> `ldc.i4 n; call Collect(int)`;
        /// `call Resources.UnloadUnusedAssets()` -> `ldc.i4 n; call Unload(int)`
        /// (labels and blocks move to the ldc). The numbers come from the
        /// method being patched, so a re-run by another patch keeps them.
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            MethodInfo collect = typeof(LoadCleanups).GetMethod("Collect", BindingFlags.Static | BindingFlags.Public);
            MethodInfo unload = typeof(LoadCleanups).GetMethod("Unload", BindingFlags.Static | BindingFlags.Public);
            int gcNo, swNo;
            if (original == null || !_gcNo.TryGetValue(original, out gcNo)) gcNo = -1;
            if (original == null || !_swNo.TryGetValue(original, out swNo)) swNo = -1;
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].opcode != OpCodes.Call) continue;
                MethodInfo m = list[i].operand as MethodInfo;
                bool gc = Equals(m, _gc);
                if (!gc && !Equals(m, _sweep)) continue;
                CodeInstruction ld = new CodeInstruction(OpCodes.Ldc_I4, gc ? gcNo : swNo);
                ld.labels.AddRange(list[i].labels);
                list[i].labels.Clear();
                ld.blocks.AddRange(list[i].blocks);
                list[i].blocks.Clear();
                list[i].operand = gc ? collect : unload;
                list.Insert(i, ld);
                i++;
                _patchFound++;
            }
            return list;
        }
    }
}
