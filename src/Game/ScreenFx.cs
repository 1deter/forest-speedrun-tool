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
    // the recording). Read only, in the run file: an official run records
    // them too (T-1079); what shows them is ScreenFxShow, in the practice
    // file. From IL (2026-12-22, docs/game-notes.md *What is on the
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
    public sealed class ScreenFx
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        public Func<float> Blood;
        public object Frost;
        public Func<object, float> Coverage;
        public Behaviour Grey, FrostEffect, BloodEffect, WaterEffect;
        public object Water, Stats;
        public Func<object, bool> GreyOwn;       // PlayerStats' own word for its low-health grey
        public Func<object, bool> InWater;
        public Func<object, float> WaterLevel;
        public Transform Head;
        public GameObject Lamp;                  // null = not found
        public Light Lamp1, Lamp2;
        public float LampFull1, LampFull2;
        public Func<float> ViewSetting;
        public GameObject Mouthpiece;            // the lamp hangs on it; off without a rebreather

        private Camera _camera;
        private string _said = "";

        /// Finds everything for this view camera; again only when it is another one (a load).
        /// Each part stands alone: what a game update renamed is left out, and said once.
        public void Bind(Camera camera, ManualLogSource log)
        {
            if (camera == null || ReferenceEquals(_camera, camera)) return;
            _camera = camera;
            Blood = null; Frost = null; Coverage = null; Water = null; Head = null; Lamp = null; Mouthpiece = null;
            Grey = FrostEffect = BloodEffect = WaterEffect = null;
            string missing = "";
            Part(ref missing, "blood", BindBlood, log);
            Part(ref missing, "frost and grey", BindStats, log);
            Part(ref missing, "water", BindWater, log);
            Part(ref missing, "the dive lamp", BindLamp, log);
            Part(ref missing, "the field of view's setting", BindView, log);
            Head = HeadJoint();
            if (Head == null) missing += " the head joint;";
            if (missing == _said) return;   // a cutscene's camera and back: not once more
            _said = missing;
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
            BloodEffect = On("BleedBehavior");
            return Blood != null && BloodEffect != null;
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
            if (Coverage != null) Frost = frost;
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
            WaterLevel = FastField.Instance<float>(t.GetField("WaterLevel", Any));
            WaterEffect = On("WaterBlurEffect");
            // The effect draws nothing at all, not even the picture, without a Buoyancy (IL).
            FieldInfo b = t.GetField("Buoyancy", Any);
            UnityEngine.Object buoyancy = b != null ? b.GetValue(water) as UnityEngine.Object : null;
            if (buoyancy == null || WaterEffect == null || InWater == null || WaterLevel == null) return false;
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
            Transform top = OnCamera(_camera, Lamp.transform);
            Mouthpiece = top != null ? top.gameObject : null;
            return Mouthpiece != null;
        }

        /// What `t` hangs on the view camera by: the camera's own child above it (or `t`); null = not on it.
        public static Transform OnCamera(Camera cam, Transform t)
        {
            while (t != null && !Carries(cam, t.parent)) t = t.parent;
            return t;
        }

        /// On the camera, or on the stand-in at the player while the view is flown.
        private static bool Carries(Camera cam, Transform t)
        {
            if (t == null) return false;
            return ReferenceEquals(t, DrawTarget.StandIn) || (cam != null && ReferenceEquals(t, cam.transform));
        }

        /// The joint the view camera follows (LocalPlayer.CamFollowHead.headJnt); null = not found.
        public static Transform HeadJoint()
        {
            try
            {
                Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                if (local == null) return null;
                object follow = local.GetField("CamFollowHead").GetValue(null);
                if (follow == null) return null;
                object head = follow.GetType().GetField("headJnt").GetValue(follow);
                return head as Transform;
            }
            catch (Exception) { return null; }
        }

        /// Just the lamp; null = not found. Not in a frame's way.
        public static ScreenFx OnlyLamp()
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
    public sealed class ScreenFxReader
    {
        private readonly ScreenFx _fx = new ScreenFx();
        private readonly ManualLogSource _log;
        private Camera _failedOn;

        public ScreenFxReader(ManualLogSource log) { _log = log; }

        /// Finds everything now, so that a run's first reading need not.
        public void Prepare(Camera camera) { _fx.Bind(camera, _log); }

        public bool Read(Camera camera, out ScreenFxState s)
        {
            s = default(ScreenFxState);
            if (camera == null || ReferenceEquals(camera, _failedOn)) return false;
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
                s.Mouthpiece = _fx.Mouthpiece != null && _fx.Mouthpiece.activeInHierarchy;
                Transform t = camera.transform;
                s.Roll = ReplayCamera.Wrap180(t.eulerAngles.z);
                if (_fx.Head != null)
                    s.Shake = Quaternion.Inverse(t.rotation) * (t.position - _fx.Head.position) - ScreenFxTrack.Rest;
                return true;
            }
            catch (Exception ex)
            {
                _failedOn = camera;
                _log.LogWarning("Screen effects: not recorded until the next load (" + ex.GetType().Name + " " + ex.Message + ").");
                return false;
            }
        }
    }
}
