using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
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
    // coroutine, Invoke), use a field that Awake or the scene fills, or show
    // something in its own window: Game/ConsoleCode reads that from each
    // command's IL, a few a frame, and only the rest are offered. A real
    // console (the cheat on) is used when there is one.
    // ------------------------------------------------------------------
    internal sealed class GameConsole
    {
        private const int PerFrame = 2;

        private readonly ManualLogSource _log;
        private Type _type;
        private ConsoleCode _code;
        private int _next;
        private float _lookAgain;
        private GameObject _holder;
        private Component _own;
        private bool _lightUsed;
        private readonly Dictionary<string, MethodInfo> _methods = new Dictionary<string, MethodInfo>();
        private readonly List<string> _lines = new List<string>(), _left = new List<string>();
        private bool _failed;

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
                if (_type == null)
                {
                    if (GameBridge.FindGameType("PlayerStats") == null) return;   // the game's code is not there yet
                    Sorted = true;
                    _log.LogWarning("Game console: TheForest.DebugConsole not found, none of the game's commands are offered.");
                    return;
                }
                _code = new ConsoleCode(_type, "UnityEngine.MonoBehaviour");
                if (_code.Trouble.Length > 0) _log.LogWarning("Game console: " + _code.Trouble + ".");
            }
            for (int n = 0; n < PerFrame && _next < ConsoleCommands.Rows.Length; n++, _next++)
            {
                string row = ConsoleCommands.Rows[_next], method = ConsoleCommands.MethodOf(row), name = ConsoleCommands.NameOf(method);
                MethodInfo m = _code.Command(method);
                string fault = m == null ? "not found" : ConsoleCommands.Fault(method, _code.Look(m));
                if (fault != null) { _left.Add(name + " (" + fault + ")"); continue; }
                _methods[name] = m;
                offer(row);
            }
            if (_next < ConsoleCommands.Rows.Length) return;
            Sorted = true;
            _log.LogInfo("Game console: " + _methods.Count + " commands offered, " + _left.Count + " left out: " + string.Join(", ", _left.ToArray()) + ".");
        }

        // --- running one -----------------------------------------------------------------------

        /// Runs the command; `answer` is what the game said first ("" nothing). False: it threw,
        /// logged an error, or its answer says that it did nothing.
        public bool Run(string name, string arg, out string answer)
        {
            answer = "";
            MethodInfo m;
            if (!_methods.TryGetValue(name, out m)) { answer = "not offered"; return false; }
            object on = m.IsStatic ? null : Console();
            if (on == null && !m.IsStatic) { answer = "no console"; return false; }
            if (name == "cavelight") _lightUsed = true;
            _lines.Clear();
            _failed = false;
            Application.logMessageReceived += Heard;
            try { m.Invoke(on, new object[] { arg }); }
            catch (TargetInvocationException ex)
            {
                _failed = true;
                _log.LogWarning("Game console: " + name + " threw: " + (ex.InnerException ?? ex));
            }
            catch (Exception ex) { _failed = true; _log.LogWarning("Game console: " + name + " threw: " + ex); }
            finally { Application.logMessageReceived -= Heard; }
            // a list is long: whole in the log, its first line in the notice
            for (int i = 0; i < _lines.Count; i++) _log.LogInfo("Game console: " + name + ": " + _lines[i]);
            bool refused;
            answer = ConsoleCommands.Answer(name, _lines, out refused);
            if (!_failed) return !refused;
            answer = "the game could not do it, see the log";
            return false;
        }

        private const int LinesMax = 300;

        private void Heard(string text, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _failed = true;
            if (_lines.Count < LinesMax) _lines.Add(text);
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
            _lightUsed = false;
            LampOff();   // it stays on the player without the console
        }

        /// The lamp the game's _caveLight hangs on the player; null when there is none.
        private static Transform Lamp()
        {
            Component player = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Transform") as Component;
            return player != null ? player.transform.Find("CaveLight") : null;
        }

        /// The lamp is there and lit.
        public static bool LampOn()
        {
            Transform light = Lamp();
            return light != null && light.gameObject.activeSelf;
        }

        /// Takes the lamp off; true when there was one.
        public static bool LampOff()
        {
            Transform light = Lamp();
            if (light == null) return false;
            // At once: the game keeps the lamp in a field, and a `cavelight on` in this same frame would
            // light one that is only waiting to go.
            UnityEngine.Object.DestroyImmediate(light.gameObject);
            return true;
        }

        /// What `cavelight` and `speed` left, taken away as the scene of a Full load takes it (T-2517): a
        /// loaded state has the game's own light and speed. "" when there was nothing. A speed of 0 is a
        /// menu's or the first-move wait's and stays.
        public static string LeftByCommands()
        {
            string note = LampOff() ? "the cavelight lamp off" : "";
            float speed = Time.timeScale;
            if (!SpeedCheck.Irregular(speed)) return note;
            Time.timeScale = 1f;
            return note + (note.Length > 0 ? ", " : "") + "game speed " + CommandArg.Text(speed) + " -> 1";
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
