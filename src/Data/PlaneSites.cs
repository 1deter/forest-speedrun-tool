using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The 12 plane crash sites of a new game (T-0547 / T-0595; game-notes
    // *A new game: the plane crash site, the opening skip and the start
    // values*).
    //
    // The game draws `crashSite` as an INDEX into PlaneCrashLocations.
    // markers: the active objects tagged `crashMarker`, ordered by name as
    // strings - so `planecrashPos10` comes before `planecrashPos2`. A spawn
    // is named by its marker (`planecrashPos14`), never by the index, and
    // resolved against the live array at the moment of the pick
    // (Game/NewGameStart): a game update that adds, removes or reorders
    // markers cannot move a run's spawn silently - an unknown name refuses
    // the start instead.
    //
    // Runners never see the marker names (author, 2026-12-09: human names,
    // T-0596); the logs, the config and the spot file keep them. The names
    // are the community's: the Forest wiki's plane-spawn table (its map links
    // carry these coordinates to 2 m) names eight - Geese Lake, Film Crew
    // Camp, Sinkhole, Pond Camp, Yacht, Center Village, Main Village (two);
    // the rest take the nearest place runners know (theforestmap.com's
    // Camping Site label, the Cave 2 / Cave 4 mouths), and the three by the
    // main village add where they lie from it (+z is south, +x west).
    // ------------------------------------------------------------------
    public static class PlaneSites
    {
        /// One site: its marker and where its wreck ends up (the marker's
        /// `HullRef` child; bridge 2026-12-09).
        public sealed class Site
        {
            public readonly string Marker;
            /// What a runner sees: where the wreck is, as runners say it.
            public readonly string Name;
            public readonly float X, Y, Z, Yaw;

            public Site(string marker, string name, float x, float y, float z, float yaw)
            {
                Marker = marker; Name = name; X = x; Y = y; Z = z; Yaw = yaw;
            }
        }

        /// Where the player wakes above a wreck's `HullRef`: +2.9 m (bridge
        /// 2026-12-09, at control: planecrashPos14 +2.88, planecrashPos2
        /// +2.93). A new-game spot with no spawn of its own gets the wreck
        /// plus this (DefaultSpawn): its Go and the map need one.
        public const float WakeAbove = 2.9f;

        /// The 12 active markers in the game's own order (index = crashSite).
        public static readonly Site[] All =
        {
            new Site("planecrashPos1", "Main Village South", -577.19f, 127.62f, 1437.10f, 333.3f),
            new Site("planecrashPos10", "Cave 4", -117.11f, 90.21f, 1496.41f, 317.9f),
            new Site("planecrashPos11", "Main Village North", -928.96f, 130.51f, 998.02f, 31.4f),
            new Site("planecrashPos12", "Center Village", -211.94f, 171.54f, 563.20f, 281.3f),
            new Site("planecrashPos14", "Geese Lake", 893.66f, 97.24f, 349.33f, 290.6f),
            new Site("planecrashPos2", "Camping Site", 239.32f, 69.85f, 849.33f, 20.3f),
            new Site("planecrashPos3", "Pond Camp", 443.30f, 69.98f, 645.09f, 240.9f),
            new Site("planecrashPos4", "Film Crew Camp", 816.57f, 88.10f, 621.10f, 121.5f),
            new Site("planecrashPos5", "Cave 2", -246.74f, 167.24f, 417.52f, 174.8f),
            new Site("planecrashPos7", "Sinkhole", 447.31f, 81.60f, 246.90f, 97.0f),
            new Site("planecrashPos8", "Yacht", 355.70f, 66.27f, 1055.42f, 10.6f),
            new Site("planecrashPos9", "Main Village Southwest", -437.69f, 128.03f, 1416.01f, 296.1f),
        };

        /// The runner's name for a marker; the marker itself when it is no site.
        public static string NameOf(string marker)
        {
            Site s = Find(marker);
            return s != null ? s.Name : (marker ?? "");
        }

        /// PlaneSites.All's indexes in name order: how a picker lists them.
        public static int[] ByName()
        {
            int[] order = new int[All.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Array.Sort(order, delegate(int a, int b) { return string.CompareOrdinal(All[a].Name, All[b].Name); });
            return order;
        }

        /// The site with that marker name (exact, as the game names it), null when none.
        public static Site Find(string marker)
        {
            if (string.IsNullOrEmpty(marker)) return null;
            for (int i = 0; i < All.Length; i++)
                if (string.Equals(All[i].Marker, marker, StringComparison.Ordinal)) return All[i];
            return null;
        }

        /// The game's order for these names: by name as strings, so
        /// "planecrashPos10" sorts before "planecrashPos2". Ordinal: the
        /// names are ASCII letters and digits, where the game's default
        /// string order and the ordinal one agree.
        public static string[] GameOrder(IEnumerable<string> names)
        {
            List<string> list = new List<string>(names);
            list.Sort(StringComparer.Ordinal);
            return list.ToArray();
        }

        /// `marker`'s index in the live markers' names (the array the game
        /// indexes with crashSite), -1 when it is not there.
        public static int IndexIn(IList<string> liveNames, string marker)
        {
            if (liveNames == null || string.IsNullOrEmpty(marker)) return -1;
            for (int i = 0; i < liveNames.Count; i++)
                if (string.Equals(liveNames[i], marker, StringComparison.Ordinal)) return i;
            return -1;
        }

        /// The difficulties a new game starts at (TitleScreen.OnNewGame's
        /// DifficultyModes, bridge 2026-12-09). Creative is a game type, not
        /// one of them.
        public static readonly string[] Difficulties = { "Peaceful", "Normal", "Hard", "HardSurvival" };

        /// `name` as the game spells it (case ignored), null when it is not one.
        public static string Difficulty(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < Difficulties.Length; i++)
                if (string.Equals(Difficulties[i], name, StringComparison.OrdinalIgnoreCase)) return Difficulties[i];
            return null;
        }

        /// A spot file's `newgame = <difficulty> <marker>` value. Null on
        /// success (both set, spelled as the game does), else why not.
        public static string ParseNewGame(string value, out string difficulty, out string marker)
        {
            difficulty = "";
            marker = "";
            string[] p = (value ?? "").Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length != 2) return "bad newgame (<difficulty> <plane spawn>): " + value;
            string d = Difficulty(p[0]);
            if (d == null) return "bad newgame difficulty (" + string.Join(", ", Difficulties) + "): " + p[0];
            Site s = Find(p[1]);
            if (s == null) return "bad newgame plane spawn (planecrashPos1 ... planecrashPos14): " + p[1];
            difficulty = d;
            marker = s.Marker;
            return null;
        }

        /// A new-game spot's spawn when it names none: above the wreck, at its yaw.
        public static bool DefaultSpawn(string marker, out float x, out float y, out float z, out float yaw)
        {
            Site s = Find(marker);
            x = y = z = yaw = 0f;
            if (s == null) return false;
            x = s.X; y = s.Y + WakeAbove; z = s.Z; yaw = s.Yaw;
            return true;
        }

        public static string FormatNewGame(string difficulty, string marker)
        {
            return difficulty + " " + marker;
        }
    }
}
