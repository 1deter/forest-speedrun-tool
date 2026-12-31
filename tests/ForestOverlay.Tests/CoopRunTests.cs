using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-2806: an official co-op run's pure parts.
    public class CoopRunTests
    {
        private const string Team = "0123456789abcdef";

        private static RunCategory Cat(string mp = "yes", string id = "coop-any")
        {
            var c = new RunCategory { Id = id, Name = "Co-op Any%", Version = 3, Difficulty = "Hard", Start = RunCategory.StartNewGame, Multiplayer = mp };
            c.EndEvent = "end-button";
            return c;
        }

        private static string Spawn { get { return PlaneSites.All[0].Marker; } }

        [Fact]
        public void Invite_ReadsBackWhatTheHostWrote()
        {
            RunCategory c = Cat();
            CoopInvite made = CoopInvite.Of(c, RunPreset.CoopGame(c.Name, "Hard", Spawn));
            CoopInvite read = CoopInvite.Parse(made.Write());
            Assert.NotNull(read);
            Assert.Equal(made.Write(), read.Write());
            Assert.True(CoopInvite.ValidTeam(read.Team));
            Assert.Equal(c.Version, read.CategoryVersion);
            Assert.NotEqual(made.Team, CoopInvite.NewTeam());
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        [InlineData("1|coop-any|3|Hard|SPAWN")]
        [InlineData("2|coop-any|3|Hard|SPAWN|" + Team)]
        [InlineData("1|../x|3|Hard|SPAWN|" + Team)]
        [InlineData("1|coop-any|-3|Hard|SPAWN|" + Team)]
        [InlineData("1|coop-any|3|Harder|SPAWN|" + Team)]
        [InlineData("1|coop-any|3|Hard|nowhere|" + Team)]
        [InlineData("1|coop-any|3|Hard|SPAWN|<b>0123456789abc")]
        [InlineData("1|coop-any|3|Hard|SPAWN|" + Team + "|x")]
        public void Invite_AnythingElseIsNoRun(string line)
        {
            Assert.Null(CoopInvite.Parse(line == null ? null : line.Replace("SPAWN", Spawn)));
        }

        [Fact]
        public void Invite_FindsTheCategoryOrSaysWhy()
        {
            CoopInvite i = CoopInvite.Parse("1|coop-any|3|Hard|" + Spawn + "|" + Team);
            string why;
            RunCategory c = Cat();
            Assert.Same(c, i.CategoryIn(new List<RunCategory> { Cat(id: "other"), c }, out why));
            Assert.Null(why);
            Assert.Null(i.CategoryIn(new List<RunCategory>(), out why));
            Assert.Equal(CoopRun.NotInList, why);
            Assert.Null(i.CategoryIn(new List<RunCategory> { Cat("no") }, out why));
            Assert.Equal(CoopRun.NotInList, why);
            c.Refused.Add("a line from a newer version");
            Assert.Null(i.CategoryIn(new List<RunCategory> { c }, out why));
            Assert.Equal(NewGamePick.NeedsUpdate, why);
        }

        [Fact]
        public void EndReady_KeepsTheFirstCompleteFrame()
        {
            var e = new EndReady();
            Assert.False(e.Frame(true, 1, 0, 100f, 10f));
            Assert.True(float.IsNaN(e.At(10f)));
            Assert.True(e.Frame(true, 1, 1, 101f, 11f));
            Assert.False(e.Frame(true, 1, 1, 101.5f, 11.5f));
            Assert.Equal(101f, e.At(12f));
            Assert.True(e.Frame(false, -1, -1, 102f, 12f));   // the cutscene took the view
            Assert.Equal(101f, e.At(12.1f));
            Assert.True(float.IsNaN(e.At(12.5f)));
        }

        [Fact]
        public void EndReady_EscTakesItBack()
        {
            var e = new EndReady();
            e.Frame(true, 1, 1, 101f, 11f);
            Assert.True(e.Frame(true, 1, 0, 101.4f, 11.4f));
            Assert.True(e.Frame(true, 1, 1, 105f, 15f));
            Assert.Equal(105f, e.At(16f));
            e.Reset();
            Assert.True(float.IsNaN(e.At(16f)));
        }

        [Fact]
        public void EndReady_FourPlayers_TheLastOneOrALeaverMakesItComplete()
        {
            var e = new EndReady();
            for (int waiting = 0; waiting < 3; waiting++) Assert.False(e.Frame(true, 3, waiting, 100f + waiting, 10f + waiting));   // 1/4 to 3/4
            Assert.True(float.IsNaN(e.At(12f)));
            Assert.True(e.Frame(true, 3, 3, 103f, 13f));
            Assert.Equal(103f, e.At(13f));

            // 3/4, and the one still out there leaves the game: the game asks for three now.
            e.Reset();
            Assert.False(e.Frame(true, 3, 2, 200f, 20f));
            Assert.True(e.Frame(true, 2, 2, 201f, 21f));
            Assert.Equal(201f, e.At(21f));

            // 3/3, and a fourth joins before the end: not complete until they are there too.
            Assert.True(e.Frame(true, 3, 2, 201.2f, 21.2f));
            Assert.True(e.Frame(true, 3, 3, 230f, 50f));
            Assert.Equal(230f, e.At(50f));
        }

        [Fact]
        public void EndReady_UnreadPlayersAreNeverReady()
        {
            var e = new EndReady();
            Assert.False(e.Frame(true, -1, -1, 5f, 5f));
            Assert.True(float.IsNaN(e.At(5f)));
        }

        [Fact]
        public void Preset_CoopIsItsOwnStart()
        {
            RunPreset coop = RunPreset.CoopGame("x", "Hard", Spawn);
            Assert.True(coop.Coop && coop.IsNewGame);
            Assert.NotEqual(RunPreset.NewGame("x", "Hard", Spawn).Hash, coop.Hash);
            Assert.StartsWith("co-op new game Hard", coop.Describe());
        }

        [Fact]
        public void Report_TeamRoundTrips_AndTheHashIsTheCoopStarts()
        {
            var r = new RunReport { NewGameDifficulty = "Hard", NewGameSpawn = Spawn, Team = Team, TeamPlayers = 2 };
            r.NewGameHash = RunPreset.CoopGame("x", "Hard", Spawn).Hash;
            RunReport back = RunReport.Parse(r.Format());
            Assert.Equal(Team, back.Team);
            Assert.Equal(2, back.TeamPlayers);
            Assert.Equal(RunPreset.CoopMechanism, back.NewGameMechanismUsed());
            back.Team = "";
            Assert.Equal(0, back.NewGameMechanismUsed());   // a co-op start is not a single player one
        }

        [Fact]
        public void Recorder_EndAtOnlyGoesBack()
        {
            var r = new RunRecorder();
            Assert.False(r.EndAt(1f));   // nothing runs
            r.Arm(UnityEngine.Vector3.zero, "spot");
            r.ForceStart(UnityEngine.Vector3.zero);
            for (int i = 0; i < 20; i++) r.Tick(UnityEngine.Vector3.zero, 0f, 0.1f);
            Assert.False(r.EndAt(float.NaN));
            Assert.False(r.EndAt(r.Elapsed + 1f));
            Assert.True(r.EndAt(1f));
            Assert.Equal(1f, r.Elapsed);
        }

        [Fact]
        public void HostWatch_SaysTheHostLeftOnce_UntilTheTitle()
        {
            var w = new HostWatch();
            Assert.False(w.Played(false));   // loading, the plane
            Assert.True(w.Played(true));
            Assert.True(w.Played(false));    // the pause menu
            Assert.Equal(HostWatch.Says.Nothing, w.Look(false, true));
            Assert.Equal(HostWatch.Says.LobbyGone, w.Look(false, false));
            Assert.Equal(HostWatch.Says.Nothing, w.Look(false, false));
            Assert.Equal(HostWatch.Says.HostLeft, w.Look(true, true));   // read again after all
            Assert.Equal(HostWatch.Says.Nothing, w.Look(true, true));
            Assert.Equal(HostWatch.Says.Nothing, w.Look(false, false));   // told already
            w.Reset();
            Assert.False(w.Played(false));
            Assert.Equal(HostWatch.Says.HostLeft, w.Look(true, true));
        }
    }
}
