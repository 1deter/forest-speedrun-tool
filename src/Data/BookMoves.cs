using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// Where one object of the open book is, against the one it hangs on.
    public struct BookPose
    {
        public Vector3 P, S;
        public Turn R;

        public bool Same(BookPose o)
        {
            return P.x == o.P.x && P.y == o.P.y && P.z == o.P.z && S.x == o.S.x && S.y == o.S.y && S.z == o.S.z &&
                   R.X == o.R.X && R.Y == o.R.Y && R.Z == o.R.Z && R.W == o.R.W;
        }
    }

    /// A colour the game gives a part and one for its outline, as the shader has them; one all zero = none, it keeps its material's own.
    public struct BookTint
    {
        public float R, G, B, A, LineR, LineG, LineB, LineA;

        public bool Fill { get { return R != 0f || G != 0f || B != 0f || A != 0f; } }
        public bool Outline { get { return LineR != 0f || LineG != 0f || LineB != 0f || LineA != 0f; } }
        public bool Any { get { return Fill || Outline; } }
        public bool Same(BookTint o)
        {
            return R == o.R && G == o.G && B == o.B && A == o.A && LineR == o.LineR && LineG == o.LineG && LineB == o.LineB && LineA == o.LineA;
        }
    }

    // ------------------------------------------------------------------
    // What moves in the open book of a run, and what lights up in it (T-2256):
    // its top tabs rise under the cursor. The values of three kinds of MenuTrack:
    //
    //   l  <objects>:<n>=<px>,<py>,<pz>,<qx>,<qy>,<qz>,<qw>,<sx>,<sy>,<sz>;<n>=...
    //      objects of the book, by their number in hierarchy order, that
    //      moved; <objects> is how many the book has
    //   i  <objects>:<n>=<name>   the material one is drawn with from now on
    //   t  <objects>:<n>=<r>,<g>,<b>,<a>   the colour the game gives it in place of the
    //      material's own, as the shader has it (T-2258: a link under the
    //      cursor); nothing after the = : the material's own again. Four more
    //      numbers: its outline's too (T-2259: a plan)
    //
    // One that starts to move is written with its last place at rest too, so
    // that between two values close in time it goes evenly. Before its first
    // value it is as that one says: what never changed need not be written.
    // ------------------------------------------------------------------
    public sealed class BookMoves
    {
        public const float Gap = 0.15f;

        private sealed class Way
        {
            public readonly KeyList<float> T = new KeyList<float>(4);
            public readonly KeyList<BookPose> At = new KeyList<BookPose>(4);
        }

        private sealed class Looks
        {
            public readonly KeyList<float> T = new KeyList<float>(4);
            public readonly KeyList<string> Name = new KeyList<string>(4);
        }

        private sealed class Tints
        {
            public readonly KeyList<float> T = new KeyList<float>(4);
            public readonly KeyList<BookTint> Colour = new KeyList<BookTint>(4);
        }

        private readonly List<int> _movers = new List<int>(), _lit = new List<int>(), _tinted = new List<int>();
        private readonly List<Way> _ways = new List<Way>();
        private readonly List<Looks> _looks = new List<Looks>();
        private readonly List<Tints> _tints = new List<Tints>();

        /// How many objects the run's book has; 0 = none was recorded, -1 = not always the same.
        public int Objects { get; private set; }
        /// Those that have a place, and those that have a material, by number.
        public IList<int> Movers { get { return _movers; } }
        public IList<int> Lit { get { return _lit; } }
        /// Those the game coloured.
        public IList<int> Tinted { get { return _tinted; } }

        public BookMoves(MenuTrack set)
        {
            Dictionary<int, int> at = new Dictionary<int, int>();
            KeyList<MenuTrack.Change> c = set.Of(MenuTrack.Lies);
            for (int i = 0; i < c.Count; i++)
            {
                string[] each = Body(c[i].Value).Split(';');
                for (int k = 0; k < each.Length; k++)
                {
                    int n;
                    BookPose p;
                    if (!ReadPose(each[k], out n, out p)) continue;
                    int w;
                    if (!at.TryGetValue(n, out w))
                    {
                        at[n] = w = _ways.Count;
                        _movers.Add(n);
                        _ways.Add(new Way());
                    }
                    _ways[w].T.Add(c[i].T);
                    _ways[w].At.Add(p);
                }
            }
            at.Clear();
            c = set.Of(MenuTrack.Ink);
            for (int i = 0; i < c.Count; i++)
            {
                string v = Body(c[i].Value);
                int eq = v.IndexOf('='), n;
                if (eq <= 0 || !int.TryParse(v.Substring(0, eq), NumberStyles.None, CultureInfo.InvariantCulture, out n)) continue;
                int w;
                if (!at.TryGetValue(n, out w))
                {
                    at[n] = w = _looks.Count;
                    _lit.Add(n);
                    _looks.Add(new Looks());
                }
                _looks[w].T.Add(c[i].T);
                _looks[w].Name.Add(v.Substring(eq + 1));
            }
            at.Clear();
            c = set.Of(MenuTrack.Tint);
            for (int i = 0; i < c.Count; i++)
            {
                int n;
                BookTint colour;
                if (!ReadTint(Body(c[i].Value), out n, out colour)) continue;
                int w;
                if (!at.TryGetValue(n, out w))
                {
                    at[n] = w = _tints.Count;
                    _tinted.Add(n);
                    _tints.Add(new Tints());
                }
                _tints[w].T.Add(c[i].T);
                _tints[w].Colour.Add(colour);
            }
        }

        // The value without its count, which is noted.
        private string Body(string value)
        {
            int colon = value.IndexOf(':'), n;
            if (colon <= 0 || !int.TryParse(value.Substring(0, colon), NumberStyles.None, CultureInfo.InvariantCulture, out n) || n < 1) return "";
            Objects = Objects == 0 || Objects == n ? n : -1;
            return value.Substring(colon + 1);
        }

        /// Where the one Movers[i] names was at t.
        public BookPose PoseAt(int i, float t)
        {
            Way w = _ways[i];
            int at = Last(w.T, t);
            if (at < 0) return w.At[0];
            BookPose p = w.At[at];
            if (at + 1 >= w.T.Count) return p;
            float span = w.T[at + 1] - w.T[at];
            if (span <= 0f || span > Gap) return p;
            BookPose n = w.At[at + 1];
            float f = (t - w.T[at]) / span;
            p.P += (n.P - p.P) * f;
            p.S += (n.S - p.S) * f;
            p.R = Turn.Between(p.R, n.R, f).Unit();
            return p;
        }

        /// The material of the one Lit[i] names at t.
        public string InkAt(int i, float t)
        {
            Looks w = _looks[i];
            return w.Name[Math.Max(0, Last(w.T, t))];
        }

        /// The colour the one Tinted[i] names had at t; none before the first.
        public BookTint TintAt(int i, float t)
        {
            Tints w = _tints[i];
            int at = Last(w.T, t);
            return at < 0 ? new BookTint() : w.Colour[at];
        }

        /// Every material's name in it, each once.
        public List<string> Inks()
        {
            List<string> all = new List<string>();
            for (int i = 0; i < _looks.Count; i++)
                for (int k = 0; k < _looks[i].Name.Count; k++) if (!all.Contains(_looks[i].Name[k])) all.Add(_looks[i].Name[k]);
            return all;
        }

        private static int Last(KeyList<float> times, float t)
        {
            int lo = 0, hi = times.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (times[mid] <= t) lo = mid + 1; else hi = mid;
            }
            return lo - 1;
        }

        // --- the values ------------------------------------------------------------------

        public static string InkText(int objects, int n, string name)
        {
            return I(objects) + ":" + I(n) + "=" + name;
        }

        public static string TintText(int objects, int n, BookTint c)
        {
            return I(objects) + ":" + I(n) + "=" + (c.Any ? N(c.R) + "," + N(c.G) + "," + N(c.B) + "," + N(c.A) + (c.Outline ? "," + N(c.LineR) + "," + N(c.LineG) + "," + N(c.LineB) + "," + N(c.LineA) : "") : "");
        }

        private static bool ReadTint(string s, out int n, out BookTint c)
        {
            n = 0;
            c = new BookTint();
            int eq = s.IndexOf('=');
            if (eq <= 0 || !int.TryParse(s.Substring(0, eq), NumberStyles.None, CultureInfo.InvariantCulture, out n)) return false;
            if (eq == s.Length - 1) return true;
            string[] f = s.Substring(eq + 1).Split(',');
            return (f.Length == 4 || f.Length == 8) && UiState.N(f[0], out c.R) && UiState.N(f[1], out c.G) && UiState.N(f[2], out c.B) && UiState.N(f[3], out c.A) &&
                   (f.Length == 4 || (UiState.N(f[4], out c.LineR) && UiState.N(f[5], out c.LineG) && UiState.N(f[6], out c.LineB) && UiState.N(f[7], out c.LineA)));
        }

        /// Starts a value of places, or goes on with one.
        public static void AddPose(StringBuilder to, int objects, int n, BookPose p)
        {
            to.Append(to.Length == 0 ? I(objects) + ":" : ";").Append(I(n)).Append('=');
            to.Append(N(p.P.x)).Append(',').Append(N(p.P.y)).Append(',').Append(N(p.P.z)).Append(',');
            to.Append(N(p.R.X)).Append(',').Append(N(p.R.Y)).Append(',').Append(N(p.R.Z)).Append(',').Append(N(p.R.W)).Append(',');
            to.Append(N(p.S.x)).Append(',').Append(N(p.S.y)).Append(',').Append(N(p.S.z));
        }

        public static bool ReadPose(string s, out int n, out BookPose p)
        {
            n = 0;
            p = new BookPose();
            int eq = s.IndexOf('=');
            if (eq <= 0 || !int.TryParse(s.Substring(0, eq), NumberStyles.None, CultureInfo.InvariantCulture, out n)) return false;
            string[] f = s.Substring(eq + 1).Split(',');
            if (f.Length != 10) return false;
            float[] v = new float[10];
            for (int i = 0; i < 10; i++) if (!UiState.N(f[i], out v[i])) return false;
            p.P = new Vector3(v[0], v[1], v[2]);
            p.R = new Turn(v[3], v[4], v[5], v[6]).Unit();
            p.S = new Vector3(v[7], v[8], v[9]);
            return true;
        }

        private static string I(int v) { return v.ToString(CultureInfo.InvariantCulture); }
        // Five digits that count, whatever the scale of what it hangs on.
        private static string N(float v) { return v == 0f ? "0" : v.ToString("G5", CultureInfo.InvariantCulture); }
    }
}
