using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Replays that show what happened (docs/run-audit-and-replays.md part
    // 2; author, 2026-10-03: in game first).
    //
    // Recording - every timed run, run mode or not: what the runner did
    // goes on the run's event track (`e|` lines, Data/RunEvent) at its
    // time and place, and each structure placed / finished on its
    // building track (`b|`, Data/RunBuilding). Sources, all already
    // watched:
    //   Ctx.Events     caves, clothing, passengers, ropes, keycard doors,
    //                  the endgame, and the game's event bus (built,
    //                  crafted, used, kills, hits, trees, bombs, sleep,
    //                  story, endgame area) and rides - the general names
    //                  only (Data/ReplayMarks.KindFor)
    //   AuditWatch     the pause menu (PauseOpen / PauseToggles)
    //   DeathHooks     deaths (a counter)
    //   Game/BuildWatch  blueprints placed and structures finished, with
    //                  their place, rotation and box
    //
    // Playback - the comparison run (the ghost's): its buildings from their
    // time on as the game's models (Game/ReplayBuildings; a box for a kind
    // without one), a marker at each interaction
    // along its line (behind the ghost in full colour, ahead faded), and
    // a label over the markers nearest the camera (Game/ReplayDraw; the
    // labels in DrawScreen from cached text: markers at one spot share one
    // label, "Crafted: Bomb x2" a line, and labels that would overlap on
    // screen stack upwards - Data/ReplayLabels). Idle (no run going) it shows
    // the whole run's end state. Runs tab: "Replay shows: buildings /
    // interaction markers" (persisted).
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private const float LabelPickEvery = 0.2f;

        private ConfigEntry<bool> _replayBuildingsCfg, _replayMarkersCfg;
        private ReplayBehaviour _replay;
        private readonly ReplayBuildings _buildings = new ReplayBuildings();
        private float _nextBuildingsTry;
        private string _buildingsWhy;
        private Attempt _replaySource;
        private string[] _markerLabels = new string[0];

        private readonly int[] _labelIdx = new int[ReplayMarks.MaxLabels];
        private readonly float[] _labelDist = new float[ReplayMarks.MaxLabels];
        // Per label (a group of markers at one spot, Data/ReplayLabels).
        private readonly int[] _groupOf = new int[ReplayMarks.MaxLabels];
        private readonly int[] _groupFirst = new int[ReplayMarks.MaxLabels];
        private readonly GUIContent[] _labelText = NewContents(ReplayMarks.MaxLabels);
        private readonly Vector3[] _labelPos = new Vector3[ReplayMarks.MaxLabels];
        private readonly float[] _labelW = new float[ReplayMarks.MaxLabels];
        private readonly float[] _labelH = new float[ReplayMarks.MaxLabels];
        private int _labelCount;
        // The last pick, so the texts are rebuilt only when it changes.
        private readonly int[] _pickedIdx = new int[ReplayMarks.MaxLabels];
        private int _pickedCount = -1;
        // Screen boxes, per repaint (no allocation).
        private readonly float[] _boxX = new float[ReplayMarks.MaxLabels];
        private readonly float[] _boxTop = new float[ReplayMarks.MaxLabels];
        private readonly bool[] _boxShown = new bool[ReplayMarks.MaxLabels];
        private float _nextLabelPick;
        private GUIStyle _labelStyle, _labelShadow;

        // Recording state, per recorder: the timed run's and a recording's (T-0344).
        private sealed class WatchState
        {
            public int Deaths, Pauses, Captures;
            public bool Paused;
            public float PausedAt;

            public void Sync()
            {
                Deaths = DeathHooks.Deaths;
                Captures = WorldEvents.Captures;
                Pauses = AuditWatch.PauseToggles;
                Paused = AuditWatch.PauseOpen;
                PausedAt = Time.unscaledTime;
            }
        }
        private readonly WatchState _runWatch = new WatchState(), _takeWatch = new WatchState();

        private readonly GUIContent _replayText = new GUIContent("");
        private readonly GUIContent _replayBuildText = new GUIContent("");
        private int _replayKeyEvents = -2, _replayKeyBuildings = -2, _replayKeyWatch = -1;

        private static GUIContent[] NewContents(int n)
        {
            GUIContent[] c = new GUIContent[n];
            for (int i = 0; i < n; i++) c[i] = new GUIContent("");
            return c;
        }

        private void InitReplay(ModuleContext ctx)
        {
            _replayBuildingsCfg = ctx.Config.Bind("Runs", "ReplayBuildings", true,
                "Replays: draw the comparison run's buildings (placed blueprints and finished structures).");
            _replayMarkersCfg = ctx.Config.Bind("Runs", "ReplayMarkers", true,
                "Replays: a marker at each thing the comparison run did (crafted, ate, kills, rides, pause ...), labelled when near.");
            _replay = _lineHost.AddComponent<ReplayBehaviour>();
            BuildWatch.Install(ctx.Log, OverlayPlugin.PluginGuid);
            InitReplayActors(ctx);
            InitReplaySky(ctx);
            InitReplayProps(ctx);
        }

        private void ShutdownReplay()
        {
            BuildWatch.Uninstall();
            EndReplayActors();
            EndReplaySky();
            EndReplayProps();
            ActorReplica.Forget();   // materials can unload with a scene, also after a run with bodies alone
            _buildings.Clear();
        }

        // --- recording -----------------------------------------------------------

        /// The clock just started (or resumed): the tracks start empty.
        private void ReplayRunStarted()
        {
            if (_take.State != RunRecorder.RunState.Running) BuildWatch.Reset();   // a recording going keeps its pending ones
            _runWatch.Sync();
        }

        /// One of Ctx.Events as it is evaluated (before the occurrence
        /// gate: a companion name is the one that carries the detail).
        private void RecordReplayEvent(int at, Vector3 pos)
        {
            RecordReplayEvent(_timer.Run.Recorder, at, pos);
        }

        /// The same into `rec` (the timed run's recorder or a recording's).
        private void RecordReplayEvent(RunRecorder rec, int at, Vector3 pos)
        {
            if (rec.State != RunRecorder.RunState.Running) return;
            string text;
            string detail = Ctx.Events.DetailAt(at);
            string kind = ReplayMarks.KindFor(Ctx.Events.NameAt(at), detail, out text);
            if (kind == null) return;
            if ((kind == WorldEvents.CaveEnter || kind == WorldEvents.CaveExit) && !string.IsNullOrEmpty(detail))
                text = WorldEvents.CaveLabel(detail) ?? detail;
            if (kind == RunAudit.Built) text = BuildWatch.FinishedName(text);   // a dock is Stairs to the game (T-1170)
            rec.RecordEvent(kind, text, pos);
        }

        /// Every frame, before Tick's early returns: the sources that are
        /// not Ctx.Events, into the timed run and a recording (T-0344).
        private void TickReplayRecording()
        {
            bool running = _timer.Run.Recorder.State == RunRecorder.RunState.Running && _timer.Segment != null;
            bool taking = _take.State == RunRecorder.RunState.Running;
            BuildWatch.Recording = running || taking;
            if (!running && !taking)
            {
                BuildWatch.Forget();
                _runWatch.Sync();
                _takeWatch.Sync();
                return;
            }

            Vector3 pos = PlayerPosition();
            BuildWatch.Tick();
            for (int i = 0; i < BuildWatch.Pending.Count; i++)
            {
                if (running) _timer.Run.Recorder.RecordBuilding(BuildWatch.Pending[i]);
                if (taking) _take.RecordBuilding(BuildWatch.Pending[i]);
            }
            BuildWatch.Pending.Clear();
            WatchInto(_timer.Run.Recorder, running, _runWatch, pos);
            WatchInto(_take, taking, _takeWatch, pos);
        }

        private static void WatchInto(RunRecorder rec, bool on, WatchState w, Vector3 pos)
        {
            if (!on) { w.Sync(); return; }
            if (DeathHooks.Deaths != w.Deaths)
            {
                w.Deaths = DeathHooks.Deaths;
                rec.RecordEvent(RunAudit.Death, null, pos);
            }
            if (WorldEvents.Captures != w.Captures)
            {
                // No event of the game's, so no split: the track alone says where the runner woke (T-2297).
                w.Captures = WorldEvents.Captures;
                if (WorldEvents.CapturedFrom != null) rec.RecordEvent(WorldEvents.CaveExit, WorldEvents.CaveLabel(WorldEvents.CapturedFrom), pos);
                rec.RecordEvent(WorldEvents.CaveEnter, WorldEvents.CaveLabel(ReplayWorld.CaptureCave), pos);
            }

            if (AuditWatch.PauseToggles != w.Pauses)
            {
                w.Pauses = AuditWatch.PauseToggles;
                bool open = AuditWatch.PauseOpen;
                if (open != w.Paused)
                {
                    w.Paused = open;
                    if (open)
                    {
                        w.PausedAt = Time.unscaledTime;
                        rec.RecordEvent(RunAudit.PauseOpen, null, pos);
                    }
                    else
                        rec.RecordEvent(RunAudit.PauseClose, "open " + (Time.unscaledTime - w.PausedAt).ToString("0.0") + " s", pos);
                }
            }
        }

        // --- playback --------------------------------------------------------------

        private void UpdateReplay()
        {
            if (_replay == null) return;
            bool wanted = _replayBuildingsCfg.Value || _replayMarkersCfg.Value;
            // The recording while it is watched (T-0344), else the comparison run.
            Attempt src = Watched;
            // Views off: the comparison run's markers and buildings go, as its line does; a replay's stay (T-1252).
            bool visible = wanted && (ViewsOn || _camOn) && src != null &&
                           (_watchTake || (Enabled && (_practice == null || ReferenceEquals(_practice.SelectedSegment, _timer.Segment))));
            if (!visible) { ClearReplay(); return; }

            if (!ReferenceEquals(_replaySource, src))
            {
                _replaySource = src;
                _replay.SetSource(src);
                int n = src.Events.Count;
                if (_markerLabels.Length < n) _markerLabels = new string[n];
                for (int i = 0; i < n; i++) _markerLabels[i] = ReplayMarks.Label(src.Events[i]);
                _labelCount = 0;
                _pickedCount = -1;
                _nextLabelPick = 0f;
            }

            // The replay camera's clock is the replay time while it plays.
            bool running = _timer.Run.Recorder.State == RunRecorder.RunState.Running || _camOn;
            float upTo = ReplayMarks.ShownUpTo(running, _camOn ? _clock.T : _timer.Run.Recorder.Elapsed);
            _replay.UpTo = upTo;
            _replay.MarkersPassed = running ? ReplayMarks.UpTo(src.Events, upTo) : int.MaxValue;
            _replay.ShowBuildings = _replayBuildingsCfg.Value;
            _replay.ShowMarkers = _replayMarkersCfg.Value;
            _replay.Opacity = ReplayOpacity;
            UpdateBuildings(src, upTo);

            if (!_replayMarkersCfg.Value) { _labelCount = 0; _pickedCount = -1; return; }
            if (Time.unscaledTime < _nextLabelPick) return;
            _nextLabelPick = Time.unscaledTime + LabelPickEvery;

            Camera cam = DrawTarget.View();
            Vector3 viewer = cam != null ? cam.transform.position : PlayerPosition();
            int count = ReplayMarks.Nearest(src.Events, src.Events.Count, viewer, ReplayMarks.LabelRadius, _labelIdx, _labelDist);
            if (SamePick(count)) return;

            int groups = ReplayLabels.Group(src.Events, _labelIdx, count, ReplayLabels.SameSpot, _groupOf, _groupFirst);
            for (int g = 0; g < groups; g++)
            {
                int lines, longest;
                _labelText[g].text = ReplayLabels.Text(_markerLabels, _labelIdx, _groupOf, count, g, ReplayLabels.MaxLines, out lines, out longest);
                _labelW[g] = ReplayLabels.Width(longest) * _labelS;
                _labelH[g] = ReplayLabels.Height(lines) * _labelS;
                Vector3 p = src.Events[_labelIdx[_groupFirst[g]]].P;
                _labelPos[g] = new Vector3(p.x, p.y + ReplayBehaviour.MarkerHeight + 0.4f, p.z);
            }
            _labelCount = groups;
        }

        /// The buildings as models. Made for the whole run at once, when a
        /// replay starts or between runs: in a live run a comparison that
        /// changed (an online run finished downloading) keeps its boxes until
        /// the run ends.
        private void UpdateBuildings(Attempt src, float upTo)
        {
            bool live = !_camOn && _timer.Run.Recorder.State == RunRecorder.RunState.Running;
            bool ready = _buildings.IsFor(src);
            if (!_replayBuildingsCfg.Value)
            {
                if (live) _buildings.Hide(); else _buildings.Clear();
                return;
            }
            if (!ready && !live && !GameLoading.Now && Time.unscaledTime >= _nextBuildingsTry)
            {
                string why;
                ready = _buildings.Set(src, Ctx.Log, out why);
                if (!ready)
                {
                    _nextBuildingsTry = Time.unscaledTime + 5f;
                    if (_buildingsWhy != why) { _buildingsWhy = why; Ctx.Log.LogInfo("Replay: buildings stay boxes for now (" + why + ")."); }
                }
            }
            _replay.Modelled = ready ? _buildings.Modelled : null;
            if (_camOn && _sceneStage.IsFor(src)) _replay.Modelled = _sceneStage.Modelled(_replay.Modelled);
            if (ready) _buildings.Show(upTo, ReplayOpacity, _camOn); else _buildings.Hide();
        }

        /// The pick is the one already labelled (same markers, same order).
        private bool SamePick(int count)
        {
            bool same = count == _pickedCount;
            for (int k = 0; same && k < count; k++) same = _pickedIdx[k] == _labelIdx[k];
            if (same) return true;
            for (int k = 0; k < count; k++) _pickedIdx[k] = _labelIdx[k];
            _pickedCount = count;
            return false;
        }

        private void ClearReplay()
        {
            _buildings.Hide();
            _labelCount = 0;
            _pickedCount = -1;
            if (_replaySource == null || _replay == null) return;
            _replaySource = null;
            _replay.SetSource(null);
        }

        // The size of every label in the world (these, the checkpoints', the lines' names): ReplayLabels.Scale.
        private float _labelS = 1f;
        private int _labelsFor;

        private int LabelPx { get { return Mathf.RoundToInt(ReplayLabels.TextPx * _labelS); } }

        /// From DrawScreen: another screen height sizes the labels again and measures them afresh.
        private void FitLabels()
        {
            if (Screen.height == _labelsFor) return;
            _labelsFor = Screen.height;
            _labelS = ReplayLabels.Scale(_labelsFor);
            _pickedCount = -1;   // the boxes, at the next pick
            if (_labelStyle != null) { _labelStyle.fontSize = LabelPx; _labelShadow.fontSize = LabelPx; }
            if (_markStyle != null) SizeMarkStyle();
            if (_xStyle != null) { _xStyle.fontSize = LabelPx; _xShadow.fontSize = LabelPx; }
            for (int i = 0; i < _markTW.Length; i++) _markTW[i] = -1f;
            for (int i = 0; i < _xTagW.Length; i++) _xTagW[i] = -1f;
            _xPickW = -1f;
        }

        // The labels' dark copy: 1 px down and right at 1080p.
        private float LabelShadow { get { return Mathf.Round(_labelS); } }

        /// From DrawScreen: the labels over the nearest markers. Repaint
        /// only; text cached in UpdateReplay.
        private void DrawReplayLabels()
        {
            if (_labelCount == 0 || DrawTarget.Covered) return;
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            Camera cam = DrawTarget.View();
            if (cam == null) return;
            if (_labelStyle == null)
            {
                _labelStyle = UiKit.Style(GUI.skin.label);
                _labelStyle.alignment = TextAnchor.LowerCenter;
                _labelStyle.fontSize = LabelPx;
                _labelStyle.wordWrap = false;
                _labelStyle.clipping = TextClipping.Overflow;
                _labelStyle.padding = new RectOffset(0, 0, 0, 0);
                _labelStyle.normal.textColor = Color.white;
                _labelShadow = UiKit.Style(_labelStyle);
                _labelShadow.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            }
            // Each label's box sits on its marker; one that would cover a
            // nearer one moves up above it (the nearest come first).
            for (int k = 0; k < _labelCount; k++)
            {
                Vector3 sp = cam.WorldToScreenPoint(_labelPos[k]);
                _boxShown[k] = sp.z > 0f;
                _boxX[k] = sp.x;
                _boxTop[k] = Screen.height - sp.y - _labelH[k];
            }
            ReplayLabels.Stack(_boxX, _boxTop, _labelW, _labelH, _boxShown, _labelCount, ReplayLabels.Gap * _labelS);
            for (int k = 0; k < _labelCount; k++)
            {
                if (!_boxShown[k]) continue;
                // Drawn wider than the estimate, centred: never clipped.
                float w = _labelW[k] + 160f * _labelS;
                Rect r = new Rect(_boxX[k] - w * 0.5f, _boxTop[k], w, _labelH[k]);
                WinPx.Label(new Rect(r.x + LabelShadow, r.y + LabelShadow, r.width, r.height), _labelText[k], _labelShadow);
                WinPx.Label(r, _labelText[k], _labelStyle);
            }
        }

        // --- the Runs tab ------------------------------------------------------------

        // From RefreshTabText's throttled part; rebuilt when it changes.
        private void RefreshReplayText()
        {
            Attempt a = _timer.ReferenceAttempt;
            int ev = a != null ? a.Events.Count : -1;
            int bu = a != null ? a.Buildings.Count : -1;
            bool watchOk = BuildWatch.Status.StartsWith("watching") && !BuildWatch.Status.Contains("not found");
            if (ev == _replayKeyEvents && bu == _replayKeyBuildings && (watchOk ? 1 : 0) == _replayKeyWatch) return;
            _replayKeyEvents = ev;
            _replayKeyBuildings = bu;
            _replayKeyWatch = watchOk ? 1 : 0;

            string text;
            if (a == null) text = "";
            else if (ev == 0 && bu == 0)
                text = "The comparison run has no interactions or buildings recorded (runs before this version keep none, or nothing happened).";
            else
                text = "Comparison run: " + ev + (ev == 1 ? " interaction" : " interactions") + ", " +
                       bu + (bu == 1 ? " building" : " buildings") + " - labels show within " + ReplayMarks.LabelRadius.ToString("0") + " m.";
            _replayText.text = text;
            _replayBuildText.text = watchOk ? "" : "Buildings: " + BuildWatch.Status + ".";   // the Buildings row's hint, not the Events row's
        }

    }
}
