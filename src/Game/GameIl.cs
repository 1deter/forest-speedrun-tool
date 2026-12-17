using System;
using System.Collections.Generic;
using System.Reflection;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Which game methods call a given method (Dev build): a byte scan of
    // Assembly-CSharp's method bodies for `call <token>` whose token
    // resolves to the target - the runtime twin of tools/ILScan's `refs`.
    // A false byte match (0x28 inside another operand) is rare and the
    // caller's transpiler confirms each hit. Generic definitions, abstract
    // methods and type initializers (already run) are skipped.
    // Used by MainCameraCache (T-0798) and LoadCleanups (T-0794).
    // ------------------------------------------------------------------
    public static class GameIl
    {
        public static List<MethodBase> Callers(MethodBase target)
        {
            List<MethodBase> found = new List<MethodBase>();
            if (target == null) return found;
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
            for (int a = 0; a < asms.Length; a++)
            {
                string n;
                try { n = asms[a].GetName().Name; }
                catch (Exception) { continue; }
                if (!n.StartsWith("Assembly-CSharp")) continue;
                Type[] types;
                try { types = asms[a].GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types; }
                catch (Exception) { continue; }
                Dictionary<int, bool> isTarget = new Dictionary<int, bool>();
                for (int ti = 0; ti < types.Length; ti++)
                {
                    Type t = types[ti];
                    if (t == null || t.IsGenericTypeDefinition) continue;
                    List<MethodBase> ms = new List<MethodBase>();
                    try { ms.AddRange(t.GetMethods(all)); ms.AddRange(t.GetConstructors(all)); }
                    catch (Exception) { continue; }
                    for (int mi = 0; mi < ms.Count; mi++)
                    {
                        MethodBase m = ms[mi];
                        if (m.IsGenericMethodDefinition || m.IsAbstract || (m.IsConstructor && m.IsStatic)) continue;   // a type initializer has run already
                        byte[] il;
                        try { MethodBody body = m.GetMethodBody(); il = body == null ? null : body.GetILAsByteArray(); }
                        catch (Exception) { continue; }
                        if (il == null) continue;
                        for (int i = 0; i + 4 < il.Length; i++)
                        {
                            if (il[i] != 0x28) continue;
                            int token = il[i + 1] | (il[i + 2] << 8) | (il[i + 3] << 16) | (il[i + 4] << 24);
                            bool hit;
                            if (!isTarget.TryGetValue(token, out hit))
                            {
                                try { hit = Equals(m.Module.ResolveMethod(token), target); }
                                catch (Exception) { hit = false; }
                                isTarget[token] = hit;
                            }
                            if (hit) { found.Add(m); break; }
                        }
                    }
                }
            }
            return found;
        }
    }
}
