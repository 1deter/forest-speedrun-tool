using System;
using System.Reflection;
using System.Reflection.Emit;

namespace ForestOverlay.Game
{
    /// A call of a game method with one `out` parameter: what it returned
    /// (an int, or an int enum's number), and the value it put out.
    public delegate int OutValue<T>(object target, out T value);
    /// The same, for one that puts out a struct with a place in it.
    public delegate int OutPlace(object target, out float x, out float y, out float z);

    // ------------------------------------------------------------------
    // OutCall with no garbage (T-1357). MethodInfo.Invoke boxes what the
    // method returns and what it puts out, 50 to 190 bytes a call; the
    // sounds ask up to 64 running ones five times a second and read each of
    // up to 1,800 starts a minute. These emit the call once, as
    // FastField does for fields. Null when the method does not fit or
    // emitting fails: the caller then asks through OutCall as before.
    // ------------------------------------------------------------------
    public static class FastOut
    {
        /// T: int for an int enum, object for any class, else the parameter's own type.
        public static OutValue<T> Value<T>(MethodInfo m)
        {
            Type put = Put(m);
            if (put == null) return null;
            bool fits = put == typeof(T) || (typeof(T) == typeof(object) && !put.IsValueType) || (typeof(T) == typeof(int) && IsInt(put));
            if (!fits) return null;
            try
            {
                DynamicMethod dm = new DynamicMethod("Out_" + m.Name, typeof(int), new[] { typeof(object), typeof(T).MakeByRefType() }, typeof(FastOut).Module, true);
                ILGenerator il = dm.GetILGenerator();
                LocalBuilder value = Call(il, m, put);
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Ldloc, value);
                if (typeof(T).IsValueType) il.Emit(OpCodes.Stobj, typeof(T));
                else il.Emit(OpCodes.Stind_Ref);
                il.Emit(OpCodes.Ret);
                return (OutValue<T>)dm.CreateDelegate(typeof(OutValue<T>));
            }
            catch (Exception) { return null; }
        }

        /// For an `out` struct whose field `place` is a struct with the floats x, y and z.
        public static OutPlace Place(MethodInfo m, string place)
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type put = Put(m);
            FieldInfo at = put != null && put.IsValueType ? put.GetField(place, any) : null;
            if (at == null || !at.FieldType.IsValueType) return null;
            FieldInfo[] parts = { at.FieldType.GetField("x", any), at.FieldType.GetField("y", any), at.FieldType.GetField("z", any) };
            for (int i = 0; i < parts.Length; i++) if (parts[i] == null || parts[i].FieldType != typeof(float)) return null;
            try
            {
                Type f = typeof(float).MakeByRefType();
                DynamicMethod dm = new DynamicMethod("Out_" + m.Name, typeof(int), new[] { typeof(object), f, f, f }, typeof(FastOut).Module, true);
                ILGenerator il = dm.GetILGenerator();
                LocalBuilder value = Call(il, m, put);
                for (int i = 0; i < parts.Length; i++)
                {
                    il.Emit(i == 0 ? OpCodes.Ldarg_1 : i == 1 ? OpCodes.Ldarg_2 : OpCodes.Ldarg_3);
                    il.Emit(OpCodes.Ldloca, value);
                    il.Emit(OpCodes.Ldflda, at);
                    il.Emit(OpCodes.Ldfld, parts[i]);
                    il.Emit(OpCodes.Stind_R4);
                }
                il.Emit(OpCodes.Ret);
                return (OutPlace)dm.CreateDelegate(typeof(OutPlace));
            }
            catch (Exception) { return null; }
        }

        // Makes the call; what it returned is left on the stack.
        private static LocalBuilder Call(ILGenerator il, MethodInfo m, Type put)
        {
            LocalBuilder value = il.DeclareLocal(put);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Castclass, m.DeclaringType);
            il.Emit(OpCodes.Ldloca, value);
            il.Emit(OpCodes.Callvirt, m);
            return value;
        }

        // The type the method puts out; null when it is not `int M(out X)` of a class.
        private static Type Put(MethodInfo m)
        {
            if (m == null || m.IsStatic || m.DeclaringType.IsValueType || !IsInt(m.ReturnType)) return null;
            ParameterInfo[] p = m.GetParameters();
            return p.Length == 1 && p[0].IsOut && p[0].ParameterType.IsByRef ? p[0].ParameterType.GetElementType() : null;
        }

        private static bool IsInt(Type t)
        {
            return t == typeof(int) || (t.IsEnum && Enum.GetUnderlyingType(t) == typeof(int));
        }
    }
}
