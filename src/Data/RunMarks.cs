using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    /// One run mark: a named game event and the run timer at its frame.
    public struct RunMark
    {
        public long RealMs;     // the attempt's real clock; -1 = not known (read from marks.txt)
        public long TimerMs;    // the run timer at that frame
        public string Name;     // the specific event name: cave-enter-cave06
        public int N;           // which time this name happened, 1 = the first
    }

    // ------------------------------------------------------------------
    // Run marks (T-0644, T-0536 slice 3): every nameable game event of an
    // official run with the run timer at that frame, so any split list can
    // be read against the run later (TimeOf).
    //
    // Only the specific names are marks: cave-enter-<cave>, clothing-<id>,
    // built-<structure>... The general companion (cave-enter, built,
    // kill-animal) is another name for the same occurrence and is not.
    //
    // Pure, shared by the plugin (Modules/RunModeModule.Audit writes them,
    // Data/AttemptChain stores them as `mark` lines) and the site (reads
    // them back for GET /api/attempts/<id>/marks.txt). The text:
    //
    //   forest-marks 1
    //   <name>|<n>|<timer ms>        one line a mark, in the order they happened
    // ------------------------------------------------------------------
    public sealed class RunMarkLog
    {
        /// At most this many marks in one run; the rest are not kept.
        public const int Cap = 1000;

        private readonly List<RunMark> _marks = new List<RunMark>();
        private readonly Dictionary<string, int> _count = new Dictionary<string, int>();

        public IList<RunMark> Marks { get { return _marks; } }
        public int Count { get { return _marks.Count; } }

        /// Marks refused for the cap.
        public int Dropped { get; private set; }

        public void Clear() { _marks.Clear(); _count.Clear(); Dropped = 0; }

        /// A game event while the clock runs (`timerMs` >= 0): kept when its
        /// name is a mark and the cap allows. `mark` is the one made.
        public bool Add(long realMs, long timerMs, string name, out RunMark mark)
        {
            mark = default(RunMark);
            if (timerMs < 0 || !RunMarks.IsMark(name)) return false;
            if (_marks.Count >= Cap) { Dropped++; return false; }
            int n;
            _count.TryGetValue(name, out n);
            n++;
            _count[name] = n;
            mark.RealMs = realMs; mark.TimerMs = timerMs; mark.Name = name; mark.N = n;
            _marks.Add(mark);
            return true;
        }
    }

    public static class RunMarks
    {
        public const string FormatLine = "forest-marks 1";

        // Names that are a mark as they are.
        private static readonly string[] Exact =
        {
            "red-elevator", "timmy-pickup", "megan-transform", "megan-pickup", "megan-to-machine",
            "end-button", "end-button-crash", "end-button-shutdown", "shark-ragdoll",
        };

        // Names that are a mark with something after the dash.
        private static readonly string[] Prefixes =
        {
            "cave-enter-", "cave-exit-", "clothing-", "passenger-", "item-", "keycard-door-",
            "story-", "built-", "crafted-", "kill-",
        };

        // Prefixed names that are the general companion, not a mark.
        private static readonly string[] Companions = { "kill-enemy", "kill-animal" };

        /// True for the specific event names a run records as marks.
        public static bool IsMark(string name)
        {
            if (string.IsNullOrEmpty(name) || name.IndexOf('|') >= 0 || name.IndexOf('\n') >= 0) return false;
            for (int i = 0; i < Exact.Length; i++) if (name == Exact[i]) return true;
            for (int i = 0; i < Companions.Length; i++) if (name == Companions[i]) return false;
            for (int i = 0; i < Prefixes.Length; i++)
                if (name.Length > Prefixes[i].Length && name.StartsWith(Prefixes[i], StringComparison.Ordinal)) return true;
            return false;
        }

        /// The timer (ms) at the n-th time `name` happened (1 = the first),
        /// or -1 when the run has no such mark.
        public static long TimeOf(IList<RunMark> marks, string name, int n)
        {
            if (marks == null || n < 1) return -1;
            for (int i = 0; i < marks.Count; i++)
                if (marks[i].N == n && marks[i].Name == name) return marks[i].TimerMs;
            return -1;
        }

        /// The marks.txt text.
        public static string Format(IList<RunMark> marks)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(FormatLine).Append('\n');
            if (marks != null)
                for (int i = 0; i < marks.Count; i++)
                    sb.Append(marks[i].Name).Append('|').Append(marks[i].N.ToString(CultureInfo.InvariantCulture)).Append('|')
                      .Append(marks[i].TimerMs.ToString(CultureInfo.InvariantCulture)).Append('\n');
            return sb.ToString();
        }

        /// Reads marks.txt text; null when it is not one (the first line, a
        /// line that does not read, a name that is not a mark, past the cap).
        public static List<RunMark> Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines[0] != FormatLine) return null;
            List<RunMark> list = new List<RunMark>();
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Length == 0) { if (i == lines.Length - 1) break; return null; }
                string[] p = lines[i].Split('|');
                int n; long t;
                if (p.Length != 3 || !IsMark(p[0]) ||
                    !int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1 ||
                    !long.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out t) || t < 0) return null;
                if (list.Count >= RunMarkLog.Cap) return null;
                RunMark m;
                m.RealMs = -1; m.TimerMs = t; m.Name = p[0]; m.N = n;
                list.Add(m);
            }
            return list;
        }
    }
}
