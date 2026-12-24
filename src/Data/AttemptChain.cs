using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A run attempt's log and its hash chain (docs/run-mode.md, phase 2:
    // anti-splice codes). Pure: the plugin writes it (Modules/RunModeModule),
    // the site replays it (site/ForestSite/Attempts) - one file, linked in.
    //
    // The log is text, one record a line. Every line before `[report]` is
    // folded into a SHA-256 chain: head = SHA256(head + line), starting
    // from SHA256 of the format line. Once a second the game adds a `step`
    // (real time, the timer, the player's position in cm), and the code
    // on screen is the first 30 bits of the head after it, as six
    // characters (Crockford base32: no I, L, O, U). Format 1 logs (before
    // T-0479) showed four (20 bits: a code repeated about six times an
    // hour, REVIEW.md item 6); they still read, with their four.
    //
    // Why it stops splicing: every code depends on everything before it,
    // the site's nonce included, so a piece of video from another attempt
    // shows codes this log cannot produce; a log made after the fact fails
    // the checkpoints the site received during the run (the head after a
    // step, about once a minute, timed by the site's clock). Nothing here
    // is secret - the format is public; the server's nonce and its clock
    // are what a cheater cannot make up.
    //
    //   forest-attempt 2            (1 = the same lines, four-character codes)
    //   attempt|a-<16 hex>          made on the PC (the link exists offline)
    //   runner|<id>|<name>
    //   plugin|<version>
    //   category|<category>
    //   spot|<segment id>|<start state hash>     (or spot|-|-)
    //   seed|<32 hex>               local randomness, so codes differ at once
    //   started|<UTC, the PC's clock - informational>
    //   step|<n>|<real ms>|<timer ms or ->|<x cm>|<y cm>|<z cm>  (or -|-|-)
    //        [|<game ms>]           the game's own clock (Time.time) since the
    //                               attempt began, less the time the plugin
    //                               itself sped up (loads, cutscene skip). The
    //                               site checks it against the real ms (T-0530).
    //                               Logs from before have no such column.
    //   nonce|<real ms>|<hex>       the site's, folded when it arrives
    //   split|<real ms>|<row>|<timer ms>
    //   flag|<real ms>|<why the attempt is not valid>
    //   move|<real ms>|<kind>|<x cm>|<y cm>|<z cm>|<what happened>   a move the
    //                               game saw (Data/MoveDetector): evidence, not a flag
    //   event|<real ms>|<timer ms or ->|<kind>|<x cm>|<y cm>|<z cm>|<what happened>
    //                               the run's audit log (Data/RunAudit): a cave
    //                               entered, items picked up, a death... never a flag
    //   load|<real ms>|<length ms>|<timer ms>   a load the game made (Data/LoadTimes):
    //                               written when it ends (real ms = its end), its
    //                               length in real time and how much of it the
    //                               timer counted - the final timer minus the
    //                               loads' timer ms is the load-removed time.
    //                               Logs from before load-removed time have none.
    //   mark|<real ms>|<timer ms>|<name>|<n>   a run mark (Data/RunMarks): a named
    //                               game event, the n-th time, with the timer at
    //                               its frame. Logs from before have none.
    //   end|<real ms>|<reason>|<final timer ms or ->
    //   [report]                    the run report, not folded (a claim)
    //   [perf]                      the performance summary (T-0953, Data/PerfSummary):
    //                               `perf` lines after the report, not folded; only when
    //                               the runner sends performance data. Replay.Perf holds
    //                               them; a reader that does not know the section sees it
    //                               as the end of the report text.
    // ------------------------------------------------------------------
    public sealed class AttemptChain
    {
        public const string FormatLine = "forest-attempt 2";
        /// Logs written before T-0479: the same lines, codes of four characters.
        public const string FormatLineV1 = "forest-attempt 1";
        public const int CodeLength = 6, CodeLengthV1 = 4;
        public const string ReportMarker = "[report]";
        public const string PerfMarker = "[perf]";
        public const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
        public const string NoCode = "------";

        private readonly SHA256 _sha = SHA256.Create();
        private readonly StringBuilder _text = new StringBuilder(4096);
        private byte[] _head;

        public AttemptChain()
        {
            _head = _sha.ComputeHash(Encoding.UTF8.GetBytes(FormatLine));
            _text.Append(FormatLine).Append('\n');
            Code = NoCode;
        }

        /// Steps so far (the last step's number).
        public int Steps { get; private set; }

        /// The code after the last step (NoCode before the first).
        public string Code { get; private set; }

        /// Real time of the last record, ms since the attempt started.
        public long LastMs { get; private set; }

        public bool Ended { get; private set; }

        /// The head after the last line, lowercase hex.
        public string Head { get { return Hex(_head); } }
        /// The same as bytes, never written to again: a new array each line.
        public byte[] HeadBytes { get { return _head; } }

        /// The log so far (folded lines only).
        public string Text { get { return _text.ToString(); } }

        /// The whole log as it is uploaded: the chain lines, the marker, the report.
        public static string WithReport(string chainText, string report)
        {
            return chainText + ReportTail(report);
        }

        /// The same with a performance section after the report (perf = PerfSummary.Write(), "" = none).
        public static string WithReport(string chainText, string report, string perf)
        {
            return chainText + ReportTail(report, perf);
        }

        /// What follows the chain lines in the whole log: the marker, then the report.
        public static string ReportTail(string report)
        {
            return ReportMarker + "\n" + (report ?? "");
        }

        /// The log without its [perf] section (it follows the chained lines and the report, so
        /// the chain is unchanged); the same text when it has none.
        public static string StripPerf(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string mark = "\n" + PerfMarker + "\n";
            int at = text.IndexOf(mark, StringComparison.Ordinal);
            return at < 0 ? text : text.Substring(0, at + 1);
        }

        /// ... and, when there is a summary, the [perf] marker and its lines after the report.
        public static string ReportTail(string report, string perf)
        {
            string tail = ReportTail(report);
            if (string.IsNullOrEmpty(perf)) return tail;
            if (!tail.EndsWith("\n")) tail += "\n";
            return tail + PerfMarker + "\n" + perf;
        }

        /// An open log left by a game that closed mid-attempt, as it is sent.
        /// A file from before the report got its own file already holds the
        /// marker and the report: sent as it is, never a second marker.
        public static string Recovered(string openText, string savedReport)
        {
            if (openText.StartsWith(ReportMarker + "\n") || openText.Contains("\n" + ReportMarker + "\n")
                || openText.EndsWith("\n" + ReportMarker))
                return openText;
            return WithReport(openText, savedReport);
        }

        /// The part of the log from a cursor on (what an appender has not written yet).
        public string TextFrom(int start)
        {
            if (start < 0) start = 0;
            if (start >= _text.Length) return "";
            return _text.ToString(start, _text.Length - start);
        }

        // --- writing -------------------------------------------------------

        public void Header(string attemptId, string runnerId, string runnerName, string plugin, string category,
                           string spotId, string spotState, string seed, DateTime startedUtc)
        {
            Add("attempt|" + Clean(attemptId));
            Add("runner|" + Clean(runnerId) + "|" + Clean(runnerName));
            Add("plugin|" + Clean(plugin));
            Add("category|" + Clean(category));
            Add("spot|" + Dash(spotId) + "|" + Dash(spotState));
            Add("seed|" + Clean(seed));
            Add("started|" + startedUtc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));
        }

        /// One step: `timerMs` < 0 = no timer running; `hasPos` false = no
        /// player (a load). Returns the new code.
        public string Step(long realMs, long timerMs, bool hasPos, float x, float y, float z, long gameMs = -1)
        {
            int n = Steps + 1;
            StringBuilder sb = new StringBuilder(64);
            sb.Append("step|").Append(n.ToString(CultureInfo.InvariantCulture)).Append('|')
              .Append(realMs.ToString(CultureInfo.InvariantCulture)).Append('|').Append(Ms(timerMs)).Append('|');
            if (hasPos) sb.Append(Cm(x)).Append('|').Append(Cm(y)).Append('|').Append(Cm(z));
            else sb.Append("-|-|-");
            if (gameMs >= 0) sb.Append('|').Append(gameMs.ToString(CultureInfo.InvariantCulture));
            Add(sb.ToString());
            Steps = n;
            LastMs = realMs;
            Code = CodeOf(_head);
            return Code;
        }

        public void Nonce(long realMs, string nonce)
        {
            LastMs = realMs;
            Add("nonce|" + realMs.ToString(CultureInfo.InvariantCulture) + "|" + Clean(nonce));
        }

        public void Split(long realMs, int row, long timerMs)
        {
            LastMs = realMs;
            Add("split|" + realMs.ToString(CultureInfo.InvariantCulture) + "|" + row.ToString(CultureInfo.InvariantCulture) + "|" + Ms(timerMs));
        }

        public void Flag(long realMs, string why)
        {
            LastMs = realMs;
            Add("flag|" + realMs.ToString(CultureInfo.InvariantCulture) + "|" + Clean(why));
        }

        /// A move the game saw (Data/MoveDetector kinds) - a verifier's lead,
        /// never a reason the attempt is not valid.
        public void Move(long realMs, string kind, bool hasPos, float x, float y, float z, string detail)
        {
            LastMs = realMs;
            Add("move|" + realMs.ToString(CultureInfo.InvariantCulture) + "|" + Dash(kind) + "|" +
                (hasPos ? Cm(x) + "|" + Cm(y) + "|" + Cm(z) : "-|-|-") + "|" + Clean(detail));
        }

        /// Something that happened in the run (Data/RunAudit kinds) - the
        /// audit log the attempt page's timeline shows. Like a move, never a
        /// reason the attempt is not valid.
        public void Event(long realMs, long timerMs, string kind, bool hasPos, float x, float y, float z, string detail)
        {
            LastMs = realMs;
            Add("event|" + realMs.ToString(CultureInfo.InvariantCulture) + "|" + Ms(timerMs) + "|" + Dash(kind) + "|" +
                (hasPos ? Cm(x) + "|" + Cm(y) + "|" + Cm(z) : "-|-|-") + "|" + Clean(detail));
        }

        /// A run mark (Data/RunMarks): the n-th `name` at this frame.
        public void Mark(long realMs, long timerMs, string name, int n)
        {
            LastMs = realMs;
            Add("mark|" + realMs.ToString(CultureInfo.InvariantCulture) + "|" + Ms(timerMs) + "|" + Clean(name) + "|" +
                n.ToString(CultureInfo.InvariantCulture));
        }

        /// A load that ended at `realMs`: `lengthMs` of real time, `timedMs`
        /// of it on the run's timer (0 = no timer ran).
        public void Load(long realMs, long lengthMs, long timedMs)
        {
            if (lengthMs < 0) lengthMs = 0;
            if (lengthMs > realMs) lengthMs = realMs;
            if (timedMs < 0) timedMs = 0;
            LastMs = realMs;
            Add("load|" + realMs.ToString(CultureInfo.InvariantCulture) + "|" + lengthMs.ToString(CultureInfo.InvariantCulture) + "|" +
                timedMs.ToString(CultureInfo.InvariantCulture));
        }

        public void End(long realMs, string reason, long finalTimerMs)
        {
            if (Ended) return;
            LastMs = realMs;
            Add("end|" + realMs.ToString(CultureInfo.InvariantCulture) + "|" + Clean(reason) + "|" + Ms(finalTimerMs));
            Ended = true;
        }

        private void Add(string line)
        {
            _head = Fold(_sha, _head, line);
            _text.Append(line).Append('\n');
        }

        // --- the chain -------------------------------------------------------

        public static byte[] Fold(HashAlgorithm sha, byte[] head, string line)
        {
            byte[] l = Encoding.UTF8.GetBytes(line);
            byte[] buf = new byte[head.Length + l.Length];
            Buffer.BlockCopy(head, 0, buf, 0, head.Length);
            Buffer.BlockCopy(l, 0, buf, head.Length, l.Length);
            return sha.ComputeHash(buf);
        }

        /// The first 30 bits of a head as six characters.
        public static string CodeOf(byte[] head)
        {
            return CodeOf(head, CodeLength);
        }

        /// The first 5 x `length` bits of a head (4 or 6 characters: 20 or 30
        /// bits), the top bits first.
        public static string CodeOf(byte[] head, int length)
        {
            long bits = ((long)head[0] << 24) | ((long)head[1] << 16) | ((long)head[2] << 8) | head[3];   // 32 bits
            bits >>= 32 - 5 * length;
            char[] c = new char[length];
            for (int i = length - 1; i >= 0; i--) { c[i] = Alphabet[(int)(bits & 31)]; bits >>= 5; }
            return new string(c);
        }

        /// A code as typed by a person: upper case, I/L -> 1, O -> 0, spaces
        /// and dashes dropped (Crockford's reading rules). Null if it is not
        /// four or six valid characters (a format 1 log's or a newer one's).
        public static string NormaliseCode(string typed)
        {
            if (typed == null) return null;
            StringBuilder sb = new StringBuilder(6);
            for (int i = 0; i < typed.Length; i++)
            {
                char c = char.ToUpperInvariant(typed[i]);
                if (c == ' ' || c == '-') continue;
                if (c == 'I' || c == 'L') c = '1';
                else if (c == 'O') c = '0';
                if (Alphabet.IndexOf(c) < 0) return null;
                sb.Append(c);
            }
            return sb.Length == CodeLengthV1 || sb.Length == CodeLength ? sb.ToString() : null;
        }

        public static string Hex(byte[] b)
        {
            StringBuilder sb = new StringBuilder(b.Length * 2);
            for (int i = 0; i < b.Length; i++) sb.Append(b[i].ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        /// Random hex from the OS's generator (the seed, attempt ids).
        public static string RandomHex(int bytes)
        {
            byte[] b = new byte[bytes];
            RandomNumberGenerator.Create().GetBytes(b);   // not IDisposable on net35
            return Hex(b);
        }

        public static string NewAttemptId() { return "a-" + RandomHex(8); }

        /// `a-` + 16 hex digits.
        public static bool IsAttemptId(string id)
        {
            if (id == null || id.Length != 18 || !id.StartsWith("a-", StringComparison.Ordinal)) return false;
            for (int i = 2; i < id.Length; i++)
                if (!Uri.IsHexDigit(id[i]) || char.IsUpper(id[i])) return false;
            return true;
        }

        private static string Ms(long ms) { return ms < 0 ? "-" : ms.ToString(CultureInfo.InvariantCulture); }
        private static string Cm(float v) { return ((long)Math.Round(v * 100.0)).ToString(CultureInfo.InvariantCulture); }
        private static string Dash(string s) { s = Clean(s); return s.Length == 0 ? "-" : s; }

        public static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++) sb.Append(s[i] == '|' || s[i] < ' ' ? ' ' : s[i]);
            return sb.ToString().Trim();
        }

        // --- replay (the site) ------------------------------------------------

        public sealed class StepInfo
        {
            public int N;
            public long RealMs;
            public long TimerMs;   // -1 = no timer
            public long GameMs = -1;   // the game's clock, -1 = the log has none
            public string Head;    // hex, after this step
            public string Code;
        }

        /// A `split` line: the checkpoint row the timer reached and its time.
        public sealed class SplitInfo
        {
            public long RealMs;
            public int Row;
            public long TimerMs;   // -1 = no timer
        }

        public sealed class MoveInfo
        {
            public long RealMs;
            public string Kind;
            public bool HasPos;
            public double X, Y, Z;   // metres
            public string Detail;
        }

        public sealed class EventInfo
        {
            public long RealMs;
            public long TimerMs;     // -1 = no timer
            public string Kind;
            public bool HasPos;
            public double X, Y, Z;   // metres
            public string Detail;
        }

        public sealed class LoadInfo
        {
            public long RealMs;      // the load's end
            public long LengthMs;    // real time
            public long TimedMs;     // of it on the run's timer
        }

        public sealed class Replay
        {
            public string Error;    // null = the log reads
            public int CodeLength = AttemptChain.CodeLength;   // 4 for a format 1 log
            public string AttemptId = "", RunnerId = "", RunnerName = "", Plugin = "", Category = "";
            public string SpotId = "", SpotState = "", Seed = "", Started = "";
            public string Nonce;    // null = none folded
            public long NonceMs = -1;
            public readonly List<StepInfo> Steps = new List<StepInfo>();
            public readonly List<string> Flags = new List<string>();
            public int Splits;
            /// The `split` lines, in order (Splits = their count).
            public readonly List<SplitInfo> SplitLines = new List<SplitInfo>();
            public bool Ended;
            public string EndReason = "";
            public long EndMs = -1, FinalTimerMs = -1;
            public string Report = "";
            /// The `[perf]` section after the report: PerfSummary lines, "" = none.
            public string Perf = "";
            public string FinalHead = "";

            /// The step with number n, or null.
            public StepInfo Step(int n) { return n >= 1 && n <= Steps.Count ? Steps[n - 1] : null; }

            /// Moves the game saw (`move` lines), in order.
            public readonly List<MoveInfo> Moves = new List<MoveInfo>();

            /// The audit log (`event` lines), in order. None in a log from
            /// before the audit log - it still reads.
            public readonly List<EventInfo> Events = new List<EventInfo>();

            /// Real time the log covers: its last record.
            public long LastMs;

            /// The run marks (`mark` lines), in order. None in a log from
            /// before run marks - it still reads.
            public readonly List<RunMark> Marks = new List<RunMark>();

            /// The loads (`load` lines), in order. None in a log from before
            /// load-removed time - it still reads.
            public readonly List<LoadInfo> Loads = new List<LoadInfo>();

            /// The loads' time on the timer, ms.
            public long LoadTimedMs
            {
                get { long t = 0; for (int i = 0; i < Loads.Count; i++) t += Loads[i].TimedMs; return t; }
            }

            /// The final timer with the loads taken out; -1 = no final timer.
            public long LrtMs
            {
                get { return FinalTimerMs < 0 ? -1 : Math.Max(0L, FinalTimerMs - LoadTimedMs); }
            }
        }

        /// Reads a log and recomputes its chain. Strict: an unknown or
        /// out-of-order line is an error, so a hand-edited log does not read
        /// as a short one.
        public static Replay Read(string text)
        {
            Replay r = new Replay();
            if (string.IsNullOrEmpty(text)) { r.Error = "empty"; return r; }
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines[0] != FormatLine && lines[0] != FormatLineV1) { r.Error = "not an attempt log (first line)"; return r; }
            r.CodeLength = lines[0] == FormatLineV1 ? CodeLengthV1 : CodeLength;

            using (SHA256 sha = SHA256.Create())
            {
                byte[] head = sha.ComputeHash(Encoding.UTF8.GetBytes(lines[0]));
                bool inSteps = false;
                long last = 0;
                for (int i = 1; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (line == ReportMarker)
                    {
                        int end = lines.Length;
                        for (int k = i + 1; k < lines.Length; k++)
                            if (lines[k] == PerfMarker) { end = k; break; }
                        r.Report = string.Join("\n", lines, i + 1, end - i - 1).TrimEnd('\n');
                        if (end < lines.Length) r.Perf = string.Join("\n", lines, end + 1, lines.Length - end - 1).TrimEnd('\n');
                        break;
                    }
                    if (line.Length == 0)
                    {
                        if (i == lines.Length - 1) break;
                        r.Error = "an empty line at " + (i + 1); return r;
                    }
                    if (r.Ended) { r.Error = "a line after end (line " + (i + 1) + ")"; return r; }

                    string[] p = line.Split('|');
                    string kind = p[0];
                    head = Fold(sha, head, line);
                    long ms;
                    switch (kind)
                    {
                        case "attempt": case "runner": case "plugin": case "category": case "spot": case "seed": case "started":
                            if (inSteps) { r.Error = kind + " after the first step (line " + (i + 1) + ")"; return r; }
                            if (!ReadHeader(r, kind, p)) { r.Error = "bad " + kind + " line"; return r; }
                            break;
                        case "step":
                        {
                            int n; long timer;
                            if ((p.Length != 7 && p.Length != 8) || !int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ||
                                !Long(p[2], out ms) || !OptLong(p[3], out timer) || !Pos(p[4]) || !Pos(p[5]) || !Pos(p[6]))
                            { r.Error = "bad step at line " + (i + 1); return r; }
                            long game = -1;
                            if (p.Length == 8 && (!Long(p[7], out game) || game < 0)) { r.Error = "bad step at line " + (i + 1); return r; }
                            if (n != r.Steps.Count + 1) { r.Error = "step " + n + " out of order (line " + (i + 1) + ")"; return r; }
                            if (ms < last) { r.Error = "time goes backwards at step " + n; return r; }
                            if (!inSteps && r.AttemptId.Length == 0) { r.Error = "no attempt line before the steps"; return r; }
                            inSteps = true;
                            last = ms;
                            StepInfo s = new StepInfo();
                            s.N = n; s.RealMs = ms; s.TimerMs = timer; s.GameMs = game; s.Head = Hex(head); s.Code = CodeOf(head, r.CodeLength);
                            r.Steps.Add(s);
                            break;
                        }
                        case "nonce":
                            if (p.Length != 3 || !Long(p[1], out ms) || p[2].Length == 0) { r.Error = "bad nonce line"; return r; }
                            if (r.Nonce != null) { r.Error = "two nonce lines"; return r; }
                            if (ms < last) { r.Error = "time goes backwards at the nonce"; return r; }
                            last = ms; r.Nonce = p[2]; r.NonceMs = ms;
                            break;
                        case "split":
                        {
                            int row; long timer;
                            if (p.Length != 4 || !Long(p[1], out ms) || !int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out row) ||
                                !OptLong(p[3], out timer)) { r.Error = "bad split line"; return r; }
                            if (ms < last) { r.Error = "time goes backwards at a split"; return r; }
                            last = ms; r.Splits++;
                            SplitInfo sp = new SplitInfo();
                            sp.RealMs = ms; sp.Row = row; sp.TimerMs = timer;
                            r.SplitLines.Add(sp);
                            break;
                        }
                        case "flag":
                            if (p.Length != 3 || !Long(p[1], out ms)) { r.Error = "bad flag line"; return r; }
                            if (ms < last) { r.Error = "time goes backwards at a flag"; return r; }
                            last = ms; r.Flags.Add(p[2]);
                            break;
                        case "move":
                        {
                            if (p.Length != 7 || !Long(p[1], out ms) || p[2].Length == 0 || !Pos(p[3]) || !Pos(p[4]) || !Pos(p[5]))
                            { r.Error = "bad move line"; return r; }
                            if (ms < last) { r.Error = "time goes backwards at a move"; return r; }
                            last = ms;
                            MoveInfo mv = new MoveInfo();
                            mv.RealMs = ms; mv.Kind = p[2]; mv.Detail = p[6];
                            mv.HasPos = p[3] != "-" && p[4] != "-" && p[5] != "-";
                            if (mv.HasPos) { mv.X = Metres(p[3]); mv.Y = Metres(p[4]); mv.Z = Metres(p[5]); }
                            r.Moves.Add(mv);
                            break;
                        }
                        case "event":
                        {
                            long timer;
                            if (p.Length != 8 || !Long(p[1], out ms) || !OptLong(p[2], out timer) || p[3].Length == 0 ||
                                !Pos(p[4]) || !Pos(p[5]) || !Pos(p[6]))
                            { r.Error = "bad event line at line " + (i + 1); return r; }
                            if (ms < last) { r.Error = "time goes backwards at an event (line " + (i + 1) + ")"; return r; }
                            last = ms;
                            EventInfo ev = new EventInfo();
                            ev.RealMs = ms; ev.TimerMs = timer; ev.Kind = p[3]; ev.Detail = p[7];
                            ev.HasPos = p[4] != "-" && p[5] != "-" && p[6] != "-";
                            if (ev.HasPos) { ev.X = Metres(p[4]); ev.Y = Metres(p[5]); ev.Z = Metres(p[6]); }
                            r.Events.Add(ev);
                            break;
                        }
                        case "mark":
                        {
                            long timer; int n;
                            if (p.Length != 5 || !Long(p[1], out ms) || !Long(p[2], out timer) || p[3].Length == 0 ||
                                !int.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1)
                            { r.Error = "bad mark line at line " + (i + 1); return r; }
                            if (ms < last) { r.Error = "time goes backwards at a mark (line " + (i + 1) + ")"; return r; }
                            last = ms;
                            RunMark mk;
                            mk.RealMs = ms; mk.TimerMs = timer; mk.Name = p[3]; mk.N = n;
                            r.Marks.Add(mk);
                            break;
                        }
                        case "load":
                        {
                            long length, timed;
                            if (p.Length != 4 || !Long(p[1], out ms) || !Long(p[2], out length) || !Long(p[3], out timed) || length > ms)
                            { r.Error = "bad load line at line " + (i + 1); return r; }
                            if (ms < last) { r.Error = "time goes backwards at a load (line " + (i + 1) + ")"; return r; }
                            last = ms;
                            LoadInfo ld = new LoadInfo();
                            ld.RealMs = ms; ld.LengthMs = length; ld.TimedMs = timed;
                            r.Loads.Add(ld);
                            break;
                        }
                        case "end":
                        {
                            long timer;
                            if (p.Length != 4 || !Long(p[1], out ms) || !OptLong(p[3], out timer)) { r.Error = "bad end line"; return r; }
                            if (ms < last) { r.Error = "time goes backwards at the end"; return r; }
                            last = ms; r.Ended = true; r.EndMs = ms; r.EndReason = p[2]; r.FinalTimerMs = timer;
                            break;
                        }
                        default:
                            r.Error = "unknown line '" + kind + "' (line " + (i + 1) + ")";
                            return r;
                    }
                }
                r.LastMs = last;
                r.FinalHead = Hex(head);
            }
            if (r.AttemptId.Length == 0) r.Error = "no attempt line";
            return r;
        }

        private static bool ReadHeader(Replay r, string kind, string[] p)
        {
            switch (kind)
            {
                case "attempt": if (p.Length != 2 || r.AttemptId.Length > 0) return false; r.AttemptId = p[1]; return true;
                case "runner": if (p.Length != 3) return false; r.RunnerId = p[1]; r.RunnerName = p[2]; return true;
                case "plugin": if (p.Length != 2) return false; r.Plugin = p[1]; return true;
                case "category": if (p.Length != 2) return false; r.Category = p[1]; return true;
                case "spot": if (p.Length != 3) return false; r.SpotId = p[1] == "-" ? "" : p[1]; r.SpotState = p[2] == "-" ? "" : p[2]; return true;
                case "seed": if (p.Length != 2) return false; r.Seed = p[1]; return true;
                case "started": if (p.Length != 2) return false; r.Started = p[1]; return true;
            }
            return false;
        }

        private static bool Long(string s, out long v)
        {
            return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v >= 0;
        }

        private static bool OptLong(string s, out long v)
        {
            if (s == "-") { v = -1; return true; }
            return Long(s, out v);
        }

        private static double Metres(string cm)
        {
            return long.Parse(cm, NumberStyles.Integer, CultureInfo.InvariantCulture) / 100.0;
        }

        private static bool Pos(string s)
        {
            long v;
            return s == "-" || long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
        }
    }

    /// A log file grown by appended lines on a stream kept open, so an
    /// attempt does not rewrite its whole log every few seconds. A log cut
    /// off anywhere (a crash) still reads: AttemptChain.Read takes lines
    /// without an end and without the report. A failed write closes the
    /// stream; the next Sync rewrites the file whole from the chain once
    /// (never the same lines twice), then goes on appending.
    public sealed class AppendLog : IDisposable
    {
        private readonly Func<string, System.IO.Stream> _open;
        private System.IO.Stream _fs;
        private int _written;
        private bool _broken;

        public AppendLog(string path) : this(path, OpenFile) { }

        /// `open` makes the stream (it must create / truncate the file).
        public AppendLog(string path, Func<string, System.IO.Stream> open)
        {
            FilePath = path;
            _open = open;
        }

        public string FilePath { get; private set; }

        private static System.IO.Stream OpenFile(string path)
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            return new System.IO.FileStream(path, System.IO.FileMode.Create, System.IO.FileAccess.Write, System.IO.FileShare.ReadWrite);
        }

        /// Writes what the chain has added since the last call.
        public void Sync(AttemptChain chain)
        {
            int from = _written;
            if (_broken) { Close(); from = 0; }   // the file may hold a partial write: start it again
            string add = chain.TextFrom(from);
            if (add.Length == 0 && !_broken) return;
            Write(add);
            _written = from + add.Length;
            _broken = false;
        }

        /// The end: the last lines, then the marker and the report (the same
        /// text as AttemptChain.WithReport), and the stream is closed.
        public void Finish(AttemptChain chain, string report)
        {
            Finish(chain, report, "");
        }

        /// ... with the performance section after the report ("" = none).
        public void Finish(AttemptChain chain, string report, string perf)
        {
            try
            {
                Sync(chain);
                Write(AttemptChain.ReportTail(report, perf));
            }
            finally { Close(); }
        }

        private void Write(string text)
        {
            try
            {
                if (_fs == null) _fs = _open(FilePath);
                byte[] b = new UTF8Encoding(false).GetBytes(text);
                _fs.Write(b, 0, b.Length);
                _fs.Flush();
            }
            catch (Exception)
            {
                _broken = true;
                Close();
                throw;
            }
        }

        private void Close()
        {
            if (_fs != null) { try { _fs.Dispose(); } catch (Exception) { } _fs = null; }
        }

        public void Dispose()
        {
            Close();
        }
    }
}
