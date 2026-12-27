using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The command line while it is open (T-1441; mock docs/mocks/
    // T-0713-command-line.html rev 2): the text, the list under it, the row
    // picked, the grey rest of a word, the line that says what goes where,
    // help and the lines run before. Every key goes in here; the module
    // draws what the last Update left and runs the line Enter gives back.
    // Pure: tested without Unity.
    // ------------------------------------------------------------------
    public enum HintLook { Grey, White, Yellow, Red }

    public struct HintPart
    {
        public string Text;
        public HintLook Look;
        public HintPart(string text, HintLook look) { Text = text; Look = look; }
    }

    public sealed class CommandSession
    {
        public const int RowsShown = 7, HelpRowsShown = 14, RecentShown = 5, HistoryMax = 50, WheelRows = 3;
        private const string AllHelp = "*";

        private readonly Func<CommandReader> _make;
        private CommandReader _reader;
        private readonly LineEdit _edit = new LineEdit();
        private readonly List<string> _history = new List<string>();
        private string _help = "", _confirm = "", _wipe = "", _needs = "";
        private bool _moved, _failed;
        private string _ghostLine;

        /// The key a line is bound to ("" none): shown at a RECENT line's right.
        public Func<string, string> KeyOf;

        /// `reader`: the commands as they are now (asked when the line opens and after one ran).
        public CommandSession(Func<CommandReader> reader) { _make = reader; Result = ""; Sel = -1; }

        // --- what is drawn --------------------------------------------------------------------

        public LineEdit Edit { get { return _edit; } }
        /// Goes up with every change: the drawing measures its text again.
        public int Version { get; private set; }
        public List<CommandFault> Faults = new List<CommandFault>();
        /// The grey rest after the caret ("" none).
        public string Ghost = "";
        public readonly List<HintPart> Hint = new List<HintPart>();
        /// At the hint line's right; white when it asks for Enter again.
        public string HintRight = "";
        public bool HintRightWhite;
        public List<CommandRow> Rows = new List<CommandRow>();
        /// help <command>: its arguments, over its examples.
        public readonly List<CommandValue> HelpArgs = new List<CommandValue>();
        public int Sel { get; private set; }
        public int First { get; private set; }
        /// Enter does something now.
        public bool CanRun { get; private set; }
        /// What the line run with Shift + Enter did.
        public string Result { get; private set; }

        public int Shown { get { return HelpAll ? HelpRowsShown : RowsShown; } }
        private bool Blank { get { return _edit.Text.Length == 0; } }
        private bool HelpAll { get { return Blank && _help == AllHelp; } }
        public int Below { get { return Math.Max(0, Rows.Count - First - Shown); } }
        public IList<string> History { get { return _history; } }

        // --- the session ----------------------------------------------------------------------

        public void Open()
        {
            _reader = _make();
            _edit.Set("");
            _help = "";
            Result = "";
            Changed();
        }

        /// The text changed: whatever was picked, asked or answered belongs to the old one.
        private void Changed()
        {
            if (!Blank) { _help = ""; Result = ""; }
            _confirm = _wipe = _needs = "";
            _moved = false;
            Sel = -1;
            First = 0;
            Update();
        }

        /// What can be typed changed by itself. Not under a row the runner moved to, nor a line that waits for Enter again.
        public void Refresh()
        {
            if (_reader == null || _moved || _confirm.Length > 0) return;
            _reader = _make();
            Sel = -1;
            Update();
        }

        public void Type(string s) { if (_edit.Insert(s)) Changed(); }
        public void Backspace(bool word) { if (_edit.Backspace(word)) Changed(); }
        public void Delete(bool word) { if (_edit.Delete(word)) Changed(); }
        public void Left(bool word) { _edit.Left(word); Update(); }
        public void Home() { _edit.Home(); Update(); }
        public void End() { _edit.End(); Update(); }
        public void CaretTo(int i) { _edit.CaretTo(i); Update(); }
        public void SelectAll() { _edit.SelectAll(); Version++; }

        /// Right: the grey rest is taken at the end of the line, else the caret moves.
        public void Right(bool word)
        {
            if (_edit.AtEnd && !_edit.AllSelected && Ghost.Length > 0)
            {
                if (_ghostLine != null) { _edit.Set(_ghostLine); Changed(); }
                else Accept();
                return;
            }
            _edit.Right(word);
            Update();
        }

        public void Move(int by)
        {
            int n = Rows.Count;
            if (n == 0) return;
            _moved = true;
            Sel = Sel < 0 ? 0 : (Sel + by + n) % n;
            Update();
        }

        /// The wheel: the list moves; a picked row that leaves it is let go.
        public void Wheel(bool down)
        {
            int to = Math.Max(0, Math.Min(Math.Max(0, Rows.Count - Shown), First + (down ? WheelRows : -WheelRows)));
            if (to == First) return;
            First = to;
            if (Sel >= 0 && (Sel < First || Sel >= First + Shown)) Sel = -1;
            _moved = true;
            Update();
        }

        /// Esc: help or the text goes first; false when the line itself should close.
        public bool Escape()
        {
            if (Blank && _help.Length == 0) return false;
            _help = "";
            _edit.Set("");
            Changed();
            return true;
        }

        /// Tab, or a click on row `row` (-1: the picked one, else the first).
        public bool Accept(int row)
        {
            int i = row >= 0 ? row : Sel < 0 ? 0 : Sel;
            if (i >= Rows.Count) return false;
            CommandRow r = Rows[i];
            int from = Blank ? 0 : Last.RepStart;
            if (from < 0) return false;
            _edit.Set(_edit.Text.Substring(0, from) + (r.Full ?? r.Insert + " "));
            Changed();
            return true;
        }

        public bool Accept() { return Accept(-1); }

        private CommandRead Last { get { return _reads[_reads.Count - 1]; } }
        private List<CommandRead> _reads = new List<CommandRead>();

        /// Enter: the line to run, or null when it only changed what is shown (a row taken that
        /// still needs a word, a fault, help, the first Enter of a wiping command).
        public string Enter()
        {
            if (Sel >= 0 && Sel < Rows.Count)
            {
                CommandRow r = Rows[Sel];
                CommandRead l = Last;
                string typed = l.RepStart >= 0 ? _edit.Text.Substring(l.RepStart, l.RepEnd - l.RepStart) : "";
                if (r.Full != null || !string.Equals(r.Insert, typed, StringComparison.OrdinalIgnoreCase)) Accept(Sel);
            }
            string line = _edit.Text.Trim();
            if (line.Length == 0) return null;
            // as it will be run: the caret is no longer in it, so a half word is a fault now
            List<CommandRead> reads = _reader.ReadLine(_edit.Text);
            CommandDef needs = null;
            CommandArg missing = null;
            for (int i = 0; i < reads.Count; i++)
            {
                if (reads[i].Faults.Count > 0)
                {
                    CommandFault f = reads[i].Faults[0];
                    _needs = f.Text;
                    Faults = new List<CommandFault> { f };
                    Sel = -1;
                    Update();
                    return null;
                }
                if (missing == null && reads[i].Missing != null) { missing = reads[i].Missing; needs = reads[i].Cmd; }
            }
            if (!CanRun && AllEmpty(reads)) return null;
            if (missing != null)
            {
                _needs = (needs != null ? needs.Name + " needs " : "") + "<" + missing.Name + ">";
                Update();
                return null;
            }
            string wipe = CommandRunner.Wipes(line, _reader);
            if (wipe != null && _confirm != line)
            {
                _confirm = line;
                _wipe = wipe;
                Update();
                return null;
            }
            if (reads.Count == 1 && reads[0].Cmd != null && reads[0].Cmd.Name == "help")
            {
                string of = reads[0].Args.Count > 0 ? reads[0].Args[0] : AllHelp;
                _edit.Set("");
                _help = of;
                Changed();
                return null;
            }
            return line;
        }

        private static bool AllEmpty(List<CommandRead> reads)
        {
            for (int i = 0; i < reads.Count; i++) if (!reads[i].Empty) return false;
            return true;
        }

        /// Help from a key or a chain of commands ("" every command).
        public void ShowHelp(string of)
        {
            _edit.Set("");
            _help = string.IsNullOrEmpty(of) ? AllHelp : of;
            Changed();
        }

        /// The line ran. `what` stays under an open line (Shift + Enter).
        public void Ran(string line, bool ok, string what)
        {
            if (ok)
            {
                _history.Remove(line);
                _history.Add(line);
                if (_history.Count > HistoryMax) _history.RemoveAt(0);
            }
            _reader = _make();
            _edit.Set("");
            _help = "";
            Changed();
            Result = what ?? "";
            _failed = !ok;
            Update();
        }

        // --- working out what is shown --------------------------------------------------------

        private bool Runs(string line)
        {
            List<CommandRead> l = _reader.ReadLine(line);
            for (int i = 0; i < l.Count; i++) if (!l[i].Empty && !l[i].Complete) return false;
            return true;
        }

        private string Key(string line) { return KeyOf != null ? KeyOf(line) ?? "" : ""; }

        private void Update()
        {
            Version++;
            string v = _edit.Text;
            _reads = _reader.ReadLine(v, 0, _edit.AtEnd);
            CommandRead last = Last;
            CommandDef helped = Blank && _help.Length > 0 && !HelpAll ? _reader.Find(_help) : null;
            HelpArgs.Clear();
            Rows = Blank ? BlankRows(helped) : last.Rows;

            if (Sel >= Rows.Count) Sel = Rows.Count - 1;
            CommandRead cur = last.Inner ?? last;
            bool fresh = last.RepStart == last.RepEnd;
            if (Sel < 0 && Rows.Count > 0 && !fresh && !Blank && !_moved && last.RepStart >= 0)
            {
                // the first row is picked by itself only when it starts with what is typed
                CommandRow r = Rows[0];
                string name = r.Group == RowGroup.Found ? r.Label.Substring(r.Label.IndexOf(' ') + 1) : r.Label;
                string typed = v.Substring(last.RepStart, last.RepEnd - last.RepStart).Replace("\"", "");
                if (name.Replace("\"", "").StartsWith(typed, StringComparison.OrdinalIgnoreCase) && !StandsAlone(cur, typed, name)) Sel = 0;
            }

            if (_needs.Length == 0)
            {
                Faults = new List<CommandFault>();
                for (int i = 0; i < _reads.Count; i++) Faults.AddRange(_reads[i].Faults);
                Faults.Sort(ByStart);
            }
            WorkOutGhost(v, last);
            // one row left that is the command already typed: nothing to pick
            if (!Blank && cur.Cmd != null && cur.At <= 0 && Rows.Count == 1 && Rows[0].Label == cur.Cmd.Name) { Rows = new List<CommandRow>(); Sel = -1; }
            WorkOutHint(cur, helped);

            int max = Shown;
            if (Sel >= 0 && Sel < First) First = Sel;
            if (Sel >= First + max) First = Sel - max + 1;
            First = Math.Max(0, Math.Min(First, Rows.Count - max));
            CanRun = Sel >= 0;
            if (!CanRun && v.Trim().Length > 0 && Faults.Count == 0)
            {
                // a `;` with nothing after it is no harm, a line of nothing but them does nothing
                bool missing = false;
                for (int i = 0; i < _reads.Count; i++) { if (!_reads[i].Empty) CanRun = true; if (_reads[i].Missing != null) missing = true; }
                if (missing) CanRun = false;
            }
        }

        // A word that is right as it is (`p`, a key) is not swapped for a longer row (`PAUSE`) that begins
        // with it: the rows of a word are offers, not the only words it takes (I-1607).
        private static bool StandsAlone(CommandRead r, string typed, string row)
        {
            if (r.At < 1 || r.At > r.Defs.Count || string.Equals(row.Replace("\"", ""), typed, StringComparison.OrdinalIgnoreCase)) return false;
            CommandArg a = r.Defs[r.At - 1];
            if (a.Kind != ArgKind.Word) return false;
            if (a.IsName != null) return a.IsName(typed);
            return a.Check != null && a.Check(typed) == null;
        }

        private static readonly Comparison<CommandFault> ByStart = delegate(CommandFault a, CommandFault b) { return a.Start.CompareTo(b.Start); };

        private List<CommandRow> BlankRows(CommandDef helped)
        {
            List<CommandRow> rows = new List<CommandRow>();
            if (helped != null)
            {
                List<CommandArg> args = helped.ArgsFor(new[] { helped.Name });
                for (int i = 0; i < args.Count; i++) HelpArgs.Add(new CommandValue(args[i].Shown, Takes(args[i])));
                string[] ex = helped.Examples ?? new[] { helped.Name };
                for (int i = 0; i < ex.Length; i++) rows.Add(new CommandRow { Label = ex[i], Full = ex[i], Info = Key(ex[i]), Group = RowGroup.Example });
                return rows;
            }
            if (!HelpAll)
                for (int i = _history.Count - 1; i >= 0 && rows.Count < RecentShown; i--)
                    if (Runs(_history[i])) rows.Add(new CommandRow { Label = _history[i], Full = _history[i], Info = Key(_history[i]), Group = RowGroup.Recent });
            rows.AddRange(_reader.FirstRows(""));
            return rows;
        }

        /// What an argument takes, in one line of help.
        public static string Takes(CommandArg a)
        {
            string hint = a.Hint.Length > 0 ? "  \u00b7  " + a.Hint : "";
            switch (a.Kind)
            {
                case ArgKind.Number: return a.Range + hint;
                case ArgKind.Coord: return a.Hint;
                case ArgKind.Text: return "Any text";
                case ArgKind.Line: return "A command, or several with ;";
                case ArgKind.Word: return a.Hint.Length > 0 ? a.Hint : "One word";
            }
            List<CommandValue> v = a.Values != null ? a.Values() : new List<CommandValue>();
            string s = "";
            for (int i = 0; i < v.Count && i < 4; i++) s += (i > 0 ? ", " : "") + v[i].Text;
            if (v.Count > 4) s += "  \u00b7  " + (v.Count - 4) + " MORE";
            return s.Length == 0 ? a.Hint : s + hint;
        }

        private void WorkOutGhost(string v, CommandRead last)
        {
            Ghost = "";
            _ghostLine = null;
            if (!_edit.AtEnd) return;
            if (Sel >= 0 && Sel < Rows.Count)
            {
                CommandRow r = Rows[Sel];
                string typed = Blank ? "" : last.RepStart >= 0 ? v.Substring(last.RepStart) : v;
                string want = Blank ? r.Full ?? r.Insert : r.Full != null ? null : r.Insert;
                if (!Blank && want != null && want[0] == '"' && typed.Length > 0 && typed[0] != '"') want = r.Label;   // typed without quotes
                if (want != null && want.StartsWith(typed, StringComparison.OrdinalIgnoreCase)) Ghost = want.Substring(typed.Length);
            }
            // else the last line run that starts like this one
            if (Ghost.Length > 0 || Blank || v.Length < 2 || Sel >= 0 || _reads.Count > 1 || last.At > 0) return;
            for (int i = _history.Count - 1; i >= 0; i--)
            {
                string h = _history[i];
                if (h.Length <= v.Length || !h.StartsWith(v, StringComparison.OrdinalIgnoreCase) || !Runs(h)) continue;
                _ghostLine = h;
                Ghost = h.Substring(v.Length);
                return;
            }
        }

        private void WorkOutHint(CommandRead cur, CommandDef helped)
        {
            Hint.Clear();
            HintRight = "";
            HintRightWhite = false;
            if (_wipe.Length > 0)
            {
                Hint.Add(new HintPart(_wipe, HintLook.Red));
                HintRight = "ENTER again";
                HintRightWhite = true;
                return;
            }
            string fault = _needs.Length > 0 ? _needs : Faults.Count > 0 ? Faults[0].Text : "";
            if (Blank && Result.Length > 0) { Hint.Add(new HintPart(Result, _failed ? HintLook.Red : HintLook.White)); return; }
            if (fault.Length > 0) { Hint.Add(new HintPart(fault, HintLook.Red)); return; }
            if (helped != null)
            {
                Hint.Add(new HintPart(helped.Name, HintLook.White));
                Hint.Add(new HintPart(" " + helped.Signature(), HintLook.Grey));
                HintRight = helped.Own ? helped.Line : helped.Does;
                return;
            }
            if (Blank) { Hint.Add(new HintPart("Command or name", HintLook.Grey)); return; }
            CommandDef c = cur.Cmd;
            if (c == null) { if (Rows.Count == 0) Hint.Add(new HintPart("Nothing found", HintLook.Grey)); return; }
            Hint.Add(new HintPart(c.Name, cur.At <= 0 ? HintLook.White : HintLook.Grey));
            for (int i = 0; i < cur.Defs.Count; i++)
                Hint.Add(new HintPart(" " + cur.Defs[i].Shown, i + 1 == cur.At ? HintLook.Yellow : HintLook.Grey));
            CommandArg a = cur.At > 0 && cur.At <= cur.Defs.Count ? cur.Defs[cur.At - 1] : null;
            if (a == null) { HintRight = c.Own ? "" : c.Does; return; }
            HintRight = a.Hint;
            if (a.Kind != ArgKind.Number) return;
            if (a.Now.Length > 0) HintRight = Join(HintRight, "NOW " + a.Now);
            HintRight = Join(HintRight, a.Range);
        }

        private static string Join(string a, string b) { return a.Length == 0 ? b : a + "  \u00b7  " + b; }
    }
}
