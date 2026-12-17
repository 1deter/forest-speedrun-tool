using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The words the 100% lists use for the game's own pieces (T-0910; mock
    // docs/mocks/T-0712-lists.html): Timmy's drawings by their id and the
    // survival book's to-do tasks by their field. The ids and fields are
    // from the game (docs/game-notes.md: DrawingPickUp._id indexes
    // Prefabs.TimmyDrawingsMats; SerializableSurvivalBookTodo's _son,
    // _camp, _food, _cave1.._cave10, SinkHoleTodoTask, PassengersTodoTask);
    // the wording is the mock's. Pure, tested.
    // ------------------------------------------------------------------
    public static class BookWords
    {
        /// The eight drawings' ids, in the mock's order (the game's materials 4 and 7 are not drawings in the list).
        public static readonly int[] DrawingIds = { 1, 2, 3, 5, 6, 8, 9, 10 };
        private static readonly string[] DrawingNames =
        {
            "Cannibal", "Plane taking off", "Cave barricade", "Red man", "Sinkhole", "Rebreather", "Vault door", "Timmy and dad"
        };

        /// "3 Cave barricade" for a drawing's id; "Drawing 4" for an id the list does not name.
        public static string Drawing(int id)
        {
            for (int i = 0; i < DrawingIds.Length; i++)
                if (DrawingIds[i] == id) return id + " " + DrawingNames[i];
            return "Drawing " + id;
        }

        /// A to-do task's name from its field ("_cave3" -> "Explore cave 3", "_son" -> "Find Timmy");
        /// a field it does not know is read as words ("FindMeganTodoTask" -> "Find Megan").
        public static string Todo(string field)
        {
            if (string.IsNullOrEmpty(field)) return "Unknown";
            string f = field.TrimStart('_');
            string low = f.ToLowerInvariant();
            if (low == "son" || low == "findtimmytodotask") return "Find Timmy";
            if (low == "camp") return "Build a shelter";
            if (low == "food") return "Find food";
            if (low == "sinkholetodotask") return "Explore the sinkhole";
            if (low == "passengerstodotask") return "Find the passengers";
            if (low.StartsWith("cave") && low.Length > 4)
            {
                int n;
                if (int.TryParse(low.Substring(4), out n) && n >= 1 && n <= 10) return "Explore cave " + n;
            }
            return Words(f);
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
