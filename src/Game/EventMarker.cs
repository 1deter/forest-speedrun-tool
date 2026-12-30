using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What happened in a run, kept as marks at their time and place (the
    // `e|` lines, Data/RunEvent) for the replay bar, the markers and the
    // website's map. Sources, all already watched:
    //   GameEvents     caves, clothing, passengers, ropes, keycard doors, the
    //                  endgame, and the game's event bus (built, crafted,
    //                  used, kills, hits, trees, bombs, sleep, story) and
    //                  rides - the general names only (Data/EventMarks.KindFor)
    //   AuditWatch     the pause menu (PauseOpen / PauseToggles)
    //   DeathHooks     deaths (a counter)
    //   WorldEvents    the first death's way into Cave 2, which is no event
    //                  of the game's and fires no split (T-2297)
    //   LocalPlayer    in a cave or not, where no cave event said so (T-2265,
    //                  Data/CaveSide); not in the lab, which is "in caves" too
    // One per recorder: the timer's (the run file, so official runs have them:
    // author, 2026-12-24, T-1690) and the practice file's own recording. It
    // only reads; a mark that fails is said once and left out, never thrown
    // into the timer.
    // ------------------------------------------------------------------
    public sealed class EventMarker
    {
        private readonly RunRecorder _rec;
        private readonly GameEvents _events;
        private readonly ManualLogSource _log;
        private Attempt _of;
        private int _deaths, _pauses, _captures;
        private bool _paused, _said;
        private float _pausedAt;
        private readonly CaveSide _side = new CaveSide();
        private static bool _bound;
        private static Func<bool> _inCaves, _inEndgame;

        public EventMarker(RunRecorder rec, GameEvents events, ManualLogSource log)
        {
            _rec = rec;
            _events = events;
            _log = log;
        }

        /// The clock just started: only what comes after is the run's.
        public void Start()
        {
            _of = _rec.Current;
            _deaths = DeathHooks.Deaths;
            _captures = WorldEvents.Captures;
            _pauses = AuditWatch.PauseToggles;
            _paused = AuditWatch.PauseOpen;
            _pausedAt = Time.unscaledTime;
            Bind();             // before the run, not in its first frame
            _side.Begin();
        }

        private void Bind()
        {
            if (_bound) return;
            _bound = true;
            Type lp = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            const BindingFlags any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            if (lp != null)
            {
                _inCaves = FastField.StaticProperty<bool>(lp.GetProperty("IsInCaves", any));
                _inEndgame = FastField.StaticProperty<bool>(lp.GetProperty("IsInEndgame", any));
            }
            if (_inCaves == null || _inEndgame == null)
                _log.LogWarning("Replay marks: LocalPlayer.IsInCaves / IsInEndgame not found, a cave entered without its door is not kept.");
        }

        // Where no cave event told the run (Data/CaveSide).
        private void WatchCave(Vector3 pos)
        {
            if (_inCaves == null || _inEndgame == null) return;
            // A recording goes on over a load; the flag says nothing then.
            if (GameLoading.Now || PlayerRef.AtTitleScreen) { _side.Skip(); return; }
            bool inCave, lab;
            try
            {
                inCave = _inCaves();
                lab = _inEndgame();
            }
            catch (Exception) { _side.Skip(); return; }       // no player for a moment
            if (lab) { _side.Skip(); return; }
            bool first = !_side.Known;
            if (RopeClimb.IsEnteringCave())
            {
                _side.Walks(inCave);
                if (first) _rec.BeganIn(_side.InCave, _side.Cave);
                return;
            }
            string cave = WorldEvents.PolledCaveId;
            CaveSide.Missing lacks = _side.Look(inCave, cave, Time.time);
            if (first) _rec.BeganIn(_side.InCave, _side.Cave);
            if (lacks == CaveSide.Missing.None) return;
            bool enters = lacks == CaveSide.Missing.Entry;
            _rec.RecordEvent(enters ? WorldEvents.CaveEnter : WorldEvents.CaveExit, WorldEvents.CaveLabel(enters ? cave : _side.Cave) ?? EventNames.CaveNoNumber, pos);
            _side.Told(enters, cave);
        }

        /// One of the game's events as it is evaluated (before the occurrence
        /// gate: a companion name is the one that carries the detail).
        public void Event(int at, Vector3 pos)
        {
            if (_rec.State != RunRecorder.RunState.Running) return;
            try
            {
                string text;
                string detail = _events.DetailAt(at);
                string kind = EventMarks.KindFor(_events.NameAt(at), detail, out text);
                if (kind == null) return;
                if (kind == WorldEvents.CaveEnter || kind == WorldEvents.CaveExit)
                {
                    if (!string.IsNullOrEmpty(detail)) text = WorldEvents.CaveLabel(detail) ?? detail;
                    _side.Told(kind == WorldEvents.CaveEnter, detail);
                }
                // A dock is Stairs to the game (T-1170); its blueprint tells its name.
                if (kind == RunAudit.Built && AuditWatch.FinishedName != null) text = AuditWatch.FinishedName(text);
                _rec.RecordEvent(kind, text, pos);
            }
            catch (Exception ex) { Say(ex); }
        }

        /// Every frame: the deaths, a capture and the pause menu since the last one.
        public void Watch(bool on, Vector3 pos)
        {
            if (!on || !ReferenceEquals(_of, _rec.Current)) { Start(); return; }
            try
            {
                if (WorldEvents.Captures == _captures) WatchCave(pos);
                if (DeathHooks.Deaths == _deaths && WorldEvents.Captures == _captures && AuditWatch.PauseToggles == _pauses) return;
                if (DeathHooks.Deaths != _deaths)
                {
                    _deaths = DeathHooks.Deaths;
                    _rec.RecordEvent(RunAudit.Death, null, pos);
                }
                if (WorldEvents.Captures != _captures)
                {
                    // The track alone says where the runner woke.
                    _captures = WorldEvents.Captures;
                    if (WorldEvents.CapturedFrom != null) _rec.RecordEvent(WorldEvents.CaveExit, WorldEvents.CaveLabel(WorldEvents.CapturedFrom), pos);
                    _rec.RecordEvent(WorldEvents.CaveEnter, WorldEvents.CaveLabel(WorldEvents.CaptureCave), pos);
                    _side.Told(true, WorldEvents.CaptureCave);
                }
                if (AuditWatch.PauseToggles == _pauses) return;
                _pauses = AuditWatch.PauseToggles;
                bool open = AuditWatch.PauseOpen;
                if (open == _paused) return;
                _paused = open;
                if (open)
                {
                    _pausedAt = Time.unscaledTime;
                    _rec.RecordEvent(RunAudit.PauseOpen, null, pos);
                }
                else
                    _rec.RecordEvent(RunAudit.PauseClose, "open " + (Time.unscaledTime - _pausedAt).ToString("0.0") + " s", pos);
            }
            catch (Exception ex) { Say(ex); }
        }

        private void Say(Exception ex)
        {
            if (_said) return;
            _said = true;
            _log.LogWarning("Replay marks: something that happened was not kept (" + ex.GetType().Name + " " + ex.Message + "; said once).");
        }
    }
}
