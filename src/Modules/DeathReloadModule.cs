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
    // What happens when the player dies: the Deaths tab and Reload save on
    // death - the run file's half (T-0554; decisions.md *Module kinds*).
    // The practice half (Restart / Revive at the current spot, Reload in
    // place, no blood / no stagger / god mode) is DeathModule, a Practice
    // module that adds its rows to this tab through Ctx.DeathTools; in the
    // Race profile it is not built and a death only reloads.
    //
    // "When I die" picks the game's own death (the default) or Reload the
    // save; the practice half adds Reload spot on death and Revive
    // at the current spot. The decision is Data/DeathPlan (pure, tested);
    // the Deaths tab shows "Next death: ..." - what it will do and why. A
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
    // RACE PROFILE (author, 2026-12-04): the tab is two toggles, "Automatically
    // restart attempt on death" and "Restart on the second death instead of the first" (the
    // capture toggle, inverted); the boss fight always reloads. In run mode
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
        public override bool HasTab { get { return true; } }
        public override string TabTitle { get { return "Deaths"; } }
        public override int TabOrder { get { return 45; } }

        private static readonly GUIContent QuickLoadText = new GUIContent(
            "Reloading loads your save at once, with the game's own load. " +
            "Not permadeath (the game deletes the save) or multiplayer.");
        private static readonly GUIContent ChoiceTitle = new GUIContent("When I die:");
        private static readonly GUIContent ReloadHowTitle = new GUIContent("Reload the save:");
        private static readonly GUIContent ReloadWithLoad = new GUIContent(" with a load (as the game does)");
        private static readonly string[] ChoiceNames = Enum.GetNames(typeof(DeathChoice));
        private static readonly GUIContent[] ChoiceLabels =
        {
            new GUIContent(" The game's own death"),
            new GUIContent(" Reload the save"),
        };
        private static readonly GUIContent[] ChoiceHints =
        {
            new GUIContent("Nothing changes: the dead cam and the menu, the capture on a game's first death, " +
                           "the boss-room wake-up."),
            new GUIContent("Every death reloads your save (the toggles below for the first death and the boss fight still apply)."),
        };

        // The Race profile's tab (author, 2026-12-04: two toggles, nothing else).
        // T-0617 (author, 2026-12-10): the label is the author's words.
        private static readonly GUIContent ResetLabel = new GUIContent(" Automatically restart attempt on death",
            "A death ends the attempt and starts the next the way the run started: a new-game run starts the same new game; " +
            "a run you loaded yourself loads your save again. The boss fight included. Off: the game's own death.");
        private static readonly GUIContent SecondDeathLabel = new GUIContent(" Restart on the second death instead of the first",
            "The first death of a game stays the game's own: you are captured and wake up in a cave. Later deaths restart.");
        private static readonly GUIContent ResetLockedText = new GUIContent(
            "Run mode: the run's category locks restarting the attempt on death.");
        private static readonly GUIContent ResetForcedText = new GUIContent(
            "Run mode: the run's category turns restarting the attempt on death on for the run.");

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

        private string _lastDeath = "none this session";
        private string _status = "";

        // Built in Tick when a source changes, never in DrawTab.
        private readonly GUIContent _hooksText = new GUIContent("");
        private readonly GUIContent _lastDeathText = new GUIContent("");
        private readonly GUIContent _statusText = new GUIContent("");
        private readonly GUIContent _nextDeathText = new GUIContent("Next death: ...");
        private string _hooksShown, _lastDeathShown, _statusShown, _nextDeathShown;
        private float _nextDeathAt;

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
            map.Add("tab.deaths", KeyCode.None, "Open Deaths tab", OpenMyTab);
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
                _lastDeath = DateTime.Now.ToString("HH:mm:ss") + " (" + kind + "): " + d.Text;
                string detail = string.IsNullOrEmpty(d.Detail) ? "" : " [" + d.Detail + "]";
                Ctx.Log.LogInfo("Death (" + kind + ", " + Choice + "): " + d.Text + detail + ".");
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
            s.ReloadLocked = Ctx.Run.Locks("reload");
            s.ReloadForced = Ctx.Run.Forces("reload");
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
            RefreshNextDeath();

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

        // "Next death: ..." - only while the tab shows (and not in the Race
        // profile's two-toggle tab), once a second (the start state is a
        // file check), rebuilt only when it changes.
        private void RefreshNextDeath()
        {
            if (Ctx.DeathTools == null || !TabShowing || Time.unscaledTime < _nextDeathAt) return;
            _nextDeathAt = Time.unscaledTime + 1f;

            string text;
            if (PlayerRef.AtTitleScreen || !Ctx.Player.Found)
                text = "Next death: no game loaded.";
            else
            {
                DeathKind kind = DeathHooks.PredictKind();
                if (kind == DeathKind.Multiplayer)
                    text = "Next death: the game's own - multiplayer is never changed.";
                else
                    text = "Next death: " + DeathPlan.Decide(Choice, Situation(kind, DeathPlan.IsSlot(ReadSlot()))).Text + ".";
            }
            if (text != _nextDeathShown) { _nextDeathShown = text; _nextDeathText.text = text; }
        }

        private void RefreshText()
        {
            string hooks = _hooks.Status;
            if (!ReferenceEquals(hooks, _hooksShown)) { _hooksShown = hooks; _hooksText.text = "Hooks: " + hooks; }
            if (!ReferenceEquals(_lastDeath, _lastDeathShown)) { _lastDeathShown = _lastDeath; _lastDeathText.text = "Last death: " + _lastDeath; }
            if (!ReferenceEquals(_status, _statusShown)) { _statusShown = _status; _statusText.text = _status; }
        }

        // ------------------------------------------------------------------

        public override void DrawTab(Rect area)
        {
            IDeathTools tools = Ctx.DeathTools;
            if (tools == null) { DrawRaceTab(area.width); return; }

            float w = area.width;
            float y = 4f;
            // One left edge (menu and old window alike): the heading, the texts and the check boxes all start at 0,
            // so a toggle's rect starts where its box's own left padding ends.
            const float ix = -UiKit.CheckLeft;

            // The one choice: what a death does.
            WinPx.Label(new Rect(0, y, w, 20), ChoiceTitle);
            y += 22f;
            DeathChoice choice = Choice;
            int ci = (int)choice;
            int rows = ChoiceLabels.Length + tools.ChoiceLabels.Length;
            if (ci < 0 || ci >= rows) ci = 0;
            for (int i = 0; i < rows; i++)
            {
                GUIContent label = i < ChoiceLabels.Length ? ChoiceLabels[i] : tools.ChoiceLabels[i - ChoiceLabels.Length];
                bool on = UiKit.Toggle(new Rect(ix, y, w - ix, 22), i == ci, label);
                if (on && i != ci)
                {
                    _choiceCfg.Value = ChoiceNames[i];
                    _nextDeathAt = 0f;   // the line follows on the next tick
                }
                y += 24f;
            }
            GUIContent hint = ci < ChoiceHints.Length ? ChoiceHints[ci] : tools.ChoiceHints[ci - ChoiceHints.Length];
            y += UiText.Note(ix, y, w - ix, hint) + 4f;
            if (Ctx.Run.Active) y += UiText.Draw(ix, y, w - ix, tools.RunModeText) + 4f;
            y += UiText.Draw(0, y, w, _nextDeathText) + 10f;

            // How a reload goes: every choice but the game's own death can
            // end in one (picked, or the fallback with no spot).
            if (choice != DeathChoice.GameDeath)
            {
                bool cap = UiKit.Toggle(new Rect(20 + ix, y, w - 20 - ix, 22), _quickLoadCaptureCfg.Value,
                                      " Also on the first death (instead of being captured)");
                if (cap != _quickLoadCaptureCfg.Value) _quickLoadCaptureCfg.Value = cap;
                y += 26f;

                bool boss = UiKit.Toggle(new Rect(20 + ix, y, w - 20 - ix, 22), _quickLoadBossCfg.Value,
                                       " Also in the boss fight (instead of waking up in the boss room)");
                if (boss != _quickLoadBossCfg.Value) _quickLoadBossCfg.Value = boss;
                y += 26f;

                WinPx.Label(new Rect(20, y, w - 20, 20), ReloadHowTitle);
                y += 22f;
                bool withLoad = UiKit.Toggle(new Rect(30 + ix, y, w - 30 - ix, 22), !tools.InPlace, ReloadWithLoad);
                if (withLoad && tools.InPlace) { tools.InPlace = false; _nextDeathAt = 0f; }
                y += 24f;
                {
                    bool skip = UiKit.Toggle(new Rect(50 + ix, y, w - 50 - ix, 22), _skipMenuCfg.Value,
                                           " Skip the title screen (faster; off = load through the menu)");
                    if (skip != _skipMenuCfg.Value) _skipMenuCfg.Value = skip;
                    y += 24f;
                }
                bool wasInPlace = tools.InPlace;
                y = tools.DrawInPlace(y, w);
                if (tools.InPlace != wasInPlace) _nextDeathAt = 0f;
            }

            if (choice != DeathChoice.GameDeath) y += UiText.Note(0, y, w, QuickLoadText) + 8f;

            // Practice toggles - not tied to dying, so they work in Creative.
            y = tools.DrawToggles(y, w);
            // What the button above (or the last death) just did, under it.
            y += UiText.Draw(0, y, w, _statusText) + 4f;

            y += UiText.DrawDim(0, y, w, _hooksText);
            UiText.DrawDim(0, y, w, _lastDeathText);
        }

        // The Race profile: Automatically restart attempt on death and its first-death toggle,
        // and what the last death did.
        // During a run whose category decides it, both are greyed out with
        // the reason (author, 2026-12-04: show runners why, not a silent hide).
        private void DrawRaceTab(float w)
        {
            float y = 4f;
            bool forced = Ctx.Run.Forces("reload");
            bool locked = !forced && Ctx.Run.Locks("reload");
            bool guiWas = GUI.enabled;
            if (forced || locked) GUI.enabled = false;
            bool resetOn = forced || (!locked && _choice != DeathChoice.GameDeath);
            bool reset = UiKit.Toggle(new Rect(-UiKit.CheckLeft, y, w + UiKit.CheckLeft, 22), resetOn, ResetLabel);
            if (reset != resetOn) _choiceCfg.Value = (reset ? DeathChoice.ReloadSave : DeathChoice.GameDeath).ToString();
            y += 26f;
            GUI.enabled = guiWas;
            // Still the runner's when the category forces the reset (DeathPlan
            // reads it either way); not shown when the reset is off or locked.
            if (resetOn)
            {
                bool second = UiKit.Toggle(new Rect(20 - UiKit.CheckLeft, y, w - 20 + UiKit.CheckLeft, 22), !_quickLoadCaptureCfg.Value, SecondDeathLabel);
                if (second == _quickLoadCaptureCfg.Value) _quickLoadCaptureCfg.Value = !second;
                y += 26f;
            }
            if (forced) y += UiText.Draw(0, y, w, ResetForcedText) + 4f;
            else if (locked) y += UiText.Draw(0, y, w, ResetLockedText) + 4f;
            UiText.Draw(0, y, w, _statusText);
        }
    }
}
