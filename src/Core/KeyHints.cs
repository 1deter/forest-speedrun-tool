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
                "Freecam shows its keys at the bottom of the screen. Off = no keys drawn there (T-0783).");
        }

        /// Null-safe reads (tests and a context without the hints: on).
        public static bool Zone(KeyHints k) { return k == null || k.ZoneEditor.Value; }
        public static bool Replays(KeyHints k) { return k == null || k.Replay.Value; }
        public static bool Fly(KeyHints k) { return k == null || k.Freecam.Value; }
    }
}
