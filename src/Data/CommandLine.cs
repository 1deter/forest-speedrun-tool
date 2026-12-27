using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The typed command line's pure half (T-1441; mock docs/mocks/
    // T-0713-command-line.html rev 2): what a command is, and how a line of
    // text reads - its words, what is wrong with each, what is still missing
    // and what could stand where the caret is.
    //
    //   give rope 2; give "plane axe"     several commands, `;` between them
    //   bind F6 spot Labskip; heal        bind and alias take the rest whole
    //
    // A module declares a CommandDef (Core/CommandSet); the typing itself is
    // Data/CommandSession, running a line Data/CommandRunner. No Unity types.
    // ------------------------------------------------------------------

    /// One thing an argument can be, with grey words at its right (its value now, a time).
    public sealed class CommandValue
    {
        public readonly string Text, Info;
        public CommandValue(string text, string info) { Text = text ?? ""; Info = info ?? ""; }
    }

    /// Pick: one of Values. Number: Min..Max. Coord: a number, or ~ for here. Text: the rest of the
    /// command as typed. Word: one word of the runner's own (Check says what is wrong). Line: commands.
    public enum ArgKind { Pick, Number, Coord, Text, Word, Line }

    public sealed class CommandArg
    {
        public string Name = "";
        /// Short words under the line while it is typed.
        public string Hint = "";
        public ArgKind Kind;
        public bool Optional;
        public Func<List<CommandValue>> Values;
        public float Min, Max;
        public bool Whole;
        /// A Pick that also takes a number Min..Max (an hour).
        public bool OrNumber;
        /// The value it has now ("" unknown).
        public string Now = "";
        /// A Pick's words when nothing matches (null: No <name> "x").
        public string NoMatch;
        /// A Word's fault, or a Pick's in place of the list's own test; null when it is fine.
        public Func<string, string> Check;
        /// A Word that is a whole one of its own (a key name, free or not): typed, it is not swapped for a
        /// longer row that begins with it (I-1607). Null: Check's null says it.
        public Func<string, bool> IsName;

        public CommandArg() { }
        public CommandArg(string name, ArgKind kind) { Name = name; Kind = kind; }

        public static CommandArg Of(string name, Func<List<CommandValue>> values) { return new CommandArg(name, ArgKind.Pick) { Values = values }; }

        /// One of fixed words; `now` is marked in the list.
        public static CommandArg Words(string name, string[] words, string now)
        {
            return new CommandArg(name, ArgKind.Pick) { Now = now ?? "", Values = delegate { return Marked(words, now); } };
        }

        private static List<CommandValue> Marked(string[] words, string now)
        {
            List<CommandValue> l = new List<CommandValue>();
            for (int i = 0; i < words.Length; i++)
                l.Add(new CommandValue(words[i], string.Equals(words[i], now, StringComparison.OrdinalIgnoreCase) ? "NOW" : ""));
            return l;
        }

        /// What a bare "god" or "god off" asks for: the word, or the other of what it is now.
        public static bool Wanted(IList<string> args, int at, bool now) { return args.Count > at ? args[at] == "on" : !now; }

        /// on | off; `optional`: left out, the command switches.
        public static CommandArg Switch(bool on, bool optional)
        {
            CommandArg a = Words("on | off", new[] { "on", "off" }, on ? "on" : "off");
            a.NoMatch = "on or off";
            a.Optional = optional;
            if (optional) a.Hint = "Blank: switch";
            return a;
        }

        public static CommandArg Num(string name, float min, float max, bool whole)
        {
            return new CommandArg(name, ArgKind.Number) { Min = min, Max = max, Whole = whole };
        }

        /// As it stands in a signature: <name>, [name] when it can be left out.
        public string Shown { get { return Optional ? "[" + Name + "]" : "<" + Name + ">"; } }

        public string Range { get { return Text(Min) + " to " + Text(Max); } }

        public static string Text(float v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }
    }

    /// What a command did: capitals and grey words for the notice. Ok false stops the line.
    /// Quiet: the screen shows it, or the feature has said it itself.
    public sealed class CommandOutcome
    {
        public readonly bool Ok;
        public readonly string What, Why;
        private CommandOutcome(bool ok, string what, string why) { Ok = ok; What = what ?? ""; Why = why ?? ""; }

        public static CommandOutcome Done(string what) { return new CommandOutcome(true, what, ""); }
        public static CommandOutcome Done(string what, string why) { return new CommandOutcome(true, what, why); }
        public static CommandOutcome Not(string what, string why) { return new CommandOutcome(false, what, why); }
        public static readonly CommandOutcome Quiet = new CommandOutcome(true, "", "");
        /// Not done, and already said.
        public static readonly CommandOutcome Refused = new CommandOutcome(false, "", "");

        public bool Silent { get { return What.Length == 0; } }
    }

    public sealed class CommandDef
    {
        public string Name = "";
        /// What it does, in a few words.
        public string Does = "";
        /// Other words that find it.
        public string Keywords = "";
        public string[] Examples;
        /// Its arguments, given the words typed so far (the first is the command): what a later one
        /// may be can hang on an earlier one. Null: none.
        public Func<IList<string>, List<CommandArg>> Args;
        public Func<IList<string>, CommandOutcome> Run;
        /// The game's own console command: listed under ours.
        public bool Game;
        /// A runner's own (alias): the line it stands for.
        public string Line;
        /// It destroys something: these words, and Enter a second time.
        public string Wipes;

        public bool Own { get { return Line != null; } }

        private static readonly List<CommandArg> None = new List<CommandArg>();

        public List<CommandArg> ArgsFor(IList<string> words) { return Args == null ? None : Args(words) ?? None; }

        public string Signature(IList<string> words)
        {
            List<CommandArg> a = ArgsFor(words);
            string s = "";
            for (int i = 0; i < a.Count; i++) s += (i > 0 ? " " : "") + a[i].Shown;
            return s;
        }

        public string Signature() { return Signature(new[] { Name }); }
    }

    /// A stretch of the line with something wrong in it.
    public struct CommandFault
    {
        public int Start, End;
        public string Text;
        public CommandFault(int start, int end, string text) { Start = start; End = end; Text = text; }
    }

    public enum RowGroup { Value, Command, Found, Game, Recent, Example }

    /// A row of the list under the line.
    public sealed class CommandRow
    {
        public string Label = "", Args = "", Info = "";
        /// What goes in place of the word being typed (a space follows).
        public string Insert;
        /// Or: what goes in place of the whole command from there on.
        public string Full;
        public RowGroup Group;
    }

    /// One command of the line, read.
    public sealed class CommandRead
    {
        public string Text = "";
        public CommandDef Cmd;
        public readonly List<string> Args = new List<string>();
        public List<CommandFault> Faults = new List<CommandFault>();
        public List<CommandArg> Defs = new List<CommandArg>();
        /// The first argument still needed (null: none).
        public CommandArg Missing;
        public bool Empty;
        /// Where the caret is: the argument's number (0 the command itself, -1 not here), the word's
        /// stretch that a row replaces (RepStart -1: none) and the rows that fit.
        public int At = -1, RepStart = -1, RepEnd = -1;
        public List<CommandRow> Rows = new List<CommandRow>();
        /// The command inside a bind or an alias that the caret is in.
        public CommandRead Inner;

        public bool Complete { get { return !Empty && Faults.Count == 0 && Missing == null; } }
    }

    public struct CommandWord
    {
        public string Text;
        public int Start, End;
    }

    public sealed class CommandReader
    {
        public static readonly CommandArg CommandNeeded = new CommandArg("command", ArgKind.Pick);

        private readonly List<CommandDef> _cmds;
        private readonly Dictionary<string, CommandDef> _byName = new Dictionary<string, CommandDef>(StringComparer.OrdinalIgnoreCase);
        /// The rows FOUND adds for a word that names a thing, not a command (may be null).
        private readonly Func<string, List<CommandRow>> _found;

        public CommandReader(List<CommandDef> commands, Func<string, List<CommandRow>> found)
        {
            _cmds = new List<CommandDef>();
            _found = found;
            for (int i = 0; i < commands.Count; i++)
            {
                if (_byName.ContainsKey(commands[i].Name)) continue;   // the first keeps a shared name
                _byName[commands[i].Name] = commands[i];
                _cmds.Add(commands[i]);
            }
        }

        public List<CommandDef> Commands { get { return _cmds; } }

        public CommandDef Find(string name)
        {
            if (name == "?") name = "help";
            CommandDef c;
            return name != null && _byName.TryGetValue(name, out c) ? c : null;
        }

        // --- words and commands ---------------------------------------------------------------

        /// The words of `s`: spaces between them, "in quotes" is one word (an open quote runs to the end).
        public static List<CommandWord> Words(string s)
        {
            List<CommandWord> l = new List<CommandWord>();
            int i = 0, n = s.Length;
            while (i < n)
            {
                while (i < n && s[i] == ' ') i++;
                if (i >= n) break;
                CommandWord w = new CommandWord();
                w.Start = i;
                if (s[i] == '"')
                {
                    int close = s.IndexOf('"', i + 1);
                    w.Text = close < 0 ? s.Substring(i + 1) : s.Substring(i + 1, close - i - 1);
                    i = close < 0 ? n : close + 1;
                }
                else
                {
                    int from = i;
                    while (i < n && s[i] != ' ') i++;
                    w.Text = s.Substring(from, i - from);
                }
                w.End = i;
                l.Add(w);
            }
            return l;
        }

        /// Where each command of `s` starts and ends: at a `;` outside quotes. Bind and alias take
        /// the rest of the line, its `;` included.
        public static List<CommandWord> Split(string s)
        {
            List<CommandWord> l = new List<CommandWord>();
            int from = 0;
            while (true)
            {
                int to = from;
                bool quoted = false;
                while (to < s.Length && (quoted || s[to] != ';')) { if (s[to] == '"') quoted = !quoted; to++; }
                List<CommandWord> first = Words(s.Substring(from, to - from));
                bool rest = first.Count > 0 && TakesRest(first[0].Text);
                if (rest) to = s.Length;
                CommandWord w = new CommandWord();
                w.Start = from;
                w.End = to;
                w.Text = s.Substring(from, to - from);
                l.Add(w);
                if (to >= s.Length) return l;
                from = to + 1;
            }
        }

        public static bool TakesRest(string command)
        {
            return string.Equals(command, "bind", StringComparison.OrdinalIgnoreCase) || string.Equals(command, "alias", StringComparison.OrdinalIgnoreCase);
        }

        /// A value as it is typed: in quotes when it would not read as one word. A quote inside it is left out.
        public static string Quoted(string value)
        {
            string v = Plain(value);
            return v.Length == 0 || v.IndexOf(' ') >= 0 || v.IndexOf(';') >= 0 ? "\"" + v + "\"" : v;
        }

        /// `name` is what a line says as `typed` (any case; a quote cannot be typed).
        public static bool SameName(string name, string typed) { return string.Equals(Plain(name), Plain(typed), StringComparison.OrdinalIgnoreCase); }

        private static string Plain(string value) { return (value ?? "").Replace("\"", ""); }

        /// The value that `typed` names in full, any case; null when there is none.
        public static CommandValue Exact(string typed, List<CommandValue> values)
        {
            string t = Plain(typed);
            for (int i = 0; i < values.Count; i++)
                if (string.Equals(Plain(values[i].Text), t, StringComparison.OrdinalIgnoreCase)) return values[i];
            // "plane axe" for Axe Plane, "rusty axe" for AxeRusty: the same words in another order, when only one has them
            List<string> words = WordsIn(t);
            if (words.Count < 2) return null;
            CommandValue hit = null;
            for (int i = 0; i < values.Count; i++)
            {
                List<string> has = WordsIn(values[i].Text);
                if (has.Count != words.Count || !Covers(words, has, true)) continue;
                if (hit != null) return null;
                hit = values[i];
            }
            return hit;
        }

        /// The words of a name, in small letters: parted by spaces, _ and -, and where a capital follows a small letter.
        private static List<string> WordsIn(string name)
        {
            string s = Plain(name);
            List<string> l = new List<string>();
            int from = 0;
            for (int i = 0; i <= s.Length; i++)
            {
                bool gap = i == s.Length || s[i] == ' ' || s[i] == '_' || s[i] == '-';
                if (!gap && !(i > from && char.IsUpper(s[i]) && char.IsLower(s[i - 1]))) continue;
                if (i > from) l.Add(s.Substring(from, i - from).ToLowerInvariant());
                from = gap ? i + 1 : i;
            }
            return l;
        }

        // Each word of `typed` is another word of `has`: whole, or (not `whole`) its start.
        private static bool Covers(List<string> typed, List<string> has, bool whole)
        {
            bool[] used = new bool[has.Count];
            for (int i = 0; i < typed.Count; i++)
            {
                int at = -1;
                for (int k = 0; k < has.Count && at < 0; k++)
                    if (!used[k] && (whole ? has[k] == typed[i] : has[k].StartsWith(typed[i], StringComparison.Ordinal))) at = k;
                if (at < 0) return false;
                used[at] = true;
            }
            return true;
        }

        /// How well `q` finds `s`; below 0 it does not. The whole, then the start, a later word's
        /// start, its words in any order, somewhere inside, and letters in order with few between.
        public static float Score(string q, string s)
        {
            string name = s;
            q = Plain(q).ToLowerInvariant();
            s = Plain(s).ToLowerInvariant();
            if (q.Length == 0) return 50f;
            if (s == q) return 200f;
            if (s.StartsWith(q, StringComparison.Ordinal)) return 120f - s.Length * 0.1f;
            for (int i = 1; i < s.Length; i++)
                if ((s[i - 1] == ' ' || s[i - 1] == '%') && string.CompareOrdinal(s, i, q, 0, q.Length) == 0) return 90f;
            if (q.IndexOf(' ') > 0)
            {
                List<string> words = WordsIn(q);
                if (words.Count > 1 && Covers(words, WordsIn(name), false)) return 80f;
            }
            if (s.IndexOf(q, StringComparison.Ordinal) >= 0) return FoundScore;
            int at = 0, gap = 0, last = -1;
            for (int k = 0; k < s.Length && at < q.Length; k++)
            {
                if (s[k] != q[at]) continue;
                if (last >= 0) gap += k - last - 1;
                last = k;
                at++;
            }
            return at == q.Length && gap <= 3 ? 40f - gap : -1f;
        }

        private struct Scored { public float Score; public int Index; }

        private static readonly Comparison<Scored> Best = delegate(Scored a, Scored b)
        {
            int c = b.Score.CompareTo(a.Score);
            return c != 0 ? c : a.Index.CompareTo(b.Index);
        };

        /// The values that `typed` finds, best first, as rows.
        public static List<CommandRow> Pick(string typed, List<CommandValue> values)
        {
            List<Scored> hits = new List<Scored>();
            for (int i = 0; i < values.Count; i++)
            {
                float sc = Score(typed, values[i].Text);
                if (sc >= 0f) hits.Add(new Scored { Score = sc, Index = i });
            }
            hits.Sort(Best);
            List<CommandRow> rows = new List<CommandRow>();
            for (int i = 0; i < hits.Count; i++)
            {
                CommandValue v = values[hits[i].Index];
                rows.Add(new CommandRow { Label = v.Text, Info = v.Info, Insert = Quoted(v.Text) });
            }
            return rows;
        }

        /// FOUND's rows: up to `max` things whose own name `q` finds well (letters scattered through
        /// it are not enough), each as the line `command` makes of it. `more`: that line still needs a word.
        public static List<CommandRow> FoundRows(string command, bool more, string q, List<CommandValue> values, int max)
        {
            List<CommandRow> hits = Pick(q, values), rows = new List<CommandRow>();
            for (int i = 0; i < hits.Count && rows.Count < max; i++)
            {
                if (Score(q, hits[i].Label) < FoundScore) break;   // best first
                string line = command + " " + hits[i].Insert;
                rows.Add(new CommandRow { Label = line, Info = hits[i].Info, Full = more ? line + " " : line, Group = RowGroup.Found });
            }
            return rows;
        }

        private const float FoundScore = 70f;

        // --- one argument ---------------------------------------------------------------------

        public static bool TryNumber(string t, out float v)
        {
            v = 0f;
            return t != null && float.TryParse(t, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out v)
                && !float.IsNaN(v) && !float.IsInfinity(v);
        }

        /// The number at `i` is a name of the list, or starts one there ("2 caves"): what follows is no number.
        public static bool NameWithNumber(IList<string> words, int i, List<CommandValue> values)
        {
            if (Exact(words[i], values) != null) return true;
            float v;
            bool rel;
            if (i + 1 >= words.Count || TryCoord(words[i + 1], out v, out rel)) return false;
            for (int k = 0; k < values.Count; k++)
                if (Plain(values[k].Text).StartsWith(words[i] + " ", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// A coordinate: a number, or ~ (here) with a number after it. `rel`: from here.
        public static bool TryCoord(string t, out float v, out bool rel)
        {
            v = 0f;
            rel = t != null && t.Length > 0 && t[0] == '~';
            if (rel && t.Length == 1) return true;
            return TryNumber(rel ? t.Substring(1) : t, out v);
        }

        /// What is wrong with `t` as this argument (null: nothing); `value` is it as the command gets it.
        public static string Fault(CommandArg a, string t, out string value)
        {
            value = t;
            float v;
            bool rel;
            switch (a.Kind)
            {
                case ArgKind.Number:
                    if (!TryNumber(t, out v)) return a.Name + " is a number";
                    if (a.Whole && v != (float)Math.Floor(v)) return a.Name + " is a whole number";
                    return v < a.Min || v > a.Max ? a.Name + ": " + a.Range : null;
                case ArgKind.Coord:
                    return TryCoord(t, out v, out rel) ? null : a.Name + " is a number, or ~ for here";
                case ArgKind.Word:
                    return a.Check != null ? a.Check(t) : null;
                case ArgKind.Pick:
                    if (a.Check != null) return a.Check(t);
                    if (a.OrNumber && TryNumber(t, out v)) return v >= a.Min && v <= a.Max ? null : a.Range;
                    CommandValue hit = a.Values != null ? Exact(t, a.Values()) : null;
                    if (hit != null) { value = hit.Text; return null; }
                    return a.NoMatch ?? "No " + a.Name + " \u201c" + t + "\u201d";
                default: return null;
            }
        }

        // --- a command ------------------------------------------------------------------------

        private static CommandArg Needed(List<CommandArg> defs, int have)
        {
            for (int i = have; i < defs.Count; i++) if (!defs[i].Optional) return defs[i];
            return null;
        }

        private static List<CommandRow> RowsOf(CommandArg a, string typed)
        {
            return a.Values != null ? Pick(typed, a.Values()) : new List<CommandRow>();
        }

        // A name of several words needs no quotes (T-1590): `open edit hud`, `give plane axe 2`. Where one
        // of a list is wanted, the words from there on are one word when they name one, or (`live`) are on
        // the way to one; else the most of them that name one; else, with nothing wanted after it, all.
        private void JoinNames(string text, List<CommandWord> w, bool live)
        {
            CommandDef cmd = Find(w[0].Text);
            if (cmd == null) return;
            for (int i = 1; i < w.Count; i++)
            {
                string[] words = new string[w.Count];
                for (int k = 0; k < words.Length; k++) words[k] = w[k].Text;
                List<CommandArg> defs = cmd.ArgsFor(words);
                if (i > defs.Count) return;
                CommandArg a = defs[i - 1];
                if (a.Kind == ArgKind.Line || a.Kind == ArgKind.Text) return;
                if (a.Kind != ArgKind.Pick || a.Values == null || text[w[i].Start] == '"') continue;
                int last = i;   // a word in quotes stands alone
                while (last + 1 < w.Count && text[w[last + 1].Start] != '"') last++;
                bool toEnd = last == w.Count - 1, open = toEnd && live, spaced = text.Length > w[w.Count - 1].End;
                if (last == i && !(open && spaced)) continue;
                List<CommandValue> values = a.Values();
                string all = Span(text, w[i].Start, w[last].End);
                int to = Exact(all, values) != null ? last : -1;
                if (to < 0 && open && GoesOn(all, values, spaced))
                {
                    Join(w, i, last, all);
                    CommandWord typed = w[i];
                    typed.End = text.Length;   // the caret is still in the name, also after a space
                    w[i] = typed;
                    return;
                }
                for (int k = last - 1; to < 0 && k >= i; k--) if (Exact(Span(text, w[i].Start, w[k].End), values) != null) to = k;
                if (to < 0 && toEnd && i == defs.Count) to = last;
                if (to > i) Join(w, i, to, Span(text, w[i].Start, w[to].End));
            }
        }

        private static void Join(List<CommandWord> w, int from, int to, string text)
        {
            CommandWord one = w[from];
            one.Text = text;
            one.End = w[to].End;
            w[from] = one;
            w.RemoveRange(from + 1, to - from);
        }

        // The text between, with one space where there were more.
        private static string Span(string text, int from, int to)
        {
            string s = text.Substring(from, to - from);
            while (s.IndexOf("  ", StringComparison.Ordinal) >= 0) s = s.Replace("  ", " ");
            return s;
        }

        // `typed` is the start of a longer name. `spaced`: with a space after it, so whole words of one that has more.
        private static bool GoesOn(string typed, List<CommandValue> values, bool spaced)
        {
            List<string> words = WordsIn(typed);
            for (int i = 0; i < values.Count; i++)
            {
                if (!spaced && Score(typed, values[i].Text) >= FoundScore) return true;
                if (!spaced) continue;
                List<string> has = WordsIn(values[i].Text);
                if (has.Count > words.Count && Covers(words, has, true)) return true;
            }
            return false;
        }

        /// Reads one command that starts at `offset` in the whole line. `live`: the caret is at its end.
        public CommandRead Read(string text, int offset, bool live)
        {
            CommandRead r = new CommandRead { Text = text.Trim() };
            List<CommandWord> w = Words(text);
            if (w.Count > 1) JoinNames(text, w, live);
            r.Empty = w.Count == 0;
            bool typing = live && w.Count > 0 && w[w.Count - 1].End == text.Length;   // the caret is in the last word
            if (r.Empty)
            {
                if (live) { r.At = 0; r.RepStart = r.RepEnd = offset + text.Length; r.Rows = FirstRows(""); }
                return r;
            }
            CommandWord head = w[0];
            CommandDef cmd = r.Cmd = Find(head.Text);
            string unknown = "No command \u201c" + head.Text + "\u201d";
            if (w.Count == 1 && typing)
            {
                r.At = 0;
                r.RepStart = offset + head.Start;
                r.RepEnd = offset + head.End;
                r.Rows = FirstRows(head.Text);
                if (cmd == null)
                {
                    if (r.Rows.Count == 0) r.Faults.Add(new CommandFault(r.RepStart, r.RepEnd, unknown));
                    r.Missing = CommandNeeded;
                    return r;
                }
                r.Defs = cmd.ArgsFor(new[] { head.Text });
                r.Missing = Needed(r.Defs, 0);
                return r;
            }
            if (cmd == null) { r.Faults.Add(new CommandFault(offset + head.Start, offset + head.End, unknown)); return r; }

            string[] words = new string[w.Count];
            for (int i = 0; i < words.Length; i++) words[i] = w[i].Text;
            r.Defs = cmd.ArgsFor(words);
            for (int i = 1; i < w.Count; i++)
            {
                CommandWord t = w[i];
                if (i > r.Defs.Count)
                {
                    string after = r.Defs.Count > 0 ? r.Defs[r.Defs.Count - 1].Name : cmd.Name;
                    r.Faults.Add(new CommandFault(offset + t.Start, offset + w[w.Count - 1].End, "Nothing after " + after));
                    break;
                }
                CommandArg a = r.Defs[i - 1];
                if (a.Kind == ArgKind.Line) { ReadInner(r, text.Substring(t.Start), offset + t.Start, live, i); return r; }
                if (a.Kind == ArgKind.Text) { r.Args.Add(text.Substring(t.Start).Trim()); r.At = live ? i : -1; return r; }
                string value;
                string fault = Fault(a, t.Text, out value);
                r.Args.Add(value);
                if (i == w.Count - 1 && typing)
                {
                    r.At = i;
                    r.RepStart = offset + t.Start;
                    r.RepEnd = offset + t.End;
                    r.Rows = RowsOf(a, t.Text);
                    // half typed is no fault while something still fits it: Enter says what it needs
                    if (fault != null && r.Rows.Count > 0) { r.Missing = a; return r; }
                }
                if (fault != null) r.Faults.Add(new CommandFault(offset + t.Start, offset + t.End, fault));
            }
            int have = w.Count - 1;
            if (live && !typing && have < r.Defs.Count && r.Faults.Count == 0)
            {
                CommandArg next = r.Defs[have];
                r.At = have + 1;
                r.RepStart = r.RepEnd = offset + text.Length;
                r.Rows = next.Kind == ArgKind.Line ? FirstRows("") : RowsOf(next, "");
            }
            r.Missing = Needed(r.Defs, have);
            return r;
        }

        // The commands inside a bind or an alias: the outer one carries their faults and the caret's rows.
        private void ReadInner(CommandRead r, string text, int offset, bool live, int at)
        {
            r.Args.Add(text.Trim());
            List<CommandRead> inner = ReadLine(text, offset, live);
            for (int i = 0; i < inner.Count; i++)
            {
                CommandRead c = inner[i];
                r.Faults.AddRange(c.Faults);
                if (r.Missing == null) r.Missing = c.Empty ? CommandNeeded : c.Missing;
            }
            CommandRead last = inner[inner.Count - 1];
            r.Rows = last.Rows;
            r.RepStart = last.RepStart;
            r.RepEnd = last.RepEnd;
            r.Inner = last.Inner ?? last;
            r.At = at;
        }

        /// Every command of a line; the last one is where the caret is when `live`.
        public List<CommandRead> ReadLine(string line, int offset, bool live)
        {
            List<CommandWord> parts = Split(line);
            List<CommandRead> l = new List<CommandRead>();
            for (int i = 0; i < parts.Count; i++)
                l.Add(Read(parts[i].Text, offset + parts[i].Start, live && i == parts.Count - 1));
            return l;
        }

        public List<CommandRead> ReadLine(string line) { return ReadLine(line, 0, false); }

        // --- the first word -------------------------------------------------------------------

        /// The commands `q` finds by name or keyword, then what it names (FOUND), then the game's.
        public List<CommandRow> FirstRows(string q)
        {
            List<Scored> hits = new List<Scored>();
            string[] by = new string[_cmds.Count];
            for (int i = 0; i < _cmds.Count; i++)
            {
                float sc = Score(q, _cmds[i].Name);
                if (sc < 0f && q.Length > 1) sc = KeywordScore(q, _cmds[i].Keywords, out by[i]);
                if (sc >= 0f) hits.Add(new Scored { Score = sc, Index = i });
            }
            hits.Sort(Best);
            List<CommandRow> rows = new List<CommandRow>(), game = new List<CommandRow>();
            for (int i = 0; i < hits.Count; i++)
            {
                CommandDef c = _cmds[hits[i].Index];
                string k = by[hits[i].Index], sig = c.Signature();
                CommandRow row = new CommandRow { Label = c.Name, Args = k == null ? sig : ("(" + k + ")  " + sig).TrimEnd(), Info = c.Own ? c.Line : c.Wipes ?? c.Does,
                                                  Insert = c.Name, Group = c.Game ? RowGroup.Game : RowGroup.Command };
                (c.Game ? game : rows).Add(row);
            }
            if (q.Length > 1 && _found != null) rows.AddRange(_found(q));
            rows.AddRange(game);
            return rows;
        }

        // A keyword finds its command below every command found by name: the whole word, or its start from three letters.
        private static float KeywordScore(string q, string keywords, out string word)
        {
            word = null;
            if (string.IsNullOrEmpty(keywords)) return -1f;
            float best = -1f;
            string[] k = keywords.Split(' ');
            for (int i = 0; i < k.Length; i++)
            {
                float sc = Score(q, k[i]);
                if (sc > best) { best = sc; word = k[i]; }
            }
            if (best >= 200f || (best >= 100f && q.Length > 2)) return best - 45f;
            word = null;
            return -1f;
        }
    }
}
