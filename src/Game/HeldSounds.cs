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
    // on (T-1296): a burning torch in the hand crackled beside the runner's.
    //
    // Such a loop is a sound emitter on the held item (IL, tasks/notes/
    // pc-2026-12-22-il/f-sound.md 2 and lights.md, on claude/project-thread-
    // biv2ut). A lit molotov's (event:/combat/molotov_held) is started by its
    // LightableItemController, and a flare has a script of the same shape;
    // where those keep the event was not read, so every field of an event's
    // type on them is looked at. The event is PAUSED, not stopped and
    // not turned down: the item's scripts set its volume in every frame, and
    // a stopped one would have to be started again as the game does it.
    // Wind and the like on the player stay (SoundSet.Wanted): the watcher's
    // own world makes those in a replay too.
    // ------------------------------------------------------------------
    public static class HeldSounds
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static bool _bound;
        // Each kind of script that sounds, with the fields its events are in.
        private sealed class Kind
        {
            public Type Of;
            public readonly List<Func<object, object>> Events = new List<Func<object, object>>();
        }

        private sealed class Source
        {
            public Behaviour On;
            public Func<object, object> Event;
            public object Seen;         // its event when last looked at
        }

        private static readonly string[] Scripts = { "FMOD_StudioEventEmitter", "TheForest.Items.World.LightableItemController", "TheForest.Items.World.LightableFlareController" };
        private static readonly List<Kind> Kinds = new List<Kind>();
        private static MethodInfo _pause;
        private static OutCall _description, _path;
        private static readonly object[] Yes = { true }, No = { false };

        private static Transform _player;
        // Looked for again this many seconds into the replay: a weapon just being lit gets its flame,
        // and with it the emitter, 1.5 s after the lighter (IL).
        private static readonly float[] Again = { 1f, 2f, 4f };
        private static float _from;
        private static int _looks;
        private static readonly List<Source> Sources = new List<Source>();
        private static readonly List<object> Paused = new List<object>();
        private static bool _off;

        /// Every frame of a replay.
        public static void Hold(Transform player, ManualLogSource log)
        {
            if (_off || player == null) return;
            try
            {
                if (!Bind(log)) { _off = true; log.LogWarning("Replay sounds: the watcher's own held items stay to be heard, the game's emitter is not as expected."); return; }
                if (!ReferenceEquals(player, _player))
                {
                    _player = player;
                    _from = Time.realtimeSinceStartup;
                    _looks = 0;
                    Sources.Clear();
                    Look(player);
                }
                else if (_looks < Again.Length && Time.realtimeSinceStartup - _from >= Again[_looks]) { _looks++; Look(player); }
                for (int i = 0; i < Sources.Count; i++)
                {
                    Source s = Sources[i];
                    if (s.On == null || !s.On.isActiveAndEnabled) continue;
                    object now = s.Event(s.On);
                    if (now == null || ReferenceEquals(now, s.Seen)) continue;
                    s.Seen = now;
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
            for (int k = 0; k < Kinds.Count; k++)
            {
                Component[] all = player.GetComponentsInChildren(Kinds[k].Of, true);
                for (int i = 0; i < all.Length; i++)
                    for (int e = 0; e < Kinds[k].Events.Count; e++) Take((Behaviour)all[i], Kinds[k].Events[e]);
            }
        }

        private static void Take(Behaviour on, Func<object, object> ev)
        {
            for (int i = 0; i < Sources.Count; i++) if (ReferenceEquals(Sources[i].On, on) && ReferenceEquals(Sources[i].Event, ev)) return;
            Source s = new Source();
            s.On = on;
            s.Event = ev;
            Sources.Add(s);
        }

        /// The replay ended, however it did: they go on. One the game let go meanwhile answers with an error code.
        public static void Release()
        {
            for (int i = 0; i < Paused.Count; i++)
                try { _pause.Invoke(Paused[i], No); }
                catch (Exception) { }
            Paused.Clear();
            Sources.Clear();
            _player = null;
        }

        private static bool Bind(ManualLogSource log)
        {
            if (!_bound)
            {
                _bound = true;
                Type ev = GameBridge.FindGameType("FMOD.Studio.EventInstance"), desc = GameBridge.FindGameType("FMOD.Studio.EventDescription");
                if (ev == null || desc == null) return false;
                string none = "";
                for (int i = 0; i < Scripts.Length; i++)
                {
                    Kind k = new Kind();
                    k.Of = GameBridge.FindGameType(Scripts[i]);
                    if (k.Of != null) foreach (FieldInfo f in k.Of.GetFields(Inst)) if (f.FieldType == ev) k.Events.Add(FastField.Instance<object>(f));
                    if (k.Events.Count > 0) Kinds.Add(k);
                    else none += (none.Length > 0 ? ", " : "") + Scripts[i] + (k.Of != null ? " keeps no event" : "");
                }
                if (none.Length > 0) log.LogInfo("Replay sounds: of the held items' scripts not looked at: " + none + ".");
                _pause = ev.GetMethod("setPaused", Inst, null, new[] { typeof(bool) }, null);
                _description = SoundWatch.Call(ev, "getDescription");
                _path = SoundWatch.Call(desc, "getPath");
            }
            return Kinds.Count > 0 && _pause != null && _description != null && _path != null;
        }
    }
}
