using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// One of the game's icons over a place in the world, as long as the runner had it
    /// and it looked the same: the white house over a building, a blueprint's hammer.
    public sealed class SignTrack
    {
        public int Look;           // SignSet.Looks
        public float From;
        /// When it went; float.MaxValue while it was there to the run's end.
        public float Until = float.MaxValue;
        public Vector3 P;
        /// Its places after the first (icons near each other become one, sliding there); null = it stayed.
        public KeyList<PathKey> Way;
        internal float LastRead;

        public bool ShownAt(float t) { return t >= From && t < Until; }

        public Vector3 At(float t)
        {
            float t0 = From;
            Vector3 p0 = P;
            for (int i = 0; Way != null && i < Way.Count; i++)
            {
                PathKey k = Way[i];
                if (t < k.T) return k.T <= t0 ? k.P : p0 + (k.P - p0) * Math.Max(0f, (t - t0) / (k.T - t0));
                t0 = k.T;
                p0 = k.P;
            }
            return p0;
        }
    }

    /// One picture of an icon: which, its box from the icon's place (left, bottom,
    /// width, height in screen heights) and its colour as the game sets it.
    public struct SignPiece
    {
        public string Texture;
        public float X, Y, W, H;
        public uint Color;         // rrggbbaa
    }

    // ------------------------------------------------------------------
    // The game's icons over places in the world that a run's runner saw (T-1551;
    // docs/decisions.md *Replays: bombs, bodies, prompts and menus*). Own lines in the .run,
    // which older readers and the site skip:
    //
    //   mv|1                          the run recorded them, whether it saw any or not
    //   ml|<n>|<piece>;<piece>        a look, n from 0; a piece: <texture>,<x>,<y>,<w>,<h>,<rrggbbaa>
    //   mk|<n>|<t>|<look>|<x>|<y>|<z> an icon came
    //   mp|<n>|<t>|<x>|<y>|<z>        it is there at t
    //   me|<n>|<t>                    it went
    //
    // Another colour or size is an icon that went and one that came.
    // ------------------------------------------------------------------
    public sealed class SignSet
    {
        // Safety stops, far above two hours of play.
        public const int MaxSigns = 20000;
        public const int MaxWay = 100000;
        public const int MaxLooks = 500;

        public readonly KeyList<SignTrack> Signs = new KeyList<SignTrack>(4);
        public readonly List<SignPiece[]> Looks = new List<SignPiece[]>();
        internal readonly List<string> LookLines = new List<string>();
        private int _way;

        public int WayCount { get { return _way; } }

        /// Where a picture drawn at `view` (0 to 1 across and up, metres ahead) stands before a camera
        /// that looks along +z, from its projection (m00, m02, m11, m12): the reverse of
        /// WorldToViewportPoint with no matrix turned round, which far away costs decimetres.
        public static Vector3 Before(Vector3 view, float m00, float m02, float m11, float m12)
        {
            return new Vector3((view.x * 2f - 1f + m02) * view.z / m00, (view.y * 2f - 1f + m12) * view.z / m11, view.z);
        }

        // --- recording -----------------------------------------------------------

        /// The number of a look; the same one has the same number. -1 when the run holds no more.
        public int Look(SignPiece[] pieces)
        {
            string line = Line(pieces);
            int n = LookLines.IndexOf(line);
            if (n >= 0 || Looks.Count >= MaxLooks) return n;
            SignPiece[] kept = Read(line);   // as the file will say it
            if (kept == null) return -1;
            Looks.Add(kept);
            LookLines.Add(line);
            return Looks.Count - 1;
        }

        /// An icon came at t; null when the run holds no more.
        public SignTrack Add(float t, int look, Vector3 p)
        {
            if (Signs.Count >= MaxSigns || look < 0 || look >= Looks.Count) return null;
            SignTrack s = new SignTrack();
            s.Look = look;
            s.From = s.LastRead = ActorSet.KeyTime(t);
            s.P = Cm(p);
            Signs.Add(s);
            return s;
        }

        /// It is at p now, seen from `far` metres: a step no pixel shows is none.
        public void Move(SignTrack s, float t, Vector3 p, float far)
        {
            t = ActorSet.KeyTime(t);
            float since = s.Way != null ? s.Way[s.Way.Count - 1].T : s.From, before = s.LastRead;
            Vector3 last = s.Way != null ? s.Way[s.Way.Count - 1].P : s.P;
            s.LastRead = t;
            float step = Math.Max(0.03f, far * 0.002f);
            if (t <= since || _way >= MaxWay || (p - last).sqrMagnitude < step * step) return;
            if (before > since && before < t) Key(s, before, last);   // it stayed until then
            Key(s, t, Cm(p));
        }

        private void Key(SignTrack s, float t, Vector3 p)
        {
            if (s.Way == null) s.Way = new KeyList<PathKey>(4);
            PathKey k;
            k.T = t;
            k.P = p;
            k.R = Turn.None;
            s.Way.Add(k);
            _way++;
        }

        public void Gone(SignTrack s, float t) { s.Until = Math.Max(s.From, ActorSet.KeyTime(t)); }

        private static Vector3 Cm(Vector3 p)
        {
            return new Vector3(ActorSet.Q(p.x, 100f), ActorSet.Q(p.y, 100f), ActorSet.Q(p.z, 100f));
        }

        // --- playing back ------------------------------------------------------------

        /// The icons up at t, into `into`; how many.
        public int ShownAt(float t, int[] into)
        {
            int n = 0;
            for (int i = 0; i < Signs.Count && n < into.Length && Signs[i].From <= t; i++)
                if (t < Signs[i].Until) into[n++] = i;
            return n;
        }

        // --- the lines -----------------------------------------------------------------

        public static bool IsLine(string first)
        {
            return first == "mk" || first == "mp" || first == "me" || first == "ml" || first == "mv";
        }

        private static string Line(SignPiece[] pieces)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < pieces.Length; i++)
            {
                SignPiece p = pieces[i];
                if (i > 0) sb.Append(';');
                sb.Append(AttemptFormat.Clean(p.Texture ?? "").Replace(',', '_').Replace(';', '_'));
                sb.Append(',').Append(F(p.X)).Append(',').Append(F(p.Y)).Append(',').Append(F(p.W)).Append(',').Append(F(p.H));
                sb.Append(',').Append(p.Color.ToString("x8", CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        private static string F(float v) { return v.ToString("F5", CultureInfo.InvariantCulture); }

        // Null when it is broken.
        private static SignPiece[] Read(string line)
        {
            string[] each = line.Split(';');
            SignPiece[] pieces = new SignPiece[each.Length];
            for (int i = 0; i < each.Length; i++)
            {
                string[] p = each[i].Split(',');
                SignPiece s = new SignPiece();
                if (p.Length != 6 || p[0].Length == 0 || !N(p[1], out s.X) || !N(p[2], out s.Y) || !N(p[3], out s.W) || !N(p[4], out s.H) ||
                    !uint.TryParse(p[5], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out s.Color)) return null;
                s.Texture = p[0];
                pieces[i] = s;
            }
            return pieces;
        }

        /// One line of a file; a broken one, or one past the caps, is skipped
        /// (the lines of an icon that was skipped name one that is not there).
        public void Parse(string[] p)
        {
            int n, look;
            float t;
            Vector3 v;
            if (p[0] == "mv" || p.Length < 3 || !I(p[1], out n) || n < 0) return;
            if (p[0] == "ml")
            {
                SignPiece[] pieces = n == Looks.Count && n < MaxLooks ? Read(p[2]) : null;
                if (pieces == null) return;
                Looks.Add(pieces);
                LookLines.Add(p[2]);
                return;
            }
            if (!N(p[2], out t)) return;
            if (p[0] == "mk")
            {
                if (p.Length < 7 || n != Signs.Count || n >= MaxSigns || !I(p[3], out look) || look < 0 || look >= Looks.Count || !V(p, 4, out v) ||
                    (n > 0 && t < Signs[n - 1].From)) return;
                SignTrack s = new SignTrack();
                s.Look = look;
                s.From = t;
                s.P = v;
                Signs.Add(s);
                return;
            }
            if (n >= Signs.Count || t < Signs[n].From) return;
            SignTrack to = Signs[n];
            if (p[0] == "me") { to.Until = t; return; }
            if (p[0] != "mp" || p.Length < 6 || _way >= MaxWay || !V(p, 3, out v)) return;
            if (to.Way == null || t >= to.Way[to.Way.Count - 1].T) Key(to, t, v);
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
