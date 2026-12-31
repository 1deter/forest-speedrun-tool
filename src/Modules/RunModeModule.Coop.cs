using System;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Official co-op runs (T-2806; decisions.md *Co-op official runs*).
    // Every player's own tool times them: from their own first input to the
    // frame their own screen shows every player ready at the end panel. The
    // website joins the team's attempts and counts the longest.
    //
    // The host starts from the category's page (HOST, or F7) like any new
    // game; Game/CoopRunStart takes it through the game's own lobby. A
    // teammate does nothing: their tool finds the run in the lobby's data
    // (Data/CoopInvite) and opens the attempt when they get control. The
    // end's time is kept by Data/EndReady.
    // ------------------------------------------------------------------
    public sealed partial class RunModeModule
    {
        private const float LobbyLookEvery = 1f;

        private readonly EndReady _endReady = new EndReady();
        private float _nextLobbyLook;
        private string _lobbyTeam = "";     // the team this game has hosted, joined or could not join
        private string _endReadyText = "";
        private float _nextHostLook;
        private string _notStartedWhy;      // said under the loading screen: once more at control (null = nothing to say)
        private readonly HostWatch _hostWatch = new HostWatch();

        private void InitCoop() { if (Ctx.Timer != null) Ctx.Timer.EndTime = CoopEndTime; }

        /// In a co-op run that another player hosts: from its lobby to the attempt's end.
        private bool JoinedRun { get { return (_attemptOpen || _spotStarting) && _newGame != null && _newGame.Joined; } }

        // A teammate starts nothing meanwhile, whatever they have picked or not (F7, PLAY).
        private bool RefuseJoined(string how)
        {
            if (!JoinedRun) return false;
            Ctx.Log.LogInfo("Run mode: new game start (" + how + ") refused - a co-op run another player hosts.");
            Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, NoticeRules.HostStartsNext);
            return true;
        }

        /// A teammate's game reads Standard in a hosted Creative one (IL, T-2806.md 7): the lobby's line says it.
        private bool JoinedCreative { get { return _newGame != null && _newGame.Joined && _newGame.NewGameDifficulty == RunPreset.CreativeName; } }

        private static RunPreset CoopPreset(RunCategory cat, string difficulty, string spawn)
        {
            RunPreset p = RunPreset.CoopGame(cat.Name, difficulty, spawn);
            CoopInvite invite = CoopInvite.Of(cat, p);
            p.Invite = invite.Write();
            p.Team = invite.Team;
            return p;
        }

        // Every frame, from Tick.
        private void TickCoop()
        {
            WatchHost();
            if (_attemptOpen) { WatchEndPanel(); return; }
            if (PlayerRef.AtTitleScreen) { _lobbyTeam = ""; _notStartedWhy = null; _hostWatch.Reset(); return; }
            if (_spotStarting || Time.unscaledTime < _nextLobbyLook) return;
            _nextLobbyLook = Time.unscaledTime + LobbyLookEvery;
            LookForRun();
            if (_notStartedWhy == null || !HasControl) return;
            SayNotStarted(_notStartedWhy);
            _notStartedWhy = null;
        }

        private bool HasControl { get { return Ctx.RunStart != null && Ctx.RunStart.PlayerHasControl; } }

        private void SayNotStarted(string why)
        {
            if (OfficialRunsAllowed) NotStarted(why);
            else Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, NoticeRules.PracticeLoaded);
        }

        // A teammate's game stays in the old world when the host leaves (HOST NOT RESPONDING,
        // for minutes; the game's own exit does the same). Said once, nothing is done for them.
        private void WatchHost()
        {
            if (_lobbyTeam.Length == 0 || Time.unscaledTime < _nextHostLook) return;
            _nextHostLook = Time.unscaledTime + LobbyLookEvery;
            // Not under a loading screen or in the plane: it would be over before they can act.
            if (_spotStarting || !Ctx.Player.Found || !CoopGame.IsClient || PlayerRef.AtTitleScreen) return;
            bool left = CoopGame.HostLeft;
            switch (_hostWatch.Look(left, left || !string.IsNullOrEmpty(CoopGame.ReadInvite())))
            {
                case HostWatch.Says.HostLeft:
                    Ctx.Log.LogInfo("Co-op run: the host left the game.");
                    Ctx.Notice.Show(NoticeKind.Waits, NoticeRules.HostLeft, NoticeRules.HostLeftDo);
                    break;
                case HostWatch.Says.LobbyGone:   // the end's cutscene leaves the lobby too, or Steam is away: for the log only
                    Ctx.Log.LogInfo("Co-op run: the lobby's data is gone, the host's exit was not seen in it.");
                    break;
            }
        }

        // In a lobby whose host started an official run: this player's part of it.
        private void LookForRun()
        {
            if (!CoopGame.InLobby || (CoopGame.Running && !CoopGame.IsClient)) return;   // a host's own lobby
            CoopInvite invite = CoopInvite.Parse(CoopGame.ReadInvite());
            if (invite == null || invite.Team == _lobbyTeam) return;
            string why = null;
            RunCategory cat = OfficialRunsAllowed ? invite.CategoryIn(_categories, out why) : null;
            if (cat == null)
            {
                // Said once the game starts: until then the list can still come, or the host change their mind.
                CheckCategoriesSoon();
                if (!CoopGame.Running) return;
                _lobbyTeam = invite.Team;
                Ctx.Log.LogInfo("Co-op run: the host started an official run (" + invite.CategoryId + " v" + invite.CategoryVersion + ") - no attempt here: " +
                                (OfficialRunsAllowed ? why : NoticeRules.PracticeLoaded) + ".");
                SayNotStarted(why);
                // The game has just started: this one is over before the loading screen is.
                _notStartedWhy = HasControl ? null : why ?? "";
                return;
            }
            _lobbyTeam = invite.Team;
            if (cat.Version != invite.CategoryVersion)
                Ctx.Log.LogInfo("Co-op run: the host has version " + invite.CategoryVersion + " of the category, this tool version " + cat.Version + " - the attempt is judged by its own.");
            RunPreset p = RunPreset.CoopGame(cat.Name, invite.Difficulty, invite.Spawn);
            p.Joined = true;
            p.Team = invite.Team;
            StartPreset(p, cat, "joined the host's lobby");
        }

        private void FillCoopReport(RunReport r)
        {
            _endReady.Reset();
            if (!_newGame.Coop) return;
            r.Team = _newGame.Team;
            r.TeamPlayers = Math.Max(1, CoopGame.Others() + 1);
        }

        // Once a second (Watch): the most players seen in the game.
        private void WatchTeam()
        {
            if (_report.Team.Length == 0) return;
            int players = CoopGame.Others() + 1;
            if (players <= _report.TeamPlayers) return;
            _report.TeamPlayers = players;
            _reportDirty = true;
        }

        // The game's own n/n at the end panel (reflection only while the player waits there).
        private void WatchEndPanel()
        {
            if (_newGame == null || !_newGame.Coop || Ctx.Timer == null) return;
            long ms = Ctx.Timer.TimerMs();
            if (ms < 0) return;
            int others, waiting;
            bool at = CoopGame.AtEndPanel(out others, out waiting);
            if (!_endReady.Frame(at, others, waiting, ms / 1000f, Time.unscaledTime)) return;
            if (_endReady.Ready) _endReadyText = (waiting + 1) + "/" + (others + 1);
            Write(_clock.ElapsedMilliseconds, _endReady.Ready ? CoopRun.Ready : CoopRun.NotReady, _endReadyText);
            Ctx.Log.LogInfo("Co-op run: " + (_endReady.Ready ? "every player at the end panel (" + _endReadyText + ") at " : "no longer every player at the end panel, at ") +
                            RunsBoard.Time(ms / 1000.0) + ".");
        }

        // Asked in the finishing frame: when the run ended by the co-op rule, NaN = now.
        private float CoopEndTime()
        {
            if (!_attemptOpen || _newGame == null || !_newGame.Coop) return float.NaN;
            float at = _endReady.At(Time.unscaledTime);
            if (float.IsNaN(at)) Ctx.Log.LogWarning("Co-op run: the players at the end panel were not seen - the run ends as the cutscene starts.");
            return at;
        }
    }
}
