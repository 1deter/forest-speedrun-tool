namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The overlay's features (T-0786; the first-open box and Settings > GENERAL's
    // OVERLAY FEATURES, mock docs/mocks/T-0712-first-open.html, author 2026-12-16).
    // Spots are always there; every other feature is a tick, all off at first.
    // A feature that is off has no tab, no Settings page, no keys and no HUD
    // piece - hidden, never reset: its settings stay as left. Replaces Basic /
    // Advanced. Pure: the config and the drawing are Core/OverlayFeatures.
    // ------------------------------------------------------------------
    public enum Feature
    {
        None = 0,   // always on (spots)
        Timing = 1,
        Views = 2,
        Collect = 3,   // the 100% tab
        Paint = 4,
        Game = 5,
        Online = 6
    }

    /// What a key event means to the first-open box (T-0786): pure, so the run file's path is tested.
    public enum FeatureBoxKey { None, Answer, Toggle }

    public static class FeatureBox
    {
        /// ENTER answers, A takes everything / nothing - only while the box is on (the practice file
        /// loaded, not answered) and no text field has the keys; never in the run file.
        public static FeatureBoxKey Decide(bool boxOn, bool enter, bool a, bool modifier, bool typing)
        {
            if (!boxOn) return FeatureBoxKey.None;
            if (enter) return FeatureBoxKey.Answer;
            if (a && !modifier && !typing) return FeatureBoxKey.Toggle;
            return FeatureBoxKey.None;
        }

        /// The box's width in menu units (T-0812): the mock's 760 px at 1080 p
        /// (1 unit = 1.35 px), never closer than 20 to either side.
        public static float Width(float areaW)
        {
            float w = 563f;
            return w < areaW - 40f ? w : areaW - 40f;
        }

        /// The box's height in mock px for `tickRows` ticked rows (T-0906, measured on the mock at 1920 x 1080:
        /// 464 for the six ticks): a 1 px edge and 32 of padding, the title line 28 and 14, 44 per row (Spots
        /// first), 26, the 22 footer line, the padding and the edge.
        public static float HeightPx(int tickRows) { return 33f + 28f + 14f + 44f * (1 + tickRows) + 26f + 22f + 33f; }

        /// The page under the box is drawn, dimmed, on a repaint only (T-0812, mock
        /// T-0712-first-open: the runner sees the tool behind it): no click, wheel or
        /// key event ever reaches it, so the box stays modal.
        public static bool DrawPageUnder(bool repaint) { return repaint; }
    }

    public sealed class FeatureSet
    {
        public const int Count = 6;   // the ticks

        private readonly bool[] _on = new bool[Count + 1];

        /// Bumped by every change: a cache built from the ticks asks it.
        public int Version { get; private set; }

        public static Feature At(int i) { return (Feature)(i + 1); }

        public static string Name(Feature f)
        {
            switch (f)
            {
                case Feature.Timing: return "Timing";
                case Feature.Views: return "Views";
                case Feature.Collect: return "100%";
                case Feature.Paint: return "Paint";
                case Feature.Game: return "Game";
                case Feature.Online: return "Online";
            }
            return "Spots";
        }

        /// The grey line after the name, in the mock's words.
        public static string Note(Feature f)
        {
            switch (f)
            {
                case Feature.Timing: return "Checkpoints, attempts, comparisons";
                case Feature.Views: return "Colliders, triggers, run lines, freecam";
                case Feature.Collect: return "Every collectible of the category";
                case Feature.Paint: return "Marks in the world";
                case Feature.Game: return "God mode, item caps, fast building";
                case Feature.Online: return "Spots and times from other runners";
            }
            return "Save a place, restart from it";
        }

        /// The config key of a feature's tick.
        public static string Key(Feature f)
        {
            switch (f)
            {
                case Feature.Collect: return "Collectibles";
                default: return Name(f);
            }
        }

        /// A feature is on when it is None (always) or ticked.
        public bool On(Feature f)
        {
            if (f == Feature.None) return true;
            int i = (int)f;
            return i >= 1 && i <= Count && _on[i];
        }

        /// Sets a tick; true when it went from on to off (what the feature runs then stops).
        public bool Set(Feature f, bool on)
        {
            int i = (int)f;
            if (i < 1 || i > Count || _on[i] == on) return false;
            _on[i] = on;
            Version++;
            return !on;
        }

        public bool AllOn
        {
            get
            {
                for (int i = 1; i <= Count; i++) if (!_on[i]) return false;
                return true;
            }
        }

        /// The box's A key: everything when something is off, else nothing.
        public bool Toggle(out bool nowAll)
        {
            bool to = !AllOn;
            for (int i = 1; i <= Count; i++) Set((Feature)i, to);
            nowAll = to;
            return to;
        }

        /// Whether `f` shows when the practice file is `loaded` (the run file has no ticks: all shown).
        public bool Shows(Feature f, bool loaded)
        {
            return f == Feature.None || !loaded || On(f);
        }

        /// A feature's bit in a set of features (0 for None).
        public static int Bit(Feature f) { return f == Feature.None ? 0 : 1 << (int)f; }

        /// Whether something used by any of several features shows (Bit, or-ed; 0 = always there).
        public bool ShowsAny(int features, bool loaded)
        {
            if (features == 0 || !loaded) return true;
            for (int i = 1; i <= Count; i++)
                if (_on[i] && (features & (1 << i)) != 0) return true;
            return false;
        }

        /// The features a replay can be started from: WATCH on a spot's TIMES and on ONLINE. It plays
        /// whether or not Views is on (T-1251).
        public static readonly int Replays = Bit(Feature.Timing) | Bit(Feature.Online);

        /// Whether a config entry does anything with the ticks as they are: the
        /// search menu's plain rows (T-1250). True for an entry that is nobody's. A run line needs both
        /// the run (Timing) and the drawing (Views).
        public bool ConfigShows(string section, string key, bool loaded)
        {
            switch (section)
            {
                case "Splits": return Shows(Feature.Timing, loaded);
                case "DebugViews": return Shows(Feature.Views, loaded);
                case "Paint": return Shows(Feature.Paint, loaded);
                case "Inventory": return Shows(Feature.Game, loaded);
                case "Community": return Shows(Feature.Online, loaded);
                case "100%": return Shows(Feature.Collect, loaded) && (!(key == "TimerLines" || key == "TotalsOnHud") || Shows(Feature.Timing, loaded));   // lines in the timer
                case "Practice": return !Has(key, "Zone") || Shows(Feature.Timing, loaded);
                case "Runs": break;
                default: return true;
            }
            switch (key)
            {
                case "RunnerName":
                case "LocalRunnerId": return true;   // the runner's, on every upload
                case "ReplaySplits":
                case "ReplayInputs":
                case "ReplayActions":
                case "ReplayValues": return ShowsAny(Replays, loaded);   // the replay's own bar
                case "ReplayOpacity":
                case "ReplayMarkers":
                case "ReplayBuildings":
                case "ReplayBarAutoHide":
                case "ReplayActors":
                case "GhostLook": return Shows(Feature.Views, loaded) && ShowsAny(Replays, loaded);   // Views > REPLAY
                case "Ghost": return Shows(Feature.Views, loaded) && Shows(Feature.Timing, loaded);
            }
            // the rest is the timed run's; its lines in the world are drawn with Views
            return Shows(Feature.Timing, loaded) && (!Has(key, "RunLine") || Shows(Feature.Views, loaded));
        }

        private static bool Has(string key, string part) { return key != null && key.IndexOf(part, System.StringComparison.Ordinal) >= 0; }

        /// A tab shown for either of two features (the Dev build's Developer tab: Timing's, and Views' for its recordings).
        public bool ShowsEither(Feature a, Feature b, bool loaded)
        {
            return Shows(a, loaded) || (b != Feature.None && Shows(b, loaded));
        }
    }
}
