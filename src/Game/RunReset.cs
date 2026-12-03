using System;
using System.Reflection;
using System.Text;
using BepInEx.Logging;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Statics a game's load does not reset, put back before a load that
    // must match vanilla's (moved out of SavestateBridge for T-0469: a run
    // start and the death reload use them, the savestate restore too).
    // ------------------------------------------------------------------
    public static class RunReset
    {
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        /// The cheats a game mode owns (GameMode_Creative turns the first
        /// four on and, destroyed, off; UnlimitedHairspray has no setter in
        /// the game but the mod bridge). Statics: they outlive every load,
        /// the game's own too - a console `_godmode` or a test bridge `set`
        /// in a Normal game came through a Full load (bridge, 2026-10-04)
        /// and through title -> Continue (T-0468).
        private static readonly string[] ModeCheatNames = { "GodMode", "InfiniteEnergy", "NoSurvival", "Creative", "UnlimitedHairspray" };

        /// Turns the mode's cheats off, as a fresh game has them; a Creative
        /// save's GameMode_Creative turns its own back on as it loads. ""
        /// when none was on, else "GodMode, InfiniteEnergy".
        public static string ModeCheats()
        {
            Type cheats = GameBridge.FindGameType("Cheats");
            if (cheats == null) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < ModeCheatNames.Length; i++)
            {
                try
                {
                    FieldInfo f = cheats.GetField(ModeCheatNames[i], Stat);
                    if (f == null || f.FieldType != typeof(bool) || !(bool)f.GetValue(null)) continue;
                    f.SetValue(null, false);
                    sb.Append(sb.Length > 0 ? ", " : "").Append(ModeCheatNames[i]);
                }
                catch (Exception) { }
            }
            return sb.ToString();
        }

        /// The title scene's ClearStaticVars resets RainEffigy.RainAdd (the
        /// debug console's rain bonus) and an in-game Resume skips that scene
        /// (T-0531: the only state the paths differ in). Zeroed first so the
        /// in-game load matches the menu load. `prefix` starts the log line
        /// ("Quick-load", "Run start"); a miss is logged.
        public static void TitleOnlyClears(ManualLogSource log, string prefix)
        {
            ClearEventRegistry(log, prefix);
            try
            {
                Type t = GameBridge.FindGameType("RainEffigy");
                FieldInfo f = t != null ? t.GetField("RainAdd", Stat) : null;
                if (f != null && f.FieldType == typeof(int))
                {
                    int was = (int)f.GetValue(null);
                    if (was != 0) { f.SetValue(null, 0); log.LogInfo(prefix + ": rain bonus " + was + " reset to 0 before the in-game load."); }   // log: Quick-load, Run start
                    return;
                }
                PropertyInfo p = t != null ? t.GetProperty("RainAdd", Stat) : null;
                if (p != null && p.PropertyType == typeof(int) && p.CanWrite) { p.SetValue(null, 0, null); return; }
                log.LogWarning(prefix + ": RainEffigy.RainAdd not found; rain bonus not reset.");   // log: Quick-load, Run start
            }
            catch (Exception ex) { log.LogWarning(prefix + ": rain bonus reset failed: " + ex.Message); }   // log: Quick-load, Run start
        }

        /// TitleScreen.Awake alone calls the static EventRegistry.Clear() (IL,
        /// ILScan 2026-12-03), emptying every registry; an in-game Resume
        /// skips it, so the old game's task conditions (plain C# objects the
        /// dead-object prune keeps) stay subscribed and fire on the next
        /// publish (T-0551: EnemyContact 30 callbacks, not 15). Called only
        /// just before an in-game load, never while a game is played.
        private static void ClearEventRegistry(ManualLogSource log, string prefix)
        {
            try
            {
                Type t = GameBridge.FindGameType("TheForest.Tools.EventRegistry");
                MethodInfo m = t != null ? t.GetMethod("Clear", Stat, null, Type.EmptyTypes, null) : null;
                if (m == null) { log.LogWarning(prefix + ": EventRegistry.Clear not found; the old game's event subscriptions stay."); return; }   // log: Quick-load, Run start
                m.Invoke(null, null);
                log.LogInfo(prefix + ": event registry cleared before the in-game load, as the title screen does.");   // log: Quick-load, Run start
            }
            catch (Exception ex) { log.LogWarning(prefix + ": event registry clear failed: " + (ex.InnerException ?? ex).Message); }   // log: Quick-load, Run start
        }
    }
}
