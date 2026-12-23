using System;
using System.Collections.Generic;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The runner's own part of the command line (T-1442): the lines he has
    // named (alias) and the lines he has put on keys (bind), kept in
    // config/ForestOverlay/commands.txt as he would type them:
    //
    //   alias kit give rope 2; give cloth 3
    //   bind "LeftShift + F6" spot Labskip
    //
    // Pure. A key is its config text (Data/KeyChord).
    // ------------------------------------------------------------------
    public sealed class OwnCommands
    {
        public const string FileName = "commands.txt";
        private const string Head = "# The command line's own commands (alias) and keys (bind). One a line, as typed on it.";

        public struct Pair { public string Key, Line; }

        public readonly List<Pair> Names = new List<Pair>(), Keys = new List<Pair>();
        /// Lines of the file that are neither (a runner's own comment, a slip in one typed by hand): written back as they were.
        public readonly List<string> Kept = new List<string>();

        public static void Put(List<Pair> l, string key, string line)
        {
            Pair p = new Pair { Key = key, Line = line };
            int i = IndexOf(l, key);
            if (i >= 0) l[i] = p; else l.Add(p);
        }

        public static bool Drop(List<Pair> l, string key)
        {
            int i = IndexOf(l, key);
            if (i >= 0) l.RemoveAt(i);
            return i >= 0;
        }

        public static int IndexOf(List<Pair> l, string key)
        {
            for (int i = 0; i < l.Count; i++) if (string.Equals(l[i].Key, key, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        public string Format()
        {
            StringBuilder s = new StringBuilder(Head).Append('\n');
            for (int i = 0; i < Names.Count; i++) s.Append("alias ").Append(Names[i].Key).Append(' ').Append(Names[i].Line).Append('\n');
            for (int i = 0; i < Keys.Count; i++) s.Append("bind ").Append(CommandReader.Quoted(Keys[i].Key)).Append(' ').Append(Keys[i].Line).Append('\n');
            for (int i = 0; i < Kept.Count; i++) s.Append(Kept[i]).Append('\n');
            return s.ToString();
        }

        /// Reads the file; `bad` counts the lines that are neither a comment nor one of the two.
        public static OwnCommands Parse(string text, out int bad)
        {
            OwnCommands o = new OwnCommands();
            bad = 0;
            string[] lines = (text ?? "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string l = lines[i].Trim();
                if (l.Length == 0 || l == Head) continue;
                if (l[0] == '#') { o.Kept.Add(l); continue; }
                List<CommandWord> w = CommandReader.Words(l);
                if (w.Count > 2 && Is(w[0].Text, "alias") && NameFault(w[1].Text) == null) Put(o.Names, w[1].Text, l.Substring(w[2].Start));
                else if (w.Count > 2 && Is(w[0].Text, "bind")) o.Keys.Add(new Pair { Key = w[1].Text, Line = l.Substring(w[2].Start) });
                else { bad++; o.Kept.Add(l); }
            }
            return o;
        }

        private static bool Is(string word, string command) { return string.Equals(word, command, StringComparison.OrdinalIgnoreCase); }

        /// What is wrong with `name` as a command's name; null: nothing.
        public static string NameFault(string name)
        {
            bool ok = !string.IsNullOrEmpty(name) && Letter(name[0]);
            for (int i = 1; ok && i < name.Length; i++) ok = Letter(name[i]) || (name[i] >= '0' && name[i] <= '9');
            return ok ? null : "Letters and digits, one word";
        }

        private static bool Letter(char c) { return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'); }
    }

    /// A key as a runner types it on the command line: "F6", "[", "keypad 5", "shift+g".
    public sealed class KeyWords
    {
        private readonly string[] _names;
        private readonly int[] _codes;

        /// Every key's enum name and its code.
        public KeyWords(string[] names, int[] codes) { _names = names; _codes = codes; }

        public bool TryRead(string text, out int held, out int key)
        {
            held = key = 0;
            string t = Tight(text);
            // the last + parts the two, unless it is the key itself ("+", "keypad +", "shift++")
            int plus = t.Length > 1 ? t.LastIndexOf('+', t.Length - 2) : -1;
            if (Find(t, out key)) return true;
            if (plus <= 0 || !Find(t.Substring(plus + 1), out key)) return false;
            string h = t.Substring(0, plus);
            if (h == "shift") held = KeyChord.LeftShift;
            else if (h == "ctrl") held = KeyChord.LeftControl;
            else if (!Find(h, out held) && !Find("left" + h, out held)) return false;
            held = KeyChord.HeldSide(held);
            return true;
        }

        // the runner's name before Unity's: "1" is the digit's key, not a number of the enum's
        private bool Find(string t, out int code)
        {
            for (int i = 0; i < _names.Length; i++) if (Tight(KeyNames.Runner(_names[i])) == t) { code = _codes[i]; return true; }
            for (int i = 0; i < _names.Length; i++) if (Tight(_names[i]) == t) { code = _codes[i]; return true; }
            code = 0;
            return false;
        }

        private static string Tight(string s) { return (s ?? "").Replace(" ", "").ToLowerInvariant(); }
    }
}
