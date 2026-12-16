using System;

namespace ForestOverlay.Data
{
    /// Block scrolling for a frame taller than its space (T-0775; docs/ui-pass.md
    /// *The closing review* rounds 5 and 11; decisions.md *Scroll bars*): the
    /// frame's offset is always a row's top, the wheel moves one row, no row is
    /// cut at the top or the bottom (the bottom edge is the last whole row's), a
    /// group's band sticks at the top of its column while its group is in view
    /// and leaves with it. The Runs tab's lists of one row height use RowScroll;
    /// this is for a frame whose rows differ in height (the changelog) or that is
    /// drawn as it goes (a Settings page): the frame records its rows' tops and
    /// bands each draw (BeginRecord / Row / Band / EndBand / Commit) or hands its
    /// row heights at once (SetRows). Units are the frame's own; pure; the arrays
    /// grow only when a frame gets more rows than ever before (no allocation per draw).
    public sealed class BlockScroll
    {
        private struct BandRec
        {
            public float X, W, Top, H, End;
            public int Tag;
        }

        private const float Eps = 0.5f;

        private float[] _tops = new float[32];
        private int _n;
        private float[] _rec = new float[32];
        private int _recN;
        private BandRec[] _bands = new BandRec[8];
        private int _bandN;
        private BandRec[] _recBands = new BandRec[8];
        private int _recBandN;
        // the spans of what a frame drew (Core/BlockFrame): merged at Commit, each run's top a row
        private float[] _spanTop = new float[64], _spanBot = new float[64];
        private int _spanN;

        /// The row at the top of the view (an index into the rows' tops).
        public int First;
        /// The content's height and the frame's.
        public float Total, View;

        public int Count { get { return _n; } }
        public float TopOf(int row) { return row < 0 || row >= _n ? 0f : _tops[row]; }
        public bool Scrolls { get { return Total > View + Eps && _n > 1; } }

        // ---- the rows ------------------------------------------------------

        /// Starts a draw's record of rows and bands.
        public void BeginRecord() { _recN = 0; _recBandN = 0; _spanN = 0; }

        /// Something drawn from `top` to `bottom` (content units): spans that overlap are one
        /// block, and each block's top is a row (a frame recorded control by control, T-0775).
        public void Span(float top, float bottom)
        {
            if (bottom <= top) return;
            if (_spanN == _spanTop.Length)
            {
                Array.Resize(ref _spanTop, _spanTop.Length * 2);
                Array.Resize(ref _spanBot, _spanBot.Length * 2);
            }
            // kept sorted by top (a frame draws mostly downwards, so this rarely moves anything)
            int j = _spanN;
            while (j > 0 && _spanTop[j - 1] > top) { _spanTop[j] = _spanTop[j - 1]; _spanBot[j] = _spanBot[j - 1]; j--; }
            _spanTop[j] = top;
            _spanBot[j] = bottom;
            _spanN++;
        }

        /// A group's band that is not itself a row (its row comes from a Span); returns its index for EndBand.
        public int MarkBand(float x, float w, float top, float h, int tag)
        {
            if (_recBandN == _recBands.Length) Array.Resize(ref _recBands, _recBands.Length * 2);
            _recBands[_recBandN] = new BandRec { X = x, W = w, Top = top, H = h, End = float.MaxValue, Tag = tag };
            return _recBandN++;
        }

        public int BandCount { get { return _bandN; } }

        /// A row's top, in content units (unscrolled).
        public void Row(float top)
        {
            if (_recN == _rec.Length) Array.Resize(ref _rec, _rec.Length * 2);
            _rec[_recN++] = top;
        }

        /// A group's band (a row of its own) in the column at `x`; returns its
        /// index for EndBand. `tag` is the caller's (which heading to draw).
        public int Band(float x, float w, float top, float h, int tag)
        {
            Row(top);
            return MarkBand(x, w, top, h, tag);
        }

        /// Where the band's group ends (its last row's bottom).
        public void EndBand(int band, float bottom)
        {
            if (band >= 0 && band < _recBandN) _recBands[band].End = bottom;
        }

        /// Ends the record: the rows' tops sorted, one per height (two columns'
        /// rows at the same top are one row). `pitch` > 0: a frame that recorded
        /// no rows scrolls by that step instead.
        public void Commit(float total, float view, float pitch)
        {
            // the spans' blocks: a run of overlapping spans is one row
            for (int i = 0; i < _spanN; )
            {
                float top = _spanTop[i], bot = _spanBot[i];
                int k = i + 1;
                while (k < _spanN && _spanTop[k] < bot - Eps) { if (_spanBot[k] > bot) bot = _spanBot[k]; k++; }
                Row(top);
                i = k;
            }
            if (_recN <= 1 && pitch > 0f && total > view + Eps)
            {
                _recN = 0;
                for (float t = 0f; t < total - Eps; t += pitch) Row(t);
            }
            if (_tops.Length < Math.Max(1, _recN)) Array.Resize(ref _tops, Math.Max(_tops.Length * 2, _recN));
            _n = 0;
            for (int i = 0; i < _recN; i++)
            {
                float t = _rec[i];
                if (t < -Eps || t > total - Eps) continue;
                // insertion into the sorted tops, a near-equal top kept once
                int j = _n;
                while (j > 0 && _tops[j - 1] > t + Eps) j--;
                if (j > 0 && Math.Abs(_tops[j - 1] - t) <= Eps) continue;
                for (int k = _n; k > j; k--) _tops[k] = _tops[k - 1];
                _tops[j] = t;
                _n++;
            }
            if (_n == 0) _tops[_n++] = 0f;
            if (_bands.Length < _recBandN) Array.Resize(ref _bands, Math.Max(_bands.Length * 2, _recBandN));
            for (int i = 0; i < _recBandN; i++) _bands[i] = _recBands[i];
            _bandN = _recBandN;
            Total = total;
            View = view;
            First = Clamp(First);
        }

