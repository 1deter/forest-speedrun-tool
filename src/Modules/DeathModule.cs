using System;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The practice half of the Deaths tab (T-0554): Reload save on death,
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

        private static readonly GUIContent ReloadInPlaceLabel = new GUIContent(" in place (fast)");
        private static readonly GUIContent ReloadInPlaceText = new GUIContent(
            "In place restores the save without a scene load, the way a start state's Quick load does (about 1 s " +
            "instead of 5-8 s). It is not the game's own load: it marks practice and is never used in run mode. " +
            "The game's load is used instead in run mode, when only one of you and the save is past the vault door, " +
            "or when the save cannot be read - the log line says why.");
        private static readonly GUIContent[] Labels =
        {
            new GUIContent(" Reload spot on death"),
            new GUIContent(" Revive at the current spot (teleport only)"),
        };
        private static readonly GUIContent[] Hints =
        {
            new GUIContent("Health back, then the current spot's start state is restored - Quick or Full load as the spot says; " +
                           "a spot with no start state, or no current spot, reloads your save instead. The current spot is the last one you " +
                           "went to, restarted or saved. A reload ends the practice run timer's current attempt. Marks practice."),
            new GUIContent("Health back and a teleport to the current spot. Nothing is restored, even when the spot has a " +
                           "start state; with no current spot, your save reloads. Marks practice."),
        };
        private static readonly GUIContent RunModeChoiceText = new GUIContent(
            "Run mode: a restart or revive on death is locked during a run unless the run's category allows the " +
            "practice revive; a reload on death follows the category. The line below says what happens instead.");

        private ConfigEntry<bool> _inPlaceCfg;
        private SavestateModule _savestates;
        private ConfigEntry<bool> _noBloodCfg;
        private ConfigEntry<bool> _noStaggerCfg;
        private ConfigEntry<bool> _godModeCfg;
        // True while Cheats.GodMode is on because of our toggle, so turning
        // it off hands back only what we took (gotcha 23).
        private bool _godModeOurs;
        private bool _extrasMarked;

        private PracticeModule _practice;
        private PracticeRunModule _runs;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            ctx.DeathTools = this;   // T-0554: the Deaths tab (DeathReloadModule) draws and asks this half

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
        }

        public override void Shutdown()
        {
            if (ReferenceEquals(Ctx.DeathTools, this)) Ctx.DeathTools = null;
            DeathTools.NoStagger = false;
        }

        // ------------------------------------------------------------------
        // IDeathTools: what the Deaths tab and a death ask of this half.

        public GUIContent[] ChoiceLabels { get { return Labels; } }
        public GUIContent[] ChoiceHints { get { return Hints; } }
        public GUIContent RunModeText { get { return RunModeChoiceText; } }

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
            bool noStagger = Ctx.Run.Forces("nostagger") || (_noStaggerCfg.Value && !Ctx.Run.Locks("nostagger"));
            bool noBlood = Ctx.Run.Forces("nostagger") || (_noBloodCfg.Value && !Ctx.Run.Locks("nostagger"));
            bool godMode = Ctx.Run.Forces("godmode") || (_godModeCfg.Value && !Ctx.Run.Locks("godmode"));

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

            // God mode: kept on while the toggle is (a load or the console may
            // reset the flag); switched off only if we switched it on.
            if (godMode && !PlayerRef.AtTitleScreen && !DeathHooks.IsGodMode())
            {
                if (DeathTools.SetGodMode(true))
                {
                    if (!_godModeOurs)
                    {
                        Ctx.Practice.Mark("god mode");
                        Ctx.Log.LogInfo("Deaths: god mode on (Cheats.GodMode).");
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

        // ------------------------------------------------------------------
        // Drawn by the Deaths tab (DeathReloadModule).

        public float DrawInPlace(float y, float w)
        {
            bool inPlace = UiKit.Toggle(new Rect(30 - UiKit.CheckLeft, y, w - 30 + UiKit.CheckLeft, 22), _inPlaceCfg.Value, ReloadInPlaceLabel);
            if (inPlace && !_inPlaceCfg.Value) _inPlaceCfg.Value = true;
            y += 24f;
            return y + UiText.Note(30, y, w - 30, ReloadInPlaceText) + 6f;
        }

        // Practice toggles - not tied to dying, so they work in Creative.
        public float DrawToggles(float y, float w)
        {
            bool guiWas = GUI.enabled;
            if (Ctx.Run.Active)
            {
                y += UiText.Draw(0, y, w, "Run mode: these three follow the run's category (Runs tab) and cannot be changed during a run.") + 2f;
                GUI.enabled = false;
            }
            bool noBlood = UiKit.Toggle(new Rect(-UiKit.CheckLeft, y, w + UiKit.CheckLeft, 22), _noBloodCfg.Value,
                                      " No blood: keep the blood overlay off (practice)");
            if (noBlood != _noBloodCfg.Value) _noBloodCfg.Value = noBlood;
            y += 26f;
            bool noStagger = UiKit.Toggle(new Rect(-UiKit.CheckLeft, y, w + UiKit.CheckLeft, 22), _noStaggerCfg.Value,
                                        " No stagger: skip the hard-landing stagger on every landing (practice)");
            if (noStagger != _noStaggerCfg.Value) _noStaggerCfg.Value = noStagger;
            y += 26f;
            bool god = UiKit.Toggle(new Rect(-UiKit.CheckLeft, y, w + UiKit.CheckLeft, 22), _godModeCfg.Value,
                                  " God mode: take no damage - the game's own cheat (practice)");
            if (god != _godModeCfg.Value) _godModeCfg.Value = god;
            y += 26f;
            GUI.enabled = guiWas;
            return y;
        }
    }
}
