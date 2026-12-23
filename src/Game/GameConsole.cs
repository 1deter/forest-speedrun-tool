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
    // Runs the game's own console commands without its console (T-1443;
    // docs/game-notes.md *The game ships a debug console*).
    //
    // TheForest.DebugConsole destroys itself in Awake unless
    // Cheats.DebugConsole is on, so one is added to a GameObject that is
    // never active: Awake does not run, and its commands (`_name`, one
    // argument) can be called. Proved live 2026-12-22 with _caveLight and
    // _checkDay. What such a console cannot do is go on after the call (a
    // coroutine, Invoke) or use a field that Awake or the scene fills:
    // Sort reads that from each command's IL, a few a frame, and only the
    // rest are offered. A real console (the cheat on) is used when there is
    // one.
    // ------------------------------------------------------------------
    internal sealed class GameConsole
    {
        private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private const int PerFrame = 2, Depth = 4;

        private readonly ManualLogSource _log;
        private Type _type;
        private int _next;
        private float _lookAgain;
        private GameObject _holder;
        private Component _own;
        private bool _lightUsed;
        private readonly Dictionary<string, MethodInfo> _methods = new Dictionary<string, MethodInfo>();
        private readonly List<string> _lines = new List<string>(), _left = new List<string>();
        private string _error;

        public GameConsole(ManualLogSource log) { _log = log; }

        /// Every command has been looked at.
        public bool Sorted { get; private set; }

        /// The command `name` is offered.
        public bool Has(string name) { return _methods.ContainsKey(name); }

        // --- which commands can run ------------------------------------------------------------

        /// Looks at the next few commands; `offer` gets the row of each one that can run.
        public void Sort(Action<string> offer)
        {
            if (Sorted) return;
            if (_type == null)
            {
                if (Time.unscaledTime < _lookAgain) return;
                _lookAgain = Time.unscaledTime + 2f;
                _type = GameBridge.FindGameType("TheForest.DebugConsole");
                if (_type == null) return;
                ReadWakes();
            }
            for (int n = 0; n < PerFrame && _next < ConsoleCommands.Rows.Length; n++, _next++)
            {
                string row = ConsoleCommands.Rows[_next], method = ConsoleCommands.MethodOf(row), name = ConsoleCommands.NameOf(method);
                MethodInfo m = Method(method);
                string fault = m == null ? "not found" : ConsoleCommands.Fault(method, Look(m));
                if (fault != null) { _left.Add(name + " (" + fault + ")"); continue; }
                _methods[name] = m;
                offer(row);
            }
            if (_next < ConsoleCommands.Rows.Length) return;
            Sorted = true;
            _log.LogInfo("Game console: " + _methods.Count + " commands offered, " + _left.Count + " left out: " + string.Join(", ", _left.ToArray()) + ".");
        }

        private MethodInfo Method(string name)
        {
            foreach (MethodInfo m in _type.GetMethods(All))
                if (m.Name == name && m.GetParameters().Length == 1) return m;
            return null;
        }

        // The console's fields that its constructor fills, and those its start does.
        private readonly HashSet<FieldInfo> _made = new HashSet<FieldInfo>(), _woken = new HashSet<FieldInfo>();

        private void ReadWakes()
        {
            foreach (ConstructorInfo c in _type.GetConstructors(All)) Written(c, _made);
            string[] wakes = { "Awake", "OnEnable", "Start" };
            for (int i = 0; i < wakes.Length; i++)
            {
                MethodInfo m = _type.GetMethod(wakes[i], All, null, Type.EmptyTypes, null);
                if (m != null) Written(m, _woken);
            }
        }

        private void Written(MethodBase m, HashSet<FieldInfo> into)
        {
            try
            {
                foreach (KeyValuePair<OpCode, object> c in PatchProcessor.ReadMethodBody(m))
                {
                    FieldInfo f = c.Value as FieldInfo;
                    if (f != null && f.DeclaringType == _type && c.Key == OpCodes.Stfld) into.Add(f);
                }
            }
            catch (Exception ex) { _log.LogWarning("Game console: " + m.Name + " not read: " + ex.Message); }
        }

        private ConsoleCommands.Facts Look(MethodInfo m)
        {
            ConsoleCommands.Facts f = new ConsoleCommands.Facts();
            List<FieldInfo> read = new List<FieldInfo>();
            HashSet<FieldInfo> written = new HashSet<FieldInfo>();
            try { Walk(m, f, read, written, new HashSet<MethodBase>(), 0); }
            catch (Exception ex) { f.Unread = ex.GetType().Name; return f; }
            for (int i = 0; i < read.Count && f.Field.Length == 0; i++)
            {
                FieldInfo r = read[i];
                if (written.Contains(r) || _made.Contains(r)) continue;
                if (_woken.Contains(r) || !r.FieldType.IsValueType) f.Field = r.Name;
            }
            return f;
        }

        // The command's code and that of the console's own methods it calls.
        private void Walk(MethodBase m, ConsoleCommands.Facts f, List<FieldInfo> read, HashSet<FieldInfo> written, HashSet<MethodBase> seen, int depth)
        {
            if (!seen.Add(m) || m.IsAbstract) return;
            foreach (KeyValuePair<OpCode, object> c in PatchProcessor.ReadMethodBody(m))
            {
                FieldInfo field = c.Value as FieldInfo;
                if (field != null && field.DeclaringType == _type)
                {
                    if (c.Key == OpCodes.Stfld) written.Add(field);
                    else if (c.Key == OpCodes.Ldfld || c.Key == OpCodes.Ldflda) read.Add(field);
                    continue;
                }
                MethodBase to = c.Value as MethodBase;
                if (to == null) continue;
                // on another object it would do, but which one it is cannot be told here
                if (to.DeclaringType == typeof(MonoBehaviour) && (to.Name.StartsWith("StartCoroutine", StringComparison.Ordinal) || to.Name.StartsWith("Invoke", StringComparison.Ordinal))) f.Later = true;
                if (to.DeclaringType != _type) continue;
                if (depth >= Depth) throw new InvalidOperationException("too deep");
                Walk(to, f, read, written, seen, depth + 1);
            }
        }

        // --- running one -----------------------------------------------------------------------

        /// Runs the command; `answer` is what the game said first ("" nothing). False: it threw,
        /// logged an error, or only said how it is written.
        public bool Run(string name, string arg, out string answer)
        {
            answer = "";
            MethodInfo m;
            if (!_methods.TryGetValue(name, out m)) { answer = "not offered"; return false; }
            object on = m.IsStatic ? null : Console();
            if (on == null && !m.IsStatic) { answer = "no console"; return false; }
            if (name == "cavelight") _lightUsed = true;
            _lines.Clear();
            _error = null;
            Application.logMessageReceived += Heard;
            try { m.Invoke(on, new object[] { arg }); }
            catch (TargetInvocationException ex)
            {
                Exception why = ex.InnerException ?? ex;
                _error = why.Message;
                _log.LogWarning("Game console: " + name + " threw: " + why);
            }
            catch (Exception ex) { _error = ex.Message; _log.LogWarning("Game console: " + name + " threw: " + ex); }
            finally { Application.logMessageReceived -= Heard; }
            // a list is long: whole in the log, its first line in the notice
            for (int i = 0; i < _lines.Count; i++) _log.LogInfo("Game console: " + name + ": " + _lines[i]);
            bool usage;
            answer = ConsoleCommands.Answer(_lines, out usage);
            if (_error == null) return !usage;
            bool none;
            answer = ConsoleCommands.Answer(new[] { _error }, out none);
            return false;
        }

        private const int LinesMax = 300;

        private void Heard(string text, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) { if (_error == null) _error = text; }
            else if (_lines.Count < LinesMax) _lines.Add(text);
        }

        private Component Console()
        {
            Component real = GameBridge.ReadStaticField("TheForest.DebugConsole", "Instance") as Component;
            if (real != null && !ReferenceEquals(real, _own)) return real;
            if (_own != null) return _own;
            _holder = new GameObject("ForestOverlay.GameConsole");
            _holder.SetActive(false);   // before the component: its Awake must not run
            UnityEngine.Object.DontDestroyOnLoad(_holder);
            return _own = _holder.AddComponent(_type);
        }

        public void Close()
        {
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
            _holder = null;
            _own = null;
            if (!_lightUsed) return;
            // the lamp _caveLight hangs on the player stays without it
            Component player = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Transform") as Component;
            Transform light = player != null ? player.transform.Find("CaveLight") : null;
            if (light != null) UnityEngine.Object.Destroy(light.gameObject);
        }

        /// An enum of the game's: its names.
        public static string[] NamesOf(string type)
        {
            Type t = GameBridge.FindGameType(type);
            return t != null && t.IsEnum ? Enum.GetNames(t) : new string[0];
        }
    }

    /// What `give`, `remove` and `time` do (T-1443), by the calls the restores use.
    internal static class GameTools
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static MethodInfo _add, _remove, _amount;

        /// Adds (or with a count below 0 takes) an item; how many it came to, or -1 when the game cannot be asked.
        public static int Give(int id, int count)
        {
            UnityEngine.Object inv = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Inventory") as UnityEngine.Object;
            if (inv == null) return -1;
            if (_add == null)
            {
                Type t = inv.GetType();
                _amount = t.GetMethod("AmountOf", Inst, null, new[] { typeof(int), typeof(bool) }, null);
                _remove = MethodPick.Find(t, Inst, "RemoveItem", "Int32", "Int32", "Boolean", "Boolean");
                _add = MethodPick.Find(t, Inst, "AddItem", "Int32", "Int32", "Boolean", "Boolean", "ItemProperties");
            }
            if (_add == null || _remove == null || _amount == null) return -1;
            int had = Amount(inv, id);
            if (count < 0) count = -Math.Min(-count, had);
            if (count > 0) _add.Invoke(inv, new object[] { id, count, true, false, null });
            else if (count < 0) _remove.Invoke(inv, new object[] { id, -count, false, false });
            return Math.Abs(Amount(inv, id) - had);
        }

        private static int Amount(object inv, int id) { return (int)_amount.Invoke(inv, new object[] { id, false }); }

        /// Sets the clock to `degrees` (ConsoleCommands.Degrees), the sun with it; false when it cannot be found.
        public static bool SetTime(float degrees)
        {
            UnityEngine.Object atm = GameBridge.ReadStaticField("TheForestAtmosphere", "Instance") as UnityEngine.Object;
            FieldInfo time = atm != null ? atm.GetType().GetField("TimeOfDay", Inst) : null;
            if (time == null || time.FieldType != typeof(float)) return false;
            time.SetValue(atm, degrees);
            SunSync.Check();   // else the sun eases there, round through the night
            return true;
        }
    }
}
