using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // One line of text being typed, with a caret that moves (T-1441: the
    // command line; a value typed in place has none, Data/CaretEdit). Pure.
    // ------------------------------------------------------------------
    public sealed class LineEdit
    {
        public const int Max = 400;

        public string Text { get; private set; }
        /// 0..Text.Length: the caret stands before this letter.
        public int Caret { get; private set; }
        /// Ctrl+A: Backspace or Delete then clears it, a letter replaces it.
        public bool AllSelected { get; private set; }

        public LineEdit() { Text = ""; }

        public bool AtEnd { get { return Caret == Text.Length; } }

        /// The whole text, the caret after it.
        public void Set(string text)
        {
            text = text ?? "";
            Text = text.Length > Max ? text.Substring(0, Max) : text;
            Caret = Text.Length;
            AllSelected = false;
        }

        /// Typed or pasted text at the caret; line breaks and tabs become spaces. False: nothing went in.
        public bool Insert(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            char[] c = s.ToCharArray();
            int n = 0;
            for (int i = 0; i < c.Length; i++)
            {
                char k = c[i] == '\n' || c[i] == '\t' ? ' ' : c[i];
                if (k >= ' ' && k != '\u007f' && !Unseen(k)) c[n++] = k;
            }
            if (AllSelected) Set("");
            n = Math.Min(n, Max - Text.Length);
            if (n <= 0) return false;
            Text = Text.Insert(Caret, new string(c, 0, n));
            Caret += n;
            return true;
        }

        // Pasted text can bring marks nobody sees (a byte order mark, spaces of no width), and a word with one is no word.
        private static bool Unseen(char k) { return k == '\ufeff' || k == '\u00ad' || k == '\u2060' || (k >= '\u200b' && k <= '\u200f'); }

        /// `word`: up to the word's start (Ctrl).
        public bool Backspace(bool word)
        {
            if (AllSelected) { Set(""); return true; }
            int from = word ? WordLeft() : Math.Max(0, Caret - 1);
            if (from == Caret) return false;
            Text = Text.Remove(from, Caret - from);
            Caret = from;
            return true;
        }

        public bool Delete(bool word)
        {
            if (AllSelected) { Set(""); return true; }
            int to = word ? WordRight() : Math.Min(Text.Length, Caret + 1);
            if (to == Caret) return false;
            Text = Text.Remove(Caret, to - Caret);
            return true;
        }

        public void Left(bool word) { Move(AllSelected ? 0 : word ? WordLeft() : Caret - 1); }
        public void Right(bool word) { Move(AllSelected ? Text.Length : word ? WordRight() : Caret + 1); }
        public void Home() { Move(0); }
        public void End() { Move(Text.Length); }
        public void CaretTo(int i) { Move(i); }
        public void SelectAll() { AllSelected = Text.Length > 0; }

        private void Move(int to)
        {
            Caret = Math.Max(0, Math.Min(Text.Length, to));
            AllSelected = false;
        }

        private int WordLeft()
        {
            int i = Caret;
            while (i > 0 && Text[i - 1] == ' ') i--;
            while (i > 0 && Text[i - 1] != ' ') i--;
            return i;
        }

        private int WordRight()
        {
            int i = Caret;
            while (i < Text.Length && Text[i] != ' ') i++;
            while (i < Text.Length && Text[i] == ' ') i++;
            return i;
        }
    }
}
