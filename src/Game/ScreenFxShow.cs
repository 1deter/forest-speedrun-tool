using System;
using BepInEx.Logging;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    /// Writes what ScreenFx reads. A replay's only: ScreenFx is in the run file
    /// and only reads. An effect with a setter missing is not shown.
    internal sealed class ScreenFxSet
    {
        internal Action<float> Blood;
        internal Action<object, float> Coverage, WaterLevel, WaterCover;
        internal Action<object, bool> InWater;
        internal Func<object, float> CoverNow;
        internal bool Frost, Water;                 // both ways are there

        private object _frost, _water;
        private bool _bound;

        /// After fx.Bind, each time: does nothing while it found the same.
        internal void Bind(ScreenFx fx, ManualLogSource log)
        {
            if (_bound && ReferenceEquals(_frost, fx.Frost) && ReferenceEquals(_water, fx.Water)) return;
            _bound = true;
            _frost = fx.Frost;
            _water = fx.Water;
            Type t = GameBridge.FindGameType("BleedBehavior");
            Blood = FastField.StaticSetter<float>(t != null ? t.GetField("BloodAmount", HeldFx.Any) : null);
            Coverage = _frost == null ? null : FastField.InstanceSetter<float>(_frost.GetType().GetField("coverage", HeldFx.Any));
            Frost = Coverage != null;
            t = _water == null ? null : _water.GetType();
            InWater = t == null ? null : FastField.InstanceSetter<bool>(t.GetField("InWater", HeldFx.Any));
            WaterLevel = t == null ? null : FastField.InstanceSetter<float>(t.GetField("WaterLevel", HeldFx.Any));
            CoverNow = t == null ? null : FastField.InstanceProperty<float>(t.GetProperty("ScreenCoverage", HeldFx.Any));
            WaterCover = t == null ? null : FastField.InstancePropertySetter<float>(t.GetProperty("ScreenCoverage", HeldFx.Any));
            Water = InWater != null && WaterLevel != null && CoverNow != null && WaterCover != null;
            string missing = (fx.Blood != null && Blood == null ? " blood;" : "") + (_frost != null && !Frost ? " frost;" : "") + (_water != null && !Water ? " water;" : "");
            if (missing.Length > 0 && log != null) log.LogWarning("Screen effects: cannot be set after a game update, so not shown:" + missing);
        }
    }

    // ------------------------------------------------------------------
    // Shows a run's screen effects on the watcher's screen. The game keeps
    // them in the player's own state (InWater slows the swimmer, frost and
    // the water over the camera are read by PlayerStats), so the values are
    // the run's only while a frame is made: written after every Update and
    // before any LateUpdate (where a coroutine's `yield return null` comes
    // back), the player's own back once the frame is on screen.
    //
    // The effects' own `enabled` stays as the run wants it from frame to
    // frame: one switched on and off within a frame never gets its Start,
    // where BleedBehavior and WaterBlurEffect make their material (IL). So the first frame of a
    // replay switches them all on after it is drawn: each has started by the
    // next, though the watcher never dived or bled since the load.
    //
    // ImageEffectOptimizer.Update still switches blood and frost off each frame the
    // watcher has none of his own: they come back before the drawing, Frost with a new material.
    //
    // The dive's lamp is not here: it hangs on the camera, which a replay flies away without it
    // (FreeCamBehaviour's stand-in), so the runner's is the copy's (ArmsReplica.PlaceLamp) and the
    // watcher's goes out with his other lights (PlayerLightsHide).
    //
    // THE FIELD OF VIEW is put on the camera at once, as what is placed on the
    // screen after it goes by it (prompts, the cursor), and again before the
    // drawing; the game's own value comes back after it, like the others.
    //
    // Asked for each frame (Show); a frame nobody asked for is the player's own.
    // ------------------------------------------------------------------
    internal sealed class ScreenFxShow : MonoBehaviour
    {
        internal ManualLogSource Log;

        private readonly ScreenFx _fx = new ScreenFx();
        private readonly ScreenFxSet _set = new ScreenFxSet();
        private readonly WaitForEndOfFrame _drawn = new WaitForEndOfFrame();
        private ScreenFxState _want;
        private Camera _camera, _startedOn;
        private int _asked = -1;
        private bool _values, _effects, _failed;   // the run's are in place

        // The player's own.
        private float _blood, _frost, _level, _cover;
        private bool _inWater;
        private float _view, _viewSet, _viewOwn;   // asked for (0 = none), on the camera, the game's
        private Camera _viewOn;                    // the camera that has the run's; null = none
        private bool _saidView;

        /// This frame shows `s`, through the field of view `view` (0 = as it is). From Update.
        internal void Show(Camera camera, ScreenFxState s, float view)
        {
            if (!ReferenceEquals(_viewOn, camera)) ViewBack();
            _camera = camera;
            _want = s;
            _view = view;
            _asked = Time.frameCount;
            SetView();
        }

        /// The watcher's own field of view; 0 when it is not known.
        internal float OwnView(Camera camera)
        {
            if (camera == null || _failed) return 0f;
            _fx.Bind(camera, Log);
            return _fx.ViewSetting != null ? _fx.ViewSetting() : 0f;
        }

        private void SetView()
        {
            if (_view <= 0f || _camera == null || _failed) { ViewBack(); return; }
            float now = _camera.fieldOfView;
            if (_viewOn == null || now != _viewSet) _viewOwn = now;   // not ours: the game's, also one it set since
            _viewOn = _camera;
            _camera.fieldOfView = _view;
            _viewSet = _camera.fieldOfView;
        }

        private void ViewBack()
        {
            if (_viewOn == null) { _viewOn = null; return; }   // none, or it went with a load
            float now = _viewOn.fieldOfView;
            if (now == _viewSet) _viewOn.fieldOfView = _viewOwn;   // else the game has set it since
            _viewOn = null;
        }

        private void OnEnable() { try { StartCoroutine(Frames()); } catch (Exception ex) { Lifecycle.Fail("ScreenFxShow.OnEnable", ex); } }

        private void OnDisable() { try { ViewBack(); ValuesBack(); EffectsBack(); } catch (Exception ex) { Lifecycle.Fail("ScreenFxShow.OnDisable", ex); } }

        private System.Collections.IEnumerator Frames()
        {
            while (true)
            {
                yield return null;
                BeforeDrawing();
                yield return _drawn;
                AfterDrawing();
            }
        }

        private void BeforeDrawing()
        {
            try
            {
                if (_failed || _asked != Time.frameCount || _camera == null) { ViewBack(); EffectsBack(); return; }
                SetView();
                _fx.Bind(_camera, Log);
                _set.Bind(_fx, Log);
                Keep();
                _values = _effects = true;
                bool started = ReferenceEquals(_startedOn, _camera);
                ScreenFxState s = started ? _want : default(ScreenFxState);
                if (_set.Blood != null) _set.Blood(s.Blood);
                if (_set.Frost) _set.Coverage(_fx.Frost, s.Frost);
                if (_set.Water)
                {
                    _set.InWater(_fx.Water, s.InWater);
                    if (s.InWater) _set.WaterLevel(_fx.Water, s.WaterLevel);
                }
                Switch(s.Blood > 0f, s.Frost > 0f, s.Grey, s.InWater);
            }
            catch (Exception ex) { Failed("ScreenFxShow.BeforeDrawing", ex); }
        }

        private void AfterDrawing()
        {
            try
            {
                if (_viewOn != null && _viewOn.fieldOfView != _viewSet && !_saidView)
                {
                    _saidView = true;
                    Log.LogWarning("Screen effects: the game set the field of view after the replay did (" + _viewOn.fieldOfView.ToString("F1") + ", not " + _viewSet.ToString("F1") + "); it may not show as in the run.");
                }
                ViewBack();
                if (!_values) return;
                ValuesBack();
                if (ReferenceEquals(_startedOn, _camera)) return;
                _startedOn = _camera;
                Switch(true, true, true, true);   // their Start comes before the next Update; nothing is drawn until then
            }
            catch (Exception ex) { Failed("ScreenFxShow.AfterDrawing", ex); }
        }

        private void Failed(string where, Exception ex)
        {
            _failed = true;
            Lifecycle.Fail(where, ex);
            try { ViewBack(); ValuesBack(); EffectsBack(); }
            catch (Exception) { }
        }

        private void Switch(bool blood, bool frost, bool grey, bool water)
        {
            Switch(_fx.BloodEffect, blood);
            Switch(_fx.FrostEffect, frost);
            Switch(_fx.Grey, grey);
            if (_set.Water) Switch(_fx.WaterEffect, water);
        }

        private static void Switch(Behaviour b, bool on) { if (b != null && b.enabled != on) b.enabled = on; }

        private void Keep()
        {
            if (_values) return;   // still the run's: what was kept stands
            if (_fx.Blood != null) _blood = _fx.Blood();
            if (_set.Frost) _frost = _fx.Coverage(_fx.Frost);
            if (!_set.Water) return;
            _inWater = _fx.InWater(_fx.Water);
            _level = _fx.WaterLevel(_fx.Water);
            _cover = _set.CoverNow(_fx.Water);
        }

        private void ValuesBack()
        {
            if (!_values) return;
            _values = false;
            if (_set.Blood != null) _set.Blood(_blood);
            if (_set.Frost) _set.Coverage(_fx.Frost, _frost);
            if (!_set.Water) return;
            _set.InWater(_fx.Water, _inWater);
            _set.WaterLevel(_fx.Water, _level);
            _set.WaterCover(_fx.Water, _cover);
        }

        /// Each effect as the player's own state has it, which is how the game sets them (IL).
        private void EffectsBack()
        {
            if (!_effects) return;
            _effects = false;
            Switch(_fx.Blood != null && _fx.Blood() > 0f, _set.Frost && _fx.Coverage(_fx.Frost) > 0f,
                   _fx.Grey != null && _fx.GreyOwn(_fx.Stats), _set.Water && _fx.InWater(_fx.Water));
        }
    }
}
