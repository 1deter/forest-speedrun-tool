using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What the runner had open during a run (T-1193 the survival book,
    // T-1194 the inventory; docs/decisions.md *Replays: bombs, bodies,
    // prompts and menus*): a value for each of a few things, written when
    // it changes. Own lines in the .run, which older readers and the site
    // skip:
    //
    //   m|<t>|<what>|<value>
    //
    //   v  the game's view: Inventory, Book, Pause ...; nothing = the world
    //   s  the storage open instead of the crafting mat (its script's name)
    //   h  the item under the cursor: its id, "m" before it on the mat
    //   c  on the mat: <item>:<amount>,<item>:<amount>, by item
    //   r  1 while the mat's recipe can be made
    //   b  the book as it is read: <parts>:<hex>, a bit for each of its
    //      renderers in hierarchy order, on when it is drawn
    //   o  the open book from the runner's eyes: x,y,z,qx,qy,qz,qw
    //   x  a text in the book: <its number>=<text>, its line breaks as \n
    //   p  the cursor: x,y from the middle of the screen, up and right, in
    //      screen heights; between two of them it goes evenly; "" = none
    //   k  the mouse buttons held: 1 left, 2 right, 3 both
    //   a  the book in the hand while it opens and closes, its animation:
    //      <state>,<time>, and in a crossfade ,<next>,<its time>,<progress>;
    //      nothing = it is not drawn
    //   g  the page that one shows: its material's name
    //   l  where parts of the open book are that move, i what they are drawn
    //      with, t in which colour (Data/BookMoves)
    //
    // s, h, c and r count only while the view is Inventory, b and o only
    // while it is Book.
    // ------------------------------------------------------------------
    public sealed class MenuTrack
    {
        public struct Change
        {
            public float T;
            public string Value;
        }

        public const char View = 'v', Storage = 's', Hover = 'h', Mat = 'c', Recipe = 'r', Book = 'b', Place = 'o', Words = 'x', Cursor = 'p', Buttons = 'k', Hand = 'a', HandPage = 'g', Lies = 'l', Ink = 'i', Tint = 't';
        private const string Known = "vshcrboxpkaglit";
        // A safety stop, far above two hours of play.
        public const int MaxChanges = 200000;

        private readonly KeyList<Change>[] _of = new KeyList<Change>[Known.Length];
        private readonly KeyList<int> _order = new KeyList<int>(4);   // the channel of each change, as they came

        public MenuTrack()
        {
            for (int i = 0; i < _of.Length; i++) _of[i] = new KeyList<Change>(4);
        }

        public bool Empty { get { return _order.Count == 0; } }
        public int Count { get { return _order.Count; } }

        public KeyList<Change> Of(char what)
        {
            int at = Known.IndexOf(what);
            return at >= 0 ? _of[at] : null;
        }

        // --- recording -----------------------------------------------------------

        /// It is `value` from t on. Nothing is kept when it was that already
        /// ("" before the first).
        public void Set(float t, char what, string value)
        {
            KeyList<Change> c = Of(what);
            value = value ?? "";
            if (c == null || (c.Count > 0 ? c[c.Count - 1].Value : "") == value) return;
            Add(ActorSet.KeyTime(t), what, value);
        }

        private void Add(float t, char what, string value)
        {
            // Full: what is open still closes (T-1365), nothing opens any more.
            if (_order.Count >= MaxChanges)
            {
                KeyList<Change> c = Of(what);
                if (value.Length > 0 || c.Count == 0 || c[c.Count - 1].Value.Length == 0) return;
            }
            Change n;
            n.T = t;
            n.Value = value;
            Of(what).Add(n);
            _order.Add(Known.IndexOf(what));
        }

        // --- playing back ------------------------------------------------------------

        /// The number of the change that counts at t in Of(what); -1 before the first.
        public int At(char what, float t)
        {
            KeyList<Change> c = Of(what);
            int lo = 0, hi = c.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (c[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            return lo - 1;
        }

        /// How many of the seconds between two times the game's view was `view`.
        public float TimeIn(string view, float from, float to)
        {
            KeyList<Change> c = Of(View);
            float sum = 0f;
            for (int i = 0; i < c.Count && c[i].T < to; i++)
            {
                if (c[i].Value != view) continue;
                float until = i + 1 < c.Count ? Math.Min(to, c[i + 1].T) : to;
                sum += Math.Max(0f, until - Math.Max(from, c[i].T));
            }
            return sum;
        }

        /// The number of the open book's change that counts at t; -1 while it is not read.
        /// Runs until 2026-12-23 kept it on when the bag was opened out of the book.
        public int BookAt(float t)
        {
            int at = ValueAt(View, t) == "Book" ? At(Book, t) : -1;
            return at >= 0 && Of(Book)[at].Value.Length > 0 ? at : -1;
        }

        public string ValueAt(char what, float t)
        {
            int at = At(what, t);
            return at < 0 ? "" : Of(what)[at].Value;
        }

        // The cursor's way as few straight stretches, the way a thrown thing's is
        // kept: a screen height is CursorScale long there, so MovePath's 3 cm are
        // 0.15 % of it, 1.6 px at 1080p.
        private const float CursorScale = 20f;
        private MovePath _way;
        private int _wayKept;

        /// Where the cursor is now, in screen heights from the middle.
        public void Point(float t, float x, float y)
        {
            if (_way == null) { _way = new MovePath(); _wayKept = 0; }
            _way.Add(t, new Vector3(x * CursorScale, y * CursorScale, 0f), Turn.None);
            KeepWay();
        }

        /// It is gone (the menu closed, the run ended).
        public void PointOff(float t)
        {
            if (_way == null) return;
            _way.End();
            KeepWay();
            _way = null;
            Set(t, Cursor, "");
        }

        /// The run ended: the cursor's last stretch with it.
        public void End()
        {
            if (_way == null) return;
            _way.End();
            KeepWay();
            _way = null;
        }

        private void KeepWay()
        {
            for (; _wayKept < _way.Keys.Count; _wayKept++)
            {
                PathKey k = _way.Keys[_wayKept];
                Add(k.T, Cursor, C(k.P.x) + "," + C(k.P.y));
            }
        }

        private static string C(float v) { return (v / CursorScale).ToString("F4", CultureInfo.InvariantCulture); }

        private struct Spot
        {
            public bool Ok;
            public float X, Y;
        }
        private readonly KeyList<Spot> _spots = new KeyList<Spot>(4);

        /// Where the cursor was at t. False when there was none.
        public bool CursorAt(float t, out float x, out float y)
        {
            KeyList<Change> c = Of(Cursor);
            for (int i = _spots.Count; i < c.Count; i++)
            {
                Spot s = new Spot();
                string v = c[i].Value;
                int comma = v.IndexOf(',');
                s.Ok = comma > 0 && Coordinate(v.Substring(0, comma), out s.X) && Coordinate(v.Substring(comma + 1), out s.Y);
                _spots.Add(s);
            }
            x = y = 0f;
            int at = At(Cursor, t);
            if (at < 0 || !_spots[at].Ok) return false;
            x = _spots[at].X;
            y = _spots[at].Y;
            if (at + 1 >= c.Count || !_spots[at + 1].Ok || c[at + 1].T <= c[at].T) return true;
            float f = (t - c[at].T) / (c[at + 1].T - c[at].T);
            x += (_spots[at + 1].X - x) * f;
            y += (_spots[at + 1].Y - y) * f;
            return true;
        }

        private static bool Coordinate(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v > -10f && v < 10f;
        }

        // The places read once, not each frame of a replay.
        private struct Held
        {
            public bool Ok;
            public Vector3 P;
            public Turn R;
        }
        private readonly KeyList<Held> _held = new KeyList<Held>(4);

        /// Where the open book was at t. Between two places close in time it
        /// goes evenly; after a longer stay it was where it was last.
        public bool PlaceAt(float t, out Vector3 p, out Turn r)
        {
            KeyList<Change> c = Of(Place);
            for (int i = _held.Count; i < c.Count; i++)
            {
                Held h = new Held();
                h.Ok = ReadPlace(c[i].Value, out h.P, out h.R);
                h.R = h.R.Unit();
                _held.Add(h);
            }
            int at = At(Place, t);
            p = at >= 0 ? _held[at].P : Vector3.zero;
            r = at >= 0 ? _held[at].R : Turn.None;
            if (at < 0 || !_held[at].Ok) return false;
            if (at + 1 >= c.Count || !_held[at + 1].Ok || c[at + 1].T - c[at].T > 0.25f || c[at + 1].T <= c[at].T) return true;
            float f = (t - c[at].T) / (c[at + 1].T - c[at].T);
            p = p + (_held[at + 1].P - p) * f;
            r = Turn.Between(r, _held[at + 1].R, f).Unit();
            return true;
        }

        // Read once, like the places.
        private readonly List<AnimLayerState> _hand = new List<AnimLayerState>();

        /// The animation of the book in the hand at t; evenly between two keys
        /// of the same state. False when it is not drawn.
        public bool HandAt(float t, out AnimLayerState s)
        {
            KeyList<Change> c = Of(Hand);
            for (int i = _hand.Count; i < c.Count; i++)
            {
                AnimLayerState one;
                ReadHand(c[i].Value, out one);
                _hand.Add(one);
            }
            int at = At(Hand, t);
            s = at >= 0 ? _hand[at] : new AnimLayerState();
            if (s.Hash == 0) return false;
            if (at + 1 >= c.Count || c[at + 1].T <= c[at].T || c[at + 1].T - c[at].T > 0.25f) return true;
            AnimLayerState n = _hand[at + 1];
            if (n.Hash != s.Hash || n.Next != s.Next) return true;
            float f = (t - c[at].T) / (c[at + 1].T - c[at].T);
            s.Time += (n.Time - s.Time) * f;
            s.NextTime += (n.NextTime - s.NextTime) * f;
            s.P += (n.P - s.P) * f;
            return true;
        }

        // --- the values --------------------------------------------------------------

        /// A material's name without what Unity adds to one of a renderer's own.
        public static string PageName(string material)
        {
            const string own = " (Instance)";
            string name = material ?? "";
            while (name.EndsWith(own, StringComparison.Ordinal)) name = name.Substring(0, name.Length - own.Length);
            return name;
        }

        public static string HandText(AnimLayerState s)
        {
            string text = s.Hash.ToString(CultureInfo.InvariantCulture) + "," + N(s.Time);
            return s.Next == 0 ? text : text + "," + s.Next.ToString(CultureInfo.InvariantCulture) + "," + N(s.NextTime) + "," + N(s.P);
        }

        /// False, and a state 0, when the value is broken or empty.
        public static bool ReadHand(string value, out AnimLayerState s)
        {
            s = new AnimLayerState();
            string[] v = (value ?? "").Split(',');
            AnimLayerState r = new AnimLayerState();
            r.Weight = 1f;
            if (v.Length != 2 && v.Length != 5) return false;
            if (!Whole(v[0], out r.Hash) || !Finite(v[1], out r.Time)) return false;
            if (v.Length == 5 && (!Whole(v[2], out r.Next) || !Finite(v[3], out r.NextTime) || !Finite(v[4], out r.P))) return false;
            s = r;
            return true;
        }

        private static bool Whole(string s, out int v) { return int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v); }

        private static bool Finite(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }

        /// "<parts>:<hex>", the first part in the first digit's lowest bit.
        public static string Bits(bool[] on, int count)
        {
            StringBuilder sb = new StringBuilder(count / 4 + 8);
            sb.Append(count.ToString(CultureInfo.InvariantCulture)).Append(':');
            for (int i = 0; i < count; i += 4)
            {
                int d = 0;
                for (int k = 0; k < 4 && i + k < count; k++) if (on[i + k]) d |= 1 << k;
                sb.Append("0123456789abcdef"[d]);
            }
            return sb.ToString();
        }

        /// A text of the book as a value: a line of the file holds no line break.
        public static string WordsText(int number, string text)
        {
            return number.ToString(CultureInfo.InvariantCulture) + "=" + (text ?? "").Replace("\\", "\\\\").Replace("\r", "").Replace("\n", "\\n");
        }

        public static bool ReadWords(string value, out int number, out string text)
        {
            text = "";
            number = 0;
            int eq = value != null ? value.IndexOf('=') : -1;
            if (eq <= 0 || !int.TryParse(value.Substring(0, eq), NumberStyles.None, CultureInfo.InvariantCulture, out number)) return false;
            StringBuilder sb = new StringBuilder(value.Length);
            for (int i = eq + 1; i < value.Length; i++)
            {
                if (value[i] != '\\' || i + 1 >= value.Length) { sb.Append(value[i]); continue; }
                i++;
                sb.Append(value[i] == 'n' ? '\n' : value[i]);
            }
            text = sb.ToString();
            return true;
        }

        /// False when the value is broken or is of another number of parts.
        public static bool ReadBits(string value, bool[] on)
        {
            int colon = value != null ? value.IndexOf(':') : -1;
            int count;
            if (colon <= 0 || !int.TryParse(value.Substring(0, colon), NumberStyles.None, CultureInfo.InvariantCulture, out count) ||
                count != on.Length || value.Length - colon - 1 != (count + 3) / 4) return false;
            for (int i = 0; i < count; i++)
            {
                int d = "0123456789abcdef".IndexOf(value[colon + 1 + i / 4]);
                if (d < 0) return false;
                on[i] = (d & (1 << (i % 4))) != 0;
            }
            return true;
        }

        public static string PlaceText(Vector3 p, Turn r)
        {
            r = r.Unit();
            return N(p.x) + "," + N(p.y) + "," + N(p.z) + "," + N(r.X) + "," + N(r.Y) + "," + N(r.Z) + "," + N(r.W);
        }

        public static bool ReadPlace(string value, out Vector3 p, out Turn r)
        {
            p = Vector3.zero;
            r = Turn.None;
            string[] s = (value ?? "").Split(',');
            if (s.Length != 7) return false;
            float[] v = new float[7];
            for (int i = 0; i < 7; i++)
                if (!float.TryParse(s[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v[i]) || float.IsNaN(v[i]) || float.IsInfinity(v[i])) return false;
            p = new Vector3(v[0], v[1], v[2]);
            r = new Turn(v[3], v[4], v[5], v[6]);
            return true;
        }

        private static string N(float v) { return ActorSet.Q(v, 1000f).ToString("F3", CultureInfo.InvariantCulture); }

        // --- the lines -----------------------------------------------------------------

        public static bool IsLine(string first) { return first == "m"; }

        internal const int Kinds = 15;

        /// Writes the next change (Data/ReplayLines); `next`: how many of each kind are written. False when there is none.
        internal bool Line(RunText to, ref int at, int[] next)
        {
            if (at >= _order.Count) return false;
            int what = _order[at++];
            Change c = _of[what][next[what]++];
            to.Append("m|").Fixed(c.T, 3).Append('|').Append(Known[what]).Append('|').Append(AttemptFormat.Clean(c.Value)).End();
            return true;
        }

        /// One line of a file; a broken one, one out of its order or one
        /// that names something unknown is skipped.
        public void Parse(string[] p)
        {
            float t;
            if (p.Length < 4 || p[2].Length != 1 || !float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out t) ||
                float.IsNaN(t) || float.IsInfinity(t)) return;
            KeyList<Change> c = Of(p[2][0]);
            if (c == null || (c.Count > 0 && t < c[c.Count - 1].T)) return;
            Add(t, p[2][0], p[3]);
        }
    }
}
