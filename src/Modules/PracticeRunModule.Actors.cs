using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // WATCH shows the run's enemies and what they broke (T-1075;
    // decisions.md *Replays: enemies, animals, the boss and breakables*).
    // Only for a run that recorded them (Data/ActorTrack, T-1074), and only
    // inside WATCH: nothing here runs beside a live run.
    //
    //   the enemies   copies without AI (Game/ActorCast), made when the
    //                 replay starts
    //   live enemies  left in by default: they share the replay. With
    //                 `[Runs] ReplayClearsEnemies` (config file only, off)
    //                 they are taken out for it (Game/ReplayEnemies) and the
    //                 switch goes back at its end. OFF BY DEFAULT because
    //                 they come back only when a later restore or load
    //                 rebuilds enemies, and not every one does: a cave start
    //                 state keeps the live ones, and "Killed enemies after a
    //                 restore" on STAY DEAD rebuilds none (read in the code,
    //                 third to fifth check). Until the PC has shown where
    //                 they return, nothing is removed unasked. Even when on:
    //                 only at a spot whose restart restores a state
    //   panel breaks  the game's own break at the recorded time, and the
    //                 panels put back on a seek back and at the end
    //                 (Game/PanelKeeper). Only while the savestates are
    //                 armed: a panel that could not be put back is never
    //                 broken
    //
    // No setting on screen: `[Runs] ReplayActors` in the config file turns
    // it off (a row would need a mock first).
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private const float BreakReach = 0.75f;   // a recorded break to its panel, metres

        private ConfigEntry<bool> _replayActorsCfg, _replayClearsCfg;
        private readonly ActorCast _cast = new ActorCast();
        private Attempt _actorsFor;
        private List<string> _panelsBefore;
        private int _breaksDone;
        private bool _breaksMade;
        private int _restoresAtStart;

        private void InitReplayActors(ModuleContext ctx)
        {
            _replayActorsCfg = ctx.Config.Bind("Runs", "ReplayActors", true,
                "Replays: WATCH shows the enemies a run recorded (copies with no AI) and replays the panels they broke. Runs record them only with RecordActors on.");
            _replayClearsCfg = ctx.Config.Bind("Runs", "ReplayClearsEnemies", false,
                "Replays: take the live enemies out of the world while WATCH shows a run's recorded enemies, so none walks through it. They do not come back by themselves: only a later restart or load that rebuilds enemies returns them, and a cave spot's restart or 'Killed enemies after a restore' on STAY DEAD may not. Off: the live enemies stay and share the replay.");
        }

        /// WATCH started, or it switched to another run.
        private void StartReplayActors(Attempt src)
        {
            EndReplayActors();
            if (_replayActorsCfg == null || !_replayActorsCfg.Value) return;
            if (src == null || src.Actors == null || src.Actors.Empty) return;
            _actorsFor = src;
            try { SetUpReplayActors(src); }
            catch (System.Exception e)
            {
                // Never leaves the enemies' switch held or a half-built stage behind.
                Ctx.Log.LogWarning("Replay actors: not shown, setting them up failed: " + e.GetType().Name + ": " + e.Message);
                EndReplayActors();
            }
        }

        private void SetUpReplayActors(Attempt src)
        {
            _breaksDone = 0;
            _breaksMade = false;
            _panelsBefore = null;
            _cast.Set(src, Ctx.Log);
            // Taken out only where a restart puts them back: the watched spot's own start state (or
            // its new-game start). A recording with no spot, or a spot whose restart is a teleport
            // alone, would be left without enemies for good - there they stay and share the replay.
            bool restartRestores = !_watchTake && _practice != null && _practice.CurrentHasStartState &&
                                   ReferenceEquals(_practice.CurrentSegment, _timer.Segment);
            string enemies = src.Actors.Actors.Count == 0 ? "not touched (the run recorded none)"
                           : !_replayClearsCfg.Value ? "left in ([Runs] ReplayClearsEnemies is off)"
                           : !restartRestores ? "left in (no start state here to bring them back with: save the spot's start first)"
                           : ReplayEnemies.Out();
            _restoresAtStart = ReplayEnemies.Restores;
            // A spot that keeps its world loaded restarts with a teleport alone: that world has no
            // enemies now, so its next restart restores instead (as after a death, T-0212).
            if (ReplayEnemies.Holding && _practice != null) _practice.DropKeptLoaded("a replay took the live enemies out");

            int breaks = src.Actors.Breaks.Count;
            string panels = "none recorded";
            if (breaks > 0)
            {
                if (!PanelKeeper.CanPutBack) panels = breaks + " recorded, not replayed (no state is armed to put them back from: Go to a spot first)";
                else
                {
                    _panelsBefore = new List<string>();
                    PanelKeeper.Current.Snapshot(_panelsBefore);
                    panels = breaks + " recorded";
                }
            }
            Ctx.Log.LogInfo("Replay actors: live enemies " + enemies + "; panel breaks " + panels + ".");
        }

        /// Every frame of WATCH, at the clock's time.
        private void TickReplayActors(Attempt src, float t)
        {
            if (!ReferenceEquals(_actorsFor, src) || src == null) return;
            try { ShowReplayActors(src, t); }
            catch (System.Exception e)
            {
                // The replay goes on without them; the switch and the panels go back.
                Ctx.Log.LogWarning("Replay actors: stopped, a frame failed: " + e.GetType().Name + ": " + e.Message);
                EndReplayActors();
            }
        }

        private void ShowReplayActors(Attempt src, float t)
        {
            if (ReplayEnemies.Restores != _restoresAtStart)
            {
                // A state was restored under the replay (a quick load, a restart): that world is the
                // runner's, with its own enemies and panels. Nothing of the replay's is put over it.
                _breaksMade = false;
                _breaksDone = 0;
                _panelsBefore = null;
                _actorsFor = null;
                _cast.Clear();
                Ctx.Log.LogInfo("Replay actors: a state was restored during the replay - its enemies and breaks stop, the restored world is left as it is.");
                return;
            }
            if (!GameLoading.Now)
            {
                Transform cam = _replayCam.Camera != null ? _replayCam.Camera.transform : null;
                _cast.Show(t, cam != null ? cam.position : PlayerPosition());
            }
            if (_panelsBefore == null) return;

            List<WorldBreak> breaks = src.Actors.Breaks;
            int due = ActorPlay.BreaksUpTo(breaks, t);
            if (due < _breaksDone)
            {
                // A seek back: every panel as it was, then the ones before t again.
                PutPanelsBack("a seek back");
                _breaksDone = 0;
            }
            int broke = 0, missing = 0;
            for (; _breaksDone < due; _breaksDone++)
            {
                WorldBreak b = breaks[_breaksDone];
                if (b.Kind != WorldBreak.Panel) continue;
                Component panel = PanelKeeper.CanPutBack ? PanelKeeper.Current.Nearest(b.P, BreakReach) : null;
                if (panel != null && PanelKeeper.Current.Break(panel)) { broke++; _breaksMade = true; }
                else missing++;
            }
            if (broke + missing > 0)
                Ctx.Log.LogInfo("Replay breaks: at " + t.ToString("0.00") + " s " + broke + " panel(s) broken" +
                                (missing > 0 ? ", " + missing + " not there (its cave is not loaded, or it is already broken)" : "") + ".");
        }

        private void PutPanelsBack(string why)
        {
            if (!_breaksMade || _panelsBefore == null || PanelKeeper.Current == null) return;
            _breaksMade = false;
            string note;
            try { note = PanelKeeper.Current.Restore(_panelsBefore, true); }
            catch (System.Exception e) { note = "failed: " + e.Message; }
            Ctx.Log.LogInfo("Replay breaks: panels put back (" + why + ")" + (string.IsNullOrEmpty(note) ? "" : " - " + note) + ".");
        }

        /// WATCH ended, however it did.
        private void EndReplayActors()
        {
            if (_actorsFor == null) return;
            _actorsFor = null;
            _cast.Clear();
            if (ReplayEnemies.Restores != _restoresAtStart) _breaksMade = false;   // restored since: its panels stand
            PutPanelsBack("the replay ended");
            _panelsBefore = null;
            _breaksDone = 0;
            if (ReplayEnemies.Back())
                Ctx.Log.LogInfo("Replay actors: the replay ended - enemies are allowed again; the ones taken out return only with a restart or load that rebuilds enemies.");
        }
    }
}
