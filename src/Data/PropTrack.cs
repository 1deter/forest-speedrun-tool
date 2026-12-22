using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// A rotation as four numbers (Unity's Quaternion without the engine,
    /// so the unit tests and the site can read it).
    public struct Turn
    {
        public float X, Y, Z, W;

        public Turn(float x, float y, float z, float w) { X = x; Y = y; Z = z; W = w; }

        public static readonly Turn None = new Turn(0f, 0f, 0f, 1f);

        public static float Dot(Turn a, Turn b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W; }

        /// From a to b the short way, f 0..1, unit length.
        public static Turn Between(Turn a, Turn b, float f)
        {
            float s = Dot(a, b) < 0f ? -f : f;
            float g = 1f - f;
            return new Turn(a.X * g + b.X * s, a.Y * g + b.Y * s, a.Z * g + b.Z * s, a.W * g + b.W * s).Unit();
        }

        /// The identity when it has no length.
        public Turn Unit()
        {
            double l = Math.Sqrt((double)X * X + (double)Y * Y + (double)Z * Z + (double)W * W);
            if (l < 1e-6 || double.IsNaN(l) || double.IsInfinity(l)) return None;
            return new Turn((float)(X / l), (float)(Y / l), (float)(Z / l), (float)(W / l));
        }
    }

    public struct PathKey
    {
        public float T;
        public Vector3 P;
        public Turn R;
    }

    // ------------------------------------------------------------------
    // A thing's way through the air and over the ground as few straight
    // stretches: the playback goes evenly from key to key, and a reading
    // becomes a key only when the stretch so far would miss one of the
    // readings in it by more than the tolerance. A bounce keeps its
    // corner, a throw's arc takes about 8 keys a second, a thing that lies
    // still takes none.
    // ------------------------------------------------------------------
    public sealed class MovePath
    {
        public const float PosTol = 0.03f;       // metres
        public const float TurnTolDot = 0.9986f; // cos(half of 6 degrees)
        private const float MaxOpenSeconds = 1f; // readings held between two keys
        private const int MaxOpen = 240;         // the same at any frame rate

        public readonly List<PathKey> Keys = new List<PathKey>();
        private List<PathKey> _open;             // readings since the last key

        /// One reading; times go up.
        public void Add(float t, Vector3 p, Turn r)
        {
            PathKey now;
            now.T = ActorSet.KeyTime(t);
            now.P = new Vector3(ActorSet.Q(p.x, 1000f), ActorSet.Q(p.y, 1000f), ActorSet.Q(p.z, 1000f));
            Turn u = r.Unit();
            now.R = new Turn(ActorSet.Q(u.X, 1000f), ActorSet.Q(u.Y, 1000f), ActorSet.Q(u.Z, 1000f), ActorSet.Q(u.W, 1000f));
            if (Keys.Count == 0) { Keys.Add(now); return; }
            if (_open == null) _open = new List<PathKey>(64);
            PathKey last = _open.Count > 0 ? _open[_open.Count - 1] : Keys[Keys.Count - 1];
            if (now.T <= last.T) return;
            if (_open.Count > 0 && !Fits(Keys[Keys.Count - 1], now)) KeyLast();
            else if (_open.Count > 0 && (_open.Count >= MaxOpen || now.T - _open[0].T >= MaxOpenSeconds))
            {
                if (Still(Keys[Keys.Count - 1])) { _open.Clear(); _open.Add(last); }   // it lies there: the last reading says until when
                else KeyLast();
            }
            _open.Add(now);
        }

        /// No more readings: the last one is kept.
        public void End()
        {
            if (_open != null && _open.Count > 0 && !Near(Keys[Keys.Count - 1], _open[_open.Count - 1], 0.001f, 0.99999f)) KeyLast();
            _open = null;
        }

        private void KeyLast()
        {
            Keys.Add(_open[_open.Count - 1]);
            _open.Clear();
        }

        private bool Fits(PathKey from, PathKey to)
        {
            for (int i = 0; i < _open.Count; i++)
                if (!Near(Between(from, to, _open[i].T), _open[i], PosTol, TurnTolDot)) return false;
            return true;
        }

        private bool Still(PathKey at)
        {
            for (int i = 0; i < _open.Count; i++) if (!Near(at, _open[i], PosTol, TurnTolDot)) return false;
            return true;
        }

        private static bool Near(PathKey a, PathKey b, float pos, float dot)
        {
            return (a.P - b.P).sqrMagnitude <= pos * pos && Math.Abs(Turn.Dot(a.R.Unit(), b.R.Unit())) >= dot;
        }

        private static PathKey Between(PathKey a, PathKey b, float t)
        {
            float span = b.T - a.T;
            float f = span <= 0f ? 1f : Math.Max(0f, Math.Min(1f, (t - a.T) / span));
            PathKey k;
            k.T = t;
            k.P = a.P + (b.P - a.P) * f;
            k.R = Turn.Between(a.R, b.R, f);
            return k;
        }

        /// Where it was at t (before the first key: there; after the last:
        /// where it came to rest). False with no key.
        public bool At(float t, out Vector3 p, out Turn r)
        {
            p = Vector3.zero;
            r = Turn.None;
            if (Keys.Count == 0) return false;
            int lo = 0, hi = Keys.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (Keys[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            PathKey k = lo == 0 ? Keys[0] : lo == Keys.Count ? Keys[Keys.Count - 1] : Between(Keys[lo - 1], Keys[lo], t);
            p = k.P;
            r = k.R.Unit();
            return true;
        }
    }

    /// From T on, which parts of a thing were seen: bit n for its nth
    /// renderer, then its lights (Game/PropWatch.PartsOf).
    public struct PropState
    {
        public float T;
        public ulong Seen;
    }

    /// Something the runner or another threw, shot or dropped in a run: a
    /// lit bomb, an arrow, a spear, a molotov, a log.
    public sealed class PropTrack
    {
        /// How it left: it blew up, or it was just gone.
        public const string Blew = "blew";
        public const string Gone = "gone";

        public int Id;
        /// Its prefab's name ("Bomb_Timed").
        public string Kind = "";
        public float From;
        /// When it left; float.MaxValue while it was there to the run's end.
        public float Until = float.MaxValue;
        public string How = "";
        public readonly MovePath Path = new MovePath();
        /// How many parts its states speak of; 0 = no state kept.
        public int Parts;
        public readonly List<PropState> States = new List<PropState>();

        /// The parts seen at t. False when none was kept.
        public bool SeenAt(float t, out ulong seen)
        {
            seen = 0;
            if (States.Count == 0) return false;
            int at = 0;
            for (int i = 1; i < States.Count && States[i].T <= t; i++) at = i;
            seen = States[at].Seen;
            return true;
        }

        /// Since when the part has been seen, for one that is seen at t:
        /// its flame or its splash began then, not with the throw.
        public float SeenSince(float t, int part)
        {
            float since = From;
            for (int i = 0; i < States.Count; i++)
            {
                if (i > 0 && States[i].T > t) break;
                bool on = (States[i].Seen & (1UL << part)) != 0;
                bool before = i > 0 && (States[i - 1].Seen & (1UL << part)) != 0;
                if (on && !before) since = i == 0 ? From : States[i].T;
            }
            return since;
        }

        public bool ShownAt(float t) { return t >= From && t < Until; }
    }

    /// An explosion: when, where, what blew up (the prefab's name), and
    /// which recorded prop it was (-1 = none: a trap, a crate).
    public struct RunBlast
    {
        public float T;
        public string Kind;
        public Vector3 P;
        public int By;
    }

    // ------------------------------------------------------------------
    // The things a run threw and what blew up (T-1190; docs/decisions.md
    // *Replays: bombs, bodies, prompts and menus*). Own lines in the .run,
    // which older readers and the site skip:
    //
    //   o|<id>|<t>|<kind>                              a prop from t on
    //   op|<id>|<t>|<x>|<y>|<z>|<qx>|<qy>|<qz>|<qw>    its way, key to key
    //   os|<id>|<t>|<parts>|<hex>                      which of its parts are seen from t on (T-1195)
    //   oe|<id>|<t>|<blew / gone>                      it left
    //   ob|<t>|<kind>|<x>|<y>|<z>|<by>                 an explosion
    // ------------------------------------------------------------------
    public sealed class PropSet
    {
        // Safety stops, far above what a two-hour run holds.
        public const int MaxProps = 5000;
        public const int MaxKeys = 400000;
        public const int MaxBlasts = 5000;
        public const int MaxStates = 200000;
        /// The parts a state can speak of.
        public const int MaxParts = 64;

        public readonly List<PropTrack> Props = new List<PropTrack>();
        public readonly List<RunBlast> Blasts = new List<RunBlast>();

        // Recording: the props being followed, by their live key.
        private readonly Dictionary<int, PropTrack> _live = new Dictionary<int, PropTrack>();
        private int _keys;
        private int _states;

        public bool Empty { get { return Props.Count == 0 && Blasts.Count == 0; } }

        /// A live object's name as its prefab's ("Bomb_Timed(Clone)" -> "Bomb_Timed").
        public static string KindOf(string name)
        {
            int at = name != null ? name.IndexOf("(Clone)", StringComparison.Ordinal) : -1;
            return ActorSet.CleanName(at > 0 ? name.Substring(0, at) : name);
        }

        // --- recording -------------------------------------------------------

        /// Where the prop `key` (its identity while it lives) is now; the
        /// first reading starts it. False when the run holds no more.
        public bool Read(float t, int key, string kind, Vector3 p, Turn r)
        {
            PropTrack o;
            if (!_live.TryGetValue(key, out o))
            {
                if (Props.Count >= MaxProps || _keys >= MaxKeys) return false;
                o = new PropTrack();
                o.Id = Props.Count;
                o.Kind = kind ?? "";
                o.From = ActorSet.KeyTime(t);
                Props.Add(o);
                _live[key] = o;
            }
            else if (_keys >= MaxKeys) return false;
            int had = o.Path.Keys.Count;
            o.Path.Add(t, p, r);
            _keys += o.Path.Keys.Count - had;
            return true;
        }

        /// The parts of the followed prop `key` that are seen now; kept when it changed.
        public void State(float t, int key, int parts, ulong seen)
        {
            PropTrack o;
            if (parts <= 0 || parts > MaxParts || !_live.TryGetValue(key, out o)) return;
            if (o.States.Count > 0 && (o.Parts != parts || o.States[o.States.Count - 1].Seen == seen)) return;
            AddState(o, ActorSet.KeyTime(t), parts, seen);
        }

        private void AddState(PropTrack o, float t, int parts, ulong seen)
        {
            if (_states >= MaxStates) return;
            PropState s;
            s.T = t;
            s.Seen = seen;
            o.Parts = parts;
            o.States.Add(s);
            _states++;
        }

        /// Path keys in the run.
        public int Keys { get { return _keys; } }

        /// The prop left at t. Nothing for one that is not followed.
        public void Leave(float t, int key, string how)
        {
            PropTrack o;
            if (!_live.TryGetValue(key, out o)) return;
            _live.Remove(key);
            o.Until = ActorSet.KeyTime(t);
            o.How = how;
            int had = o.Path.Keys.Count;
            o.Path.End();
            _keys += o.Path.Keys.Count - had;
        }

        /// The recording of them all is given up at t: none stays behind.
        public void LeaveAll(float t)
        {
            int[] keys = new int[_live.Count];
            _live.Keys.CopyTo(keys, 0);
            for (int i = 0; i < keys.Length; i++) Leave(t, keys[i], PropTrack.Gone);
        }

        /// Something blew up at t; `key` is the followed prop that did, 0 =
        /// none. That prop leaves with it.
        public bool Blast(float t, string kind, Vector3 p, int key)
        {
            int by = -1;
            PropTrack o;
            if (key != 0 && _live.TryGetValue(key, out o))
            {
                by = o.Id;
                Leave(t, key, PropTrack.Blew);
            }
            if (Blasts.Count >= MaxBlasts) return false;
            RunBlast b;
            b.T = ActorSet.KeyTime(t);
            b.Kind = kind ?? "";
            b.P = p;
            b.By = by;
            Blasts.Add(b);
            return true;
        }

        /// The run ended: what is still there stays to its end.
        public void End()
        {
            foreach (KeyValuePair<int, PropTrack> kv in _live)
            {
                int had = kv.Value.Path.Keys.Count;
                kv.Value.Path.End();
                _keys += kv.Value.Path.Keys.Count - had;
            }
            _live.Clear();
        }

        // --- the lines ---------------------------------------------------------

        public static bool IsLine(string first)
        {
            return first == "o" || first == "op" || first == "os" || first == "oe" || first == "ob";
        }

        public void Write(StringBuilder sb, char nl)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            for (int i = 0; i < Props.Count; i++)
            {
                PropTrack o = Props[i];
                string id = o.Id.ToString(inv);
                sb.Append("o|").Append(id).Append('|').Append(F(o.From)).Append('|').Append(AttemptFormat.Clean(o.Kind)).Append(nl);
                for (int k = 0; k < o.Path.Keys.Count; k++)
                {
                    PathKey p = o.Path.Keys[k];
                    sb.Append("op|").Append(id).Append('|').Append(F(p.T));
                    V(sb, p.P);
                    sb.Append('|').Append(F(p.R.X)).Append('|').Append(F(p.R.Y)).Append('|').Append(F(p.R.Z)).Append('|').Append(F(p.R.W)).Append(nl);
                }
                for (int k = 0; k < o.States.Count; k++)
                    sb.Append("os|").Append(id).Append('|').Append(F(o.States[k].T)).Append('|').Append(o.Parts.ToString(inv)).Append('|')
                      .Append(o.States[k].Seen.ToString("x", inv)).Append(nl);
                if (o.Until < float.MaxValue)
                    sb.Append("oe|").Append(id).Append('|').Append(F(o.Until)).Append('|').Append(AttemptFormat.Clean(o.How)).Append(nl);
            }
            for (int i = 0; i < Blasts.Count; i++)
            {
                RunBlast b = Blasts[i];
                sb.Append("ob|").Append(F(b.T)).Append('|').Append(AttemptFormat.Clean(b.Kind));
                V(sb, b.P);
                sb.Append('|').Append(b.By.ToString(inv)).Append(nl);
            }
        }

        /// One line of a file; a broken one, or one past the caps, is skipped.
        public void Parse(string[] p)
        {
            int id;
            float t;
            if (p[0] == "ob")
            {
                RunBlast b = new RunBlast();
                if (p.Length < 7 || Blasts.Count >= MaxBlasts || !N(p[1], out b.T) || !V(p, 3, out b.P)) return;
                b.Kind = p[2];
                if (!int.TryParse(p[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out b.By)) b.By = -1;
                Blasts.Add(b);
                return;
            }
            if (p.Length < 4 || !int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out id) || !N(p[2], out t)) return;
            if (p[0] == "o")
            {
                if (id != Props.Count || id >= MaxProps) return;
                PropTrack n = new PropTrack();
                n.Id = id;
                n.From = t;
                n.Kind = p[3];
                Props.Add(n);
                return;
            }
            if (id < 0 || id >= Props.Count) return;
            PropTrack o = Props[id];
            if (p[0] == "oe") { o.Until = t; o.How = p[3]; return; }
            if (p[0] == "os")
            {
                int parts;
                ulong seen;
                if (p.Length < 5 || !int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out parts) || parts <= 0 || parts > MaxParts) return;
                if (!ulong.TryParse(p[4], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out seen)) return;
                if (o.States.Count > 0 && (o.Parts != parts || t < o.States[o.States.Count - 1].T)) return;
                AddState(o, t, parts, seen);
                return;
            }
            PathKey k;
            float x, y, z, w;
            if (p[0] != "op" || p.Length < 10 || _keys >= MaxKeys || !V(p, 3, out k.P)) return;
            if (!N(p[6], out x) || !N(p[7], out y) || !N(p[8], out z) || !N(p[9], out w)) return;
            if (o.Path.Keys.Count > 0 && t < o.Path.Keys[o.Path.Keys.Count - 1].T) return;
            k.T = t;
            k.R = new Turn(x, y, z, w);
            o.Path.Keys.Add(k);
            _keys++;
        }

        private static string F(float v) { return v.ToString("F3", CultureInfo.InvariantCulture); }

        private static void V(StringBuilder sb, Vector3 v)
        {
            sb.Append('|').Append(F(v.x)).Append('|').Append(F(v.y)).Append('|').Append(F(v.z));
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
