using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Every sound the game starts during a timed run, for the replay
    // (T-1196; Data/SoundTrack). Read-only.
    //
    // WHAT (game-notes *Bombs as a replay sees them*; proved on the PC
    // 2026-12-22 with Game/SoundProbe): every FMOD sound starts in
    // FMOD.Studio.EventInstance.start(), footsteps, voices, emitters and
    // the cannibals' too, with its place already set. 0.016 to 0.031 ms to
    // read one; 220 a minute in normal play, 1,800 in a fight.
    //
    // The game drops a 3D sound that is too far to hear before it gets
    // here, so what comes is what the runner could hear.
    //
    // A sound that is not a one-shot runs until something stops it. Those
    // are asked five times a second whether they still play and where.
    // ------------------------------------------------------------------
    public static class SoundWatch
    {
        private struct Started
        {
            public string Path;
            public bool Runs;
            public Vector3 P;
            public object Instance;   // kept for a running one only
        }

        private struct Running
        {
            public object Instance;
            public int Sound;
        }

        private sealed class Known
        {
            public string Path;
            public bool Runs;
            public bool Wanted;
        }

        /// Set while a timed run records. Off, the patch returns at once.
        public static bool Recording;
        /// Set while the overlay plays one of its own (Game/UiSound).
        public static bool Own;
        public static string Status = "not installed";
        /// Sounds of this run that could not be read.
        public static int Failed;

        private const int MaxPending = 256;
        private const int MaxRunning = 64;
        private const float AskEvery = 0.2f;

        private static readonly List<Started> Pending = new List<Started>();
        private static readonly List<Running> Live = new List<Running>();
        private static readonly Dictionary<string, Known> ByPath = new Dictionary<string, Known>();
        private static readonly object[] Out = new object[1];
        private static Harmony _harmony;
        private static MethodInfo _description, _path, _oneShot, _place, _state;
        private static FieldInfo _position, _x, _y, _z;
        private static float _askAt;

        public static void Install(ManualLogSource log, string harmonyId)
        {
            try
            {
                const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                Type ev = GameBridge.FindGameType("FMOD.Studio.EventInstance");
                Type desc = GameBridge.FindGameType("FMOD.Studio.EventDescription");
                MethodInfo start = ev != null ? ev.GetMethod("start", inst, null, Type.EmptyTypes, null) : null;
                if (ev != null)
                {
                    _description = ev.GetMethod("getDescription", inst);
                    _place = ev.GetMethod("get3DAttributes", inst);
                    _state = ev.GetMethod("getPlaybackState", inst);
                }
                if (desc != null)
                {
                    _path = desc.GetMethod("getPath", inst);
                    _oneShot = desc.GetMethod("isOneshot", inst);
                }
                if (start == null || _description == null || _place == null || _state == null || _path == null || _oneShot == null)
                    Status = "off, the game's FMOD is not as expected (start " + (start != null) + ", getDescription " + (_description != null) +
                             ", get3DAttributes " + (_place != null) + ", getPlaybackState " + (_state != null) + ", getPath " + (_path != null) +
                             ", isOneshot " + (_oneShot != null) + ")";
                else
                {
                    _harmony = new Harmony(harmonyId + ".soundwatch");
                    _harmony.Patch(start, new HarmonyMethod(typeof(SoundWatch).GetMethod("StartPrefix", BindingFlags.Static | BindingFlags.NonPublic)));
                    Status = "watching the game's sounds";
                }
            }
            catch (Exception e) { Status = "error: " + e.Message; }
            if (log != null) log.LogInfo("Replay sounds: " + Status + ".");
        }

        public static void Uninstall()
        {
            Recording = false;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            Reset();
        }

        /// A run began or ended: nothing carries over.
        public static void Reset()
        {
            Pending.Clear();
            Live.Clear();
            Failed = 0;
            _askAt = 0f;
        }

        /// RunRecorder.PropSource: the sounds started since the last frame,
        /// and the running ones' places and ends.
        public static void Read(RunRecorder run, float t, bool full)
        {
            if (Pending.Count == 0 && Live.Count == 0) return;
            SoundSet set = run.Sounds();
            if (set == null) return;
            for (int i = 0; i < Pending.Count; i++)
            {
                Started s = Pending[i];
                if (s.Instance != null && IsLive(s.Instance)) continue;   // started over while it runs: the same sound
                int sound = set.Add(t, s.Path, s.Runs, s.P);
                if (sound < 0 || s.Instance == null) continue;
                if (Live.Count >= MaxRunning) { set.Stop(sound, t); continue; }   // never one without an end
                Running r;
                r.Instance = s.Instance;
                r.Sound = sound;
                Live.Add(r);
            }
            Pending.Clear();
            if (Live.Count == 0 || t < _askAt) return;
            _askAt = t + AskEvery;
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                Running r = Live[i];
                bool on;
                Vector3 p;
                try { on = Plays(r.Instance); p = on ? Place(r.Instance) : Vector3.zero; }
                catch (Exception) { on = false; p = Vector3.zero; Failed++; }
                if (on) { set.Move(r.Sound, t, p); continue; }
                set.Stop(r.Sound, t);
                Live.RemoveAt(i);
            }
        }

        private static bool IsLive(object instance)
        {
            for (int i = 0; i < Live.Count; i++) if (ReferenceEquals(Live[i].Instance, instance)) return true;
            return false;
        }

        /// FMOD's PLAYBACK_STATE by name: STOPPED, or a call that did not
        /// answer OK (the instance was let go), is an end.
        private static bool Plays(object instance)
        {
            object result = _state.Invoke(instance, Out);
            return Convert.ToInt32(result) == 0 && Out[0] != null && Out[0].ToString() != "STOPPED";
        }

        private static Vector3 Place(object instance)
        {
            _place.Invoke(instance, Out);
            object a = Out[0];
            if (_position == null)
            {
                _position = a.GetType().GetField("position");
                Type v = _position.FieldType;
                _x = v.GetField("x");
                _y = v.GetField("y");
                _z = v.GetField("z");
            }
            object p = _position.GetValue(a);
            return new Vector3((float)_x.GetValue(p), (float)_y.GetValue(p), (float)_z.GetValue(p));
        }

        // Read-only; never throws into the game.
        private static void StartPrefix(object __instance)
        {
            if (!Recording || Own || Pending.Count >= MaxPending) return;
            try
            {
                _description.Invoke(__instance, Out);
                object d = Out[0];
                _path.Invoke(d, Out);
                string path = Out[0] as string;
                if (string.IsNullOrEmpty(path)) return;
                Known k;
                if (!ByPath.TryGetValue(path, out k))
                {
                    k = new Known();
                    k.Path = path;
                    k.Wanted = SoundSet.Wanted(path);
                    if (k.Wanted)
                    {
                        _oneShot.Invoke(d, Out);
                        k.Runs = !(Out[0] is bool) || !(bool)Out[0];
                    }
                    ByPath[path] = k;
                }
                if (!k.Wanted) return;
                Started s;
                s.Path = k.Path;
                s.Runs = k.Runs;
                s.P = Place(__instance);
                s.Instance = k.Runs ? __instance : null;
                Pending.Add(s);
            }
            catch (Exception) { Failed++; }
        }
    }
}
