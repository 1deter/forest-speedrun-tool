using System;
using System.Reflection;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // One overload of a method, by its parameters' type names. GetMethod
    // (name) throws AmbiguousMatchException once a method has two (the
    // game's ItemUtils.ApplyEffectsToStats, T-1047), and naming the types
    // takes Type objects the caller may not have. Pure reflection.
    // ------------------------------------------------------------------
    public static class MethodPick
    {
        /// The method `name` of `type` whose parameters' short type names
        /// ("Int32", "StatEffect[]") are exactly `parameters`; null = none.
        public static MethodInfo Find(Type type, BindingFlags flags, string name, params string[] parameters)
        {
            if (type == null) return null;
            MethodInfo[] all = type.GetMethods(flags);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].Name != name) continue;
                ParameterInfo[] p = all[i].GetParameters();
                bool same = p.Length == parameters.Length;
                for (int k = 0; same && k < p.Length; k++) same = p[k].ParameterType.Name == parameters[k];
                if (same) return all[i];
            }
            return null;
        }
    }
}
