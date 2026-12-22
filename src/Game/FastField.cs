using System;
using System.Reflection;
using System.Reflection.Emit;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Field and property reads with no garbage, for the per-frame polls.
    //
    // FieldInfo.GetValue boxes every value-type answer (a bool, an int, an
    // enum: ~24-32 bytes on the heap each), and PropertyInfo.GetValue goes
    // through MethodBase.Invoke, which on this Mono also allocates. Read
    // once a frame - or once per inventory item four times a second - that
    // was a steady stream of garbage feeding the game's ~90 ms collections
    // (2026-10-04, the idle "overlay +KB/s" figure).
    //
    // These bind a delegate once: a DynamicMethod with a plain ldfld /
    // ldsfld for fields (as ClipWatch's bool getters already do), and
    // Delegate.CreateDelegate on the getter for properties. An enum field
    // read as int returns its value (the IL does not distinguish them).
    // When emitting fails, the getter falls back to the reflection read it
    // replaces, so behaviour never changes - only the garbage.
    // ------------------------------------------------------------------
    public static class FastField
    {
        /// `o => ((Declaring)o).field` as T. Null when `f` is null or
        /// static; T must be the field's type (or int for an int enum,
        /// object for any reference type).
        public static Func<object, T> Instance<T>(FieldInfo f)
        {
            if (f == null || f.IsStatic) return null;
            if (Compatible<T>(f.FieldType) && !f.DeclaringType.IsValueType)
            {
                try
                {
                    DynamicMethod dm = new DynamicMethod("Get_" + f.Name, typeof(T), new[] { typeof(object) }, typeof(FastField).Module, true);
                    ILGenerator il = dm.GetILGenerator();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Castclass, f.DeclaringType);
                    il.Emit(OpCodes.Ldfld, f);
                    il.Emit(OpCodes.Ret);
                    return (Func<object, T>)dm.CreateDelegate(typeof(Func<object, T>));
                }
                catch (Exception) { }
            }
            return delegate(object o) { return (T)Unbox(f.GetValue(o), typeof(T)); };
        }

        /// `(o, v) => ((Declaring)o).field = v`. Null when `f` is null or
        /// static; T must be the field's type (or a reference type it
        /// accepts). Falls back to FieldInfo.SetValue when emitting fails.
        public static Action<object, T> InstanceSetter<T>(FieldInfo f)
        {
            if (f == null || f.IsStatic) return null;
            if (f.FieldType == typeof(T) && !f.DeclaringType.IsValueType)
            {
                try
                {
                    DynamicMethod dm = new DynamicMethod("Set_" + f.Name, typeof(void), new[] { typeof(object), typeof(T) }, typeof(FastField).Module, true);
                    ILGenerator il = dm.GetILGenerator();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Castclass, f.DeclaringType);
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Stfld, f);
                    il.Emit(OpCodes.Ret);
                    return (Action<object, T>)dm.CreateDelegate(typeof(Action<object, T>));
                }
                catch (Exception) { }
            }
            return delegate(object o, T v) { f.SetValue(o, v); };
        }

        /// `() => Declaring.field` as T; null when `f` is null or not static.
        public static Func<T> Static<T>(FieldInfo f)
        {
            if (f == null || !f.IsStatic) return null;
            if (Compatible<T>(f.FieldType))
            {
                try
                {
                    DynamicMethod dm = new DynamicMethod("Get_" + f.Name, typeof(T), Type.EmptyTypes, typeof(FastField).Module, true);
                    ILGenerator il = dm.GetILGenerator();
                    il.Emit(OpCodes.Ldsfld, f);
                    il.Emit(OpCodes.Ret);
                    return (Func<T>)dm.CreateDelegate(typeof(Func<T>));
                }
                catch (Exception) { }
            }
            return delegate { return (T)Unbox(f.GetValue(null), typeof(T)); };
        }

        /// `v => Declaring.field = v`; null when `f` is null or not static, T must be the field's type.
        public static Action<T> StaticSetter<T>(FieldInfo f)
        {
            if (f == null || !f.IsStatic || f.FieldType != typeof(T)) return null;
            try
            {
                DynamicMethod dm = new DynamicMethod("Set_" + f.Name, typeof(void), new[] { typeof(T) }, typeof(FastField).Module, true);
                ILGenerator il = dm.GetILGenerator();
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Stsfld, f);
                il.Emit(OpCodes.Ret);
                return (Action<T>)dm.CreateDelegate(typeof(Action<T>));
            }
            catch (Exception) { }
            return delegate(T v) { f.SetValue(null, v); };
        }

        /// `o => ((Declaring)o).Property` as T, with no boxing (a Vector2, a
        /// bool, a Color straight off the getter). Null when `p` is null,
        /// static or has no getter; T must be the property's type (or object
        /// for any reference type). Falls back to PropertyInfo.GetValue when
        /// emitting fails.
        public static Func<object, T> InstanceProperty<T>(PropertyInfo p)
        {
            MethodInfo get = p != null ? p.GetGetMethod(true) : null;
            if (get == null || get.IsStatic) return null;
            if (Compatible<T>(p.PropertyType) && !get.DeclaringType.IsValueType)
            {
                try
                {
                    DynamicMethod dm = new DynamicMethod("GetP_" + p.Name, typeof(T), new[] { typeof(object) }, typeof(FastField).Module, true);
                    ILGenerator il = dm.GetILGenerator();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Castclass, get.DeclaringType);
                    il.Emit(OpCodes.Callvirt, get);
                    il.Emit(OpCodes.Ret);
                    return (Func<object, T>)dm.CreateDelegate(typeof(Func<object, T>));
                }
                catch (Exception) { }
            }
            return delegate(object o) { return (T)Unbox(p.GetValue(o, null), typeof(T)); };
        }

        /// An instance property's setter as a delegate (same shape as InstanceSetter); null when missing.
        public static Action<object, T> InstancePropertySetter<T>(PropertyInfo p)
        {
            MethodInfo set = p != null ? p.GetSetMethod(true) : null;
            if (set == null || set.IsStatic) return null;
            if (Compatible<T>(p.PropertyType) && !set.DeclaringType.IsValueType)
            {
                try
                {
                    DynamicMethod dm = new DynamicMethod("SetP_" + p.Name, typeof(void), new[] { typeof(object), typeof(T) }, typeof(FastField).Module, true);
                    ILGenerator il = dm.GetILGenerator();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Castclass, set.DeclaringType);
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Callvirt, set);
                    il.Emit(OpCodes.Ret);
                    return (Action<object, T>)dm.CreateDelegate(typeof(Action<object, T>));
                }
                catch (Exception) { }
            }
            return delegate(object o, T v) { p.SetValue(o, v, null); };
        }

        /// A static property's getter as a delegate; null when missing.
        public static Func<T> StaticProperty<T>(PropertyInfo p)
        {
            MethodInfo get = p != null ? p.GetGetMethod(true) : null;
            if (get == null || !get.IsStatic) return null;
            if (Compatible<T>(p.PropertyType))
            {
                try { return (Func<T>)Delegate.CreateDelegate(typeof(Func<T>), get); }
                catch (Exception) { }
            }
            return delegate { return (T)Unbox(p.GetValue(null, null), typeof(T)); };
        }

        // What ldfld leaves on the stack is usable as T.
        private static bool Compatible<T>(Type fieldType)
        {
            Type t = typeof(T);
            if (fieldType == t) return true;
            if (fieldType.IsEnum) return t == typeof(int) && Enum.GetUnderlyingType(fieldType) == typeof(int);
            return !t.IsValueType && !fieldType.IsValueType && t.IsAssignableFrom(fieldType);
        }

        // The fallback: an enum's boxed value read as int, the rest as is.
        private static object Unbox(object v, Type t)
        {
            if (v != null && t == typeof(int) && v.GetType().IsEnum) return Convert.ToInt32(v);
            return v;
        }
    }
}
