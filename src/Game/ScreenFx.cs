using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The effects on the player's own screen (T-1185; Data/ScreenFxTrack is
    // the recording). From IL (2026-12-22, docs/game-notes.md *What is on the
    // runner's screen*), nothing proved live:
    //   BleedBehavior.BloodAmount             blood, public static float
    //   PlayerStats.FrostScript.coverage      frost
    //   PlayerStats.DyingVision               grey at low health: its `enabled`
    //   LocalPlayer.WaterViz.InWater / WaterLevel, WaterBlurEffect   under a lake
    //   WaterViz.LightGO, Light1, Light2      the lamp of every dive: on by LightGO, after it
    //                                         2 s more and a 5 s fade of their intensity
    //   the view camera against the head joint: every shake
    //   the view camera's field of view, and PlayerPreferences.Fov, the player's setting (live, T-0996)
    // ------------------------------------------------------------------
    internal sealed class ScreenFx
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        internal Func<float> Blood;
        internal Action<float> SetBlood;
        internal object Frost;
        internal Func<object, float> Coverage;
        internal Action<object, float> SetCoverage;
        internal Behaviour Grey, FrostEffect, BloodEffect, WaterEffect;
        internal object Water, Stats;
        internal Func<object, bool> GreyOwn;       // PlayerStats' own word for its low-health grey
        internal Func<object, bool> InWater;
        internal Action<object, bool> SetInWater;
        internal Func<object, float> WaterLevel, WaterCover;
        internal Action<object, float> SetWaterLevel, SetWaterCover;
        internal Transform Head;
        internal GameObject Lamp;                  // null = not found
        internal Light Lamp1, Lamp2;
        internal float LampFull1, LampFull2;
        internal bool LampOnBody;
        internal Func<float> ViewSetting;

        private Camera _camera;

        /// Finds everything for this view camera; again only when it is another one (a load).
        /// Each part stands alone: what a game update renamed is left out, and said once.
        internal void Bind(Camera camera, ManualLogSource log)
        {
            if (camera == null || ReferenceEquals(_camera, camera)) return;
            _camera = camera;
            Blood = null; SetBlood = null; Frost = null; Coverage = null; SetCoverage = null; Water = null; Head = null; Lamp = null;
            Grey = FrostEffect = BloodEffect = WaterEffect = null;
            string missing = "";
            Part(ref missing, "blood", BindBlood, log);
            Part(ref missing, "frost and grey", BindStats, log);
            Part(ref missing, "water", BindWater, log);
            Part(ref missing, "the dive lamp", BindLamp, log);
            Part(ref missing, "the field of view's setting", BindView, log);
            Head = ArmsReplica.HeadJoint();
            if (Head == null) missing += " the head joint;";
            if (missing.Length > 0 && log != null) log.LogWarning("Screen effects: not found after a game update, so neither recorded nor shown:" + missing);
        }

        private delegate bool Binder();

        private static void Part(ref string missing, string name, Binder bind, ManualLogSource log)
        {
            bool ok = false;
            try { ok = bind(); }
            catch (Exception ex) { if (log != null) log.LogWarning("Screen effects: " + name + " (" + ex.GetType().Name + " " + ex.Message + ")."); }
            if (!ok) missing += " " + name + ";";
        }

        private bool BindView()
        {
            Type t = GameBridge.FindGameType("PlayerPreferences");
            ViewSetting = FastField.Static<float>(t != null ? t.GetField("Fov", Any) : null);
            return ViewSetting != null;
        }

        private bool BindBlood()
        {
            Type t = GameBridge.FindGameType("BleedBehavior");
            FieldInfo f = t != null ? t.GetField("BloodAmount", Any) : null;
            Blood = FastField.Static<float>(f);
            SetBlood = FastField.StaticSetter<float>(f);
            BloodEffect = On("BleedBehavior");
            return Blood != null && SetBlood != null && BloodEffect != null;
        }

        private bool BindStats()
        {
            object stats = Local("Stats");
            if (stats == null) return false;
            PropertyInfo p = stats.GetType().GetProperty("FrostScript", Any);
            object frost = p != null ? p.GetValue(stats, null) : null;
            FrostEffect = frost as Behaviour;
            FieldInfo c = frost != null ? frost.GetType().GetField("coverage", Any) : null;
            Coverage = FastField.Instance<float>(c);
            SetCoverage = FastField.InstanceSetter<float>(c);
            if (Coverage != null && SetCoverage != null) Frost = frost;
            FieldInfo g = stats.GetType().GetField("DyingVision", Any);
            Grey = g != null ? g.GetValue(stats) as Behaviour : null;
            Stats = stats;
            GreyOwn = FastField.Instance<bool>(stats.GetType().GetField("dyingVisionEnabled", Any));
            if (GreyOwn == null) Grey = null;
            return Frost != null && Grey != null;
        }

        private bool BindWater()
        {
            object water = Local("WaterViz");
            if (water == null) return false;
            Type t = water.GetType();
            InWater = FastField.Instance<bool>(t.GetField("InWater", Any));
            SetInWater = FastField.InstanceSetter<bool>(t.GetField("InWater", Any));
            WaterLevel = FastField.Instance<float>(t.GetField("WaterLevel", Any));
            SetWaterLevel = FastField.InstanceSetter<float>(t.GetField("WaterLevel", Any));
            WaterCover = FastField.InstanceProperty<float>(t.GetProperty("ScreenCoverage", Any));
            SetWaterCover = FastField.InstancePropertySetter<float>(t.GetProperty("ScreenCoverage", Any));
            WaterEffect = On("WaterBlurEffect");
            // The effect draws nothing at all, not even the picture, without a Buoyancy (IL).
            FieldInfo b = t.GetField("Buoyancy", Any);
            UnityEngine.Object buoyancy = b != null ? b.GetValue(water) as UnityEngine.Object : null;
            if (buoyancy == null || WaterEffect == null || InWater == null || SetInWater == null || WaterLevel == null || SetWaterLevel == null ||
                WaterCover == null || SetWaterCover == null) return false;
            Water = water;
            return true;
        }

        private bool BindLamp()
        {
            object water = Local("WaterViz");
            if (water == null) return false;
            Type t = water.GetType();
            FieldInfo go = t.GetField("LightGO", Any), one = t.GetField("Light1", Any), two = t.GetField("Light2", Any),
                      full1 = t.GetField("intensityL1", Any), full2 = t.GetField("intensityL2", Any);
            if (go == null || one == null || two == null || full1 == null || full2 == null) return false;
            Lamp1 = one.GetValue(water) as Light;
            Lamp2 = two.GetValue(water) as Light;
            LampFull1 = Convert.ToSingle(full1.GetValue(water));   // as WaterViz.Awake read them
            LampFull2 = Convert.ToSingle(full2.GetValue(water));
            if (Lamp1 == null || Lamp2 == null || LampFull1 <= 0f) return false;
            Lamp = go.GetValue(water) as GameObject;
            if (Lamp == null) return false;
            // On the body: the copy has its own (ArmsReplica.ShowLamp), the watcher's is PlayerLightsHide's.
            Animator body = AnimReader.PlayerAnimator();
            LampOnBody = body != null && Lamp.transform.IsChildOf(body.transform) && (_camera == null || !Lamp.transform.IsChildOf(_camera.transform));
            return true;
        }

        /// Just the lamp; null = not found. Not in a frame's way.
        internal static ScreenFx OnlyLamp()
        {
            ScreenFx fx = new ScreenFx();
            fx._camera = Camera.main;
            try { return fx.BindLamp() ? fx : null; }
            catch (Exception) { return null; }   // ScreenFx.Bind says what is missing
        }

        private Behaviour On(string name) { return _camera.GetComponent(name) as Behaviour; }

        private static object Local(string name)
        {
            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            FieldInfo f = local != null ? local.GetField(name, Any) : null;
            object o = f != null ? f.GetValue(null) : null;
            UnityEngine.Object u = o as UnityEngine.Object;
            return u != null ? u : null;
        }
    }

    /// Reads the player's screen with the recorder's position sample.
    internal sealed class ScreenFxReader
    {
        private readonly ScreenFx _fx = new ScreenFx();
        private readonly ManualLogSource _log;
        private bool _failed;

        public ScreenFxReader(ManualLogSource log) { _log = log; }

        public bool Read(Camera camera, out ScreenFxState s)
        {
            s = default(ScreenFxState);
            if (camera == null || _failed) return false;
            try
            {
                _fx.Bind(camera, _log);
                if (_fx.Blood != null) s.Blood = _fx.Blood();
                if (_fx.Frost != null) s.Frost = _fx.Coverage(_fx.Frost);
                s.Grey = _fx.Grey != null && _fx.Grey.enabled;
                if (_fx.Water != null && _fx.InWater(_fx.Water))
                {
                    s.InWater = true;
                    s.WaterLevel = _fx.WaterLevel(_fx.Water);
                }
                if (_fx.Lamp != null && _fx.Lamp.activeInHierarchy) s.Lamp = Mathf.Clamp01(_fx.Lamp1.intensity / _fx.LampFull1);
                s.View = camera.fieldOfView;
                Transform t = camera.transform;
                s.Roll = ReplayCamera.Wrap180(t.eulerAngles.z);
                if (_fx.Head != null)
                    s.Shake = Quaternion.Inverse(t.rotation) * (t.position - _fx.Head.position) - ScreenFxTrack.Rest;
                return true;
            }
            catch (Exception ex)
            {
                _failed = true;
                _log.LogWarning("Screen effects: not recorded this session (" + ex.GetType().Name + " " + ex.Message + ").");
                return false;
            }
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
    // The dive's lamp shines on after a dive, so the watcher's would light the replay (tester,
    // 2026-12-22). It is set in LateUpdate, after the game's fade wrote it, and back with the
    // rest. Where it hangs is prefab data; on the body it is not this class's (LampOnBody).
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
        private readonly WaitForEndOfFrame _drawn = new WaitForEndOfFrame();
        private ScreenFxState _want;
        private Camera _camera, _startedOn;
        private int _asked = -1;
        private bool _values, _effects, _failed;   // the run's are in place

        // The player's own.
        private float _blood, _frost, _level, _cover;
        private bool _inWater;
        private bool _lamp, _lampOn, _lamp1, _lamp2;
        private float _lampLevel1, _lampLevel2;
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

        private void OnDisable() { try { ViewBack(); LampBack(); ValuesBack(); EffectsBack(); } catch (Exception ex) { Lifecycle.Fail("ScreenFxShow.OnDisable", ex); } }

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
                Keep();
                _values = _effects = true;
                bool started = ReferenceEquals(_startedOn, _camera);
                ScreenFxState s = started ? _want : default(ScreenFxState);
                if (_fx.SetBlood != null) _fx.SetBlood(s.Blood);
                if (_fx.Frost != null) _fx.SetCoverage(_fx.Frost, s.Frost);
                if (_fx.Water != null)
                {
                    _fx.SetInWater(_fx.Water, s.InWater);
                    if (s.InWater) _fx.SetWaterLevel(_fx.Water, s.WaterLevel);
                }
                Switch(s.Blood > 0f, s.Frost > 0f, s.Grey, s.InWater);
            }
            catch (Exception ex) { Failed("ScreenFxShow.BeforeDrawing", ex); }
        }

        private void LateUpdate()
        {
            try
            {
                if (_failed || !_values || _asked != Time.frameCount || _fx.Lamp == null || _fx.LampOnBody || _fx.Lamp1 == null || _fx.Lamp2 == null) return;
                LampBack();
                _lamp = true;
                _lampOn = _fx.Lamp.activeSelf;
                _lamp1 = _fx.Lamp1.enabled; _lamp2 = _fx.Lamp2.enabled;
                _lampLevel1 = _fx.Lamp1.intensity; _lampLevel2 = _fx.Lamp2.intensity;
                // Elsewhere than on the camera it would shine from the watcher's place: then only off.
                bool on = _want.Lamp > 0f && _fx.Lamp.transform.IsChildOf(_camera.transform);
                _fx.Lamp1.enabled = on; _fx.Lamp2.enabled = on;
                if (!on) return;
                _fx.Lamp1.intensity = _fx.LampFull1 * _want.Lamp;
                _fx.Lamp2.intensity = _fx.LampFull2 * _want.Lamp;
                if (!_lampOn) _fx.Lamp.SetActive(true);
            }
            catch (Exception ex) { Failed("ScreenFxShow.LateUpdate", ex); }
        }

        /// The game never writes `enabled`, and the brightness only as it fades: both must come back.
        private void LampBack()
        {
            if (!_lamp) return;
            _lamp = false;
            if (_fx.Lamp1 != null) { _fx.Lamp1.enabled = _lamp1; _fx.Lamp1.intensity = _lampLevel1; }
            if (_fx.Lamp2 != null) { _fx.Lamp2.enabled = _lamp2; _fx.Lamp2.intensity = _lampLevel2; }
            if (_fx.Lamp != null && _fx.Lamp.activeSelf != _lampOn) _fx.Lamp.SetActive(_lampOn);
        }

        private void AfterDrawing()
        {
            try
            {
                LampBack();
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
            try { ViewBack(); LampBack(); ValuesBack(); EffectsBack(); }
            catch (Exception) { }
        }

        private void Switch(bool blood, bool frost, bool grey, bool water)
        {
            Switch(_fx.BloodEffect, blood);
            Switch(_fx.FrostEffect, frost);
            Switch(_fx.Grey, grey);
            if (_fx.Water != null) Switch(_fx.WaterEffect, water);
        }

        private static void Switch(Behaviour b, bool on) { if (b != null && b.enabled != on) b.enabled = on; }

        private void Keep()
        {
            if (_values) return;   // still the run's: what was kept stands
            if (_fx.Blood != null) _blood = _fx.Blood();
            if (_fx.Frost != null) _frost = _fx.Coverage(_fx.Frost);
            if (_fx.Water == null) return;
            _inWater = _fx.InWater(_fx.Water);
            _level = _fx.WaterLevel(_fx.Water);
            _cover = _fx.WaterCover(_fx.Water);
        }

        private void ValuesBack()
        {
            if (!_values) return;
            _values = false;
            if (_fx.SetBlood != null) _fx.SetBlood(_blood);
            if (_fx.Frost != null) _fx.SetCoverage(_fx.Frost, _frost);
            if (_fx.Water == null) return;
            _fx.SetInWater(_fx.Water, _inWater);
            _fx.SetWaterLevel(_fx.Water, _level);
            _fx.SetWaterCover(_fx.Water, _cover);
        }

        /// Each effect as the player's own state has it, which is how the game sets them (IL).
        private void EffectsBack()
        {
            if (!_effects) return;
            _effects = false;
            Switch(_fx.Blood != null && _fx.Blood() > 0f, _fx.Frost != null && _fx.Coverage(_fx.Frost) > 0f,
                   _fx.Grey != null && _fx.GreyOwn(_fx.Stats), _fx.Water != null && _fx.InWater(_fx.Water));
        }
    }
}
