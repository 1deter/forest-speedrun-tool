using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// A dead body in a run: where each of its bones was, how it looked, how
    /// bloody it was, from its first moment until it was gone.
    public sealed class BodyTrack
    {
        public struct BloodKey
        {
            public float T;
            public Turn Damage;   // the game's _Damage1 to _Damage4, as X, Y, Z, W
        }

        public int Id;
        /// Its prefab's name ("deer_RAGDOLL", "mutant_male_Dummy").
        public string Kind = "";
        public float From;
        /// When it was gone; float.MaxValue while it was there to the run's end.
        public float Until = float.MaxValue;
        /// The bones by name (ActorSet.RendererKeys: "#k" for the k-th more of
        /// a name). The first is the body itself, placed in the world; the
        /// others are placed in their parents.
        public string[] Bones = new string[0];
        /// Per bone, its places in time order; between two it goes evenly.
        public PathKey[][] Keys = new PathKey[0][];
        public int[] Count = new int[0];
        public readonly KeyList<LookKey> Looks = new KeyList<LookKey>(4);
        public readonly KeyList<BloodKey> Blood = new KeyList<BloodKey>(4);

        /// The times of every pose, a hold's too; and which bones it moved.
        internal readonly KeyList<float> Times = new KeyList<float>(4);
        internal readonly KeyList<int[]> Moved = new KeyList<int[]>(4);
        internal float LastRead;

        public bool ShownAt(float t) { return t >= From && t < Until; }

        /// A flame the game hung on the body when it took over from a living
        /// one that burnt (T-2271): on which bone, which of the game's flame
        /// objects, where on that bone, from when until when.
        public struct Fire
        {
            public float From, Until;
            public int Bone;
            public string Prefab;
            /// It stands in the world beside the body, its place and turn are the world's (T-2287).
            public bool InWorld;
            public Vector3 P;
            public Turn R;
        }

        /// A flame coming or going, in the order it happened (what the file holds).
        public struct FireMark
        {
            public float T;
            public int Slot;
            public bool On;
        }

        /// Before a flame's name in the file: one in the world. An older version knows no such flame and shows none.
        public const string World = "@";
        public const int MaxFires = 8;
        public readonly List<Fire> Fires = new List<Fire>();
        public readonly List<FireMark> FireMarks = new List<FireMark>();

        public bool FireAt(int slot, float t)
        {
            if (slot < 0 || slot >= Fires.Count || !ShownAt(t)) return false;
            return t >= Fires[slot].From && t < Fires[slot].Until;
        }

        /// Nothing moves from this time on.
        public float StillFrom { get { return Times.Count > 0 ? Times[Times.Count - 1] : From; } }

        public bool BoneAt(int bone, float t, out Vector3 p, out Turn r)
        {
            PathKey[] keys = Keys[bone];
            int n = Count[bone];
            p = Vector3.zero;
            r = Turn.None;
            if (n == 0) return false;
            int lo = 0, hi = n;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (keys[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            PathKey a = keys[Math.Max(0, lo - 1)];
            PathKey b = keys[Math.Min(n - 1, lo)];
            float span = b.T - a.T;
            float f = span <= 0f ? 0f : Math.Max(0f, Math.Min(1f, (t - a.T) / span));
            p = a.P + (b.P - a.P) * f;
            r = Turn.Between(a.R, b.R, f);
            return true;
        }

        /// Null before the first.
        public string LookAt(float t)
        {
            string look = null;
            for (int i = 0; i < Looks.Count && Looks[i].T <= t; i++) look = Looks[i].Look;
            return look;
        }

        public Turn BloodAt(float t)
        {
            Turn v = new Turn(0f, 0f, 0f, 0f);
            for (int i = 0; i < Blood.Count && Blood[i].T <= t; i++) v = Blood[i].Damage;
            return v;
        }

        public struct LookKey
        {
            public float T;
            public string Look;
        }

        internal void SetBones(string[] bones)
        {
            Bones = bones;
            Keys = new PathKey[bones.Length][];
            Count = new int[bones.Length];
            for (int i = 0; i < bones.Length; i++) Keys[i] = new PathKey[1];
        }

        /// A pose at t with these bones moved. A bone that stayed until the
        /// pose before starts moving there, not at its own last key.
        internal void Pose(float t, int[] bones, Vector3[] p, Turn[] r)
        {
            float before = Times.Count > 0 ? Times[Times.Count - 1] : t;
            for (int i = 0; i < bones.Length; i++)
            {
                int b = bones[i];
                if (Count[b] > 0 && Keys[b][Count[b] - 1].T < before)
                {
                    PathKey hold = Keys[b][Count[b] - 1];
                    hold.T = before;
                    Put(b, hold);
                }
                PathKey k;
                k.T = t;
                k.P = p[i];
                k.R = r[i];
                Put(b, k);
            }
            Times.Add(t);
            Moved.Add(bones);
        }

        private void Put(int bone, PathKey k)
        {
            if (Count[bone] == Keys[bone].Length) Array.Resize(ref Keys[bone], Keys[bone].Length * 2);
            Keys[bone][Count[bone]++] = k;
        }

        /// The bone's value in the pose at t (one of its own keys).
        internal PathKey KeyAt(int bone, float t)
        {
            int lo = 0, hi = Count[bone];
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (Keys[bone][mid].T <= t) lo = mid + 1; else hi = mid;
            }
            return Keys[bone][Math.Max(0, lo - 1)];
        }
    }

    // ------------------------------------------------------------------
    // The bodies near the runner (T-1191; docs/decisions.md *Replays:
    // bombs, bodies, prompts and menus*): animals', cannibals', creatures'.
    // The live one's track (Data/ActorTrack) ends where its body begins.
    // A skinned hide and a cut-off limb are changes of its look. Own lines
    // in the .run, which older readers and the site skip:
    //
    //   c|<id>|<t>|<kind>                      a body from t on
    //   cn|<id>|<bone>,<bone>,...              its bones' names
    //   cb|<id>|<t>|<bone>=<qx>:<qy>:<qz>:<qw>[:<x>:<y>:<z>]|...
    //                                          the bones that moved, the place
    //                                          when it changed; none = it lay
    //                                          still until t
    //   cl|<id>|<t>|<look>                     its look, as an actor's
    //   cd|<id>|<t>|<d1>|<d2>|<d3>|<d4>        its blood
    //   ce|<id>|<t>                            it was gone
    // ------------------------------------------------------------------
    public sealed class BodySet
    {
        // Safety stops, far above what a two-hour run holds.
        public const int MaxBodies = 3000;
        public const int MaxKeys = 1000000;   // bones moved, over all bodies
        public const int MaxBones = 200;

        private const float TurnTolDot = 0.99985f;   // cos(half of 2 degrees)
        private const float PosTol = 0.02f;

        public readonly List<BodyTrack> Bodies = new List<BodyTrack>();
        private int _keys;
        private readonly List<int> _movedBones = new List<int>();

        public bool Empty { get { return Bodies.Count == 0; } }
        public int Keys { get { return _keys; } }

        // --- recording -----------------------------------------------------------

        /// A body appeared; null when the run holds no more.
        public BodyTrack Add(float t, string kind, string[] bones)
        {
            if (Bodies.Count >= MaxBodies || bones == null || bones.Length == 0) return null;
            BodyTrack b = new BodyTrack();
            b.Id = Bodies.Count;
            b.Kind = kind ?? "";
            b.From = ActorSet.KeyTime(t);
            b.LastRead = b.From;
            if (bones.Length > MaxBones) Array.Resize(ref bones, MaxBones);
            b.SetBones(bones);
            Bodies.Add(b);
            return b;
        }

        /// Where its bones are at t. True when any moved.
        public bool Read(BodyTrack b, float t, Vector3[] p, Turn[] r)
        {
            t = ActorSet.KeyTime(t);
            if (_keys >= MaxKeys || (b.Times.Count > 0 && t <= b.LastRead)) return false;
            _movedBones.Clear();
            for (int i = 0; i < b.Bones.Length; i++)
            {
                if (b.Count[i] > 0)
                {
                    PathKey k = b.Keys[i][b.Count[i] - 1];
                    if ((k.P - p[i]).sqrMagnitude <= PosTol * PosTol && Math.Abs(Turn.Dot(k.R.Unit(), r[i].Unit())) >= TurnTolDot) continue;
                }
                _movedBones.Add(i);
            }
            float before = b.LastRead;
            b.LastRead = t;
            if (_movedBones.Count == 0) return false;
            if (b.Times.Count > 0 && b.Times[b.Times.Count - 1] < before) b.Pose(before, new int[0], null, null);   // it lay still until then
            int[] bones = _movedBones.ToArray();
            Vector3[] places = new Vector3[bones.Length];
            Turn[] turns = new Turn[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                Vector3 at = p[bones[i]];
                int c = b.Count[bones[i]];
                // A place that did not move is not written again.
                places[i] = c > 0 && (b.Keys[bones[i]][c - 1].P - at).sqrMagnitude <= PosTol * PosTol ? b.Keys[bones[i]][c - 1].P
                          : new Vector3(ActorSet.Q(at.x, 1000f), ActorSet.Q(at.y, 1000f), ActorSet.Q(at.z, 1000f));
                Turn u = r[bones[i]].Unit();
                turns[i] = new Turn(ActorSet.Q(u.X, 1000f), ActorSet.Q(u.Y, 1000f), ActorSet.Q(u.Z, 1000f), ActorSet.Q(u.W, 1000f));
            }
            b.Pose(t, bones, places, turns);
            _keys += bones.Length;
            return true;
        }

        public void Look(BodyTrack b, float t, string look)
        {
            if (string.IsNullOrEmpty(look)) return;
            if (b.Looks.Count > 0 && b.Looks[b.Looks.Count - 1].Look == look) return;
            BodyTrack.LookKey k;
            k.T = ActorSet.KeyTime(t);
            k.Look = look;
            b.Looks.Add(k);
        }

        public void Blood(BodyTrack b, float t, Turn damage)
        {
            damage = new Turn(ActorSet.Q(damage.X, 100f), ActorSet.Q(damage.Y, 100f), ActorSet.Q(damage.Z, 100f), ActorSet.Q(damage.W, 100f));
            Turn was = b.Blood.Count > 0 ? b.Blood[b.Blood.Count - 1].Damage : new Turn(0f, 0f, 0f, 0f);
            if (was.X == damage.X && was.Y == damage.Y && was.Z == damage.Z && was.W == damage.W) return;
            BodyTrack.BloodKey k;
            k.T = ActorSet.KeyTime(t);
            k.Damage = damage;
            b.Blood.Add(k);
        }

        public void Gone(BodyTrack b, float t) { b.Until = ActorSet.KeyTime(t); }

        /// A flame is on the body from t (with `World` before its name: beside it, in the world); its number on this body, or -1 when it is not kept.
        public int Fire(BodyTrack b, float t, int bone, string prefab, Vector3 p, Turn r)
        {
            if (b.Fires.Count >= BodyTrack.MaxFires || bone < 0 || bone >= b.Bones.Length || string.IsNullOrEmpty(prefab)) return -1;
            BodyTrack.Fire f;
            f.From = ActorSet.KeyTime(t);
            f.Until = float.MaxValue;
            f.Bone = bone;
            f.InWorld = prefab.StartsWith(BodyTrack.World, StringComparison.Ordinal);
            f.Prefab = f.InWorld ? prefab.Substring(BodyTrack.World.Length) : prefab;
            f.P = p;
            f.R = r;
            b.Fires.Add(f);
            BodyTrack.FireMark m;
            m.T = f.From;
            m.Slot = b.Fires.Count - 1;
            m.On = true;
            b.FireMarks.Add(m);
            return m.Slot;
        }

        /// That flame went out at t.
        public void FireOut(BodyTrack b, float t, int slot)
        {
            if (slot < 0 || slot >= b.Fires.Count || b.Fires[slot].Until < float.MaxValue) return;
            BodyTrack.Fire f = b.Fires[slot];
            f.Until = Math.Max(f.From, ActorSet.KeyTime(t));
            b.Fires[slot] = f;
            BodyTrack.FireMark m;
            m.T = f.Until;
            m.Slot = slot;
            m.On = false;
            b.FireMarks.Add(m);
        }

        // --- playing back --------------------------------------------------------------

        /// The most bodies of a kind there at one time.
        public int Most(string kind)
        {
            int most = 0;
            for (int i = 0; i < Bodies.Count; i++)
            {
                if (Bodies[i].Kind != kind) continue;
                int on = 0;
                for (int k = 0; k < Bodies.Count; k++) if (Bodies[k].Kind == kind && Bodies[k].ShownAt(Bodies[i].From)) on++;
                most = Math.Max(most, on);
            }
            return most;
        }

        // --- the lines -----------------------------------------------------------------

        public static bool IsLine(string first)
        {
            switch (first) { case "c": case "cn": case "cb": case "cl": case "cd": case "cf": case "ce": return true; }
            return false;
        }

        /// One line of a file; a broken one, or one past the caps, is skipped.
        public void Parse(string[] p)
        {
            int id;
            float t = 0f;
            if (p.Length < 3 || !I(p[1], out id) || id < 0) return;
            if (p[0] != "cn" && !N(p[2], out t)) return;
            if (p[0] == "c")
            {
                if (p.Length < 4 || id != Bodies.Count || id >= MaxBodies) return;
                BodyTrack n = new BodyTrack();
                n.Id = id;
                n.From = t;
                n.Kind = p[3];
                Bodies.Add(n);
                return;
            }
            if (id >= Bodies.Count) return;
            BodyTrack b = Bodies[id];
            switch (p[0])
            {
                case "cn":
                    string[] bones = p[2].Split(',');
                    if (b.Bones.Length == 0 && bones.Length <= MaxBones) b.SetBones(bones);
                    return;
                case "ce":
                    b.Until = t;
                    return;
                case "cl":
                    if (p.Length > 3) Look(b, t, p[3]);
                    return;
                case "cd":
                    float x, y, z, w;
                    if (p.Length > 6 && N(p[3], out x) && N(p[4], out y) && N(p[5], out z) && N(p[6], out w)) Blood(b, t, new Turn(x, y, z, w));
                    return;
                case "cf":
                    // cf|id|t|n|bone|flame|x|y|z|rx|ry|rz|rw = flame n comes (@flame: in the world); cf|id|t|n = it goes.
                    int slot, bone;
                    if (p.Length < 4 || !I(p[3], out slot)) return;
                    if (p.Length < 13) { FireOut(b, t, slot); return; }
                    float fx, fy, fz, qx, qy, qz, qw;
                    if (slot == b.Fires.Count && I(p[4], out bone) && N(p[6], out fx) && N(p[7], out fy) && N(p[8], out fz)
                        && N(p[9], out qx) && N(p[10], out qy) && N(p[11], out qz) && N(p[12], out qw))
                        Fire(b, t, bone, p[5], new Vector3(fx, fy, fz), new Turn(qx, qy, qz, qw));
                    return;
                case "cb":
                    ParsePose(b, t, p);
                    return;
            }
        }

        private void ParsePose(BodyTrack b, float t, string[] p)
        {
            if (_keys >= MaxKeys || (b.Times.Count > 0 && t < b.Times[b.Times.Count - 1])) return;
            List<int> bones = new List<int>();
            List<Vector3> places = new List<Vector3>();
            List<Turn> turns = new List<Turn>();
            for (int i = 3; i < p.Length; i++)
            {
                int eq = p[i].IndexOf('='), bone;
                if (eq <= 0 || !I(p[i].Substring(0, eq), out bone) || bone < 0 || bone >= b.Bones.Length || bones.Contains(bone)) continue;
                string[] v = p[i].Substring(eq + 1).Split(':');
                float x, y, z, w, px, py, pz;
                if (v.Length < 4 || !N(v[0], out x) || !N(v[1], out y) || !N(v[2], out z) || !N(v[3], out w)) continue;
                Vector3 at = b.Count[bone] > 0 ? b.Keys[bone][b.Count[bone] - 1].P : Vector3.zero;
                if (v.Length >= 7 && N(v[4], out px) && N(v[5], out py) && N(v[6], out pz)) at = new Vector3(px, py, pz);
                bones.Add(bone);
                places.Add(at);
                turns.Add(new Turn(x, y, z, w));
            }
            b.Pose(t, bones.ToArray(), places.ToArray(), turns.ToArray());
            _keys += bones.Count;
        }

        private static bool I(string s, out int v)
        {
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
        }

        private static bool N(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }
    }
}
