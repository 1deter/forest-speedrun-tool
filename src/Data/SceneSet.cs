using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// A mesh of the game's, as it is found again: names alone repeat ("default").
    public struct SceneMesh
    {
        public string Name;
        public int Vertices;      // Foam: no mesh but particles, the name is their object's
        public Vector3 Size;      // of its own box

        public const int Foam = -1;
        public bool IsFoam { get { return Vertices == Foam; } }
    }

    /// How a piece is drawn: its materials by name, its layer, its shadow.
    public struct SceneLook
    {
        public string[] Materials;
        public int Layer;
        /// Unity's ShadowCastingMode.
        public int Shadow;
        public bool Receives;
    }

    /// One building or blueprint. Its pieces are kept in its own frame.
    public sealed class SceneThing
    {
        public int Id;
        public string Name = "";      // its object's, "(Clone)" left out
        public float From;
        public float Until = float.MaxValue;   // when it was gone
        public bool New;              // put up in the run: not there before From
        public bool Whole;            // all it had when it was met was read
        public bool ByHand;           // for a replay: the runner built it, no load brought it back
        public Vector3 P;
        public Turn R = Turn.None;
        public readonly MovePath Way = new MovePath(0.01f, 0.999996f);   // once it moves (a raft)

        public bool ShownAt(float t) { return (t >= From || !New) && t < Until; }
    }

    /// What the game draws by distance: its middle, and how far each level is seen, the finest first.
    public sealed class SceneGroup
    {
        public int Thing;
        public Vector3 P;
        public float[] Far;

        /// The level the game surely draws at that distance: Far.Length beyond the last, -1 within
        /// `edge` of a border, where it can still be the one before (the game's switch comes late).
        public int Sure(float distance, float edge)
        {
            int level = Far.Length;
            for (int i = Far.Length - 1; i >= 0; i--)
            {
                if (System.Math.Abs(distance - Far[i]) < edge) return -1;
                if (distance < Far[i]) level = i;
            }
            return level;
        }

        /// A mesh of level `own` is not drawn: whether that says no more than how far off he stands. `gone`: its object is
        /// off, and the distance does not switch that. `now`: the level he is in for sure, -1 near a border.
        public static bool OffByDistance(bool gone, int now, int own) { return !gone && now != own; }

        /// A mesh the distance keeps from being drawn is part of its building all the same, for a replay that looks from
        /// elsewhere: when its object is on and it was never read (`never`), or came back since it went (`back`).
        public static bool IsThere(bool on, bool never, bool back) { return on && (never || back); }

        /// Of the levels the run has meshes of, the one for `level`: the finer first, it was never near enough
        /// for the other. `level` itself when it has none at all, or is past the last.
        public static int Known(int level, bool[] has)
        {
            if (level >= has.Length) return level;
            for (int i = level; i >= 0; i--) if (has[i]) return i;
            for (int i = level + 1; i < has.Length; i++) if (has[i]) return i;
            return level;
        }

        /// Within `edge` of where the last level ends.
        public bool AtTheEnd(float distance, float edge)
        {
            float last = Far.Length > 0 ? Far[Far.Length - 1] : 0f;
            return last > 0f && System.Math.Abs(distance - last) < edge;
        }

        /// The level drawn from there; Far.Length = none, past the last, as the game does it (seen at a log
        /// holder and a food holder). One whose last distance could not be read stays however far.
        public int LevelAt(float distance)
        {
            for (int i = 0; i < Far.Length; i++) if (distance < Far[i]) return i;
            return Far.Length > 0 && Far[Far.Length - 1] > 0f ? Far.Length : Far.Length - 1;
        }
    }

    /// A mesh found switched off: the game switches a building's looks by distance a moment after the runner
    /// has crossed the border, so it is off for sure only once it has stayed so, and then it went as it was
    /// first found off (T-2293).
    public struct OffWait
    {
        public const float For = 1f;       // seconds; the game's switch was seen to come "within a second"
        public const float Apart = 1.5f;   // not looked at for that long: what was found before says nothing

        private bool _off, _drawn;   // _drawn: it was seen on in its own level, and that level has not been left since
        private float _from, _seen;

        public bool Waiting { get { return _off; } }

        /// Found off at t: true once it is for sure, since `from`.
        public bool Off(float t, out float from)
        {
            if (t < _seen || t - _seen > Apart) _off = _drawn = false;
            if (!_off) { _off = true; _from = t; }
            _seen = t;
            from = _from;
            if (t - _from < For) return false;
            _off = false;
            return true;
        }

        /// Seen on at t; `own`: in its own level, not left on for a moment past the border.
        public void On(float t, bool own)
        {
            _off = false;
            _drawn = own;
            _seen = t;
        }

        /// Its level is left, or no longer sure. True when it goes now (Went): it was on in this level and was taken off just
        /// before. One not seen on in it was only late: the runner turned back at the border before the game had switched.
        public bool Left()
        {
            if (!_drawn) _off = false;
            _drawn = false;
            return _off;
        }

        /// It goes now, whatever for: when it was first found off, if it waits, else t. Never before `last`, its latest key.
        public float Went(float t, float last)
        {
            if (!_off) return t;
            _off = false;
            return _from < last ? last : _from < t ? _from : t;
        }
    }

    /// None of a group's meshes is drawn, within metres of its last border: sure only once none has been for a
    /// while, since they are read one after another and some are off by themselves (T-2519).
    public struct NoneWait
    {
        private float _seen, _read;
        private bool _on;

        /// One of them was read at t, drawn or not. True once none was drawn for long enough.
        public bool Read(float t, bool drawn)
        {
            if (!_on || drawn || t < _read || t - _read > OffWait.For) _seen = t;   // not looked at for that long: what was before says nothing
            _on = true;
            _read = t;
            return t - _seen >= OffWait.For;
        }
    }

    public struct ScenePiece
    {
        public int Thing, Mesh;
        public int Group;         // -1: drawn from anywhere
        public int Level;
    }

    /// From T on the game drew this level of a group.
    public struct LevelKey
    {
        public float T;
        public int Group, Level;
    }

    /// From T on a piece is so; Look -1: it is not drawn.
    public struct SceneKey
    {
        public float T;
        public int Piece, Look;
        public Vector3 P, S;
        public Turn R;
        public HungBone[] Bones;  // a mesh drawn from its bones; null for any other
    }

    // ------------------------------------------------------------------
    // Every building near the runner as it was drawn (T-1588): one list of
    // its meshes, then only what changes. Whatever the game does to a
    // building (a log put in, a hit, something hung on it, a trap that
    // springs, a raft that sails) is a mesh that comes, goes, turns or wears
    // something else, so no kind needs a rule of its own. Flames, smoke,
    // lights and sounds are not in it (Data/PartSet, Data/SoundTrack). The
    // foam round a raft can be, like a mesh, in runs of a build that took it (T-2519; SceneWatch.TakesFoam).
    //
    //   nm|<id>|<name>|<vertices>|<sx>|<sy>|<sz>                 a mesh
    //   nl|<id>|<material>+<material>|<layer>|<shadow>|<receives>   a look
    //   nt|<id>|<name>|<new>|<t>|<x>|<y>|<z>|<qx>|<qy>|<qz>|<qw>    a building from t on
    //   ng|<id>|<building>|<x>|<y>|<z>|<far>+<far>              levels by distance
    //   nv|<group>|<t>|<level>                                  the level drawn from t on
    //   np|<id>|<building>|<mesh>|<group>|<level>               a piece
    //   nk|<piece>|<t>|-1                                       not drawn from t on
    //   nk|<piece>|<t>|<look>|<x>|<y>|<z>|<n>|<a>|<b>|<c>|<s>[+<sy>+<sz>][|<bone>+<bone>]
    //   nw|<building>|<t>|<x>|<y>|<z>|<qx>|<qy>|<qz>|<qw>       where the building went
    //   ne|<building>|<t>                                       it was gone
    //   nf|<building>|1                                         all it had when it was met is in the run
    //   ns, nx                                                  a loose stone or stick (Data/LooseSet)
    //
    // The game's switch comes metres late, so near a border the distance alone does not say which level was
    // drawn (T-2519): nv does. Foam is a mesh of -1 vertices.
    //
    // n is which of the turn's four numbers is the largest: left out, it follows from the other three
    // (a, b, c), so those say more in less. A bone is nine numbers with spaces between (Data/HungState). The keys
    // of a building met just now carry its From, a little before others; those of a repair the moment
    // it began, and a mesh first drawn long after it was found the moment it was found. One switched off
    // carries the moment it was first found off, a second or so before others (OffWait).
    // ------------------------------------------------------------------
    public sealed class SceneSet
    {
        // Safety stops: a large base with much done to it is a tenth of each.
        public const int MaxThings = 2000, MaxPieces = 60000, MaxKeys = 400000, MaxNames = 20000;

        public readonly List<SceneMesh> Meshes = new List<SceneMesh>();
        public readonly List<SceneLook> Looks = new List<SceneLook>();
        public readonly List<SceneThing> Things = new List<SceneThing>();
        public readonly List<SceneGroup> Groups = new List<SceneGroup>();
        public readonly KeyList<ScenePiece> Pieces = new KeyList<ScenePiece>();
        public readonly KeyList<SceneKey> Keys = new KeyList<SceneKey>();
        public readonly KeyList<LevelKey> Levels = new KeyList<LevelKey>();

        public readonly LooseSet Loose = new LooseSet();   // what lies on the ground, with these meshes and looks

        public bool Empty { get { return Things.Count == 0 && Loose.Empty; } }

        // --- recording ---------------------------------------------------------

        /// -1 when the run holds no more; so of the others.
        public int Mesh(string name, int vertices, Vector3 size)
        {
            if (Meshes.Count >= MaxNames) return -1;
            SceneMesh m;
            m.Name = HungState.Name(name);
            m.Vertices = vertices;
            m.Size = size;
            Meshes.Add(m);
            return Meshes.Count - 1;
        }

        public int Look(string[] materials, int layer, int shadow, bool receives)
        {
            if (Looks.Count >= MaxNames) return -1;
            SceneLook l;
            l.Materials = new string[materials.Length];
            for (int i = 0; i < materials.Length; i++) l.Materials[i] = HungState.Name(materials[i]);
            l.Layer = layer;
            l.Shadow = shadow;
            l.Receives = receives;
            Looks.Add(l);
            return Looks.Count - 1;
        }

        public SceneThing Begin(string name, float t, bool made, Vector3 p, Turn r)
        {
            if (Things.Count >= MaxThings) return null;
            SceneThing n = new SceneThing();
            n.Id = Things.Count;
            n.Name = HungState.Name(name);
            n.From = ActorSet.KeyTime(t);
            n.New = made;
            n.P = p;
            n.R = r;
            Things.Add(n);
            return n;
        }

        public int Group(int thing, Vector3 p, float[] far)
        {
            if (Groups.Count >= MaxPieces || far.Length == 0) return -1;
            SceneGroup g = new SceneGroup();
            g.Thing = thing;
            g.P = p;
            g.Far = far;
            Groups.Add(g);
            return Groups.Count - 1;
        }

        public int Piece(int thing, int mesh, int group, int level)
        {
            if (Pieces.Count >= MaxPieces || mesh < 0) return -1;
            ScenePiece p;
            p.Thing = thing;
            p.Mesh = mesh;
            p.Group = group;
            p.Level = level;
            Pieces.Add(p);
            return Pieces.Count - 1;
        }

        /// The game draws this level of the group now.
        public void Level(int group, float t, int level)
        {
            if (Levels.Count >= MaxPieces) return;
            LevelKey k;
            k.T = ActorSet.KeyTime(t);
            k.Group = group;
            k.Level = level;
            Levels.Add(k);
        }

        public bool Key(SceneKey k)
        {
            if (Keys.Count >= MaxKeys) return false;
            k.T = ActorSet.KeyTime(k.T);
            Keys.Add(k);
            return true;
        }

        public bool Full { get { return Keys.Count >= MaxKeys - 1000; } }

        /// Of `left` readings, how many go to one of `waiting` buildings that has `has` meshes: a small
        /// one is read whole, what it leaves goes to the others.
        public static int Share(int left, int waiting, int has) { return System.Math.Min(has, System.Math.Max(1, left / System.Math.Max(1, waiting))); }

        /// The least time between two keys of a piece with that many in all, `moves` of them since it last lay
        /// still: what never rests costs less and less.
        public static float Apart(int keys, int moves, bool bones)
        {
            float apart = keys < 150 ? 0f : keys < 600 ? 0.1f : keys < 2000 ? 0.5f : 5f;
            if (bones) return System.Math.Max(apart * 4f, 0.05f);
            // The first of a movement are what springs or swings open; of what tumbles on, fewer are not missed.
            return System.Math.Max(apart, moves < 12 ? 0f : moves < 40 ? 0.065f : 0.1f);
        }

        public void Gone(SceneThing thing, float t)
        {
            thing.Way.End();
            thing.Until = ActorSet.KeyTime(t);
        }

        public void End()
        {
            for (int i = 0; i < Things.Count; i++) Things[i].Way.End();
        }

        // --- playback ------------------------------------------------------------

        /// The keys of each piece together, by time (those of one moment as they were read):
        /// piece n has order[start[n]] to order[start[n + 1] - 1].
        public void ByPiece(out int[] start, out int[] order)
        {
            int n = Keys.Count;
            start = new int[Pieces.Count + 1];
            order = new int[n];
            for (int i = 0; i < n; i++) start[Keys[i].Piece + 1]++;
            for (int i = 1; i < start.Length; i++) start[i] += start[i - 1];
            int[] next = (int[])start.Clone();
            for (int i = 0; i < n; i++)
            {
                SceneKey k = Keys[i];
                int at = next[k.Piece]++;
                // Nearly always in order already.
                for (; at > start[k.Piece] && Keys[order[at - 1]].T > k.T; at--) order[at] = order[at - 1];
                order[at] = i;
            }
        }

        private const float MetWithin = 3f;    // a large base is read over seconds
        private int[] _levelStart, _levelOrder;

        /// The level the run saw drawn at t; -1 when it does not say. Its first one was so from the moment the building was met.
        public int DrawnAt(int group, float t)
        {
            if (_levelStart == null)
            {
                _levelStart = new int[Groups.Count + 1];
                _levelOrder = new int[Levels.Count];
                for (int i = 0; i < _levelOrder.Length; i++) _levelStart[Levels[i].Group + 1]++;
                for (int i = 1; i < _levelStart.Length; i++) _levelStart[i] += _levelStart[i - 1];
                int[] next = (int[])_levelStart.Clone();
                for (int i = 0; i < _levelOrder.Length; i++) _levelOrder[next[Levels[i].Group]++] = i;   // written in order of time
            }
            int from = _levelStart[group], lo = from, hi = _levelStart[group + 1];
            if (lo == hi) return -1;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (Levels[_levelOrder[mid]].T <= t) lo = mid + 1; else hi = mid;
            }
            LevelKey k = Levels[_levelOrder[lo > from ? lo - 1 : from]];
            return lo > from || k.T <= Things[Groups[group].Thing].From + MetWithin ? k.Level : -1;
        }

        /// The level to draw where the runner looks from: by the distance where that is sure, near a border the one the run saw.
        public int LevelSeen(int group, float distance, float t, float edge)
        {
            SceneGroup g = Groups[group];
            int by = g.LevelAt(distance);
            if (g.Sure(distance, edge) >= 0) return by;
            int seen = DrawnAt(group, t);
            // Of the two that meet there: an older word than the last border crossed says nothing.
            return seen >= 0 && System.Math.Abs(seen - by) <= 1 ? seen : by;
        }

        /// Whether the piece's first key says how it was when its building was met: it was so before, too.
        public bool Found(SceneKey first) { return first.T <= Things[Pieces[first.Piece].Thing].From + 0.0011f; }

        private const float AtOnce = 0.5f;

        /// It goes at t: a blueprint as its building is finished.
        public static bool EndsAt(SceneThing n, float t) { return System.Math.Abs(n.Until - t) <= AtOnce; }

        private const float SameSpot = 0.0025f;   // squared
        public const float Replaced = 1f;

        /// Met at t: since when it is back, when the same building stood here before in this run and went;
        /// below 0 when none did. `load`: when all of them went at once, the last time, as a save was loaded.
        /// One that was broken before that comes with the load, not as it went. One the game puts another in place of
        /// (a trap set again, a repair) was never away.
        public float BackSince(string name, Vector3 p, float t, float load)
        {
            for (int i = Things.Count - 1; i >= 0; i--)
            {
                SceneThing was = Things[i];
                if (was.Until > t || was.Name != name || (was.P - p).sqrMagnitude > SameSpot) continue;
                if (t - was.Until <= Replaced) return was.Until;
                return load >= was.Until - 0.002f ? System.Math.Max(load, was.Until) : t;
            }
            return -1f;
        }

        /// A repair throws a building's meshes away and puts new ones in their place in one moment, read over
        /// several: what is found gone, or new, at t went or came at `lost`, the first of them, when that is
        /// at most `within` ago. `lost` below 0: none did.
        public static float SwapAt(float lost, float t, float within) { return lost >= 0f && t >= lost && t - lost <= within ? lost : t; }

        /// The same of one found gone at t that was last seen there at `seen`: with the others, if it was not seen since.
        public static float WentAt(float lost, float seen, float t) { return seen < lost ? SwapAt(lost, t, WentWith) : t; }

        public const float WentWith = 1f, CameWith = 0.3f;   // seconds after the first that went
        public const float EmptyFor = 1f;
        private const float LastsFor = 3f;   // a rock pit burnt on for 1.9 s

        /// When the last of a building goes that was broken at t, its flames with it: as the run saw it go, else a second later (IL).
        public float OverAt(int thing, float t)
        {
            float end = thing >= 0 ? Things[thing].Until : float.MaxValue;
            return end >= t && end <= t + LastsFor ? end : t + EmptyFor;
        }

        /// It stands at t: until its end, and again once a load has put up another in its place,
        /// within `reach` of where it last was, or anywhere on the way it went: a load puts it back where it was saved.
        public bool Stands(int thing, float t, float reach) { return Standing(thing, t, reach) >= 0; }

        /// The runner built it: not so when one like it went there just then, a repair.
        public void MarkBuilt(int thing)
        {
            SceneThing n = Things[thing];
            for (int i = 0; i < Things.Count; i++)
            {
                SceneThing o = Things[i];
                if (i != thing && o.Name == n.Name && System.Math.Abs(o.Until - n.From) <= AtOnce && (o.P - n.P).sqrMagnitude <= 0.25f) return;
            }
            n.ByHand = true;
        }

        /// What was switched on at `since` on that building is on at t still: it stands, or a load or a repair put it back.
        /// Another the runner built there since has only what was switched on since.
        public bool GoesOn(int thing, float t, float reach, float since)
        {
            int now = Standing(thing, t, reach);
            return now >= 0 && (now == thing || !Things[now].ByHand || since >= Things[now].From - AtOnce);
        }

        /// The runner built it where one like it had stood before the run and was gone by then.
        /// What stands there in the world the run began in is that other one.
        public bool TookPlace(int thing, float reach)
        {
            SceneThing n = Things[thing];
            return n.ByHand && GoneBefore(n.Name, n.P, n.From, reach);
        }

        /// One of that name stood there before the run and was gone by t.
        public bool GoneBefore(string name, Vector3 p, float t, float reach)
        {
            for (int i = 0; i < Things.Count; i++)
            {
                SceneThing o = Things[i];
                if (!o.New && o.Name == name && o.Until < t - AtOnce && (o.P - p).sqrMagnitude <= reach * reach) return true;
            }
            return false;
        }

        /// The one that stands there then: itself, or the one a load has put up in its place; -1 for none.
        private int Standing(int thing, float t, float reach)
        {
            SceneThing n = Things[thing];
            if (t < n.Until) return thing;
            Vector3 last, p;
            Turn r;
            int best = -1;
            float near = float.MaxValue;
            if (!n.Way.At(n.Until, out last, out r)) last = n.P;
            for (int i = 0; i < Things.Count; i++)
            {
                SceneThing o = Things[i];
                if (i == thing || o.Name != n.Name || o.From < n.Until - AtOnce || t < o.From || t >= o.Until) continue;
                if (!o.Way.At(o.From, out p, out r)) p = o.P;
                float d = (p - last).sqrMagnitude, way = OffWay(thing, i, p);
                if (way <= OnWay * OnWay && way < d) d = way;
                else if (d > reach * reach) continue;
                if (d >= near) continue;
                near = d;
                best = i;
            }
            return best;
        }

        private const float OnWay = 0.5f;
        private readonly Dictionary<long, float> _offWay = new Dictionary<long, float>();   // asked every frame of a replay

        // How far p, where building `other` was met, is from the way of `thing`, squared.
        private float OffWay(int thing, int other, Vector3 p)
        {
            long key = ((long)thing << 32) + other;
            float d;
            if (_offWay.TryGetValue(key, out d)) return d;
            d = float.MaxValue;
            KeyList<PathKey> keys = Things[thing].Way.Keys;
            for (int i = 0; i < keys.Count; i++)
            {
                Vector3 a = keys[i].P, along = keys[System.Math.Min(i + 1, keys.Count - 1)].P - a;
                float l = along.sqrMagnitude, f = l > 0f ? Vector3.Dot(p - a, along) / l : 0f;
                d = System.Math.Min(d, (a + along * System.Math.Max(0f, System.Math.Min(1f, f)) - p).sqrMagnitude);
            }
            _offWay[key] = d;
            return d;
        }

        /// Where something on that building that stood so at `from` is at `to`: it goes along with a raft,
        /// and with the one a load has put in its place (Stands). `onto`: the one of that name it is
        /// known to stand on by then, met yet or not; else the same. False when the building never moved.
        public bool Carry(int thing, float from, int onto, float to, float reach, ref Vector3 p, ref Turn r)
        {
            int now = Standing(onto, to, reach);
            SceneThing n = Things[thing], o = Things[now >= 0 ? now : onto];
            if (o.Name != n.Name) return false;
            if (n.Way.Keys.Count == 0 && o.Way.Keys.Count == 0) return false;
            Vector3 a, b;
            Turn q, u;
            if (!n.Way.At(from, out a, out q)) { a = n.P; q = n.R.Unit(); }
            if (!o.Way.At(to, out b, out u)) { b = o.P; u = o.R.Unit(); }
            Turn by = Turn.Of(u, q.Back());
            p = b + by.Rotate(p - a);
            r = Turn.Of(by, r).Unit();
            return true;
        }

        /// It went further than a metre: no building that only settled.
        public bool Sails(int thing)
        {
            KeyList<PathKey> keys = Things[thing].Way.Keys;
            for (int i = 1; i < keys.Count; i++) if ((keys[i].P - keys[0].P).sqrMagnitude > 1f) return true;
            return false;
        }

        /// Which building of the run stood there when something of it was recorded: the nearest of
        /// that name whose middle is within `reach` of `p`, there at t or put up just then. -1: none.
        public int ThingAt(string name, Vector3 p, float t, float reach) { return ThingAt(name, p, t, reach, false); }

        /// `finished`: the one that was made at t, not the blueprint that stood in the same place until then.
        public int ThingAt(string name, Vector3 p, float t, float reach, bool finished)
        {
            int best = -1;
            float near = reach * reach;
            for (int i = 0; i < Things.Count; i++)
            {
                SceneThing n = Things[i];
                if (name != null && n.Name != name || n.Until <= t - 0.5f || n.New && n.From > t + 3f) continue;
                if (finished && (!n.New || n.From < t - AtOnce || EndsAt(n, t))) continue;
                Vector3 at;
                Turn r;
                if (!n.Way.At(t, out at, out r)) at = n.P;
                float d = (at - p).sqrMagnitude;
                if (d >= near) continue;
                near = d;
                best = i;
            }
            return best;
        }

        // --- the lines -------------------------------------------------------------

        public static bool IsLine(string first)
        {
            return first.Length == 2 && first[0] == 'n' && "mltgpkwefvsx".IndexOf(first[1]) >= 0;
        }

        /// One line of a file; a broken one, one past the caps, or one that speaks of what is not there is skipped.
        public void Parse(string[] p)
        {
            int id;
            if (p.Length < 3 || !I(p[1], out id) || id < 0) return;
            float t;
            Vector3 v;
            Turn r;
            switch (p[0][1])
            {
                case 'm':
                    SceneMesh m;
                    if (p.Length < 7 || id != Meshes.Count || id >= MaxNames || !I(p[3], out m.Vertices) || !V(p, 4, out m.Size)) return;
                    m.Name = p[2];
                    Meshes.Add(m);
                    return;
                case 'l':
                    SceneLook l;
                    if (p.Length < 6 || id != Looks.Count || id >= MaxNames || !I(p[3], out l.Layer) || !I(p[4], out l.Shadow)) return;
                    if (l.Layer < 0 || l.Layer > 31) l.Layer = 0;
                    if (l.Shadow < 0 || l.Shadow > 3) l.Shadow = 1;
                    l.Materials = p[2].Split('+');
                    l.Receives = p[5] == "1";
                    Looks.Add(l);
                    return;
                case 't':
                    if (p.Length < 12 || id != Things.Count || id >= MaxThings || !F(p[4], out t) || !V(p, 5, out v) || !Q(p, 8, out r)) return;
                    SceneThing n = new SceneThing();
                    n.Id = id;
                    n.Name = p[2];
                    n.New = p[3] == "1";
                    n.From = t;
                    n.P = v;
                    n.R = r;
                    Things.Add(n);
                    return;
                case 'g':
                    int of;
                    if (p.Length < 7 || id != Groups.Count || id >= MaxPieces || !I(p[2], out of) || of < 0 || of >= Things.Count || !V(p, 3, out v)) return;
                    string[] all = p[6].Split('+');
                    SceneGroup g = new SceneGroup();
                    g.Thing = of;
                    g.P = v;
                    g.Far = new float[all.Length];
                    for (int i = 0; i < all.Length; i++) if (!F(all[i], out g.Far[i])) return;
                    Groups.Add(g);
                    return;
                case 'p':
                    ScenePiece c;
                    if (p.Length < 6 || id != Pieces.Count || id >= MaxPieces || !I(p[2], out c.Thing) || !I(p[3], out c.Mesh) || !I(p[4], out c.Group) || !I(p[5], out c.Level)) return;
                    if (c.Thing < 0 || c.Thing >= Things.Count || c.Mesh < 0 || c.Mesh >= Meshes.Count || c.Group >= Groups.Count) return;
                    Pieces.Add(c);
                    return;
                case 'v':
                    LevelKey d;
                    if (p.Length < 4 || id >= Groups.Count || Levels.Count >= MaxPieces || !F(p[2], out d.T) || !I(p[3], out d.Level) || d.Level < 0) return;
                    d.Group = id;
                    Levels.Add(d);
                    return;
                case 'k':
                    SceneKey k = new SceneKey();
                    if (id >= Pieces.Count || Keys.Count >= MaxKeys || p.Length < 4 || !F(p[2], out k.T) || !I(p[3], out k.Look) || k.Look >= Looks.Count) return;
                    k.Piece = id;
                    k.R = Turn.None;
                    k.S = new Vector3(1f, 1f, 1f);
                    if (k.Look < 0) k.Look = -1;
                    // The first runs had all four.
                    else if (p.Length < 12 || !V(p, 4, out k.P) || !(p[7].Length == 1 ? Three(p, 7, out k.R) : Q(p, 7, out k.R)) || !Scale(p[11], out k.S)) return;
                    if (k.Look >= 0 && p.Length > 12 && !HungState.Bones(p[12], out k.Bones)) return;
                    Keys.Add(k);
                    return;
                case 'w':
                    PathKey w;
                    if (id >= Things.Count || p.Length < 10 || !F(p[2], out w.T) || !V(p, 3, out w.P) || !Q(p, 6, out w.R)) return;
                    KeyList<PathKey> way = Things[id].Way.Keys;
                    if (way.Count > 0 && w.T < way[way.Count - 1].T) return;
                    way.Add(w);
                    return;
                case 's':
                case 'x':
                    Loose.Parse(p, Meshes.Count, Looks.Count);
                    return;
                case 'f':
                    if (id < Things.Count) Things[id].Whole = true;
                    return;
                case 'e':
                    if (id < Things.Count && F(p[2], out t)) Things[id].Until = t;
                    return;
            }
        }

        internal static bool Scale(string text, out Vector3 s)
        {
            string[] all = text.Split('+');
            s = new Vector3(1f, 1f, 1f);
            float x;
            if (all.Length == 3) return V(all, 0, out s);
            if (all.Length != 1 || !F(all[0], out x)) return false;
            s = new Vector3(x, x, x);
            return true;
        }

        internal static bool I(string s, out int v) { return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v); }

        internal static bool F(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }

        internal static bool V(string[] p, int at, out Vector3 v)
        {
            v = Vector3.zero;
            return F(p[at], out v.x) && F(p[at + 1], out v.y) && F(p[at + 2], out v.z);
        }

        /// Which of a turn's four numbers a line leaves out: the first of the largest.
        public static int Largest(Turn r)
        {
            float x = System.Math.Abs(r.X), y = System.Math.Abs(r.Y), z = System.Math.Abs(r.Z), w = System.Math.Abs(r.W);
            return x >= y && x >= z && x >= w ? 0 : y >= z && y >= w ? 1 : z >= w ? 2 : 3;
        }

        internal static bool Three(string[] p, int at, out Turn r)
        {
            r = Turn.None;
            int n;
            float a, b, c;
            if (!I(p[at], out n) || n < 0 || n > 3 || !F(p[at + 1], out a) || !F(p[at + 2], out b) || !F(p[at + 3], out c)) return false;
            float d = (float)System.Math.Sqrt(System.Math.Max(0.0, 1.0 - (double)a * a - (double)b * b - (double)c * c));
            r = (n == 0 ? new Turn(d, a, b, c) : n == 1 ? new Turn(a, d, b, c) : n == 2 ? new Turn(a, b, d, c) : new Turn(a, b, c, d)).Unit();
            return true;
        }

        private static bool Q(string[] p, int at, out Turn r)
        {
            r = Turn.None;
            float x, y, z, w;
            if (!F(p[at], out x) || !F(p[at + 1], out y) || !F(p[at + 2], out z) || !F(p[at + 3], out w)) return false;
            r = new Turn(x, y, z, w).Unit();
            return true;
        }
    }
}
