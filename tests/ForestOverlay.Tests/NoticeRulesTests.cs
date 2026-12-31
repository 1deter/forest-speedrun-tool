using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The on-screen notices (T-0761): how long each stays, the stack of three, the run start causes.
    public class NoticeRulesTests
    {
        [Theory]
        [InlineData("the camera changed (a load)", "the game loaded something")]
        [InlineData("a run started", "a run started")]
        [InlineData("no player / segment", "the player or the spot is gone")]
        [InlineData("no comparison run", "the comparison run is gone")]
        [InlineData("no recording", "the recording is gone")]
        [InlineData(NoticeRules.EndRestoring, "a state was loaded")]
        [InlineData(NoticeRules.EndRestored, "a state was loaded")]
        [InlineData("Esc", null)]
        [InlineData("turned off", null)]
        [InlineData("another run picked", null)]
        [InlineData("a restart", null)]
        public void AReplayEndSaysWhyOnlyWhenNotAskedFor(string why, string grey)
        {
            Assert.Equal(grey, NoticeRules.ReplayEndedWhy(why));
        }

        [Theory]
        [InlineData(119f, 900f, 119f)]    // "personal best": no wider than its words (T-2206)
        [InlineData(400f, 900f, 400f)]
        [InlineData(2000f, 900f, 900f)]   // a long text wraps in the room
        [InlineData(2000f, 40f, 160f)]    // hardly any room: still a column to read
        [InlineData(119f, 40f, 119f)]
        public void TheGreyPartIsAsWideAsItsWords(float natural, float room, float want)
        {
            Assert.Equal(want, NoticeRules.WhyWidth(natural, room, 160f));
        }

        [Fact]
        public void EachKindHasItsBaseAndFourWordsAddASecond()
        {
            Assert.Equal(6f, NoticeRules.Seconds(NoticeKind.Happened, ""));
            Assert.Equal(9f, NoticeRules.Seconds(NoticeKind.NotDone, null));
            Assert.Equal(14f, NoticeRules.Seconds(NoticeKind.Waits, ""));
            Assert.Equal(7f, NoticeRules.Seconds(NoticeKind.Happened, "back at the title"));   // 4 words
            Assert.Equal(10.5f, NoticeRules.Seconds(NoticeKind.NotDone, "no categories yet, no connection, again"));   // 6 words
        }

        [Fact]
        public void F7WithNoSpotSaysWhatDidNotHappenAndWhy()
        {
            Assert.Equal("NOT RESTARTED", NoticeRules.NotRestarted);
            Assert.Equal("pick a spot first", NoticeRules.PickSpotFirst);
            Assert.Equal("Pick a spot first.", NoticeRules.PickSpotStatus);
            Assert.True(NoticeRules.PickSpotNoticeShows(false, false));    // window closed, or open on another tab
            Assert.False(NoticeRules.PickSpotNoticeShows(true, false));    // Practice > LOCAL shows the status line
            Assert.True(NoticeRules.PickSpotNoticeShows(true, true));      // Practice > ONLINE draws no status line
            Assert.Equal(NoticeRules.PickSpotFirst, NoticeRules.Grey(NoticeRules.PickSpotFirst));   // already the grey form
        }

        [Fact]
        public void WordsAreRunsOfLettersOrDigits()
        {
            Assert.Equal(0, NoticeRules.Words(""));
            Assert.Equal(0, NoticeRules.Words(" , - "));
            Assert.Equal(4, NoticeRules.Words("v0.24 is out"));   // v0 and 24 count apart
            Assert.Equal(5, NoticeRules.Words("the site did not answer"));
        }

        [Fact]
        public void ARestartGivesEachNoticeItsWholeTimeAgain()
        {
            NoticeStack s = new NoticeStack();
            s.Add("new look", 2f, 10f, false);
            s.Add("other version", 3f, 12f, false);
            s.Add("hold", 3f, 0f, true);
            s.Restart(40f);   // the title screen came up 37 s later (T-1053)
            s.Expire(49.9f);
            Assert.Equal(3, s.Count);
            s.Expire(50.1f);
            Assert.False(s.Has("new look"));
            s.Expire(52.1f);
            Assert.False(s.Has("other version"));
            Assert.True(s.Has("hold"));
        }

        [Fact]
        public void AlphaFadesInAndOut()
        {
            Assert.Equal(0f, NoticeRules.Alpha(-1f, 6f));
            Assert.Equal(0.5f, NoticeRules.Alpha(0.1f, 6f), 3);
            Assert.Equal(1f, NoticeRules.Alpha(3f, 6f));
            Assert.Equal(0.5f, NoticeRules.Alpha(5.7f, 6f), 3);
            Assert.Equal(0f, NoticeRules.Alpha(6f, 6f));
        }

        [Fact]
        public void GreyDropsTheFullStopAndLowersTheFirstLetter()
        {
            Assert.Equal("pick a spawn first", NoticeRules.Grey("Pick a spawn first."));
            Assert.Equal("HTTP 404", NoticeRules.Grey("HTTP 404."));
            Assert.Equal("", NoticeRules.Grey(null));
            Assert.Equal("personal best", NoticeRules.Grey("Personal best"));
        }

        // T-2552: a load's error reaches RUN NOT STARTED without "(see the log)" or an exception's message
        [Fact]
        public void ALoadErrorReadsInRunnerWords()
        {
            NoticeRules.Go go;
            Assert.Equal("loading does not work after a game update, update the tool or tell the author", NoticeRules.RunNotStartedWhy("the title-screen load is not available (see the log)", out go));
            Assert.Equal("loading does not work after a game update, update the tool or tell the author", NoticeRules.RunNotStartedWhy("the title screen's load buttons were not found", out go));
            Assert.Equal(NoticeRules.Go.Runs, NoticeRules.RunNotStartedWhy(SpotStart.NoSave, out go) == SpotStart.NoSave ? go : NoticeRules.Go.None);
            Assert.Equal("leave the lobby first", NoticeRules.RunNotStartedWhy(CoopRun.InALobby, out go));
            Assert.Equal("the title screen refused the load, try again", NoticeRules.RunNotStartedWhy("the title screen refused: Object reference not set", out go));
            Assert.Equal("the load did not finish within 60 s, try again", NoticeRules.RunNotStartedWhy("the load did not finish within 60 s", out go));
            Assert.Equal("the game could not load this save, try again or tell the author",
                         NoticeRules.RunNotStartedWhy("the game could not load this save, try again or tell the author", out go));
        }

        [Fact]
        public void EveryRunStartCauseKeepsWhatToDo()
        {
            NoticeRules.Go go;
            Assert.Equal("update the tool first", NoticeRules.RunNotStartedWhy(NewGamePick.NeedsUpdate, out go));
            Assert.Equal(NoticeRules.Go.Updates, go);
            Assert.Equal("pick a difficulty first", NoticeRules.RunNotStartedWhy(NewGamePick.PickDifficultyFirst, out go));
            Assert.Equal(NoticeRules.Go.Runs, go);
            Assert.Equal("pick a spawn first", NoticeRules.RunNotStartedWhy(NewGamePick.PickSpawnFirst, out go));
            Assert.Equal(NoticeRules.Go.Runs, go);
            Assert.Equal(NoticeRules.PickCategory, NoticeRules.RunNotStartedWhy("no category", out go));
            Assert.Equal(NoticeRules.Go.Runs, go);
            Assert.Equal(NoticeRules.NoNewGameStart, NoticeRules.RunNotStartedWhy(NewGamePick.NoNewGame, out go));
            Assert.Equal(NoticeRules.Go.Runs, go);
            Assert.Contains("tell the moderators", NoticeRules.RunNotStartedWhy("This category is played in Creative on Hard, which no start can match. Tell the moderators.", out go));
            // The game's own text stays, as a grey part.
            Assert.Equal("the game could not load this save, try again or tell the author",
                         NoticeRules.RunNotStartedWhy("the game could not load this save, try again or tell the author", out go));
            Assert.Equal(NoticeRules.Go.None, go);
            Assert.Equal("no saved copy, set the site address", NoticeRules.NoSpotSave(true, false));
            Assert.Equal("the site did not answer, try again", NoticeRules.NoSpotSave(false, true));
            Assert.Equal("the site does not have this run spot, tell the moderators", NoticeRules.NoSpotSave(false, true, true));   // a 404 (tester 2026-12-25)
        }

        private static NoticeStack.Entry Add(NoticeStack s, string key, NoticeKind kind, float now, float seconds = 6f, bool pinned = false)
        {
            NoticeStack.Entry e = s.Add(key, now, seconds, pinned);
            if (e != null) { e.Kind = kind; e.What = key; }
            return e;
        }

        [Fact]
        public void NewestIsLowestAndTheSameNoticeReplacesItself()
        {
            NoticeStack s = new NoticeStack();
            Add(s, "a", NoticeKind.Happened, 0f);
            Add(s, "b", NoticeKind.Waits, 1f);
            Assert.Equal(2, s.Count);
            Assert.Equal("a", s[0].Key);
            Assert.Equal("b", s[1].Key);
            NoticeStack.Entry again = Add(s, "a", NoticeKind.Happened, 2f);
            Assert.Equal(2, s.Count);
            Assert.Same(s[0], again);   // in its place, with a new clock
            Assert.Equal(8f, s[0].Until);
        }

        [Fact]
        public void AFourthSendsAPlainOneAwayFirst()
        {
            NoticeStack s = new NoticeStack();
            Add(s, "wait", NoticeKind.Waits, 0f, 14f);
            Add(s, "not", NoticeKind.NotDone, 1f, 9f);
            Add(s, "plain", NoticeKind.Happened, 2f);
            Add(s, "new", NoticeKind.NotDone, 3f, 9f);
            Assert.Equal(3, s.Count);
            Assert.False(s.Has("plain"));
            Assert.Equal("wait", s[0].Key);
            Assert.Equal("new", s[2].Key);
            // With no plain one, the oldest goes.
            Add(s, "newer", NoticeKind.Waits, 4f, 14f);
            Assert.False(s.Has("wait"));
            Assert.Equal("newer", s[2].Key);
        }

        [Fact]
        public void APinnedLineKeepsItsSlotUntilTakenDown()
        {
            NoticeStack s = new NoticeStack();
            Add(s, "hold", NoticeKind.Happened, 0f, 0f, true);
            Add(s, "b", NoticeKind.Happened, 1f);
            Add(s, "c", NoticeKind.Happened, 2f);
            Add(s, "d", NoticeKind.Happened, 3f);
            Assert.True(s.Has("hold"));
            Assert.False(s.Has("b"));
            s.Expire(1000f);
            Assert.Equal(1, s.Count);
            Assert.True(s.Remove("hold"));
            Assert.Equal(0, s.Count);
            Assert.False(s.Remove("hold"));
        }

        [Fact]
        public void ExpiredLinesLeaveAndEntriesAreReused()
        {
            NoticeStack s = new NoticeStack();
            for (int i = 0; i < 50; i++) Add(s, "n" + i, NoticeKind.Happened, i, 1.5f);
            s.Expire(100f);
            Assert.Equal(0, s.Count);
            NoticeStack.Entry e = Add(s, "x", NoticeKind.NotDone, 200f);
            Assert.Equal("", e.Go);
            Assert.False(e.Sentence);
        }

        [Fact]
        public void TheWindowKeyGoesToTheNewestNoticeWithATab()
        {
            NoticeStack s = new NoticeStack();
            Add(s, "upd", NoticeKind.Waits, 0f, 14f).Go = "update";
            Add(s, "rep", NoticeKind.Waits, 1f, 14f).Go = "runstab";
            Add(s, "plain", NoticeKind.Happened, 2f);
            Assert.Equal("runstab", s.GoTab(3f));
            s.Remove("rep");
            Assert.Equal("update", s.GoTab(3f));
            Assert.Equal("", s.GoTab(20f));
        }

        [Fact]
        public void ACheckpointRestartSaysWhatToDoInTheGreyForm()
        {
            Assert.Equal("go to a timed spot first", NoticeRules.CheckpointWhy(false));
            string why = NoticeRules.CheckpointWhy(true);
            Assert.Equal(NoticeRules.Grey(why), why);
            Assert.Equal("checkpoint 2: no file", NoticeRules.Grey(NoticeRules.CheckpointFailed(1, "no file")));
        }

        [Fact]
        public void AnErrorMessageBecomesTheGreyPart()
        {
            Assert.Equal("paint could not be written", NoticeRules.Grey("Paint could not be written."));
            Assert.Equal("checkpoint 2 not restored: no file", NoticeRules.Grey("Checkpoint 2 not restored: no file."));
        }
    }
}
