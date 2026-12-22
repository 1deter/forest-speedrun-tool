using System;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's own loading-screen assets for the new-game start's cover
    // (T-0949; research note tasks/notes/T-0949-loading-research.md, live
    // 2026-12-19): the logo is the texture `Loading_Logo_Full white` (369x160,
    // the logo panel's clip mask; drawn here grey with its lit part in the
    // bar's yellow, Data/LoadingSweep) and the LOADING line's font `Montserrat-Medium`. Both
    // are loaded at the title and in game (the same objects: HudGui's LoadCam
    // holds them). Looked up by name among loaded objects
    // (Resources.FindObjectsOfTypeAll) once a start, never per frame; not
    // found, the cover stays black. Never touches the game's loading screen
    // objects (their readers: game-notes).
    // ------------------------------------------------------------------
    public static class LoadingLook
    {
        public const string LogoName = "Loading_Logo_Full white";
        public const string FontName = "Montserrat-Medium";

        public static Texture2D Logo { get; private set; }
        public static Font Font { get; private set; }

        // TheForest.UI.LoadingProgress's static Progress (0..1, the game's own
        // bar; IL + live 2026-12-19: 0..0.5 on the title, 0.6..1 in game).
        private static Func<float> _progress;   // the property's getter, bound once: no boxing per frame
        private static FieldInfo _progressField;
        private static bool _progressBound;

        /// The game's loading bar (0..1); 0 when it cannot be read.
        public static float GameProgress()
        {
            try
            {
                if (!_progressBound)
                {
                    _progressBound = true;
                    Type t = GameBridge.FindGameType("TheForest.UI.LoadingProgress");
                    const BindingFlags st = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                    if (t != null)
                    {
                        PropertyInfo p = t.GetProperty("Progress", st);
                        MethodInfo get = p != null && p.PropertyType == typeof(float) ? p.GetGetMethod(true) : null;
                        if (get != null) _progress = (Func<float>)Delegate.CreateDelegate(typeof(Func<float>), get);
                        else
                        {
                            FieldInfo f = t.GetField("Progress", st);
                            if (f != null && f.FieldType == typeof(float)) _progressField = f;
                        }
                    }
                }
                if (_progress != null) return _progress();
                return _progressField != null ? (float)_progressField.GetValue(null) : 0f;   // a field boxes: only while the game loads
            }
            catch (Exception) { return 0f; }
        }

        /// Looks the assets up again if either is missing; once per start.
        public static void Resolve(ManualLogSource log)
        {
            if (Logo != null && Font != null) return;
            try
            {
                if (Logo == null)
                {
                    UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(typeof(Texture2D));
                    for (int i = 0; i < all.Length; i++)
                        if (all[i] != null && all[i].name == LogoName) { Logo = (Texture2D)all[i]; break; }
                }
                if (Font == null)
                {
                    UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(typeof(Font));
                    for (int i = 0; i < all.Length; i++)
                        if (all[i] != null && all[i].name == FontName) { Font = (Font)all[i]; break; }
                }
            }
            catch (Exception ex) { log.LogWarning("Loading look: lookup failed: " + ex.Message); }
            log.LogInfo("Loading look: logo " + (Logo != null ? "found" : "NOT found (the cover stays black)") +
                        ", font " + (Font != null ? "found" : "not found (the skin's font)") + ".");
        }
    }
}
