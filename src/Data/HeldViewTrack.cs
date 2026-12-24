using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// What the held things show now, filled by the game side (Game/HeldView).
    public sealed class HeldViewSample
    {
        // Their own animators.
        public int Clips;
        public string[] Key = new string[4];     // "item id/path"
        public string[] State = new string[4];
        public float[] At = new float[4], Length = new float[4];

        public bool Map;                         // the map is held
        public float MapZ;                       // the world z its lower edge stands for (cave or outside)
        public Vector3 MapPlace;                 // of the held model under the hand
        public uint[] Drawn = new uint[0];       // a bit per corner of the paper's grid

        public string Film = "";                 // what the camcorder plays; "" = nothing

        public void Clear() { Clips = 0; Map = false; Film = ""; }

        public void Clip(string key, string state, float at, float length)
        {
            if (Clips == Key.Length)
            {
                Array.Resize(ref Key, Clips * 2);
                Array.Resize(ref State, Clips * 2);
                Array.Resize(ref At, Clips * 2);
                Array.Resize(ref Length, Clips * 2);
            }
            Key[Clips] = key; State[Clips] = state; At[Clips] = at; Length[Clips] = length;
            Clips++;
        }
    }

    /// The held map from T on.
    public struct HeldMap
    {
        public float T, Z;
        public Vector3 Place;
        public uint[] Drawn;    // never changed once it is here
    }

    /// The film from T on; "" = none.
    public struct HeldFilm
    {
        public float T;
        public string Path;
    }

    /// The animator of one held thing: its states one after another.
    public sealed class HeldClips
    {
        public string Key;
        public readonly PartTrack Track = new PartTrack(PartTrack.Clip);
        public float SeenAt = -1f;     // recording: when it was last read
    }

    // ------------------------------------------------------------------
    // What a thing in the runner's hands shows beyond being there (T-1218):
    // its own animation (the camcorder's lid, a bow), the squares drawn on
    // the map and the film in the camcorder. Which drawing of Timmy's and which
    // pieces of the map are the model's material and parts, which
    // BodyLookTrack and HeldFxTrack have.
    //
    // Own lines in the .run, skipped by older readers and the site:
    //   ha|<t>|<item id>/<path>|<state>|<at>|<rate>    its animator from t on; no state = put away
    //   hm|<t>|<z>|<x>|<y>|<z>|<squares, hex>          the map: the z of its lower edge, its place, what is drawn
    //   hv|<t>|<film>                                  a film starts; empty = it is over
    // ------------------------------------------------------------------
    public sealed class HeldViewTrack
    {
        /// Safety stops, far above what a two-hour run holds.
        public const int MaxMaps = 20000, MaxFilms = 5000, MaxClips = 200;
        /// Out of the hand this long, a thing's animator begins again.
        public const float Gap = 0.2f;

        public readonly KeyList<HeldClips> Clips = new KeyList<HeldClips>(4);
        public readonly KeyList<HeldMap> Maps = new KeyList<HeldMap>(4);
        public readonly KeyList<HeldFilm> Films = new KeyList<HeldFilm>(4);

        // --- recording ---------------------------------------------------------

        public void Add(float t, HeldViewSample s)
        {
            for (int i = 0; i < s.Clips; i++)
            {
                HeldClips c = Of(s.Key[i]);
                if (c == null) continue;
                if (t - c.SeenAt > Gap) c.Track.Away();
                c.SeenAt = t;
                c.Track.AddClip(t, s.State[i], s.At[i], s.Length[i]);
            }
            if (s.Map && Maps.Count < MaxMaps && !Same(s))
            {
                HeldMap m;
                m.T = ActorSet.KeyTime(t);
                m.Z = s.MapZ;
                m.Place = s.MapPlace;
                m.Drawn = Maps.Count > 0 && Same(Maps[Maps.Count - 1].Drawn, s.Drawn) ? Maps[Maps.Count - 1].Drawn : (uint[])s.Drawn.Clone();
                Maps.Add(m);
            }
            if (Films.Count < MaxFilms && s.Film != (Films.Count > 0 ? Films[Films.Count - 1].Path : ""))
            {
                HeldFilm f;
                f.T = ActorSet.KeyTime(t);
                f.Path = s.Film;
                Films.Add(f);
            }
        }

        private HeldClips Of(string key)
        {
            for (int i = 0; i < Clips.Count; i++) if (ReferenceEquals(Clips[i].Key, key) || Clips[i].Key == key) return Clips[i];
            if (Clips.Count >= MaxClips) return null;
            HeldClips c = new HeldClips();
            c.Key = key;
            Clips.Add(c);
            return c;
        }

        private bool Same(HeldViewSample s)
        {
            if (Maps.Count == 0) return false;
            HeldMap m = Maps[Maps.Count - 1];
            return Math.Abs(m.Z - s.MapZ) < 0.01f && (m.Place - s.MapPlace).sqrMagnitude < 0.000001f && Same(m.Drawn, s.Drawn);
        }

        private static bool Same(uint[] a, uint[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        // --- the file ------------------------------------------------------------

        public static bool IsLine(string first) { return first == "ha" || first == "hm" || first == "hv"; }

        /// One of its lines, split at '|'. A broken one, or one out of order, is skipped.
        public void Read(string[] p)
        {
            float t;
            if (p.Length < 3 || !N(p[1], out t)) return;
            if (p[0] == "hv")
            {
                if (Films.Count >= MaxFilms || (Films.Count > 0 && t < Films[Films.Count - 1].T)) return;
                HeldFilm f;
                f.T = t;
                f.Path = p[2];
                Films.Add(f);
            }
            else if (p[0] == "hm")
            {
                HeldMap m;
                if (p.Length < 7 || Maps.Count >= MaxMaps || (Maps.Count > 0 && t < Maps[Maps.Count - 1].T)) return;
                m.T = t;
                if (!N(p[2], out m.Z) || !N(p[3], out m.Place.x) || !N(p[4], out m.Place.y) || !N(p[5], out m.Place.z)) return;
                m.Drawn = Squares(p[6]);
                if (m.Drawn != null) Maps.Add(m);
            }
            else if (p[0] == "ha")
            {
                ClipKey k;
                if (p.Length < 6 || !N(p[4], out k.At) || !N(p[5], out k.Rate)) return;
                k.T = t;
                k.State = p[3];
                HeldClips c = Of(p[2]);
                if (c == null || (c.Track.Keys > 0 && t < c.Track.Clips[c.Track.Keys - 1].T)) return;
                c.Track.Clips.Add(k);
            }
        }

        /// Eight letters a word; null = broken.
        public static uint[] Squares(string hex)
        {
            if (hex.Length % 8 != 0 || hex.Length > 8 * 1024) return null;
            uint[] bits = new uint[hex.Length / 8];
            for (int i = 0; i < bits.Length; i++)
                if (!uint.TryParse(hex.Substring(i * 8, 8), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out bits[i])) return null;
            return bits;
        }

        private static bool N(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }

        // --- playback --------------------------------------------------------------

        /// The map's entry at t. Before the first one that is the first: it is not in the hand yet. -1 = there is none.
        public int MapAt(float t)
        {
            int lo = 0, hi = Maps.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (Maps[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            return lo > 0 ? lo - 1 : Maps.Count > 0 ? 0 : -1;
        }

        /// The film's entry at t; -1 = before the first.
        public int FilmAt(float t)
        {
            int i = Films.Count - 1;
            while (i >= 0 && Films[i].T > t) i--;
            return i;
        }

        public static bool Bit(uint[] drawn, int i)
        {
            return i / 32 < drawn.Length && (drawn[i / 32] & (1u << (i % 32))) != 0;
        }

        /// The runner's pin on the paper (IL, CaveMapDrawer.Update): x from 0.5 to -0.5 as the world x goes from
        /// xMin to xMax, y from -0.5 to 0.5 as the world z does from zMin to zMax.
        public static Vector3 Pin(Vector3 at, float xMin, float xMax, float zMin, float zMax)
        {
            return new Vector3(0.5f - Share(at.x, xMin, xMax), Share(at.z, zMin, zMax) - 0.5f, 0f);
        }

        private static float Share(float v, float from, float to)
        {
            return Math.Abs(to - from) < 0.001f ? 0.5f : Math.Max(0f, Math.Min(1f, (v - from) / (to - from)));
        }
    }

    // ------------------------------------------------------------------
    // What a replay does with a film. The engine can only play one from its
    // start, pause it and stop it (IL, MovieTexture): there is no place in it
    // to go to. So a film the replay runs into plays; one the bar is dragged
    // into stands on its first picture.
    // ------------------------------------------------------------------
    public sealed class FilmPlay
    {
        public enum Act { None, Off, Start, Still, Pause, GoOn }

        /// A step of the clock over this, or back, is a jump (a frame at the replay's top speed is far less).
        public const float Jump = 1f;

        private int _entry = -1;
        private float _t;
        private bool _running, _paused;

        public void Reset() { _entry = -1; _running = false; _paused = false; _t = -1f; }

        /// `entry`: the film that shows, -1 = none; `since`: when it began; `still`: the clock stands.
        public Act Step(int entry, float since, float t, bool still)
        {
            bool jumped = t < _t - 0.001f || t - _t > Jump;
            _t = t;
            if (entry != _entry || (jumped && entry >= 0))
            {
                bool again = entry == _entry && !_running;   // dragged about in a film that stands already
                _entry = entry;
                if (entry < 0) { _running = false; return Act.Off; }
                _running = t - since <= Jump;
                _paused = still;
                if (_running) return Act.Start;
                return again ? Act.None : Act.Still;
            }
            if (!_running || still == _paused) return Act.None;
            _paused = still;
            return still ? Act.Pause : Act.GoOn;
        }
    }
}
