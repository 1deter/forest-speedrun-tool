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
    // pc-2026-12-22-il/f-sound.md, 2). Its event is PAUSED, not stopped and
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
        private static Func<object, object> _event;
        private static MethodInfo _pause;
        private static OutCall _description, _path;
        private static readonly object[] Yes = { true }, No = { false };

        private static Transform _player;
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
                    Emitters.Clear();
                    Seen.Clear();
                    Component[] all = player.GetComponentsInChildren(_emitter, true);
                    for (int i = 0; i < all.Length; i++) { Emitters.Add((Behaviour)all[i]); Seen.Add(null); }
                }
                for (int i = 0; i < Emitters.Count; i++)
                {
                    if (Emitters[i] == null || !Emitters[i].isActiveAndEnabled) continue;
                    object now = _event(Emitters[i]);
                    if (now == null || ReferenceEquals(now, Seen[i])) continue;
                    Seen[i] = now;
                    string path = _path.On(_description.On(now)) as string;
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
                _pause = ev.GetMethod("setPaused", Inst, null, new[] { typeof(bool) }, null);
                _description = SoundWatch.Call(ev, "getDescription");
                _path = SoundWatch.Call(desc, "getPath");
            }
            return _event != null && _pause != null && _description != null && _path != null;
        }
    }
}
