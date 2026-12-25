namespace ForestOverlay.Data
{
    /// What the runner picked in Settings > DEATHS's "On death" (config
    /// `[Deaths] OnDeath`). The default is the game's own death; the order is
    /// the order of the choices in the tab (the value is the row's index).
    public enum DeathChoice
    {
        GameDeath,
        ReloadSave,
        RestartSpot,
        ReviveAtSpot,
    }

    /// The kind of death, as Game/DeathHooks classifies it (kept pure here).
    public enum DeathCase
    {
        /// Any death after the first: the game shows the dead cam, then the menu.
        Real,
        /// The first death of a game: knocked out, wake up captured in a cave.
        Capture,
        /// A death in the Megan boss fight: the game wakes you up in the room.
        BossWake,
        /// Hard survival: the game deletes the save - nothing to reload.
        PermaDeath,
        /// Never touched.
        Multiplayer,
    }

    /// What a death will do.
    public enum DeathOutcome
    {
        /// Let the game die as usual.
        GameDeath,
        /// Reload the slot's save at once (the game's own load).
        ReloadSave,
        /// "Reload spot on death": health back, then the current spot's
        /// start state restored, Quick or Full load as the spot says. A spot
        /// with no start state reloads the save instead (T-0558).
        RestartSpot,
        /// Health back and a teleport to the current spot (Go). The world is
        /// left as it is, start state or not.
        ReviveAtSpot,
        /// Run mode: the attempt ends and the next starts the way the run
        /// started (a new-game run: the same new game; T-0617, author
        /// 2026-12-10). The death is skipped.
        RestartRun,
    }

    /// Everything a death's decision reads, gathered by the Deaths module.
    public struct DeathSituation
    {
        public DeathCase Kind;

        public bool HasSpot;           // a current spot with a spawn point
        public string SpotName;
        public bool HasStartState;     // the current spot has one
        public bool FullLoad;          // ... restored with a load
        public bool PracticeOn;        // practice mode (the practice file loaded)

        public bool ReloadOnCapture;   // "Also on the first death"
        public bool ReloadInBoss;      // "Also in the boss fight"
        public bool SlotKnown;         // a save slot to reload
        public bool ReloadInPlace;     // "Reload the save: in place (fast)"

        // Run mode (Core/RunMode: the run's category locks / forces).
        public bool ReviveLocked;      // "revive"
        public bool RestartLocked;     // "restart", and the spot is not the run's own
        public bool GoLocked;          // "go"
        public bool RunActive;         // run mode: a reload is the game's own load only
        public bool RunSpotCurrent;    // the current spot is a run spot (its save is in no slot)
        public string RunRestart;      // run mode: the open run's own start ("a new game (Normal, Yacht)"), null when it has none
    }

    /// What decides whether a reload can be done in place, gathered at the
    /// death (Modules/SavestateModule.ReloadSlotInPlace).
    public struct InPlaceCheck
    {
        public bool RunActive;
        public bool AtTitle;
        public bool Busy;              // a savestate action is running
        public bool SlotRead;          // the slot's save data was read
        public string ReadError;       // ... or why not
        public string SaveMode;        // the save entry's name: a difficulty or "Creative"; null or "" unknown
        public string LiveMode;        // the game now, named the same way
        public string LiveBase;        // ... and the difficulty under it (GameSetup.Difficulty)
        public bool FlagsKnown;        // the save's area flags (Data/SlotSaveFlags)
        public bool SaveInEndgame;
        public bool LiveInEndgame;     // LocalPlayer.IsInEndgame now
        public bool EndgameLoaded;     // endgame_streaming is loaded now
    }

    public struct DeathDecision
    {
        public DeathOutcome Outcome;
        /// "<what happens> - <why>", for "Next death: ..." and the log.
        /// Runner words only: what happens, never how it loads (T-0597).
        public string Text;
        /// How it happens (which load), for the log only; null when the
        /// text says it all.
        public string Detail;
    }

    // ------------------------------------------------------------------
    // What a death does (pure; Modules/DeathReloadModule acts on it, the
    // spot outcomes through the practice half, Modules/DeathModule).
    //
    // The runner's choice does just that thing; the default is the game's
    // own death. When the choice cannot apply (no current spot, or run
    // mode locks it) the save reloads instead, and the text says why.
    // Run mode's reload lock and force still decide the reload. Multiplayer
    // is never touched; permadeath never reloads (the save is gone).
    // ------------------------------------------------------------------
    public static class DeathPlan
    {
        /// Reads a stored OnDeath: a choice name in any case, else the game's
        /// own death ("Automatic", dropped 2026-10-15, and garbage included).
        /// `canonical` is what the config should hold; write it back when it
        /// differs from the stored text.
        public static DeathChoice ParseStored(string stored, out string canonical)
        {
            DeathChoice result = DeathChoice.GameDeath;
            string t = stored == null ? "" : stored.Trim();
            foreach (string name in System.Enum.GetNames(typeof(DeathChoice)))
                if (string.Equals(name, t, System.StringComparison.OrdinalIgnoreCase))
                    result = (DeathChoice)System.Enum.Parse(typeof(DeathChoice), name);
            canonical = result.ToString();
            return result;
        }

        public static DeathDecision Decide(DeathChoice choice, DeathSituation s)
        {
            if (s.Kind == DeathCase.Multiplayer)
                return Make(DeathOutcome.GameDeath, "the game's own death", "multiplayer is never changed");

            string instead = null;   // why the choice did not apply
            switch (choice)
            {
                case DeathChoice.RestartSpot:
                    if (!s.HasSpot) instead = "no current spot to restart (Go to or save one in Practice)";
                    else if (s.ReviveLocked || s.RestartLocked) instead = "run mode locks restarting a spot on death";
                    else if (!s.HasStartState) instead = "the current spot has no start state (a savestate)";
                    else return Restart(s, "you chose Reload spot on death");
                    break;

                case DeathChoice.ReviveAtSpot:
                    if (!s.HasSpot) instead = "no current spot to revive at (Go to or save one in Practice)";
                    else if (s.ReviveLocked || s.GoLocked) instead = "run mode locks the practice revive";
                    else return Make(DeathOutcome.ReviveAtSpot,
                                     "revives you at '" + Name(s) + "' (health back, teleport only" +
                                     (s.HasStartState ? ", start state not restored" : "") + ")",
                                     "you chose Revive at the current spot");
                    break;

                case DeathChoice.ReloadSave:
                    return Reload(s, "you chose Reload the save", null);

                case DeathChoice.GameDeath:
                    return Game(s, "you chose The game's own death");
            }

            return Reload(s, null, instead);
        }

        private static DeathDecision Restart(DeathSituation s, string why)
        {
            // Only reached with a start state: a spot without one reloads the save.
            return Make(DeathOutcome.RestartSpot,
                        "restarts '" + Name(s) + "'", why,
                        (s.FullLoad ? "Full" : "Quick") + " load of its start state");
        }

        // Step 2 and 3. `chosen` (the why) when the reload was picked
        // outright; otherwise the reload is the fallback when no spot
        // applies (T-0226: no separate on / off toggle any more). The
        // first-death / boss toggles apply either way. `instead`: why the
        // runner's choice did not apply.
        private static DeathDecision Reload(DeathSituation s, string chosen, string instead)
        {
            string lead = instead != null ? instead + "; " : "";
            if (s.Kind == DeathCase.Capture && !s.ReloadOnCapture)
                return Game(s, lead + "it is this game's first death and 'Also on the first death' is off");
            if (s.Kind == DeathCase.BossWake && !s.ReloadInBoss)
                return Game(s, lead + "you are in the boss fight and 'Also in the boss fight' is off");
            // A run with a start of its own restarts through it, not by
            // reloading a save (author, 2026-12-10, T-0617) - permadeath
            // too: no save is needed, and the skipped death deletes nothing.
            if (s.RunActive && !string.IsNullOrEmpty(s.RunRestart))
                return Make(DeathOutcome.RestartRun, "ends the attempt and starts the next from " + s.RunRestart,
                            lead + (chosen ?? "Reload save on death") + "; a run restarts the way it started");
            if (s.Kind == DeathCase.PermaDeath)
                return Game(s, lead + "permadeath: the game deletes the save, nothing to reload");
            if (!s.SlotKnown)
            {
                // A run from a run spot: its save is in no slot, and
                // reloading it is starting the run again - the run spot's
                // Restart, a new attempt (author, 2026-12-03, T-0552).
                if (s.RunActive && s.RunSpotCurrent && s.HasSpot)
                    return Make(DeathOutcome.RestartSpot, "restarts the run from '" + Name(s) + "' (a new attempt)",
                                lead + (chosen ?? "Reload save on death") + "; a run spot's save is in no slot, so the run starts again");
                return Game(s, lead + "no save slot to reload");
            }

            // No category sets or forbids it (T-0759, author 2026-12-13: a client choice).
            string why = chosen ?? instead ?? "no spot applies";
            if (chosen != null) why = lead + chosen;
            // In place picked: a run says why it does not (T-0726), practice that it marks.
            string what = !s.ReloadInPlace ? "reloads the save"
                        : s.RunActive ? "reloads the save (a run never reloads in place)"
                        : "reloads the save (marks practice)";
            string detail = !s.ReloadInPlace ? "the game's own load"
                          : s.RunActive ? "the game's own load - run mode never reloads in place"
                          : "a Quick load of the slot's save, in place";
            return Make(DeathOutcome.ReloadSave, what, why, detail);
        }

        /// The choice in effect. Without the practice half (the Race
        /// profile, T-0554) a spot choice kept from the Practice profile is
        /// a reload - as it is there with no current spot - and the tab's
        /// "Automatically restart attempt on death" shows it on.
        public static DeathChoice InEffect(DeathChoice stored, bool practiceTools)
        {
            return !practiceTools && stored != DeathChoice.GameDeath ? DeathChoice.ReloadSave : stored;
        }

        /// "Also in the boss fight": the Race profile always reloads there
        /// (author, 2026-12-04: the boss fight is included in Automatically restart attempt on death).
        public static bool ReloadInBoss(bool practiceTools, bool bossCfg)
        {
            return !practiceTools || bossCfg;
        }

        /// Whether a reload on death ends a run mode run's attempt: always
        /// ("you die, run is dead", author 2026-12-04; one behaviour, author
        /// 2026-12-08). Run mode exists in the Race profile only.
        public static bool EndsAttempt() { return true; }

        /// A reload on death, spot or save, ends the Practice profile's
        /// practice run timer's current attempt (author 2026-12-12, T-0558).
        /// A spot's restore and the revive's teleport end it already, by
        /// placing the player at the spot (OnRestartStarting, PlaceAtSpot);
        /// this is the save reload's end, asked when it starts. Only the
        /// practice file's timer (`practiceTools`: the Practice profile) and
        /// never a run mode run (`runActive`: the Race profile's timer times
        /// official runs, which run mode ends itself). `timerRunning`: a
        /// timed attempt is open.
        public static bool SaveReloadEndsPracticeAttempt(bool practiceTools, bool runActive, bool timerRunning)
        {
            return practiceTools && !runActive && timerRunning;
        }

        /// The end reason of an attempt whose game was left for another without the title screen
        /// (T-2550); the site shows it as written. Run mode goes off with it, which stops the clock.
        public const string OtherGameLoaded = "another game loaded";

        /// A load that is not the open attempt's own is under way: its player stands in the other game
        /// some seconds before the load ends, and that place is no step of the attempt's. Not the
        /// attempt's first load, a reload on death or a run start's.
        public static bool OtherGameLoading(bool attemptOpen, bool wasInGame, bool loaded, bool reloadPending, bool runStarting)
        {
            return attemptOpen && wasInGame && !loaded && !reloadPending && !runStarting;
        }

        /// An official attempt that ends by a death, a reset or the title
        /// screen stops the run's clock then ("you die, run is dead"): it
        /// ran on through the next load, and the unfinished run was kept
        /// with the load in its time (T-1561). At the title screen the timer
        /// has usually stopped already (it left the level). A finish, the runner's abort
        /// and the game closing stop it themselves.
        public static bool AttemptEndStopsClock(string reason)
        {
            return reason == "death" || reason == "reset" || reason == "title screen";
        }

        /// Run mode, each tick: end the open attempt now - a reset's reload
        /// is under way (Modules/RunModeModule).
        public static bool EndAttemptAtDeath(bool reloadPending, bool endsAttempt, bool attemptOpen)
        {
            return reloadPending && endsAttempt && attemptOpen;
        }

        /// Run mode, when the reload's game has loaded: the same attempt goes
        /// on; false = the load is a new game (a game loaded another way is not this run's).
        public static bool AttemptGoesOn(bool runActive, bool endsAttempt)
        {
            return runActive && !endsAttempt;
        }

        /// GameSetup.Slot as an int: 0 is "none" (a run spot's or a
        /// capture's load sets it, Game/TitleLoad), never a slot to reload
        /// (T-0552: slot 0 healed in game, or loaded Slot 1 via the title).
        public static bool IsSlot(int slot) { return slot > 0; }

        /// QuickLoadSkipMenu decides in a run too (T-0531, author 2026-12-02;
        /// T-0463's menu-only rule lifted once T-0464 and the T-0531 samples
        /// proved the in-game path equal; the title-only rain bonus is reset
        /// before the load). The runActive argument is kept for the callers.
        public static bool SkipMenu(bool runActive, bool skipMenuCfg)
        {
            return skipMenuCfg;
        }

        /// Whether the reload starts from in game (death skipped). In a run
        /// only Skip the title screen does: a run never reloads in place.
        public static bool StartsInGame(bool runActive, bool skipMenuCfg, bool inPlaceCfg)
        {
            return runActive ? skipMenuCfg : (skipMenuCfg || inPlaceCfg);
        }

        /// Null when a reload can be done in place (the slot's save restored
        /// like a savestate's Quick load), else why the game's own load is
        /// used instead. Run mode: the game's own load only (docs/run-mode.md:
        /// Reload save on death stays in a run as "the game's own load of
        /// the same save"). The endgame: an in-place restore loads no scenes
        /// and does not send the game's enter / exit events, so the save and
        /// the player must be on the same side of the vault door, with the
        /// lab loaded when inside (bridge 2026-10-04: in place from the
        /// surface put the player in the lab with endgame_streaming
        /// unloaded and IsInEndgame false).
        public static string InPlaceRefusal(InPlaceCheck c)
        {
            if (c.RunActive) return "run mode: a run reloads only with the game's own load";
            if (c.AtTitle) return "no game loaded";
            if (c.Busy) return "a savestate action is still running";
            if (!c.SlotRead) return string.IsNullOrEmpty(c.ReadError) ? "the slot's save could not be read" : c.ReadError;
            string mode = InPlaceModeMismatch(c);
            if (mode != null) return mode;
            if (!c.FlagsKnown) return "the save's area (endgame / cave) could not be read";
            if (c.SaveInEndgame && !c.LiveInEndgame) return "the save is in the endgame and you are not - the load brings the lab back";
            if (!c.SaveInEndgame && c.LiveInEndgame) return "you are in the endgame and the save is not - the load leaves it the game's way";
            if (c.SaveInEndgame && !c.EndgameLoaded) return "the save is in the endgame and the lab is not loaded";
            return null;
        }

        // The mode and the difficulty are set up as a game loads, not by a
        // restore in place (SavestateFile.ModeMismatch): after a Full load
        // of a spot captured in another difficulty, the slot's save would
        // go on under the spot's. What the save loads at is the game's own
        // rule (RunPreset.LoadDifficulty).
        private static string InPlaceModeMismatch(InPlaceCheck c)
        {
            if (string.IsNullOrEmpty(c.SaveMode) || string.IsNullOrEmpty(c.LiveMode)) return null;
            bool creative;
            string want = RunPreset.LoadDifficulty(c.SaveMode, out creative);
            if (creative == (c.LiveMode == "Creative") && (string.IsNullOrEmpty(c.LiveBase) || c.LiveBase == want)) return null;
            return "the save is " + (creative ? "Creative" : want) + ", this game is " +
                   (c.LiveMode == "Creative" && creative ? "Creative with " + c.LiveBase + " underneath" : c.LiveMode) + " - the load sets it";
        }

        private static DeathDecision Game(DeathSituation s, string why)
        {
            string what;
            switch (s.Kind)
            {
                case DeathCase.Capture: what = "the game's own death: you are captured (first death)"; break;
                case DeathCase.BossWake: what = "the game's own death: you wake up in the boss room"; break;
                case DeathCase.PermaDeath: what = "the game's own death (permadeath)"; break;
                default: what = "the game's own death (dead cam, then the menu)"; break;
            }
            return Make(DeathOutcome.GameDeath, what, why);
        }

        private static string Name(DeathSituation s)
        {
            return string.IsNullOrEmpty(s.SpotName) ? "?" : s.SpotName;
        }

        private static DeathDecision Make(DeathOutcome outcome, string what, string why)
        {
            return Make(outcome, what, why, null);
        }

        private static DeathDecision Make(DeathOutcome outcome, string what, string why, string detail)
        {
            DeathDecision d;
            d.Outcome = outcome;
            d.Text = what + " - " + why;
            d.Detail = detail;
            return d;
        }

        /// The log's form: the runner text plus how it loads (T-0597).
        public static string LogText(DeathDecision d)
        {
            return d.Detail == null ? d.Text : d.Text + " [" + d.Detail + "]";
        }
    }

    // ------------------------------------------------------------------
    // A notice that has to be read after a load (I-0166: a death reload
    // asked in place that used a load says why). Held while the load runs
    // and given out once when the player is back. Pure: the caller says
    // whether the game is loading or at the title.
    // ------------------------------------------------------------------
    public sealed class AfterLoadNotice
    {
        /// No load seen for this long: the words go out anyway.
        public const float NoLoadSeconds = 10f;

        private string _why;
        private float _askedAt;
        private bool _sawLoad;

        public bool Waiting { get { return _why != null; } }

        public void Set(string why, float now)
        {
            _why = why;
            _askedAt = now;
            _sawLoad = false;
        }

        public void Drop() { _why = null; }

        /// The words, once, when they are due; else null. `away`: loading or at the title.
        public string Due(bool away, float now)
        {
            if (_why == null) return null;
            if (away) { _sawLoad = true; return null; }
            if (!_sawLoad && now - _askedAt < NoLoadSeconds) return null;
            string why = _why;
            _why = null;
            return why;
        }
    }
}
