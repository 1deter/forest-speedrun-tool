using BepInEx.Configuration;
using BepInEx.Logging;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The two switches over every request the plugin makes by itself
    // (T-0326, author 2026-10-11: "a setting does exactly what it says";
    // one switch each rather than one per check - "separate toggles ...
    // just going to add more noise to the UI").
    //
    //   AtStartup off - no request at all at startup: the plugin's update
    //                   check, the community packs, the run categories.
    //   Refresh       - always on since T-0984 (author QA 2026-12-19 #9:
    //                   "should work automatically as a baked in feature
    //                   rather than a settings toggle"): the online lists
    //                   re-ask by themselves. No row on Settings; a config
    //                   file's old false is turned back on at load. The
    //                   entry stays for the readers (and a Check now path
    //                   that no longer shows).
    //
    // Uploads (runs, attempts) keep their own Site switches: they send
    // what the runner already chose to send, they do not check anything.
    // ------------------------------------------------------------------
    public sealed class NetworkSwitches
    {
        public const string Section = "Network";

        public readonly ConfigEntry<bool> AtStartup;
        public readonly ConfigEntry<bool> Refresh;
        /// Follow the newest version instead of the stable one (T-0475).
        public readonly ConfigEntry<bool> TestVersions;

        /// Settings > GENERAL's UPDATES (T-0954); the update check rides in the first-start box
        /// beside the Runs question, as it is (on, it only fetches).
        public void Declare(SettingsRegistry settings)
        {
            settings.Tick(null, Data.SettingGroups.Updates, 10, "net.atStartup", "Check for updates at startup", AtStartup).Log("check for updates at startup")
                    .AskBeside(Data.AskBoxes.FirstStart, 30, Data.SettingRows.Runs, "Check for updates at startup", "updates at startup");
            settings.Tick(null, Data.SettingGroups.Updates, 30, "net.testVersions", "Test versions", TestVersions).Log("test versions");
        }

        public NetworkSwitches(ConfigFile config, ManualLogSource log)
        {
            AtStartup = config.Bind(Section, "CheckAtStartup", true,
                "Ask the internet at startup: the plugin's update check and the run categories. " +
                "Off = no request at all at startup (Updates > CHECK FOR UPDATES still asks). Uploads follow their own Site switches.");
            Refresh = config.Bind(Section, "RefreshAutomatically", true,
                "Always on (T-0984): the online lists refresh by themselves. A false here is turned back on at load.");
            if (!Refresh.Value)
            {
                Refresh.Value = true;
                log.LogInfo("Network: refresh automatically was off - it is always on now (T-0984).");
            }
            TestVersions = config.Bind(Section, "TestVersions", false,
                "Updates offer the newest version as soon as it is built, before it is marked stable (for testers). " +
                "Off = only stable versions (T-0475).");

            // The old Community.UpdateOnStartup (community packs only) was
            // this switch before T-0326: an Off carries over once.
            ConfigEntry<bool> old = config.Bind("Community", "UpdateOnStartup", true, "Replaced by Network.CheckAtStartup.");
            if (!old.Value && AtStartup.Value)
            {
                AtStartup.Value = false;
                log.LogInfo("Network: Community.UpdateOnStartup was off - Network.CheckAtStartup is off too.");
            }
            config.Remove(old.Definition);
            config.Save();

            log.LogInfo("Network: check at startup " + (AtStartup.Value ? "on" : "off") +
                        ", refresh automatically " + (Refresh.Value ? "on" : "off") +
                        ", test versions " + (TestVersions.Value ? "on" : "off") + ".");
        }
    }
}
