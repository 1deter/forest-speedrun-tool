using BepInEx.Configuration;
using ForestOverlay.Data;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The ticks of OVERLAY FEATURES (T-0786), kept in the config; the pure
    // set is Data/FeatureSet. With the practice file only: the run file has no
    // ticks and shows what it has. Off hides - a feature's own settings stay
    // as they were, so turning it back on brings it back as left.
    // ------------------------------------------------------------------
    public sealed class OverlayFeatures
    {
        public const string Section = "Features";

        public readonly FeatureSet Set = new FeatureSet();
        private readonly ConfigEntry<bool>[] _entries = new ConfigEntry<bool>[FeatureSet.Count + 1];
        private readonly ConfigEntry<bool> _asked;

        /// An install that already ran the practice file before the ticks existed (T-0786, I-0229):
        /// every tick starts on and the box shows once, so nothing vanishes until the runner unticks it.
        public readonly bool ExistingInstall;

        public OverlayFeatures(ConfigFile config)
        {
            ExistingInstall = RanPracticeBefore(config);
            for (int i = 1; i <= FeatureSet.Count; i++)
            {
                Feature f = (Feature)i;
                _entries[i] = config.Bind(Section, FeatureSet.Key(f), ExistingInstall,
                    "Overlay features: " + FeatureSet.Name(f) + " (" + FeatureSet.Note(f) + "). Off = no tab, page, keys or HUD piece; its settings stay.");
                Set.Set(f, _entries[i].Value);
            }
            _asked = config.Bind(Section, "Asked", false, "The first-open box 'Overlay features' was answered; it never comes back.");
        }

        // The config file already holds the practice file's own keys but no Features section: an install
        // from before the ticks (ConfigFile.OrphanedEntries is not public in BepInEx 5.4, so the text is read).
        private static bool RanPracticeBefore(ConfigFile config)
        {
            try
            {
                if (!System.IO.File.Exists(config.ConfigFilePath)) return false;
                string text = System.IO.File.ReadAllText(config.ConfigFilePath);
                return text.IndexOf("[Practice]", System.StringComparison.Ordinal) >= 0 && text.IndexOf("[" + Section + "]", System.StringComparison.Ordinal) < 0;
            }
            catch { return false; }
        }

        public bool Asked { get { return _asked.Value; } }

        public void Answered() { _asked.Value = true; }

        public bool On(Feature f) { return Set.On(f); }

        /// Told when a tick goes from on to off (the host's FeatureTurnedOff): what the feature has
        /// running stops with it - a timed attempt, the replay camera, a recording.
        public System.Action<Feature> TurnedOff;

        public void Change(Feature f, bool on)
        {
            bool was = Set.On(f);
            Set.Set(f, on);
            _entries[(int)f].Value = on;
            if (was && !on && TurnedOff != null) TurnedOff(f);
        }

        public bool AllOn { get { return Set.AllOn; } }

        public void SetAll(bool on)
        {
            for (int i = 1; i <= FeatureSet.Count; i++) Change((Feature)i, on);
        }

        /// Null-safe: no ticks (the run file, tests) = everything shows.
        public static bool Shows(OverlayFeatures f, Feature feature)
        {
            return f == null || f.Set.Shows(feature, PracticePack.Loaded);
        }

        /// The Runs tab: Timing's, or Views' for its replays.
        public static bool ShowsEither(OverlayFeatures f, Feature a, Feature b)
        {
            return f == null || f.Set.ShowsEither(a, b, PracticePack.Loaded);
        }
    }
}
