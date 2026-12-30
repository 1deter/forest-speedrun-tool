using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A run's sounds played again in its replay (T-1196): each event the
    // game played, at its place, when the replay's clock plays over its
    // start. A jump on the bar is silent. A pause holds what runs on with all
    // other sounds (Game/WorldPace), so it goes on from its place; where
    // that is off (co-op, the pause menu) it stops and starts anew (T-2808).
    //
    // A one-shot goes through the game's own one-shot call (Game/UiSound),
    // so its mix, its volume settings and its hearing distance apply. One
    // that runs on gets an emitter of ours, on for as long as it ran and
    // moved along its recorded way: switching it off stops the sound.
    //
    // Pitch does not follow the replay's speed: at 0.1x the steps come ten
    // times slower and each sounds as it did.
    // ------------------------------------------------------------------
    public sealed class SoundStage
    {
        private const int MaxStarts = 32;    // in one frame
        private const int MaxRunning = 32;

        private struct On
        {
            public int Sound;
            public GameObject Emitter;
        }

        private readonly List<On> _on = new List<On>();
        private readonly List<int> _running = new List<int>();   // the sounds that run on, in time order
        private SoundSet _set;
        private PropStage _props;
        private ManualLogSource _log;
        private float _prev;
        private int _played, _notPlayed;

        /// `props` plays the sounds of the bombs it shows itself, on the bomb.
        public void Set(SoundSet set, PropStage props, ManualLogSource log)
        {
            Clear();
            if (set == null || set.Empty) return;
            _set = set;
            _props = props;
            _log = log;
            _prev = -1f;
            for (int i = 0; i < set.Sounds.Count; i++) if (set.Sounds[i].Runs) _running.Add(i);
            log.LogInfo("Replay sounds: " + set.Sounds.Count + " recorded (" + set.Names.Count + " kinds, " + _running.Count + " that run on).");
        }

        public void Show(float t, float played)
        {
            if (_set == null) return;
            float prev = _prev;
            _prev = t;
            if (PropPlay.Stands(prev, t, played) && WorldPace.Silent) return;
            bool runs = PropPlay.Runs(prev, t, played);

            if (runs)
            {
                int left = MaxStarts;
                for (int i = _set.FirstAfter(prev); i < _set.Sounds.Count && _set.Sounds[i].T <= t && left > 0; i++)
                {
                    RunSound s = _set.Sounds[i];
                    if (s.Runs || Elsewhere(s)) continue;
                    left--;
                    if (UiSound.Play(_set.Names[s.Name], s.P, _notPlayed == 0 ? _log : null)) _played++;
                    else _notPlayed++;
                }
            }

            for (int i = _on.Count - 1; i >= 0; i--)
            {
                RunSound s = _set.Sounds[_on[i].Sound];
                if (runs && t >= s.T && t < s.Until)
                {
                    if (_on[i].Emitter != null) _on[i].Emitter.transform.position = s.At(t);
                    continue;
                }
                if (_on[i].Emitter != null) UnityEngine.Object.Destroy(_on[i].Emitter);
                _on.RemoveAt(i);
            }
            if (!runs) return;
            for (int i = 0; i < _running.Count && _on.Count < MaxRunning; i++)
            {
                RunSound s = _set.Sounds[_running[i]];
                if (s.T > t) break;
                if (t >= s.Until || IsOn(_running[i]) || Elsewhere(s)) continue;
                On o;
                o.Sound = _running[i];
                o.Emitter = NewEmitter(null, _set.Names[s.Name]);
                if (o.Emitter != null)
                {
                    o.Emitter.transform.position = s.At(t);
                    o.Emitter.SetActive(true);
                    _played++;
                }
                else _notPlayed++;
                _on.Add(o);   // also when it could not be made: not tried again each frame
            }
        }

        private bool Elsewhere(RunSound s)
        {
            return _props != null && _props.Plays(_set.Names[s.Name]);
        }

        private bool IsOn(int sound)
        {
            for (int i = 0; i < _on.Count; i++) if (_on[i].Sound == sound) return true;
            return false;
        }

        public void Clear()
        {
            for (int i = 0; i < _on.Count; i++) if (_on[i].Emitter != null) UnityEngine.Object.Destroy(_on[i].Emitter);
            _on.Clear();
            _running.Clear();
            if (_set != null && _log != null)
                _log.LogInfo("Replay sounds: the replay ended - " + _played + " played" + (_notPlayed > 0 ? ", " + _notPlayed + " could not be played" : "") + ".");
            _set = null;
            _played = 0;
            _notPlayed = 0;
        }

        // --- an emitter of ours ---------------------------------------------------------

        private static Type _emitter;
        private static FieldInfo _emitterPath;

        /// An object, switched off, with the game's sound emitter for `path`:
        /// it starts the sound when switched on and stops it when switched
        /// off (IL). Under `at`, or on its own. Null when the game has none.
        internal static GameObject NewEmitter(Transform at, string path)
        {
            if (_emitter == null)
            {
                _emitter = GameBridge.FindGameType("FMOD_StudioEventEmitter");
                if (_emitter != null) _emitterPath = _emitter.GetField("path", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }
            if (_emitter == null || _emitterPath == null) return null;
            GameObject g = new GameObject("ForestOverlay_Sound");
            g.SetActive(false);
            if (at != null) g.transform.SetParent(at, false);
            _emitterPath.SetValue(g.AddComponent(_emitter), path);
            return g;
        }
    }
}
