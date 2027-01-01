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
    // is paused with the world, and goes on where it was. Where the world runs on
    // for a moment under a replay that stands (Settle), the group is only muted:
    // it is silent as well, and what begins then is over by itself. The mute comes a
    // moment before each pause and goes a moment after a silent replay (Data/SoundGate).
    // Not under the pause menu: its buttons click.
    //
    // A CAVE'S LIGHT fades for some 6 s of the game's time. A replay that stands runs them at x10 (T-2874), once whatever else
    // the switch asked for has had its moment at x1; Time.maximumDeltaTime goes down with it (gotcha 131).
    //
    // THE SHINE on pickups goes by real time too: SheenTimeManager.Update
    // writes the shaders' `_SheenTime` = unscaledTime / 20 each frame (IL and
    // live, 2026-12-30). Before a camera draws, Data/ShineHold's number takes
    // its place; after the replay the game's next write is its own (T-2808).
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
        private static float _cap, _keptCap = -1f;     // Time.maximumDeltaTime at x10, and before it; < 0 = not changed
        private static ManualLogSource _log;

        private static bool _bound;
        private static ReplayPace.Sound _sound;                      // what the replay asks for
        private static readonly SoundGate Gate = new SoundGate();    // what FMOD was told
        private static bool _watching;
        private static readonly ShineHold Shine = new ShineHold();
        private static float _shineRate = 1f;
        private static int _shineId = -1;
        private static PropertyInfo _fmodInstance;
        private static FieldInfo _fmodLowLevel;

        /// Nothing of the game's sound is heard: the replay stands.
        public static bool Silent { get { return _on && _sound != ReplayPace.Sound.On; } }

        /// Told at every way out, the watchdog's too: what else the replay holds in the game's world.
        public static Action Released;

        /// The replay has just begun, or the caves or the lab are being switched: the game gets a moment of
        /// its own time for it, also in a replay that stands.
        public static void Settle() { Settle(SettleFor); }

        /// The same for `seconds`, never less than it was given before.
        public static void Settle(float seconds) { _settleUntil = Mathf.Max(_settleUntil, Time.realtimeSinceStartup + seconds); }

        /// Every frame of a replay. `busy`: a savestate action or one of its late
        /// jobs is still at work. `fading`: a cave's light is behind.
        public static void Hold(bool standing, float speed, bool busy, bool fading, ManualLogSource log)
        {
            // Co-op: the game's own pause leaves time alone there, and so does a replay.
            if (!_on && MenuClose.Multiplayer()) return;
            if (!_on)
            {
                _on = true;
                _log = log;
                _wrote = Time.timeScale;
                _fixedStep = _wroteStep = Time.fixedDeltaTime;
                Shine.Begin();
                _shineId = Shader.PropertyToID("_SheenTime");
                if (!_watching) Camera.onPreCull += Watchdog;
                _watching = true;
                log.LogInfo("Replay world: the game's time follows the replay (was x" + _wrote.ToString("0.##") + ").");
            }
            _heldFrame = Time.frameCount;
            bool menu = MenuClose.PauseMenuOpen();
            // Our x10 is no scale of the game's own to be left alone.
            if (_wrote == ReplayPace.Fast && Time.timeScale == _wrote) Time.timeScale = _wrote = 1f;
            bool settling = busy || (EnemyKeeper.Restoring && !EnemyKeeper.MembersPlaced) || EnemyKeeper.Clearing || GameLoading.Now || Time.realtimeSinceStartup < _settleUntil;
            float want = ReplayPace.Scale(standing, speed, settling, menu, Time.timeScale, fading);
            CapFrames(want == ReplayPace.Fast);
            SetSound(ReplayPace.Sounds(standing, menu, want));
            _shineRate = standing ? 0f : speed;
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

        private static void CapFrames(bool on)
        {
            if (on == _keptCap >= 0f) return;
            if (on)
            {
                _keptCap = Time.maximumDeltaTime;
                Time.maximumDeltaTime = _fixedStep;   // the least Unity takes (gotcha 131): 0.17 s of the game's time a frame
                _cap = Time.maximumDeltaTime;   // as Unity keeps it
                return;
            }
            if (Time.maximumDeltaTime == _cap) Time.maximumDeltaTime = _keptCap;   // else a load has set another
            _keptCap = -1f;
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
            Gate.Leave(Time.frameCount);
            SetSound(ReplayPace.Sound.On);
            Core.RanClock.Rate = 1f;
            CapFrames(false);
            if (Time.fixedDeltaTime == _wroteStep) Time.fixedDeltaTime = _fixedStep;
            if (Time.timeScale == _wrote && !MenuClose.PauseMenuOpen()) Time.timeScale = 1f;
            if (_log != null) _log.LogInfo("Replay world: the game's time is its own again (x" + Time.timeScale.ToString("0.##") + ").");
        }

        /// Every frame, a replay or not: a silent one's end lets the sound go a moment later. The cameras
        /// call it too, should the module's frames stay out.
        public static void Tick()
        {
            if (_on || !_watching) return;
            // RESTART into a new game: the mute is that start's from here on, and it lifts it.
            if (NewGameStart.HoldsSound && !Gate.Paused) Gate.Open();
            SetSound(ReplayPace.Sound.On);
            if (Gate.Muted) return;
            Camera.onPreCull -= Watchdog;
            _watching = false;
        }

        /// The plugin goes: no later frame would do it.
        public static void LetGo()
        {
            Release();
            if (!_watching) return;
            bool muted = Gate.Muted, paused = Gate.Paused;
            Gate.Open();
            Tell(muted, paused);
            Tick();
        }

        private static void Watchdog(Camera cam)
        {
            if (!_on) { Tick(); return; }
            if (Time.frameCount - _heldFrame <= LapseFrames)
            {
                float found = Shader.GetGlobalFloat(_shineId), show = Shine.Show(found, _shineRate);
                if (show != found) Shader.SetGlobalFloat(_shineId, show);
                return;
            }
            Release();
            if (_log != null) _log.LogWarning("Replay world: the replay stopped answering - the game's time runs again.");
        }

        private static void SetSound(ReplayPace.Sound want)
        {
            _sound = want;
            bool muted = Gate.Muted, paused = Gate.Paused;
            if (Gate.Step(want, Time.realtimeSinceStartup, Time.frameCount) && !Tell(muted, paused)) Gate.Untold(muted, paused);
        }

        // What the gate says now, where it said `muted` and `paused` before. False: the game's sound is not there just now (a scene
        // load), to be tried again. Else one try each way: a failure is said once, not every frame.
        private static bool Tell(bool muted, bool paused)
        {
            try
            {
                if (!_bound) Bind();
                if (_fmodInstance == null || _fmodLowLevel == null) return true;   // never there
                object inst = _fmodInstance.GetValue(null, null);
                object sys = inst != null ? _fmodLowLevel.GetValue(inst) : null;
                if (sys == null) return false;
                MethodInfo get = sys.GetType().GetMethod("getMasterChannelGroup");
                object[] a = { null };
                if (get != null) get.Invoke(sys, a);
                // What silences comes first, what lets go last.
                if (Gate.Muted && !muted) Tell(a[0], "setMute", true);
                if (Gate.Paused != paused) Tell(a[0], "setPaused", Gate.Paused);
                if (!Gate.Muted && muted) Tell(a[0], "setMute", false);
            }
            catch (Exception e)
            {
                if (_log != null) _log.LogWarning("Replay world: the sounds could not be " + (Gate.Muted ? "silenced" : "resumed") + ": " + (e.InnerException ?? e).Message);
            }
            return true;
        }

        private static void Tell(object group, string method, bool on)
        {
            MethodInfo set = group != null ? group.GetType().GetMethod(method, new[] { typeof(bool) }) : null;
            string said = set != null ? Convert.ToString(set.Invoke(group, new object[] { on })) : "OK";
            if (said != "OK" && _log != null) _log.LogWarning("Replay world: FMOD's " + method + " " + on + " was answered with " + said + ".");
            if (set != null) return;
            if (on && _log != null) _log.LogWarning("Replay world: FMOD's " + method + " not found - the sounds go on while a replay stands.");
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
