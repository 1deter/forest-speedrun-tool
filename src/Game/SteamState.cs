using System;
using System.Reflection;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Whether the game reached Steam at its start: SteamManager.Initialized,
    // what the title's build number waits for (docs/game-notes.md *The title
    // screen's build number*). Without it the title keeps the placeholder
    // 12345678 and the game reads the saves folder "0" (T-1750).
    // ------------------------------------------------------------------
    public static class SteamState
    {
        /// The game's answer; null when it can't be read. Call it at the
        /// title, once the game itself has asked Steam.
        public static bool? Initialized()
        {
            try
            {
                Type t = GameBridge.FindGameType("SteamManager");
                PropertyInfo p = t == null ? null : t.GetProperty("Initialized", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                object v = p == null ? null : p.GetValue(null, null);
                return v is bool ? (bool?)(bool)v : null;
            }
            catch (Exception) { return null; }
        }
    }
}
