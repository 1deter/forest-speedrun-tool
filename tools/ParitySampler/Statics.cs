using System;
using System.Collections.Generic;
using System.Reflection;

namespace ParitySampler
{
    // ------------------------------------------------------------------
    // System 11: every managed static of the game's assemblies, under the
    // read rules. A type with a static constructor is read only once
    // ClassInit says its .cctor has run on its own; otherwise it is listed
    // under "cctor_not_run" (or "cctor_unknown" when the check is off) and
    // never touched. Literals (const) and [ThreadStatic] fields are skipped;
    // generic type definitions have no readable statics.
    // ------------------------------------------------------------------
    internal static class Statics
    {
        public static readonly string[] AssemblyNames =
        {
            "Assembly-CSharp", "Assembly-CSharp-firstpass", "Assembly-UnityScript",
            "Assembly-UnityScript-firstpass", "PlayMaker", "bolt", "bolt.user",
        };

        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private sealed class Entry
        {
            public Type Type;
            public FieldInfo[] Fields;
            public bool Ran;   // cached once true: a .cctor never un-runs
        }

        private static Dictionary<string, List<Entry>> _byAssembly;
        private static readonly Dictionary<Type, bool> RanCache = new Dictionary<Type, bool>();

        public static int TypeCount { get; private set; }

        /// Has t's .cctor run (or has it none)? Null = unknown (check off).
        /// Unless ClassInit.BaseProbe proved that a derived static read leaves
        /// the base alone, every base class's .cctor must have run too (the
        /// checker's fault, T-0533 round 2: a type with no .cctor of its own
        /// was read without looking at its base chain).
        public static bool? SafeToRead(Type t)
        {
            bool ran;
            if (RanCache.TryGetValue(t, out ran) && ran) return true;
            bool? r = true;
            for (Type c = t; c != null; c = c.BaseType)
            {
                if (c != t && ClassInit.DerivedReadInitsBase == false) break;
                if (c.TypeInitializer == null) continue;
                bool? cr = ClassInit.Ran(c);
                if (cr != true) { r = cr; break; }
            }
            if (r == true) RanCache[t] = true;
            return r;
        }

        /// One static field's value, or null with `gated` true when its
        /// type's .cctor has not run (nothing is read then).
        public static object Read(FieldInfo f, out bool gated)
        {
            gated = SafeToRead(f.DeclaringType) != true;
            return gated ? null : f.GetValue(null);
        }

        private static void Build()
        {
            _byAssembly = new Dictionary<string, List<Entry>>();
            Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
            for (int a = 0; a < asms.Length; a++)
            {
                string name = asms[a].GetName().Name;
                if (Array.IndexOf(AssemblyNames, name) < 0) continue;
                Type[] types;
                try { types = asms[a].GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types; }
                List<Entry> list = new List<Entry>();
                for (int i = 0; i < types.Length; i++)
                {
                    Type t = types[i];
                    if (t == null || t.ContainsGenericParameters) continue;
                    FieldInfo[] all;
                    try { all = t.GetFields(Stat); }
                    catch (Exception) { continue; }
                    List<FieldInfo> keep = new List<FieldInfo>();
                    for (int k = 0; k < all.Length; k++)
                    {
                        FieldInfo f = all[k];
                        if (f.IsLiteral || f.FieldType.IsPointer) continue;
                        if (f.IsDefined(typeof(ThreadStaticAttribute), false)) continue;
                        keep.Add(f);
                    }
                    if (keep.Count == 0) continue;
                    Entry e = new Entry { Type = t, Fields = keep.ToArray() };
                    list.Add(e);
                }
                list.Sort(delegate (Entry x, Entry y) { return string.CompareOrdinal(x.Type.FullName, y.Type.FullName); });
                _byAssembly[name] = list;
                TypeCount += list.Count;
            }
        }

        /// One record per assembly: {"type":"statics","asm":..,"values":{Type:{field:value}},
        /// "cctor_not_run":[...],"cctor_unknown":[...]}. Returns the counts.
        public static void Write(SampleFile file, string seq, ref int read, ref int gatedTypes)
        {
            if (_byAssembly == null) Build();
            foreach (KeyValuePair<string, List<Entry>> kv in _byAssembly)
            {
                Json j = new Json();
                List<string> notRun = new List<string>();
                List<string> unknown = new List<string>();
                j.Obj().KV("type", "statics").KV("seq", seq).KV("asm", kv.Key).Key("values").Obj();
                List<Entry> list = kv.Value;
                for (int i = 0; i < list.Count; i++)
                {
                    Entry e = list[i];
                    if (!e.Ran)
                    {
                        bool? r = SafeToRead(e.Type);
                        if (r == true) e.Ran = true;
                        else
                        {
                            (r == false ? notRun : unknown).Add(e.Type.FullName);
                            gatedTypes++;
                            continue;
                        }
                    }
                    j.Key(e.Type.FullName).Obj();
                    for (int k = 0; k < e.Fields.Length; k++)
                    {
                        j.Key(e.Fields[k].Name);
                        object v;
                        try { v = e.Fields[k].GetValue(null); }
                        catch (Exception ex) { j.Val("error:" + ex.GetType().Name); continue; }
                        Values.SafeWrite(j, v, 0);
                        read++;
                    }
                    j.EndObj();
                }
                j.EndObj();
                j.Key("cctor_not_run").Arr();
                for (int i = 0; i < notRun.Count; i++) j.Val(notRun[i]);
                j.EndArr().Key("cctor_unknown").Arr();
                for (int i = 0; i < unknown.Count; i++) j.Val(unknown[i]);
                j.EndArr().EndObj();
                file.Line(j.ToString());
            }
        }
    }
}
