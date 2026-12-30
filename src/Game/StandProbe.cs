using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Dev only, over the bridge: what goes on while a replay stands
    // (denis, 2026-12-30: the shine on pickups, the sound).
    //
    //   call static:ForestOverlay.Game.StandProbe Sounds       twice, some seconds apart
    //   call static:ForestOverlay.Game.StandProbe Pause master|bus|unity true|false
    //   call static:ForestOverlay.Game.StandProbe Movers       twice, some seconds apart
    //
    // Each line says what it read last time and now, so what moves shows.
    // ------------------------------------------------------------------
    public static class StandProbe
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const int MostLines = 60;
        private static readonly Dictionary<string, string> Last = new Dictionary<string, string>();

        // --- sounds ------------------------------------------------------------------

        public static string Sounds()
        {
            StringBuilder o = new StringBuilder();
            Head(o);
            try
            {
                object group = Master();
                if (group == null) o.Append("no master channel group\n");
                else Group(o, group, "master", 0);
            }
            catch (Exception e) { Failed(o, "groups", e); }
            try
            {
                object bus = Bus(o);
                if (bus != null) Say(o, "bus:/ paused", Out(bus, "getPaused"));
            }
            catch (Exception e) { Failed(o, "bus", e); }
            try { Emitters(o); }
            catch (Exception e) { Failed(o, "emitters", e); }
            o.Append("AudioListener.pause ").Append(AudioListener.pause).Append(", volume ").Append(AudioListener.volume.ToString("0.00")).Append('\n');
            AudioSource[] all = UnityEngine.Object.FindObjectsOfType<AudioSource>();
            for (int i = 0; i < all.Length; i++)
                if (all[i].isPlaying) Say(o, "AudioSource " + TransformPath.Of(all[i].transform) + " " + (all[i].clip != null ? all[i].clip.name : "-"), all[i].time.ToString("0.00"));
            return o.ToString();
        }

        /// Pauses by one way alone, to hear which one works.
        public static string Pause(string way, string on)
        {
            bool yes = on == "true";
            if (way == "unity") { AudioListener.pause = yes; return "AudioListener.pause = " + yes; }
            StringBuilder o = new StringBuilder();
            object what = way == "bus" ? Bus(o) : way == "master" ? Master() : null;
            MethodInfo set = what != null ? what.GetType().GetMethod("setPaused", new[] { typeof(bool) }) : null;
            if (set == null) return "nothing to pause for " + way + "; " + o;
            return way + " setPaused " + yes + ": " + set.Invoke(what, new object[] { yes });
        }

        private static object System_()
        {
            Type t = GameBridge.FindGameType("FMOD_StudioSystem");
            PropertyInfo p = t != null ? t.GetProperty("instance", Any) : null;
            return p != null ? p.GetValue(null, null) : null;
        }

        private static object Master()
        {
            object s = System_();
            FieldInfo low = s != null ? s.GetType().GetField("LowLevelSystem", Any) : null;
            object sys = low != null ? low.GetValue(s) : null;
            return sys != null ? OutValue(sys, "getMasterChannelGroup") : null;
        }

        private static object Bus(StringBuilder o)
        {
            object s = System_();
            Type studio = GameBridge.FindGameType("FMOD.Studio.System");
            object sys = null;
            for (Type t = s != null ? s.GetType() : null; t != null && sys == null; t = t.BaseType)
                foreach (FieldInfo f in t.GetFields(Any | BindingFlags.DeclaredOnly))
                    if (f.FieldType == studio) sys = f.GetValue(s) ?? sys;
            if (sys == null) { o.Append("no FMOD.Studio.System in FMOD_StudioSystem\n"); return null; }
            foreach (string name in new[] { "getBus", "getMixerStrip" })
                foreach (MethodInfo m in studio.GetMethods())
                {
                    ParameterInfo[] p = m.GetParameters();
                    if (m.Name != name || p.Length < 2 || p[0].ParameterType != typeof(string) || !p[1].IsOut) continue;
                    object[] a = new object[p.Length];
                    a[0] = "bus:/";
                    for (int i = 2; i < p.Length; i++) a[i] = p[i].ParameterType.IsValueType ? Activator.CreateInstance(p[i].ParameterType) : null;
                    object result = m.Invoke(sys, a);
                    if (a[1] != null) return a[1];
                    o.Append(name).Append(" bus:/ gave ").Append(result).Append('\n');
                }
            o.Append("no way to the bus:/ found; methods:");
            foreach (MethodInfo m in studio.GetMethods()) if (m.Name.StartsWith("get", StringComparison.Ordinal)) o.Append(' ').Append(m.Name);
            o.Append('\n');
            return null;
        }

        // A paused group's own clock stands: its first number.
        private static void Group(StringBuilder o, object group, string name, int deep)
        {
            object[] clock = { null, null };
            foreach (MethodInfo m in group.GetType().GetMethods())
                if (m.Name == "getDSPClock" && m.GetParameters().Length == 2) { clock = new object[] { 0UL, 0UL }; m.Invoke(group, clock); }
            Say(o, "group " + name, "paused " + Out(group, "getPaused") + ", channels " + Out(group, "getNumChannels") + ", clock " + clock[0]);
            if (deep >= 3) return;
            object many = OutValue(group, "getNumGroups");
            MethodInfo get = group.GetType().GetMethod("getGroup");
            for (int i = 0; get != null && many is int && i < (int)many && i < 12; i++)
            {
                object[] a = { i, null };
                get.Invoke(group, a);
                if (a[1] != null) Group(o, a[1], name + "/" + i, deep + 1);
            }
        }

        // Each playing emitter's place in its event.
        private static void Emitters(StringBuilder o)
        {
            Type t = GameBridge.FindGameType("FMOD_StudioEventEmitter"), ev = GameBridge.FindGameType("FMOD.Studio.EventInstance");
            if (t == null || ev == null) { o.Append("no emitters\n"); return; }
            FieldInfo path = t.GetField("path", Any), kept = null;
            foreach (FieldInfo f in t.GetFields(Any)) if (f.FieldType == ev) kept = f;
            int said = 0;
            foreach (UnityEngine.Object e in UnityEngine.Object.FindObjectsOfType(t))
            {
                object one = kept != null ? kept.GetValue(e) : null;
                if (one == null || said >= MostLines) continue;
                string state = Out(one, "getPlaybackState");
                if (state == "STOPPED" || state.StartsWith("ERR", StringComparison.Ordinal)) continue;
                said++;
                Say(o, "emitter " + e.GetInstanceID() + " " + (path != null ? path.GetValue(e) : "?"), state + ", paused " + Out(one, "getPaused") + ", at " + Out(one, "getTimelinePosition"));
            }
        }

        // --- what moves ----------------------------------------------------------------

        public static string Movers()
        {
            StringBuilder o = new StringBuilder();
            Head(o);
            Say(o, "_SheenTime as a number", Shader.GetGlobalFloat("_SheenTime").ToString("0.000"));
            Say(o, "_SheenTime as four", Shader.GetGlobalVector("_SheenTime").ToString("0.000"));
            foreach (Animator a in UnityEngine.Object.FindObjectsOfType<Animator>())
                if (a.isActiveAndEnabled && a.updateMode == AnimatorUpdateMode.UnscaledTime) o.Append("Animator on real time: ").Append(TransformPath.Of(a.transform)).Append('\n');
            // Numbers and texture places a script writes into a material that is drawn.
            HashSet<int> seen = new HashSet<int>();
            Dictionary<string, string> now = new Dictionary<string, string>();
            string[] floats = { "_Phase", "_Offset", "_Alpha", "_Cutoff", "_Intensity", "_EmissionScaleUI", "_TimeMult" };
            foreach (Renderer r in UnityEngine.Object.FindObjectsOfType<Renderer>())
            {
                if (!r.isVisible) continue;
                now["place of " + r.GetInstanceID() + " " + r.name] = r.transform.position.ToString("0.000") + r.transform.rotation.ToString("0.000");
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || !seen.Add(m.GetInstanceID())) continue;
                    StringBuilder v = new StringBuilder();
                    if (m.HasProperty("_MainTex")) v.Append(m.GetTextureOffset("_MainTex").ToString("0.000"));
                    if (m.HasProperty("_Color")) v.Append(m.GetColor("_Color").ToString("0.000"));
                    if (m.HasProperty("_EmissionColor")) v.Append(m.GetColor("_EmissionColor").ToString("0.000"));
                    foreach (string f in floats) if (m.HasProperty(f)) v.Append(' ').Append(m.GetFloat(f).ToString("0.000"));
                    now["material " + m.GetInstanceID() + " " + m.name + " (" + (m.shader != null ? m.shader.name : "-") + ") on " + r.name] = v.ToString();
                }
            }
            int said = 0, moved = 0;
            foreach (KeyValuePair<string, string> kv in now)
            {
                string was;
                bool other = Last.TryGetValue(kv.Key, out was) && was != kv.Value;
                Last[kv.Key] = kv.Value;
                if (!other) continue;
                moved++;
                if (said++ < MostLines) o.Append("MOVED ").Append(kv.Key).Append(": ").Append(was).Append(" -> ").Append(kv.Value).Append('\n');
            }
            o.Append(now.Count).Append(" looked at, ").Append(moved).Append(" moved since the last call\n");
            return o.ToString();
        }

        // --- helpers ---------------------------------------------------------------------

        private static void Head(StringBuilder o)
        {
            o.Append("real time ").Append(Time.realtimeSinceStartup.ToString("0.00")).Append(", game time ").Append(Time.time.ToString("0.00")).Append(", scale ").Append(Time.timeScale.ToString("0.##")).Append('\n');
        }

        private static void Say(StringBuilder o, string what, string now)
        {
            string was;
            bool known = Last.TryGetValue(what, out was);
            Last[what] = now;
            o.Append(known && was != now ? "MOVED " : "").Append(what).Append(": ").Append(known && was != now ? was + " -> " : "").Append(now).Append('\n');
        }

        private static void Failed(StringBuilder o, string what, Exception e)
        {
            e = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
            o.Append(what).Append(" failed: ").Append(e.GetType().Name).Append(": ").Append(e.Message).Append('\n');
        }

        private static object OutValue(object on, string method)
        {
            string result;
            return OutValue(on, method, out result);
        }

        private static object OutValue(object on, string method, out string result)
        {
            result = "no " + method;
            foreach (MethodInfo m in on.GetType().GetMethods())
            {
                ParameterInfo[] p = m.GetParameters();
                if (m.Name != method || p.Length != 1 || !p[0].ParameterType.IsByRef) continue;
                object[] a = { null };
                result = Convert.ToString(m.Invoke(on, a));
                return a[0];
            }
            return null;
        }

        private static string Out(object on, string method)
        {
            string result;
            object v = OutValue(on, method, out result);
            return result == "OK" ? Convert.ToString(v) : result;
        }
    }
}
