using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// A part of the inventory screen (one renderer): what it is made of,
    /// in which materials it was drawn when, and how it moved.
    public sealed class BagPart
    {
        public struct Look
        {
            public float T;
            /// The names of its materials by number, "3" or "3,4"; "" = not drawn.
            public string Mats;
        }

        public struct Pose
        {
            public float T;
            public Vector3 P;
            public Turn R;
            public Vector3 S;
        }

        public int Id;
        /// Where it hangs in the game's own inventory (BagTrack.PathHash);
        /// 0 = made while playing: a second stick, a feather on a club.
        public uint Path;
        /// Its mesh's name and corner count: what a made one is built from.
        public string Mesh = "";
        public readonly List<Look> Looks = new List<Look>();
        /// From the inventory's root. None = it stayed where it belongs.
        public readonly List<Pose> Poses = new List<Pose>();

        /// "" = not drawn at t.
        public string MatsAt(float t)
        {
            int lo = 0, hi = Looks.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (Looks[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            return lo == 0 ? "" : Looks[lo - 1].Mats;
        }

        /// Where it was at t; false before its first place. Between two
        /// places close in time it goes evenly, after a longer rest it was
        /// where it was last.
        public bool PoseAt(float t, out Pose at)
        {
            int lo = 0, hi = Poses.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (Poses[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            at = new Pose();
            if (lo == 0) return false;
            at = Poses[lo - 1];
            if (lo >= Poses.Count) return true;
            Pose b = Poses[lo];
            float span = b.T - at.T;
            if (span <= 0f || span > BagTrack.EvenSeconds) return true;
            float f = (t - at.T) / span;
            at.P = at.P + (b.P - at.P) * f;
            at.R = Turn.Between(at.R, b.R, f);
            at.S = at.S + (b.S - at.S) * f;
            return true;
        }
    }

    // ------------------------------------------------------------------
    // The game's own inventory screen as a run's runner saw it (T-1277;
    // tasks/notes/T-1194-real-menus.md): what was DRAWN, not why. Each part
    // that was drawn at some time, in which materials (the one under the
    // cursor, meat gone off, a new item's shine are all materials) and where
    // the ones went that moved or were made on the mat. When it was open is
    // the `m` lines' (Data/MenuTrack). Own lines in the .run, which older
    // readers and the site skip:
    //
    //   gm|<n>|<name>                                a material's name, n from 0
    //   gn|<id>|<path>|<mesh>                        a part, id from 0
    //   g|<t>|<id>|<materials>                       drawn in these from t on, nothing = not drawn
    //   gp|<t>|<id>|x|y|z|qx|qy|qz|qw|sx|sy|sz       it is there
    // ------------------------------------------------------------------
    public sealed class BagTrack
    {
        // Safety stops, far above two hours of play.
        public const int MaxParts = 30000;
        public const int MaxNames = 5000;
        public const int MaxChanges = 400000;
        /// Two places further apart in time than this have a rest between them.
        public const float EvenSeconds = 0.3f;

        public readonly List<string> Names = new List<string>();
        public readonly List<BagPart> Parts = new List<BagPart>();
        private readonly Dictionary<string, int> _named = new Dictionary<string, int>();
        private int _changes;

        public bool Empty { get { return Parts.Count == 0; } }
        public int Count { get { return _changes; } }

        // --- recording -----------------------------------------------------------

        /// The number of a material's name; -1 when the run holds no more.
        public int Name(string material)
        {
            string name = AttemptFormat.Clean(material ?? "");
            int n;
            if (_named.TryGetValue(name, out n)) return n;
            if (Names.Count >= MaxNames) return -1;
            n = Names.Count;
            Names.Add(name);
            _named[name] = n;
            return n;
        }

        /// A part that is drawn for the first time; null when the run holds no more.
        public BagPart Add(uint path, string mesh)
        {
            if (Parts.Count >= MaxParts) return null;
            BagPart p = new BagPart();
            p.Id = Parts.Count;
            p.Path = path;
            p.Mesh = AttemptFormat.Clean(mesh ?? "");
            Parts.Add(p);
            return p;
        }

        /// It is drawn in these from t on. Nothing is kept when it was already.
        public void Look(float t, BagPart p, string mats)
        {
            string was = p.Looks.Count > 0 ? p.Looks[p.Looks.Count - 1].Mats : "";
            if (was == mats) return;
            AddLook(ActorSet.KeyTime(t), p, mats);
        }

        private void AddLook(float t, BagPart p, string mats)
        {
            if (_changes >= MaxChanges) return;
            BagPart.Look l;
            l.T = t;
            l.Mats = mats;
            p.Looks.Add(l);
            _changes++;
        }

        /// It is there now. `was`: when it was last seen where it lay before;
        /// after a rest that place is kept once more, so it does not creep.
        public void Place(float t, float was, BagPart p, Vector3 at, Turn r, Vector3 scale)
        {
            r = r.Unit();
            t = ActorSet.KeyTime(t);
            was = ActorSet.KeyTime(was);
            int n = p.Poses.Count;
            if (n > 0)
            {
                BagPart.Pose last = p.Poses[n - 1];
                if ((last.P - at).sqrMagnitude < 0.0005f * 0.0005f && Math.Abs(Turn.Dot(last.R, r)) > 0.99999f && (last.S - scale).sqrMagnitude < 1e-6f) return;
                if (t <= last.T) return;
                if (was > last.T && was < t && t - last.T > 0.02f)
                {
                    last.T = was;
                    AddPose(p, last);
                }
            }
            BagPart.Pose k;
            k.T = t;
            k.P = at;
            k.R = r;
            k.S = scale;
            AddPose(p, k);
        }

        private void AddPose(BagPart p, BagPart.Pose k)
        {
            if (_changes >= MaxChanges) return;
            p.Poses.Add(k);
            _changes++;
        }

        // --- the names of things -----------------------------------------------------

        /// Where a part hangs, as a number: the names from the inventory's
        /// root down, each with how many of its name came before it among
        /// its siblings. Never 0.
        public static uint PathHash(string path)
        {
            uint h = 2166136261u;
            for (int i = 0; i < path.Length; i++) h = unchecked((h ^ path[i]) * 16777619u);
            return h == 0 ? 1u : h;
        }

        /// The numbers in a look's text; -1 for one that is broken.
        public static int[] Mats(string mats)
        {
            string[] s = mats.Split(',');
            int[] n = new int[s.Length];
            for (int i = 0; i < s.Length; i++)
                if (!int.TryParse(s[i], NumberStyles.None, CultureInfo.InvariantCulture, out n[i])) n[i] = -1;
            return n;
        }

        // --- the lines -----------------------------------------------------------------

        public static bool IsLine(string first) { return first == "g" || first == "gn" || first == "gm" || first == "gp"; }

        public void Write(StringBuilder sb, char nl)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            for (int i = 0; i < Names.Count; i++) sb.Append("gm|").Append(i.ToString(inv)).Append('|').Append(Names[i]).Append(nl);
            for (int i = 0; i < Parts.Count; i++)
            {
                BagPart p = Parts[i];
                string id = p.Id.ToString(inv);
                sb.Append("gn|").Append(id).Append('|').Append(p.Path.ToString("x", inv)).Append('|').Append(p.Mesh).Append(nl);
                for (int k = 0; k < p.Looks.Count; k++)
                    sb.Append("g|").Append(F(p.Looks[k].T)).Append('|').Append(id).Append('|').Append(p.Looks[k].Mats).Append(nl);
                for (int k = 0; k < p.Poses.Count; k++)
                {
                    BagPart.Pose q = p.Poses[k];
                    sb.Append("gp|").Append(F(q.T)).Append('|').Append(id);
                    V(sb, q.P);
                    sb.Append('|').Append(F(q.R.X)).Append('|').Append(F(q.R.Y)).Append('|').Append(F(q.R.Z)).Append('|').Append(F(q.R.W));
                    V(sb, q.S);
                    sb.Append(nl);
                }
            }
        }

        /// One line of a file; a broken one, or one out of its order, is skipped.
        public void Parse(string[] p)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            int id;
            float t;
            if (p[0] == "gm")
            {
                if (p.Length < 3 || !int.TryParse(p[1], NumberStyles.None, inv, out id) || id != Names.Count || id >= MaxNames) return;
                Names.Add(p[2]);
                _named[p[2]] = id;
                return;
            }
            if (p[0] == "gn")
            {
                uint path;
                if (p.Length < 4 || !int.TryParse(p[1], NumberStyles.None, inv, out id) || id != Parts.Count) return;
                if (!uint.TryParse(p[2], NumberStyles.AllowHexSpecifier, inv, out path)) return;
                Add(path, p[3]);
                return;
            }
            if (p.Length < 4 || !N(p[1], out t) || !int.TryParse(p[2], NumberStyles.None, inv, out id) || id >= Parts.Count) return;
            BagPart part = Parts[id];
            if (p[0] == "g")
            {
                if (part.Looks.Count > 0 && t < part.Looks[part.Looks.Count - 1].T) return;
                AddLook(t, part, p[3]);
                return;
            }
            BagPart.Pose k;
            float x, y, z, w;
            if (p[0] != "gp" || p.Length < 13 || !V(p, 3, out k.P) || !V(p, 10, out k.S)) return;
            if (!N(p[6], out x) || !N(p[7], out y) || !N(p[8], out z) || !N(p[9], out w)) return;
            if (part.Poses.Count > 0 && t < part.Poses[part.Poses.Count - 1].T) return;
            k.T = t;
            k.R = new Turn(x, y, z, w).Unit();
            AddPose(part, k);
        }

        private static string F(float v) { return ActorSet.Q(v, 1000f).ToString("0.###", CultureInfo.InvariantCulture); }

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
