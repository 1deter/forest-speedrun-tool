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
    //   live enemies  hidden and frozen where they stand while the replay
    //                 shows a run's recorded enemies, and switched back on
    //                 as they were at its end (Game/ReplayEnemies, T-1152):
    //                 the replay key and WATCH on a TIMES row alike. A run
    //                 that recorded no enemy leaves them alone, as before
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

        private ConfigEntry<bool> _replayActorsCfg;
        private readonly ActorCast _cast = new ActorCast();
        private Attempt _actorsFor;
        private List<string> _panelsBefore;
        private int _breaksDone;
        private bool _breaksMade;

        private void InitReplayActors(ModuleContext ctx)
        {
            _replayActorsCfg = ctx.Config.Bind("Runs", "ReplayActors", true,
                "Replays: WATCH shows the enemies a run recorded (copies with no AI) and replays the panels they broke; the live enemies are hidden and frozen meanwhile and carry on after it. Runs record them only with RecordActors on.");
        }

        /// WATCH started, or it switched to another run.
        private void StartReplayActors(Attempt src)
        {
            EndReplayActors();
            if (_replayActorsCfg == null || !_replayActorsCfg.Value) return;
            if (src == null || src.Actors == null || src.Actors.Empty) return;
            if (MenuClose.Multiplayer()) return;   // the enemies and the panels are the others' too, as the sky (T-1363)
            _actorsFor = src;
            try { SetUpReplayActors(src); }
            catch (System.Exception e)
            {
                // Never leaves the live enemies hidden or a half-built stage behind.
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
            // Hidden only for a run that recorded enemies: its copies take their place. A run with
            // panel breaks or animals alone plays among the live enemies, as every replay did before.
            string enemies = !ActorPlay.HasEnemies(src.Actors.Actors) ? "not touched (the run recorded none)" : ReplayEnemies.Hide();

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
            // The same for the watcher's own animals, where the run recorded its animals (T-2331).
            string animals = !ActorPlay.HasAnimals(src.Actors.Actors) ? "not touched (the run recorded none)" : ReplayAnimals.Hide(Ctx.Log);
            Ctx.Log.LogInfo("Replay actors: live enemies " + enemies + "; live animals " + animals + "; panel breaks " + panels + ".");
        }

        /// Every frame of WATCH, at the clock's time.
        private void TickReplayActors(Attempt src, float t)
        {
            if (!ReferenceEquals(_actorsFor, src) || src == null) return;
            try { ShowReplayActors(src, t); }
            catch (System.Exception e)
            {
                // The replay goes on without them; the live enemies and the panels go back.
                Ctx.Log.LogWarning("Replay actors: stopped, a frame failed: " + e.GetType().Name + ": " + e.Message);
                EndReplayActors();
            }
        }

        private void ShowReplayActors(Attempt src, float t)
        {
            // A state restored under the replay ends the whole replay as the restore begins
            // (OnRestoreDuringReplay), so no frame of it comes here.
            ReplayEnemies.Hold();
            ReplayAnimals.Hold();
            string notFrozen = ReplayEnemies.TakeFailure();
            if (notFrozen != null)
                Ctx.Log.LogWarning("Replay actors: a live enemy could not be frozen and is left in (the first: " + notFrozen + ").");
            if (!GameLoading.Now)
            {
                Transform cam = _replayCam.Camera != null ? _replayCam.Camera.transform : null;
                _cast.Show(t, cam != null ? cam.position : PlayerPosition());
            }
            if (_panelsBefore == null) return;

            IList<WorldBreak> breaks = src.Actors.Breaks;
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
                if (panel != null)
                {
                    // A panel that came with a cave loaded since the replay's start is not in
                    // the list taken then, and what is not listed is not put back (I-0376).
                    string was = PanelKeeper.Current.Entry(panel);
                    if (was != null && !_panelsBefore.Contains(was)) _panelsBefore.Add(was);
                }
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
            PutBack("enemy copies", _cast.Clear);   // the live ones come back below whatever fails here
            // Also when a restore ends the replay: this runs as the restore begins, so the panels
            // the replay broke are whole before the state sets its own (one the state does not
            // list would stay broken otherwise).
            PutBack("panels", delegate { PutPanelsBack("the replay ended"); });
            _panelsBefore = null;
            _breaksDone = 0;
            int hidden = ReplayEnemies.Back();
            if (hidden >= 0)
                Ctx.Log.LogInfo("Replay actors: the replay ended - " + hidden + " live enemies switched back on as they were.");
            if (ReplayEnemies.LastAnimalsBack >= 0)
            {
                Ctx.Log.LogInfo("Replay actors: the replay ended - " + ReplayEnemies.LastAnimalsBack + " live animals are drawn again.");
                ReplayEnemies.LastAnimalsBack = -1;
            }
            if (ActorFlames.Failures > 0)
            {
                Ctx.Log.LogWarning("Replay actors: " + ActorFlames.Failures + " flame(s) on a burning copy could not be shown (the last: " + ActorFlames.LastFailure + ").");
                ActorFlames.Failures = 0;
            }
            if (ActorReplica.TintsRewritten > 0)
            {
                Ctx.Log.LogInfo("Replay actors: " + ActorReplica.TintsRewritten + " copy tint(s) read back off after SetVector and were written as a colour (T-1342's guard acted).");
                ActorReplica.TintsRewritten = 0;
            }
        }
    }
}
