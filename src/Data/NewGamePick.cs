using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The Runs tab's new-game start picks (T-0539; author 2026-12-09): for a
    // category with `start = newgame`, the difficulty (only when the
    // category allows more than one) and the plane spawn of the 12. No
    // default spawn of our own (the category's suggested one, when it has
    // one, until the runner picks) - Start waits for a pick - and the pick is remembered
    // per category (one config string, "id=Difficulty planecrashPosN;...").
    // Runners see the sites' names (PlaneSites.Site.Name, T-0596), never the
    // marker.
    // ------------------------------------------------------------------
    public static class NewGamePick
    {
        /// Why a category with no new-game start cannot be run (T-0574: no start by hand).
        public const string NeedsUpdate = "This category needs a newer version of ForestOverlay. Update, then start it.";
        public const string NoNewGame = "This category has no new game to start, so it can't be run here yet.";
        /// What Start says while no spawn is picked.
        public const string PickSpawnFirst = "Pick a spawn first.";

        /// The runner's name for the site at `index` of PlaneSites.All ("Yacht").
        public static string SpawnLabel(int index) { return PlaneSites.All[index].Name; }

        /// The category's remembered pick: the difficulty (a valid one for
        /// the category: the stored one, else Normal when allowed, else the
        /// category's first) and the spawn's marker ("" = none picked, also
        /// when the stored one is no longer a site).
        public static void Get(string stored, RunCategory cat, out string difficulty, out string spawn)
        {
            string d, m;
            Find(stored, cat != null ? cat.Id : "", out d, out m);
            difficulty = Difficulty(cat, d);
            // Nothing stored (or a site that is gone): the category's suggested spawn (T-0545 slice 2);
            // the runner's own pick always wins.
            spawn = PlaneSites.Find(m) != null ? m : (cat != null && PlaneSites.Find(cat.Spawn) != null ? cat.Spawn : "");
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
            if (cat == null || !cat.StartsAsNewGame) return NoNewGame;
            // Its clock or end is one this version cannot read (RunCategory
            // .Refused): the run would start or end by the wrong rule.
            if (cat.Refused.Count > 0) return NeedsUpdate;
            if (PlaneSites.Find(spawn) == null) return PickSpawnFirst;
            if (Array.IndexOf(cat.NewGameDifficulties(), difficulty) < 0) return "Pick a difficulty first.";
            return null;
        }

        /// The chain header's spot field for a new-game attempt: names the difficulty and spawn.
        public static string ChainSpot(string difficulty, string spawn) { return "newgame " + difficulty + " " + spawn; }
    }
}
