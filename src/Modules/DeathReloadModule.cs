using System;
using System.Reflection;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // What happens when the player dies: Settings > DEATHS (T-0759; the
    // Deaths tab is gone) and Reload save on death - the run file's half (T-0554; decisions.md *Module kinds*).
    // The practice half (Restart / Revive at the current spot, Reload in
    // place, no blood / no stagger / god mode) is DeathModule, a Practice
    // module that adds its rows to this tab through Ctx.DeathTools; in the
    // Race profile it is not built and a death only reloads.
    //
    // ON DEATH picks the game's own death (the default) or Reload the
    // save (the run file's RESTART); the practice half adds Restart spot and
    // Revive at spot. The decision is Data/DeathPlan (pure, tested); the
    // log says what each death did and why (no Next death line). A
    // stored "Automatic" (dropped 2026-10-15) reads as the game's own death
    // and the config is saved back with that name.
    //
    // A reload is a QUICK-LOAD of the save: every death, with its own
    // toggles for the capture (first death) and the boss-fight wake-up,
    // both on by default (the boss toggle was the author's request,
    // 2026-09-23). The author rules it allowed in runs: it skips the death
    // animation and the menu but loads through the game's own path, so the
    // loaded game is identical. Never permadeath (the game deletes the save
    // on death, nothing to load) or multiplayer.
    //
    // RACE PROFILE (author, 2026-12-04; rows since T-0759): ON DEATH game's
    // own / restart and CAVE CAPTURE keep / skip; the boss fight always
    // reloads. No category sets or forbids it (author, 2026-12-13). In run mode
    // the death ends the attempt (a reset, EndsAttempt) and the load starts
    // the next one - the setting is for "you die, the run is dead"; a
    // new-game run restarts through its own new game instead (RestartRun,
    // T-0617, author 2026-12-10).
    //
    // SKIPPING THE MENU (default since v0.20.3, author's call 2026-09-23:
    // "faster load with no compromise"). The death is skipped and the slot
    // is loaded from in game with LevelSerializer.Resume() - exactly what
    // LoadSave.Awake does once the menu has loaded the game scene, so the
    // loaded game is the same; the title scene and one of the two game-scene
    // loads are cut. Measured 5.2 s vs ~7 s through the menu. Off, or if
    // Resume cannot start, the menu path below is used.
    //
    // QUICK-LOAD MECHANICS (IL): PlayerStats.GameOver loads "TitleScene".
    // There, TitleScreen.OnSinglePlayer / OnLoad / OnSlotSelection(slot)
    // are what the menu buttons call: SetPlayerMode(SP), SetInitType
    // (Continue), SetSlot, LoadSave.ShouldLoad = true, and MyLoader
    // activated. This module calls the same three once the title screen
    // is up, with the slot read at the moment of death.
    // ------------------------------------------------------------------
    public sealed class DeathReloadModule : OverlayModule, IDeathReload
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        private const float TitleTimeout = 60f;

        public override string Id { get { return "deaths"; } }
        public override string DisplayName { get { return "Deaths"; } }

        // Settings > DEATHS (T-0759, mock docs/mocks/T-0712-deaths.html rev 5): rows with the answer at the right.
        private static readonly GUIContent OnDeathText = new GUIContent("On death");
        private static readonly GUIContent CaptureText = new GUIContent("Cave capture");
        private static readonly GUIContent BossText = new GUIContent("Boss fight");
        private static readonly GUIContent ReloadHowText = new GUIContent("Reload");
        // The game's own behaviour reads DEFAULT (ui-pass round 6). The practice file's four
        // answers are a list (round 6: four long choices crowd the label; T-0774's list form).
        private static readonly GUIContent[] RunAnswers = { new GUIContent("DEFAULT"), new GUIContent("RESTART") };
        private static readonly DropdownItem[] PracticeAnswers =
            { DropdownItem.Option("Default"), DropdownItem.Option("Reload save"), DropdownItem.Option("Restart spot"), DropdownItem.Option("Revive at spot") };
        private readonly Dropdown _onDeathDd = new Dropdown();
        private static readonly GUIContent[] KeepSkip = { new GUIContent("KEEP"), new GUIContent("SKIP") };
        private static readonly GUIContent[] KeepReload = { new GUIContent("KEEP"), new GUIContent("RELOAD") };
        private static readonly GUIContent[] InPlaceLoad = { new GUIContent("IN PLACE"), new GUIContent("WITH A LOAD") };
        private static readonly GUIContent[] OffOn = { new GUIContent("OFF"), new GUIContent("ON") };
        private static readonly GUIContent PracticeHead = new GUIContent("PRACTICE");
        private static readonly GUIContent NoBloodText = new GUIContent("No blood");
        private static readonly GUIContent NoStaggerText = new GUIContent("No stagger");
        private static readonly GUIContent GodModeText = new GUIContent("God mode");
        private const string ReloadFailedText = "The save did not reload. Load it from the menu.";
        private static readonly GUIContent ByCategoryText = new GUIContent("SET BY THE RUN'S CATEGORY");
        // the kit's page rows (T-0773; ui-pass round 4: 44 px rows, 20 px text, a 640 px column)
        private const float PageRowH = MenuRows.RowH, PageMaxW = MenuRows.ColW;
        private const int PageRowSize = MenuRows.LabelSize, PageAnswerSize = MenuRows.ValueSize;

        private DeathHooks _hooks;
        private ConfigEntry<string> _choiceCfg;
        private ConfigEntry<bool> _quickLoadCaptureCfg;
        private ConfigEntry<bool> _quickLoadBossCfg;
        private ConfigEntry<bool> _skipMenuCfg;
        private SlotReload _loader;

        // Parsed once (Initialise, and when the config changes), never per frame.
        private DeathChoice _choice = DeathChoice.GameDeath;

        /// The choice in effect: without the practice half a spot choice
        /// (kept from the Practice profile) is a reload, as it is there with
        /// no current spot.
        private DeathChoice Choice
        {
            get { return DeathPlan.InEffect(_choice, Ctx.DeathTools != null); }
        }

        private void ReadChoice()
        {
            string canonical;
            _choice = DeathPlan.ParseStored(_choiceCfg.Value, out canonical);
            if (_choiceCfg.Value != canonical) _choiceCfg.Value = canonical;   // fires SettingChanged once
        }

        private bool InPlace { get { return Ctx.DeathTools != null && Ctx.DeathTools.InPlace; } }

        // Set from inside the game's death check, acted on in Tick.
        private bool _pendingRevive;
        private bool _pendingEndAttempt;
        private DeathOutcome _reviveOutcome;
        private bool _pendingInGameLoad;
        private bool _pendingRunRestart;
        private bool _pendingQuickLoad;
        private int _quickLoadSlot = -1;
        private float _quickLoadStarted;
        private int _titleSeenFrame = -1;

        private string _status = "";

        // Built in Tick when a source changes, never in OnGUI.
        private readonly GUIContent _hooksText = new GUIContent("");
        private string _hooksShown, _statusShown;

        /// "Death hooks: ..." for the Developer tab (T-0759: off the DEATHS page).
        public GUIContent HooksText { get { return _hooksText; } }

        // Title screen reflection.
        private FieldInfo _titleInstance;
        private Type _titleType;
        private UnityEngine.Object _title;
        private float _nextTitleLook;
        private MethodInfo _onSinglePlayer;
        private MethodInfo _onLoad;
        private MethodInfo _onSlotSelection;
        private PropertyInfo _slotProp;
        private bool _titleResolved;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            ctx.DeathReload = this;   // T-0470: run mode keeps the attempt through the reload

            _choiceCfg = Ctx.Config.Bind("Deaths", "OnDeath", DeathChoice.GameDeath.ToString(),
                "What a death does. GameDeath: the game's own death (the default). ReloadSave: " +
                "reload the save. RestartSpot: Reload spot on death - the current spot's start state, else the save. ReviveAtSpot: health back and a " +
                "teleport to the current spot (the last two: Practice profile only; Race reads them as ReloadSave). " +
                "The QuickLoad* keys still apply wherever a reload happens; never permadeath or multiplayer.");

            // Kept as text so a stored "Automatic" (or any unknown value) loads as
            // GameDeath with no config warning and is saved back with that name.
            string before = _choiceCfg.Value;
            ReadChoice();
            if (before != _choiceCfg.Value)
                Ctx.Log.LogInfo("Deaths: OnDeath '" + before + "' read as " + _choiceCfg.Value);
            _choiceCfg.SettingChanged += delegate { ReadChoice(); };

            _quickLoadCaptureCfg = Ctx.Config.Bind("Deaths", "QuickLoadOnCapture", true,
                "Reload the save also on the first death, which the game otherwise turns into the capture " +
                "(waking up in a cave). Off keeps the capture (Race: Restart on the second death instead of the first).");

            _quickLoadBossCfg = Ctx.Config.Bind("Deaths", "QuickLoadInBossFight", true,
                "Reload the save also on a death in the endgame boss fight, which the game otherwise turns into " +
                "waking up in the boss room. Off keeps the game's wake-up. Practice profile only: Race always reloads.");

            _skipMenuCfg = Ctx.Config.Bind("Deaths", "QuickLoadSkipMenu", true,
                "Reload the save from in game (LevelSerializer.Resume) instead of through the title screen: " +
                "the same load, one scene load fewer. Off uses the menu path.");
            _loader = new SlotReload(ctx.Log);

            _hooks = new DeathHooks(ctx.Log);
            DeathHooks.Decide = Decide;
            DeathHooks.Handled = OnHandled;
            _hooks.Install(OverlayPlugin.PluginGuid);
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
        }

        public override void Shutdown()
        {
            DeathHooks.Decide = null;
            DeathHooks.Handled = null;
            if (_hooks != null) _hooks.Uninstall();
        }

        // ------------------------------------------------------------------
        // Called from inside PlayerStats.CheckDeath / Fell. Cheap, no throw.
        // Run mode: no revive unless the category allows it; Reload save on
        // death follows the category - the game's own load, a QoL saving
        // menuing (author, 2026-10-02); Skip the title screen decides in a
        // run too (T-0531, after T-0464 proved the in-game path equal).
        private DeathAction Decide(DeathKind kind)
        {
            IDeathTools tools = Ctx.DeathTools;
            // Every death reloads a kept start state (T-0212; author: a
            // death reloads) - the game's own death and boss wakes included.
            if (tools != null) tools.Died();
            if (kind == DeathKind.Multiplayer) return DeathAction.Normal;
            try
            {
                // Read the slot now, while the game that owns it is alive.
                _quickLoadSlot = ReadSlot();
                DeathDecision d = DeathPlan.Decide(Choice, Situation(kind, DeathPlan.IsSlot(_quickLoadSlot)));
                string logText = DeathPlan.LogText(d);
                Ctx.Log.LogInfo("Death (" + kind + ", " + Choice + "): " + logText + ".");
                switch (d.Outcome)
                {
                    case DeathOutcome.RestartSpot:
                    case DeathOutcome.ReviveAtSpot:
                        if (tools == null) return DeathAction.Normal;   // no spots without the practice half
                        _reviveOutcome = d.Outcome;
                        return DeathAction.Revive;
                    case DeathOutcome.RestartRun:
                        if (Ctx.RunRestart == null) return DeathAction.Normal;
                        return DeathAction.RestartRun;
                    case DeathOutcome.ReloadSave:
                        // In place starts from in game too (death skipped).
                        return DeathPlan.StartsInGame(Ctx.Run.Active, _skipMenuCfg.Value, InPlace) ? DeathAction.QuickLoadInGame : DeathAction.QuickLoad;
                    default:
                        return DeathAction.Normal;
                }
            }
            catch (Exception ex)
            {
                Ctx.Log.LogWarning("Death: deciding failed, the game's own death - " + ex.Message);
                return DeathAction.Normal;
            }
        }

        /// What a death's decision reads (DeathPlan). The practice half adds
        /// the spot (a file check: per death, and once a second for the open tab).
        private DeathSituation Situation(DeathKind kind, bool slotKnown)
        {
            DeathSituation s = new DeathSituation();
            s.Kind = kind == DeathKind.Capture ? DeathCase.Capture
                   : kind == DeathKind.BossWake ? DeathCase.BossWake
                   : kind == DeathKind.PermaDeath ? DeathCase.PermaDeath
                   : kind == DeathKind.Multiplayer ? DeathCase.Multiplayer
                   : DeathCase.Real;

            // The fallback when the choice cannot apply is always a reload
            // (DeathPlan; T-0226 removed the separate toggle, the old
            // Deaths.QuickLoadOnDeath key is no longer read).
            s.ReloadOnCapture = _quickLoadCaptureCfg.Value;
            // Race: the boss fight always reloads (author, 2026-12-04).
            s.ReloadInBoss = DeathPlan.ReloadInBoss(Ctx.DeathTools != null, _quickLoadBossCfg.Value);
            s.SlotKnown = slotKnown;

            s.ReviveLocked = Ctx.Run.Locks("revive");
            s.GoLocked = Ctx.Run.Locks("go");
            s.RunActive = Ctx.Run.Active;
            s.RunRestart = Ctx.RunRestart != null ? Ctx.RunRestart.RestartFrom : null;
            if (Ctx.DeathTools != null) Ctx.DeathTools.Fill(ref s);
            return s;
        }

        /// A Reload save on death is under way: run mode keeps the attempt
        /// through its title screen / load (RunModeModule consumes it), or
        /// ends it when EndsAttempt.
        public bool ReloadPending { get; private set; }

        /// The pending reload ends a run mode attempt (Race's Automatically restart attempt on death): run
        /// mode ends the attempt at the death (author, 2026-12-04).
        public bool EndsAttempt { get; private set; }

        public void ConsumeReload() { ReloadPending = false; }

        private void OnHandled(DeathKind kind, DeathAction action)
        {
            if (action == DeathAction.QuickLoad || action == DeathAction.QuickLoadInGame)
            {
                ReloadPending = true;
                EndsAttempt = DeathPlan.EndsAttempt();
                _pendingEndAttempt = true;   // the timer's end waits for Tick, not the death patch (T-0558)
            }

            if (action == DeathAction.Revive) _pendingRevive = true;
            if (action == DeathAction.RestartRun)
            {
                _pendingRunRestart = true;
                _status = "restarting the attempt...";
            }
            if (action == DeathAction.QuickLoadInGame)
            {
                _pendingInGameLoad = true;
                _status = "reloading slot " + _quickLoadSlot + (InPlace ? "..." : " without the menu...");
            }
            if (action == DeathAction.QuickLoad)
                StartMenuLoad("reloading slot " + _quickLoadSlot + "...");
        }

        // ------------------------------------------------------------------
        public override void Tick()
        {
            RefreshText();

            if (_pendingEndAttempt)
            {
                _pendingEndAttempt = false;
                // The practice run timer's attempt ends with the save's reload
                // (T-0558); a failure here must not stop the reload.
                try
                {
                    if (Ctx.Timer != null && DeathPlan.SaveReloadEndsPracticeAttempt(
                            Ctx.DeathTools != null, Ctx.Run.Active, Ctx.Timer.TimerMs() >= 0))
                        Ctx.Timer.EndAttemptForReload("reload on death");
                }
                catch (System.Exception e)
                {
                    Ctx.Log.LogWarning("Deaths: ending the timer's attempt failed (the reload goes on): " + e.Message);
                }
            }

            if (_pendingRevive)
            {
                _pendingRevive = false;
                if (Ctx.DeathTools != null)
                {
                    _status = Ctx.DeathTools.Revive(_reviveOutcome);
                }
            }

            if (_pendingRunRestart)
            {
                _pendingRunRestart = false;
                if (Ctx.RunRestart != null) Ctx.RunRestart.RestartAfterDeath();
                _status = "restarted the attempt";
            }

            if (_pendingInGameLoad) LoadInGame();
            if (_pendingQuickLoad) DriveTitleScreen();
        }

        private void LoadInGame()
        {
            _pendingInGameLoad = false;
            string note = "";
            if (InPlace)
            {
                int slot = _quickLoadSlot;
                float start = Time.realtimeSinceStartup;
                string why = Ctx.DeathTools.ReloadInPlace(slot, delegate(string error) { InPlaceDone(slot, start, error); });
                if (why == null)
                {
                    // A restore can finish (or fail) before it returns.
                    if (_status.StartsWith("reloading", StringComparison.Ordinal)) _status = "reloading slot " + slot + " in place...";
                    return;
                }
                note = " - in place cannot apply: " + why;
            }
            LoadWithLoad(note);
        }

        // One log line per reload in place: done (and how long, death to
        // playable), or failed and loading instead.
        private void InPlaceDone(int slot, float start, string error)
        {
            float took = Time.realtimeSinceStartup - start;
            if (error == null)
            {
                // No load follows: nothing for run mode to carry over (and
                // run mode never reloads in place).
                ReloadPending = false;
                _status = "reloaded slot " + slot + " in place (" + took.ToString("0.0") + " s)";
                Ctx.Log.LogInfo("Reload save on death: slot " + slot + " reloaded in place in " + took.ToString("0.00") +
                                " s (a Quick load of the slot's save).");
                return;
            }
            LoadWithLoad(" - in place failed after " + took.ToString("0.0") + " s: " + error);
        }

        /// The game's own load of the slot: from in game (Resume) or, with
        /// Skip the title screen off, through the menu. `note`: why not in place.
        private void LoadWithLoad(string note)
        {
            if (!DeathPlan.SkipMenu(Ctx.Run.Active, _skipMenuCfg.Value))
            {
                Ctx.Log.LogInfo("Quick-load: loading slot " + _quickLoadSlot + " via the title screen" + note + ".");
                if (DeathHooks.GameOverNow()) StartMenuLoad("reloading slot " + _quickLoadSlot + "...");
                else _status = "reload failed: the death's game is gone - load from the menu";
                return;
            }

            string err = _loader.LoadSlotWithoutMenu();
            if (err == null)
            {
                _status = "reloaded slot " + _quickLoadSlot + " without the menu";
                Ctx.Log.LogInfo("Quick-load: loading slot " + _quickLoadSlot + " from in game (no menu)" + note + ".");
                return;
            }

            // Fall back to the menu path: the death was skipped, so end it
            // the game's way and let the title screen load the slot.
            Ctx.Log.LogWarning("Quick-load without the menu failed (" + err + ") - using the menu" + note + ".");
            if (DeathHooks.GameOverNow())
                StartMenuLoad("reloading slot " + _quickLoadSlot + " via the menu (in-game load failed)...");
            else
                _status = "reload failed: " + err + " - load from the menu";
        }

        private void StartMenuLoad(string status)
        {
            _pendingQuickLoad = true;
            _quickLoadStarted = Time.unscaledTime;
            _titleSeenFrame = -1;
            _title = null;
            _status = status;
        }

        private void DriveTitleScreen()
        {
            if (Time.unscaledTime - _quickLoadStarted > TitleTimeout)
            {
                _pendingQuickLoad = false;
                _status = "reload gave up: title screen never appeared - load from the menu";
                Ctx.Log.LogWarning("Quick-load: " + _status);
                return;
            }

            ResolveTitle();
            if (_titleInstance == null) return;

            // Instance is null on a return to the title (T-0247): the
            // lookup by path runs four times a second while waiting.
            if (_title == null)
            {
                if (Time.unscaledTime < _nextTitleLook) return;
                _nextTitleLook = Time.unscaledTime + 0.25f;
                _title = TitleLoad.FindTitle(_titleType);
                if (_title == null) return;
            }
            UnityEngine.Object title = _title;

            // Give the title screen a frame after it appears, so its own
            // Awake/Start/OnEnable have run before we press its buttons.
            if (_titleSeenFrame < 0) { _titleSeenFrame = Time.frameCount; return; }
            if (Time.frameCount < _titleSeenFrame + 2) return;

            _pendingQuickLoad = false;
            try
            {
                _onSinglePlayer.Invoke(title, null);
                _onLoad.Invoke(title, null);
                _onSlotSelection.Invoke(title, new object[] { _quickLoadSlot });
                _status = "reloaded slot " + _quickLoadSlot;
                Ctx.Log.LogInfo("Quick-load: loading slot " + _quickLoadSlot + " via the title screen.");
            }
            catch (Exception ex)
            {
                _status = "reload failed: " + ex.Message + " - load from the menu";
                Ctx.Log.LogWarning("Quick-load: " + ex);
            }
        }

        private void ResolveTitle()
        {
            if (_titleResolved) return;
            _titleResolved = true;

            BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type t = GameBridge.FindGameType("TitleScreen");
            if (t != null)
            {
                _titleType = t;
                _titleInstance = t.GetField("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                _onSinglePlayer = t.GetMethod("OnSinglePlayer", inst, null, Type.EmptyTypes, null);
                _onLoad = t.GetMethod("OnLoad", inst, null, Type.EmptyTypes, null);
                _onSlotSelection = t.GetMethod("OnSlotSelection", inst, null, new Type[] { typeof(int) }, null);
            }

            if (_titleInstance == null || _onSinglePlayer == null || _onLoad == null || _onSlotSelection == null)
            {
                _titleInstance = null;
                _status = "reload unavailable: TitleScreen methods not found";
                Ctx.Log.LogWarning("Quick-load: " + _status);
            }
        }

        private int ReadSlot()
        {
            try
            {
                if (_slotProp == null)
                {
                    Type setup = GameBridge.FindGameType("TheForest.Utils.GameSetup");
                    if (setup != null)
                        _slotProp = setup.GetProperty("Slot", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                }
                if (_slotProp == null) return -1;
                return Convert.ToInt32(_slotProp.GetValue(null, null));
            }
            catch (Exception) { return -1; }
        }

        private void RefreshText()
        {
            string hooks = _hooks.Status;
            if (!ReferenceEquals(hooks, _hooksShown)) { _hooksShown = hooks; _hooksText.text = "Death hooks: " + hooks; }
            if (!ReferenceEquals(_status, _statusShown))
            {
                _statusShown = _status;
                // A reload that failed says so on screen (T-0759: no status line on the page).
                if (DeathRows.IsFailure(_status))
                {
                    Ctx.Notice.Show(ReloadFailedText, 8f);
                    Ctx.Log.LogWarning("Deaths: reload failure shown in a notice: " + _status);
                }
            }
        }

        // ------------------------------------------------------------------

        /// Settings > DEATHS: the rows, the answer at the right; a row that
        /// does not apply to the picked answer is grey (T-0759). No category
        /// sets or forbids any of it (author, 2026-12-13). Returns the y below.
        public float DrawSettingsPage(float y, float w)
        {
            IDeathTools tools = Ctx.DeathTools;
            bool practice = tools != null;
            w = Mathf.Min(w, PageMaxW);
            DeathChoice choice = Choice;
            int picked = DeathRows.AnswerIndex(choice, practice);
            int a;
            if (practice)
            {
                _onDeathDd.SetItems(PracticeAnswers);
                a = MenuRows.ListRow(0f, ref y, w, PageRowH, OnDeathText, _onDeathDd, picked, false, PageRowSize, PageAnswerSize);
            }
            else a = Row(ref y, w, OnDeathText, RunAnswers, picked, false);
            if (a >= 0 && a != picked)
            {
                DeathChoice c = DeathRows.ChoiceAt(a, practice);
                _choiceCfg.Value = c.ToString();
                Ctx.Log.LogInfo("Deaths: on death " + c + " (Settings).");
            }
            bool off = !DeathRows.ReloadRowsApply(Choice, practice);
            a = Row(ref y, w, CaptureText, KeepSkip, _quickLoadCaptureCfg.Value ? 1 : 0, off);
            if (a >= 0 && (a == 1) != _quickLoadCaptureCfg.Value)
            {
                _quickLoadCaptureCfg.Value = a == 1;
                Ctx.Log.LogInfo("Deaths: cave capture " + (a == 1 ? "skipped" : "kept") + " (Settings).");
            }
            if (!practice) return y;   // the run file: the boss fight always reloads, never in place

            a = Row(ref y, w, BossText, KeepReload, _quickLoadBossCfg.Value ? 1 : 0, off);
            if (a >= 0 && (a == 1) != _quickLoadBossCfg.Value)
            {
                _quickLoadBossCfg.Value = a == 1;
                Ctx.Log.LogInfo("Deaths: boss fight " + (a == 1 ? "reloads" : "kept") + " (Settings).");
            }
            a = Row(ref y, w, ReloadHowText, InPlaceLoad, tools.InPlace ? 0 : 1, off);
            if (a >= 0 && (a == 0) != tools.InPlace)
            {
                tools.InPlace = a == 0;
                Ctx.Log.LogInfo("Deaths: reload " + (a == 0 ? "in place" : "with a load") + " (Settings).");
            }

            // The practice toggles, not tied to dying (they cover Creative):
            // here until the GAME page is built (ui-pass 4.6). A run's
            // category decides them during a run.
            // a band heading (the kit's, T-0773)
            y = MenuRows.Band(0f, y, w, PracticeHead, MenuRows.BandGap);
            bool run = Ctx.Run.Active;
            // During a run they follow its category: said where they grey out (in the band, at its right).
            if (run) MenuRows.Text(new Rect(0f, y - MenuRows.BandH, w - MenuRows.BandPad, MenuRows.BandH), ByCategoryText, MenuRows.BandSize, TextAnchor.MiddleRight, MenuRows.Grey, true);
            a = Row(ref y, w, NoBloodText, OffOn, tools.NoBlood ? 1 : 0, run);
            if (a >= 0) tools.NoBlood = a == 1;
            a = Row(ref y, w, NoStaggerText, OffOn, tools.NoStagger ? 1 : 0, run);
            if (a >= 0) tools.NoStagger = a == 1;
            a = Row(ref y, w, GodModeText, OffOn, tools.GodMode ? 1 : 0, run);
            if (a >= 0) tools.GodMode = a == 1;
            return y;
        }

        private static int Row(ref float y, float w, GUIContent label, GUIContent[] answers, int picked, bool off)
        {
            int a = MenuRows.AnswerRow(0f, y, w, PageRowH, label, answers, picked, off, PageRowSize, PageAnswerSize);
            y += PageRowH;
            return a;
        }
    }
}
