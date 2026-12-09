using BepInEx.Logging;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The game's own font for the overlay (T-0482: the pause menu's look).
    // Montserrat-Regular is looked up by name among the loaded fonts
    // (Resources.FindObjectsOfTypeAll); not found, the overlay keeps the
    // skin's font. One log line says which (UiFont: ...). IMGUI drawing
    // with it is the part to prove live (gotcha 107: a dynamic font).
    // ------------------------------------------------------------------
    public static class UiFont
    {
        public const string Wanted = "Montserrat-Regular";
        public static Font Font { get; private set; }
        private static bool _done;

        public static void Resolve(ManualLogSource log)
        {
            if (_done) return;
            _done = true;
            try
            {
                Object[] all = Resources.FindObjectsOfTypeAll(typeof(Font));
                for (int i = 0; i < all.Length; i++)
                    if (all[i] != null && all[i].name == Wanted) { Font = (Font)all[i]; break; }
            }
            catch (System.Exception ex) { log.LogWarning("UiFont: lookup failed: " + ex.Message); }
            log.LogInfo("UiFont: " + Wanted + (Font != null ? " found" : " fallback"));
            if (Font != null) UiKit.ApplyFont(Font);
        }
    }
}
