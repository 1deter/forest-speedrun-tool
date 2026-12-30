using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Every game event name the tool records, as one question: is this a
    // name an event can have? (T-0536: a category's `end = event <name>`
    // is checked against it, on the site and in the plugin - a typed name
    // nothing ever fires would make a category no run can finish.)
    //
    // Three sources, each the home of its own names:
    //   Data/EndgameEvents   the endgame's (Game/GameEvents fires them),
    //                        plus keycard-door-<item id>
    //   here                 the autosplitter's (Game/WorldEvents fires
    //                        them): caves, clothing, passengers, the two
    //                        starts, ropes
    //   Data/BusEvents       the game's own event bus and the rides
    // Fixed names are listed; names that carry the game's own id are
    // patterns: a number (clothing-<id>, keycard-door-<id>, passenger-<n>),
    // one of a list (cave-enter-<cave>, kill-<animal>, <ride>-start) or a
    // readable name from the game's data (built-<structure>,
    // crafted-<item>, used-<item>, story-<element>: lowercase letters,
    // digits and dashes - which structure or item exists is the game's to
    // say, not this file's).
    //
    // `autosplit` (a LiveSplit import's stand-in) is not an event.
    // Names are lower case. Pure: tested in EventNamesTests.
    // ------------------------------------------------------------------
    public static class EventNames
    {
        public const string CaveEnter = "cave-enter";
        public const string CaveExit = "cave-exit";

        /// A mark's detail for a cave the game gives no number (Data/CaveSide).
        public const string CaveNoNumber = "unnamed cave";
        public const string Clothing = "clothing";
        public const string Passenger = "passenger";
        public const string HoldInteract = "hold-interact";
        public const string FirstInput = "first-input";
        public const string RopeGrab = "rope-grab";
        public const string RopeLeave = "rope-leave";

        /// The game's CaveNames values in lower case, in its order
        /// (Cave01 = 0; NotInCaves is the surface and the endgame lab).
        public static readonly string[] Caves =
        {
            "cave01", "cave02", "cave03", "cave04", "cave05", "cave06", "cave07", "cave08", "cave09", "cave10",
            "hellcave", "snowcave", "underwatercave", "underwatercave2", "underwatercave3",
        };

        /// The runner's words for each of Caves, in its order: what a run's
        /// event track keeps for a cave entry or exit.
        public static readonly string[] CaveLabels =
        {
            "Cave 1 - Dead Cave", "Cave 2 - Hanging Cave", "Cave 3 - Wet Cave", "Cave 4 - Baby Cave",
            "Cave 5 - Submerged Cave", "Cave 6 - Lawyer Cave", "Cave 7 - Chasm Cave", "Cave 8 - Sinkhole Cave",
            "Cave 9 - Ledge Cave", "Cave 10 - Waterfall Cave", "Hell Cave", "Snow Cave",
            "Underwater Cave 1 (blueprint cave)", "Underwater Cave 2 (blueprint cave)", "Underwater Cave 3 (blueprint cave)",
        };

        /// "cave05" for its label or the id itself; null when neither.
        public static string CaveIdOf(string labelOrId)
        {
            if (string.IsNullOrEmpty(labelOrId)) return null;
            int at = Array.IndexOf(CaveLabels, labelOrId);
            if (at < 0) at = Array.IndexOf(Caves, labelOrId);
            return at >= 0 ? Caves[at] : null;
        }

        /// passenger-1 .. passenger-<this>: the found count's highest value.
        public const int Passengers = 44;

        /// True for a name an event can have. Case matters: names are
        /// lower case, as the files keep them.
        public static bool IsKnown(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;

            // The endgame.
            if (Array.IndexOf(EndgameEvents.RouteOrder, name) >= 0) return true;
            string rest;
            if ((rest = After(name, EndgameEvents.KeycardDoor)) != null) return IsNumber(rest);

            // The autosplitter's.
            if (name == CaveEnter || name == CaveExit || name == Passenger || name == HoldInteract ||
                name == FirstInput || name == RopeGrab || name == RopeLeave) return true;
            if ((rest = After(name, CaveEnter)) != null) return Array.IndexOf(Caves, rest) >= 0;
            if ((rest = After(name, CaveExit)) != null) return Array.IndexOf(Caves, rest) >= 0;
            if ((rest = After(name, Clothing)) != null) return IsNumber(rest);
            if ((rest = After(name, Passenger)) != null)
            {
                int n;
                return IsNumber(rest) && int.TryParse(rest, out n) && n >= 1 && n <= Passengers;
            }

            // The game's event bus and the rides.
            switch (name)
            {
                case BusEvents.Built: case BusEvents.Crafted: case BusEvents.Used: case BusEvents.KillEnemy:
                case BusEvents.KillAnimal: case BusEvents.HitByEnemy: case BusEvents.TreeCut: case BusEvents.Bomb:
                case BusEvents.Slept: case BusEvents.Story: case BusEvents.EndgameEnter: case BusEvents.EndgameLeave:
                case BusEvents.RideStart: case BusEvents.RideEnd:
                    return true;
            }
            for (int i = 0; i < BusEvents.Animals.Length; i++)
                if (name == BusEvents.KillOf(BusEvents.Animals[i])) return true;
            for (int i = 0; i < BusEvents.Rides.Length; i++)
                if (name == BusEvents.RideEvent(BusEvents.Rides[i], true) || name == BusEvents.RideEvent(BusEvents.Rides[i], false)) return true;
            if ((rest = After(name, BusEvents.Built)) != null || (rest = After(name, BusEvents.Crafted)) != null ||
                (rest = After(name, BusEvents.Used)) != null || (rest = After(name, BusEvents.Story)) != null)
                return IsSlug(rest);
            return false;
        }

        // "cave06" for ("cave-enter-cave06", "cave-enter"); null when
        // `name` is not `general` + "-" + something.
        private static string After(string name, string general)
        {
            return name.Length > general.Length + 1 && name[general.Length] == '-' &&
                   string.CompareOrdinal(name, 0, general, 0, general.Length) == 0
                ? name.Substring(general.Length + 1) : null;
        }

        private static bool IsNumber(string s)
        {
            if (s.Length == 0 || s.Length > 9) return false;
            for (int i = 0; i < s.Length; i++) if (s[i] < '0' || s[i] > '9') return false;
            return true;
        }

        // Lowercase letters, digits and single dashes, no dash at an end
        // (Data/BusEvents.Slug's output).
        private static bool IsSlug(string s)
        {
            if (s.Length == 0 || s[0] == '-' || s[s.Length - 1] == '-') return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '-') { if (s[i - 1] == '-') return false; continue; }
                if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9')) return false;
            }
            return true;
        }
    }
}
