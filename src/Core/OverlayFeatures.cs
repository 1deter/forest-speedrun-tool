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

        public bool Asked { get { return _asked.Value; } }

        public void Answered() { _asked.Value = true; }

        public bool On(Feature f) { return Set.On(f); }

        public void Change(Feature f, bool on)
        {
            Set.Set(f, on);
            _entries[(int)f].Value = on;
        }

        public bool AllOn { get { return Set.AllOn; } }

        public void SetAll(bool on)
        {
            for (int i = 1; i <= FeatureSet.Count; i++) Change((Feature)i, on);
        }

        /// Null-safe: no ticks (the run file, tests) = everything shows.
        public static bool Shows(OverlayFeatures f, Feature feature)
        {
            return f == null || feature == Feature.None || !PracticePack.Loaded || f.Set.On(feature);
        }
    }
}
