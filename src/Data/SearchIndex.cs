using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The search menu's entries (T-0767, groundwork for T-0713): one list
    // of rows instead of five parallel lists in MainWindowModule.Modes.
    //
    //   Label  what the row shows, in capitals like the game's menus
    //   Match  what the query is ranked against (SearchRank): the
    //          caller's match words, a space, then the label
    //   Kind   SearchLabels.Kind*: what Enter does, and the row's tag
    //   Target what the row acts on (a tab index, a hotkey binding, a HUD
    //          line, a config entry, or an Action for KindAction)
    //   Help   the help page's one line for it ("" none)
    //
    // Modules add their own rows through OverlayModule.AddSearchEntries
    // (docs/post-v1/search-menu.md). Pure data: no Unity, no game.
    // ------------------------------------------------------------------
    public sealed class SearchIndex
    {
        public const int HelpWidth = 90;

        public sealed class Entry
        {
            public readonly string Label;
            public readonly string Match;
            public readonly int Kind;
            public readonly object Target;
            public readonly string Help;

            internal Entry(string label, string match, int kind, object target, string help)
            {
                Label = label; Match = match; Kind = kind; Target = target; Help = help;
            }
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private readonly List<string> _match = new List<string>();

        public int Count { get { return _entries.Count; } }

        public Entry this[int i] { get { return _entries[i]; } }

        /// What SearchRank.Rank ranks: one string per entry, in order.
        public IList<string> MatchTexts { get { return _match; } }

        public void Clear()
        {
            _entries.Clear();
            _match.Clear();
        }

        /// A row. `label` is shown upper-cased; the query matches `words`
        /// and the label; `help` is cut to one line for the help page.
        public void Add(string label, string words, int kind, object target, string help)
        {
            if (label == null) label = "";
            string match = words + " " + label;   // as the menu always built it (ranking unchanged)
            Entry e = new Entry(label.ToUpperInvariant(), match, kind, target, SearchLabels.OneLine(help, HelpWidth));
            _entries.Add(e);
            _match.Add(match);
        }
    }
}
