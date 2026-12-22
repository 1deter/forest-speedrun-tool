using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Quiets what the watcher's own body goes on sounding while a replay is
    // on (T-1284): a burning torch in the hand crackled beside the runner's.
    //
    // Such a loop is a sound emitter on the held item (IL, tasks/notes/
    // pc-2026-12-22-il/f-sound.md 2 and lights.md, on claude/project-thread-
    // biv2ut). A lit molotov's (event:/combat/molotov_held) is started by its
    // LightableItemController; where that keeps the event was not read, so
    // any field of an event's type on it is looked at. The event is PAUSED, not stopped and
    // not turned down: the item's scripts set its volume in every frame, and
    // a stopped one would have to be started again as the game does it.
    // Wind and the like on the player stay (SoundSet.Wanted): the watcher's
    // own world makes those in a replay too.
    // ------------------------------------------------------------------
    public static class HeldSounds
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static bool _bound;
        private static Type _emitter;
        private static Type _lightable;
        private static Func<object, object> _event, _lit;
        private static MethodInfo _pause;
        private static OutCall _description, _path;
        private static readonly object[] Yes = { true }, No = { false };

        private static Transform _player;
        // Looked for again this many seconds into the replay: a weapon just being lit gets its flame,
        // and with it the emitter, 1.5 s after the lighter (IL).
        private static readonly float[] Again = { 1f, 2f, 4f };
        private static float _from;
        private static int _looks;
        private static readonly List<Behaviour> Emitters = new List<Behaviour>();
        private static readonly List<object> Seen = new List<object>();     // each one's event when last looked at
        private static readonly List<object> Paused = new List<object>();
        private static bool _off;

        /// Every frame of a replay.
        public static void Hold(Transform player, ManualLogSource log)
        {
            if (_off || player == null) return;
            try
            {
                if (!Bind()) { _off = true; log.LogWarning("Replay sounds: the watcher's own held items stay to be heard, the game's emitter is not as expected."); return; }
                if (!ReferenceEquals(player, _player))
                {
                    _player = player;
                    _from = Time.realtimeSinceStartup;
                    _looks = 0;
                    Emitters.Clear();
                    Seen.Clear();
                    Look(player);
                }
                else if (_looks < Again.Length && Time.realtimeSinceStartup - _from >= Again[_looks]) { _looks++; Look(player); }
                for (int i = 0; i < Emitters.Count; i++)
                {
                    if (Emitters[i] == null || !Emitters[i].isActiveAndEnabled) continue;
                    object now = (_emitter.IsInstanceOfType(Emitters[i]) ? _event : _lit)(Emitters[i]);
                    if (now == null || ReferenceEquals(now, Seen[i])) continue;
                    Seen[i] = now;
                    object what = _description.On(now);
                    string path = what != null ? _path.On(what) as string : null;   // none: the game has let it go
                    if (!SoundSet.Wanted(path)) continue;
                    _pause.Invoke(now, Yes);
                    Paused.Add(now);
                    log.LogInfo("Replay sounds: the watcher's own " + path + " is paused.");
                }
            }
            catch (Exception e)
            {
                Release();
                _off = true;
                log.LogWarning("Replay sounds: the watcher's own held items stay to be heard: " + (e.InnerException ?? e).GetType().Name + ": " + (e.InnerException ?? e).Message);
            }
        }

        private static void Look(Transform player)
        {
            Take(player.GetComponentsInChildren(_emitter, true));
            if (_lit != null) Take(player.GetComponentsInChildren(_lightable, true));
        }

        private static void Take(Component[] all)
        {
            for (int i = 0; i < all.Length; i++)
            {
                if (Emitters.Contains((Behaviour)all[i])) continue;
                Emitters.Add((Behaviour)all[i]);
                Seen.Add(null);
            }
        }

        /// The replay ended, however it did: they go on. One the game let go meanwhile answers with an error code.
        public static void Release()
        {
            for (int i = 0; i < Paused.Count; i++)
                try { _pause.Invoke(Paused[i], No); }
                catch (Exception) { }
            Paused.Clear();
            Emitters.Clear();
            Seen.Clear();
            _player = null;
        }

        private static bool Bind()
        {
            if (!_bound)
            {
                _bound = true;
                _emitter = GameBridge.FindGameType("FMOD_StudioEventEmitter");
                Type ev = GameBridge.FindGameType("FMOD.Studio.EventInstance"), desc = GameBridge.FindGameType("FMOD.Studio.EventDescription");
                if (_emitter == null || ev == null || desc == null) return false;
                foreach (FieldInfo f in _emitter.GetFields(Inst)) if (f.FieldType == ev) _event = FastField.Instance<object>(f);
                _lightable = GameBridge.FindGameType("LightableItemController");
                if (_lightable != null)
                    foreach (FieldInfo f in _lightable.GetFields(Inst)) if (f.FieldType == ev) _lit = FastField.Instance<object>(f);
                _pause = ev.GetMethod("setPaused", Inst, null, new[] { typeof(bool) }, null);
                _description = SoundWatch.Call(ev, "getDescription");
                _path = SoundWatch.Call(desc, "getPath");
            }
            return _event != null && _pause != null && _description != null && _path != null;
        }
    }
}
