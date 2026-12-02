using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ParitySampler
{
    // ------------------------------------------------------------------
    // Writes any game value as JSON by reading FIELDS only (the read rules,
    // tasks/notes/T-0533.md "Sampler"). No game property or method is
    // called; on a game object we only read its fields. What is called:
    // BCL members on BCL values (string, enum names, collection counts and
    // indexers, Delegate.GetInvocationList) and Unity's Object == null /
    // .name (native, read-only).
    //
    // Shapes: scalars as themselves; Unity vectors / colours as arrays;
    // a Unity object as "Type:name" or "destroyed:Type"; a delegate as
    // {"delegate": n}; an array or BCL collection as its values when they
    // are scalars and at most 32, else {"n": count}; an array of PlayMaker
    // style named variables (fields `name` + `value`) as {name: value};
    // any other object as its fields while depth lasts, else "obj:Type".
    // ------------------------------------------------------------------
    internal static class Values
    {
        private const int SmallList = 32;
        private const int NamedMax = 512;
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private static readonly Dictionary<Type, FieldInfo[]> FieldCache = new Dictionary<Type, FieldInfo[]>();

        public static void Write(Json j, object v, int depth)
        {
            if (v == null) { j.Null(); return; }
            Type t = v.GetType();

            if (WriteScalar(j, v, t)) return;

            UnityEngine.Object u = v as UnityEngine.Object;
            if (!ReferenceEquals(u, null))
            {
                if (u == null) j.Val("destroyed:" + t.Name);
                else j.Val(t.Name + ":" + u.name);
                return;
            }

            Delegate d = v as Delegate;
            if (d != null)
            {
                j.Obj().KV("delegate", d.GetInvocationList().Length).EndObj();
                return;
            }

            Array arr = v as Array;
            if (arr != null && arr.Rank != 1)
            {
                j.Obj().KV("n", arr.Length).KV("rank", arr.Rank).EndObj();
                return;
            }
            if (arr != null)
            {
                WriteList(j, arr, arr.Length, t.GetElementType(), depth);
                return;
            }

            if (Allowed.IsBcl(t) && (t.IsGenericType || v is ICollection))
            {
                int n = Allowed.BclCount(v);
                IList list = v as IList;
                Type[] args = t.GetGenericArguments();
                if (list != null && args.Length == 1 && n >= 0) { WriteList(j, list, list.Count, args[0], depth); return; }
                j.Obj().KV("n", n).EndObj();
                return;
            }

            if (depth > 0)
            {
                Fields(j, v, depth - 1);
                return;
            }
            j.Val((t.IsValueType ? "struct:" : "obj:") + t.Name);
        }

        /// Write, but a value that throws midway becomes "error:Type" and
        /// leaves the record well-formed (written aside, then spliced in).
        public static void SafeWrite(Json j, object v, int depth)
        {
            Json sub = new Json();
            try { Write(sub, v, depth); }
            catch (Exception ex) { j.Val("error:" + ex.GetType().Name); return; }
            j.Raw(sub.ToString());
        }

        /// The object's instance fields as a JSON object, from its own type
        /// down to (not into) Unity's / the BCL's base classes.
        public static void Fields(Json j, object obj, int depth)
        {
            UnityEngine.Object u = obj as UnityEngine.Object;
            if (!ReferenceEquals(u, null) && u == null) { j.Val("destroyed:" + obj.GetType().Name); return; }
            j.Obj();
            if (obj != null)
            {
                FieldInfo[] fs = InstanceFields(obj.GetType());
                for (int i = 0; i < fs.Length; i++)
                {
                    j.Key(fs[i].Name);
                    object fv;
                    try { fv = fs[i].GetValue(obj); }
                    catch (Exception ex) { j.Val("error:" + ex.GetType().Name); continue; }
                    SafeWrite(j, fv, depth);
                }
            }
            j.EndObj();
        }

        /// The value of one named instance field, null when absent.
        public static object Field(object obj, string name)
        {
            if (obj == null) return null;
            FieldInfo f = Find(obj.GetType(), name);
            return f != null ? f.GetValue(obj) : null;
        }

        public static FieldInfo Find(Type t, string name)
        {
            for (Type c = t; c != null && !StopAt(c); c = c.BaseType)
            {
                FieldInfo f = c.GetField(name, Inst);
                if (f != null) return f;
            }
            return null;
        }

        public static FieldInfo[] InstanceFields(Type t)
        {
            FieldInfo[] fs;
            if (FieldCache.TryGetValue(t, out fs)) return fs;
            List<FieldInfo> list = new List<FieldInfo>();
            HashSet<string> seen = new HashSet<string>();
            for (Type c = t; c != null && !StopAt(c); c = c.BaseType)
            {
                FieldInfo[] own = c.GetFields(Inst);
                for (int i = 0; i < own.Length; i++)
                {
                    if (own[i].FieldType.IsPointer) continue;
                    if (!seen.Add(own[i].Name)) continue;   // a shadowed base field: the derived one wins
                    list.Add(own[i]);
                }
            }
            fs = list.ToArray();
            FieldCache[t] = fs;
            return fs;
        }

        private static bool StopAt(Type c)
        {
            return c == typeof(object) || c == typeof(UnityEngine.Object) || c == typeof(Component) ||
                   c == typeof(Behaviour) || c == typeof(MonoBehaviour) || c == typeof(ScriptableObject) ||
                   c == typeof(ValueType) || c == typeof(Enum);
        }

        public static bool IsScalarType(Type t)
        {
            return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal) ||
                   t == typeof(Vector2) || t == typeof(Vector3) || t == typeof(Vector4) ||
                   t == typeof(Quaternion) || t == typeof(Color) || t == typeof(Color32);
        }

        private static bool WriteScalar(Json j, object v, Type t)
        {
            if (t == typeof(string)) { j.Val((string)v); return true; }
            if (t == typeof(bool)) { j.Bool((bool)v); return true; }
            if (t.IsEnum) { j.Val(v.ToString()); return true; }
            if (t == typeof(float)) { j.Num((float)v); return true; }
            if (t == typeof(double)) { j.Num((double)v); return true; }
            if (t == typeof(int)) { j.Int((int)v); return true; }
            if (t == typeof(long)) { j.Int((long)v); return true; }
            if (t == typeof(short)) { j.Int((short)v); return true; }
            if (t == typeof(byte)) { j.Int((byte)v); return true; }
            if (t == typeof(sbyte)) { j.Int((sbyte)v); return true; }
            if (t == typeof(ushort)) { j.Int((ushort)v); return true; }
            if (t == typeof(uint)) { j.Int((uint)v); return true; }
            if (t == typeof(ulong)) { j.Val(((ulong)v).ToString()); return true; }
            if (t == typeof(char)) { j.Val(((char)v).ToString()); return true; }
            if (t == typeof(decimal)) { j.Val(((decimal)v).ToString(System.Globalization.CultureInfo.InvariantCulture)); return true; }
            if (t == typeof(IntPtr) || t == typeof(UIntPtr)) { j.Val("ptr"); return true; }
            if (t == typeof(Vector3)) { Vector3 a = (Vector3)v; j.Arr().Num(a.x).Num(a.y).Num(a.z).EndArr(); return true; }
            if (t == typeof(Vector2)) { Vector2 a = (Vector2)v; j.Arr().Num(a.x).Num(a.y).EndArr(); return true; }
            if (t == typeof(Vector4)) { Vector4 a = (Vector4)v; j.Arr().Num(a.x).Num(a.y).Num(a.z).Num(a.w).EndArr(); return true; }
            if (t == typeof(Quaternion)) { Quaternion a = (Quaternion)v; j.Arr().Num(a.x).Num(a.y).Num(a.z).Num(a.w).EndArr(); return true; }
            if (t == typeof(Color)) { Color a = (Color)v; j.Arr().Num(a.r).Num(a.g).Num(a.b).Num(a.a).EndArr(); return true; }
            if (t == typeof(Color32)) { Color32 a = (Color32)v; j.Arr().Int(a.r).Int(a.g).Int(a.b).Int(a.a).EndArr(); return true; }
            return false;
        }

        private static void WriteList(Json j, IList list, int count, Type elem, int depth)
        {
            if (elem != null && IsScalarType(elem) && count <= SmallList)
            {
                j.Arr();
                for (int i = 0; i < count; i++) Write(j, list[i], 0);
                j.EndArr();
                return;
            }
            if (elem != null && !elem.IsValueType && count > 0 && count <= NamedMax)
            {
                FieldInfo name = Find(elem, "name");
                FieldInfo value = name != null && name.FieldType == typeof(string) ? FindValue(elem) : null;
                if (value != null)
                {
                    // PlayMaker-style named variables: {name: value} (each element's own value field).
                    j.Obj();
                    for (int i = 0; i < count; i++)
                    {
                        object e = list[i];
                        if (e == null) continue;
                        FieldInfo ev = Find(e.GetType(), "value");
                        j.Key((string)name.GetValue(e) ?? "?");
                        if (ev == null) j.Null(); else Write(j, ev.GetValue(e), 0);
                    }
                    j.EndObj();
                    return;
                }
            }
            j.Obj().KV("n", count).EndObj();
        }

        private static FieldInfo FindValue(Type elem)
        {
            return Find(elem, "value");
        }
    }
}
