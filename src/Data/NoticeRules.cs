using System;

namespace ForestOverlay.Data
{
    /// What a notice says about what it reports (T-0761; docs/ui-pass.md 6.2):
    /// the left edge's colour. Happened = no edge, NotDone = red (its words
    /// say NOT), Waits = yellow (something waits for the runner).
    public enum NoticeKind { Happened, NotDone, Waits }

    /// The on-screen notices' rules, pure (tested): how long each stays and
    /// the short grey part of a run start that did not happen.
    public static class NoticeRules
    {
        /// decisions.md *A notice stays long enough to read* (author,
        /// 2026-12-14): 6 / 9 / 14 s by kind, plus 1 s for every four words
        /// of grey text. The pass's numbers: tune them in game.
        public const float HappenedSeconds = 6f, NotDoneSeconds = 9f, WaitsSeconds = 14f;
        public const float WordsPerExtraSecond = 4f;
        /// A notice a key repeats (Compare to) stays this long from the last press.
        public const float RepeatSeconds = 4f;
        /// At most this many show at once, newest lowest.
        public const int MaxShown = 3;
        /// The fade in at the start and out at the end, seconds.
        public const float FadeIn = 0.2f, FadeOut = 0.6f;

        /// A teammate of an official co-op run whose host left (T-2834).
        public const string HostLeft = "HOST LEFT", HostLeftDo = "exit to the main menu to join the next run";

        public static float BaseSeconds(NoticeKind kind)
        {
            return kind == NoticeKind.Waits ? WaitsSeconds : kind == NoticeKind.NotDone ? NotDoneSeconds : HappenedSeconds;
        }

        /// How long a notice of this kind with this grey text stays.
        public static float Seconds(NoticeKind kind, string why)
        {
            return BaseSeconds(kind) + Words(why) / WordsPerExtraSecond;
        }

        /// Words in the text: runs of letters or digits.
        public static int Words(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int n = 0;
            bool inWord = false;
            for (int i = 0; i < text.Length; i++)
            {
                bool w = char.IsLetterOrDigit(text[i]);
                if (w && !inWord) n++;
                inWord = w;
            }
            return n;
        }

        /// The grey part's width: its text's own, cut to the room there is, but never squeezed under `least` (it wraps then).
        public static float WhyWidth(float natural, float room, float least)
        {
            return Math.Min(natural, Math.Max(room, least));
        }

        /// 0..1: the notice's opacity `t` seconds after it showed, of `d` seconds.
        public static float Alpha(float t, float d)
        {
            if (t < 0f || t >= d) return 0f;
            float a = FadeIn > 0f ? Math.Min(1f, t / FadeIn) : 1f;
            float b = FadeOut > 0f ? Math.Min(1f, (d - t) / FadeOut) : 1f;
            return Math.Min(a, b);
        }

        /// The free timer's split as a notice's grey part (I-0147): number, time, and the
        /// segment after split 1.
        public static string FreeSplitLine(int number, string time, string segment)
        {
            string line = number + "  " + time;
            return string.IsNullOrEmpty(segment) ? line : line + "  (+" + segment + ")";
        }

        /// A sentence made a notice's grey part: no full stop at the end, a
        /// lower-case first letter (unless the first word is a name in
        /// capitals, "HTTP 404", or a single capital, "I").
        public static string Grey(string sentence)
        {
            if (string.IsNullOrEmpty(sentence)) return "";
            string s = sentence.Trim();
            while (s.EndsWith(".")) s = s.Substring(0, s.Length - 1).TrimEnd();
            if (s.Length > 1 && char.IsUpper(s[0]) && char.IsLower(s[1]))
                s = char.ToLowerInvariant(s[0]) + s.Substring(1);
            return s;
        }

        // Why a replay ends by itself: the log's words, shared with PracticeRunModule so that a
        // reworded one can't lose its notice.
        public const string EndCameraChanged = "the camera changed (a load)";
        public const string EndRunStarted = "a run started";
        public const string EndNoPlayer = "no player / segment";
        public const string EndNoComparison = "no comparison run";
        public const string EndNoRecording = "no recording";
        public const string EndRestoring = "a state is restored";
        public const string EndRestored = "a state was restored";

        /// REPLAY ENDED's grey part for the reason a replay went off (the log's words), or null
        /// when the runner asked for it (Esc, the key, a restart, a setting): that needs no notice.
        public static string ReplayEndedWhy(string why)
        {
            switch (why)
            {
                case EndCameraChanged: return "the game loaded something";
                case EndRunStarted: return "a run started";
                case EndNoPlayer: return "the player or the spot is gone";
                case EndNoComparison: return "the comparison run is gone";
                case EndNoRecording: return "the recording is gone";
                case EndRestoring:
                case EndRestored: return "a state was loaded";
                default: return null;
            }
        }

        // ------------------------------------------------------------------
        // RUN NOT STARTED: every cause keeps what to do (forest-ux, T-0712).
        // ------------------------------------------------------------------

