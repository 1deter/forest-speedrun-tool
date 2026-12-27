using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A replay's night, where the watcher's game keeps its day (T-1212;
    // Game/SkyStage). The clock must not leave the part of the day the replay
    // began in: spawns, sleep and a new day hang on it. But three things that
    // are only seen or heard go by it too, so a night watched by day came out
    // too dark (docs/game-notes.md *What a night's picture goes by*):
    //
    //   TheForestAtmosphere.Update   turns the moon by TimeOfDay
    //   ImageEffectOptimizer.Update  the brightness option of night or day,
    //                                by Clock.Dark (or a cave)
    //   NightTimeSfx / DayTimeSfx    objects of the Clock, one of them on
    //
    // The first two are given the run's time for as long as they work and no
    // longer; a finalizer takes it back also when they throw. The third is
    // switched and put back. While no replay runs the patches do nothing.
    // ------------------------------------------------------------------
    internal sealed class NightSwap
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private static bool _on;
        private static float _want;
        private static FieldInfo _time, _dark;
        private static Harmony _harmony;

        private readonly ManualLogSource _log;
        private GameObject _nightSound, _daySound;
        private bool _nightWas;
        private bool _sounds;                      // the run's play, not the game's own
        private bool _warned;

        public NightSwap(ManualLogSource log) { _log = log; }

        public void Begin(FieldInfo timeOfDay)
        {
            _time = timeOfDay;
            Install();
            object clock = GameBridge.ReadStaticField("TheForest.Utils.Scene", "Clock");
            if (clock != null)
            {
                _nightSound = Sound(clock, "NightTimeSfx");
                _daySound = Sound(clock, "DayTimeSfx");
            }
            if (_nightSound != null && _daySound != null) { _nightWas = _nightSound.activeSelf; return; }
            if (!_warned) _log.LogWarning("Replay sky: the watcher's own night or day sounds go on, not found:" + (clock == null ? " Scene.Clock"
                : (_nightSound == null ? " NightTimeSfx" : "") + (_daySound == null ? " DayTimeSfx" : "")) + ".");
            _warned = true;
            _nightSound = _daySound = null;
        }

        /// The run's time of day this frame, 0 to 360.
        public void Show(float want)
        {
            _want = want;
            _on = true;
            if (_nightSound == null || _daySound == null) return;
            // Looked at each frame: a cave entered makes the game switch them by its own clock (IL, Clock.IsCave).
            bool night = SkyClock.Dark(want);
            _sounds = true;
            if (_nightSound.activeSelf != night) _nightSound.SetActive(night);
            if (_daySound.activeSelf == night) _daySound.SetActive(!night);
        }

        /// The sounds go back by the watcher's own clock, as the game picks them (Clock.GoDark / GoLight).
        public void End()
        {
            _on = false;
            if (_sounds && _nightSound != null && _daySound != null)
            {
                bool night = _dark != null ? (bool)_dark.GetValue(null) : _nightWas;
                _nightSound.SetActive(night);
                _daySound.SetActive(!night);
            }
            _sounds = false;
            _nightSound = _daySound = null;
        }

        private static GameObject Sound(object clock, string name)
        {
            FieldInfo f = clock.GetType().GetField(name, Any);
            object o = f != null ? f.GetValue(clock) : null;
            Component c = o as Component;
            return c != null ? c.gameObject : o as GameObject;
        }

        /// Once, as the game starts and not in the first replay's long frame: its "dial and sky" took 29 to 32 ms that later ones had not
        /// (PC, 2026-12-27), likely this (T-2630). Until a replay is on the hooks only look at _on.
        public void Install()
        {
            if (_harmony != null) return;
            _harmony = new Harmony(OverlayPlugin.PluginGuid + ".nightswap");
            string missing = "";
            Type clock = GameBridge.FindGameType("Clock");
            _dark = clock != null ? clock.GetField("Dark", Any) : null;
            if (_dark != null && (!_dark.IsStatic || _dark.FieldType != typeof(bool))) _dark = null;
            if (_dark == null) missing += " Clock.Dark";
            try
            {
                if (!Patch("TheForestAtmosphere", "Moon")) missing += " TheForestAtmosphere.Update";
                if (_dark != null && !Patch("ImageEffectOptimizer", "Dark")) missing += " ImageEffectOptimizer.Update";
            }
            catch (Exception e) { missing += " a hook, " + e.GetType().Name + ": " + e.Message; }
            if (missing.Length > 0) _log.LogWarning("Replay sky: a night may look too dark, not found:" + missing + ".");
        }

        private static bool Patch(string type, string mine)
        {
            Type t = GameBridge.FindGameType(type);
            MethodInfo m = t != null ? t.GetMethod("Update", Any, null, Type.EmptyTypes, null) : null;
            if (m == null) return false;
            _harmony.Patch(m,
                prefix: new HarmonyMethod(typeof(NightSwap).GetMethod(mine + "Prefix", BindingFlags.Static | BindingFlags.NonPublic)),
                finalizer: new HarmonyMethod(typeof(NightSwap).GetMethod(mine + "Finalizer", BindingFlags.Static | BindingFlags.NonPublic)));
            return true;
        }

        private static void MoonPrefix(object __instance, out float __state)
        {
            __state = float.NaN;
            if (!_on || _time == null) return;
            try
            {
                float own = (float)_time.GetValue(__instance);
                _time.SetValue(__instance, _want);
                __state = own;
            }
            catch (Exception) { }
        }

        private static void MoonFinalizer(object __instance, float __state)
        {
            if (float.IsNaN(__state)) return;
            try { _time.SetValue(__instance, __state); }
            catch (Exception) { }
        }

        // __state: 0 = nothing to put back, 1 = it was light, 2 = dark.
        private static void DarkPrefix(out int __state)
        {
            __state = 0;
            if (!_on) return;
            try
            {
                bool own = (bool)_dark.GetValue(null), want = SkyClock.Dark(_want);
                if (own == want) return;
                _dark.SetValue(null, want);
                __state = own ? 2 : 1;
            }
            catch (Exception) { }
        }

        private static void DarkFinalizer(int __state)
        {
            if (__state == 0) return;
            try { _dark.SetValue(null, __state == 2); }
            catch (Exception) { }
        }
    }
}
