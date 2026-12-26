using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The clock, the weather and the wind for a run's recording (T-1212;
    // Data/SkyTrack). In the run file: it only reads, and official runs are
    // made with that file alone. Game/SkyStage (practice file) writes the
    // same members in a replay, so their names live here once.
    //
    // The members (IL, tasks/notes/pc-2026-12-22-il/world-3-clock-weather.md;
    // the weather's also game-notes): TheForestAtmosphere holds the clock,
    // the drawn fog and the wind's strength and names the foliage script
    // (`afs`), whose three private counters are the whole phase of the
    // trees' and bushes' sway. WeatherSystem holds the state and what the
    // clouds look like. One that is not found reads NaN and is left out.
    // ------------------------------------------------------------------
    public sealed class SkyReader
    {
        public const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        public const string MatOvercast = "OvercastAmount", MatOpacity = "CloudOpacityScale", MatAlpha = "AlphaSaturation", MatCover = "_Coverage";

        private readonly ManualLogSource _log;
        private bool _bound;
        private FieldInfo _instance, _time, _sun, _fog, _moon, _afs, _state, _type, _dim, _mat, _vClouds;
        private MemberInfo _wind;
        private readonly FieldInfo[] _sway = new FieldInfo[3];
        private static readonly string[] SwayFields = { "domainTime_Wind", "domainTime_2ndBending", "domainTime_Grass" };
        private static readonly string[] SwayNames = { SkyTrack.SwayWind, SkyTrack.SwayBend, SkyTrack.SwayGrass };

        // The weather's words, made once: an enum's text is garbage at each reading.
        private object _stateWas, _typeWas;
        private string _stateText = "", _typeText = "";

        public SkyReader(ManualLogSource log) { _log = log; }

        private void Bind()
        {
            if (_bound) return;
            _bound = true;
            Type atm = GameBridge.FindGameType("TheForestAtmosphere");
            Type weather = GameBridge.FindGameType("TheForest.World.WeatherSystem");
            if (atm != null)
            {
                _instance = atm.GetField("Instance", Any);
                _time = Float(atm, "TimeOfDay");
                _sun = Float(atm, "DelayedTimeOfDay");
                _fog = Float(atm, "Visibility");
                _moon = Float(atm, "MoonLightIntensity");
                _wind = Member(atm, "WindIntensity");
                _afs = atm.GetField("afs", Any);
                for (int i = 0; i < _sway.Length && _afs != null; i++) _sway[i] = Float(_afs.FieldType, SwayFields[i]);
            }
            if (weather != null)
            {
                _state = weather.GetField("State", Any);
                _type = weather.GetField("CurrentType", Any);
                _dim = Float(weather, "CloudOvercastCurrentValue");
                _mat = weather.GetField("CloudOvercastMat", Any);
                _vClouds = weather.GetField("vClouds", Any);
            }
            string missing = "";
            if (_time == null) missing += " TimeOfDay";
            if (_sun == null) missing += " DelayedTimeOfDay";
            if (_fog == null) missing += " Visibility";
            if (_moon == null) missing += " MoonLightIntensity";
            if (_wind == null) missing += " WindIntensity";
            for (int i = 0; i < _sway.Length; i++) if (_sway[i] == null) missing += " " + SwayFields[i];
            if (_state == null || _type == null) missing += " WeatherSystem.State";
            if (_dim == null || _mat == null || _vClouds == null) missing += " clouds";
            if (missing.Length > 0) _log.LogWarning("Replay sky: not found, left out:" + missing + ".");
        }

        private static FieldInfo Float(Type t, string name)
        {
            FieldInfo f = t.GetField(name, Any);
            return f != null && f.FieldType == typeof(float) ? f : null;
        }

        /// A float field or property.
        private static MemberInfo Member(Type t, string name)
        {
            FieldInfo f = Float(t, name);
            if (f != null) return f;
            PropertyInfo p = t.GetProperty(name, Any);
            return p != null && p.PropertyType == typeof(float) && p.CanRead ? p : null;
        }

        /// Puts what shows now into the track.
        public void Read(SkyTrack track, float t)
        {
            Bind();
            object atm = Atmosphere();
            if (atm != null)
            {
                track.Read(t, SkyTrack.Clock, Get(_time, atm));
                track.Read(t, SkyTrack.Sun, Get(_sun, atm));
                track.Read(t, SkyTrack.Fog, Get(_fog, atm));
                track.Read(t, SkyTrack.Moon, Get(_moon, atm));
                track.Read(t, SkyTrack.Wind, Wind(atm));
                object afs = Foliage(atm);
                for (int i = 0; i < _sway.Length && afs != null; i++) track.Read(t, SwayNames[i], Get(_sway[i], afs));
            }
            object w = Weather();
            if (w != null)
            {
                track.Read(t, SkyTrack.Dim, Get(_dim, w));
                Material m = Clouds(w);
                if (m != null)
                {
                    track.Read(t, SkyTrack.Overcast, MatGet(m, MatOvercast));
                    track.Read(t, SkyTrack.Opacity, MatGet(m, MatOpacity));
                    track.Read(t, SkyTrack.Alpha, MatGet(m, MatAlpha));
                }
                m = VolumeClouds(w);
                if (m != null) track.Read(t, SkyTrack.Cover, MatGet(m, MatCover));
                if (_state != null && _type != null)
                {
                    Text(_state.GetValue(w), ref _stateWas, ref _stateText);
                    Text(_type.GetValue(w), ref _typeWas, ref _typeText);
                    track.Weather(t, _stateText, _typeText);
                }
            }
            track.Read(t, SkyTrack.GameTime, Time.time);
            track.Read(t, SkyTrack.LevelTime, Time.timeSinceLevelLoad);
        }

        private static void Text(object now, ref object was, ref string text)
        {
            if (Equals(now, was)) return;
            was = now;
            text = Convert.ToString(now);
        }

        private PropertyInfo _inCaves;
        private FieldInfo _stats;
        private MethodInfo _cold;
        private bool _placeBound;

        /// In a cave or the snow the game makes no lightning (IL, WeatherSystem.Lightning).
        public bool NoLightningHere()
        {
            if (!_placeBound)
            {
                _placeBound = true;
                Type player = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                _inCaves = player != null ? player.GetProperty("IsInCaves", Any) : null;
                _stats = player != null ? player.GetField("Stats", Any) : null;
                _cold = _stats != null ? _stats.FieldType.GetMethod("IsInNorthColdArea", Any, null, Type.EmptyTypes, null) : null;
            }
            if (_inCaves != null && (bool)_inCaves.GetValue(null, null)) return true;
            object stats = _cold != null ? Alive(_stats.GetValue(null)) : null;
            return stats != null && (bool)_cold.Invoke(stats, null);
        }

        // --- the live objects (Game/SkyStage too) ---------------------------------

        public object Atmosphere()
        {
            Bind();
            return _instance != null ? Alive(_instance.GetValue(null)) : null;
        }

        public object Weather()
        {
            Bind();
            return Alive(GameBridge.ReadStaticField("TheForest.Utils.Scene", "WeatherSystem"));
        }

        public object Foliage(object atm) { return _afs != null ? Alive(_afs.GetValue(atm)) : null; }

        /// Null for a destroyed Unity object too.
        private static object Alive(object o)
        {
            UnityEngine.Object u = o as UnityEngine.Object;
            return !ReferenceEquals(u, null) && u == null ? null : o;
        }

        public float Wind(object atm)
        {
            FieldInfo f = _wind as FieldInfo;
            if (f != null) return Get(f, atm);
            PropertyInfo p = _wind as PropertyInfo;
            return p != null ? (float)p.GetValue(atm, null) : float.NaN;
        }

        public Material Clouds(object w) { return _mat != null ? _mat.GetValue(w) as Material : null; }

        private FieldInfo _used;

        public Material VolumeClouds(object w)
        {
            Component vc = _vClouds != null ? _vClouds.GetValue(w) as Component : null;
            if (vc == null) return null;
            if (_used == null) _used = vc.GetType().GetField("materialUsed", Any);
            return _used != null ? _used.GetValue(vc) as Material : null;
        }

        public static float Get(FieldInfo f, object o) { return f == null ? float.NaN : (float)f.GetValue(o); }

        public static float MatGet(Material m, string name) { return m.HasProperty(name) ? m.GetFloat(name) : float.NaN; }

        public FieldInfo TimeField { get { Bind(); return _time; } }
        public FieldInfo FogField { get { Bind(); return _fog; } }
        public FieldInfo MoonField { get { Bind(); return _moon; } }
        public FieldInfo StateField { get { Bind(); return _state; } }
        public FieldInfo TypeField { get { Bind(); return _type; } }
        public FieldInfo SwayField(int i) { Bind(); return _sway[i]; }
        public static string SwayName(int i) { return SwayNames[i]; }
        public const int SwayCount = 3;
    }
}
