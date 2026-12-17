using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The words the 100% lists use for the game's own pieces (T-0910; mock
    // docs/mocks/T-0712-lists.html): Timmy's drawings by their id and the
    // survival book's to-do tasks by a neutral key (src/Game/SurvivalBookReader
    // maps the game's fields to the keys; no game name lives here, rule 1).
    // That DrawingPickUp._id indexes Prefabs.TimmyDrawingsMats is from IL
    // (src/Game/DrawingsReader.cs); WHICH drawing each id is, is only the
    // mock's, so the names are off (DrawingsNamed) until the bridge read in
    // tasks/notes/T-0910.md confirms them (rule 7). The to-do wording is the
    // mock's too, not yet checked against the game's own text. Pure, tested.
    // ------------------------------------------------------------------
    public static class BookWords
    {
        /// The one switch for the mock's drawing names: false until each id's drawing is read in game.
        public const bool DrawingsNamed = false;

        /// The eight drawings' ids in the mock's order (the game's materials 4 and 7 are not drawings in the list, per the mock: unconfirmed).
        public static readonly int[] DrawingIds = { 1, 2, 3, 5, 6, 8, 9, 10 };
        private static readonly string[] DrawingNames =
        {
            "Cannibal", "Plane taking off", "Cave barricade", "Red man", "Sinkhole", "Rebreather", "Vault door", "Timmy and dad"
        };

        /// "Drawing 3" for a drawing's id; with DrawingsNamed on and the id in the list, "3 Cave barricade".
        public static string Drawing(int id) { return Drawing(id, DrawingsNamed); }

        public static string Drawing(int id, bool named)
        {
            if (named)
                for (int i = 0; i < DrawingIds.Length; i++)
                    if (DrawingIds[i] == id) return id + " " + DrawingNames[i];
            return "Drawing " + id;
        }

        /// A to-do task's words from a neutral key ("timmy", "shelter", "food", "sinkhole", "passengers", "cave" + n);
        /// a key it does not know is read as words (Words). The Game side picks the key from the field.
        public static string Todo(string key, int n)
        {
            if (string.IsNullOrEmpty(key)) return "Unknown";
            switch (key)
            {
                case "timmy": return "Find Timmy";
                case "shelter": return "Build a shelter";
                case "food": return "Find food";
                case "sinkhole": return "Explore the sinkhole";
                case "passengers": return "Find the passengers";
                case "cave": return n >= 1 ? "Explore cave " + n : "Explore a cave";
            }
            return Words(key);
        }

        /// "FoundBoar" / "cave_1_tab" as words; a trailing "TodoTask" dropped.
        public static string Words(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "Unknown";
            if (raw.EndsWith("TodoTask", StringComparison.Ordinal) && raw.Length > 8) raw = raw.Substring(0, raw.Length - 8);
            System.Text.StringBuilder sb = new System.Text.StringBuilder(raw.Length + 4);
            bool lastWasSpace = true;
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '_' || c == '-')
                {
                    if (!lastWasSpace) { sb.Append(' '); lastWasSpace = true; }
                    continue;
                }
                if (!lastWasSpace && char.IsUpper(c) && i > 0 && !char.IsUpper(raw[i - 1])) { sb.Append(' '); sb.Append(c); lastWasSpace = false; continue; }
                sb.Append(sb.Length == 0 ? char.ToUpperInvariant(c) : c);
                lastWasSpace = false;
            }
            string text = sb.ToString().Trim();
            return text.Length == 0 ? "Unknown" : text;
        }
    }
}
