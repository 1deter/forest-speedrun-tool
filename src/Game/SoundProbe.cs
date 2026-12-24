using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Dev only, over the bridge: does one patch hear every sound the game
    // starts (T-1196)? In IL every FMOD sound starts in
    // FMOD.Studio.EventInstance.start(), but its body is one native call,
    // so Mono may have inlined it into callers a patch then misses. This
    // counts the starts it sees, by event path and place, beside the ways
    // in that lead there (an emitter, an animation event, the footsteps'
    // method), so a way in with calls and no starts shows.
    //
    //   call static:ForestOverlay.Game.SoundProbe Begin
    //   call static:ForestOverlay.Game.SoundProbe Report
    //   call static:ForestOverlay.Game.SoundProbe End
    //   call static:ForestOverlay.Game.SoundProbe Play event:/...
    // ------------------------------------------------------------------
    public static class SoundProbe
    {
        private sealed class Seen
        {
            public int Count;
            public string OneShot = "?";
            public Vector3 Last;
            public bool Placed;
        }

        private const int MaxPaths = 300;

        private static Harmony _harmony;
        private static MethodInfo _getDescription, _getPath, _isOneshot, _get3D;
        private static readonly Dictionary<string, Seen> Paths = new Dictionary<string, Seen>();
        private static readonly string[] WayNames = { "FMOD_StudioEventEmitter.StartEvent", "FMOD_AnimationEventHandler.playFMODEvent", "FMOD_StudioSystem.PlayOneShot (private)" };
        private static readonly int[] Ways = new int[3];
        private static readonly bool[] WayFound = new bool[3];
        private static int _starts, _failed;
        private static float _since;
        private static double _spentMs, _worstMs;
        private static string _error;

        public static string Begin()
        {
            End();
            Paths.Clear();
            Array.Clear(Ways, 0, Ways.Length);
            _starts = 0;
            _failed = 0;
            _spentMs = 0;
            _worstMs = 0;
            _error = null;
            _since = Time.realtimeSinceStartup;
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type ev = GameBridge.FindGameType("FMOD.Studio.EventInstance");
            Type desc = GameBridge.FindGameType("FMOD.Studio.EventDescription");
            MethodInfo start = ev != null ? ev.GetMethod("start", inst, null, Type.EmptyTypes, null) : null;
            if (start == null || desc == null) return "FMOD.Studio.EventInstance.start not found";
            _getDescription = ev.GetMethod("getDescription", inst);
            _get3D = ev.GetMethod("get3DAttributes", inst);
            _getPath = desc.GetMethod("getPath", inst);
            _isOneshot = desc.GetMethod("isOneshot", inst);
            _harmony = new Harmony(OverlayPlugin.PluginGuid + ".soundprobe");
            _harmony.Patch(start, Own("StartPrefix"));
            Way(0, GameBridge.FindGameType("FMOD_StudioEventEmitter"), "StartEvent", 0);
            Way(1, GameBridge.FindGameType("FMOD_AnimationEventHandler"), "playFMODEvent", 1);
            Way(2, GameBridge.FindGameType("FMOD_StudioSystem"), "PlayOneShot", 4);
            return "listening (path " + (_getPath != null) + ", place " + (_get3D != null) + ", one-shot " + (_isOneshot != null) + ")";
        }

        private static HarmonyMethod Own(string name)
        {
            return new HarmonyMethod(typeof(SoundProbe).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));
        }

        private static void Way(int i, Type t, string method, int parameters)
        {
            WayFound[i] = false;
            if (t == null) return;
            foreach (MethodInfo m in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (m.Name != method || m.GetParameters().Length != parameters) continue;
                _harmony.Patch(m, Own("Way" + i));
                WayFound[i] = true;
                return;
            }
        }

        public static string End()
        {
            if (_harmony == null) return "was not listening";
            _harmony.UnpatchSelf();
            _harmony = null;
            return "stopped";
        }

        /// Plays an event once where the player stands (does a path read here sound the same from outside?).
        public static string Play(string path)
        {
            Transform cam = Camera.main != null ? Camera.main.transform : null;
            if (cam == null) return "no camera";
            return UiSound.Play(path, cam.position + cam.forward * 2f, null) ? "played " + path : "not played";
        }

        public static string Report()
        {
            float s = Mathf.Max(0.01f, Time.realtimeSinceStartup - _since);
            StringBuilder sb = new StringBuilder();
            sb.Append("start() seen ").Append(_starts).Append(" times in ").Append(s.ToString("0")).Append(" s (")
              .Append((_starts * 60f / s).ToString("0")).Append(" a minute), ").Append(_failed).Append(" unreadable; reading one ")
              .Append((_starts > 0 ? _spentMs / _starts : 0).ToString("0.0000")).Append(" ms mean, ").Append(_worstMs.ToString("0.000")).Append(" worst");
            if (_error != null) sb.Append("; first error ").Append(_error);
            for (int i = 0; i < Ways.Length; i++)
                sb.Append('\n').Append(WayNames[i]).Append(": ").Append(WayFound[i] ? Ways[i] + " call(s)" : "not found");
            List<string> names = new List<string>(Paths.Keys);
            names.Sort(delegate(string a, string b) { return Paths[b].Count.CompareTo(Paths[a].Count); });
            for (int i = 0; i < names.Count; i++)
            {
                Seen e = Paths[names[i]];
                sb.Append('\n').Append(e.Count).Append(" x ").Append(names[i]).Append(" one-shot ").Append(e.OneShot)
                  .Append(e.Placed ? " last at " + e.Last.ToString("F1") : " no place");
            }
            return sb.ToString();
        }

        private static void Way0() { Ways[0]++; }
        private static void Way1() { Ways[1]++; }
        private static void Way2() { Ways[2]++; }

        // Read-only; never throws into the game.
        private static void StartPrefix(object __instance)
        {
            long t0 = Stopwatch.GetTimestamp();
            _starts++;
            try
            {
                object[] a = new object[1];
                _getDescription.Invoke(__instance, a);
                object d = a[0];
                a = new object[1];
                _getPath.Invoke(d, a);
                string path = a[0] as string ?? "(none)";
                Seen e;
                if (!Paths.TryGetValue(path, out e))
                {
                    if (Paths.Count >= MaxPaths) return;
                    Paths[path] = e = new Seen();
                    if (_isOneshot != null)
                    {
                        a = new object[1];
                        _isOneshot.Invoke(d, a);
                        e.OneShot = Convert.ToString(a[0]);
                    }
                }
                e.Count++;
                if (_get3D != null)
                {
                    a = new object[1];
                    _get3D.Invoke(__instance, a);
                    object p = ActorPlace(a[0]);
                    if (p != null) { e.Last = (Vector3)p; e.Placed = true; }
                }
            }
            catch (Exception ex)
            {
                _failed++;
                if (_error == null) _error = (ex.InnerException ?? ex).Message;
            }
            double ms = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency;
            _spentMs += ms;
            if (ms > _worstMs) _worstMs = ms;
        }

        private static object ActorPlace(object attributes)
        {
            if (attributes == null) return null;
            FieldInfo pos = attributes.GetType().GetField("position");
            object v = pos != null ? pos.GetValue(attributes) : null;
            if (v == null) return null;
            Type t = v.GetType();
            FieldInfo x = t.GetField("x"), y = t.GetField("y"), z = t.GetField("z");
            if (x == null || y == null || z == null) return null;
            return new Vector3((float)x.GetValue(v), (float)y.GetValue(v), (float)z.GetValue(v));
        }
    }
}
