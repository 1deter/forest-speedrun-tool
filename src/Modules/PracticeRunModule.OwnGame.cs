using System;
using BepInEx.Configuration;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The watcher's own game over a replay that loads a start (T-2511).
    //
    // WHY: loading the start replaces the whole player and the world: armour,
    // clothes, pieces on weapons, quick slots, strength, the book and the map
    // stayed the start's after the replay, and the game's next save kept them.
    // The single put-backs (bag, hands, stats) only ever covered what was
    // thought of.
    //
    // WHAT: WATCH first captures the game as it is, in memory
    // (SavestateModule.CaptureOwn); leaving the replay loads that back as a
    // Quick load does, then the single put-backs run as before: they set
    // what a load itself leaves out (the bag's room, T-2510), and they are
    // all there is when the capture was refused. Every way out that loads
    // nothing of its own goes this way: ESC, Go, Go to, a restart to a spot
    // with no start, one whose start fails (noclip is refused during a replay). What was asked for goes on
    // once the game is back. A restart that loads its start, and a loaded
    // savestate, replace the player on purpose: nothing is given back.
    //
    // Nothing is written to disk: the slot's save is as the game last wrote it, also
    // when the game is closed during a replay.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private const float GiveBackTimeout = 90f;   // a load can end without its callback (the title)

        private ConfigEntry<bool> _ownGameCfg;
        private SavestateFile _own;       // their game at WATCH, before the start's load; null = not kept
        private SavestateFile _ownLast;   // the one given back last, while its hands and bag still come
        private int _ownLastRestores;     // no restore since: the game is still that one
        private Action _captureNext;      // WATCH's capture, waiting for the late step of a load just before it
        private bool _capturing;          // that capture runs
        private SavestateFile _failedOwn; // this module failed while a start loaded: given back when it lands
        private SavestateFile _heldOwn;   // a restart left the replay: for when its start fails to load
        private bool _startLoaded;        // a start has been loaded over it since
        private float _givingUntil = -1f;
        private int _givingSeq;
        private Action _afterGiving;      // asked for while it was coming back; the last one counts

        /// Their own game is being loaded back.
        private bool GivingBack { get { return _givingUntil >= 0f && Time.realtimeSinceStartup < _givingUntil && !PlayerRef.AtTitleScreen; } }

        /// From WATCH until the start's load begins: the player is held and unharmed and no trigger is read, as under the camera.
        private bool KeepingOwn { get { return WatchLoading && (_captureNext != null || _capturing); } }

        private bool OwnLastStands { get { return _ownLast != null && _ownLastRestores == RestoresBegun(); } }

        private bool OwnGoesBack { get { return _own != null && _startLoaded; } }

        /// SavestateModule.StartUnwanted: Esc while the start loads. With their own game not kept the start's
        /// world stays, and is held as any other load's. Only for a game on the surface: loading that one back
        /// runs the new world's family setup, a cave one does not and needs the start's to have run.
        private bool StartUnwanted() { return _watchCancelled && WatchLoading && OwnGoesBack && SavestateModule.SurfaceFamilies(_own); }

        /// SaveHold.Blocked: a save would keep the replay's start, or half of what comes back.
        private string NoSaveNow()
        {
            if (_camOn || _wallsWait || WatchLoading) return "a replay is on, leave it first";
            return GivingBack || BagReturningNow() || (LoadStep.StepRunning && OwnLastStands) ? "your game is still coming back after the replay" : null;
        }

        private bool KeepsOwnGame
        {
            get
            {
                if (_ownGameCfg == null)
                    _ownGameCfg = Ctx.Config.Bind("Runs", "ReplayKeepsOwnGame", true,
                        "WATCH keeps your whole game before it loads the replay's start, and loads it back when you leave the replay. Off: only your place, bag, hands and stats come back.");
                return _ownGameCfg.Value;
            }
        }

        /// Captures the watcher's game, then loads the start. False: nothing to keep, load the start now.
        private bool KeepOwnFirst(int seq, bool take, Segment spot, string logName)
        {
            if (_savestates == null || !ReplayWorld.CapturesFirst(KeepsOwnGame, _fromTitle, _own != null, _startLoaded)) return false;
            _practice.CloseForReplay();
            _captureNext = delegate { CaptureOwnNow(seq, take, spot, logName); };
            TickCaptureNext();
            return true;
        }

        /// A load's late step brings the weapons' upgrades in: a capture before it ends would keep them wrong.
        private void TickCaptureNext()
        {
            if (PlayerRef.AtTitleScreen) _ownLast = null;   // another slot can be continued from there
            if (KeepingOwn) HoldUnharmed();   // what a hit takes besides health would be kept as theirs
            if (WatchOnItsWay || GivingBack) HoldUnharmedInLoad();   // cancelled or not, until their own game is back (T-2513)
            if (_captureNext == null) return;
            if (_watchPending && WatchLoading && !_watchCancelled && LoadStep.StepRunning) return;
            Action next = _captureNext;
            _captureNext = null;
            next();
        }

        private void CaptureOwnNow(int seq, bool take, Segment spot, string logName)
        {
            if (seq != _watchSeq || !_watchPending) return;
            if (TooLate()) return;
            if (_watchCancelled) { CancelledBeforeStart(); return; }
            _capturing = true;
            _savestates.CaptureOwn("the watcher's own game", delegate(SavestateFile f, string error)
            {
                _capturing = false;
                if (seq != _watchSeq || !_watchPending) return;   // a Go since
                if (TooLate()) return;
                _own = f;
                if (f == null && !_watchCancelled)
                {
                    Ctx.Log.LogWarning("Replay camera: your own game not kept - " + error + "; place, bag, hands and stats alone come back.");
                    Ctx.Notice.Show(NoticeKind.NotDone, "YOUR GAME NOT KEPT", "armour, clothes, weapon upgrades and the world will stay the replay's");
                }
                if (_watchCancelled) { CancelledBeforeStart(); return; }
                LoadStartFor(seq, take, spot, logName);
            });
        }

        /// WATCH's time ran out before the start's load began: the player is free since, so no start is
        /// loaded over them and they stay where they are (I-1267).
        private bool TooLate()
        {
            if (WatchLoading) return false;
            bool cancelled = _watchCancelled;
            _watchPending = false;
            _watchCancelled = false;
            _placeKept = false;
            _own = null;
            _statsBefore.Forget();
            if (cancelled) Ctx.Log.LogInfo("Replay camera: not started - cancelled, and keeping your own game took too long.");
            else CamRefused("Keeping your own game took too long.", "keeping your own game took too long");
            return true;
        }

        private void CancelledBeforeStart()
        {
            _watchPending = false;
            _watchCancelled = false;
            Ctx.Log.LogInfo("Replay camera: not started - cancelled before the start was loaded.");
            PutRunnerBack();
        }

        /// Loads `own` back, then `finish` and what was asked for meanwhile.
        private void GiveBack(SavestateFile own, Action finish)
        {
            int seq = ++_givingSeq;
            _afterGiving = null;
            _ownLast = own;
            _givingUntil = Time.realtimeSinceStartup + GiveBackTimeout;
            float from = Time.realtimeSinceStartup;
            _savestates.RestoreOwn(own, delegate(string error)
            {
                if (seq != _givingSeq) return;
                _givingUntil = -1f;
                _ownLastRestores = RestoresBegun();
                Action after = _afterGiving;
                _afterGiving = null;
                if (error == SavestateModule.GameLeft || PlayerRef.AtTitleScreen) return;
                if (error != null) Ctx.Log.LogWarning("Replay camera: your own game not loaded back - " + error + "; place, bag, hands and stats alone.");
                else Ctx.Log.LogInfo("Replay camera: your own game is back, " + (Time.realtimeSinceStartup - from).ToString("0.00") + " s after the replay.");
                finish();
                if (after != null) after();
            });
        }

        /// PracticeModule.BackFirst: a Go, Go to, noclip or restart asked for during a replay that loaded a
        /// start, or while the own game comes back from one.
        private bool BackFirst(Action then, bool loads)
        {
            ReplayWorld.BeforeMove step = ReplayWorld.MoveStep(GivingBack, _placeKept && !_fromTitle && (_camOn || _wallsWait), OwnGoesBack, loads);
            if (step == ReplayWorld.BeforeMove.Wait) { _afterGiving = then; return true; }
            if (step == ReplayWorld.BeforeMove.GoOn) return false;
            if (_wallsWait)
            {
                _watchSeq++;
                _watchPending = false;
                _watchCancelled = false;
                _wallsWait = false;
                _worldFollows = false;
                Ctx.Notice.Clear(WallsLine);
                SetCamStatus("");
                Ctx.Log.LogInfo("Replay camera: not started - the player moves on while the cave came in.");
                PutRunnerBack(then, false);
                return true;
            }
            _thenAfterBack = then;
            try { EndReplayCamera("the player moves on"); }
            finally { _thenAfterBack = null; }
            return true;
        }

        private Action _thenAfterBack;

        /// EndReplayCamera's put-back: with what BackFirst goes on with, if that ended it.
        private void PutRunnerBackThen()
        {
            Action then = _thenAfterBack;
            _thenAfterBack = null;
            PutRunnerBack(then, then == null);
        }

        /// PracticeModule.StartFailed: `place` runs in the watcher's own game, and gives the bag back
        /// (HeldBagAtPlacement).
        private bool StartFailed(Action place)
        {
            SavestateFile own = _heldOwn;
            _heldOwn = null;
            if (own == null || !_bagHeld || !Ctx.Player.Found || PlayerRef.AtTitleScreen || Ctx.Run.Active) return false;
            GiveBack(own, place);
            return true;
        }

        /// This module failed: nothing of it runs after this, so the body is let go at once, and the
        /// watcher's game comes back with nothing armed. One whose start still loads: when it lands (FailedLoadLanded).
        private void EndForFailure()
        {
            bool loading = _watchPending;
            _watchSeq++;
            _watchPending = false;
            _captureNext = null;
            _capturing = false;
            if (loading && !_camOn && OwnGoesBack) _failedOwn = _own;
            if (!_camOn) return;
            bool own = OwnGoesBack;
            if (own) _thenAfterBack = delegate { };
            EndReplayCamera("the module failed", own ? ReplayEnd.PutBack : ReplayEnd.Stay);
        }

        private void FailedLoadLanded(string error)
        {
            SavestateFile own = _failedOwn;
            _failedOwn = null;
            _own = null;
            _placeKept = false;
            if (error == SavestateModule.GameLeft || !Ctx.Player.Found || PlayerRef.AtTitleScreen || Ctx.Run.Active) return;
            GiveBack(own, delegate { PutBackWhole(false); });
        }

        /// A replay of a run without a start, picked while one with a start played: their own game first.
        private bool GiveBackThenPlay(bool take, Segment spot, string logName, string why)
        {
            int seq = ++_watchSeq;
            _watchPending = true;
            _watchCancelled = false;
            _watchPendingUntil = Time.realtimeSinceStartup + WatchLoadTimeout;
            _watchRestores = RestoresBegun();
            PutRunnerBack(delegate
            {
                if (seq != _watchSeq || !_watchPending) return;
                bool cancelled = _watchCancelled;
                _watchPending = false;
                _watchCancelled = false;
                if (cancelled) { Ctx.Log.LogInfo("Replay camera: not started - cancelled."); return; }
                if (spot != null) Ctx.Log.LogInfo("Replay camera: playing in the world as it is - " + why + ".");
                PlayAsItIs(take, spot, logName);
            }, true);
            return _camOn || _watchPending;
        }
    }
}
