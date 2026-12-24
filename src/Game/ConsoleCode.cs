using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using ForestOverlay.Data;
using HarmonyLib;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Reads from the IL of the game's console what each of its commands
    // needs of it (T-1443): the command's own code and that of the
    // console's methods it calls. Data/ConsoleCommands.Fault says which
    // answer rules it out. No game or Unity type in here: it is tested on
    // a class of the tests' own.
    // ------------------------------------------------------------------
    internal sealed class ConsoleCode
    {
        private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private const int Depth = 6;

        private readonly Type _type;
        private readonly string _behaviour;
        // The console's fields that are filled when it is made, those its start fills, and those its frame and window read.
        private readonly HashSet<FieldInfo> _made = new HashSet<FieldInfo>(), _woken = new HashSet<FieldInfo>(), _shown = new HashSet<FieldInfo>();

        /// What went wrong reading its own start ("" nothing).
        public string Trouble { get; private set; }

        /// `behaviour`: the full name of the class whose StartCoroutine / Invoke go on after a call.
        public ConsoleCode(Type console, string behaviour)
        {
            _type = console;
            _behaviour = behaviour;
            Trouble = "";
            foreach (ConstructorInfo c in console.GetConstructors(All)) Own(c, null, _made);
            foreach (string wake in new[] { "Awake", "OnEnable", "Start" }) Own(Named(wake), null, _woken);
            foreach (string frame in new[] { "Update", "LateUpdate", "FixedUpdate", "OnGUI" }) Own(Named(frame), _shown, null);
        }

        private MethodInfo Named(string name) { return _type.GetMethod(name, All, null, Type.EmptyTypes, null); }

        /// The method of a command: its one-argument one.
        public MethodInfo Command(string method)
        {
            foreach (MethodInfo m in _type.GetMethods(All))
                if (m.Name == method && m.GetParameters().Length == 1) return m;
            return null;
        }

        // Every field that `m` and what it calls of the console read or write.
        private void Own(MethodBase m, HashSet<FieldInfo> read, HashSet<FieldInfo> written)
        {
            if (m == null) return;
            try { Walk(m, null, read ?? new HashSet<FieldInfo>(), written ?? new HashSet<FieldInfo>(), new HashSet<MethodBase>(), 0); }
            catch (Exception ex) { Trouble += (Trouble.Length > 0 ? ", " : "") + m.Name + " not read (" + ex.Message + ")"; }
        }

        public ConsoleCommands.Facts Look(MethodInfo m)
        {
            ConsoleCommands.Facts f = new ConsoleCommands.Facts();
            HashSet<FieldInfo> read = new HashSet<FieldInfo>(), written = new HashSet<FieldInfo>();
            try { Walk(m, f, read, written, new HashSet<MethodBase>(), 0); }
            catch (Exception ex) { f.Unread = ex.GetType().Name; return f; }
            foreach (FieldInfo r in read)
            {
                if (written.Contains(r) || _made.Contains(r)) continue;
                // filled by its start, or by the scene (nothing in the code gives it a value)
                if (_woken.Contains(r) || (!r.IsLiteral && !r.FieldType.IsValueType)) { f.Field = r.Name; break; }
            }
            foreach (FieldInfo w in written) if (_shown.Contains(w)) { f.Shown = w.Name; break; }
            return f;
        }

        private void Walk(MethodBase m, ConsoleCommands.Facts f, HashSet<FieldInfo> read, HashSet<FieldInfo> written, HashSet<MethodBase> seen, int depth)
        {
            if (m.IsAbstract || !seen.Add(m)) return;
            foreach (KeyValuePair<OpCode, object> c in PatchProcessor.ReadMethodBody(m))
            {
                FieldInfo field = c.Value as FieldInfo;
                if (field != null)
                {
                    if (field.DeclaringType != _type) continue;
                    if (c.Key == OpCodes.Stfld || c.Key == OpCodes.Stsfld) written.Add(field);
                    else read.Add(field);
                    continue;
                }
                MethodBase to = c.Value as MethodBase;
                if (to == null || to.DeclaringType == null) continue;
                // on another object it would do, but which one it is cannot be told here
                if (f != null && to.DeclaringType.FullName == _behaviour
                    && (to.Name.StartsWith("StartCoroutine", StringComparison.Ordinal) || to.Name.StartsWith("Invoke", StringComparison.Ordinal))) f.Later = true;
                if (to.DeclaringType != _type) continue;
                if (depth >= Depth) { if (f != null) throw new InvalidOperationException("too deep"); continue; }
                Walk(to, f, read, written, seen, depth + 1);
            }
        }
    }
}
