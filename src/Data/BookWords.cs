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
    // book's own text, read live (T-0921). Pure, tested.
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

        /// A to-do task's words from a neutral key. The wording is the book's own text, read live (T-0921, game-notes
        /// *Survival book*), first letter capitalised ("Timmy" a name). "cave" + n is the nth cave's own line. A key it
        /// does not know is read as words (Words). The Game side picks the key from the field (SurvivalBookReader.TaskWords).
        public static string Todo(string key, int n)
        {
            if (string.IsNullOrEmpty(key)) return "Unknown";
            switch (key)
            {
                case "timmy": return "Find Timmy";
                case "camp": return "Set up camp";
                case "food": return "Find and cook food";
                case "defenses": return "Set up defenses";
                case "redman": return "Find the red man";
                case "climbingaxe": return "Find way to climb rock walls";
                case "rebreather": return "Find way to stay underwater longer";
                case "sinkhole": return "Find a way into the sinkhole";
                case "passengers": return "Find the missing plane passengers";
                case "megan": return "Find a new sacrifice";
                case "sacrifice": return "Find live sacrifice";
                case "cave":
                    if (n >= 1 && n <= CaveWords.Length) return CaveWords[n - 1];
                    return "Explore a cave";
            }
            return Words(key);
        }

        private static readonly string[] CaveWords =
        {
            "Explore dead cave", "Explore hanging cave", "Explore wet cave", "Keep exploring hanging cave", "Explore submerged cave",
            "Explore lawyers cave", "Explore chasm cave", "Explore sinkhole cave", "Explore ledge cave", "Explore waterfall cave"
        };

        /// "FoundBoar" / "cave_1_tab" as words.
        public static string Words(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "Unknown";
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
