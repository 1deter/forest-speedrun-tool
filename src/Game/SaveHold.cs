using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // No save of the game while it is not the player's own (T-2511).
    //
    // WHY: a replay that loaded its start stands in that start's game, and for
    // about a second after it the player's own is still coming back. The slot's
    // save made then would keep the start's bag and world as theirs.
    //
    // WHAT: a prefix on PlayerStats.JustSave, the one door to the slot screen
    // (IL + bridge, docs/game-notes.md: a shelter's Save button, the console's
    // `save`, our own Save game here), skips it while Blocked says so. Our captures don't
    // go through it. Nothing is patched into an official run: practice file only.
    // ------------------------------------------------------------------
    public static class SaveHold
    {
        private static ManualLogSource _log;
        private static Harmony _harmony;

        /// Why the game must not be saved now, or null.
        public static Func<string> Blocked;
        /// Told the reason when a save was refused.
        public static Action<string> Refused;

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            try
            {
                Type stats = GameBridge.FindGameType("PlayerStats");
                MethodInfo target = stats != null
                    ? stats.GetMethod("JustSave", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null)
                    : null;
                if (target == null) { _log.LogWarning("SaveHold: PlayerStats.JustSave not found - a save made during a replay keeps the replay's start."); return; }
                _harmony = new Harmony(harmonyId + ".savehold");
                _harmony.Patch(target, prefix: new HarmonyMethod(typeof(SaveHold).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic)));
            }
            catch (Exception ex) { _log.LogWarning("SaveHold: " + ex.Message); }
        }

        public static void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            Blocked = null;
            Refused = null;
        }

        /// The reason now, null when the game may be saved. Never throws.
        public static string Why()
        {
            try { return Blocked != null ? Blocked() : null; }
            catch (Exception) { return null; }
        }

        private static bool Prefix()
        {
            string why = Why();
            if (why == null) return true;
            try
            {
                _log.LogInfo("SaveHold: the game was not saved - " + why + ".");
                if (Refused != null) Refused(why);
            }
            catch (Exception) { }
            return false;
        }
    }
}
