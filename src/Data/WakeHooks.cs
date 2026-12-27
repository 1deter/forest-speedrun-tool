using System;
using System.Collections.Generic;
using System.Reflection;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Which methods have to be hooked to hear of every script of a type as
    // the engine wakes it (Game/WakeNotes, T-2616). The engine calls the one
    // declared nearest to the script's own class, private ones too, and a
    // derived class need not call its base's: each class that can stand in
    // the world is looked at by itself.
    // ------------------------------------------------------------------
    public static class WakeHooks
    {
        private const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// Each wanted type -> those of `all` that are it or derived from it and can be made.
        public static Dictionary<Type, List<Type>> Made(IList<Type> wanted, IList<Type> all, Type root)
        {
            Dictionary<Type, List<Type>> made = new Dictionary<Type, List<Type>>();
            for (int i = 0; i < wanted.Count; i++) made[wanted[i]] = new List<Type>();
            for (int i = 0; i < all.Count; i++)
            {
                Type t = all[i];
                if (t == null || t.IsAbstract || t.IsInterface || t.ContainsGenericParameters) continue;
                List<Type> into;
                for (Type b = t; b != null && b != root; b = b.BaseType) if (made.TryGetValue(b, out into)) into.Add(t);
            }
            return made;
        }

        /// The method of that name the engine calls on a `t`; null = none, or one that can't be hooked.
        public static MethodInfo Nearest(Type t, Type root, string name)
        {
            for (; t != null && t != root; t = t.BaseType)
            {
                MethodInfo m = t.GetMethod(name, Own, null, Type.EmptyTypes, null);
                if (m != null) return m.IsAbstract || t.IsGenericType ? null : m;
            }
            return null;
        }

        /// The methods to hook for all of `made`, each once; null when one of them has none, so that not all would be heard of.
        public static List<MethodInfo> For(IList<Type> made, Type root, string name)
        {
            List<MethodInfo> hooks = new List<MethodInfo>();
            for (int i = 0; i < made.Count; i++)
            {
                MethodInfo m = Nearest(made[i], root, name);
                if (m == null) return null;
                bool had = false;
                for (int k = 0; k < hooks.Count && !had; k++) had = hooks[k].MethodHandle.Equals(m.MethodHandle);
                if (!had) hooks.Add(m);
            }
            return hooks.Count > 0 ? hooks : null;
        }
    }
}
