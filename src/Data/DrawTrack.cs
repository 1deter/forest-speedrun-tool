using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    /// One thing the overlay drew over the game's options pages: a text, a filled box or an icon.
    public struct DrawMark
    {
        public const char Words = 't', Box = 'f', Icon = 'i';

        public char What;
        public float X, Y, W, H;   // in the menu's units (Data/MenuFrame): from the middle of the screen, and from its top; an icon's X and Y are its middle
        public uint Color;         // rrggbbaa
        public int Size;           // a text's; an icon's kind
        public int Anchor;         // a text's, as Unity's TextAnchor
        public bool Bold, Rich;
        public string Text;

        public static float Unit(float v) { return ActorSet.Q(v, 100f); }

        public bool Same(ref DrawMark o)
        {
            return What == o.What && X == o.X && Y == o.Y && W == o.W && H == o.H && Color == o.Color && Size == o.Size &&
                   Anchor == o.Anchor && Bold == o.Bold && Rich == o.Rich && string.Equals(Text ?? "", o.Text ?? "", StringComparison.Ordinal);
        }

        public string Write()
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            StringBuilder sb = new StringBuilder(48);
            sb.Append(What).Append('|').Append(F(X)).Append('|').Append(F(Y)).Append('|').Append(F(W)).Append('|').Append(F(H)).Append('|').Append(Color.ToString("x8", inv));
            if (What != Box) sb.Append('|').Append(Size.ToString(inv));
            if (What == Words) sb.Append('|').Append(Anchor.ToString(inv)).Append('|').Append((char)('0' + (Bold ? 1 : 0) + (Rich ? 2 : 0))).Append('|').Append(UiState.Line(Text));
            return sb.ToString();
        }

        /// From field `at` on. False when it is broken or of a kind that is not known.
        public static bool Read(string[] p, int at, out DrawMark m)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            m = new DrawMark();
            m.Text = "";
            if (p.Length < at + 6 || p[at].Length != 1) return false;
            m.What = p[at][0];
            if (!UiState.N(p[at + 1], out m.X) || !UiState.N(p[at + 2], out m.Y) || !UiState.N(p[at + 3], out m.W) || !UiState.N(p[at + 4], out m.H) ||
                !uint.TryParse(p[at + 5], NumberStyles.AllowHexSpecifier, inv, out m.Color)) return false;
            if (m.What == Box) return true;
            if (p.Length < at + 7 || !int.TryParse(p[at + 6], NumberStyles.None, inv, out m.Size) || m.Size > 200) return false;
            if (m.What == Icon) return true;
            int style;
            if (m.What != Words || m.Size < 1 || p.Length < at + 10 || !int.TryParse(p[at + 7], NumberStyles.None, inv, out m.Anchor) || m.Anchor > 8 ||
                !int.TryParse(p[at + 8], NumberStyles.None, inv, out style)) return false;
            m.Bold = (style & 1) != 0;
            m.Rich = (style & 2) != 0;
            m.Text = UiState.Words(p[at + 9]);
            return true;
        }

        private static string F(float v) { return Unit(v).ToString("0.##", CultureInfo.InvariantCulture); }
    }

    // ------------------------------------------------------------------
    // What the overlay itself drew over the game's options pages in a run
    // (T-2256): its rows stand there for the game's own boxes, arrows, sliders and
    // numbers (Modules/OptionMenusModule), which are off. Kept is what was
    // drawn, mark by mark in its order, so an open list, a number being typed
    // and a lit row are in it like any other. Own lines in the .run, which
    // older readers and the site skip:
    //
    //   uf|<n>|<what>|<x>|<y>|<w>|<h>|<rrggbbaa>[|<size>[|<anchor>|<style>|<text>]]   a mark, n from 0
    //   ud|<t>|<n>,<n>,...           these are drawn from t on, in this order; nothing = none
    // ------------------------------------------------------------------
    public sealed class DrawTrack
    {
        // Safety stops: a page is some sixty marks, one that slides in has them all anew thirty times a second.
        public const int MaxMarks = 40000;
        public const int MaxFrames = 50000;

        public struct Frame
        {
            public float T;
            public int[] Of;
        }

        public readonly KeyList<DrawMark> Marks = new KeyList<DrawMark>(16);
        public readonly KeyList<Frame> Frames = new KeyList<Frame>(4);
        internal readonly KeyList<string> MarkLines = new KeyList<string>(16);
        private readonly Dictionary<string, int> _known = new Dictionary<string, int>();
        private readonly List<DrawMark> _last = new List<DrawMark>();
        private static readonly int[] None = new int[0];

        public bool Empty { get { return Frames.Count == 0; } }

        /// The marks are not those of the last frame kept.
        public bool Differs(List<DrawMark> now)
        {
            int n = now != null ? now.Count : 0;
            if (n != _last.Count) return true;
            for (int i = 0; i < n; i++)
            {
                DrawMark a = now[i], b = _last[i];
                if (!a.Same(ref b)) return true;
            }
            return false;
        }

        /// These are drawn from t on; null = none.
        public void Set(float t, List<DrawMark> now)
        {
            if (!Differs(now)) return;
            _last.Clear();
            if (now != null) _last.AddRange(now);
            int[] of = _last.Count == 0 ? None : new int[_last.Count];
            for (int i = 0; i < of.Length; i++)
            {
                string line = _last[i].Write();
                if (!_known.TryGetValue(line, out of[i]))
                {
                    if (Marks.Count >= MaxMarks) { of = None; break; }   // rather none than some of them
                    of[i] = Add(line, _last[i]);
                }
            }
            if (Frames.Count >= MaxFrames) of = None;   // full: what is up goes, nothing comes any more
            if (of.Length == 0 && (Frames.Count == 0 || Frames[Frames.Count - 1].Of.Length == 0)) return;
            Keep(ActorSet.KeyTime(t), of);
        }

        private int Add(string line, DrawMark m)
        {
            Marks.Add(m);
            MarkLines.Add(line);
            _known[line] = Marks.Count - 1;
            return Marks.Count - 1;
        }

        private void Keep(float t, int[] of)
        {
            Frame f;
            f.T = t;
            f.Of = of;
            Frames.Add(f);
        }

        /// What is drawn at t, as numbers in Marks; null = nothing.
        public int[] At(float t)
        {
            int lo = 0, hi = Frames.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (Frames[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            return lo == 0 || Frames[lo - 1].Of.Length == 0 ? null : Frames[lo - 1].Of;
        }

        // --- the lines -----------------------------------------------------------------

        public static bool IsLine(string first) { return first == "ud" || first == "uf"; }

        /// Writes the next one (Data/ReplayLines); false when there is none.
        internal bool Line(RunText to, ref int marks, ref int frames)
        {
            if (marks < MarkLines.Count)   // before a frame that has it
            {
                to.Append("uf|").Whole(marks).Append('|').Append(MarkLines[marks]).End();
                marks++;
                return true;
            }
            if (frames >= Frames.Count) return false;
            Frame f = Frames[frames++];
            to.Append("ud|").Fixed(f.T, 3).Append('|');
            for (int i = 0; i < f.Of.Length; i++)
            {
                if (i > 0) to.Append(',');
                to.Whole(f.Of[i]);
            }
            to.End();
            return true;
        }

        /// One line of a file; a broken one, or one out of its order, is skipped. A broken mark keeps its number and draws nothing.
        public void Parse(string[] p)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            if (p[0] == "uf")
            {
                int n;
                DrawMark m;
                if (p.Length < 3 || !int.TryParse(p[1], NumberStyles.None, inv, out n) || n != Marks.Count || n >= MaxMarks) return;
                if (!DrawMark.Read(p, 2, out m)) m = new DrawMark();
                Marks.Add(m);
                MarkLines.Add(string.Join("|", p, 2, p.Length - 2));
                return;
            }
            float t;
            if (p.Length < 3 || Frames.Count > MaxFrames || !UiState.N(p[1], out t) || (Frames.Count > 0 && t < Frames[Frames.Count - 1].T)) return;
            if (p[2].Length == 0) { Keep(t, None); return; }
            string[] each = p[2].Split(',');
            int[] of = new int[each.Length];
            for (int i = 0; i < each.Length; i++)
                if (!int.TryParse(each[i], NumberStyles.None, inv, out of[i]) || of[i] >= Marks.Count) return;
            Keep(t, of);
        }
    }
}
