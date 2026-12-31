using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // An official co-op run's start (T-2806; decisions.md *An official
    // co-op attempt starts from Play*). Routed here by Game/RunStartLoad
    // for a preset with Coop set.
    //
    // HOST, in order:
    // 1. In game: the pause menu's own exit to the title, as a single
    //    player start does (Game/NewGameStart); cheat statics off.
    // 2. The title's own way: OnCoOp, OnMpHost, the difficulty. It ends on
    //    the game's own HOST GAME screen, and there the tool stops: name,
    //    players and private are the host's, CREATE LOBBY and START GAME
    //    their clicks (game-notes *The host's lobby screen*).
    // 3. Once the lobby is there, one line goes into its Steam data
    //    (Data/CoopInvite), for the teammates' tools.
    // 4. The plane's site is pinned while the world loads (NewGameStart's
    //    pick). Clients are put where the host's plane is by the game.
    //
    // TEAMMATE (preset.Joined): nothing is pressed; only step 5.
    //
    // 5. At control the plane axe is given (as every run start does,
    //    T-1061) and done(null) is called.
    //
    // The opening is the game's own from start to end: no skip pressed, no
    // fast-forward, no cover, no mute. Every player of a co-op game shares
    // its clock, so what a single player start does to the time scale is
    // out of the question here.
    //
    // No timeout: a host may wait in the lobby as long as they like. Going
    // back to the title ends the wait (CoopRun.LeftLobby).
    // ------------------------------------------------------------------
    public sealed class CoopRunStart
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const float ScreenTimeout = 60f;
        private const float InviteEvery = 1f;

        private enum Phase { Idle, ToTitle, Title, Screen, Lobby, Opening }

        private readonly ManualLogSource _log;
        private readonly NewGameStart _newGame;
        private Phase _phase;
        private RunPreset _preset;
        private Action<string> _done;
        private float _since, _phaseSince, _nextInvite, _standsSince;
        private bool _invited, _sawPlane;

        public CoopRunStart(ManualLogSource log, NewGameStart newGame)
        {
            _log = log;
            _newGame = newGame;
            CoopGame.Install(log);
        }

        public bool Busy { get { return _phase != Phase.Idle; } }

        /// Null when started (done is called later), else why not.
        public string Start(RunPreset p, Action<string> done)
        {
            if (Busy) return "a run start is already loading";
            string why = CoopGame.Unusable() ?? _newGame.ArmPick(p.Joined ? null : p);
            if (why != null) return why;
            _preset = p;
            _done = done;
            _since = Time.realtimeSinceStartup;
            _invited = _sawPlane = false;
            _nextInvite = 0f;
            _standsSince = -1f;
            string cheats = RunReset.ModeCheats();
            if (p.Joined)
            {
                Enter(Phase.Lobby);
                _log.LogInfo("Co-op run: joined '" + p.Name + "' (" + p.Describe() + ") through the lobby - the attempt starts at control" + (cheats.Length > 0 ? "; cheats off first: " + cheats : "") + ".");
                return null;
            }
            bool fromGame = !PlayerRef.AtTitleScreen;
            string error = fromGame ? _newGame.ExitToTitle() : Host();
            if (error != null) { Stop(); return error; }
            if (fromGame) Enter(Phase.ToTitle);
            _log.LogInfo("Co-op run: '" + p.Name + "' (" + p.Describe() + ") - " + (fromGame ? "to the title through the pause menu's exit, then " : "") +
                         "the game's own HOST GAME screen" + (cheats.Length > 0 ? "; cheats off first: " + cheats : "") + ".");
            return null;
        }

        private string Host()
        {
            string error = _newGame.HostAtTitle(_preset.NewGameDifficulty);
            if (error == null) Enter(Phase.Screen);
            return error;
        }

        private void Enter(Phase p) { _phase = p; _phaseSince = Time.realtimeSinceStartup; }

        /// Once a frame (RunStartLoad.Tick).
        public void Tick()
        {
            if (_phase == Phase.Idle) return;
            float now = Time.realtimeSinceStartup;
            switch (_phase)
            {
                case Phase.ToTitle:
                    if (_newGame.TitleReady) { Enter(Phase.Title); return; }
                    string exit = _newGame.TickExit(now);
                    if (exit != null) Finish(exit);
                    else if (now - _phaseSince > ScreenTimeout) Finish("the title screen did not come");
                    return;
                case Phase.Title:
                    if (now - _phaseSince < NewGameStart.TitleSettle) return;
                    string error = Host();
                    if (error != null) Finish(error);
                    return;
                case Phase.Screen:
                    if (CoopGame.AtLobbyScene) Enter(Phase.Lobby);
                    else if (now - _phaseSince > ScreenTimeout) Finish("the game's HOST GAME screen did not come");
                    return;
                case Phase.Lobby:
                    if (PlayerRef.AtTitleScreen) { Finish(CoopRun.LeftLobby); return; }
                    if (CoopGame.AtLobbyScene) { InLobby(now); return; }
                    if (!CoopGame.Running) return;   // between the two scenes
                    Enter(Phase.Opening);
                    _log.LogInfo("Co-op run: the world loads" + (_preset.Joined ? "" : _invited ? ", teammates' tools know the run" : "; the lobby did NOT take the run's line - teammates' tools do not know the run") + ".");
                    return;
                case Phase.Opening:
                    if (PlayerRef.AtTitleScreen) { Finish("the game went back to the title before control"); return; }
                    if (_newGame.InPlane) { _sawPlane = true; return; }
                    if (!_newGame.HasControl) return;
                    // A teammate's saved character stands at the wreck without the plane before.
                    if (_preset.Joined && CoopGame.SavedCharacter) Finish(CoopRun.OldCharacter);
                    else if (_sawPlane) Control(now);
                    // Seen too late (the category list came after the opening): never a start in the middle of a game.
                    // Counted from here, not from the world's load: that can take longer than this on a slow PC.
                    else if (_standsSince < 0f) _standsSince = now;
                    else if (now - _standsSince > ScreenTimeout) Finish("the start of the game was missed");
                    return;
            }
        }

        // The host's line for the teammates' tools, looked at once a second: BACK
        // and CREATE LOBBY make another lobby without leaving this scene, and it
        // gets the line too. A teammate who left that lobby waits for no run.
        private void InLobby(float now)
        {
            if (now < _nextInvite) return;
            _nextInvite = now + InviteEvery;
            CoopInvite there = CoopInvite.Parse(CoopGame.ReadInvite());
            if (_preset.Joined)
            {
                if (there == null || there.Team != _preset.Team) Finish(CoopRun.LeftLobby);
                return;
            }
            if (there != null && there.Team == _preset.Team) return;
            string line = _preset.Invite;
            _invited = false;
            if (!CoopGame.WriteInvite(line) || CoopGame.ReadInvite() != line) return;
            _invited = true;
            _log.LogInfo("Co-op run: the lobby is open and carries the run for the teammates' tools.");
        }

        private void Control(float now)
        {
            string pick = _newGame.PickError;
            string slot = _preset.Joined ? "" : "; " + _newGame.SlotNone();
            _log.LogInfo("Co-op run: " + (_preset.Joined ? "a teammate's" : "the host's") + " control after " + (now - _since).ToString("0.0") + " s, " +
                         (_preset.Joined ? "" : "site " + _preset.NewGameSpawn + " " + _newGame.PickNote + ", ") +
                         (CoopGame.Others() + 1) + " player(s) in the game" + slot + "; " + _newGame.Axe() + ".");
            if (pick != null) _log.LogWarning("Run start error: " + pick);
            Finish(pick != null ? NewGameStart.PickFailed : null);
        }

        private void Stop()
        {
            _phase = Phase.Idle;
            _done = null;
            _newGame.DisarmPick();
        }

        private void Finish(string error)
        {
            Action<string> done = _done;
            string name = _preset != null ? _preset.Name : "";
            Stop();
            if (error == CoopRun.LeftLobby) _log.LogInfo("Co-op run: '" + name + "' - " + error + ".");
            else if (error != null) _log.LogWarning("Co-op run: '" + name + "' did not start - " + error + ".");
            if (done == null) return;
            try { done(error); }
            catch (Exception ex) { _log.LogWarning("Co-op run: continuation failed: " + ex.Message); }
        }
    }
}
