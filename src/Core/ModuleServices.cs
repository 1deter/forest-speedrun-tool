using System.Collections.Generic;
using ForestOverlay.Data;

namespace ForestOverlay.Core
{
    // What Core modules need from a Practice or Dev module, reached through
    // ModuleContext instead of Host.Find<T>() (T-0470; decisions.md
    // *Refactor and race build*: the run file holds no practice tool). The
    // Practice / Dev module sets its field in Initialise; in a build
    // without it the field stays null and the Core module goes without.

    /// Reload save on death (DeathModule): a reload is under way, so run
    /// mode keeps the attempt through its title screen / load.
    public interface IDeathReload
    {
        bool ReloadPending { get; }
        void ConsumeReload();
    }

    /// A runner spot's start state as text (SavestateModule), for the
    /// upload's start-state resend (T-0194). Null when there is none.
    public interface IStartStates
    {
        string ReadStartStateText(Segment s);
    }

    /// The live test bridge (BridgeModule): run mode flags an attempt made
    /// with it on.
    public interface ITestBridge
    {
        bool Enabled { get; }
    }

    /// Draws one settings fold's contents from `y` across the page width
    /// `w` (the part keeps its own margins) and returns the y below it.
    public delegate float SettingsPart(float y, float w);

    /// The settings folds other modules own (paint, performance, loads),
    /// by fold id; the Settings tab keeps their order and titles.
    public sealed class SettingsParts
    {
        private readonly Dictionary<string, SettingsPart> _parts = new Dictionary<string, SettingsPart>();

        public void Register(string id, SettingsPart part) { _parts[id] = part; }

        /// The part registered for `id`, or null.
        public SettingsPart Get(string id)
        {
            SettingsPart p;
            return _parts.TryGetValue(id, out p) ? p : null;
        }
    }
}
