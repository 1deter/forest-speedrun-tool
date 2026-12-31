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
            public float X, W, Top, H, End, Gap, Last;
            public int Tag;
        }

        private const float Eps = 0.5f;
        /// The step inside a block taller than the view when the frame gives no pitch.
        public const float StandardRow = 20f;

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
        // a scratch for the tops with a tall block's inner steps
        private float[] _tmp = new float[32];

        // cached at Commit and when First changes (no loop over the rows per call, T-0775)
        private int _first, _maxFirst;
        private float _offset, _clipH;
        // each column's first band (its x) and the band stuck at its top (-1 none)
        private int[] _colBand = new int[4], _colStuck = new int[4];
        // a column whose top shows its group's last rows only, the band too big to stick over them: drawn
        // this much lower with the band in the room above (LiftLoneRows; Settings KEYS, test plan 2026-12-25)
        private float[] _colShift = new float[4];
        private bool[] _lifted = new bool[8];

        /// A group's last rows at a column's top get their band over them: the column is drawn Shift(x)
        /// lower, while it has the room below or more steps follow (the row pushed off comes back on the next).
        public bool LiftLoneRows;
        // what each stuck band covers at the top of the view: its height, to the next row's top (T-0887)
        private float[] _cover = new float[8];
        private int _colN;

        /// The row at the top of the view (an index into the rows' tops).
        public int First
        {
            get { return _first; }
            set { _first = value; Update(); }
        }

        /// The content's height and the frame's.
        public float Total { get; private set; }
        public float View { get; private set; }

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
            return MarkBand(x, w, top, h, tag, 0f);
        }

        /// As above; `gap` is the ground above the band inside `h` (a stuck band may shrink it, T-0895).
        public int MarkBand(float x, float w, float top, float h, int tag, float gap)
        {
            if (_recBandN == _recBands.Length) Array.Resize(ref _recBands, _recBands.Length * 2);
            _recBands[_recBandN] = new BandRec { X = x, W = w, Top = top, H = h, End = float.MaxValue, Tag = tag, Gap = gap };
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

        /// As above, for a frame whose columns' rows don't stand level (the 100% tab, I-1717): `last` is the group's
        /// last row's height. The band then sticks only while it leaves that row whole under it; past that the
        /// column is lifted (LiftLoneRows), as long as the row is whole itself: never a row without its band
        /// nor a band with no row.
        public void EndBand(int band, float bottom, float last)
        {
            EndBand(band, bottom);
            if (band >= 0 && band < _recBandN) _recBands[band].Last = last;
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
            // a block taller than the view: steps of the row height inside it, so all of it can be reached
            if (total > view + Eps && view > 0f) Split(total, view, pitch > 0f ? pitch : StandardRow);
            if (_bands.Length < _recBandN) Array.Resize(ref _bands, Math.Max(_bands.Length * 2, _recBandN));
            if (_cover.Length < _bands.Length) Array.Resize(ref _cover, _bands.Length);
            if (_lifted.Length < _bands.Length) Array.Resize(ref _lifted, _bands.Length);
            for (int i = 0; i < _recBandN; i++) _bands[i] = _recBands[i];
            _bandN = _recBandN;
            Total = total;
            View = view;
            // the columns: each one's first band
            if (_colBand.Length < _bandN)
            {
                int c = Math.Max(_colBand.Length * 2, _bandN);
                Array.Resize(ref _colBand, c);
                Array.Resize(ref _colStuck, c);
                Array.Resize(ref _colShift, c);
            }
            _colN = 0;
            for (int i = 0; i < _bandN; i++)
            {
                bool seen = false;
                for (int c = 0; c < _colN && !seen; c++) if (Math.Abs(_bands[_colBand[c]].X - _bands[i].X) <= Eps) seen = true;
                if (!seen) _colBand[_colN++] = i;
            }
            FindMaxFirst();
            // KEYS at its end (1920x1080, Dev build's longer column, gate 514): a column whose top shows its
            // group's last row with no room below to lift it ended bare. The page goes on one band further
            // (that much ground under the content), so the last step has the room and the step before lifts.
            for (int pad = 0; pad < 3 && LiftLoneRows && Scrolls; pad++)
            {
                int keep = _first;
                _first = _maxFirst;
                Update();
                _first = keep;
                if (_loneShort <= 0f) break;
                Total += _loneShort;
                FindMaxFirst();
            }
            _first = Clamp(_first);
            Update();
        }

        private void FindMaxFirst()
        {
            _maxFirst = 0;
            if (!Scrolls) return;
            _maxFirst = _n - 1;
            for (int i = 0; i < _n; i++) if (Total - _tops[i] <= View + Eps) { _maxFirst = i; break; }
        }

        // Set by Update: the band height a column's lone last rows lacked to be lifted (no room, the last step); 0 none.
        private float _loneShort;

        // Adds steps of `step` inside each gap between row tops taller than the view.
        private void Split(float total, float view, float step)
        {
            int m = 0;
            for (int i = 0; i < _n; i++)
            {
                float t = _tops[i], next = i + 1 < _n ? _tops[i + 1] : total;
                Put(ref m, t);
                if (next - t > view + Eps)
                    for (float v = t + step; v < next - Eps; v += step) Put(ref m, v);
            }
            if (m == _n) return;
            float[] was = _tops;
            _tops = _tmp;
            _tmp = was;
            _n = m;
        }

        private void Put(ref int m, float v)
        {
            if (m == _tmp.Length) Array.Resize(ref _tmp, _tmp.Length * 2);
            _tmp[m++] = v;
        }

        // The cached offset, clipped height and stuck bands for the top row now.
        private void Update()
        {
            if (!Scrolls)
            {
                _offset = 0f;
                _clipH = View;
                for (int c = 0; c < _colN; c++) { _colStuck[c] = -1; _colShift[c] = 0f; }
                return;
            }
            int f = Clamp(_first);
            _loneShort = 0f;
            float off = _tops[f], best = 0f;
            _offset = off;
            for (int i = f; i <= _n; i++)
            {
                float d = (i < _n ? _tops[i] : Total) - off;
                if (d > View + Eps) break;
                if (d > best) best = d;
            }
            _clipH = best > 0f ? Math.Min(best, View) : View;
            for (int c = 0; c < _colN; c++)
            {
                float x = _bands[_colBand[c]].X;
                int found = -1, lone = -1;
                float bottom = 0f;
                for (int i = 0; i < _bandN; i++)
                {
                    BandRec b = _bands[i];
                    if (Math.Abs(b.X - x) > Eps) continue;
                    _lifted[i] = false;
                    if (b.End < float.MaxValue && b.End > bottom) bottom = b.End;
                    if (b.Top >= off - Eps) continue;
                    // some of its group is still in view (Last: its last row whole)
                    if (b.End < float.MaxValue && (b.Last > 0f ? b.End - b.Last >= off - Eps : b.End > off + Eps)) lone = i;
                    // the band covers its height, on to the next row's top, so no half row shows under it
                    float cover = CoverAt(off, b.H, b.Gap);
                    // it sticks while more than that is left of its group: its last row is not hidden under
                    // it and it never stands over the next band (T-0887)
                    if (b.Last > 0f && LiftLoneRows ? b.End - b.Last >= off + cover - Eps : b.End > off + cover + Eps) { found = i; _cover[i] = cover; }
                }
                _colShift[c] = 0f;
                if (found < 0 && lone >= 0 && LiftLoneRows)
                {
                    float h = _bands[lone].H;
                    if (bottom - off + h <= _clipH + Eps || f < MaxFirst)
                    {
                        found = lone;
                        _cover[lone] = h;
                        _lifted[lone] = true;
                        _colShift[c] = h;
                    }
                    else if (h > _loneShort) _loneShort = h;
                }
                _colStuck[c] = found;
            }
            // a band that would be the view's last line, none of its rows under it, waits for the next step
            // (GENERAL at 1024x768 ended on PERFORMANCE alone, tester 2026-12-25): the view ends above it.
            // After the lift: a lifted column's rows stand its shift lower. The clip is the frame's, so a
            // shorter view hides the other column's foot row too for that step; it comes on the next.
            // The rows' tops are the frame's, not a column's: a first row's foot is read from them only where
            // they are one column's (one column, or KEYS' two of one row height); repeated while a cut moves
            // the clip under a band already looked at.
            if (_colN != 1 && (!LiftLoneRows || _bands[0].Last > 0f)) return;
            bool cut = true;
            for (int pass = 0; cut && pass <= _bandN; pass++)
            {
                cut = false;
                for (int i = 0; i < _bandN; i++)
                {
                    BandRec b = _bands[i];
                    if (_lifted[i]) continue;                         // stuck at the top in its room
                    float sh = 0f;
                    for (int c = 0; c < _colN; c++) if (Math.Abs(_bands[_colBand[c]].X - b.X) <= Eps) { sh = _colShift[c]; break; }
                    float top = b.Top - off + sh;
                    if (top <= Eps || top >= _clipH - Eps) continue;
                    if (FirstRowFoot(b) - off + sh <= _clipH + Eps) continue;   // its first row shows whole under it
                    if (b.End <= b.Top + b.H + Eps) continue;         // a band with no rows: nothing to wait for
                    _clipH = top;
                    cut = true;
                }
            }
        }

        // The foot of a band's first row (content units): the next row's top after it, or the group's end.
        private float FirstRowFoot(BandRec b)
        {
            float from = b.Top + b.H - Eps, end = Math.Min(b.End, Total);
            int i = 0;
            while (i < _n && _tops[i] < from) i++;
            if (i >= _n) return end;
            return i + 1 < _n ? Math.Min(_tops[i + 1], end) : end;
        }

        // `h` from the view's top `off`, rounded up to the next row's top (h itself when no row follows).
        // The ground above the band (`gap`, inside `h`) is not part of what must be rounded up: a row that
        // starts inside it stays whole, the gap drawn shorter (the Timer page's Splits shown went under
        // the LAYOUT band with its row after it, T-0895).
        private float CoverAt(float off, float h, float gap)
        {
            float pure = h - gap;
            float want = off + pure - Eps;
            int lo = 0, hi = _n;   // the first top >= want
            while (lo < hi) { int mid = (lo + hi) >> 1; if (_tops[mid] < want) lo = mid + 1; else hi = mid; }
            float cover = lo < _n ? _tops[lo] - off : h;
            return Math.Max(pure, Math.Min(cover, View));
        }

        /// What a stuck band covers at the top of the view: its height and the ground down to the next row.
        public float Cover(int band)
        {
            if (band < 0 || band >= _bandN) return 0f;
            BandRec b = _bands[band];
            return Math.Max(_cover[band], b.H - b.Gap);
        }

        /// The ground a stuck band keeps above its words: its gap, cut short when the next row starts inside it.
        public float StuckGap(int band)
        {
            BandRec b = _bands[band];
            return Math.Max(0f, Math.Min(b.Gap, Cover(band) - (b.H - b.Gap)));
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
        public int MaxFirst { get { return _maxFirst; } }

        public int Clamp(int first)
        {
            int max = MaxFirst;
            return first < 0 ? 0 : first > max ? max : first;
        }

        /// The content's offset: the top row's top.
        public float Offset { get { return _offset; } }

        /// The height drawn: the view down to the last whole row's bottom (no half row at the bottom).
        public float ClipH { get { return _clipH; } }

        /// Whether a row at `viewTop` (in the view, scrolled) and `h` high is wholly shown.
        public bool Shows(float viewTop, float h)
        {
            return viewTop >= -Eps && viewTop + h <= ClipH + Eps;
        }

        /// As Shows, for a group's band whose line begins with `gap` of ground: the band alone counts, so it is
        /// drawn where the view begins at its top, its ground above the edge (the 100% tab lost every band there).
        public bool Shows(float viewTop, float h, float gap) { return Shows(viewTop + gap, h - gap); }

        /// The wheel: one row per notch (RowScroll.WheelRows); true when the view moved.
        public bool Wheel(float deltaY) { return Step(RowScroll.WheelRows(deltaY)); }

        public bool Step(int rows)
        {
            int was = Clamp(First);
            First = Clamp(was + rows);
            // one column lifted shows what the step before showed (its band over the last row, T-2559):
            // the wheel goes on past it, so no notch draws the same rows twice
            if (rows != 0 && _colN == 1 && _colShift[0] > 0f)
            {
                int on = Clamp(First + (rows > 0 ? 1 : -1));
                if (on != First) First = on;
            }
            return First != was;
        }

        /// Brings a row (content top, height) into view when it is not wholly shown: it lands
        /// about 40% down the view, on a row's top.
        public void Reveal(float top, float h) { Reveal(top, h, float.NaN); }

        /// As Reveal, for a row of the column at `x`: a row under that column's stuck band is hidden too.
        public void Reveal(float top, float h, float x)
        {
            float off = Offset;
            bool shown = top >= off - Eps && top + h <= off + ClipH + Eps;
            if (shown && !float.IsNaN(x))
            {
                float sh = Shift(x);
                if (top + sh + h > off + ClipH + Eps || Covered(x, top - off + sh, h)) shown = false;
            }
            if (shown) return;
            float want = top - (float)Math.Floor(View * 0.4f);
            int f = 0;
            for (int i = 0; i < _n; i++) if (_tops[i] <= want + Eps) f = i;
            First = Clamp(f);
        }

        /// Brings a span (content top, height: a row and its open list) wholly into view, moving
        /// the least: below the view, the first top that shows its bottom; above it, its own row
        /// at the top. A span taller than the view shows its top. Always on a row's top.
        public void ShowWhole(float top, float h)
        {
            if (!Scrolls) return;
            float off = Offset;
            if (top >= off - Eps && top + h <= off + ClipH + Eps) return;
            int at = 0;
            for (int i = 0; i < _n; i++) if (_tops[i] <= top + Eps) at = i;
            int f = at;
            if (top >= off - Eps && h <= View + Eps)
                for (int i = 0; i <= at; i++)
                    if (_tops[i] + View >= top + h - Eps) { f = i; break; }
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
            for (int c = 0; c < _colN; c++)
                if (Math.Abs(_bands[_colBand[c]].X - x) <= Eps) return _colStuck[c];
            return -1;
        }

        // The stuck band whose width holds `x` (a row's x inside its band's padding, I-1525); -1 none.
        private int StuckOver(float x)
        {
            if (!Scrolls) return -1;
            for (int c = 0; c < _colN; c++)
            {
                int s = _colStuck[c];
                if (s < 0) continue;
                BandRec b = _bands[s];
                if (x >= b.X - Eps && x < b.X + b.W - Eps) return s;
            }
            return -1;
        }

        /// The columns with a band (each column's stuck band: ColumnStuck).
        public int ColumnCount { get { return Scrolls ? _colN : 0; } }
        public int ColumnStuck(int column) { return _colStuck[column]; }

        /// How much lower the column at `x` is drawn now (LiftLoneRows), 0 mostly.
        public float Shift(float x)
        {
            if (!Scrolls) return 0f;
            for (int c = 0; c < _colN; c++)
                if (Math.Abs(_bands[_colBand[c]].X - x) <= Eps) return _colShift[c];
            return 0f;
        }

        /// A stuck band's top in the view: 0 (a band sticks only while more than its cover is left of its group).
        public float StuckY(int band)
        {
            if (_lifted[band]) return 0f;   // in the room its column was moved down for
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
            int s = StuckOver(x);
            if (s < 0) return false;
            float by = StuckY(s), bb = by + Cover(s);
            return viewTop < bb - Eps && viewTop + h > by + Eps;
        }

        /// Whether a rect (view units) lies wholly under a stuck band (not worth drawing).
        public bool Hidden(float x, float w, float viewTop, float h)
        {
            for (int c = 0; c < ColumnCount; c++)
            {
                int s = _colStuck[c];
                if (s < 0) continue;
                BandRec b = _bands[s];
                float by = StuckY(s);
                if (x >= b.X - Eps && x + w <= b.X + b.W + Eps && viewTop >= by - Eps && viewTop + h <= by + Cover(s) + Eps) return true;
            }
            return false;
        }
    }
}
