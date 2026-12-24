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
    // Recordings (T-0344; QA ask, author 2026-10-19: all three, before v1;
    // build plan tasks/notes/T-0344.md): Record / Done records any stretch
    // of play - no spot, no timed segment, practice mode on or off - like a
    // run: path and speed (30 Hz), the look, the arms, the player's state
    // (5 Hz), item changes, the interactions (the replay markers), the
    // game's actions held (Data/InputTracks, Game/ActionRecorder) and the
    // backpack's 1-4 hotkey items. A second RunRecorder with the same
    // readers; the spot recorder gets the inputs and the quick slots too.
    //
    // Saved by AttemptStore under `runs/recordings/` (never uploaded, never
    // a run mode attempt), listed in the Runs tab by file - the date and
    // length come from the file name, a file is read only when it is
    // watched (one kept in memory) - to watch (the replay camera: first
    // person / third person / free cam, the bar) or remove. Refused while a
    // timed run is running. Practice labelled and locked in run mode as the
    // replay camera is (its feature `replaycam`, mark "replay camera:
    // recording"; rule 12: no other gate).
    //
    // The bar's values (Data/ReplayValues) are the runner's pick for every
    // replay: `[Runs] ReplayValues`, default Basic (the site's list + speed
    // + quick slots), set in Ghost and replay.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private const string RecordingsAnchor = "recordings";
        private const float ChoiceW = 160f, ChoiceH = 20f, RecRowH = 24f;

        private readonly RunRecorder _take = new RunRecorder();
        private ItemCounter _takeItems;
        private readonly List<string> _recFiles = new List<string>();   // oldest first
        private readonly List<GUIContent> _recRows = new List<GUIContent>();
        private Attempt _recLoaded;     // the one recording read into memory
        private string _recLoadedFile;
        private Attempt _watchRun;      // the recording the replay camera plays
        private bool _watchTake;        // the replay camera plays _watchRun (only while _camOn)
        private Segment _watchSpot;     // the spot _watchRun was WATCHed from (null: a recording of no spot)
        private bool _camAskedTake;     // the camera's messages go under the recordings' buttons
        private int _takeEventsSeen;
        private int _takeShownState = -1;
        private float _nextTakeText;
        private int _removeArmed = -1;
        private float _removeArmedUntil;

        private readonly GUIContent _takeStatus = new GUIContent("");
        private readonly GUIContent _takeInfo = new GUIContent("");
        private readonly GUIContent _recorderSummary = new GUIContent("");
        private float _tabViewH = 400f;
        private float _devViewTop;   // the Developer tab's scroll offset (the rows in view are the ones drawn)

        // The bar's lookups, made once (no delegate per refresh).
        private Func<int, string> _itemNameFn;
        private Func<string, string> _keyLabelFn;
        private Func<int, int, bool> _replayHeldFn;
        private readonly Dictionary<int, string> _itemNames = new Dictionary<int, string>();
        private int _namesVersion;      // moves when a name the bar could not give may be there now
        private bool _namesMissing;
        private float _namesRetryAt;

        // The value chooser.
        private ConfigEntry<string> _valuesCfg;
        private List<string> _valuesChosen = new List<string>();
        private int _valuesVersion;
        private List<string> _choices = new List<string>(ReplayValues.Basic);
        private string[] _choicesFor;
        private bool[] _choiceOn = new bool[0];
        private GUIContent[] _choiceText = new GUIContent[0];
        private bool _valuesAllOpen;
        private readonly GUIContent _valuesMoreText = new GUIContent("");

        private static readonly GUIContent TextRecordings = new GUIContent("Recordings");
        private static readonly GUIContent TipRecordings = new GUIContent("Record any stretch of play, no spot needed, and watch it back with the replay camera.");
        private static readonly GUIContent TextRecord = new GUIContent("Record");
        private static readonly GUIContent RecordingsHelp = new GUIContent(
            "Record anything you play - no spot or timed segment needed: Record, play, Done. Watch a recording back with the replay camera " +
            "(as the runner, scroll out for third person, or fly around in the free cam). The bar under it shows the keys you pressed and the values " +
            "picked in Ghost and replay.");
        private static readonly GUIContent ValuesHeading = new GUIContent(
            "Replay bar values - what the bar under any replay shows at each moment (Basic = the website's list, the speed and the 1-4 hotkey items):");

        private GUIContent RecorderSummary { get { return _recorderSummary.text.Length > 0 ? _recorderSummary : null; } }

        /// The run the replay camera plays: a recording while one is watched, else the comparison run.
        private Attempt Watched { get { return _watchTake ? _watchRun : _timer.ReferenceAttempt; } }

        /// The run whose splits drive the panel while the camera plays: the
        /// comparison, or a run WATCHed from the timer's own spot (its time
        /// and splits, not the last finished run's); null otherwise (a
        /// recording of no spot or of another spot leaves the panel alone).
        private Attempt WatchedRun
        {
            get
            {
                if (!_camOn) return null;
                if (!_watchTake) return _timer.ReferenceAttempt;
                // Any spot: the timer shows a spot it does not have from that spot's attempts (T-1284).
                return _watchRun != null && _watchSpot != null && _watchSpot.IsTimed ? _watchRun : null;
            }
        }

        /// A recording is being made (the bridge reads this).
        public bool Recording { get { return _take.State == RunRecorder.RunState.Running; } }

        private void InitRecorder(ModuleContext ctx)
        {
            _take.StateSource = ReadState;
            _take.LookSource = _timer.Runner.Look;   // the run file's (T-1079)
            _take.ScreenSource = _timer.Runner.Screen;
            _take.AnimSource = _timer.Runner.Anim;
            _take.BodySource = AnimReader.BodyPlace;
            _timer.FrameEnded += _take.BodyNow;
            _takeItems = new ItemCounter(ctx.Log, ctx.Inventory);   // its own: Fill keeps what it last saw
            _take.ItemSource = _takeItems.Fill;
            // The inputs and the quick slots, for recordings and spot runs alike.
            Func<string[]> names = ReadInputNames;
            Func<bool[], bool> held = ActionRecorder.Read;
            Func<int[], bool> slots = ctx.Inventory.QuickSlotIds;
            _take.InputNames = names; _take.InputSource = held; _take.QuickSlotSource = slots;
            _timer.Run.Recorder.InputNames = names; _timer.Run.Recorder.InputSource = held; _timer.Run.Recorder.QuickSlotSource = slots;

            _itemNameFn = ItemName;
            _keyLabelFn = KeyLabel;
            _replayHeldFn = ReplayHeld;
            _replayPressedFn = ReplayPressedAt;

            _valuesCfg = ctx.Config.Bind("Runs", "ReplayValues", ReplayValues.BasicWord,
                "The values the replay bar shows at each moment: Basic (the website's list, the speed and the 1-4 hotkey items), " +
                "none, or a comma list of Speed, Quick slots and the player's state channels. Set in the Runs tab, Ghost and replay.");
#if DEV
            _valuesChosen = ReplayValues.Parse(_valuesCfg.Value);
#else
            // the chooser is cut from the 1.0 UI (T-0782): a pick stored before is ignored, so no
            // hidden setting changes the bar; the Dev build keeps the chooser and reads it
            _valuesChosen = ReplayValues.Parse(ReplayValues.BasicWord);
#endif
            LoadRecordings();
            RefreshChoices();   // the tab may draw before the first Tick
        }

        private string[] ReadInputNames() { return ActionRecorder.Names(Ctx.Log); }

        private void ShutdownRecorder()
        {
            _timer.FrameEnded -= _take.BodyNow;
            GameActions.ReplayHeld = null;
            GameActions.ReplayPressed = null;
            if (_take.State == RunRecorder.RunState.Running) FinishTake("the game closed");
        }

        // --- record / done ---------------------------------------------------------

        /// Record, or Done while recording (the tab's button, `rec.toggle`).
        public void ToggleRecording()
        {
            if (_take.State == RunRecorder.RunState.Running) { FinishTake("Done"); return; }
            // Locked in run mode as the replay camera is: its mark would flag the attempt.
            if (Ctx.Run.Refuse("replaycam", "a recording")) { SetTakeStatus(Ctx.Run.RefusedText("Recording")); return; }
            if (_camOn) { SetTakeStatus("The replay camera is on - stop watching first."); return; }
            if (_timer.Run.Recorder.State == RunRecorder.RunState.Running) { SetTakeStatus("A timed run is going - finish or abort it first."); return; }
            if (!Ctx.Player.Found) { SetTakeStatus("No player yet - load a game first."); return; }

            Ctx.PlayerState.Resolve();
            _take.StateChannels = Ctx.PlayerState.Channels;
            _take.ChannelSource = delegate { return Ctx.PlayerState.Channels; };
            _take.Route = "";
            if (_timer.Run.Recorder.State != RunRecorder.RunState.Running) BuildWatch.Reset();
            _takeWatch.Sync();
            _takeEventsSeen = Ctx.Events.Count;
            Vector3 pos = PlayerPosition();
            int before;
            ActionRecorder.TakeMean(out before);   // the Done line's read cost: this recording's frames
            _take.Arm(pos, RecordingsAnchor);
            _take.ForceStart(pos);
            Ctx.Practice.Mark("replay camera: recording");
            SetTakeStatus("Recording - press Done (Runs tab, Recordings) to stop.");
            Ctx.Log.LogInfo("Recording: started at (" + pos.x.ToString("0.0") + ", " + pos.y.ToString("0.0") + ", " + pos.z.ToString("0.0") + ").");
        }

        private void FinishTake(string why)
        {
            Attempt a = _take.Finish();
            if (a == null || a.Samples.Count < 2)
            {
                SetTakeStatus("That recording was too short to watch - nothing kept.");
                Ctx.Log.LogInfo("Recording: stopped (" + why + ") - too short, nothing kept.");
                return;
            }
            a.AnchorLabel = RecordingsAnchor;
            bool saved = _timer.Store.Save(a);
            string file = _timer.Store.FileFor(a);
            _recFiles.Add(file);
            _recLoaded = a;                 // the newest stays in memory: watched next, most likely
            _recLoadedFile = file;
            RebuildRecRows();
            int keys = a.Keys != null ? a.Keys.Changes.Count : 0;
            int frames;
            double readUs = ActionRecorder.TakeMean(out frames);
            SetTakeStatus("Recorded " + Format(a.Duration) + (why == "Done" ? "" : " (stopped: " + why + ")") +
                          (saved ? " - Watch it in the list." : " - it could not be saved (see the log); watch it before you quit."));
            Ctx.Log.LogInfo("Recording: done (" + why + ") - " + a.Duration.ToString("0.00") + " s, " + a.Samples.Count + " position(s), " +
                            a.States.Count + " state sample(s), " + a.Events.Count + " interaction(s), " + keys + " key change(s), " +
                            (a.QuickSlots != null ? a.QuickSlots.Samples.Count : 0) + " quick-slot change(s), " + (saved ? "saved" : "NOT saved") +
                            (frames > 0 ? "; action reads " + readUs.ToString("0.0") + " us a frame over " + frames + " frame(s)" : "; the game's actions were not readable") + ".");
            _takeShownState = -1;
        }

        /// Watch recording `i` (the list's button), or stop watching it.
        private void WatchRecording(int i)
        {
            string file = _recFiles[i];
            if (_camOn && _watchTake && file == _recLoadedFile) { EndReplayCamera("turned off"); return; }
            if (_camOn) EndReplayCamera("another run picked", ReplayEnd.Switch);
            if (file != _recLoadedFile)
            {
                // Read now, on the click: one recording in memory at a time.
                Attempt a = _timer.Store.LoadFile(file);
                if (a == null) { SetTakeStatus("That recording could not be read (see the log)."); PutRunnerBack(); return; }
                _recLoaded = a;
                _recLoadedFile = file;
            }
            PlayRecording(_recLoaded, System.IO.Path.GetFileName(file), null);
        }

        /// The replay camera plays `a` (the one WATCH action: the recordings' list and the Practice tab's
        /// attempts), `spot`'s start restored first (null = no spot). True when it is on or on its way; when
        /// it would not start the reason is in the camera's status.
        private bool PlayRecording(Attempt a, string name, Segment spot)
        {
            if (WatchLoading) { CamRefused("Still loading the spot's start.", "still loading the spot's start"); return true; }   // the one on its way stays picked
            _watchRun = a;
            _watchSpot = spot;
            bool going = RequestReplay(true, spot, name);
            if (!going) { _watchRun = null; _watchSpot = null; }
            else _autoRestartAt = 0f;   // the auto-restart after a finish would end it
            return going;
        }

        /// WATCH on a saved attempt of the Practice tab (T-0897): its recording plays in the replay camera;
        /// watching it again stops. Returns the refusal's words ("" when it plays, loads or stopped).
        public string WatchAttempt(Attempt a, Segment spot) { return WatchAttempt(a, null, spot); }

        /// `logName` names the run in the log when it has no file here (an online top time: its run id and runner).
        /// SameAttempt matches by recorded time and length, so the website's copy of the runner's own run counts
        /// as the local attempt: watching one stops the other (T-0897).
        public string WatchAttempt(Attempt a, string logName, Segment spot)
        {
            if (a == null || a.Samples.Count < 2) return "That attempt has no recording to watch.";
            if (_camOn && _watchTake && SameAttempt(_watchRun, a)) { EndReplayCamera("turned off"); return ""; }
            if (WatchLoading) return "Still loading the spot's start.";
            if (_camOn) EndReplayCamera("another run picked", ReplayEnd.Switch);
            bool going;
            _camCallerShows = true;   // the words go back to the button or the finish screen
            try { going = PlayRecording(a, logName ?? FileNameOf(a), spot); }
            finally { _camCallerShows = false; }
            if (going) return "";
            return _takeStatus.text.Length > 0 ? _takeStatus.text : "The replay camera would not start.";
        }

        /// The finish screen's key (T-1295): WATCH of the run on it, from the spot it was run on. Nothing
        /// while the screen is away, for a run from a checkpoint, or during a replay.
        private void WatchFinishedRun()
        {
            Attempt a = _results != null ? _results.RunToWatch : null;
            if (a == null || _camOn || WatchLoading) return;
            Ctx.Log.LogInfo("Recording: WATCH pressed on the finish screen.");
            string why = WatchAttempt(a, _timer.Segment);
            if (why.Length > 0) Ctx.Notice.Show(NoticeKind.NotDone, "REPLAY NOT STARTED", NoticeRules.Grey(why));
        }

        /// The same saved attempt: a refresh loads the files again into new objects, so the key is its recorded time and length.
        private static bool SameAttempt(Attempt x, Attempt y)
        {
            if (ReferenceEquals(x, y)) return true;
            return x != null && y != null && x.RecordedUtc == y.RecordedUtc && x.Duration == y.Duration;
        }

        /// This attempt is the one being watched.
        public bool Watching(Attempt a) { return _camOn && _watchTake && SameAttempt(_watchRun, a); }

        /// Watching recording `i` now.
        private bool WatchingFile(int i)
        {
            return _camOn && _watchTake && _recFiles[i] == _recLoadedFile;
        }

        private void RemoveRecording(int i)
        {
            if (_removeArmed != i || Time.unscaledTime > _removeArmedUntil)
            {
                _removeArmed = i;
                _removeArmedUntil = Time.unscaledTime + 3f;
                SetTakeStatus("Click Sure? within 3 s to remove that recording (no undo).");
                return;
            }
            _removeArmed = -1;
            string file = _recFiles[i];
            if (WatchingFile(i)) EndReplayCamera("its recording was removed");
            if (file == _recLoadedFile) { _recLoaded = null; _recLoadedFile = null; }
            bool ok = _timer.Store.DeleteFile(file);
            _recFiles.RemoveAt(i);
            RebuildRecRows();
            SetTakeStatus(ok ? "Recording removed." : "The file could not be removed (see the log); it is gone from the list until the next launch.");
            Ctx.Log.LogInfo("Recording: removed " + System.IO.Path.GetFileName(file) + (ok ? "." : " - its file could not be deleted."));
            _takeShownState = -1;
        }

        /// Every frame, before Tick's early returns.
        private void TickTake()
        {
            RefreshChoices();
            RefreshTakeText();
            if (_take.State != RunRecorder.RunState.Running) return;
            // No player (a load, the menu): the clock holds until there is one again.
            if (!Ctx.Player.Found) { _takeEventsSeen = Ctx.Events.Count; return; }

            Vector3 pos = Ctx.Player.Transform.position;
            int events = Ctx.Events.Count;
            if (_takeEventsSeen > events) _takeEventsSeen = events;
            while (_takeEventsSeen < events) RecordReplayEvent(_take, _takeEventsSeen++, pos);

            Ctx.PlayerState.Resolve();
            _take.LoadingNow = GameLoading.Now;
            _take.Tick(pos, Ctx.Player.HorizontalSpeed, Time.unscaledDeltaTime, null);
        }

        private void SetTakeStatus(string text)
        {
            if (text != _takeStatus.text) _takeStatus.text = text;
            if (!TabShowing && text.Length > 0 && !_camOn) Ctx.Notice.Show(text, 4f);
        }

        /// The HUD's Recording value (a string a refresh while recording).
        private string TakeClock()
        {
            return ClockText.Clock(_take.Elapsed);
        }

        // The section's summary and the line under the buttons: rebuilt when they change.
        private void RefreshTakeText()
        {
            bool rec = _take.State == RunRecorder.RunState.Running;
            int state = rec ? -2 : _recFiles.Count;
            if (state == _takeShownState && !(rec && Time.unscaledTime >= _nextTakeText)) return;
            _takeShownState = state;
            _nextTakeText = Time.unscaledTime + 0.5f;
            if (rec)
            {
                _recorderSummary.text = "recording";
                _takeInfo.text = "Recording: " + ClockText.Clock(_take.Elapsed);
                return;
            }
            _recorderSummary.text = _recFiles.Count > 0 ? _recFiles.Count.ToString() : "";
            _takeInfo.text = _recFiles.Count == 0 ? "No recordings yet." : "";
        }

        // --- the files -------------------------------------------------------------

        /// The list by file only: nothing is parsed at launch.
        private void LoadRecordings()
        {
            _recFiles.Clear();
            _recFiles.AddRange(_timer.Store.ListFiles(RecordingsAnchor));
            RebuildRecRows();
            if (_recFiles.Count > 0) Ctx.Log.LogInfo("Recording: " + _recFiles.Count + " recording(s) on file.");
        }

        private void RebuildRecRows()
        {
            _recRows.Clear();
            for (int i = 0; i < _recFiles.Count; i++)
            {
                DateTime utc;
                float duration;
                _recRows.Add(new GUIContent(AttemptFormat.TryParseFileName(_recFiles[i], out utc, out duration)
                    ? utc.ToLocalTime().ToString("d MMM HH:mm:ss") + "   " + Format(duration)
                    : System.IO.Path.GetFileName(_recFiles[i])));
            }
        }

        // --- the bar's lookups -----------------------------------------------------

        private string ItemName(int id)
        {
            string n;
            if (_itemNames.TryGetValue(id, out n)) return n;
            n = Ctx.Inventory.NameForId(id);
            if (!string.IsNullOrEmpty(n) && Ctx.Inventory.CatalogReady) _itemNames[id] = n;   // keep once the database is read
            else _namesMissing = true;   // shown as "#id" for now: asked again (NamesVersion)
            return n;
        }

        /// The values cache's names key: moves (at most once a second) after a
        /// name could not be given, so "#53" turns into "Rock" once the item
        /// database is read.
        private int NamesVersion()
        {
            if (_namesMissing && Time.unscaledTime >= _namesRetryAt)
            {
                _namesMissing = false;
                _namesRetryAt = Time.unscaledTime + 1f;
                _namesVersion++;
            }
            return _namesVersion;
        }

        private static string KeyLabel(string end)
        {
            int sign;
            string action = KeyTrack.ActionOf(end, out sign);
            return InputActionTable.Label(action, sign);
        }

        /// The replay camera starts on `run`: the input overlay plays its keys
        /// (GameActions.ReplayHeld), when it has them and the actions are read.
        private void StartReplayKeys(Attempt run)
        {
            GameActions.ReplayHeld = null;
            GameActions.ReplayPressed = null;
            if (run == null || run.Keys == null) return;
            // The table is built on first use: after a restart nothing may have asked for it yet
            // (T-0971). Still not built: TickReplayCamera asks again.
            GameActions.Ensure(Ctx.Log);
            InputActionTable table = GameActions.Table;
            if (table == null) return;
            _replayKeyMap.Build(table, run.Keys);
            _keysCache.Seek(run.Keys, _clock.T);
            GameActions.ReplayHeld = _replayHeldFn;
            GameActions.ReplayPressed = _replayPressedFn;
        }

        private readonly ReplayKeyMap _replayKeyMap = new ReplayKeyMap();
        private Func<int, int, bool> _replayPressedFn;

        private bool ReplayPressedAt(int action, int sign) { return _replayKeyMap.Pressed(action, sign); }

        private bool ReplayHeld(int action, int sign) { return _keysCache.Held(_replayKeyMap.EndOf(action, sign)); }

        // --- the Runs tab: recordings -------------------------------------------------

        private float DrawRecorderSection(float y, float w)
        {
            y += UiText.Draw(0, y, w, RecordingsHelp);
            bool rec = _take.State == RunRecorder.RunState.Running;
            Rect r = new Rect(0, y, 110, 26);
            if (rec ? WinPx.Button(r, "Done") : UiKit.PrimaryButton(r, TextRecord)) ToggleRecording();
            y += 30f;
            if (_takeStatus.text.Length > 0) y += UiText.Draw(0, y, w, _takeStatus);
            if (_takeInfo.text.Length > 0) y += UiText.Draw(0, y, w, _takeInfo);

            // Newest first; rows out of the tab's view are not drawn.
            float viewTop = _devViewTop, viewBottom = _devViewTop + _tabViewH;
            float bw = 70f, gap = 4f;
            float textW = Mathf.Max(80f, w - 2f * (bw + gap));
            for (int k = 0; k < _recFiles.Count; k++)
            {
                int i = _recFiles.Count - 1 - k;
                float ry = y + k * RecRowH;
                // a row out of view still counts as one of the page's rows (Core/BlockFrame, T-0775)
                if (ry + RecRowH < viewTop || ry > viewBottom) { BlockFrame.Note(new Rect(0f, ry, w, 22f)); continue; }
                WinPx.Label(new Rect(0, ry + 2f, textW, 20), _recRows[i]);
                bool watching = WatchingFile(i);
                if (WinPx.Button(new Rect(textW + gap, ry, bw, 22), watching ? "Stop" : "Watch")) { WatchRecording(i); break; }
                bool armed = _removeArmed == i && Time.unscaledTime <= _removeArmedUntil;
                if (WinPx.Button(new Rect(textW + gap + bw + gap, ry, bw, 22), armed ? "Sure?" : "Remove")) { RemoveRecording(i); break; }
            }
            y += _recFiles.Count * RecRowH;
            return y + 6f;
        }

        // --- the Runs tab: the bar's values --------------------------------------------

        /// The choices: Basic, then every other channel the player's state
        /// has (or the recording in memory's, before a game is loaded).
        /// Rebuilt only when that channel list is another one.
        private void RefreshChoices()
        {
            string[] ch = Ctx.PlayerState.Channels;
            if ((ch == null || ch.Length == 0) && _recLoaded != null) ch = _recLoaded.Channels;
            if (ReferenceEquals(ch, _choicesFor) && _choiceOn.Length == _choices.Count) return;
            _choicesFor = ch;
            _choices = ReplayValues.Choices(ch);
            _choiceOn = new bool[_choices.Count];
            _choiceText = new GUIContent[_choices.Count];
            for (int i = 0; i < _choices.Count; i++)
            {
                _choiceOn[i] = _valuesChosen.Contains(_choices[i]);
                string label = ReplayValues.Label(_choices[i]);
                _choiceText[i] = new GUIContent(" " + label, label == _choices[i] ? null : _choices[i]);
            }
            int more = _choices.Count - ReplayValues.Basic.Length;
            _valuesMoreText.text = more > 0 ? " Every recorded value (" + more + " more)" : " Every recorded value (load a game to list them)";
        }

        private float DrawValueChooser(float y, float w)
        {
            y += 4f;
            y += UiText.Draw(0, y, w, ValuesHeading);
            if (WinPx.Button(new Rect(0, y, 70, 22), "Basic")) SetValues(new List<string>(ReplayValues.Basic), "Basic");
            if (WinPx.Button(new Rect(76, y, 70, 22), "Clear")) SetValues(new List<string>(), "cleared");
            y += 26f;

            int basic = Mathf.Min(ReplayValues.Basic.Length, _choices.Count);
            y = DrawChoiceGrid(0, basic, y, w);
            bool all = UiKit.Toggle(new Rect(0, y, w, 20), _valuesAllOpen, _valuesMoreText);
            if (all != _valuesAllOpen) _valuesAllOpen = all;
            y += 22f;
            if (_valuesAllOpen) y = DrawChoiceGrid(basic, _choices.Count, y, w);
            return y + 6f;
        }

        // Choices from..to-1 in columns. Drawn on Views > REPLAY (T-0763): rows out of
        // that page's view are not drawn.
        private float DrawChoiceGrid(int from, int to, float y, float w)
        {
            int cols = Mathf.Max(1, (int)(w / ChoiceW));
            int n = to - from;
            int rows = (n + cols - 1) / cols;
            float viewTop = Ctx.SettingsParts.PageViewTop, viewBottom = viewTop + Ctx.SettingsParts.PageViewH;
            for (int k = 0; k < n; k++)
            {
                float ry = y + (k / cols) * ChoiceH;
                if (ry + ChoiceH < viewTop || ry > viewBottom) { BlockFrame.Note(new Rect(0f, ry, w, ChoiceH)); continue; }
                int i = from + k;
                bool on = UiKit.Toggle(new Rect((k % cols) * ChoiceW, ry, ChoiceW - 4f, ChoiceH), _choiceOn[i], _choiceText[i]);
                if (on != _choiceOn[i]) ToggleValue(i, on);
            }
            return y + rows * ChoiceH + 2f;
        }

        private void ToggleValue(int i, bool on)
        {
            _choiceOn[i] = on;
            List<string> chosen = new List<string>();
            for (int k = 0; k < _choices.Count; k++) if (_choiceOn[k]) chosen.Add(_choices[k]);
            // Picks not in today's list (a channel this game version lacks) are kept.
            for (int k = 0; k < _valuesChosen.Count; k++)
                if (!_choices.Contains(_valuesChosen[k]) && !chosen.Contains(_valuesChosen[k])) chosen.Add(_valuesChosen[k]);
            SetValues(chosen, _choices[i] + (on ? " on" : " off"));
        }

        private void SetValues(List<string> chosen, string what)
        {
            _valuesChosen = ReplayValues.Ordered(chosen, _choices);
            _valuesVersion++;
            string cfg = ReplayValues.Join(_valuesChosen);
            if (_valuesCfg.Value != cfg) _valuesCfg.Value = cfg;
            for (int k = 0; k < _choices.Count; k++) _choiceOn[k] = _valuesChosen.Contains(_choices[k]);
            Ctx.Log.LogInfo("Recording: replay bar values " + what + " (" + _valuesChosen.Count + " shown).");
        }
    }
}
