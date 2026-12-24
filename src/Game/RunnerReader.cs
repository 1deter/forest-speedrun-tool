using System.Diagnostics;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The runner in a run's recording (T-1079): the way they look, their
    // body's and hands' animation with what they hold and wear
    // (Game/AnimReader), and the effects on their screen (Game/ScreenFx).
    // In the run file, so an official run records them; practice's own
    // recordings read through the same one. It only reads the game.
    //
    // A reading that fails is said once and left out until the next player
    // (a load): it never reaches the timer, which would be switched off.
    // ------------------------------------------------------------------
    public sealed class RunnerReader
    {
        /// A new player's parts are listed this long after they are there,
        /// so that a run's first frame need not.
        private const float PrepareAfter = 2f, PrepareEvery = 0.5f;

        private readonly PlayerRef _player;
        private readonly ManualLogSource _log;
        private readonly AnimReader _anim;
        private readonly ScreenFxReader _screen;
        private Transform _animFailed, _lookFailed;
        private float _prepareAt, _screenAt;
        private long _ticks, _frame, _worst;
        private long _listed, _listedWorst;
        private int _worstGcs;   // the game's memory clean-ups in the listing's longest frame
        private int _frames, _frameNow = -1;

        public RunnerReader(PlayerRef player, InventoryReader inventory, ManualLogSource log)
        {
            _player = player;
            _log = log;
            _anim = new AnimReader(inventory, log);
            _screen = new ScreenFxReader(log);
        }

        /// RunRecorder.AnimSource: the layers every frame, the rest with the position (`floats`).
        public bool Anim(AnimSnapshot snap, bool floats)
        {
            if (!_player.Found || ReferenceEquals(_animFailed, _player.Transform)) return false;
            long start = Stopwatch.GetTimestamp();
            try { return _anim.Read(snap, _player.Transform, floats); }
            catch (System.Exception ex)
            {
                _animFailed = _player.Transform;
                _log.LogWarning("Replay runner: the animation is not recorded until the next load (" + ex.GetType().Name + " " + ex.Message + ").");
                return false;
            }
            finally { Took(start); }
        }

        /// RunRecorder.LookSource: the view camera's angles and height above the
        /// player. None while the view is flown away (freecam, the replay camera).
        public bool Look(out float yaw, out float pitch, out float eye)
        {
            yaw = 0f; pitch = 0f; eye = 0f;
            if (DrawTarget.FreeCam != null || !_player.Found || ReferenceEquals(_lookFailed, _player.Transform)) return false;
            try
            {
                Camera cam = DrawTarget.View();
                if (cam == null) return false;
                Transform t = cam.transform;
                Vector3 e = t.eulerAngles;
                yaw = ReplayCamera.Wrap180(e.y);
                pitch = ReplayCamera.Wrap180(e.x);
                eye = t.position.y - _player.Transform.position.y;
                return true;
            }
            catch (System.Exception ex)
            {
                _lookFailed = _player.Transform;
                _log.LogWarning("Replay runner: the look is not recorded until the next load (" + ex.GetType().Name + " " + ex.Message + ").");
                return false;
            }
        }

        /// RunRecorder.ScreenSource; none while the view is flown away.
        public bool Screen(out ScreenFxState s)
        {
            s = default(ScreenFxState);
            if (DrawTarget.FreeCam != null || !_player.Found) return false;
            long start = Stopwatch.GetTimestamp();
            bool read = _screen.Read(DrawTarget.View(), out s);   // says itself what fails
            Took(start);
            return read;
        }

        /// Each frame while no run goes. Once per player it does the work that a first
        /// reading, and each item's first time in the hand, would do: a step a frame.
        public void Prepare()
        {
            float now = Time.unscaledTime;
            if (now < _prepareAt) return;
            if (!_player.Found || PlayerRef.AtTitleScreen || DrawTarget.FreeCam != null || ReferenceEquals(_animFailed, _player.Transform))
            {
                _prepareAt = now + PrepareEvery;
                return;
            }
            long start = Stopwatch.GetTimestamp();
            int gcs = System.GC.CollectionCount(0);
            try
            {
                bool stepped = _anim.PrepareNext(_player.Transform, PrepareAfter);
                // At once with the player's own parts, and asked again: a cutscene's camera may come
                // first. The same camera costs nothing.
                if (_anim.Prepared && now >= _screenAt)
                {
                    _screenAt = now + PrepareEvery;
                    _screen.Prepare(DrawTarget.View());
                }
                if (stepped)
                {
                    if (_anim.FirstStep) { _listed = _listedWorst = 0; _worstGcs = 0; }   // a load may have cut the last player's short
                    long took = Stopwatch.GetTimestamp() - start;
                    _listed += took;
                    if (took > _listedWorst) { _listedWorst = took; _worstGcs = System.GC.CollectionCount(0) - gcs; }
                    if (_anim.AllListed)
                    {
                        _log.LogInfo("Replay runner: ready to record this player and " + _anim.Items + " item(s), listed before a run in " +
                                     Ms(_listed).ToString("0.0") + " ms, " + Ms(_listedWorst).ToString("0.00") + " ms at the most in one frame" +
                                     (_worstGcs > 0 ? " (a memory clean-up fell in it)." : "."));
                        if (_anim.Stopped.Length > 0)
                            _log.LogWarning("Replay runner: the other items are listed as they are first held, one could not be listed before (" + _anim.Stopped + ").");
                    }
                    return;
                }
                _prepareAt = now + PrepareEvery;
            }
            catch (System.Exception ex)
            {
                _animFailed = _player.Transform;
                _log.LogWarning("Replay runner: the animation is not recorded until the next load (" + ex.GetType().Name + " " + ex.Message + ").");
            }
        }

        private void Took(long start)
        {
            long took = Stopwatch.GetTimestamp() - start;
            if (Time.frameCount != _frameNow) { _frameNow = Time.frameCount; _frame = 0; _frames++; }
            _ticks += took;
            _frame += took;
            if (_frame > _worst) _worst = _frame;
        }

        private static double Ms(long ticks) { return ticks * 1000.0 / Stopwatch.Frequency; }

        /// What the readings cost since the last call: milliseconds a frame, the
        /// longest frame's, and how many frames. Starts over.
        public void TakeCost(out double mean, out double worst, out int frames)
        {
            frames = _frames;
            mean = frames > 0 ? Ms(_ticks) / frames : 0.0;
            worst = Ms(_worst);
            _ticks = _worst = _frame = 0;
            _frames = 0;
            _frameNow = -1;
        }
    }
}
