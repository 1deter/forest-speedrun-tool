using System;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A sound that runs as long as its object does (a burning torch, a lit
    // molotov), on a copy that has no scripts (T-1183). The game's own is an
    // FMOD_StudioEventEmitter on the object: its `path` is read off the live
    // one, and FMOD_StudioEventEmitter.CreateStartOnAwakeEmitter(Transform,
    // String), public static (IL), makes one on the copy. It stops when its
    // object is switched off or destroyed (OnDisable, IL).
    // ------------------------------------------------------------------
    internal static class HeldSound
    {
        private static bool _bound;
        private static Type _emitter;
        private static FieldInfo _path, _onEnable;
        private static MethodInfo _create;

        private static void Bind()
        {
            _bound = true;
            _emitter = GameBridge.FindGameType("FMOD_StudioEventEmitter");
            if (_emitter == null) return;
            _path = _emitter.GetField("path", HeldFx.Any);
            _onEnable = _emitter.GetField("startEventOnAwake", HeldFx.Any);
            _create = _emitter.GetMethod("CreateStartOnAwakeEmitter", HeldFx.Any, null, new[] { typeof(Transform), typeof(string) }, null);
        }

        /// False after a game update that lost it: burning things are then silent.
        internal static bool CanStart { get { if (!_bound) Bind(); return _create != null && _path != null; } }

        /// The event the object's own emitter runs; null without one.
        internal static string LoopOf(GameObject go)
        {
            if (!_bound) Bind();
            if (_emitter == null || _path == null) return null;
            Component c = go.GetComponent(_emitter);
            // Without the flag it waits to be told to play, and nothing here tells it.
            if (c != null && _onEnable != null && !(bool)_onEnable.GetValue(c)) return null;
            string path = c == null ? null : _path.GetValue(c) as string;
            return string.IsNullOrEmpty(path) ? null : path;
        }

        /// Starts it at `at`; destroy the object to stop it. Null when it could not be made.
        internal static GameObject Start(string path, Transform at, ManualLogSource log)
        {
            if (!_bound) Bind();
            if (_create == null) return null;
            try
            {
                GameObject go = _create.Invoke(null, new object[] { at, path }) as GameObject;
                return go;
            }
            catch (Exception ex)
            {
                if (log != null) log.LogWarning("Held lights: the sound " + path + " did not start (" + (ex.InnerException ?? ex).Message + ").");
                return null;
            }
        }
    }
}
