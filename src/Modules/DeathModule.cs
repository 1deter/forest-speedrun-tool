using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The practice half of Settings > DEATHS (T-0554, T-0759): Reload save on death,
    // the tab and the hooks are the Core DeathReloadModule; this module
    // adds to it through Ctx.DeathTools (Core/IDeathTools) and is not built
    // in the Race profile.
    //
    // "When I die" (runner feedback: the revive was confusing, worse with
    // practice mode on and another spot current) gains Reload spot on death
    // (T-0558; the spot's start state, Quick / Full as the spot says, else the save) and Revive
    // at the current spot (a teleport, nothing restored).
    //
    // RELOAD IN PLACE (the author's idea, 2026-10-04; off by default - the
    // game's own load stays the default): "Reload the save: in place" reads
    // the slot's save and restores it like a start state's Quick load
    // (SavestateModule.ReloadSlotInPlace) - no scene load, ~1 s instead of
    // ~6 s (bridge, Slot 1). Not the game's load: never in run mode
    // (docs/run-mode.md), marks practice, and falls back to the load
    // when it cannot apply (Data/DeathPlan.InPlaceRefusal: the endgame on
    // one side only, the save unreadable, a savestate action running) or
    // fails; the log line says which and why.
    //
    // Practice toggles, separate from what a death does (author,
    // 2026-09-23): no blood, no stagger, god mode.
    // ------------------------------------------------------------------
    public sealed class DeathModule : OverlayModule, IDeathTools
    {
        public override ModuleKind Kind { get { return ModuleKind.Practice; } }

        public override string Id { get { return "deathtools"; } }
        public override string DisplayName { get { return "Death tools"; } }

        private ConfigEntry<bool> _inPlaceCfg;
        private SavestateModule _savestates;
        private ConfigEntry<bool> _noBloodCfg;
        private ConfigEntry<bool> _noStaggerCfg;
        private ConfigEntry<bool> _godModeCfg;
        // True while Cheats.GodMode is on because of our toggle, so turning
        // it off hands back only what we took (gotcha 23).
        private bool _godModeOurs;
        private bool _extrasMarked;

        // Noclip, the replay camera, a load and a held start keep the runner from harm, whatever the setting says (Data/FrameHold).
        private FrameHold _unharmedHold;
        private bool _wasHeld;

        /// Called every frame of a flight (DebugViewModule) and of a replay (PracticeRunModule, T-1100).
        public void HoldUnharmed() { _unharmedHold.Ask(Time.frameCount); }

        /// The same while a load runs and until the world stands for the first move (T-2513): from this
        /// very moment, since a load's own frame runs physics steps before the next tick. Not where the
        /// game's god mode would have to do it: that puts the health the load gives to 100.
        public void HoldUnharmedInLoad()
        {
            if (!DeathTools.Shields || Ctx.Run.Active) return;
            HoldUnharmed();
            if (!_dead) DeathHooks.Unharmed = true;   // Tick takes it off again
        }

        private PracticeModule _practice;
        private PracticeRunModule _runs;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            ctx.DeathTools = this;   // T-0554: Settings > DEATHS (DeathReloadModule) asks this half; its toggles are on Settings > GAME (T-0781)

            _inPlaceCfg = Ctx.Config.Bind("Deaths", "ReloadInPlace", false,
                "Reload the save in place: the slot's save restored like a savestate's Quick load, no scene load " +
                "(fast; marks practice). Never in run mode; falls back to the load when it cannot apply. Off = " +
                "the game's own load (QuickLoadSkipMenu decides how).");
            // Practice toggles, separate from what a death does (author,
            // 2026-09-23): off by default, so survival keeps the game's
            // own feel; they also cover Creative, where nobody dies.
            _noBloodCfg = Ctx.Config.Bind("Deaths", "NoBlood", false,
                "Practice: never show the blood overlay - it is cleared continuously while this is on, not only on death.");
            _noStaggerCfg = Ctx.Config.Bind("Deaths", "NoStagger", false,
                "Practice: skip the hard-landing stagger and its aftermath (frozen input, slow look, no jump, arms down) " +
                "on every hard landing, as the fall revive does.");
            _godModeCfg = Ctx.Config.Bind("Deaths", "GodMode", false,
                "Practice: the game's own god mode (Cheats.GodMode, console _godmode) - no damage taken.");

            _practice = Host.Find<PracticeModule>();
            _runs = Host.Find<PracticeRunModule>();
            _savestates = Host.Find<SavestateModule>();
            DeclareSettings(ctx.Settings);
            // Settings > GAME's God mode row as a command (T-1441); GAME is that page's feature
            ctx.Commands.Add(this, 150, Feature.Game, new CommandDef
            {
                Name = "god", Does = "Take no damage", Keywords = "godmode invincible", Examples = new[] { "god", "god off" },
                Args = words => new List<CommandArg> { CommandArg.Switch(GodMode, true) },
                Run = a =>
                {
                    if (RunHolds()) return CommandOutcome.Not("GOD MODE NOT CHANGED", "set by the run's category");
                    bool on = CommandArg.Wanted(a, 0, GodMode);
                    if (GodMode != on) SetGodMode(on);
                    return CommandOutcome.Done(on ? "GOD MODE ON" : "GOD MODE OFF");
                },
            });
        }

        // Settings > GAME's PLAYER (T-0781; T-0955: declared here, the toggles' owner). In a run
        // the category decides them: the rows grey, said once in the band (T-0773's accept).
        private static readonly GUIContent ByCategoryText = new GUIContent("SET BY THE RUN'S CATEGORY");

        private void DeclareSettings(SettingsRegistry settings)
        {
            settings.BandNote(this, SettingGroups.Player, PlayerNote);
            settings.Tick(this, SettingGroups.Player, 10, "game.godmode", "God mode", GodModeNow, SetGodMode).Off(RunHolds);
            settings.Tick(this, SettingGroups.Player, 20, "game.noblood", "No blood on the screen", NoBloodNow, SetNoBlood).Off(RunHolds);
            settings.Tick(this, SettingGroups.Player, 30, "game.nostagger", "No stagger after a hard landing", NoStaggerNow, SetNoStagger).Off(RunHolds);
        }

        private bool RunHolds() { return Ctx.Run.Active; }
        private GUIContent PlayerNote() { return Ctx.Run.Active ? ByCategoryText : null; }
        private bool GodModeNow() { return GodMode; }
        private bool NoBloodNow() { return NoBlood; }
        private bool NoStaggerNow() { return NoStagger; }
        private void SetGodMode(bool on) { GodMode = on; LogSwitch("god mode", GodMode); }
        private void SetNoBlood(bool on) { NoBlood = on; LogSwitch("no blood", NoBlood); }
        private void SetNoStagger(bool on) { NoStagger = on; LogSwitch("no stagger", NoStagger); }

        private void LogSwitch(string what, bool on)
        {
            Ctx.Log.LogInfo("Settings: " + what + " " + (on ? "on" : "off") + " (GAME).");
        }

        private bool _dead;

        /// Damage comes back on: no Tick would take the hold off again.
        public override void Failed()
        {
            _dead = true;
            DeathHooks.Unharmed = false;
        }

        public override void Shutdown()
        {
            if (ReferenceEquals(Ctx.DeathTools, this)) Ctx.DeathTools = null;
            DeathTools.NoStagger = false;
            DeathHooks.Unharmed = false;
            if (_godModeOurs) { _godModeOurs = false; DeathTools.SetGodMode(false); }
        }

        // ------------------------------------------------------------------
        // IDeathTools: what Settings > DEATHS and a death ask of this half.

        // Settings > DEATHS's practice rows (T-0759); a run's category decides them during a run.
        // During a run they show what is in effect (the category's), else the runner's setting.
        public bool NoBlood { get { return Ctx.Run.Active ? _noBloodNow : _noBloodCfg.Value; } set { if (_noBloodCfg.Value != value) _noBloodCfg.Value = value; } }
        public bool NoStagger { get { return Ctx.Run.Active ? _noStaggerNow : _noStaggerCfg.Value; } set { if (_noStaggerCfg.Value != value) _noStaggerCfg.Value = value; } }
        public bool GodMode { get { return Ctx.Run.Active ? _godModeNow : _godModeCfg.Value; } set { if (_godModeCfg.Value != value) _godModeCfg.Value = value; } }
        private bool _noBloodNow, _noStaggerNow, _godModeNow;

        public bool InPlace
        {
            get { return _inPlaceCfg.Value; }
            set { if (_inPlaceCfg.Value != value) _inPlaceCfg.Value = value; }
        }

        public void Died()
        {
            if (_practice != null) _practice.DropKeptLoaded("a death");
        }

        public void Fill(ref DeathSituation s)
        {
            Segment cur = _practice != null ? _practice.CurrentSegment : null;
            s.HasSpot = cur != null && _practice.HasSpot;
            s.SpotName = s.HasSpot ? cur.Name : "";
            s.HasStartState = s.HasSpot && _practice.CurrentHasStartState;
            // A run spot's restart always loads (PracticeModule.Restart).
            s.FullLoad = s.HasStartState && (cur.StartRestoreWithLoad || _practice.CurrentIsRunSpot);
            s.PracticeOn = _runs != null && _runs.Enabled;
            // Restart refuses every spot but the run's own during a run.
            s.RunSpotCurrent = _practice != null && _practice.CurrentIsRunSpot;
            s.RestartLocked = Ctx.Run.Locks("restart") && !s.RunSpotCurrent;
            s.ReloadInPlace = _inPlaceCfg.Value;
        }

        public string Revive(DeathOutcome outcome)
        {
            // A run spot's Restart is a run's reset, not practice: no
            // mark on the attempt it ends (T-0552).
            bool runReset = outcome == DeathOutcome.RestartSpot && _practice != null && _practice.CurrentIsRunSpot;
            if (!runReset) Ctx.Practice.Mark("death revive");
            bool teleportOnly = outcome == DeathOutcome.ReviveAtSpot;
            if (_practice != null)
            {
                if (teleportOnly) _practice.TeleportToCurrent();
                else _practice.ReturnToSpot();
            }
            return (teleportOnly ? "revived at '" : "restarted '") +
                   (_practice != null ? _practice.SpotLabel : "?") + "'";
        }

        public string ReloadInPlace(int slot, Action<string> done)
        {
            if (_savestates == null) return "the savestate engine is missing";
            return _savestates.ReloadSlotInPlace(slot, done);
        }

        // ------------------------------------------------------------------
        public override void Tick()
        {
            // Run mode: the toggles follow the category (locked: they keep
            // their saved value but do nothing; forced: on for the run).
            // Overlay features > Game off: none of the three applies, as their rows are gone (T-1252); the
            // settings stay.
            bool game = Host.FeatureShown(ForestOverlay.Data.Feature.Game);
            bool noStagger = Ctx.Run.Forces("nostagger") || (game && _noStaggerCfg.Value && !Ctx.Run.Locks("nostagger"));
            bool noBlood = Ctx.Run.Forces("nostagger") || (game && _noBloodCfg.Value && !Ctx.Run.Locks("nostagger"));
            bool godMode = Ctx.Run.Forces("godmode") || (game && _godModeCfg.Value && !Ctx.Run.Locks("godmode"));
            _noBloodNow = noBlood; _noStaggerNow = noStagger; _godModeNow = godMode;

            DeathTools.NoStagger = noStagger;
            Ctx.Practice.SetOn("no stagger", noStagger);
            Ctx.Practice.SetOn("no blood", noBlood);
            Ctx.Practice.SetOn("god mode", godMode);
            if (noBlood) DeathTools.ClearBlood();
            if ((noBlood || noStagger) && !_extrasMarked)
            {
                _extrasMarked = true;
                Ctx.Practice.Mark(noBlood && noStagger ? "no blood, no stagger"
                                  : noBlood ? "no blood" : "no stagger");
                Ctx.Log.LogInfo("Deaths: practice toggles on -" + (noBlood ? " no blood" : "") +
                                (noStagger ? " no stagger" : "") + ".");
            }
            if (!noBlood && !noStagger) _extrasMarked = false;

            // Held unharmed: a part of noclip or the replay, no practice mark or "on now" line of its own.
            // Not god mode, whose PlayerStats.Update refills health every frame (author, 2026-12-22:
            // "noclip + replay shouldn't refill your health"); that only when a game update hid
            // HealthChange, and never in a run, whose report reads the game's cheats.
            bool held = !Ctx.Run.Active && _unharmedHold.Held(Time.frameCount);
            DeathHooks.Unharmed = held;
            if (held != _wasHeld)
            {
                _wasHeld = held;
                Ctx.Log.LogInfo("Deaths: " + (held ? "no damage" : "damage back on") + " (noclip, a replay, a load or a held start), health " + DeathTools.HealthNow().ToString("0") + ".");
            }
            bool forHold = held && !godMode && !DeathTools.Shields;
            godMode |= forHold;
            // God mode: kept on while the toggle is (a load or the console may
            // reset the flag); switched off only if we switched it on.
            if (godMode && !PlayerRef.AtTitleScreen && !DeathHooks.IsGodMode())
            {
                if (DeathTools.SetGodMode(true))
                {
                    if (!_godModeOurs)
                    {
                        if (!forHold) Ctx.Practice.Mark("god mode");
                        Ctx.Log.LogInfo("Deaths: god mode on (Cheats.GodMode" + (forHold ? ", for noclip or a replay" : "") + ").");
                    }
                    _godModeOurs = true;
                }
            }
            else if (!godMode && _godModeOurs)
            {
                _godModeOurs = false;
                DeathTools.SetGodMode(false);
                Ctx.Log.LogInfo("Deaths: god mode off.");
            }
        }
    }
}
