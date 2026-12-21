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

        /// The row's text after pasting `clip` into `had`: a clip that is a whole place replaces
        /// what was there, anything else is added to it. Never cut short, which would change a
        /// number unseen: a place too long for the row is written with two decimals, other text
        /// too long leaves the row as it was.
        public static string Paste(string had, string clip)
        {
            had = had ?? "";
            if (string.IsNullOrEmpty(clip)) return had;
            // line breaks part numbers as spaces do; the typographic minus signs are a minus
            string raw = clip.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ').Replace('\u2212', '-').Replace('\u2013', '-').Trim();
            Vector3 v;
            // read before the letters go: "1.2e-05" is a number, "1.2-05" is not
            if (TryRead(raw, out v))
            {
                string kept = TriggerParser.TidyCoords(TriggerParser.FilterCoords(raw));
                Vector3 same;
                if (kept.Length <= Max && TriggerParser.ParseCoords(kept, out same) && same.x == v.x && same.y == v.y && same.z == v.z) return kept;
                return TriggerParser.Num(v.x) + " " + TriggerParser.Num(v.y) + " " + TriggerParser.Num(v.z);
            }
            string text = TriggerParser.TidyCoords(TriggerParser.FilterCoords(raw));
            if (!TryRead(text, out v)) text = had + text;
            return text.Length <= Max ? text : had;
        }
    }
}
