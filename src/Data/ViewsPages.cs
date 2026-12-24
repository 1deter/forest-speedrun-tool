using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The Views tab as pages (T-0763; mock docs/mocks/T-0712-views.html rev 4,
    // ui-pass 8.6). Pure: the page row's order and titles, and the one line
    // a band says when it has nothing to list (a band left empty with no
    // reason read as a dead view: audit 2026-12-17, Views 4).
    // ------------------------------------------------------------------
    public static class ViewsPages
    {
        public const int World = 0, RunLines = 1, Replay = 2;

        public static readonly string[] Titles = { "WORLD", "RUN LINES", "REPLAY" };

        /// WORLD is always there; the two others are the practice file's run lines and replay
        /// (their parts are registered by it), so they show only when it is loaded.
        public static bool PageOn(int page, bool runLinesPart, bool replayPart)
        {
            return page == World || (page == RunLines && runLinesPart) || (page == Replay && replayPart);
        }

        /// The page row is a choice between two or more pages: with WORLD alone there is none (I-0241).
        public static bool RowShown(bool runLinesPart, bool replayPart) { return runLinesPart || replayPart; }

        /// The page to show: the wanted one when it is on, else WORLD.
        public static int Resolve(int wanted, bool runLinesPart, bool replayPart)
        {
            return wanted >= World && wanted <= Replay && PageOn(wanted, runLinesPart, replayPart) ? wanted : World;
        }

        /// What LARGEST DRAWN says in place of its rows ("" while there are rows).
        public static string LargestReason(bool colliders, bool triggers, int drawn, int hiddenBySize, int hiddenByName)
        {
            if (drawn > 0) return "";
            if (!colliders && !triggers) return "Colliders and triggers off: nothing drawn.";
            int hidden = hiddenBySize + hiddenByName;
            if (hidden > 0) return "Nothing drawn here: " + hidden.ToString(CultureInfo.InvariantCulture) + " hidden by size or name.";
            return "Nothing drawn near here.";
        }

        /// What HIDDEN says in place of its rows ("" while a name is listed).
        public static string HiddenReason(bool colliders, bool triggers, int names)
        {
            if (names > 0) return "";
            if (!colliders && !triggers) return "Colliders and triggers off: nothing to hide.";
            return "Nothing hidden.";
        }
    }
}
