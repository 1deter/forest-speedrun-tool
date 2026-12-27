using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The longest frames of one action (a WATCH, T-2614), each with what
    // was timed in it and what nothing here timed. A part is added in the
    // frame it runs in; the frame's length is known one frame later.
    // ------------------------------------------------------------------
    public sealed class SlowFrames
    {
        public const int Kept = 3;
        public const float LongMs = 50f;      // shorter ones are not told of
        private const double PartMs = 2.0;    // smaller parts are told as one

        private sealed class Frame
        {
            public int Number = -1;
            public float Ms;
            public string Stage = "", Phases = "";
            public int CleanUps;
            public bool Open;   // only Before told of it: its stage is still to come
            public readonly List<string> Names = new List<string>();
            public readonly List<double> Took = new List<double>();
            public readonly List<int> Cleaned = new List<int>();
        }

        private Frame _now = new Frame(), _before = new Frame();
        private readonly List<Frame> _long = new List<Frame>();   // the longest first
        private int _count, _first;

        public string Stage = "";
        /// How many frames of LongMs or more there were.
        public int Count { get { return _count; } }

        /// `frame`: the one the action began in; those before it are none of its.
        public void Begin(string stage, int frame)
        {
            _first = frame;
            _now = new Frame();
            _before = new Frame();
            _long.Clear();
            _count = 0;
            Stage = stage;
        }

        /// `began`: the frame its time runs from. One that waited for another frame says nothing of this one: what ran
        /// here before it is anybody's. `cleanUps`: memory clean-ups that fell in it.
        public void Add(int frame, int began, string name, double ms, int cleanUps)
        {
            if (began != frame) return;
            Part(At(frame), name, ms, cleanUps);
        }

        /// What the frame had done before the action began in it. It says nothing of what the action is at.
        public void Before(int frame, string name, double ms, int cleanUps)
        {
            Frame f = At(frame);
            Part(f, name, ms, cleanUps);
            f.Open = true;
        }

        private static void Part(Frame f, string name, double ms, int cleanUps)
        {
            int i = f.Names.IndexOf(name);
            if (i < 0)
            {
                i = f.Names.Count;
                f.Names.Add(name);
                f.Took.Add(0.0);
                f.Cleaned.Add(0);
            }
            f.Took[i] += ms;
            f.Cleaned[i] += cleanUps;
        }

        // The bucket of a frame, the one before it still kept.
        private Frame At(int frame)
        {
            if (_now.Number == frame)
            {
                if (_now.Open) { _now.Open = false; _now.Stage = Stage; }
                return _now;
            }
            Frame f = _before;
            _before = _now;
            _now = f;
            f.Number = frame;
            f.Stage = Stage;
            f.Open = false;
            f.Names.Clear();
            f.Took.Clear();
            f.Cleaned.Clear();
            return f;
        }

        /// That frame took this long; true when it is one of the longest so far (ask for its phases then: Phases).
        public bool Close(int frame, float ms, int cleanUps)
        {
            if (ms < LongMs || frame < _first) return false;
            _count++;
            if (_long.Count == Kept && ms <= _long[Kept - 1].Ms) return false;
            Frame from = _now.Number == frame ? _now : _before.Number == frame ? _before : null;
            Frame f = new Frame();
            f.Number = frame;
            f.Ms = ms;
            f.CleanUps = cleanUps;
            f.Stage = from != null && !from.Open ? from.Stage : Stage;
            if (from != null)
            {
                f.Names.AddRange(from.Names);
                f.Took.AddRange(from.Took);
                f.Cleaned.AddRange(from.Cleaned);
            }
            int at = _long.Count;
            while (at > 0 && _long[at - 1].Ms < ms) at--;
            _long.Insert(at, f);
            if (_long.Count > Kept) _long.RemoveAt(Kept);
            return true;
        }

        public void Phases(int frame, string text)
        {
            for (int i = 0; i < _long.Count; i++) if (_long[i].Number == frame) _long[i].Phases = text;
        }

        /// "424 ms (frame 812, the copies are made; scripts 390, ...): inventory 172 (memory clean-up), ..., not timed 90; ..." or "" with none.
        public string Describe()
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < _long.Count; i++)
            {
                Frame f = _long[i];
                if (i > 0) sb.Append("; ");
                sb.Append(Ms(f.Ms)).Append(" ms (frame ").Append(f.Number.ToString(CultureInfo.InvariantCulture)).Append(", ").Append(f.Stage);
                if (f.Phases.Length > 0) sb.Append(", ").Append(f.Phases);
                if (f.CleanUps > 0) sb.Append(", ").Append(f.CleanUps.ToString(CultureInfo.InvariantCulture)).Append(" memory clean-up(s)");
                sb.Append("): ");
                double sum = 0.0, small = 0.0;
                bool[] told = new bool[f.Names.Count];
                while (true)
                {
                    int most = -1;
                    for (int k = 0; k < told.Length; k++) if (!told[k] && f.Took[k] >= PartMs && (most < 0 || f.Took[k] > f.Took[most])) most = k;
                    if (most < 0) break;
                    told[most] = true;
                    sum += f.Took[most];
                    sb.Append(f.Names[most]).Append(' ').Append(Ms(f.Took[most])).Append(f.Cleaned[most] > 0 ? " (memory clean-up)" : "").Append(", ");
                }
                for (int k = 0; k < told.Length; k++) if (!told[k]) small += f.Took[k];
                if (small >= 0.5) sb.Append("small parts ").Append(Ms(small)).Append(", ");
                sb.Append("not timed ").Append(Ms(System.Math.Max(0.0, f.Ms - sum - small)));
            }
            return sb.ToString();
        }

        private static string Ms(double v) { return v.ToString("0", CultureInfo.InvariantCulture); }
    }
}
