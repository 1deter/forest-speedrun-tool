using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The command line's run <category> [difficulty] [plane spawn] (T-2194):
    // the lists of the two after the category, as the category's page has
    // them, and which of the two a word is. Either can be left out, and they
    // may come in either order: no difficulty has a crash site's name. Pure.
    // ------------------------------------------------------------------
    public static class RunWords
    {
        public const string Difficulty = "difficulty", Spawn = "plane spawn";

        /// The page's row of the two: a category that starts as a new game, not from a saved spot.
        public static bool Picks(RunCategory cat) { return cat != null && cat.StartsAsNewGame && !SpotStart.HasRunSpot(cat); }

        /// The difficulties to pick from; none when there is only one, as on the page.
        public static List<CommandValue> Difficulties(RunCategory cat, string now)
        {
            List<CommandValue> l = new List<CommandValue>();
            string[] all = RunsBoard.Difficulties(cat);
            for (int i = 0; all.Length > 1 && i < all.Length; i++)
                l.Add(new CommandValue(RunsBoard.DifficultyName(all[i]), all[i] == now ? "NOW" : ""));
            return l;
        }

        /// The crash sites by name. `now`, `suggested`: markers.
        public static List<CommandValue> Spawns(string now, string suggested)
        {
            List<CommandValue> l = new List<CommandValue>();
            int[] order = PlaneSites.ByName();
            for (int i = 0; i < order.Length; i++)
            {
                PlaneSites.Site s = PlaneSites.All[order[i]];
                l.Add(new CommandValue(s.Name, s.Marker == now ? "NOW" : s.Marker == suggested ? "SUGGESTED" : ""));
            }
            return l;
        }

        /// The word after the category starts a crash site's name and no difficulty's: the difficulty was left out.
        public static bool SpawnFirst(string typed, List<CommandValue> difficulties)
        {
            if (difficulties.Count == 0) return true;
            if (string.IsNullOrEmpty(typed) || Starts(typed, difficulties)) return false;
            return Starts(typed, Spawns("", ""));
        }

        private static bool Starts(string typed, List<CommandValue> values)
        {
            for (int i = 0; i < values.Count; i++) if (CommandReader.Score(typed, values[i].Text) >= 80f) return true;   // its start, or a later word's
            return false;
        }

        /// The difficulty that `name` is on the page ("Hard" for Hard), or null.
        public static string DifficultyOf(RunCategory cat, string name)
        {
            string[] all = RunsBoard.Difficulties(cat);
            for (int i = 0; i < all.Length; i++) if (CommandReader.SameName(RunsBoard.DifficultyName(all[i]), name)) return all[i];
            return null;
        }

        /// The marker of the crash site `name`, or null.
        public static string MarkerOf(string name)
        {
            for (int i = 0; i < PlaneSites.All.Length; i++) if (CommandReader.SameName(PlaneSites.All[i].Name, name)) return PlaneSites.All[i].Marker;
            return null;
        }
    }
}
