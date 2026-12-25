using System;
using System.Collections.Generic;
using System.Reflection;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Named fields of a live object, taken and written back later: what a
    // replay's start puts over the watcher's own stats beside health and
    // food (T-2511: battery, strength, sanity, skills...). Of a field
    // that holds a number, a bool, an enum or a string the value itself;
    // of one that holds a plain object that object's own such fields,
    // written into whatever object is there then, so nothing the game
    // refers to is replaced. Arrays, Unity objects and anything deeper
    // are left alone. Reflection only, no game name: tested on plain classes.
    // ------------------------------------------------------------------
    public sealed class OwnValues
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private struct Kept
        {
            public FieldInfo Outer;   // null: Field is the object's own
            public FieldInfo Field;
            public object Value;
        }

        private readonly List<Kept> _kept = new List<Kept>();

        public int Count { get { return _kept.Count; } }

        /// Takes the fields of `of`; the names it does not have, "" when all are there.
        public string Take(object of, string[] names)
        {
            _kept.Clear();
            string missing = "";
            for (int i = 0; i < names.Length; i++)
            {
                FieldInfo f = of.GetType().GetField(names[i], Inst);
                if (f == null) { missing += (missing.Length > 0 ? ", " : "") + names[i]; continue; }
                if (Plain(f.FieldType)) { Add(null, f, f.GetValue(of)); continue; }
                object inner = Held(f) ? f.GetValue(of) : null;
                if (inner == null) continue;
                FieldInfo[] own = inner.GetType().GetFields(Inst);
                for (int k = 0; k < own.Length; k++)
                    if (Plain(own[k].FieldType) && !own[k].IsInitOnly) Add(f, own[k], own[k].GetValue(inner));
            }
            return missing;
        }

        /// Writes them back into `to`; how many differed.
        public int Put(object to)
        {
            int changed = 0;
            for (int i = 0; i < _kept.Count; i++)
            {
                Kept k = _kept[i];
                object at = k.Outer != null ? k.Outer.GetValue(to) : to;
                if (at == null || !k.Field.DeclaringType.IsInstanceOfType(at)) continue;
                if (Equals(k.Field.GetValue(at), k.Value)) continue;
                k.Field.SetValue(at, k.Value);
                changed++;
            }
            return changed;
        }

        private void Add(FieldInfo outer, FieldInfo field, object value)
        {
            Kept k;
            k.Outer = outer;
            k.Field = field;
            k.Value = value;
            _kept.Add(k);
        }

        private static bool Plain(Type t) { return t.IsPrimitive || t.IsEnum || t == typeof(string); }

        // An object of its own, not one of Unity's and no list.
        private static bool Held(FieldInfo f)
        {
            Type t = f.FieldType;
            if (!t.IsClass || t.IsArray || typeof(Delegate).IsAssignableFrom(t)) return false;
            for (Type b = t; b != null; b = b.BaseType)
                if (b.FullName == "UnityEngine.Object") return false;   // by name: this file is the website's too
            return true;
        }
    }
}
