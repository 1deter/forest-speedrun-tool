using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // A new-game run start in the run file (T-0539; author 2026-12-09).
    //
    // A category with `start = newgame` is started from the Runs tab (the
    // Start button or F7): the difficulty (a pick only when the category
    // allows more than one) and the plane spawn of the 12 (no default,
    // remembered per category) go to Ctx.RunStart as RunPreset.NewGame (the
    // game's own New Game, Game/NewGameStart). Once in game the attempt
    // opens: the run clock is armed at control - a timed run of the
    // category's own, built from the category's two fields (T-0536): its
    // `clock` starts it (the first input - looking around leaves it armed,
    // a key held when control arrives starts it at control - or control
    // itself) and its `end` event finishes it (the end button by default);
    // the manual split key never starts or finishes it - and the report and
    // the chain header name the category, difficulty, spawn and start hash.
    // F7 during an attempt is a reset;
    // a death ends the attempt and F7 starts the next - or, with
    // 'Automatically restart attempt on death' (T-0617), the death is
    // skipped and the same new game starts at once; a changed pick
    // applies at the next start. Only the run file: with the practice file
    // loaded OfficialRunsAllowed is false and nothing starts.
    // ------------------------------------------------------------------
    public sealed partial class RunModeModule
    {
        private ConfigEntry<string> _ngPicksCfg;
        private ConfigEntry<string> _lastPlayedCfg;   // the category Play started last (T-0594: the list's LAST PLAYED tag)
        private RunPreset _newGame;            // the start being loaded / the open attempt's
        private RunCategory _ngCat;            // ... and the category it runs under
        private bool _newGameMode;             // run mode was started by a new-game start (until it ends)
        private int _ngDeathsSeen;               // DeathHooks.Deaths at the attempt's start

        // The picks as the Runs tab shows them: rebuilt when the category or a pick changes.
        private RunCategory _ngShown;
        private bool _ngDirty = true;
        private string _ngDifficulty = "", _ngSpawn = "";
        private string[] _ngDiffs = new string[0];
        private GUIContent[] _ngDiffText = new GUIContent[0];
        private readonly GUIContent _ngReason = new GUIContent("");
        private static readonly int[] SpawnOrder = PlaneSites.ByName();
        private static readonly GUIContent[] SpawnText = BuildSpawnText();
        private static readonly GUIContent StartNewText = new GUIContent("Start new game");
        private static readonly GUIContent ResetNewText = new GUIContent("Reset (new game)");
        private static readonly GUIContent StartNewTip = new GUIContent(
            "Starts the game's own new game at this difficulty and spawn; the run clock starts on the first move. The Start key (F7 by default) does the same, and during an attempt it resets.");

        private static GUIContent[] BuildSpawnText()
        {
            GUIContent[] t = new GUIContent[PlaneSites.All.Length];
            for (int i = 0; i < t.Length; i++) t[i] = new GUIContent(NewGamePick.SpawnLabel(SpawnOrder[i]));
            return t;
        }

        private static string DifficultyName(string d) { return d == "HardSurvival" ? "Hard Survival" : d; }

        private void InitNewGame(ModuleContext ctx)
        {
            _ngPicksCfg = ctx.Config.Bind("RunMode", "NewGamePicks", "",
                "The new-game start picks per category: id=Difficulty planecrashPosN, separated by ;.");
            _lastPlayedCfg = ctx.Config.Bind("RunMode", "LastPlayed", "",
                "The category id Play started last (the Runs tab marks it LAST PLAYED).");
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            // Only with the run file alone: the practice file's F7 (Go to the
            // spot) owns the key when it is loaded, and no official run starts
            // then anyway (PracticePack.Load runs before InitialiseAll).
            if (!OfficialRunsAllowed) return;
            // Held past the threshold into the run (T-0516, author 2026-12-12).
            map.AddHeld("run.startNewGame", KeyCode.F7, "Start / reset a new-game run (the Runs tab's category)", StartNewGameKey, NewGameKeyAttemptMs, false);
        }

        /// The run's clock for F7's hold (T-0516): -1 (a tap) when F7 would
        /// do nothing, so no ring fills for a key that does not act.
        private long NewGameKeyAttemptMs()
        {
            if (!OfficialRunsAllowed) return -1;
            RunCategory cat = Picked;
            if (cat == null || (!cat.StartsAsNewGame && !SpotStart.HasRunSpot(cat))) return -1;
            return TimerMs();
        }

        private void StartNewGameKey()
        {
            if (!OfficialRunsAllowed) return;   // the practice file's own F7 acts then
            if (RefuseJoined("F7")) return;
            RunCategory cat = Picked;
            if (SpotStart.HasRunSpot(cat)) { StartSpotCategory("F7"); return; }   // T-0638
            // A key that does nothing says why (T-0761, the notices mock).
            if (cat == null)
            {
                Ctx.Log.LogInfo("Run mode: new game start (F7) refused - no category picked.");
                if (_categories.Count == 0) Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, _fetchFailed ? NoticeRules.NoCategoriesOffline : NoticeRules.NoCategories);
                else NotStarted("no category");
                return;
            }
            if (!cat.StartsAsNewGame)
            {
                Ctx.Log.LogInfo("Run mode: new game start (F7) refused - " + NewGamePick.NoNewGame);
                NotStarted(NewGamePick.NoNewGame);
                return;
            }
            StartNewGame("F7");
        }

        private void RefreshNewGamePick()
        {
            RunCategory cat = Picked;
            if (!_ngDirty && ReferenceEquals(cat, _ngShown)) return;
            _ngDirty = false;
            _ngShown = cat;
            if (cat == null || !cat.StartsAsNewGame) { _ngDiffs = new string[0]; _ngDiffText = new GUIContent[0]; _ngReason.text = ""; return; }
            NewGamePick.Get(_ngPicksCfg.Value, cat, out _ngDifficulty, out _ngSpawn);
            _ngDifficulty = RunsBoard.StripDifficulty(cat, _ngDifficulty);   // Hard Survival counts as Hard
            _ngDiffs = cat.NewGameDifficulties();
            _ngDiffText = new GUIContent[_ngDiffs.Length];
            for (int i = 0; i < _ngDiffs.Length; i++) _ngDiffText[i] = new GUIContent(DifficultyName(_ngDiffs[i]));
            _ngReason.text = NewGamePick.BlockedReason(cat, _ngDifficulty, _ngSpawn) ?? "";
        }

        private void SetPick(RunCategory cat, string difficulty, string spawn)
        {
            _ngPicksCfg.Value = NewGamePick.Set(_ngPicksCfg.Value, cat.Id, difficulty, spawn);
            _ngDirty = true;
            Ctx.Log.LogInfo("Run mode: new game pick - " + cat.Name + ", " + difficulty + ", " +
                            (spawn.Length > 0 ? NewGamePick.SpawnLabel(Array.FindIndex(PlaneSites.All, delegate(PlaneSites.Site s) { return s.Marker == spawn; })) + " (" + spawn + ")" : "no spawn") + ".");
        }

        // ------------------------------------------------------------------
        // The Runs tab's strip (T-0545 slice 2): what the tab reads and drives.
        // ------------------------------------------------------------------

        /// The picked category starts as a new game (it has a difficulty and a spawn to pick).
        public bool StripNewGame { get { return Picked != null && Picked.StartsAsNewGame; } }

        /// The difficulties the dropdown offers for the picked category (no
        /// Hard Survival: it counts on the Hard board); one entry or none =
        /// no dropdown.
        public string[] DifficultyChoices { get { return RunsBoard.Difficulties(Picked); } }

        /// The picked difficulty ("" when the category is not a new-game one).
        public string Difficulty
        {
            get { RefreshNewGamePick(); return StripNewGame ? _ngDifficulty : ""; }
        }

        /// What `cat`'s page has picked, whichever category is picked now.
        public void PicksOf(RunCategory cat, out string difficulty, out string spawn)
        {
            NewGamePick.Get(_ngPicksCfg.Value, cat, out difficulty, out spawn);
            difficulty = RunsBoard.StripDifficulty(cat, difficulty);
        }

        /// Sets the difficulty (one of DifficultyChoices). False while run mode is on.
        public bool SetDifficulty(string difficulty)
        {
            RunCategory cat = Picked;
            if (cat == null || !cat.StartsAsNewGame || Ctx.Run.AttemptOpen) return false;
            if (Array.IndexOf(RunsBoard.Difficulties(cat), difficulty) < 0) return false;
            RefreshNewGamePick();
            if (difficulty == _ngDifficulty) return true;
            SetPick(cat, difficulty, _ngSpawn);
            return true;
        }

        /// The plane spawn's marker ("planecrashPos3"; "" = none picked and the category suggests none).
        public string Spawn
        {
            get { RefreshNewGamePick(); return StripNewGame ? _ngSpawn : ""; }
        }

        /// The marker the category suggests ("" = none): shown first, marked SUGGESTED.
        public string SuggestedSpawn { get { return Picked != null ? Picked.Spawn : ""; } }

        /// Sets the plane spawn (a PlaneSites marker). False while run mode is on.
        public bool SetSpawn(string marker)
        {
            RunCategory cat = Picked;
            if (cat == null || !cat.StartsAsNewGame || Ctx.Run.AttemptOpen || PlaneSites.Find(marker) == null) return false;
            RefreshNewGamePick();
            if (marker == _ngSpawn) return true;
            SetPick(cat, _ngDifficulty, marker);
            return true;
        }

        /// Why Start is greyed ("" = it can start).
        public string StartBlockedReason
        {
            get
            {
                if (!OfficialRunsAllowed) return PackBlockedText.text;
                RunCategory cat = Picked;
                if (JoinedRun) return CoopRun.HostStarts;
                if (cat == null) return "Pick a category first.";
                if (SpotStart.HasRunSpot(cat)) return SpotStart.BlockedReason(cat) ?? "";   // T-0638: Play loads its official run save
                if (!cat.StartsAsNewGame) return NewGamePick.NoNewGame;
                RefreshNewGamePick();
                return NewGamePick.BlockedReason(cat, _ngDifficulty, _ngSpawn) ?? "";
            }
        }

        /// A start's load is under way (Start is greyed).
        public bool StartBusy { get { return (Ctx.RunStart != null && Ctx.RunStart.Busy) || _spotStarting || _spotFetching; } }

        /// An attempt is open (Start reads Reset; the comparison is locked).
        public bool AttemptOpen { get { return _attemptOpen; } }

        /// The category id a run was last started under ("" none).
        public string LastPlayedId { get { return _lastPlayedCfg != null ? _lastPlayedCfg.Value : ""; } }

        /// What would make the picked category's run not valid before it
        /// starts (T-0740): ModAPI, other mods, the Dev build's test bridge
        /// where the category locks it, a game cheat on now (the attempt's
        /// watch reads the same fields once a second). PLAY opens a warning
        /// box for these.
        public List<string> PlayWarnings()
        {
            RunCategory cat = Picked;
            bool bridge = Ctx.TestBridge != null && Ctx.TestBridge.Enabled && (cat ?? new RunCategory()).IsLocked("bridge");
            List<string> cheats = new List<string>();
            try { RunIntegrity.ReadCheats(cheats, RunIntegrity.IsCreative()); }
            catch (Exception ex) { Ctx.Log.LogWarning("Run mode: the game's cheats were not read for PLAY's warning: " + ex.Message); }
            return NotValidWords.BeforeRun(Ctx.Practice.ModApi, Ctx.Practice.Mods, bridge, cheats);
        }

        /// The Start / Reset click: a new game for a new-game category.
        public void StartRun()
        {
            if (RefuseJoined("button")) return;
            RunCategory cat = Picked;
            if (cat != null && cat.StartsAsNewGame) StartNewGame("button");
            else if (SpotStart.HasRunSpot(cat)) StartSpotCategory("button");   // T-0638
        }

        /// The last attempt's report: only its NOT OK findings, one line each
        /// (without the "NOT OK" word); empty when it is clean or there is none.
        public List<string> NotOkFindings()
        {
            List<string> bad = new List<string>();
            if (_report == null) return bad;
            List<string> f = _report.Findings();
            for (int i = 0; i < f.Count; i++)
                if (f[i].StartsWith("NOT OK  ", StringComparison.Ordinal)) bad.Add(f[i].Substring(8));
            return bad;
        }

        /// The Runs tab's new-game rows (picks, Start / Reset, why it is greyed); returns the new y.
        private float DrawNewGameStart(float y, float w)
        {
            RefreshNewGamePick();
            RunCategory cat = _ngShown;
            if (cat == null || !cat.StartsAsNewGame) return y;
            if (_ngDiffs.Length > 1)
            {
                WinPx.Label(new Rect(0, y + 2, 90, 20), "Difficulty");
                float x = 94f;
                for (int i = 0; i < _ngDiffs.Length; i++)
                {
                    float bw = _ngDiffs[i] == "HardSurvival" ? 112f : 84f;
                    if (x + bw > w && x > 94f) { x = 94f; y += 26f; }
                    bool on = _ngDiffs[i] == _ngDifficulty;
                    if (WinPx.Toggle(new Rect(x, y, bw, 22), on, _ngDiffText[i], GUI.skin.button) && !on) SetPick(cat, _ngDiffs[i], _ngSpawn);
                    x += bw + 4f;
                }
                y += 28f;
            }
            WinPx.Label(new Rect(0, y + 2, w, 20), "Plane spawn");
            y += 22f;
            // The names in name order; a column fits the longest ("Main Village Southwest").
            const float cw = 172f;
            int cols = Mathf.Max(1, (int)((w + 4f) / (cw + 4f)));
            for (int i = 0; i < SpawnOrder.Length; i++)
            {
                int col = i % cols;
                if (i > 0 && col == 0) y += 26f;
                PlaneSites.Site site = PlaneSites.All[SpawnOrder[i]];
                bool on = site.Marker == _ngSpawn;
                if (WinPx.Toggle(new Rect(col * (cw + 4f), y, cw, 22), on, SpawnText[i], GUI.skin.button) && !on) SetPick(cat, _ngDifficulty, site.Marker);
            }
            y += 28f;

            bool blocked = _ngReason.text.Length > 0;
            bool busy = (Ctx.RunStart != null && Ctx.RunStart.Busy) || _spotStarting;
            bool guiWas = GUI.enabled;
            GUI.enabled = guiWas && !blocked && !busy;
            Rect r = new Rect(0, y + 2, 200, 22);
            if (WinPx.Button(r, _attemptOpen ? ResetNewText : StartNewText)) StartNewGame("button");
            GUI.enabled = guiWas;
            UiKit.Hint(r, StartNewTip);
            y += 28f;
            if (blocked) y += UiText.DrawDim(0, y, w, _ngReason) + 4f;
            return y;
        }

        /// The test bridge's `newrun`: picks the category and starts it through
        /// exactly the button's path (StartNewGame). Null when asked, else why not.
