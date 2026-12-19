using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ParitySampler
{
    // ------------------------------------------------------------------
    // T-0533's read-only parity sampler (tasks/notes/T-0533.md, "Sampler").
    // Dev only, never shipped. It never sets, never calls a game method
    // (except the IL-proved getters in Allowed.cs and its named actions -
    // round 3: "die", asked for by action.txt), never adds a component to a
    // game object, applies no Harmony patch and has no input hook: its own
    // Update polls.
    //
    // A sample = one game load: Scene.FinishGameLoad false -> true opens
    // config/ParitySampler/<side>/<utc>-<path>-s<n>-L<k>.jsonl with a header,
    // then light records every 1 s and heavy ones at load +5 s, +35 s and
    // every 60 s after, plus +5 s after a cave flag change or a save.
    // Events (scenes, cave, death, save, label) go in as they happen.
    // config/ParitySampler/path.txt (line 1 path id, line 2 sample n) names
    // the next sample; label.txt (any text) asks for a labelled heavy now.
    // state.txt (rewritten every 1 s: scene, loaded, since_load, heavies,
    // file) tells scripts/parity-drive.py where the game is - no bridge.
    //
    // The anchor (T-0614). By default a sample's seconds count in real time
    // from the frame FinishGameLoad is seen true. That frame is not one
    // place in the world's own time: the load before it takes another
    // number of game seconds on each side (the tool loads faster), and
    // everything the level starts on its own clock (the cannibal families)
    // is then read at another point of its course. anchor.txt (one number,
    // seconds of Time.timeSinceLevelLoad) moves a sample's second 0 to that
    // game time since the level load, and its lights and heavies are timed
    // on that clock. Every record carries tsl either way, and the first 20 s
    // of a sample log each change of the family / cannibal counts ("spawn").
    // ------------------------------------------------------------------
    [BepInPlugin(Guid, "ParitySampler", Version)]
    public sealed class SamplerPlugin : BaseUnityPlugin
    {
        public const string Guid = "com.deter.paritysampler";
        public const string Version = "0.3.0";
        private const int Schema = 1;
        private const string ToolGuid = "com.deter.forestoverlay";

        private readonly SampleFile _file = new SampleFile();
        private readonly UnityLog _unityLog = new UnityLog();
        private string _root;
        private string _side = "?";
        private bool _ready;

        // sample state
        private bool _loaded;
        private float _loadAt;
        private float _loadStart = -1f;
        private int _loadIndex;
        private int _seq;
        private float _nextLight;
        private float _nextPeriodic;
        private readonly List<float> _heavyAt = new List<float>();
        private readonly List<string> _heavyWhy = new List<string>();
        private bool? _cave;
        private bool? _dead;

        // T-0614: the sample's clock. _anchor < 0 = real time from FinishGameLoad;
        // else second 0 is Time.timeSinceLevelLoad == _anchor (anchor.txt).
        private float _anchor = -1f;
        private string _spawnLast;
        private const float SpawnTraceSeconds = 20f;

        // P12 (T-0771): the plane and control in a new game. The plane can begin
        // before FinishGameLoad opens the sample, so its edge is kept until then.
        private bool _plane;               // Clock.planecrash as last read
        private bool _planePending;        // seen, its event not written yet
        private DateTime _planeUtc;
        private float _planeAt = -1f;      // realtime the plane was seen; -1 = none this load
        private bool _control;             // control reached in this load
        private float _nextSlow;

        // frames since the last light record
        private int _frames;
        private double _dtSum;
        private float _dtMax;
        private readonly int[] _dtHist = new int[8];
        private static readonly float[] DtEdges = { 0.010f, 0.017f, 0.025f, 0.034f, 0.050f, 0.100f, 0.250f };

        // saves
        private readonly Dictionary<string, DateTime> _resume = new Dictionary<string, DateTime>();
        private string _lastError;

        private void Awake()
        {
            try
            {
                _root = Path.Combine(Paths.ConfigPath, "ParitySampler");
                Directory.CreateDirectory(_root);
                ClassInit.SelfTest();
                Logger.LogInfo("ParitySampler: cctor check " + (ClassInit.Ok ? "ON" : "OFF") + " - " + ClassInit.Report);
                ClassInit.BaseProbe();
                Logger.LogInfo("ParitySampler: base-class probe - " + ClassInit.BaseReport);
                GameRefs.Bind();
                if (GameRefs.Missing.Length > 0) Logger.LogWarning("ParitySampler: not found: " + GameRefs.Missing);
                _unityLog.Attach();
                SceneManager.sceneLoaded += OnSceneLoaded;
                SceneManager.sceneUnloaded += OnSceneUnloaded;
                SceneManager.activeSceneChanged += OnActiveScene;
                ScanResume(false);
                _ready = true;
            }
            catch (Exception ex)
            {
                Logger.LogError("ParitySampler: start failed: " + ex);
            }
        }

        private void OnDestroy()
        {
            try
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                SceneManager.sceneUnloaded -= OnSceneUnloaded;
                SceneManager.activeSceneChanged -= OnActiveScene;
                _unityLog.Detach();
                _file.Close();
            }
            catch (Exception) { }
        }

        private void OnApplicationQuit()
        {
            try { Event("quit", null); _file.Close(); } catch (Exception) { }
        }

        // ---------------------------------------------------------- triggers
        private void Update()
        {
            if (!_ready) return;
            try
            {
                CountFrame(UnityEngine.Time.unscaledDeltaTime);
                Poll();
            }
            catch (Exception ex)
            {
                if (ex.Message != _lastError) Logger.LogWarning("ParitySampler: " + ex);
                _lastError = ex.Message;
            }
        }

        private void Poll()
        {
            float now = UnityEngine.Time.realtimeSinceStartup;
            object fin = GameRefs.Get(GameRefs.FinishGameLoad);
            bool finished = fin is bool && (bool)fin;

            if (finished && !_loaded) BeginSample(now);
            else if (!finished && _loaded)
            {
                Event("unload", null);
                EndSample();
                // An in-game reload starts its load here; an exit to the title does not
                // (the title's ClearStaticVars clears FinishGameLoad after the title is up:
                // the next load starts at the first scene event after it).
                _loadStart = SceneManager.GetActiveScene().name == "TitleScene" ? -1f : now;
            }

            if (now >= _nextSlow)
            {
                _nextSlow = now + 1f;
                ScanResume(true);
                CheckLabel();
                CheckAction();
                WriteState(now);
            }
            WatchPlane(now);
            if (!_loaded) return;

            WatchFlags(now);
            WatchControl(now);
            WatchSpawns(now);

            float clock = Clock(now);
            if (clock >= _nextLight)
            {
                _nextLight = Math.Max(_nextLight + 1f, clock + 0.5f);
                WriteLight(now);
            }
            if (clock >= _nextPeriodic)
            {
                _nextPeriodic += 60f;
                WriteHeavy("periodic", now);
            }
            for (int i = 0; i < _heavyAt.Count; i++)
            {
                if (clock < _heavyAt[i]) continue;
                string why = _heavyWhy[i];
                _heavyAt.RemoveAt(i);
                _heavyWhy.RemoveAt(i);
                WriteHeavy(why, now);
                break;   // at most one heavy a frame
            }
        }

        /// The sample's clock for a real time `now`: real time, or with an
        /// anchor the game time since the level load (this frame's).
        private float Clock(float now)
        {
            return _anchor >= 0f ? UnityEngine.Time.timeSinceLevelLoad : now;
        }

        // T-0614: each change of the family / cannibal counts in a sample's first
        // seconds, stamped (tsl): when the world's own start happens, whatever
        // the sample's second 0 is. Fields of mutantController only.
        private void WatchSpawns(float now)
        {
            float since = Clock(now) - _loadAt;
            if (since > SpawnTraceSeconds || since < -1f) return;   // < -1: the level's clock began again (the next scene)
            object mc = GameRefs.Get(GameRefs.MutantControler);
            if (Snapshots.IsDestroyed(mc)) return;
            int cannibals = Allowed.BclCount(Values.Field(mc, "activeCannibals"));
            if (cannibals < 0) return;   // no controller to read (the scene is going)
            string s = "cannibals=" + cannibals +
                       " skinny_spawns=" + Allowed.BclCount(Values.Field(mc, "allSkinnySpawns")) +
                       " world_spawns=" + Allowed.BclCount(Values.Field(mc, "allWorldSpawns")) +
                       " sleeping_spawns=" + Allowed.BclCount(Values.Field(mc, "allSleepingSpawns"));
            if (s == _spawnLast) return;
            _spawnLast = s;
            Event("spawn", s);
        }

        private void WatchFlags(float now)
        {
            object area = GameRefs.Get(GameRefs.ActiveAreaInfo);
            object cave = Snapshots.IsDestroyed(area) ? null : Values.Field(area, "_isInCaves");
            if (cave is bool)
            {
                bool c = (bool)cave;
                if (_cave.HasValue && _cave.Value != c)
                {
                    Event("cave", c ? "in" : "out");
                    WriteLight(now);
                    Schedule(Clock(now) + 5f, c ? "cave_in+5" : "cave_out+5");
                }
                _cave = c;
            }
            object stats = GameRefs.Get(GameRefs.Stats);
            object dead = Snapshots.IsDestroyed(stats) ? null : Values.Field(stats, "Dead");
            if (dead is bool)
            {
                bool d = (bool)dead;
                if (_dead.HasValue && _dead.Value != d)
                {
                    Event("dead", d ? "true" : "false");
                    WriteLight(now);
                }
                _dead = d;
            }
        }

        // Clock.planecrash false -> true: a new game's plane began (its site is
        // drawn that frame, read again at control).
        private void WatchPlane(float now)
        {
            object pc = GameRefs.Get(GameRefs.ClockPlanecrash);
            bool p = pc is bool && (bool)pc;
            if (p && !_plane)
            {
                _planePending = true;
                _planeUtc = DateTime.UtcNow;
                _planeAt = now;
                _control = false;
            }
            _plane = p;
            if (_planePending && _loaded) WritePlane();
        }

        private void WritePlane()
        {
            _planePending = false;
            Event("planecrash", "site=" + SiteText() + " utc=" + _planeUtc.ToString("o") +
                                " unix=" + (long)Math.Round((_planeUtc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds));
        }

        private static string SiteText()
        {
            object site = GameRefs.Get(GameRefs.CrashSite);
            return site == null ? "?" : Convert.ToString(site, System.Globalization.CultureInfo.InvariantCulture);
        }

        // The first frame LocalPlayer.FpCharacter is enabled after the plane in
        // this load: P12's anchor (tasks/notes/T-0533.md, P12 *The compare
        // rule* 2). Heavies at control +5 / +35 s; the clocks at control in the
        // event (tsl, the day's TimeOfDay) as the rule's fields of their own.
        private void WatchControl(float now)
        {
            if (_control || _planeAt < 0f) return;
            object fp = GameRefs.Get(GameRefs.FpCharacter);
            Behaviour b = Snapshots.IsDestroyed(fp) ? null : fp as Behaviour;
            if (b == null || !b.enabled) return;
            _control = true;
            object atmos = GameRefs.Get(GameRefs.Atmosphere);
            object tod = Snapshots.IsDestroyed(atmos) ? null : Values.Field(atmos, "TimeOfDay");
            System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
            Event("control", "site=" + SiteText() +
                             " since_plane=" + (now - _planeAt).ToString("0.000", inv) +
                             " tsl=" + UnityEngine.Time.timeSinceLevelLoad.ToString("0.000", inv) +
                             " time_of_day=" + (tod == null ? "?" : Convert.ToString(tod, inv)));
            WriteLight(now);
            Schedule(Clock(now) + 5f, "control+5");
            Schedule(Clock(now) + 35f, "control+35");
        }

        private void Schedule(float at, string why)
        {
            _heavyAt.Add(at);
            _heavyWhy.Add(why);
        }

        private void OnSceneLoaded(Scene s, LoadSceneMode mode)
        {
            SceneEvent("scene_loaded", s.name + " " + mode);
        }

        private void OnSceneUnloaded(Scene s)
        {
            SceneEvent("scene_unloaded", s.name);
        }

        private void OnActiveScene(Scene from, Scene to)
        {
            SceneEvent("active_scene", from.name + " -> " + to.name);
        }

        private void SceneEvent(string what, string detail)
        {
            try
            {
                // A load starts at the first scene event after the title is up
                // (the title's own unload included); the title loading resets it.
                if (!_loaded)
                {
                    bool titleUp = (what == "active_scene" && detail.EndsWith("-> TitleScene", StringComparison.Ordinal)) ||
                                   (what == "scene_loaded" && detail.StartsWith("TitleScene", StringComparison.Ordinal));
                    if (titleUp) { _loadStart = -1f; _planeAt = -1f; _planePending = false; _control = false; }   // a plane from a load that never finished
                    else if (_loadStart < 0f) _loadStart = UnityEngine.Time.realtimeSinceStartup;
                }
                Event(what, detail);
            }
            catch (Exception) { }
        }

        // ---------------------------------------------------------- samples
        private void BeginSample(float now)
        {
            _loaded = true;
            _anchor = ReadAnchor();
            // with an anchor `now` is the sample's clock from here on: the game time since the level load
            if (_anchor >= 0f) now = _anchor;
            _loadAt = now;
            _spawnLast = null;
            _loadIndex++;
            _side = Chainloader.PluginInfos.ContainsKey(ToolGuid) ? "tool" : "vanilla";
            string pathId = "manual";
            int sampleN = 0;
            string pathFile = Path.Combine(_root, "path.txt");
            if (File.Exists(pathFile))
            {
                string[] lines = File.ReadAllLines(pathFile);
                if (lines.Length > 0 && lines[0].Trim().Length > 0) pathId = Safe(lines[0].Trim());
                if (lines.Length > 1) int.TryParse(lines[1].Trim(), out sampleN);
            }
            string dir = Path.Combine(_root, _side);
            Directory.CreateDirectory(dir);
            if (sampleN <= 0) sampleN = Directory.GetFiles(dir, "*-" + pathId + "-s*.jsonl").Length + 1;
            string name = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + pathId + "-s" + sampleN + "-L" + _loadIndex + ".jsonl";

            _unityLog.NewSample();
            _cave = null;
            _dead = null;
            _heavies = 0;
            _heavyAt.Clear();
            _heavyWhy.Clear();
            Schedule(now + 5f, "load+5");
            Schedule(now + 35f, "load+35");
            _nextPeriodic = now + 95f;
            _nextLight = now;
            float loadS = _loadStart >= 0f ? UnityEngine.Time.realtimeSinceStartup - _loadStart : -1f;
            _loadStart = -1f;

            _file.Open(Path.Combine(dir, name), Header(pathId, sampleN, loadS));
            Logger.LogInfo("ParitySampler: sample " + name + " (" + _side + ", load " + _loadIndex + ").");
        }

        /// anchor.txt: seconds of Time.timeSinceLevelLoad that are a sample's second 0
        /// (-1 = no file, or not a number >= 0: real time from FinishGameLoad).
        private float ReadAnchor()
        {
            try
            {
                string f = Path.Combine(_root, "anchor.txt");
                if (!File.Exists(f)) return -1f;
                float a;
                if (float.TryParse(File.ReadAllText(f).Trim(), System.Globalization.NumberStyles.Float,
                                   System.Globalization.CultureInfo.InvariantCulture, out a) && a >= 0f) return a;
            }
            catch (Exception) { }
            return -1f;
        }

        private void EndSample()
        {
            _loaded = false;
            _planeAt = -1f;
            _control = false;
            if (_file.IsOpen) Logger.LogInfo("ParitySampler: sample closed, " + _file.Lines + " line(s).");
            _file.Close();
        }

        private void WriteLight(float now)
        {
            Json j = new Json();
            j.Obj().KV("type", "light");
            Stamp(j, now);
            Snapshots.Light(j);
            j.Key("frames").Obj().KV("n", _frames).KV("mean_ms", _frames > 0 ? _dtSum / _frames * 1000.0 : 0.0)
                .KV("max_ms", _dtMax * 1000f).Key("hist").Arr();
            for (int i = 0; i < _dtHist.Length; i++) j.Int(_dtHist[i]);
            j.EndArr().EndObj();
            ResetFrames();
            j.KV("mem", GC.GetTotalMemory(false));
            j.Key("errors_new");
            _unityLog.WriteFresh(j);
            j.EndObj();
            _file.Line(j.ToString());
        }

        private void WriteHeavy(string why, float now)
        {
            Stopwatch sw = Stopwatch.StartNew();
            string seq = "h" + (++_seq);
            _heavies++;
            Json j = new Json();
            j.Obj().KV("type", "heavy").KV("seq", seq).KV("reason", why);
            Stamp(j, now);
            Snapshots.Heavy(j);
            j.Key("errors_total");
            _unityLog.WriteTotal(j);
            j.KV("mem", GC.GetTotalMemory(false));
            long mainMs = sw.ElapsedMilliseconds;
            j.KV("cost_main_ms", mainMs);
            j.EndObj();
            _file.Line(j.ToString());

            int read = 0, gated = 0;
            Statics.Write(_file, seq, ref read, ref gated);
            sw.Stop();
            Json c = new Json();
            c.Obj().KV("type", "heavy_cost").KV("seq", seq).KV("main_ms", mainMs).KV("total_ms", sw.ElapsedMilliseconds)
                .KV("statics_read", read).KV("types_gated", gated).KV("types_with_statics", Statics.TypeCount).EndObj();
            _file.Line(c.ToString());
        }

        private void Event(string what, string detail)
        {
            Json j = new Json();
            j.Obj().KV("type", "event").KV("what", what).KV("detail", detail);
            Stamp(j, UnityEngine.Time.realtimeSinceStartup);
            j.EndObj();
            _file.Line(j.ToString());
        }

        private void Stamp(Json j, float now)
        {
            j.KV("t", now).KV("since_load", _loaded ? Clock(now) - _loadAt : -1f).KV("frame", UnityEngine.Time.frameCount)
                .KV("game_time", UnityEngine.Time.time).KV("timeScale", UnityEngine.Time.timeScale)
                .KV("tsl", UnityEngine.Time.timeSinceLevelLoad);
        }

        private void CountFrame(float dt)
        {
            _frames++;
            _dtSum += dt;
            if (dt > _dtMax) _dtMax = dt;
            int b = 0;
            while (b < DtEdges.Length && dt >= DtEdges[b]) b++;
            _dtHist[b]++;
        }

        private void ResetFrames()
        {
            _frames = 0;
            _dtSum = 0;
            _dtMax = 0;
            for (int i = 0; i < _dtHist.Length; i++) _dtHist[i] = 0;
        }

        // ---------------------------------------------------------- saves, labels
        private void ScanResume(bool report)
        {
            string root = Application.persistentDataPath;
            if (!Directory.Exists(root)) return;
            foreach (string user in Directory.GetDirectories(root))
            {
                string sp = Path.Combine(user, "SinglePlayer");
                if (!Directory.Exists(sp)) continue;
                foreach (string slot in Directory.GetDirectories(sp))
                {
                    string f = Path.Combine(slot, "__RESUME__");
                    if (!File.Exists(f)) continue;
                    DateTime w = File.GetLastWriteTimeUtc(f);
                    DateTime old;
                    bool known = _resume.TryGetValue(f, out old);
                    _resume[f] = w;
                    if (report && (!known || old != w))
                    {
                        Event("save", Rel(root, f) + " " + Sha(f) + " " + w.ToString("o"));
                        if (_loaded) Schedule(Clock(UnityEngine.Time.realtimeSinceStartup) + 5f, "save+5");
                    }
                }
            }
        }

        private int _heavies;

        /// The driver's view (key=value lines): the active scene, whether a
        /// sample is open, seconds since its load, heavies written in it, its file.
        private void WriteState(float now)
        {
            try
            {
                string text = "scene=" + SceneManager.GetActiveScene().name + "\n" +
                              "loaded=" + (_loaded ? "true" : "false") + "\n" +
                              "since_load=" + (_loaded ? (Clock(now) - _loadAt).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : "-1") + "\n" +
                              "heavies=" + _heavies + "\n" +
                              "load_index=" + _loadIndex + "\n" +
                              "file=" + (_file.IsOpen ? Path.GetFileName(_file.Path) : "") + "\n" +
                              "frame=" + UnityEngine.Time.frameCount + "\n" +
                              "planecrash=" + (_planeAt >= 0f ? "true" : "false") + "\n" +
                              "control=" + (_control ? "true" : "false") + "\n";
                string f = Path.Combine(_root, "state.txt");
                File.WriteAllText(f + ".tmp", text);
                if (File.Exists(f)) File.Delete(f);
                File.Move(f + ".tmp", f);
            }
            catch (Exception) { }
        }

        private void CheckLabel()
        {
            string f = Path.Combine(_root, "label.txt");
            if (!File.Exists(f)) return;
            string text = File.ReadAllText(f).Trim();
            File.Delete(f);
            Event("label", text);
            if (_loaded) WriteHeavy("label:" + text, UnityEngine.Time.realtimeSinceStartup);
        }

        /// action.txt (a name from Allowed.ActionNames) - the driver's one way to
        /// make the same thing happen on both sides (T-0533 round 3: "die").
        /// A light record before it; the event says what ran or why not.
        private void CheckAction()
        {
            string f = Path.Combine(_root, "action.txt");
            if (!File.Exists(f)) return;
            string name = File.ReadAllText(f).Trim();
            File.Delete(f);
            float now = UnityEngine.Time.realtimeSinceStartup;
            if (!_loaded)
            {
                Event("action", name + " refused: no game loaded");
                return;
            }
            WriteLight(now);
            string did;
            try { did = Allowed.Action(name, GameRefs.Get(GameRefs.Stats)); }
            catch (Exception ex) { did = "failed: " + (ex.InnerException ?? ex).GetType().Name; }
            Event("action", name + " " + did);
            Logger.LogInfo("ParitySampler: action " + name + " - " + did + ".");
        }

        // ---------------------------------------------------------- header
        private string Header(string pathId, int sampleN, float loadS)
        {
            Json j = new Json();
            j.Obj().KV("type", "header").KV("schema", Schema).KV("sampler", Version).KV("side", _side)
                .KV("path", pathId).KV("sample", sampleN).KV("load_index", _loadIndex)
                .KV("utc", DateTime.UtcNow.ToString("o")).KV("load_s", loadS);
            if (_anchor >= 0f) j.KV("anchor_tsl", _anchor);   // absent = real time from FinishGameLoad
            Stamp(j, UnityEngine.Time.realtimeSinceStartup);

            j.Key("game").Obj().KV("build_id", SteamBuild()).KV("app_version", Application.version)
                .KV("unity", Application.unityVersion).EndObj();

            j.Key("hashes").Obj();
            HashDir(j, Paths.PluginPath, "plugins");
            HashDir(j, Paths.PatcherPluginPath, "patchers");
            HashFile(j, Path.Combine(Paths.ManagedPath, "Assembly-CSharp.dll"), "Managed/Assembly-CSharp.dll");
            HashFile(j, Path.Combine(Paths.ManagedPath, "Assembly-CSharp-firstpass.dll"), "Managed/Assembly-CSharp-firstpass.dll");
            j.EndObj();

            j.Key("plugins").Arr();
            List<string> guids = new List<string>(Chainloader.PluginInfos.Keys);
            guids.Sort(StringComparer.Ordinal);
            for (int i = 0; i < guids.Count; i++)
            {
                PluginInfo p = Chainloader.PluginInfos[guids[i]];
                j.Val(p.Metadata.GUID + " " + p.Metadata.Version + " (" + Path.GetFileName(p.Location) + ")");
            }
            j.EndArr();
            j.Key("patchers").Arr();
            if (Directory.Exists(Paths.PatcherPluginPath))
                foreach (string f in Directory.GetFiles(Paths.PatcherPluginPath, "*.dll", SearchOption.AllDirectories))
                    j.Val(Path.GetFileName(f));
            j.EndArr();

            string err;
            List<string> patches = Allowed.HarmonyPatches(out err);
            int tool = 0;
            for (int i = 0; i < patches.Count; i++)
                if (patches[i].IndexOf("forestoverlay", StringComparison.OrdinalIgnoreCase) >= 0) tool++;
            j.Key("harmony").Obj().KV("n", patches.Count).KV("forestoverlay", tool).KV("error", err).Key("methods").Arr();
            for (int i = 0; i < patches.Count; i++) j.Val(patches[i]);
            j.EndArr().EndObj();

            Preset(j);

            j.Key("cctor_check").Obj().KV("on", ClassInit.Ok).KV("offset", ClassInit.Offset).KV("mask", ClassInit.Mask)
                .KV("report", ClassInit.Report).KV("base_probe", ClassInit.BaseReport)
                .KV("derived_read_inits_base", ClassInit.DerivedReadInitsBase.HasValue ? ClassInit.DerivedReadInitsBase.Value.ToString() : null)
                .EndObj();
            j.Key("read_rules").Obj().Key("game_getters").Arr();
            for (int i = 0; i < Allowed.GameGetterNames.Length; i++) j.Val(Allowed.GameGetterNames[i]);
            j.EndArr().Key("actions").Arr();
            for (int i = 0; i < Allowed.ActionNames.Length; i++) j.Val(Allowed.ActionNames[i]);
            j.EndArr().KV("missing_members", GameRefs.Missing).EndObj();

            j.Key("systems").Obj();
            for (int i = 0; i < Coverage.Systems.Length; i++) j.KV((i + 1).ToString(), Coverage.Systems[i]);
            j.EndObj();
            j.Key("gaps").Arr();
            for (int i = 0; i < Coverage.Gaps.Length; i++) j.Val(Coverage.Gaps[i]);
            j.EndArr();
            j.EndObj();
            return j.ToString();
        }

        private static void Preset(Json j)
        {
            j.Key("preset").Obj();
            object slot = GameRefs.Get(GameRefs.GameSetupSlot);
            object mode = GameRefs.Get(GameRefs.GameSetupMode);
            object user = GameRefs.Get(GameRefs.GameSetupUserId);
            j.KV("slot", slot != null ? slot.ToString() : null).KV("mode", mode != null ? mode.ToString() : null);
            string file = null;
            if (slot != null)
            {
                string root = Application.persistentDataPath;
                string[] users = user is string && ((string)user).Length > 0
                    ? new[] { Path.Combine(root, (string)user) }
                    : (Directory.Exists(root) ? Directory.GetDirectories(root) : new string[0]);
                for (int i = 0; i < users.Length && file == null; i++)
                {
                    string f = Path.Combine(Path.Combine(Path.Combine(users[i], "SinglePlayer"), slot.ToString()), "__RESUME__");
                    if (File.Exists(f)) file = f;
                }
            }
            j.KV("file", file != null ? Rel(Application.persistentDataPath, file) : null);
            j.KV("sha256", file != null ? Sha(file) : null);
            j.KV("mtime", file != null ? File.GetLastWriteTimeUtc(file).ToString("o") : null);
            j.EndObj();
        }

        private static string SteamBuild()
        {
            try
            {
                DirectoryInfo common = Directory.GetParent(Paths.GameRootPath);
                string acf = common != null && common.Parent != null
                    ? Path.Combine(common.Parent.FullName, "appmanifest_242760.acf") : null;
                if (acf == null || !File.Exists(acf)) return null;
                Match m = Regex.Match(File.ReadAllText(acf), "\"buildid\"\\s+\"(\\d+)\"");
                return m.Success ? m.Groups[1].Value : null;
            }
            catch (Exception) { return null; }
        }

        private static readonly Dictionary<string, string> HashCache = new Dictionary<string, string>();

        private static void HashDir(Json j, string dir, string label)
        {
            if (!Directory.Exists(dir)) return;
            string[] files = Directory.GetFiles(dir, "*.dll", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.Ordinal);
            for (int i = 0; i < files.Length; i++) HashFile(j, files[i], label + "/" + Rel(dir, files[i]));
        }

        private static void HashFile(Json j, string path, string label)
        {
            j.KV(label, File.Exists(path) ? Sha(path) : null);
        }

        private static string Sha(string path)
        {
            try
            {
                FileInfo fi = new FileInfo(path);
                string key = path + "|" + fi.Length + "|" + fi.LastWriteTimeUtc.Ticks;
                string h;
                if (HashCache.TryGetValue(key, out h)) return h;
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (SHA256 sha = new SHA256Managed())
                {
                    byte[] b = sha.ComputeHash(fs);
                    StringBuilder sb = new StringBuilder(64);
                    for (int i = 0; i < b.Length; i++) sb.Append(b[i].ToString("x2"));
                    h = sb.ToString();
                }
                HashCache[key] = h;
                return h;
            }
            catch (Exception ex) { return "error:" + ex.GetType().Name; }
        }

        private static string Rel(string root, string path)
        {
            string r = root.TrimEnd('\\', '/');
            return path.StartsWith(r, StringComparison.OrdinalIgnoreCase)
                ? path.Substring(r.Length).TrimStart('\\', '/').Replace('\\', '/') : path;
        }

        private static string Safe(string s)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length && sb.Length < 40; i++)
            {
                char c = s[i];
                sb.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');
            }
            return sb.ToString();
        }
    }
}
