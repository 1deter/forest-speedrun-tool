using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A run read from its file's or download's bytes, packed (Data/RunPack)
    // or text, straight into numbers (T-1232). Nearly all of a run are a
    // few kinds of lines that hold only numbers; making a string of each
    // line and of each number in it took more time than all the rest, and
    // for a long run hundreds of megabytes. A packed run's text never
    // stands whole in memory: its lines are read as they are unpacked.
    //
    // What a line means is AttemptFormat.ParseLine's to say: whatever here
    // is not a line of the plain shape the recorder writes goes there as a
    // string, so both read any text the same (AttemptReaderTests).
    // ------------------------------------------------------------------
    public sealed class AttemptReader
    {
        private readonly Attempt _a = new Attempt();
        private List<string> _perf;
        private readonly RunPack _packed;
        private readonly byte[] _text;
        private int _at;
        private bool _done, _first = true;       // _first: the line a file's byte order mark stands before

        /// The run once Go is done; null with an Error.
        public Attempt Result { get; private set; }
        public string Error { get; private set; }

        /// What the run may take in memory, about. A text made for it could take twenty times its length.
        public long MaxMemory = long.MaxValue;
        private long _memory;

        /// `data`: a run's text, or that text packed, up to `max` bytes of it.
        public AttemptReader(byte[] data, int max)
        {
            if (RunPack.Is(data)) _packed = RunPack.Reading(data, max, Line);
            else _text = data;
        }

        /// The whole run at once; FormatException when it is not one.
        public static Attempt Read(byte[] data, int max)
        {
            AttemptReader r = new AttemptReader(data, max);
            r.Go(0);
            if (r.Error != null) throw new FormatException(r.Error);
            return r.Result;
        }

        /// Works for about `ms` (0 = to the end). True when done.
        public bool Go(double ms)
        {
            if (_done) return true;
            if (_packed != null)
            {
                if (!_packed.Go(ms)) return false;
                Error = _packed.Error;
            }
            else
            {
                try { if (!ReadText(ms)) return false; }
                catch (FormatException ex) { Error = ex.Message; }
            }
            _done = true;
            if (Error == null && _a.SaysEnd && !_a.EndRead) Error = AttemptFormat.CutShort;   // I-1260
            if (Error == null) Result = AttemptFormat.Finish(_a, _perf);
            if (Error == null && Result == null) Error = "not a run file";
            return true;
        }

        private bool ReadText(double ms)
        {
            long until = ms > 0 ? Stopwatch.GetTimestamp() + (long)(ms * Stopwatch.Frequency / 1000d) : long.MaxValue;
            for (int n = 1; _at < _text.Length; n++)
            {
                int end = Array.IndexOf(_text, (byte)'\n', _at);
                if (end < 0) end = _text.Length;
                Line(_text, _at, end);
                _at = end + 1;
                if ((n & 63) == 0 && until != long.MaxValue && Stopwatch.GetTimestamp() >= until) return false;
            }
            return true;
        }

        // --- a line ---------------------------------------------------------------

        private const int MostFields = 128;      // of a line read here; one with more goes the long way
        private readonly int[] _from = new int[MostFields], _to = new int[MostFields];
        private int _fields;
        private byte[] _b;
        private bool _odd;                       // a number was not of the plain shape

        /// One line, its line end not included.
        private void Line(byte[] b, int from, int to)
        {
            if (_first && to - from >= 3 && b[from] == 0xEF && b[from + 1] == 0xBB && b[from + 2] == 0xBF) from += 3;
            _first = false;
            while (from < to && Blank(b[from])) from++;
            while (to > from && Blank(b[to - 1])) to--;
            if (from == to || b[from] == '#') return;
            _b = b;
            bool numbers = Numbers(from, to);
            // At the most: a number is 4 bytes for 2 of text or more, lists have room to spare; a line read as a string has fields of its own.
            _memory += numbers ? 40 + 3L * (to - from) : 100 + 16L * (to - from);
            if (_memory > MaxMemory) throw new FormatException("a run too large to read");
            if (!numbers) AttemptFormat.ParseLine(_a, Encoding.UTF8.GetString(b, from, to - from), ref _perf);
        }

        private static bool Blank(byte c) { return c == ' ' || (c >= 9 && c <= 13); }

        /// True when the line was one of the plain kinds and is in the run now.
        private bool Numbers(int from, int to)
        {
            char k = (char)_b[from], k2 = from + 1 < to ? (char)_b[from + 1] : ' ';
            bool one = k2 == '|', two = !one && from + 2 < to && _b[from + 2] == '|';
            if (!one && !two) return false;
            if (one ? k != 's' && k != 'v' && k != 'l'
                    : k == 'a' ? _a.Anim == null || (k2 != 'k' && k2 != 'f' && k2 != 'y')
                    : k != 'x' || _a.Actors == null || (k2 != 'p' && k2 != 'k' && k2 != 'f' && k2 != 'y')) return false;
            if (!Split(from + (one ? 2 : 3), to)) return false;
            _odd = false;

            if (k == 's')
            {
                if (_fields < 5) return false;
                RunSample s;
                s.T = F(0); s.P = new Vector3(F(1), F(2), F(3)); s.Speed = F(4);
                if (_odd) return false;
                _a.Samples.Add(s);
                return true;
            }
            if (k == 'l')
            {
                if (_fields < 4) return false;
                LookSample l;
                l.T = F(0); l.Yaw = F(1); l.Pitch = F(2); l.Eye = F(3);
                if (_odd) return false;
                _a.Looks.Add(l);
                return true;
            }
            if (k == 'v')
            {
                StateSample v;
                v.T = F(0);
                v.Values = new float[_fields - 1];
                for (int i = 1; i < _fields; i++) v.Values[i - 1] = F(i);
                if (_odd) return false;
                _a.States.Add(v);
                return true;
            }
            if (k == 'a') return AnimLine(k2, 0, _a.Anim);

            int id = Whole(0);
            if (_odd || id < 0 || id >= _a.Actors.Actors.Count) return false;
            ActorTrack t = _a.Actors.Actors[id];
            if (k2 != 'p') return AnimLine(k2, 1, t.Anim);
            if (_fields < 8) return false;
            ActorPosKey p;
            p.T = F(1); p.P = new Vector3(F(2), F(3), F(4)); p.V = new Vector3(F(5), F(6), F(7));
            if (_odd) return false;
            t.Pos.Add(p);
            return true;
        }

        /// An animator's key (ak / af / ay, and xk / xf / xy after the actor's id), its time in field `at`.
        private bool AnimLine(char what, int at, AnimTrack anim)
        {
            if (_fields < at + 2) return false;
            float t = F(at);
            if (what == 'y')
            {
                if (_fields < at + 3) return false;
                AnimYawKey y;
                y.T = t; y.Yaw = F(at + 1); y.Rate = F(at + 2);
                if (_odd) return false;
                anim.AddYawKey(y);
                return true;
            }
            if (what == 'k')
            {
                AnimLayerKey k = new AnimLayerKey();
                k.T = t;
                k.Layer = Whole(at + 1);
                if (_odd || k.Layer < 0 || k.Layer >= anim.Layers) return false;
                int n = _fields - at - 2;
                bool off = n == 1 && _to[at + 2] - _from[at + 2] == 1 && _b[_from[at + 2]] == '-';
                if (!off)
                {
                    if (n != 5 && n != 10) return false;
                    int f = at + 2;
                    k.S.Hash = Whole(f); k.S.Time = F(f + 1); k.S.Rate = F(f + 2); k.S.Weight = F(f + 3); k.S.WeightRate = F(f + 4);
                    if (n == 10)
                    {
                        k.S.Next = Whole(f + 5); k.S.NextTime = F(f + 6); k.S.NextRate = F(f + 7); k.S.P = F(f + 8); k.S.PRate = F(f + 9);
                    }
                    if (_odd) return false;
                }
                anim.AddLayerKey(k);
                return true;
            }
            // Floats: all must read before any is added, or the long way would add them again.
            for (int pass = 0; pass < 2; pass++)
                for (int i = at + 1; i < _fields; i++)
                {
                    int from = _from[i], to = _to[i], eq = from, colon;
                    while (eq < to && _b[eq] != '=') eq++;
                    colon = eq;
                    while (colon < to && _b[colon] != ':') colon++;
                    if (eq == to || colon == to) return false;
                    AnimFloatKey k;
                    k.T = t; k.Index = Whole(from, eq); k.Value = F(eq + 1, colon); k.Rate = F(colon + 1, to);
                    if (_odd || k.Index < 0 || k.Index >= anim.Floats.Length) return false;
                    if (pass == 1) anim.AddFloatKey(k);
                }
            return true;
        }

        private bool Split(int from, int to)
        {
            _fields = 0;
            for (int i = from; ; i++)
            {
                if (i < to && _b[i] != '|') continue;
                if (_fields == MostFields) return false;
                _from[_fields] = from;
                _to[_fields++] = i;
                if (i >= to) return true;
                from = i + 1;
            }
        }

        private int Whole(int field) { return Whole(_from[field], _to[field]); }

        private int Whole(int from, int to)
        {
            bool minus = from < to && _b[from] == '-';
            int i = minus ? from + 1 : from;
            long v = 0;
            if (i == to || to - i > 10) { _odd = true; return 0; }
            for (; i < to; i++)
            {
                int d = _b[i] - '0';
                if (d < 0 || d > 9) { _odd = true; return 0; }
                v = v * 10 + d;
            }
            if (minus) v = -v;
            if (v < int.MinValue || v > int.MaxValue) { _odd = true; return 0; }
            return (int)v;
        }

        private float F(int field) { return F(_from[field], _to[field]); }

        /// AttemptFormat.P's plain shape: up to 13 characters, 6 decimals.
        private float F(int from, int to)
        {
            bool minus = from < to && _b[from] == '-';
            int i = minus ? from + 1 : from, first = i, dot = -1;
            if (i == to || to - i > 13) { _odd = true; return 0f; }
            long digits = 0;
            for (; i < to; i++)
            {
                int d = _b[i] - '0';
                if (d >= 0 && d <= 9) digits = digits * 10 + d;
                else if (d == '.' - '0' && dot < 0 && i > first) dot = i;
                else { _odd = true; return 0f; }
            }
            int dec = dot < 0 ? 0 : to - dot - 1;
            if (dec >= AttemptFormat.Tens.Length || (dot >= 0 && dec == 0)) { _odd = true; return 0f; }
            float f = (float)(digits / AttemptFormat.Tens[dec]);
            return minus ? -f : f;
        }
    }
}
