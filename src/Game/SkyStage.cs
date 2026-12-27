using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The sky of a replay (T-1212): time of day, clouds, fog, rain, wind and
    // the sway of trees and bushes as the run recorded them (Data/SkyTrack),
    // at whatever moment the bar is on. A run from before that has the clock
    // alone, from the replay's start on at the game's own speed.
    //
    // THE CLOCK is held (GameTimeScale 0: hunger, thirst and the days
    // survived count from the same step) and written by us. The game acts on
    // the time it finds, a new day or night falling (IL), so TimeOfDay stays
    // in the part of the day the replay began in (Data/SkyClock), and the
    // game's own light override shows the run's time beyond it.
    //
    // THE NIGHT (Game/NightSwap): the moon stands where TimeOfDay says, and
    // the picture's brightness goes by Clock.Dark, so each of those two
    // scripts is shown the run's time while it works, and nothing else is.
    // How bright the moon is, is rolled by the game and recorded.
    //
    // THE WEATHER: the rolls are stopped (they are Invokes), each value is
    // written with nothing left to ease to, and rain comes and goes by the
    // game's TurnOn / AllOff, which know caves and snow. The states between
    // (growing and shrinking clouds) are shown as Idle: with the values
    // written they would start or end a rain of their own. The watcher's
    // rain collectors stand still meanwhile (Game/HeldSteps).
    //
    // THE SWAY's counters run on by themselves with the replay's game time;
    // they are set only when they are off, after a jump. Written every frame
    // they would tremble by a physics step.
    //
    // Everything touched is read before and put back by Release, which runs
    // however the replay ends (Game/WorldPace calls it too).
    // ------------------------------------------------------------------
    internal sealed class SkyStage
    {
        private const float SwayOff = 0.15f;   // seconds of sway
        private const float FlashFor = 0.5f;   // the game's own (IL)

        private readonly ManualLogSource _log;
        private readonly SkyReader _sky;
        private readonly WeatherKeeper _keeper;
        private bool _bound;
        private FieldInfo _gameScale, _speed, _force, _lightOn, _lightAt, _debugWind, _debugWindAt, _lastRain;
        private MethodInfo _allOff, _turnOn;
        private readonly FieldInfo[] _now = new FieldInfo[5], _target = new FieldInfo[5], _vel = new FieldInfo[5];
        // Which recorded value each of the weather's eased values shows; the sky colour has none and is left alone.
        private static readonly string[] Eased = { "CloudOvercast", "CloudOpacityScale", "CloudAlphaSaturation", "VCloudCoverage" };
        private static readonly string[] EasedBy = { SkyTrack.Dim, SkyTrack.Opacity, SkyTrack.Alpha, SkyTrack.Cover };

        private bool _on, _clockHeld, _weatherHeld, _windHeld;
        private float _began, _scaleWas, _perSecond, _fogWas = float.NaN;
        private bool _lightWas, _windWas;
        private float _lightAtWas, _windAtWas;
        private string _weatherWas = "";
        private object _rainWas;
        private object _atmOf, _weatherOf;   // the level's own objects: a load's new ones never get these values
        private int _change;
        private float _moonWas = float.NaN, _moonToWas;
        private FieldInfo _moonTo;
        private readonly NightSwap _night;
        private GameObject _flash;   // the lightning's lights, while we have them on
        private readonly float[] _swayWas = new float[SkyReader.SwayCount];
        private bool _swayHeld;

        public SkyStage(ManualLogSource log)
        {
            _log = log;
            _sky = new SkyReader(log);
            _keeper = new WeatherKeeper(log);
            _night = new NightSwap(log);
            _night.Install();
        }

        public bool On { get { return _on; } }

        private void Bind()
        {
            if (_bound) return;
            _bound = true;
            Type atm = GameBridge.FindGameType("TheForestAtmosphere");
            Type w = GameBridge.FindGameType("TheForest.World.WeatherSystem");
            if (atm != null)
            {
                _gameScale = Of(atm, "GameTimeScale", typeof(float));
                _speed = Of(atm, "RotationSpeed", typeof(float));
                _force = Of(atm, "ForceSunRotationUpdate", typeof(bool));
                _lightOn = Of(atm, "OverrideLightingTimeOfDay", typeof(bool));
                _lightAt = Of(atm, "LightingTimeOfDayOverrideValue", typeof(float));
                _moonTo = Of(atm, "MoonBrightness", typeof(float));
                _debugWind = Of(atm, "debugWind", typeof(bool));
                _debugWindAt = Of(atm, "debugWindIntensity", typeof(float));
                if (_moonTo == null) _log.LogWarning("Replay sky: the moon keeps its own strength, TheForestAtmosphere.MoonBrightness not found.");
            }
            if (w == null) return;
            _lastRain = w.GetField("LastRainTime", SkyReader.Any);
            _allOff = w.GetMethod("AllOff", SkyReader.Any, null, Type.EmptyTypes, null);
            _turnOn = _sky.TypeField != null ? w.GetMethod("TurnOn", SkyReader.Any, null, new[] { _sky.TypeField.FieldType }, null) : null;
            for (int i = 0; i < Eased.Length; i++)
            {
                _now[i] = Of(w, Eased[i] + "CurrentValue", typeof(float));
                _target[i] = Of(w, Eased[i] + "TargetValue", typeof(float));
                _vel[i] = Of(w, Eased[i] + "Velocity", typeof(float));
            }
        }

        private static FieldInfo Of(Type t, string name, Type type)
        {
            FieldInfo f = t.GetField(name, SkyReader.Any);
            return f != null && f.FieldType == type ? f : null;
        }

        /// The replay starts, or it switched to another run: `track` null =
        /// one recorded before.
        public void Begin(SkyTrack track)
        {
            Release();
            Bind();
            object atm = _sky.Atmosphere(), w = _sky.Weather();
            if (atm == null) return;
            _on = true;
            _atmOf = atm;
            _weatherOf = w;
            _change = -2;

            if (_sky.TimeField != null && _gameScale != null && _force != null)
            {
                _began = SkyReader.Get(_sky.TimeField, atm);
                _scaleWas = (float)_gameScale.GetValue(atm);
                _perSecond = _speed != null ? (float)_speed.GetValue(atm) * _scaleWas : 0f;
                if (SkyClock.Part(_began) != 0) _perSecond *= 2f;   // the game's nights go twice as fast (IL)
                if (_lightOn != null && _lightAt != null)
                {
                    _lightWas = (bool)_lightOn.GetValue(atm);
                    _lightAtWas = (float)_lightAt.GetValue(atm);
                }
                _clockHeld = true;
                _night.Begin(_sky.TimeField);
            }
            if (track != null && track.Line(SkyTrack.Wind) != null && _debugWind != null && _debugWindAt != null)
            {
                _windWas = (bool)_debugWind.GetValue(atm);
                _windAtWas = (float)_debugWindAt.GetValue(atm);
                _windHeld = true;
            }
            _moonWas = track != null && track.Line(SkyTrack.Moon) != null && _moonTo != null ? SkyReader.Get(_sky.MoonField, atm) : float.NaN;
            if (!float.IsNaN(_moonWas)) _moonToWas = SkyReader.Get(_moonTo, atm);
            _fogWas = track != null && track.Line(SkyTrack.Fog) != null ? SkyReader.Get(_sky.FogField, atm) : float.NaN;
            object afs = _sky.Foliage(atm);
            if (track != null && afs != null && track.Line(SkyTrack.SwayBend) != null && HasSway())
            {
                for (int i = 0; i < SkyReader.SwayCount; i++) _swayWas[i] = SkyReader.Get(_sky.SwayField(i), afs);
                _swayHeld = true;
            }
            MonoBehaviour mb = w as MonoBehaviour;
            if (track != null && track.Changes.Count > 0 && mb != null && _allOff != null && _turnOn != null)
            {
                _weatherWas = _keeper.Capture();
                if (_weatherWas.Length > 0)
                {
                    _rainWas = _lastRain != null ? _lastRain.GetValue(w) : null;
                    mb.CancelInvoke("RainChance");
                    mb.CancelInvoke("TryRain");
                    mb.CancelInvoke("RandomClouds");
                    _weatherHeld = true;
                }
            }
            _log.LogInfo("Replay sky: " + (track == null ? "the run recorded none, the clock alone follows" : "as recorded") +
                         " (clock " + (_clockHeld ? _began.ToString("0.0") + " deg" : "not held") + ", weather " + (_weatherHeld ? "held" : "left") +
                         ", wind " + (_windHeld ? "held" : "left") + ", sway " + (_swayHeld ? "held" : "left") + ").");
        }

        private bool HasSway()
        {
            for (int i = 0; i < SkyReader.SwayCount; i++) if (_sky.SwayField(i) == null) return false;
            return true;
        }

        /// Every frame, at the replay's time.
        public void Show(SkyTrack track, float t)
        {
            if (!_on) return;
            object atm = _sky.Atmosphere();
            if (atm == null || !ReferenceEquals(atm, _atmOf)) return;
            if (_clockHeld) ShowClock(atm, track, t);
            if (track == null) return;
            if (_windHeld)
            {
                _debugWind.SetValue(atm, true);
                Put(_debugWindAt, atm, track.At(SkyTrack.Wind, t));
            }
            Put(_sky.FogField, atm, track.At(SkyTrack.Fog, t));
            if (!float.IsNaN(_moonWas))
            {
                Put(_sky.MoonField, atm, track.At(SkyTrack.Moon, t));
                Put(_moonTo, atm, track.At(SkyTrack.Moon, t));   // what it goes on to
            }
            if (_swayHeld) ShowSway(atm, track, t);
            object w = _weatherHeld ? _sky.Weather() : null;
            if (w != null && ReferenceEquals(w, _weatherOf)) ShowWeather(w, track, t);
        }

        private void ShowClock(object atm, SkyTrack track, float t)
        {
            float want = track != null ? track.At(SkyTrack.Clock, t) : float.NaN;
            if (float.IsNaN(want)) want = _began + _perSecond * t;
            _gameScale.SetValue(atm, 0f);
            _sky.TimeField.SetValue(atm, SkyClock.Safe(_began, want));
            _force.SetValue(atm, true);   // the game clears it after each use
            _night.Show(SkyClock.Face(want));
            if (_lightOn == null || _lightAt == null) return;
            _lightOn.SetValue(atm, true);
            // The run's own sun, which trailed its clock: at the clock's place the shadows lay elsewhere (T-2519).
            float sun = track != null ? track.SunAt(t) : float.NaN;
            _lightAt.SetValue(atm, SkyClock.Face(float.IsNaN(sun) ? want : sun));
        }

        private void ShowSway(object atm, SkyTrack track, float t)
        {
            object afs = _sky.Foliage(atm);
            if (afs == null) return;
            float bend = track.At(SkyTrack.SwayBend, t);
            if (float.IsNaN(bend) || Mathf.Abs(SkyReader.Get(_sky.SwayField(1), afs) - bend) < SwayOff) return;
            for (int i = 0; i < SkyReader.SwayCount; i++) Put(_sky.SwayField(i), afs, track.At(SkyReader.SwayName(i), t));
        }

        private void ShowWeather(object w, SkyTrack track, float t)
        {
            int at = track.ChangeAt(t);
            if (at != _change)
            {
                _change = at;
                SkyChange c = track.Changes[at];
                bool rain = c.State == "Raining", now = Convert.ToString(_sky.StateField.GetValue(w)) == "Raining";
                bool same = rain && now && Convert.ToString(_sky.TypeField.GetValue(w)) == c.Type;
                object type = rain ? Parse(_sky.TypeField.FieldType, c.Type) : null;
                if (now && !same) _allOff.Invoke(w, null);
                if (rain && !same && type != null) _turnOn.Invoke(w, new[] { type });
                if (!rain)
                {
                    object idle = Parse(_sky.StateField.FieldType, "Idle");
                    if (idle != null) _sky.StateField.SetValue(w, idle);
                }
            }
            Flash(at > 0 && track.Changes[at].State == "Raining" && track.Changes[at - 1].State != "Raining" &&
                  t - track.Changes[at].T < FlashFor);
            for (int i = 0; i < Eased.Length; i++)
            {
                float v = track.At(EasedBy[i], t);
                if (float.IsNaN(v)) continue;
                Put(_now[i], w, v);
                Put(_target[i], w, v);
                Put(_vel[i], w, 0f);
            }
            Material m = _sky.Clouds(w);
            if (m != null)
            {
                MatPut(m, SkyReader.MatOvercast, track.At(SkyTrack.Overcast, t));
                MatPut(m, SkyReader.MatOpacity, track.At(SkyTrack.Opacity, t));
                MatPut(m, SkyReader.MatAlpha, track.At(SkyTrack.Alpha, t));
            }
            m = _sky.VolumeClouds(w);
            if (m != null) MatPut(m, SkyReader.MatCover, track.At(SkyTrack.Cover, t));
        }

        /// The lightning a rain begins with: its lights alone. The game's call
        /// plays the thunder too, whatever the speed or the bar does.
        private void Flash(bool on)
        {
            if (on == (_flash != null)) return;
            if (!on) { _flash.SetActive(false); _flash = null; return; }
            if (_sky.NoLightningHere()) return;
            object clock = GameBridge.ReadStaticField("TheForest.Utils.Scene", "Clock");
            if (clock == null) return;
            FieldInfo f = clock.GetType().GetField("LightningFlashGroup", SkyReader.Any);
            GameObject g = f != null ? f.GetValue(clock) as GameObject : null;
            if (g == null || g.activeSelf) return;
            g.SetActive(true);
            _flash = g;
        }

        /// Everything as it was before Begin. Each part by itself: one that
        /// fails must not keep the others.
        public void Release()
        {
            if (!_on) return;
            _on = false;
            string failed = "";
            object atm = null, w = null;
            try { atm = _sky.Atmosphere(); w = _sky.Weather(); }
            catch (Exception e) { failed += " " + e.Message; }
            if (!ReferenceEquals(atm, _atmOf)) atm = null;
            if (!ReferenceEquals(w, _weatherOf)) w = null;
            _atmOf = _weatherOf = null;
            try { _night.End(); }
            catch (Exception e) { failed += " night: " + e.Message; }
            try
            {
                if (_clockHeld)
                {
                    // Static: also when the level is gone, or the next one's clock would stand.
                    if (_gameScale.IsStatic || atm != null) _gameScale.SetValue(atm, _scaleWas);
                    if (atm != null)
                    {
                        _sky.TimeField.SetValue(atm, _began);
                        _force.SetValue(atm, true);
                        if (_lightOn != null && _lightAt != null)
                        {
                            _lightOn.SetValue(atm, _lightWas);
                            _lightAt.SetValue(atm, _lightAtWas);
                        }
                    }
                }
            }
            catch (Exception e) { failed += " clock: " + e.Message; }
            try
            {
                if (_windHeld && atm != null)
                {
                    _debugWind.SetValue(atm, _windWas);
                    _debugWindAt.SetValue(atm, _windAtWas);
                }
                if (atm != null) Put(_sky.FogField, atm, _fogWas);
                if (atm != null && !float.IsNaN(_moonWas))
                {
                    Put(_sky.MoonField, atm, _moonWas);
                    Put(_moonTo, atm, _moonToWas);
                }
                object afs = _swayHeld && atm != null ? _sky.Foliage(atm) : null;
                if (afs != null) for (int i = 0; i < SkyReader.SwayCount; i++) Put(_sky.SwayField(i), afs, _swayWas[i]);
            }
            catch (Exception e) { failed += " wind: " + e.Message; }
            try
            {
                Flash(false);
                MonoBehaviour mb = w as MonoBehaviour;
                if (_weatherHeld && mb != null)
                {
                    _keeper.Restore(_weatherWas);
                    if (_lastRain != null) _lastRain.SetValue(w, _rainWas);
                    // The game's own repeats (IL); how far each had got is not known.
                    mb.InvokeRepeating("RainChance", 60f, 60f);
                    mb.InvokeRepeating("RandomClouds", 30f, 30f);
                }
            }
            catch (Exception e) { failed += " weather: " + e.Message; }
            _clockHeld = _weatherHeld = _windHeld = _swayHeld = false;
            _rainWas = null;
            if (failed.Length > 0) _log.LogWarning("Replay sky: not all put back:" + failed);
            else _log.LogInfo("Replay sky: the clock, the weather and the wind are the game's again.");
        }

        private static void Put(FieldInfo f, object o, float v)
        {
            if (f != null && !float.IsNaN(v)) f.SetValue(o, v);
        }

        private static void MatPut(Material m, string name, float v)
        {
            if (!float.IsNaN(v) && m.HasProperty(name)) m.SetFloat(name, v);
        }

        private static object Parse(Type t, string name)
        {
            try { return Enum.Parse(t, name); }
            catch (Exception) { return null; }
        }
    }
}
