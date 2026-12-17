using System.Collections.Generic;
using ForestOverlay.Data;

namespace ForestOverlay.Core
{
    // What Core modules need from a Practice or Dev module, reached through
    // ModuleContext instead of Host.Find<T>() (T-0470; decisions.md
    // *Refactor and race build*: the run file holds no practice tool). The
    // Practice / Dev module sets its field in Initialise; in a build
    // without it the field stays null and the Core module goes without.

    /// Reload save on death (DeathReloadModule, Core): a reload is under
    /// way. Run mode keeps the attempt through its title screen / load, or,
    /// when EndsAttempt (Race's Automatically restart attempt on death, author
    /// 2026-12-04), ends it at the death and starts the next on the load.
    public interface IDeathReload
    {
        bool ReloadPending { get; }
        bool EndsAttempt { get; }
        void ConsumeReload();
    }

    /// Run mode (RunModeModule, Core): a death in a run with a start of its
    /// own restarts through it - 'Automatically restart attempt on death'
    /// (author, 2026-12-10, T-0617). Both sides are Core.
    public interface IRunRestart
    {
        /// The open run's own start in a few words ("a new game (Normal,
        /// Yacht)"), or null when it has none to restart through (a run by
        /// hand reloads the save as before).
        string RestartFrom { get; }
        /// The death was skipped: end the attempt as a death and start the
        /// next the same way.
        void RestartAfterDeath();
    }

    /// The practice half of deaths (DeathModule, Practice kind, T-0554):
    /// Reload spot / Revive at the current spot and Reload in place on
    /// Settings > DEATHS, the practice toggles on Settings > GAME (T-0781).
    /// Null in the Race profile, where a death only reloads.
    public interface IDeathTools
    {
        /// The spot, practice and in-place parts of a death's situation.
        void Fill(ref DeathSituation s);
        /// A death was decided (a kept start state goes).
        void Died();
        /// Restart / revive at the current spot; returns the status line.
        string Revive(DeathOutcome outcome);

        /// "Reload the save: in place" is picked.
        bool InPlace { get; set; }
        /// Starts a reload of `slot` in place: null when started (`done`
        /// then gets null or the error), else why it cannot apply.
        string ReloadInPlace(int slot, System.Action<string> done);

        /// The practice toggles Settings > GAME shows under PLAYER (T-0781).
        bool NoBlood { get; set; }
        bool NoStagger { get; set; }
        bool GodMode { get; set; }
    }

    /// The inventory tools' HUD value (InventoryToolsModule, Practice kind,
    /// T-0474): logs in the inventory. Null without the practice file. The
    /// tools' rows are that module's, on Settings > GAME (T-0781: no Inventory tab).
    public interface IInventoryTools
    {
        /// The Logs HUD value ("3 / 5"), or null when logs are not stored.
        string LogsHud { get; }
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

    /// A Views page's column from `y`, at `x`, `w` wide (T-0763); returns the y below it.
    public delegate float PagePart(float x, float y, float w);

    /// A Views page's PREVIEW: draws its sample scene inside `frame` (window units).
    public delegate void PreviewPart(UnityEngine.Rect frame);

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

        // --- Views' pages (T-0763): a page part is laid in a column at `x`, and its PREVIEW frame
        // draws the sample scene into the rect it is given (it reads its own module's settings).
        private readonly Dictionary<string, PagePart> _pages = new Dictionary<string, PagePart>();
        private readonly Dictionary<string, PreviewPart> _previews = new Dictionary<string, PreviewPart>();

        public void RegisterPage(string id, PagePart part) { _pages[id] = part; }

        public PagePart GetPage(string id)
        {
            PagePart p;
            return _pages.TryGetValue(id, out p) ? p : null;
        }

        public void RegisterPreview(string id, PreviewPart part) { _previews[id] = part; }

        public PreviewPart GetPreview(string id)
        {
            PreviewPart p;
            return _previews.TryGetValue(id, out p) ? p : null;
        }

        /// The scrolled view of the Views page being drawn, in the page's own units (set by the
        /// host before a page part runs): a long list there draws only the rows in view.
        public float PageViewTop, PageViewH = 400f;
    }
}
