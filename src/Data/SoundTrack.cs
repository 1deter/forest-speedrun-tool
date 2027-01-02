using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// One sound of a run: which event (an index into SoundSet.Names), when
    /// it started and where. One that runs on (a ticking fuse, a chase cry)
    /// also has its end and, when it moved, its way.
    public sealed class RunSound
    {
        public int Name;
        public float T;
        public Vector3 P;
        public bool Runs;
        /// When a running one ended; float.MaxValue while it ran to the run's end.
        public float Until = float.MaxValue;
        /// A running one's places after the first; null = it stayed.
        public KeyList<PathKey> Way;

        /// Where a running one is at t: evenly from place to place.
        public Vector3 At(float t)
        {
            if (Way == null || Way.Count == 0) return P;
            float t0 = T;
            Vector3 p0 = P;
            for (int i = 0; i < Way.Count; i++)
            {
                PathKey k = Way[i];
                if (t < k.T)
                {
                    float span = k.T - t0;
                    return span <= 0f ? k.P : p0 + (k.P - p0) * Math.Max(0f, (t - t0) / span);
                }
                t0 = k.T;
                p0 = k.P;
            }
            return p0;
        }
    }

    // ------------------------------------------------------------------
    // Every sound a run made near the runner (T-1196; docs/decisions.md
    // *Replays: bombs, bodies, prompts and menus*): the runner's, the
    // enemies' and the world's alike, by the game's event path, so a
    // replay plays the same events again. Own lines in the .run, which
    // older readers and the site skip:
    //
    //   yn|<path>|<0 / 1 runs on>       a name; numbered in the file's order
    //   y|<t>|<name>|<x>|<y>|<z>        a sound; numbered the same way
    //   yp|<sound>|<t>|<x>|<y>|<z>      a running one is there at t
    //   ye|<sound>|<t>                  a running one ended
    // ------------------------------------------------------------------
    public sealed class SoundSet
    {
        // Safety stops: two hours of a fight without a break fit.
        public const int MaxSounds = 300000;
        /// Of them the cannibals' and creatures', so that a long fight
        /// leaves room for the runner's own.
        public const int MaxMutant = 240000;
        public const int MaxNames = 1000;
        public const int MaxWay = 200000;

        /// The same event again this soon and this near is one sound.
        private const float SameSeconds = 0.03f;
        private const float SameMetres = 0.5f;
        /// A running one's way: a place each time it moved this far.
        private const float WayStep = 1f;

        public readonly List<string> Names = new List<string>();
        public readonly KeyList<RunSound> Sounds = new KeyList<RunSound>();
        private readonly List<bool> _runs = new List<bool>();
        private readonly Dictionary<string, int> _index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private int _mutant, _way;

        public bool Empty { get { return Sounds.Count == 0; } }

        // --- what is recorded --------------------------------------------------

        /// Whether a run keeps this event. Not kept: music and the mixer's
        /// snapshots; wind, water and birds, which the watcher's own world
        /// makes in a replay too; the menus' clicks.
        public static bool Wanted(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith("event:/", StringComparison.Ordinal)) return false;
            if (path.IndexOf("/music", StringComparison.OrdinalIgnoreCase) >= 0) return false;   // the endgame's too
            if (Under(path, "event:/ambient/")) return Under(path, "event:/ambient/fauna/ambient_creatures/");
            if (Under(path, "event:/ui/")) return Under(path, "event:/ui/ingame/");
            return true;
        }

        /// The watcher's own world makes this one in a replay, round the replay's camera (Game/SoundEar). Neither
        /// recorded nor music, which goes by what the watcher does.
        public static bool WorldMakes(string path)
        {
            return !string.IsNullOrEmpty(path) && Under(path, "event:/ambient/") && !Wanted(path);
        }

        private static bool Under(string path, string folder)
        {
            return path.StartsWith(folder, StringComparison.OrdinalIgnoreCase);
        }

        /// Whether the run has this event at all: its replay then plays each time it
        /// started, and nothing else shown may play it as well.
        public bool Has(string path) { return HasBy(path, float.MaxValue); }

        /// The same, by `t`: one already sounding when the run began is not among the
        /// recorded starts until it starts again.
        public bool HasBy(string path, float t)
        {
            int name;
            return !string.IsNullOrEmpty(path) && _index.TryGetValue(path, out name) && _first[name] <= t;
        }

        private readonly List<float> _first = new List<float>();   // per name, its first start

        private void Keep(RunSound s)
        {
            Sounds.Add(s);
            if (s.T < _first[s.Name]) _first[s.Name] = s.T;
        }

        // --- recording -----------------------------------------------------------

        /// Whether the name with this number runs on until it is stopped.
        internal bool RunsOn(int name) { return _runs[name]; }

        /// A sound started at t. Its number in Sounds, -1 when it is not
        /// kept (the same one again, or the run holds no more).
        public int Add(float t, string path, bool runs, Vector3 p)
        {
            if (Sounds.Count >= MaxSounds) return -1;
            bool mutant = Under(path, "event:/mutants/");
            if (mutant && _mutant >= MaxMutant) return -1;
            int name;
            if (!_index.TryGetValue(path, out name))
            {
                if (Names.Count >= MaxNames) return -1;
                name = Name(path, runs);
            }
            float at = ActorSet.KeyTime(t);
            for (int i = Sounds.Count - 1; i >= 0 && at - Sounds[i].T <= SameSeconds; i--)
                if (Sounds[i].Name == name && (Sounds[i].P - p).sqrMagnitude <= SameMetres * SameMetres) return -1;
            RunSound s = new RunSound();
            s.T = at;
            s.Name = name;
            s.P = Tenth(p);
            s.Runs = runs;
            Keep(s);
            if (mutant) _mutant++;
            return Sounds.Count - 1;
        }

        private int Name(string path, bool runs)
        {
            Names.Add(path);
            _runs.Add(runs);
            _first.Add(float.PositiveInfinity);
            _index[path] = Names.Count - 1;
            return Names.Count - 1;
        }

        /// A running sound is at p now.
        public void Move(int sound, float t, Vector3 p)
        {
            if (sound < 0 || sound >= Sounds.Count || _way >= MaxWay || Sounds[sound].Until < float.MaxValue) return;
            RunSound s = Sounds[sound];
            Vector3 last = s.Way != null ? s.Way[s.Way.Count - 1].P : s.P;
            if ((p - last).sqrMagnitude < WayStep * WayStep) return;
            Key(s, ActorSet.KeyTime(t), Tenth(p));
        }

        private void Key(RunSound s, float t, Vector3 p)
        {
            if (s.Way == null) s.Way = new KeyList<PathKey>(4);
            PathKey k;
            k.T = t;
            k.P = p;
            k.R = Turn.None;
            s.Way.Add(k);
            _way++;
        }

        /// A running sound ended.
        public void Stop(int sound, float t)
        {
            if (sound < 0 || sound >= Sounds.Count) return;
            Sounds[sound].Until = ActorSet.KeyTime(t);
        }

        private static Vector3 Tenth(Vector3 p)
        {
            return new Vector3(ActorSet.Q(p.x, 10f), ActorSet.Q(p.y, 10f), ActorSet.Q(p.z, 10f));
        }

        // --- playing back ------------------------------------------------------------

        /// The first sound that starts after t (Sounds is in time order).
        public int FirstAfter(float t)
        {
            int lo = 0, hi = Sounds.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (Sounds[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            return lo;
        }

        /// Whether a running sound that is not heard is begun in this frame, the clock having come from `prev`. One
        /// that began earlier is taken up in its middle, but for an animal's call: that never ends by itself (the
        /// game leaves it waiting, silent, after its few seconds), so it came anew after every jump, minutes later too.
        public bool Begins(int sound, float prev)
        {
            return Sounds[sound].T > prev || !Under(Names[Sounds[sound].Name], "event:/ambient/fauna/ambient_creatures/");
        }

        // --- the lines -----------------------------------------------------------------

        public static bool IsLine(string first)
        {
            return first == "y" || first == "yn" || first == "yp" || first == "ye";
        }

        private int _mis;   // lines that named no sound shift the numbers: then no way and no end is trusted

        /// One line of a file; a broken one, or one past the caps, is skipped.
        public void Parse(string[] p)
        {
            int n;
            float t;
            Vector3 v;
            if (p[0] == "yn")
            {
                if (p.Length < 3 || Names.Count >= MaxNames) return;
                Name(p[1], p[2] == "1");
                return;
            }
            if (p[0] == "y")
            {
                if (p.Length < 6 || !N(p[1], out t) || !I(p[2], out n) || n < 0 || n >= Names.Count || !V(p, 3, out v) ||
                    Sounds.Count >= MaxSounds || (Sounds.Count > 0 && t < Sounds[Sounds.Count - 1].T)) { _mis++; return; }
                RunSound s = new RunSound();
                s.T = t;
                s.Name = n;
                s.P = v;
                s.Runs = _runs[n];
                Keep(s);
                return;
            }
            if (p.Length < 3 || _mis > 0 || !I(p[1], out n) || n < 0 || n >= Sounds.Count || !N(p[2], out t) || t < Sounds[n].T) return;
            if (p[0] == "ye") { Sounds[n].Until = t; return; }
            if (p[0] != "yp" || p.Length < 6 || _way >= MaxWay || !V(p, 3, out v)) return;
            KeyList<PathKey> way = Sounds[n].Way;
            if (way == null || t >= way[way.Count - 1].T) Key(Sounds[n], t, v);
        }

        private static bool I(string s, out int v)
        {
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
        }

        private static bool N(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }

        private static bool V(string[] p, int at, out Vector3 v)
        {
            v = Vector3.zero;
            float x, y, z;
            if (!N(p[at], out x) || !N(p[at + 1], out y) || !N(p[at + 2], out z)) return false;
            v = new Vector3(x, y, z);
            return true;
        }
    }
}
