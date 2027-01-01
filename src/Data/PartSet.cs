using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// An animation's moment: which state (the Animator's hash, or a legacy
    /// clip's name), how far through (1 = once through) and how fast on.
    public struct ClipKey
    {
        public float T;
        public string State;
        public float At, Rate;
    }

    // ------------------------------------------------------------------
    // One part of the world that a run set moving (T-1211 on): a door's
    // leaves, a lift's car, a suitcase's lid, a splinter. Which one: the
    // game's type it belongs to, the part's key in the plugin's table
    // (Game/PartTable) and where its owner stood.
    // ------------------------------------------------------------------
    public sealed class PartTrack
    {
        // Sort: what is recorded of it.
        public const string Share = "share";   // one number, 0 shut to 1 open
        public const string Move = "move";     // the thing itself goes: its place and turn
        public const string Size = "size";     // its own scale changes (water in a barrel, a plant): in the way's place
        public const string Piece = "piece";   // a thing that was not there before: from From to Until
        public const string Clip = "clip";     // an animation's state and time
        public const string Switch = "on";     // 0 = not drawn, 1 = drawn, more = in which of the table's materials

        public const string Hung = "hung";     // what hangs on it or grows in it, as a picture (HungState)

        public int Id;
        public string Sort = "", Owner = "", Key = "", Path = "";
        public Vector3 P;
        public Turn R = Turn.None;    // how the owner stood
        public float From;
        /// When it was gone; float.MaxValue while it was there to the run's end.
        public float Until = float.MaxValue;

        public MovePath Way;          // Move, Piece, Size
        public SkyLine Line;          // Share
        public KeyList<ClipKey> Clips;   // Clip; Hung: the picture as the state
        public KeyList<SkyKey> Steps;   // Switch

        private ClipKey _read;
        private bool _any;

        public PartTrack(string sort)
        {
            Sort = sort;
            if (sort == Move || sort == Piece || sort == Size) Way = new MovePath();
            else if (sort == Share) Line = new SkyLine("", 0.01f);
            else if (sort == Clip || sort == Hung) Clips = new KeyList<ClipKey>(4);
            else if (sort == Switch) Steps = new KeyList<SkyKey>(4);
        }

        /// A sort this version knows.
        public bool Known { get { return Way != null || Line != null || Clips != null || Steps != null; } }

        public int Keys
        {
            get { return Way != null ? Way.Keys.Count : Line != null ? Line.Keys.Count : Clips != null ? Clips.Count : Steps != null ? Steps.Count : 0; }
        }

        // --- recording ---------------------------------------------------------

        /// Missed by less than this, an animation's time takes no key.
        public const float ClipTolerance = 0.05f;

        /// `length`: of the clip, seconds.
        public void AddClip(float t, string state, float at, float length)
        {
            t = ActorSet.KeyTime(t);
            float seconds = length > 0.01f ? length : 1f;
            bool same = _any && _read.State == state;
            if (same && t <= _read.T) return;
            // How fast: as it went since the last reading; at a new state, as it would by itself.
            float rate = same ? (at - _read.At) / (t - _read.T) : 1f / seconds;
            ClipKey now;
            now.T = t;
            now.State = state;
            now.At = at;
            now.Rate = rate;
            bool fits = false;
            if (same)
            {
                ClipKey k = Clips[Clips.Count - 1];
                fits = Math.Abs(k.At + k.Rate * (t - k.T) - at) * seconds <= ClipTolerance;
            }
            if (!fits) Clips.Add(now);
            _read = now;
            _any = true;
        }

        /// More pictures of one rack than a run takes.
        public const int MaxHung = 300;

        public void AddHung(float t, string state)
        {
            int n = Clips.Count;
            if (n >= MaxHung || n > 0 && Clips[n - 1].State == state) return;
            ClipKey k;
            k.T = ActorSet.KeyTime(t);
            k.State = state;
            k.At = k.Rate = 0f;
            Clips.Add(k);
        }

        /// It went from sight where it was last read: no state from there on, and the next reading begins anew.
        public void Away()
        {
            if (!_any) return;
            _any = false;
            ClipKey k;
            k.T = _read.T;
            k.State = "";
            k.At = k.Rate = 0f;
            Clips.Add(k);
        }

        /// It stands still from t on, where it was last read.
        public void HoldClip(float t)
        {
            t = ActorSet.KeyTime(t);
            if (!_any || t <= _read.T) return;
            _read.T = t;
            _read.Rate = 0f;
            Clips.Add(_read);
        }

        public void AddStep(float t, int v)
        {
            if (Steps.Count > 0 && Steps[Steps.Count - 1].V == v) return;
            SkyKey k;
            k.T = ActorSet.KeyTime(t);
            k.V = v;
            Steps.Add(k);
        }

        public void End()
        {
            if (Way != null) Way.End();
            if (Line != null) Line.End();
        }

        // --- playback ------------------------------------------------------------

        /// The recording says something about it at t.
        public bool Shown(float t) { return t >= From && t < Until; }

        public bool ClipAt(float t, out string state, out float at)
        {
            state = "";
            at = 0f;
            int lo = 0, hi = Clips.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (Clips[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            int i = lo - 1;
            if (i < 0) return false;
            state = Clips[i].State;
            at = Math.Max(0f, Clips[i].At + Clips[i].Rate * (t - Clips[i].T));
            // Never past where the next reading of the same state found it; one that runs back there
            // was started over, and this play went on to its own end (T-1368).
            if (i + 1 < Clips.Count && Clips[i + 1].State == state && Clips[i].Rate > 0f && Clips[i + 1].Rate >= 0f && Clips[i + 1].At >= Clips[i].At) at = Math.Min(at, Clips[i + 1].At);
            return true;
        }

        /// Before the first step: as the run found it. That one and the change can have the same time, and then from that time on
        /// it is the change: a part that rests is asked with a time before it.
        public int StepAt(float t)
        {
            int i = Steps.Count - 1;
            while (i > 0 && Steps[i].T > t) i--;
            return i >= 0 ? (int)Math.Round(Steps[i].V) : 0;
        }

        /// When it last changed before t.
        public float SteppedAt(float t)
        {
            int i = Steps.Count - 1;
            while (i > 0 && Steps[i].T > t) i--;
            return i >= 0 ? Steps[i].T : From;
        }

        /// For how long it has been on at `t`, 0 = it is off. On at the first step already: since before it was followed.
        public float OnFor(float t)
        {
            int i = Steps.Count - 1;
            while (i > 0 && Steps[i].T > t) i--;
            if (i < 0 || Math.Round(Steps[i].V) <= 0) return 0f;
            while (i > 0 && Math.Round(Steps[i - 1].V) > 0) i--;
            return i == 0 ? float.PositiveInfinity : Math.Max(0f, t - Steps[i].T);
        }
    }

    // ------------------------------------------------------------------
    // The world's parts a run set moving (T-1211 on; docs/decisions.md
    // *Replays: the world's changes*). A part is in the run from the moment
    // the game first moves it; before that the replay shows it as
    // that moment found it. Own lines in the .run, which older readers and
    // the site skip:
    //
    //   wp|<id>|<sort>|<owner>|<key>|<path>|<t>|<x>|<y>|<z>|<qx>|<qy>|<qz>|<qw>   a part from t on
    //   wk|<id>|<t>|<value>                                    a share, or on / off
    //   wk|<id>|<t>|<x>|<y>|<z>|<qx>|<qy>|<qz>|<qw>            its way, key to key
    //   wk|<id>|<t>|<state>|<at>|<rate>                        an animation from t on; what hangs there (HungState)
    //   we|<id>|<t>                                            it was gone
    // ------------------------------------------------------------------
    public sealed class PartSet
    {
        // Safety stops, far above what a two-hour run holds.
        public const int MaxParts = 20000;
        public const int MaxKeys = 400000;

        public readonly List<PartTrack> Parts = new List<PartTrack>();
        private int _parsed;

        public bool Empty { get { return Parts.Count == 0; } }

        /// Null when the run holds no more.
        public PartTrack Begin(float t, string sort, string owner, string key, string path, Vector3 p, Turn r)
        {
            if (Parts.Count >= MaxParts) return null;
            PartTrack n = new PartTrack(sort);
            n.Id = Parts.Count;
            n.Owner = AttemptFormat.Clean(owner);
            n.Key = AttemptFormat.Clean(key);
            n.Path = AttemptFormat.Clean(path);
            n.P = p;
            n.R = r;
            n.From = ActorSet.KeyTime(t);
            Parts.Add(n);
            return n;
        }

        /// The same part, met again in this run; null when it is new. `path`: of a building's script, null when it is none:
        /// another kind of building in the same place is another one.
        public PartTrack Find(string sort, string owner, string key, string path, Vector3 p)
        {
            for (int i = Parts.Count - 1; i >= 0; i--)
            {
                PartTrack n = Parts[i];
                if (n.Sort == sort && sort != PartTrack.Piece && n.Until == float.MaxValue && n.Key == key && n.Owner == owner && (n.P - p).sqrMagnitude < 0.0025f && (path == null || n.Path == path || SameKind(Plain(n.Path), Plain(path)))) return n;
            }
            return null;
        }

        // "Fire(Clone)/Lit" -> "Fire/Lit"
        public static string Plain(string path)
        {
            string[] p = path.Split('/');
            for (int i = 0; i < p.Length; i++) p[i] = PropSet.KindOf(p[i]);
            return string.Join("/", p);
        }

        /// Two plain paths of a building's script: of the same kind of building? Its own name does not say, every built fire's
        /// is on a "Trigger". What carries one of them, a raft, is no matter.
        public static bool SameKind(string a, string b)
        {
            return a == b || a.EndsWith("/" + b, StringComparison.Ordinal) || b.EndsWith("/" + a, StringComparison.Ordinal);
        }

        public void End()
        {
            for (int i = 0; i < Parts.Count; i++) Parts[i].End();
        }

        // --- the lines ---------------------------------------------------------

        public static bool IsLine(string first) { return first == "wp" || first == "wk" || first == "we"; }

        /// One line of a file; a broken one, or one past the caps, is skipped.
        public void Parse(string[] p)
        {
            int id;
            float t;
            if (p.Length < 3 || !int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) return;
            if (p[0] == "wp")
            {
                Vector3 at;
                if (p.Length < 10 || id != Parts.Count || id >= MaxParts || !N(p[6], out t)) return;
                if (!N(p[7], out at.x) || !N(p[8], out at.y) || !N(p[9], out at.z)) return;
                // One of an unknown sort keeps its place in the list, so the ids after it hold.
                PartTrack n = new PartTrack(p[2]);
                n.Id = id;
                n.Owner = p[3];
                n.Key = p[4];
                n.Path = p[5];
                n.From = t;
                n.P = at;
                float x, y, z, w;
                if (p.Length >= 14 && N(p[10], out x) && N(p[11], out y) && N(p[12], out z) && N(p[13], out w)) n.R = new Turn(x, y, z, w).Unit();
                Parts.Add(n);
                return;
            }
            if (id < 0 || id >= Parts.Count || !N(p[2], out t)) return;
            PartTrack o = Parts[id];
            if (p[0] == "we") { o.Until = t; return; }
            if (_parsed >= MaxKeys || p.Length < 4) return;
            if (o.Way != null)
            {
                PathKey k;
                float x, y, z, w;
                if (p.Length < 10 || !N(p[3], out k.P.x) || !N(p[4], out k.P.y) || !N(p[5], out k.P.z)) return;
                if (!N(p[6], out x) || !N(p[7], out y) || !N(p[8], out z) || !N(p[9], out w)) return;
                if (o.Way.Keys.Count > 0 && t < o.Way.Keys[o.Way.Keys.Count - 1].T) return;
                k.T = t;
                k.R = new Turn(x, y, z, w);
                o.Way.Keys.Add(k);
            }
            else if (o.Clips != null)
            {
                ClipKey k;
                if (p.Length < 6 || !N(p[4], out k.At) || !N(p[5], out k.Rate)) return;
                if (o.Clips.Count > 0 && t < o.Clips[o.Clips.Count - 1].T) return;
                k.T = t;
                k.State = p[3];
                o.Clips.Add(k);
            }
            else if (o.Known)
            {
                SkyKey k;
                KeyList<SkyKey> keys = o.Line != null ? o.Line.Keys : o.Steps;
                if (!N(p[3], out k.V) || keys.Count > 0 && t < keys[keys.Count - 1].T) return;
                k.T = t;
                keys.Add(k);
            }
            else return;
            _parsed++;
        }

        private static bool N(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }
    }
}
