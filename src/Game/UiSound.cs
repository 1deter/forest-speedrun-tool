using System;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's own short sounds, for the timed spot sounds (T-1055;
    // decisions.md *Timed spot sounds*). Played through the game's FMOD:
    // FMOD_StudioSystem.instance.PlayOneShot(path, position, null), the
    // call PlayBuildingComplete makes (IL), so the game's mix and its own
    // volume settings apply. PlayerSfx.PlayEvent is not used: it also sends
    // the sound to a multiplayer session and plays nothing while the view
    // is 0 or below (IL, tasks/notes/pc-2026-12-22n-tester2/run.md).
    // Paths and lengths measured live (tasks/notes/pc-2026-12-22zb-tester2/
    // run.md, both on claude/project-thread-9kykfb): ui_upgrade_success
    // 0.80 s, ui_complete 3.33 s (most of it in the first 0.7 s).
    //
    // Bound on the first play; a missing member logs once and plays nothing.
    // ------------------------------------------------------------------
    public static class UiSound
    {
        public const string Checkpoint = "event:/ui/ingame/ui_upgrade_success";
        public const string Finish = "event:/ui/ingame/ui_upgrade_success";
        public const string NewBest = "event:/ui/ingame/ui_complete";

        private static bool _bound;
        private static PropertyInfo _instance;
        private static MethodInfo _playOneShot, _stop;
        private static object _atOnce;

        /// Plays `path` once at `at`. False when the game's FMOD is not found or the call failed.
        public static bool Play(string path, Vector3 at, ManualLogSource log)
        {
            object sound;
            return Play(path, at, log, out sound);
        }

        /// `sound`: the game's event, for Stop. Null when it was too far off to be heard.
        public static bool Play(string path, Vector3 at, ManualLogSource log, out object sound)
        {
            sound = null;
            if (!_bound) Bind(log);
            if (_instance == null || _playOneShot == null) return false;
            try
            {
                object sys = _instance.GetValue(null, null);
                if (sys == null) return false;
                SoundWatch.Own = true;   // not one of the run's
                sound = _playOneShot.Invoke(sys, new object[] { path, at, null });
                return true;
            }
            catch (Exception ex)
            {
                if (log != null) log.LogWarning("Sounds: " + path + " not played: " + (ex.InnerException ?? ex).Message);
                return false;
            }
            finally { SoundWatch.Own = false; }
        }

        /// Ends one that Play started, at once. One that is over already answers with an error code.
        public static void Stop(object sound)
        {
            if (sound == null) return;
            try
            {
                if (_stop == null)
                {
                    Type mode = GameBridge.FindGameType("FMOD.Studio.STOP_MODE");
                    if (mode == null) return;
                    _atOnce = Enum.Parse(mode, "IMMEDIATE");
                    _stop = sound.GetType().GetMethod("stop", BindingFlags.Instance | BindingFlags.Public, null, new[] { mode }, null);
                }
                if (_stop != null) _stop.Invoke(sound, new[] { _atOnce });
            }
            catch (Exception) { }
        }

        private static void Bind(ManualLogSource log)
        {
            _bound = true;
            try
            {
                Type fmod = GameBridge.FindGameType("FMOD_StudioSystem");
                if (fmod != null)
                {
                    _instance = fmod.GetProperty("instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    foreach (MethodInfo m in fmod.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                    {
                        if (m.Name != "PlayOneShot") continue;
                        ParameterInfo[] ps = m.GetParameters();
                        if (ps.Length == 3 && ps[0].ParameterType == typeof(string) && ps[1].ParameterType == typeof(Vector3) && !ps[2].ParameterType.IsValueType)
                        { _playOneShot = m; break; }
                    }
                }
            }
            catch (Exception) { }
            if ((_instance == null || _playOneShot == null) && log != null)
                log.LogWarning("Sounds: FMOD_StudioSystem.instance / PlayOneShot(string, Vector3, ...) not found - the timed spot sounds and a replay's sounds are silent.");
        }
    }
}
