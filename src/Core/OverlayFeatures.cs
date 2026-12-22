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

        public OverlayFeatures(ConfigFile config)
        {
            for (int i = 1; i <= FeatureSet.Count; i++)
            {
                Feature f = (Feature)i;
                _entries[i] = config.Bind(Section, FeatureSet.Key(f), false,
                    "Overlay features: " + FeatureSet.Name(f) + " (" + FeatureSet.Note(f) + "). Off = no tab, page, keys or HUD piece; its settings stay.");
                Set.Set(f, _entries[i].Value);
            }
            _asked = config.Bind(Section, "Asked", false, "The first-open box 'Overlay features' was answered; it never comes back.");
        }

        /// Settings > GENERAL's OVERLAY FEATURES (T-0954): a tick each, with the practice file only.
        public void Declare(SettingsRegistry settings, BepInEx.Logging.ManualLogSource log)
        {
            for (int i = 0; i < FeatureSet.Count; i++) new Row(this, FeatureSet.At(i), log).Declare(settings, i);
        }

        // One feature's tick: its own object, so each row reads and writes its own feature.
        private sealed class Row
        {
            private readonly OverlayFeatures _all;
            private readonly Feature _f;
            private readonly BepInEx.Logging.ManualLogSource _log;

            public Row(OverlayFeatures all, Feature f, BepInEx.Logging.ManualLogSource log) { _all = all; _f = f; _log = log; }

            public void Declare(SettingsRegistry settings, int i)
            {
                settings.Tick(null, SettingGroups.Features, 10 + i, "features." + FeatureSet.Key(_f), FeatureSet.Name(_f), On, Set).Shown(PackLoaded);
                settings.Claim("features." + FeatureSet.Key(_f), _all._entries[(int)_f]);   // its search row (T-0958)
            }

            private bool On() { return _all.On(_f); }

            private void Set(bool on)
            {
                _all.Change(_f, on);
                _log.LogInfo("Settings: overlay feature " + FeatureSet.Name(_f) + " " + (_all.On(_f) ? "on" : "off") + ".");
            }
        }

        private static bool PackLoaded() { return PracticePack.Loaded; }

        public bool Asked { get { return _asked.Value; } }

        public void Answered() { _asked.Value = true; }

        public bool On(Feature f) { return Set.On(f); }

        /// Told when a tick goes from on to off (the host's FeatureTurnedOff): what the feature has
        /// running stops with it - a timed attempt, the replay camera, a recording.
        public System.Action<Feature> TurnedOff;

        public void Change(Feature f, bool on)
        {
            bool wentOff = Set.Set(f, on);
            _entries[(int)f].Value = on;
            if (wentOff && TurnedOff != null) TurnedOff(f);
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

        /// Null-safe, for something several features use (FeatureSet.Bit, or-ed; 0 = always).
        public static bool ShowsAny(OverlayFeatures f, int features)
        {
            return f == null || f.Set.ShowsAny(features, PracticePack.Loaded);
        }

        /// Null-safe FeatureSet.ConfigShows.
        public static bool ConfigShows(OverlayFeatures f, string section, string key)
        {
            return f == null || f.Set.ConfigShows(section, key, PracticePack.Loaded);
        }

        /// The Dev build's Developer tab: Timing's, or Views' for its recordings.
        public static bool ShowsEither(OverlayFeatures f, Feature a, Feature b)
        {
            return f == null || f.Set.ShowsEither(a, b, PracticePack.Loaded);
        }
    }
}
