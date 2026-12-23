using System;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The text of Views > WORLD's Go to row (T-0451; mock docs/mocks/
    // T-0451.html): typed or pasted "x y z", commas allowed. Pure: what a
    // paste becomes, when the text reads as a place, when it is red.
    // The numbers are TriggerParser's, as a spot's own coordinates.
    // ------------------------------------------------------------------
    public static class GoToText
    {
        /// The most letters the row takes: three numbers with two decimals and room to spare.
        public const int Max = 40;
        /// No place in the game is near this far out; a mistyped number is not flown to.
        public const float Limit = 10000f;

        private static readonly char[] Between = { ' ', ',' };

        /// A letter the row takes; every other one is dropped as it is typed.
        public static bool Takes(char c) { return TriggerParser.CoordsChar(c); }

        /// Three numbers inside the limit: a place to go to.
        public static bool TryRead(string text, out Vector3 to)
        {
            if (TriggerParser.ParseCoords(text, out to) && Inside(to.x) && Inside(to.y) && Inside(to.z)) return true;
            to = Vector3.zero;
            return false;
        }

        /// Every coordinate inside the limit.
        public static bool Within(Vector3 p) { return Inside(p.x) && Inside(p.y) && Inside(p.z); }

        // NaN is not inside either
        private static bool Inside(float v) { return v >= -Limit && v <= Limit; }

        /// The text cannot become a place by typing on: red while it is typed. A half-typed
        /// one ("12 -") is not; ENTER on it is what turns it red.
        public static bool Broken(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string[] p = text.Split(Between, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length > 3) return true;
            char end = text[text.Length - 1];
            bool open = end != ' ' && end != ',';   // the last number is still being typed
            for (int i = 0; i < p.Length; i++)
            {
                if (open && i == p.Length - 1 && (p[i] == "-" || p[i] == "." || p[i] == "-.")) continue;
                float v;
                if (!TriggerParser.F(p[i], out v) || !Inside(v)) return true;
            }
            return false;
        }

        /// What of `raw` is numbers: a word goes with the digits in it ("Vector3(1, 2, 3)", "x1=10"),
        /// a space in its place, so nothing outside the numbers ever joins one.
        private static string Numbers(string raw)
        {
            var sb = new System.Text.StringBuilder(raw.Length);
            int i = 0;
            while (i < raw.Length)
            {
                char c = raw[i];
                if (char.IsLetter(c) || c == '_')
                {
                    while (i < raw.Length && (char.IsLetterOrDigit(raw[i]) || raw[i] == '_')) i++;
                    c = ' ';
                }
                else i++;
                if (!Takes(c)) c = ' ';
                if (c != ' ' || (sb.Length > 0 && sb[sb.Length - 1] != ' ')) sb.Append(c);
            }
            return sb.ToString().Trim(' ', ',');
        }

        /// The row's text after pasting `clip` into `had`: a clip that is a whole place replaces
        /// what was there, anything else is added to it as numbers of its own. Never cut short, which would change a
        /// number unseen: a place too long for the row is written with two decimals, other text
        /// too long leaves the row as it was.
        public static string Paste(string had, string clip)
        {
            had = had ?? "";
            if (string.IsNullOrEmpty(clip)) return had;
            // the typographic minus signs are a minus
            string raw = clip.Replace('\u2212', '-').Replace('\u2013', '-').Trim();
            Vector3 v;
            string kept = Numbers(raw);
            // the clip as it is first: "1.2e-05" is a number, not a 1.2 and a -05
            if (TryRead(raw, out v) || TryRead(kept, out v))
            {
                Vector3 same;
                if (kept.Length <= Max && TriggerParser.ParseCoords(kept, out same) && same.x == v.x && same.y == v.y && same.z == v.z) return kept;
                return TriggerParser.Num(v.x) + " " + TriggerParser.Num(v.y) + " " + TriggerParser.Num(v.z);
            }
            if (kept.Length == 0) return had;
            char last = had.Length > 0 ? had[had.Length - 1] : ' ';
            string text = had + (last == '.' || (last >= '0' && last <= '9') ? " " : "") + kept;
            return text.Length <= Max ? text : had;
        }
    }
}
