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
        public static string FirstFailure;

        private const int MaxPending = 256;
        private const int MaxRunning = 64;
        private const float AskEvery = 0.2f;

        private static readonly List<Started> Pending = new List<Started>();
        private static readonly List<Running> Live = new List<Running>();
        private static readonly Dictionary<string, Known> ByPath = new Dictionary<string, Known>();
        private static Harmony _harmony;
        // By FMOD's own id of the event: its path is a new string at every asking.
        private static readonly Dictionary<Guid, Known> ById = new Dictionary<Guid, Known>();
        private static OutCall _description, _path, _oneShot, _place, _state;
        // The same calls with no garbage; null = asked through the ones above (T-1357).
        private static OutValue<object> _descriptionFast;
        private static OutValue<Guid> _idFast;
        private static OutValue<int> _stateFast;
        private static OutPlace _placeFast;
        private static int _stopped;
        private static FieldInfo _position, _x, _y, _z;
        private static float _askAt;
        private static ManualLogSource _log;

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            try
            {
                const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                Type ev = GameBridge.FindGameType("FMOD.Studio.EventInstance");
                Type desc = GameBridge.FindGameType("FMOD.Studio.EventDescription");
                MethodInfo start = ev != null ? ev.GetMethod("start", inst, null, Type.EmptyTypes, null) : null;
                if (ev != null)
                {
                    _description = Call(ev, "getDescription");
                    _place = Call(ev, "get3DAttributes");
                    _state = Call(ev, "getPlaybackState");
                }
                if (desc != null)
                {
                    _path = Call(desc, "getPath");
                    _oneShot = Call(desc, "isOneshot");
                }
                if (start == null || _description == null || _place == null || _state == null || _path == null || _oneShot == null)
                    Status = "off, the game's FMOD is not as expected (start " + (start != null) + ", getDescription " + (_description != null) +
                             ", get3DAttributes " + (_place != null) + ", getPlaybackState " + (_state != null) + ", getPath " + (_path != null) +
                             ", isOneshot " + (_oneShot != null) + ")";
                else
                {
                    _harmony = new Harmony(harmonyId + ".soundwatch");
                    _harmony.Patch(start, new HarmonyMethod(typeof(SoundWatch).GetMethod("StartPrefix", BindingFlags.Static | BindingFlags.NonPublic)));
                    Fast(ev, desc);
                    Status = "watching the game's sounds" + Slow();
                }
            }
            catch (Exception e) { Status = "error: " + e.Message; }
            if (log != null) log.LogInfo("Replay sounds: " + Status + ".");
        }

        // getID is FMOD's documented one, not seen in a dump of the game: without it each start reads its path.
        private static void Fast(Type ev, Type desc)
        {
            try
            {
                _descriptionFast = FastOut.Value<object>(Method(ev, "getDescription"));
                _idFast = FastOut.Value<Guid>(Method(desc, "getID"));
                _placeFast = FastOut.Place(Method(ev, "get3DAttributes"), "position");
                MethodInfo state = Method(ev, "getPlaybackState");
                Type states = state.GetParameters()[0].ParameterType.GetElementType();
                if (!states.IsEnum || !Enum.IsDefined(states, "STOPPED")) return;
                _stopped = Convert.ToInt32(Enum.Parse(states, "STOPPED"));
                _stateFast = FastOut.Value<int>(state);
            }
            catch (Exception) { }   // Slow() names what is left
        }

        private static void Dropped(string call, Exception e)
        {
            if (_log != null) _log.LogWarning("Replay sounds: " + call + " failed (" + e.GetType().Name + ": " + e.Message + "), asked by reflection from now on.");
        }

        // Which calls still make garbage, for the log.
        private static string Slow()
        {
            string s = (_descriptionFast == null ? " getDescription" : "") + (_idFast == null ? " getID" : "") +
                       (_placeFast == null ? " get3DAttributes" : "") + (_stateFast == null ? " getPlaybackState" : "");
            return s.Length == 0 ? "" : " (by reflection, with garbage:" + s + ")";
        }

        public static OutCall Call(Type t, string name)
        {
            MethodInfo m = Method(t, name);
            return m != null ? new OutCall(m) : null;
        }

        private static MethodInfo Method(Type t, string name)
        {
            foreach (MethodInfo m in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (m.Name == name && m.GetParameters().Length == 1 && m.GetParameters()[0].IsOut) return m;
            return null;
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
            FirstFailure = null;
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
                catch (Exception e) { on = false; p = Vector3.zero; Fail(e); }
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
            if (_stateFast != null)
            {
                int now;
                try { return _stateFast(instance, out now) == 0 && now != _stopped; }
                catch (Exception e) { _stateFast = null; Dropped("getPlaybackState", e); }   // the old way answers, or says why not
            }
            object state = _state.On(instance);
            return Convert.ToInt32(_state.Result) == 0 && state != null && state.ToString() != "STOPPED";
        }

        private static Vector3 Place(object instance)
        {
            if (_placeFast != null)
            {
                Vector3 v;
                try { _placeFast(instance, out v.x, out v.y, out v.z); return v; }
                catch (Exception e) { _placeFast = null; Dropped("get3DAttributes", e); }
            }
            object a = _place.On(instance);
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

        private static object Description(object instance)
        {
            if (_descriptionFast != null)
            {
                object d;
                try { _descriptionFast(instance, out d); return d; }
                catch (Exception e) { _descriptionFast = null; Dropped("getDescription", e); }
            }
            return _description.On(instance);
        }

        /// The event an instance is of; null when it has no path.
        private static Known EventOf(object instance)
        {
            object d = Description(instance);
            Guid id = Guid.Empty;
            Known k;
            if (_idFast != null && d != null)
            {
                try { if (_idFast(d, out id) != 0) id = Guid.Empty; }
                catch (Exception e) { _idFast = null; id = Guid.Empty; Dropped("getID", e); }
                if (id != Guid.Empty && ById.TryGetValue(id, out k)) return k;
            }
            string path = _path.On(d) as string;
            if (string.IsNullOrEmpty(path)) return null;
            if (!ByPath.TryGetValue(path, out k))
            {
                k = new Known();
                k.Path = path;
                k.Wanted = SoundSet.Wanted(path);
                if (k.Wanted)
                {
                    object once = _oneShot.On(d);
                    k.Runs = !(once is bool) || !(bool)once;
                }
                ByPath[path] = k;
            }
            if (id != Guid.Empty) ById[id] = k;
            return k;
        }

        // Read-only; never throws into the game.
        private static void StartPrefix(object __instance)
        {
            if (!Recording || Own || Pending.Count >= MaxPending) return;
#if DEV
            RunMemory.Mark(RunMemory.Rest);
#endif
            try
            {
                Known k = EventOf(__instance);
                if (k == null || !k.Wanted) return;
                Started s;
                s.Path = k.Path;
                s.Runs = k.Runs;
                s.P = Place(__instance);
                s.Instance = k.Runs ? __instance : null;
                Pending.Add(s);
            }
            catch (Exception e) { Fail(e); }
#if DEV
            finally { RunMemory.Mark("sounds, as they start"); }
#endif
        }

        private static void Fail(Exception e)
        {
            Failed++;
            if (FirstFailure == null) FirstFailure = (e.InnerException ?? e).GetType().Name + ": " + (e.InnerException ?? e).Message;
        }
    }
}