#if DEV
        public string StartNewGameFromBridge(string words)
        {
            if (!OfficialRunsAllowed) return "refused: the practice file is loaded (no official run)";
            string idOrName, difficulty, spawn;
            NewGamePick.ParseBridgeArgs(words, out idOrName, out difficulty, out spawn);
            RunCategory cat = idOrName.Length == 0 ? Picked : RunCategory.Find(_categories, idOrName);
            if (cat == null) return "no category '" + idOrName + "'";
            if (SpotStart.HasRunSpot(cat))
            {
                // T-0638: a run-spot category takes no difficulty or spawn - its save sets both.
                if (difficulty.Length > 0 || spawn.Length > 0) return "'" + cat.Name + "' starts from its run spot's save - no difficulty or spawn";
                if (!PickCategory(cat)) return "cannot pick '" + cat.Name + "' (an attempt is open - abort or finish it first)";
                return StartSpotCategory("bridge");
            }
            if (!cat.StartsAsNewGame) return "'" + cat.Name + "' does not start as a new game";
            if (!PickCategory(cat)) return "cannot pick '" + cat.Name + "' (an attempt is open - abort or finish it first)";
            // The bridge is not the runner: what it names (and the first site, when nothing is picked) is used
            // for this start only; the category's remembered pick is not touched, a refused call saves nothing.
            if (spawn.Length > 0 && PlaneSites.Find(spawn) == null) return "cannot set the spawn '" + spawn + "'";
            if (difficulty.Length > 0)
            {
                if (Array.IndexOf(RunsBoard.Difficulties(cat), difficulty) < 0) return "'" + cat.Name + "' does not allow " + difficulty + " (" + string.Join(", ", cat.NewGameDifficulties()) + ")";
            }
            return StartNewGame("bridge", difficulty, spawn);
        }
