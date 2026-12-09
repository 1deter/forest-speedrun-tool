using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The Runs tab's new-game start picks (T-0539; author 2026-12-09): for a
    // category with `start = newgame`, the difficulty (only when the
    // category allows more than one) and the plane spawn of the 12. No
    // default spawn - Start waits for a pick - and the pick is remembered
    // per category (one config string, "id=Difficulty planecrashPosN;...").
    // Runners see "Spawn 1".."Spawn 12" in PlaneSites.All's order until the
    // sites have names (T-0596), never the marker.
    // ------------------------------------------------------------------
    public static class NewGamePick
    {
        /// What Start says while no spawn is picked.
        public const string PickSpawnFirst = "Pick a spawn first.";

        /// "Spawn 3" for the site at `index` of PlaneSites.All.
        public static string SpawnLabel(int index) { return "Spawn " + (index + 1); }

        /// The category's remembered pick: the difficulty (a valid one for
        /// the category: the stored one, else Normal when allowed, else the
        /// category's first) and the spawn's marker ("" = none picked, also
        /// when the stored one is no longer a site).
        public static void Get(string stored, RunCategory cat, out string difficulty, out string spawn)
        {
            string d, m;
            Find(stored, cat != null ? cat.Id : "", out d, out m);
            difficulty = Difficulty(cat, d);
            spawn = PlaneSites.Find(m) != null ? m : "";
        }

        /// The difficulty to start at: `want` when the category allows it, else Normal when it does, else the first it allows.
        public static string Difficulty(RunCategory cat, string want)
        {
            string[] list = cat != null ? cat.NewGameDifficulties() : PlaneSites.Difficulties;
            if (!string.IsNullOrEmpty(want) && Array.IndexOf(list, want) >= 0) return want;
            if (Array.IndexOf(list, "Normal") >= 0) return "Normal";
            return list[0];
        }

        /// The stored string with this category's pick set (others kept, in order).
        public static string Set(string stored, string categoryId, string difficulty, string spawn)
        {
            List<string> keep = new List<string>();
            if (!string.IsNullOrEmpty(stored))
            {
                string[] parts = stored.Split(';');
                for (int i = 0; i < parts.Length; i++)
                {
                    int eq = parts[i].IndexOf('=');
                    if (eq <= 0 || parts[i].Substring(0, eq) == categoryId) continue;
                    keep.Add(parts[i]);
                }
            }
            keep.Add(categoryId + "=" + difficulty + " " + spawn);
            return string.Join(";", keep.ToArray());
        }

        private static void Find(string stored, string categoryId, out string difficulty, out string spawn)
        {
            difficulty = spawn = "";
            if (string.IsNullOrEmpty(stored) || string.IsNullOrEmpty(categoryId)) return;
            string[] parts = stored.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                int eq = parts[i].IndexOf('=');
                if (eq <= 0 || parts[i].Substring(0, eq) != categoryId) continue;
                string[] v = parts[i].Substring(eq + 1).Split(' ');
                difficulty = v.Length > 0 ? v[0] : "";
                spawn = v.Length > 1 ? v[1] : "";
                return;
            }
        }

        /// Why Start is greyed, null when it can start.
        public static string BlockedReason(RunCategory cat, string difficulty, string spawn)
        {
            if (cat == null || !cat.StartsAsNewGame) return "This category starts by hand.";
            if (PlaneSites.Find(spawn) == null) return PickSpawnFirst;
            if (Array.IndexOf(cat.NewGameDifficulties(), difficulty) < 0) return "Pick a difficulty first.";
            return null;
        }

        /// The chain header's spot field for a new-game attempt: names the difficulty and spawn.
        public static string ChainSpot(string difficulty, string spawn) { return "newgame " + difficulty + " " + spawn; }
    }
}
