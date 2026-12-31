using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // An official co-op run's pure parts (T-2806; decisions.md *Co-op
    // official runs*, *An official co-op attempt starts from Play*).
    //
    // CoopInvite: what the host's tool says about the run in the game's own
    // Steam lobby data, one line under one key, so a teammate's tool joins
    // the run by itself. `Team` is a random word made for each HOST: the
    // website joins the attempts that carry it into one team run.
    //
    // EndReady: the end is the frame a player's own screen shows every
    // player ready at the end panel (n/n). The game starts the cutscene
    // about a second later, and until then Esc takes it back - so the
    // clock's value of that frame is kept, dropped when the count falls or
    // the player leaves the panel, and used when the cutscene starts.
    // ------------------------------------------------------------------
    public sealed class CoopInvite
    {
        /// The lobby data key.
        public const string Key = "forest-overlay-run";
        private const string Format = "1";
        public const int TeamLength = 16;

        public string CategoryId = "";
        public int CategoryVersion;
        public string Difficulty = "";
        public string Spawn = "";
        public string Team = "";

        public static CoopInvite Of(RunCategory cat, RunPreset preset)
        {
            return new CoopInvite
            {
                CategoryId = cat.Id, CategoryVersion = cat.Version, Difficulty = preset.NewGameDifficulty,
                Spawn = preset.NewGameSpawn, Team = NewTeam(),
            };
        }

        public static string NewTeam() { return Guid.NewGuid().ToString("N").Substring(0, TeamLength); }

        public static bool ValidTeam(string s)
        {
            if (s == null || s.Length != TeamLength) return false;
            for (int i = 0; i < s.Length; i++)
                if (!((s[i] >= '0' && s[i] <= '9') || (s[i] >= 'a' && s[i] <= 'f'))) return false;
            return true;
        }

        public string Write()
        {
            return Format + "|" + CategoryId + "|" + CategoryVersion.ToString(CultureInfo.InvariantCulture) + "|" +
                   Difficulty + "|" + Spawn + "|" + Team;
        }

        /// Null when it is not a run this version can join. The line comes from
        /// another player's game: every field is checked, none is shown as it came.
        public static CoopInvite Parse(string line)
        {
            if (string.IsNullOrEmpty(line) || line.Length > 300) return null;
            string[] p = line.Split('|');
            int version;
            if (p.Length != 6 || p[0] != Format || !RunCategory.ValidId(p[1]) || !ValidTeam(p[5])) return null;
            if (!int.TryParse(p[2], NumberStyles.None, CultureInfo.InvariantCulture, out version)) return null;
            if (PlaneSites.Find(p[4]) == null) return null;
            if (Array.IndexOf(PlaneSites.Difficulties, p[3]) < 0 && p[3] != RunPreset.CreativeName) return null;
            return new CoopInvite { CategoryId = p[1], CategoryVersion = version, Difficulty = p[3], Spawn = p[4], Team = p[5] };
        }

        /// The host's category in this player's list, and why there is no run
        /// under it (`why`, a notice's grey text) when there is none.
        public RunCategory CategoryIn(IList<RunCategory> list, out string why)
        {
            why = null;
            RunCategory c = null;
            for (int i = 0; list != null && i < list.Count; i++) if (list[i].Id == CategoryId) c = list[i];
            if (c == null) { why = CoopRun.NotInList; return null; }
            if (c.Refused.Count > 0) { why = NewGamePick.NeedsUpdate; return null; }
            if (!CoopRun.Is(c) || Array.IndexOf(c.NewGameDifficulties(), Difficulty) < 0) { why = CoopRun.NotInList; return null; }
            return c;
        }
    }

    public static class CoopRun
    {
        /// A category HOST starts: co-op, from the game's own new game.
        public static bool Is(RunCategory c) { return c != null && c.Multiplayer == "yes" && c.StartsAsNewGame; }

        /// The host went back from the lobby: no run, and nothing went wrong.
        public const string LeftLobby = "the lobby was left before the game started";
        public const string NotInList = "the host's category is not in your list yet";
        public const string OldCharacter = "joined with a saved character, a run needs a new one";
        /// HOST, PLAY or F7 on the game's own lobby screens.
        public const string InALobby = "leave the lobby first";
        public const string HostStarts = "The host starts the next run.";

        /// Event kinds of the attempt log.
        public const string Ready = "all-ready", NotReady = "all-ready-off";
    }

    public sealed class EndReady
    {
        /// How long the kept time outlives the panel: the cutscene takes the
        /// player's view in the frame it starts, a tick before the run ends.
        public const float Grace = 0.25f;

        private bool _ready;
        private float _timer = float.NaN, _left = -1f;

        /// The count is complete now.
        public bool Ready { get { return _ready; } }

        /// One frame. `atPanel`: the player waits at the end panel; `others`:
        /// the other players in the game, `waiting` of them on the same panel
        /// (-1: could not be read). `timer`: the run clock in seconds. True
        /// when Ready changed.
        public bool Frame(bool atPanel, int others, int waiting, float timer, float now)
        {
            bool ready = atPanel && others >= 0 && waiting >= others;
            if (ready == _ready) return false;
            _ready = ready;
            if (ready) { _timer = timer; _left = -1f; }
            else _left = now;
            return true;
        }

        /// The clock's value to end with, seconds; NaN when there is none.
        public float At(float now)
        {
            return _ready || (_left >= 0f && now - _left <= Grace) ? _timer : float.NaN;
        }

        public void Reset() { _ready = false; _timer = float.NaN; _left = -1f; }
    }

    /// What a teammate's tool says of a host who is gone (T-2834): each once
    /// until the title screen.
    public sealed class HostWatch
    {
        public enum Says { Nothing, HostLeft, LobbyGone }

        private bool _left, _gone, _played;

        /// The player has had control in this game: nothing is said before, under a
        /// loading screen or in the plane, and a menu opened later holds nothing back.
        public bool Played(bool control) { return _played |= control; }

        /// One look, in play. `left`: the host's exit is marked in the lobby;
        /// `lobby`: the lobby's data can still be read.
        public Says Look(bool left, bool lobby)
        {
            if (_left) return Says.Nothing;
            if (left) { _left = true; return Says.HostLeft; }
            if (lobby || _gone) return Says.Nothing;
            _gone = true;
            return Says.LobbyGone;
        }

        public void Reset() { _left = _gone = _played = false; }
    }
}
