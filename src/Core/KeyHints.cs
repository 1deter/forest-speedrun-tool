using BepInEx.Configuration;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // KEY HINTS (T-0783; Settings > GENERAL, mock docs/mocks/T-0712-first-open.html
    // general, author 2026-12-16): one tick per in-world mode, on by default.
    // Off hides every key that mode draws - its key row, ESC DONE and the
    // replay bar's caps - once the runner knows them (mock frames rn, zn).
    // Core, so Settings draws the ticks with or without the practice file;
    // the modes (practice file) read them.
    // ------------------------------------------------------------------
    public sealed class KeyHints
    {
        public const string Section = "Modes";

        public readonly ConfigEntry<bool> ZoneEditor;
        public readonly ConfigEntry<bool> Replay;
        public readonly ConfigEntry<bool> Freecam;

        public KeyHints(ConfigFile config)
        {
            ZoneEditor = config.Bind(Section, "KeyHintsZoneEditor", true,
                "The zone editor shows its keys at the bottom of the screen. Off = no keys drawn there (T-0783).");
            Replay = config.Bind(Section, "KeyHintsReplay", true,
                "A replay shows its keys: the key row and the caps on the replay bar. Off = no keys drawn there (T-0783).");
            Freecam = config.Bind(Section, "KeyHintsFreecam", true,
                "Freecam and noclip show their keys at the bottom of the screen. Off = no keys drawn there (T-0783).");
        }

        /// Settings > GENERAL's KEY HINTS (T-0954): only the modes of a feature that is on - the
        /// zone editor is Timing's, a replay Timing's and Online's (T-1251), freecam Views' (T-0786) - and with the practice file only.
        public void Declare(SettingsRegistry settings, OverlayFeatures features)
        {
            _features = features;
            settings.Tick(null, Data.SettingGroups.KeyHints, 10, "hints.zone", "Zone editor", ZoneEditor).Log("key hints in the zone editor").Shown(TimingOn);
            settings.Tick(null, Data.SettingGroups.KeyHints, 20, "hints.replay", "Replay", Replay).Log("key hints in the replay").Shown(ReplaysOn);
            settings.Tick(null, Data.SettingGroups.KeyHints, 30, "hints.freecam", "Freecam", Freecam).Log("key hints in freecam and noclip").Shown(ViewsOn);
        }

        private OverlayFeatures _features;
        private bool TimingOn() { return PracticePack.Loaded && _features != null && _features.On(Data.Feature.Timing); }
        private bool ReplaysOn() { return PracticePack.Loaded && _features != null && OverlayFeatures.ShowsAny(_features, Data.FeatureSet.Replays); }
        private bool ViewsOn() { return PracticePack.Loaded && _features != null && _features.On(Data.Feature.Views); }

        /// Null-safe reads (tests and a context without the hints: on).
        public static bool Zone(KeyHints k) { return k == null || k.ZoneEditor.Value; }
        public static bool Replays(KeyHints k) { return k == null || k.Replay.Value; }
        public static bool Fly(KeyHints k) { return k == null || k.Freecam.Value; }
    }
}