#endif

        /// Start the picked new game (the button / F7); an open attempt is a reset first.
        /// Null when the load began, else why it did not (the bridge answers with it).
        private string StartNewGame(string how) { return StartNewGame(how, "", ""); }

        /// RUN NOT STARTED and its cause, short; a key when it goes straight
        /// to the fix (T-0761: every cause keeps what to do).
        private void NotStarted(string cause)
        {
            NoticeRules.Go go;
            string why = NoticeRules.RunNotStartedWhy(cause, out go);
            if (go == NoticeRules.Go.Updates)
                Ctx.Notice.ShowGo(NoticeKind.NotDone, NoticeRules.RunNotStarted, why, UpdateModule.TabId, "Updates");
            else if (go == NoticeRules.Go.Runs && (Ctx.RunsTabOwner == null || Ctx.RunsTabOwner.HasTab))   // the practice file has no Runs tab (T-0762)
                Ctx.Notice.ShowGo(NoticeKind.NotDone, NoticeRules.RunNotStarted, why, Ctx.RunsTabOwner != null ? Ctx.RunsTabOwner.Id : RunsTabModule.TabId, "Runs");
            else Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, why);
        }

        /// `useDifficulty` / `useSpawn` ("" = the category's pick): this start only, never saved (the bridge).
        private string StartNewGame(string how, string useDifficulty, string useSpawn)
        {
            RunCategory cat = Picked;
            if (!OfficialRunsAllowed)
            {
                Ctx.Log.LogInfo("Run mode: new game start refused - the practice pack is loaded.");
                if (how != "bridge") Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, NoticeRules.PracticeLoaded);
                return "refused: the practice file is loaded (no official run)";
            }
            _ngDirty = true;
            RefreshNewGamePick();
            string diff = useDifficulty.Length > 0 ? useDifficulty : _ngDifficulty;
            string spawnMarker = useSpawn.Length > 0 ? useSpawn : _ngSpawn;
            if (how == "bridge" && spawnMarker.Length == 0) spawnMarker = PlaneSites.All[0].Marker;
            string why = cat == null ? "no category" : NewGamePick.BlockedReason(cat, diff, spawnMarker);
            if (why != null)
            {
                Ctx.Log.LogInfo("Run mode: new game start (" + how + ") refused - " + why);
                NotStarted(why);
                return "refused: " + why;
            }
            if (Ctx.RunStart == null)
            {
                Ctx.Log.LogWarning("Run start error: no run start (its set-up failed at load; see the lines then).");
                Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, NoticeRules.RestartTheGame);
                return "refused: run starts did not set up in this game";
            }
            if (RefuseJoined(how)) return "refused: " + CoopRun.HostStarts;
            if (Ctx.RunStart.Busy || _spotStarting || _spotFetching)
            {
                if (how != "bridge") Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, NoticeRules.AnotherStart);
                return "refused: a start is already running";
            }

            // HOST ends on the game's own screen, with no cover over this window; and the exit from a
            // co-op game needs the pause menu for itself (Game/NewGameStart.TickExit).
            if (CoopRun.Is(cat) || MenuClose.Multiplayer()) Host.CloseAllToGame();
            string menu = MenuClose.IfOpen();
            if (menu.Length > 0) Ctx.Log.LogInfo("Run mode: " + menu + ".");
            if (_attemptOpen) EndAttempt("reset - " + how + " on a new-game start", "reset");

            _lastPlayedCfg.Value = cat.Id;
            StartPreset(CoopRun.Is(cat) ? CoopPreset(cat, diff, spawnMarker) : RunPreset.NewGame(cat.Name, diff, spawnMarker), cat, how);
            return null;
        }

        /// The load of a new-game start (StartNewGame, and the restart on
        /// death with the attempt's own preset).
        private void StartPreset(RunPreset preset, RunCategory cat, string how)
        {
            if (Ctx.RunStart == null || Ctx.RunStart.Busy || _spotStarting) return;
            _newGame = preset;
            _ngCat = cat;
            _newGameMode = true;
            _runSpot = null;
            _spotStarting = true;
            DropDeathReload();
            CheckCategoriesSoon();
            Ctx.Log.LogInfo("Run mode: new game start (" + how + ") - " + cat.Name + " v" + cat.Version + ", " + preset.NewGameDifficulty + ", " +
                            NewGamePick.SpawnLabel(Array.FindIndex(PlaneSites.All, delegate(PlaneSites.Site s) { return s.Marker == preset.NewGameSpawn; })) +
                            " (" + preset.NewGameSpawn + "), start state " + preset.Hash + ".");
            Ctx.RunStart.Start(preset, delegate(string error) { NewGameLoaded(preset, cat, error); });
        }

        private void NewGameLoaded(RunPreset preset, RunCategory cat, string error)
        {
            _spotStarting = false;
            // Started or not, this lobby's run is done with: the host's tool never joins its own line.
            if (preset.Coop) _lobbyTeam = preset.Team;
            if (error != null)
            {
                _newGame = null;
                if (error == CoopRun.LeftLobby) { _lobbyTeam = ""; if (Ctx.Run.Active) Ctx.Run.End(error); return; }   // the host's own choice: no notice
                Ctx.Log.LogWarning("Run mode: the new game did not start - no attempt: " + error);
                if (Ctx.Run.Active) Ctx.Run.End("the new game did not start: " + error);
                NotStarted(error);
                return;
            }
            _startHash = preset.Hash;
            // The run's clock: the category's own timed run, primed at control
            // (the timer takes the events seen so far as already past). Its
            // start and end are the category's (T-0536): the first input, or
            // control itself (no start event - the manual trigger never fires
            // by itself and F12 does not start an official run); the end is a
            // game event, the end button unless the category names another.
            bool atControl = cat.StartsAtControl;
            Segment seg = NewGamePick.Timed(cat);   // the route the list reads by too (T-2554)
            float x, y, z, yaw;
            if (PlaneSites.DefaultSpawn(preset.NewGameSpawn, out x, out y, out z, out yaw))
            {
                seg.SpawnPosition = new Vector3(x, y, z);
                seg.SpawnYaw = yaw;
                seg.HasSpawn = true;
            }
            if (Ctx.Timer != null) Ctx.Timer.ArmRunStart(seg, "run start", atControl);
            else Ctx.Log.LogWarning("Run mode: no run timer - the new game's clock is not armed.");
            Ctx.Log.LogInfo("Run mode: the clock starts " + (atControl ? "at control" : "on the first input") +
                            " and the run ends on the event " + cat.EndEvent + ".");
            if (!atControl) PrimeFirstInput();
            StartAttempt(NewGameFrom(preset, cat) + ", " + RunIntegrity.Describe(), cat.Name);
        }

        // A key held when control arrives starts the clock at control
        // (author 2026-12-12, T-0536): without this a key held through the
        // load walked the player with the clock still armed (the event is a
        // rising edge). After the arming, which took the events so far as
        // past and primed the start (RunTimer.ArmedAtControl): the run
        // start's callback runs before the input reader in the frame
        // (Plugin.Update), so the event lands in this same frame and the
        // timer starts the clock in it, at 0.
        private void PrimeFirstInput()
        {
            WorldEvents we = Ctx.WorldEvents;
            if (we == null) return;
            we.RearmFirstInput();
            if (we.AnyInputNow()) Ctx.Log.LogInfo("Run mode: clock primed - a key held now starts it.");
        }

        private string NewGameFrom(RunPreset p, RunCategory cat)
        {
            return cat.Name + " from a new game (" + p.NewGameDifficulty + ", plane spawn " + p.NewGameSpawn + ", start state " + p.Hash + ")";
        }

        // StartAttempt's hooks.
        private RunCategory NewGameCategoryOr(RunCategory other) { return _newGame != null ? _ngCat : other; }

        private void FillNewGameReport(RunReport r)
        {
            _ngDeathsSeen = DeathHooks.Deaths;
            if (_newGame == null) return;
            r.NewGameDifficulty = _newGame.NewGameDifficulty;
            r.NewGameSpawn = _newGame.NewGameSpawn;
            r.NewGameHash = _newGame.Hash;
            FillCoopReport(r);
        }

        private string NewGameChainSpot()
        {
            return _newGame != null ? NewGamePick.ChainSpot(_newGame.NewGameDifficulty, _newGame.NewGameSpawn) : null;
        }

        // IRunRestart (T-0617): an open new-game attempt restarts through
        // the same new game (its difficulty and spawn, not the current pick);
        // one from a category's run save through that save (SpotStart).
        public string RestartFrom
        {
            get
            {
                if (OfficialRunsAllowed && SpotAttemptOpen) return "the category's run save";
                if (!_newGameMode || !_attemptOpen || _spotStarting || _newGame == null || !OfficialRunsAllowed) return null;
                if (_ngRestartFrom == null || !ReferenceEquals(_ngRestartFor, _newGame))
                {
                    _ngRestartFor = _newGame;
                    _ngRestartFrom = "a new game (" + DifficultyName(_newGame.NewGameDifficulty) + ", " +
                                     NewGamePick.SpawnLabel(Array.FindIndex(PlaneSites.All, delegate(PlaneSites.Site s) { return s.Marker == _newGame.NewGameSpawn; })) + ")";
                }
                return _ngRestartFrom;
            }
        }
        private string _ngRestartFrom;
        private RunPreset _ngRestartFor;

        public void RestartAfterDeath()
        {
            if (SpotAttemptOpen)
            {
                EndAttempt("death - the next attempt starts", "death");
                RestartSpotAfterDeath();
                return;
            }
            RunPreset again = _newGame;
            RunCategory cat = _ngCat;
            _ngDeathsSeen = DeathHooks.Deaths;   // this death is the restart's, not TickNewGame's
            if (_attemptOpen) EndAttempt("death - the next attempt starts", "death");
            if (again == null || cat == null) { Ctx.Log.LogWarning("Run mode: restart on death - no new game to restart; F7 starts the next."); return; }
            RunCategory latest = NewGamePick.ForRestart(_categories, cat, again.NewGameDifficulty, again.NewGameSpawn);
            if (!ReferenceEquals(latest, cat))
            {
                // A version the site published meanwhile applies from this attempt, as with F7.
                cat = latest;
                if (!again.Coop) again = RunPreset.NewGame(cat.Name, again.NewGameDifficulty, again.NewGameSpawn);
            }
            if (again.Joined) { Ctx.Log.LogInfo("Run mode: restart on death - a co-op run another player hosts: the host starts the next."); return; }
            if (again.Coop) again = CoopPreset(cat, again.NewGameDifficulty, again.NewGameSpawn);   // a new run, a new team word
            Ctx.Log.LogInfo("Run mode: restart on death - " + cat.Name + ", " + again.NewGameDifficulty + ", " + again.NewGameSpawn + ".");
            StartPreset(again, cat, "death");
        }

        // Each tick: a death ends a new-game attempt (the next is F7's);
        // the first-death capture and the boss wake are the game's own
        // continuations, not deaths.
        private void TickNewGame()
        {
            if (!Ctx.Run.Active && !_spotStarting) { _newGameMode = false; _newGame = null; }
            if (!_newGameMode || !_attemptOpen) return;
            if (DeathHooks.Deaths == _ngDeathsSeen) return;
            _ngDeathsSeen = DeathHooks.Deaths;
            if (DeathHooks.LastAction == DeathAction.RestartRun) return;   // RestartAfterDeath ends it
            DeathKind k = DeathHooks.LastKind;
            if (k == DeathKind.Real || k == DeathKind.PermaDeath) EndAttempt("death - F7 starts the next", "death");
        }
    }
}
