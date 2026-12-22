using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    public struct SkyKey
    {
        public float T, V;
    }

    // ------------------------------------------------------------------
    // One value over a run as few straight stretches: playback goes evenly
    // from key to key. A reading becomes a key only when no single slope
    // from the last key would pass within the tolerance of every reading
    // since, so a clock that runs evenly takes one key a minute. Nothing
    // but that cone is kept between two keys, and a key once made never
    // changes.
    // ------------------------------------------------------------------
    public sealed class SkyLine
    {
        /// A key at least this often: a file cut off by a crash loses no more.
        public const float MaxSpan = 60f;

        public readonly string Name;
        public readonly List<SkyKey> Keys = new List<SkyKey>();
        private readonly float _tol;
        private SkyKey _last;       // the newest reading
        private bool _open;         // it is not a key yet
        private float _lo, _hi;     // the slopes from the last key that fit so far

        public SkyLine(string name, float tolerance) { Name = name; _tol = tolerance * 0.5f; }

        /// One reading; times go up.
        public void Add(float t, float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return;
            SkyKey k;
            k.T = t;
            k.V = v;
            if (Keys.Count == 0) { Keys.Add(k); _last = k; return; }
            if (t <= _last.T) return;
            if (_open && (!Narrow(k) || t - Keys[Keys.Count - 1].T > MaxSpan))
            {
                Keys.Add(_last);
                _open = false;
            }
            if (!_open)
            {
                _lo = float.NegativeInfinity;
                _hi = float.PositiveInfinity;
                Narrow(k);
                _open = true;
            }
            _last = k;
        }

        private bool Narrow(SkyKey k)
        {
            SkyKey from = Keys[Keys.Count - 1];
            float dt = k.T - from.T;
            _lo = Math.Max(_lo, (k.V - _tol - from.V) / dt);
            _hi = Math.Min(_hi, (k.V + _tol - from.V) / dt);
            return _lo <= _hi;
        }

        /// No more readings: the last one is kept.
        public void End()
        {
            if (_open) Keys.Add(_last);
            _open = false;
        }

        /// The value at t: before the first key that one, after the last the last.
        public bool At(float t, out float v)
        {
            v = 0f;
            if (Keys.Count == 0) return false;
            int lo = 0, hi = Keys.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (Keys[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            if (lo == 0) { v = Keys[0].V; return true; }
            SkyKey a = Keys[lo - 1];
            if (lo == Keys.Count) { v = a.V; return true; }
            SkyKey b = Keys[lo];
            v = b.T <= a.T ? b.V : a.V + (b.V - a.V) * ((t - a.T) / (b.T - a.T));
            return true;
        }
    }

    /// The weather from T on: the game's names of its state and rain type.
    public struct SkyChange
    {
        public float T;
        public string State, Type;
    }

    // ------------------------------------------------------------------
    // The clock, the weather and the wind of a run (T-1212; docs/decisions.md
    // *Replays: the world's changes*). Own lines in the .run, which older
    // readers and the site skip:
    //
    //   wc|<name>|<t>|<value>     a value's key; straight between two keys
    //   ww|<state>|<type>|<t>     the weather's state and rain from t on
    //
    // The clock is in degrees and goes on past 360 (never back at a new
    // day), so the stretch between two keys is right across it.
    // ------------------------------------------------------------------
    public sealed class SkyTrack
    {
        public const string Clock = "clock";       // TimeOfDay, degrees
        public const string Fog = "fog";           // the drawn fog distance
        public const string Dim = "dim";           // the overcast that dims the sun
        public const string Overcast = "overcast", Opacity = "opacity", Alpha = "alpha";   // the cloud material
        public const string Cover = "cover";       // the volumetric clouds
        public const string Moon = "moon";         // how bright the moon is: the game rolls it
        public const string Wind = "wind";         // the wind's strength
        public const string SwayWind = "sway1", SwayBend = "sway2", SwayGrass = "sway3";   // the foliage's own counters
        public const string GameTime = "time", LevelTime = "level";   // what cloud and sea shaders run on

        private static readonly string[] Names = { Clock, Fog, Dim, Overcast, Opacity, Alpha, Cover, Moon, Wind, SwayWind, SwayBend, SwayGrass, GameTime, LevelTime };
        private static readonly float[] Tolerances = { 0.02f, 5f, 0.01f, 0.01f, 0.01f, 0.01f, 0.005f, 0.01f, 0.01f, 0.03f, 0.03f, 0.03f, 0.03f, 0.03f };

        /// Safety stops no run reaches (two hours: some hundred keys a value).
        public const int MaxKeys = 100000;
        public const int MaxChanges = 5000;

        public readonly List<SkyLine> Lines = new List<SkyLine>();
        public readonly List<SkyChange> Changes = new List<SkyChange>();
        private float _clock;
        private bool _clockOn;

        public bool Empty { get { return Lines.Count == 0 && Changes.Count == 0; } }

        public SkyLine Line(string name)
        {
            for (int i = 0; i < Lines.Count; i++) if (Lines[i].Name == name) return Lines[i];
            return null;
        }

        private SkyLine Make(string name)
        {
            SkyLine l = Line(name);
            if (l != null) return l;
            int i = Array.IndexOf(Names, name);
            if (i < 0) return null;
            l = new SkyLine(name, Tolerances[i]);
            Lines.Add(l);
            return l;
        }

        private int Keys()
        {
            int n = 0;
            for (int i = 0; i < Lines.Count; i++) n += Lines[i].Keys.Count;
            return n;
        }

        // --- recording -------------------------------------------------------

        /// One reading; NaN = not readable now.
        public void Read(float t, string name, float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v) || Keys() >= MaxKeys) return;
            SkyLine l = Make(name);
            if (l == null) return;
            if (name == Clock)
            {
                _clock = _clockOn ? _clock + Turned(_clock, v) : v;
                _clockOn = true;
                v = _clock;
            }
            l.Add(t, v);
        }

        /// From `from` (any number of turns) to the clock face's `to`, the short way.
        public static float Turned(float from, float to)
        {
            float d = (to - from) % 360f;
            if (d > 180f) d -= 360f;
            else if (d < -180f) d += 360f;
            return d;
        }

        /// The weather now; kept when it differs from the last.
        public void Weather(float t, string state, string type)
        {
            if (Changes.Count > 0 && Changes[Changes.Count - 1].State == state && Changes[Changes.Count - 1].Type == type) return;
            if (Changes.Count >= MaxChanges) return;
            SkyChange c;
            c.T = t;
            c.State = state ?? "";
            c.Type = type ?? "";
            Changes.Add(c);
        }

        public void End() { for (int i = 0; i < Lines.Count; i++) Lines[i].End(); }

        // --- playback --------------------------------------------------------

        /// NaN when the run has no such value.
        public float At(string name, float t)
        {
            SkyLine l = Line(name);
            float v;
            return l != null && l.At(t, out v) ? v : float.NaN;
        }

        /// The change the weather at t came with, -1 = none recorded.
        public int ChangeAt(float t)
        {
            if (Changes.Count == 0) return -1;
            int i = Changes.Count - 1;
            while (i > 0 && Changes[i].T > t) i--;
            return i;
        }

        // --- the lines ---------------------------------------------------------

        public static bool IsLine(string first) { return first == "wc" || first == "ww"; }

        public void Write(StringBuilder sb, char nl)
        {
            for (int i = 0; i < Lines.Count; i++)
                for (int k = 0; k < Lines[i].Keys.Count; k++)
                    sb.Append("wc|").Append(Lines[i].Name).Append('|').Append(F(Lines[i].Keys[k].T)).Append('|').Append(F(Lines[i].Keys[k].V)).Append(nl);
            for (int i = 0; i < Changes.Count; i++)
                sb.Append("ww|").Append(AttemptFormat.Clean(Changes[i].State)).Append('|').Append(AttemptFormat.Clean(Changes[i].Type)).Append('|').Append(F(Changes[i].T)).Append(nl);
        }

        /// One line of a file; a broken one, one out of order or of an unknown name is skipped.
        public void Parse(string[] p)
        {
            if (p.Length < 4) return;
            SkyKey k;
            if (p[0] == "ww")
            {
                if (!N(p[3], out k.T) || Changes.Count >= MaxChanges || (Changes.Count > 0 && k.T < Changes[Changes.Count - 1].T)) return;
                SkyChange c;
                c.T = k.T;
                c.State = p[1];
                c.Type = p[2];
                Changes.Add(c);
                return;
            }
            if (p[0] != "wc" || !N(p[2], out k.T) || !N(p[3], out k.V)) return;
            SkyLine l = Make(p[1]);
            if (l == null || (l.Keys.Count > 0 && k.T < l.Keys[l.Keys.Count - 1].T) || l.Keys.Count >= MaxKeys) return;
            l.Keys.Add(k);
        }

        private static string F(float v) { return v.ToString("F3", CultureInfo.InvariantCulture); }

        private static bool N(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }
    }

    // ------------------------------------------------------------------
    // What a replay may do to the game's clock (T-1212). The game acts on
    // the time it finds: a new day between 266 and 270, night from 88 and
    // morning from 270 (spawns, cannibals sent to sleep). So the clock
    // itself is only moved inside the part of the day the replay began in,
    // and the light alone goes wherever the run went. Pure: in the tests.
    // ------------------------------------------------------------------
    public static class SkyClock
    {
        public const float Dusk = 88f, NewDay = 266f, Dawn = 270f;
        private const float Edge = 0.5f;

        /// The part of the day: 0 = day (270 round to 88), 1 = night, 2 = the new day's window.
        public static int Part(float deg)
        {
            float d = Face(deg);
            if (d >= Dusk && d <= NewDay) return 1;
            return d > NewDay && d <= Dawn ? 2 : 0;
        }

        /// What the game calls dark (Clock.Update, IL).
        public static bool Dark(float deg)
        {
            float d = Face(deg);
            return d > Dusk && d < Dawn;
        }

        /// 0 to 360.
        public static float Face(float deg)
        {
            float d = deg % 360f;
            return d < 0f ? d + 360f : d;
        }

        /// The clock value to write for the run's `want`, when the game's was
        /// `began` at the replay's start: `want` within the same part of the
        /// day, else that part's edge on the way there; `began` in the new
        /// day's window (never moved about in there).
        public static float Safe(float began, float want)
        {
            int part = Part(began);
            if (part == 2) return Face(began);
            if (Part(want) == part) return Clear(part, Face(want));
            float d = Face(want);
            if (part == 1) return Math.Abs(d - Dusk) < Math.Abs(d - Dawn) || d < Dusk ? Dusk + Edge : NewDay - Edge;
            return d < (Dusk + Dawn) * 0.5f ? Dusk - Edge : Dawn + Edge;
        }

        private static float Clear(int part, float d)
        {
            if (part == 1) return Math.Max(Dusk + Edge, Math.Min(NewDay - Edge, d));
            if (d < Dusk) return Math.Min(d, Dusk - Edge);
            return Math.Max(d, Dawn + Edge);
        }
    }
}
