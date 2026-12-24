using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's time under a replay (T-1216): it runs at the replay's speed
    // and stands when the replay does.
    //
    // ONE LEVER: Time.timeScale. The clock, the birds' flight and animators,
    // particles, the wind and the water (Unity gives their shaders its scaled
    // time), falling pieces and rolling weather all run on it, so nothing has
    // to be found and stopped one by one. The replay itself does not: its
    // clock, camera and bar run on unscaled time. An outside value sticks,
    // but the pause menu and the inventory set 1 as they close (game-notes
    // *timeScale*), so it is written every frame.
    //
    // THE SOUNDS run on in real time whatever the time scale is (game-notes
    // *Cutscene sounds under a fast-forward*), so FMOD's master channel group
    // is paused with the world, and goes on where it was. Not under the
    // pause menu: its buttons click.
    //
    // NEVER LEFT BEHIND: Hold says each frame that a replay is on. Without
    // it for a few frames - the module threw, a load took the camera - the
    // next camera's draw lets go by itself. Letting go writes 1 only over
    // our own value: a load or the pause menu that has set another keeps it.
    //
    // Practice only: nothing but WATCH calls it, and WATCH is refused in run
    // mode and while a run goes.
    // ------------------------------------------------------------------
    public static class WorldPace
    {
        private const int LapseFrames = 5;
        private const float SettleFor = 1.5f;   // seconds after a cave switch

        private static bool _on;
        private static int _heldFrame;
        private static float _wrote = 1f;
        private static float _fixedStep, _wroteStep;   // the game's own step, and what we wrote over it
        private static float _settleUntil;
        private static ManualLogSource _log;

        private static bool _bound, _soundPaused;
        private static PropertyInfo _fmodInstance;
        private static FieldInfo _fmodLowLevel;

        /// Told at every way out, the watchdog's too: what else the replay holds in the game's world.
        public static Action Released;

        /// The replay has just begun, or the caves or the lab are being switched: the game gets a moment of
        /// its own time for it, also in a replay that stands.
        public static void Settle() { _settleUntil = Time.realtimeSinceStartup + SettleFor; }

        /// Every frame of a replay. `busy`: a savestate action or one of its late
        /// jobs is still at work.
        public static void Hold(bool standing, float speed, bool busy, ManualLogSource log)
        {
            // Co-op: the game's own pause leaves time alone there, and so does a replay.
            if (!_on && MenuClose.Multiplayer()) return;
            if (!_on)
            {
                _on = true;
                _log = log;
                _wrote = Time.timeScale;
                _fixedStep = _wroteStep = Time.fixedDeltaTime;
                Camera.onPreCull += Watchdog;
                log.LogInfo("Replay world: the game's time follows the replay (was x" + _wrote.ToString("0.##") + ").");
            }
            _heldFrame = Time.frameCount;
            bool menu = MenuClose.PauseMenuOpen();
            bool settling = busy || (EnemyKeeper.Restoring && !EnemyKeeper.MembersPlaced) || EnemyKeeper.Clearing || GameLoading.Now || Time.realtimeSinceStartup < _settleUntil;
            float want = ReplayPace.Scale(standing, speed, settling, menu, Time.timeScale);
            PauseSound(want == 0f);
            if (want == ReplayPace.Leave && menu) return;
            // Another step than ours: the options' "Low quality physics" was switched meanwhile.
            if (Time.fixedDeltaTime != _wroteStep) _fixedStep = Time.fixedDeltaTime;
            _wroteStep = ReplayPace.FixedStep(_fixedStep, want);
            if (Time.fixedDeltaTime != _wroteStep) Time.fixedDeltaTime = _wroteStep;
            _wroteStep = Time.fixedDeltaTime;   // as Unity keeps it
            if (want == ReplayPace.Leave) return;
            _wrote = want;
            Core.RanClock.Rate = want > 0f && want < 1f ? want : 1f;
            if (Time.timeScale != want) Time.timeScale = want;
        }

        /// The replay is over, whichever way: time and sounds run again.
        public static void Release()
        {
            if (!_on) return;
            _on = false;
            _settleUntil = 0f;
            // Whatever fails in it, time and sounds run again below: nothing would try a second time.
            try { if (Released != null) Released(); }
            catch (Exception e) { if (_log != null) _log.LogWarning("Replay world: putting it back failed: " + e.GetType().Name + ": " + e.Message); }
            Camera.onPreCull -= Watchdog;
            PauseSound(false);
            Core.RanClock.Rate = 1f;
            if (Time.fixedDeltaTime == _wroteStep) Time.fixedDeltaTime = _fixedStep;
            if (Time.timeScale == _wrote && !MenuClose.PauseMenuOpen()) Time.timeScale = 1f;
            if (_log != null) _log.LogInfo("Replay world: the game's time is its own again (x" + Time.timeScale.ToString("0.##") + ").");
        }

        private static void Watchdog(Camera cam)
        {
            if (!_on || Time.frameCount - _heldFrame <= LapseFrames) return;
            Release();
            if (_log != null) _log.LogWarning("Replay world: the replay stopped answering - the game's time runs again.");
        }

        private static void PauseSound(bool on)
        {
            if (on == _soundPaused) return;
            _soundPaused = on;   // one try each way: a failure is said once, not every frame
            try
            {
                if (!_bound) Bind();
                object inst = _fmodInstance != null ? _fmodInstance.GetValue(null, null) : null;
                object sys = inst != null && _fmodLowLevel != null ? _fmodLowLevel.GetValue(inst) : null;
                MethodInfo get = sys != null ? sys.GetType().GetMethod("getMasterChannelGroup") : null;
                object[] a = { null };
                if (get != null) get.Invoke(sys, a);
                MethodInfo set = a[0] != null ? a[0].GetType().GetMethod("setPaused", new[] { typeof(bool) }) : null;
                if (set != null) set.Invoke(a[0], new object[] { on });
                else if (on && _log != null) _log.LogWarning("Replay world: FMOD's setPaused not found - the sounds go on while a replay stands.");
            }
            catch (Exception e)
            {
                if (_log != null) _log.LogWarning("Replay world: the sounds could not be " + (on ? "paused" : "resumed") + ": " + (e.InnerException ?? e).Message);
            }
        }

        private static void Bind()
        {
            _bound = true;
            const BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type t = GameBridge.FindGameType("FMOD_StudioSystem");
            if (t == null) return;
            _fmodInstance = t.GetProperty("instance", any);
            _fmodLowLevel = t.GetField("LowLevelSystem", any);
        }
    }
}
