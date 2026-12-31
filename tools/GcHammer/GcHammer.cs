using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GcHammer
{
    // T-0612 scratch rig (never shipped). Drives load cycles by itself, the
    // same with or without ForestOverlay, from BepInEx/config/GcHammer/plan.txt
    // (key=value lines; no plan.txt = idle):
    //   slot=3      the slot Continue loads (TitleScreen.OnLoad + OnSlotSelection)
    //   hold=10     seconds in game after the player exists, before the next step
    //   walks=0     back-to-back Resources.UnloadUnusedAssets after the hold
    //   cycles=0    title trips per launch (0 = quit after the first load: a
    //               fresh launch per load; the outer driver relaunches)
    //   mutate=0, audiocopies=0, loadwalks=0   the amplifiers tried (below);
    //               audiocopies does nothing since T-2212 (the first load removes none)
    //   nothreadedlog=0, nostallwatch=0   switch off the run file's always-on
    //               code off the main thread (T-0766; below), before the
    //               first Continue: arms for the always-on half of the A/B
    // Build: dotnet build -c Release (needs the game at ForestRoot); copy
    // bin/Release/net35/GcHammer.dll into BepInEx/plugins; drive with rig.py.
    // Dev only, never shipped; take it out of the install after a test.
    // Every step is appended to events.txt (flushed at once) so the last line
    // before a crash names the phase.
    [BepInPlugin("com.deter.t0612.gchammer", "GcHammer", "0.2.0")]
    public class Plugin : BaseUnityPlugin
    {
        private string _dir;
        private Dictionary<string, int> _plan;
        private int _pid;
        private string _phase = "start";
        private float _since;
        private int _cycle;
        private int _walks;
        private AsyncOperation _op;
        private Type _titleType;
        private FieldInfo _playerTr;

        private void Awake()
        {
            _dir = Path.Combine(Paths.ConfigPath, "GcHammer");
            Directory.CreateDirectory(_dir);
            _pid = System.Diagnostics.Process.GetCurrentProcess().Id;
            _plan = ReadPlan();
            Event("launch plan=" + (_plan == null ? "none" : Describe(_plan)));
            if (_plan != null && _plan["mutate"] > 0)
            {
                _depth = _plan["mutate"];
                var th = new System.Threading.Thread(Mutate);
                th.IsBackground = true;
                th.Name = "GcHammer mutator";
                th.Start();
                Event("mutator on depth=" + _depth);
            }
        }

        // mutate=N: a background thread keeps replacing a static chain of N
        // object[1024] arrays (each slot a small object) - reachable from a
        // static, so Unity's liveness walk visits it; the old chain becomes
        // garbage the moment the static is replaced.
        private static object _root;
        private static int _depth;

        // audiocopies=N: N extra FocusLostAudio copies at the title (each starts
        // its worker thread), all registered with the run file's LeakedThreads
        // list (its removal paused while they are made), so the first game
        // load's new copy removes them all - N thread ends inside the load.
        // Without the run file: the copies are made the same, nothing removes them.
        private bool _copiesMade;

        private void MakeAudioCopies(int n)
        {
            _copiesMade = true;
            Type fla = GameType("FocusLostAudio");
            Type lt = null;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                if (a.GetName().Name == "ForestOverlay") lt = a.GetType("ForestOverlay.Game.LeakedThreads");
            FieldInfo en = lt != null ? lt.GetField("Enabled", BindingFlags.Static | BindingFlags.Public) : null;
            object was = en != null ? en.GetValue(null) : null;
            try
            {
                if (en != null) en.SetValue(null, false);
                for (int i = 0; i < n; i++)
                {
                    var go = new GameObject("GcHammer FocusLostAudio " + i);
                    go.AddComponent(fla);
                }
            }
            finally { if (en != null) en.SetValue(null, was); }
            Event("audio copies " + n + " (LeakedThreads " + (en == null ? "absent" : "Enabled=" + was) + ")");
        }

        // nothreadedlog=1 / nostallwatch=1 (T-0766): the run file's always-on
        // code off the main thread, switched off at the title before the
        // first Continue (tasks/notes/T-0612.md *Off the main thread*).
        //   threaded log: UnityErrorLog.OnMessage on
        //     Application.logMessageReceivedThreaded - Unity calls it, with
        //     the message and stack as new managed strings, on whatever thread
        //     logged, the loading thread included; vanilla runs no managed
        //     code there. Removed from the event.
        //   stall watch: StallWatch's thread (a 500 ms sleep loop that
        //     allocates a line once the main thread has not beaten for 10 s).
        //     Aborted.
        // Without the run file both are absent and the line says so.
        private bool _offsDone;

        private void SwitchOffs()
        {
            _offsDone = true;
            Assembly fo = null;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                if (a.GetName().Name == "ForestOverlay") fo = a;
            const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            if (_plan["nothreadedlog"] > 0)
            {
                string what = "absent";
                try
                {
                    Type log = fo != null ? fo.GetType("ForestOverlay.Core.UnityErrorLog") : null;
                    MethodInfo m = log != null ? log.GetMethod("OnMessage", S) : null;
                    if (m != null)
                    {
                        var cb = (Application.LogCallback)Delegate.CreateDelegate(typeof(Application.LogCallback), m);
                        Application.logMessageReceivedThreaded -= cb;
                        what = "removed";
                    }
                }
                catch (Exception ex) { what = "failed: " + ex.Message; }
                Event("threaded log " + what);
            }
            if (_plan["nostallwatch"] > 0)
            {
                string what = "absent";
                try
                {
                    Type sw = fo != null ? fo.GetType("ForestOverlay.Core.StallWatch") : null;
                    FieldInfo f = sw != null ? sw.GetField("_thread", S) : null;
                    var th = f != null ? f.GetValue(null) as System.Threading.Thread : null;
                    if (th != null) { th.Abort(); th.Join(2000); what = "aborted (alive " + th.IsAlive + ")"; }
                }
                catch (Exception ex) { what = "failed: " + ex.Message; }
                Event("stall watch " + what);
            }
        }

        private static void Mutate()
        {
            while (true)
            {
                try
                {
                    object[] head = null;
                    for (int d = 0; d < _depth; d++)
                    {
                        object[] a = new object[1024];
                        for (int i = 1; i < a.Length; i++) a[i] = new object[2];
                        a[0] = head;
                        head = a;
                    }
                    _root = head;
                }
                catch (Exception) { }
            }
        }

        private Dictionary<string, int> ReadPlan()
        {
            string f = Path.Combine(_dir, "plan.txt");
            if (!File.Exists(f)) return null;
            var d = new Dictionary<string, int> { { "slot", 3 }, { "hold", 10 }, { "walks", 0 }, { "cycles", 0 }, { "mutate", 0 }, { "audiocopies", 0 }, { "loadwalks", 0 }, { "nothreadedlog", 0 }, { "nostallwatch", 0 } };
            foreach (string line in File.ReadAllLines(f))
            {
                string[] kv = line.Split('=');
                int v;
                if (kv.Length == 2 && int.TryParse(kv[1].Trim(), out v)) d[kv[0].Trim()] = v;
            }
            return d;
        }

        private static string Describe(Dictionary<string, int> d)
        {
            var parts = new List<string>();
            foreach (var kv in d) parts.Add(kv.Key + ":" + kv.Value);
            return string.Join(",", parts.ToArray());
        }

        private void Event(string what)
        {
            try
            {
                File.AppendAllText(Path.Combine(_dir, "events.txt"),
                    DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fff") + " " + _pid + " " + what + "\n");
            }
            catch (Exception) { }
            Logger.LogInfo("GcHammer: " + what);
        }

        private void Go(string phase)
        {
            _phase = phase;
            _since = Time.unscaledTime;
        }

        private float Age { get { return Time.unscaledTime - _since; } }

        private Type GameType(string name)
        {
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (a.GetName().Name != "Assembly-CSharp") continue;
                return a.GetType(name);
            }
            return null;
        }

        private bool PlayerReady()
        {
            if (_playerTr == null)
            {
                Type lp = GameType("TheForest.Utils.LocalPlayer");
                if (lp == null) return false;
                _playerTr = lp.GetField("Transform", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (_playerTr == null) return false;
            }
            UnityEngine.Object t = _playerTr.GetValue(null) as UnityEngine.Object;
            return t != null;
        }

        // loadwalks=1: from Continue until the hold ends, a new
        // Resources.UnloadUnusedAssets as soon as the last one is done.
        private AsyncOperation _loadOp;
        private int _loadWalks;

        private void Update()
        {
            if (_plan == null) return;
            string scene = SceneManager.GetActiveScene().name;
            if (_plan["loadwalks"] > 0 && (_phase == "loading" || _phase == "hold") && (_loadOp == null || _loadOp.isDone))
            {
                _loadOp = Resources.UnloadUnusedAssets();
                _loadWalks++;
            }
            if (_phase == "leave" && _loadWalks > 0) { Event("load walks " + _loadWalks); _loadWalks = 0; }
            switch (_phase)
            {
                case "start":
                case "title":
                    if (scene != "TitleScene") return;
                    if (_phase == "start") { Go("title"); return; }
                    if (Age < 6f) return;
                    if (_plan["audiocopies"] > 0 && _cycle == 0 && !_copiesMade) MakeAudioCopies(_plan["audiocopies"]);
                    if (!_offsDone && (_plan["nothreadedlog"] > 0 || _plan["nostallwatch"] > 0)) SwitchOffs();
                    if (_titleType == null) _titleType = GameType("TitleScreen");
                    UnityEngine.Object ts = _titleType != null ? FindObjectOfType(_titleType) : null;
                    if (ts == null) return;
                    _titleType.GetMethod("OnLoad", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null).Invoke(ts, null);
                    Go("title2");
                    return;
                case "title2":
                    if (Age < 1f) return;
                    UnityEngine.Object ts2 = FindObjectOfType(_titleType);
                    if (ts2 == null) return;
                    _titleType.GetMethod("OnSlotSelection", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(int) }, null).Invoke(ts2, new object[] { _plan["slot"] });
                    Event("continue cycle=" + _cycle);
                    Go("loading");
                    return;
                case "loading":
                    if (scene != "ForestMain_v08" || !PlayerReady()) return;
                    Event("ingame");
                    Go("hold");
                    return;
                case "hold":
                    if (Age < _plan["hold"]) return;
                    _walks = 0;
                    if (_plan["walks"] > 0) { Event("walks start"); Go("walks"); }
                    else Go("leave");
                    return;
                case "walks":
                    if (_op != null && !_op.isDone) return;
                    if (_walks >= _plan["walks"]) { Event("walks done " + _walks); Go("leave"); return; }
                    _op = Resources.UnloadUnusedAssets();
                    _walks++;
                    if (_walks % 10 == 0) Event("walk " + _walks);
                    return;
                case "leave":
                    if (_cycle >= _plan["cycles"])
                    {
                        Event("quit");
                        Go("quitting");
                        Application.Quit();
                        return;
                    }
                    _cycle++;
                    Event("totitle");
                    SceneManager.LoadScene("TitleScene");
                    Go("totitle");
                    return;
                case "totitle":
                    if (scene != "TitleScene") return;
                    Event("title");
                    Go("title");
                    return;
            }
        }
    }
}