        /// A list's rows by their heights (no bands).
        public void SetRows(float[] heights, int count, float view)
        {
            BeginRecord();
            float y = 0f;
            for (int i = 0; i < count; i++) { Row(y); y += heights[i]; }
            Commit(y, view, 0f);
        }

        // ---- where the view is -------------------------------------------

        /// The last row that can be at the top: the first whose top leaves the rest within the view.
        public int MaxFirst
        {
            get
            {
                if (!Scrolls) return 0;
                for (int i = 0; i < _n; i++) if (Total - _tops[i] <= View + Eps) return i;
                return _n - 1;
            }
        }

        public int Clamp(int first)
        {
            int max = MaxFirst;
            return first < 0 ? 0 : first > max ? max : first;
        }

        /// The content's offset: the top row's top.
        public float Offset { get { return Scrolls ? _tops[Clamp(First)] : 0f; } }

        /// The height drawn: the view down to the last whole row's bottom (no half row at the bottom).
        public float ClipH
        {
            get
            {
                if (!Scrolls) return View;
                float off = Offset, best = 0f;
                for (int i = 0; i <= _n; i++)
                {
                    float b = i < _n ? _tops[i] : Total;
                    float d = b - off;
                    if (d <= View + Eps && d > best) best = d;
                }
                return best > 0f ? Math.Min(best, View) : View;
            }
        }

        /// Whether a row at `viewTop` (in the view, scrolled) and `h` high is wholly shown.
        public bool Shows(float viewTop, float h)
        {
            return viewTop >= -Eps && viewTop + h <= ClipH + Eps;
        }

        /// The wheel: one row per notch (RowScroll.WheelRows); true when the view moved.
        public bool Wheel(float deltaY) { return Step(RowScroll.WheelRows(deltaY)); }

        public bool Step(int rows)
        {
            int was = Clamp(First);
            First = Clamp(was + rows);
            return First != was;
        }

        /// Brings a row (content top, height) into view when it is not wholly shown: it lands
        /// about 40% down the view, on a row's top.
        public void Reveal(float top, float h)
        {
            float off = Offset;
            if (top >= off - Eps && top + h <= off + ClipH + Eps) return;
            float want = top - (float)Math.Floor(View * 0.4f);
            int f = 0;
            for (int i = 0; i < _n; i++) if (_tops[i] <= want + Eps) f = i;
            First = Clamp(f);
        }

        // ---- the bar -------------------------------------------------------

        /// The bar's block inside a track of `track` units: its offset and length.
        public void Thumb(float track, float minLen, out float offset, out float length)
        {
            if (!Scrolls || track <= 0f) { offset = 0f; length = track; return; }
            length = Math.Max(minLen, track * View / Total);
            if (length > track) length = track;
            float max = _tops[MaxFirst];
            offset = max <= 0f ? 0f : (track - length) * Offset / max;
        }

        /// The top row for a block dragged to `offset` (the inverse of Thumb): the nearest row.
        public void DragTo(float track, float length, float offset)
        {
            int maxI = MaxFirst;
            float room = track - length, max = _tops[maxI];
            if (room <= 0f || max <= 0f) { First = 0; return; }
            float want = Math.Max(0f, Math.Min(1f, offset / room)) * max;
            int best = 0;
            for (int i = 1; i <= maxI; i++)
                if (Math.Abs(_tops[i] - want) < Math.Abs(_tops[best] - want)) best = i;
            First = best;
        }

        // ---- the sticky band ----------------------------------------------

        /// The band stuck at the top of the column at `x`: its group began above
        /// the view and is still in it; -1 when none.
        public int Stuck(float x)
        {
            if (!Scrolls) return -1;
            float off = Offset;
            int found = -1;
            for (int i = 0; i < _bandN; i++)
            {
                BandRec b = _bands[i];
                if (Math.Abs(b.X - x) > Eps) continue;
                if (b.Top < off - Eps && b.End > off + Eps) found = i;
            }
            return found;
        }

        /// A stuck band's top in the view: 0, or above it as its group's end pushes it out.
        public float StuckY(int band)
        {
            BandRec b = _bands[band];
            return Math.Min(0f, b.End - Offset - b.H);
        }

        public int BandTag(int band) { return _bands[band].Tag; }
        public float BandX(int band) { return _bands[band].X; }
        public float BandW(int band) { return _bands[band].W; }
        public float BandH(int band) { return _bands[band].H; }

        /// Whether a row of the column at `x` (view top, height) is under that column's stuck band.
        public bool Covered(float x, float viewTop, float h)
        {
            int s = Stuck(x);
            if (s < 0) return false;
            float by = StuckY(s), bb = by + _bands[s].H;
            return viewTop < bb - Eps && viewTop + h > by + Eps;
        }
    }
}