        public const string RunNotStarted = "RUN NOT STARTED";
        /// A finished run whose file could not be written (a full disk): its time is gone when the game closes.
        public const string RunNotSaved = "RUN NOT SAVED";
        public const string RunNotSavedWhy = "its file could not be written, check the disk space";
        public const string HostStartsNext = "the host starts the next run";
        public const string AnotherStart = "another start is running";
        /// F7 with no spot picked (T-0822).
        public const string NotRestarted = "NOT RESTARTED";
        public const string NoclipNotStarted = "NOCLIP NOT STARTED";   // with what has the player: "on a rope" (T-0451)
        public const string NoclipStillOn = "NOCLIP STILL ON";
        public const string SaveRunning = "a save is running";
        public const string LoadGameFirst = "load a game first";
        public const string SpotNotSaved = "SPOT NOT SAVED";
        /// Saving a place or a state while a cave door moves the player (T-2330).
        public const string InADoor = "a cave door is moving you, try again after it";
        public const string LoadRunning = "a load or a restore is running";
        public const string PickSpotFirst = "pick a spot first";   // the notice's grey line
        public const string PickSpotStatus = "Pick a spot first.";   // the status line: the same sentence (T-0829)
        /// F7 with no spot: the notice shows unless the Practice tab itself is on screen (its status line says it there).
        /// The status line shows only on the Practice tab's LOCAL page (ONLINE draws none, T-0829 checker).
        public static bool PickSpotNoticeShows(bool practiceTabOnScreen, bool onlinePage) { return !practiceTabOnScreen || onlinePage; }
        public const string RestartTheGame = "restart the game";
        /// A practice spot's start state file did not read (the parser's why goes to the log, T-2552).
        public const string SpotStateUnread = "the spot's start state file did not read";
        public const string PracticeLoaded = "the practice file is loaded";
        public const string PickCategory = "pick a category";
        public const string NoCategoriesOffline = "no categories yet, no connection";
        public const string NoCategories = "no categories yet";
        public const string UpdateFirst = "update the tool first";
        /// A category with no new game and no run spot: nothing here starts it.
        public const string NoNewGameStart = "this category has no start yet, pick another";

        /// The practice file has no Runs tab to pick a category, spawn or difficulty on, and a
        /// full run has no SAVE HERE: what a runner can do there.
        public const string PracticeStartUnusable = "this full run has no start set, pick another spot";

        /// Where a run start's notice sends the runner, if a key goes there.
        public enum Go { None, Runs, Updates }

        /// The grey part for a cause a start gave (NewGamePick's reasons, the
        /// spot read's, the game's own load error), and the tab a key opens.
        /// A known cause gets its short form; the game's own text stays, cut
        /// to a notice's grey part.
        public static string RunNotStartedWhy(string cause, out Go go)
        {
            go = Go.None;
            string c = (cause ?? "").Trim();
            if (c.Length == 0) return "";
            if (c == NewGamePick.NeedsUpdate) { go = Go.Updates; return UpdateFirst; }
            if (c == NewGamePick.NoNewGame) { go = Go.Runs; return NoNewGameStart; }
            if (c == NewGamePick.PickSpawnFirst) { go = Go.Runs; return "pick a spawn first"; }
            if (c == NewGamePick.PickDifficultyFirst) { go = Go.Runs; return "pick a difficulty first"; }
            if (c == "no category") { go = Go.Runs; return PickCategory; }
            if (c == SpotStart.NoRunSpot || c == SpotStart.NoSave) { go = Go.Runs; return c; }   // another category is picked there (T-2552)
            if (c.StartsWith("This category is played in Creative", StringComparison.Ordinal))
                return "no start can match its Creative difficulty, tell the moderators";
            return Grey(LoadWhy(c));
        }

        /// A run start's load error (Game/RunStartLoad, Game/TitleLoad) in runner words: no "(see the log)",
        /// no exception's message, and what to do (T-2552). The log line has the error whole.
        public static string LoadWhy(string error)
        {
            string c = (error ?? "").Trim();
            if (c.IndexOf("(see the log)", StringComparison.Ordinal) >= 0 || c.EndsWith("were not found", StringComparison.Ordinal))
                return "loading does not work after a game update, update the tool or tell the author";   // a game update moved it (TitleLoad)
            if (c.StartsWith("the title screen refused", StringComparison.Ordinal)) return "the title screen refused the load, try again";
            if (c.IndexOf("did not finish within", StringComparison.Ordinal) >= 0 && c.IndexOf("try again", StringComparison.Ordinal) < 0)
                return c + ", try again";
            return c;
        }

        /// Why the free timer stopped or did not start.
        public const string RunIsTimed = "a run is timed";

        /// Why the restart-from-checkpoint key did nothing: no timed spot,
        /// or a timed one with no checkpoint state captured yet.
        public static string CheckpointWhy(bool inTimedSpot)
        {
            return inTimedSpot ? "no checkpoint state yet, tick Checkpoint states in EDIT" : "go to a timed spot first";
        }

        /// A checkpoint restart that did not go: which one and why, the same words whether the
        /// state could not be read or could not be restored (I-0239).
        public static string CheckpointFailed(int index, string why)
        {
            return "Checkpoint " + (index + 1) + ": " + why + ".";
        }

        /// The run spot's read found no save: why, short, and what to do
        /// (no address: set it, the key goes to Settings; the site down: try again; the site answered
        /// that it has no such spot, 404: no use trying again, tester 2026-12-25; the moderators picked it, so they are told, T-0543).
        public static string NoSpotSave(bool noSiteAddress, bool siteFailed, bool notOnSite = false)
        {
            if (noSiteAddress) return "no saved copy, set the site address";
            if (notOnSite) return "the site does not have this run spot, tell the moderators";
            if (siteFailed) return "the site did not answer, try again";
            return "";
        }
    }
}
