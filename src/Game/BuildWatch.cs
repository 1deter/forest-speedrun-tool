using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Structures placed and finished during a timed run, with their place,
    // rotation and box: the website's maps and a live run's ghost draw the
    // buildings from them (Data/RunBuilding, docs/run-audit-and-replays.md
    // part 2), a replay from Game/SceneWatch, which is told from here where to
    // look. In the run file, so official runs have them (T-2328); one source for
    // the timer's run and a recording (RECORD). Read-only prefixes: they look at
    // the blueprint before the game's method runs and never change it.
    //
    // WHAT (IL, ilscan 2026-10-04):
    //   Placed: Create.PlaceGhostRoutine (a coroutine) places the ghost -
    //     "OnPlaced" sent, its `Trigger` child SetActive(true) - and then
    //     calls Create.ClearReferences(bool) while `_currentGhost` is still
    //     the placed blueprint. CancelPlace (and the book's
    //     OpenBookSequence) call ClearReferences too, on a ghost never
    //     placed: its Trigger child is still inactive. So: a prefix on
    //     ClearReferences, recorded when `_currentGhost` is there and its
    //     Trigger is active. The kind is `_currentBlueprint._type`
    //     (BuildingBlueprint, a BuildingTypes value).
    //   Built: Craft_Structure.Build() reads `_type` (publishes
    //     BuiltStructure, then sets `_type` = None), then instantiates
    //     `Built` at `_ghost`'s position / rotation (`_ghost` null = the
    //     Craft_Structure's parent). A prefix reads `_type` and `_ghost`
    //     before any of that.
    //
    // The box: every active MeshFilter under the blueprint, its mesh
    // bounds in the blueprint's own frame (unscaled; Data/BuildingBox),
    // capped at 400 meshes; none (or something absurd) = a default box per
    // kind (BuildingBox.DefaultSize). What is made of logs gets the box round
    // them once they are read (T-2327: a floor was measured by the one mesh its
    // blueprint had then, a tenth of it).
    //
    // The logs of a wall, floor, fence or stairs (T-0972; IL 2026-12-22,
    // Game/BuildingPieceReader): none of them is under the blueprint yet when
    // it is placed, nor on the finished building when it is made.
    //   Placed: a floor and the like is recorded PlacedDelay frames later. A
    //     wall's blueprint (WallArchitect) is not recorded at all: the frame
    //     after, the game splits it into pieces, each with its own
    //     Craft_Structure; each is recorded as it makes its logs
    //     (CreateStructure, two frames after placing).
    //   Built: the same CreateStructure, one frame after Build, on a building
    //     standing where Build just recorded one. That test also leaves out a
    //     loaded save's and a repaired one. Stairs, docks and the like only get
    //     their logs under them after it returns (OnDeserialized, IL; stairs
    //     live 2026-12-22, 11634c05).
    // So logs are read from the frame after on, LogsAFrame at a time.
    // One `Replay:` log line per structure; what the reading cost is in the run's
    // last lines (Worst).
    // ------------------------------------------------------------------
    public static class BuildWatch
    {
        /// While a timed run records (Modules/RunTimerModule), and while a recording does (Modules/PracticeRunModule).
        /// Both off, the prefixes return at once.
        public static bool Running, Taking;

        /// Caught since each of them last took its own (main thread). T is set by the recorder.
        public static readonly List<RunBuilding> ForRun = new List<RunBuilding>(), ForTake = new List<RunBuilding>();

        private static bool Recording { get { return Running || Taking; } }

        public static string Status = "not installed";

        // The structure whose Build is running and the blueprint it was, when the game names it otherwise.
        private static string _finishing, _finishingWas;
        private static int _finishingFrame = -1;

        /// The name of the structure the game says it just finished (`type`, from
        /// BuiltStructure, sent inside Build): its blueprint's, when that is known.
        /// Asked inside Build (the attempt log) and up to two frames later (the
        /// run's events, which the replay bar and the markers show).
        public static string FinishedName(string type)
        {
            return _finishingFrame >= 0 && Time.frameCount - _finishingFrame <= 2 && _finishing == type ? _finishingWas : type;
        }

        private const int MaxPending = 100;
        private const int MaxMeshes = 400;
        private const float MaxSize = 200f;

        // Frames after placing until a floor's logs are under it (two, IL; one more to be sure).
        private const int PlacedDelay = 3;
        // Frames in which a wall's pieces, and a finished building's logs, are waited for.
        private const int WaitFrames = 10;
        // All of a run's logs: about 200 KB of its file. The rest keep boxes.
        private const int MaxRunPieces = 6000;
        // Meshes looked at in a frame for their logs.
        private const int LogsAFrame = 60;

        private sealed class Waiting
        {
            public GameObject Ghost;       // placed: the blueprint
            public Vector3 P, Euler;       // built: where it was recorded
            public string Kind;
            public BuildingPieces Pieces;
            public Transform Root;         // its logs are under it from the frame after Frame on
            public PieceReading Reading;
            public bool Finished;
            public int Frame;
        }
        private static readonly List<Waiting> _placed = new List<Waiting>(), _built = new List<Waiting>(), _drawn = new List<Waiting>(), _reading = new List<Waiting>();
        private static readonly List<Type> _single = new List<Type>(), _pieces = new List<Type>();
        private static Type _wall;
        private static bool _wallsSplit;   // every wall piece's hook is on, so a wall's own blueprint is not needed
        private static int _wallFrame = -1000, _runPieces;

        private static Harmony _harmony;
        private static ManualLogSource _log;
        private static FieldInfo _currentGhost, _currentBlueprint, _blueprintType, _craftType, _craftGhost;
        // Each blueprint once (gotcha 52: a hook can run twice before the
        // Destroy lands); cleared per run.
        private static readonly HashSet<int> Seen = new HashSet<int>();
        // Placed blueprint (instance id) -> its kind, for when it is finished: the
        // game's finished dock says Stairs (live 2026-12-22, T-0972).
        private static readonly Dictionary<int, string> PlacedKind = new Dictionary<int, string>();

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            List<string> watching = new List<string>();
            List<string> missing = new List<string>();
            try
            {
                _harmony = new Harmony(harmonyId + ".buildwatch");
                const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

                Type create = GameBridge.FindGameType("TheForest.Buildings.Creation.Create");
                Type blueprint = GameBridge.FindGameType("TheForest.Buildings.Creation.BuildingBlueprint");
                MethodInfo clear = create != null ? create.GetMethod("ClearReferences", inst, null, new[] { typeof(bool) }, null) : null;
                _currentGhost = create != null ? create.GetField("_currentGhost", inst) : null;
                _currentBlueprint = create != null ? create.GetField("_currentBlueprint", inst) : null;
                _blueprintType = blueprint != null ? blueprint.GetField("_type", inst) : null;
                if (clear != null && _currentGhost != null)
                {
                    _harmony.Patch(clear, prefix: Hook("PlacedPrefix"));
                    watching.Add("blueprints placed");
                }
                else missing.Add("blueprints placed (Create.ClearReferences / _currentGhost)");

                Type craft = GameBridge.FindGameType("TheForest.Buildings.Creation.Craft_Structure");
                MethodInfo build = craft != null ? craft.GetMethod("Build", inst, null, Type.EmptyTypes, null) : null;
                _craftType = craft != null ? craft.GetField("_type", inst) : null;
                _craftGhost = craft != null ? craft.GetField("_ghost", inst) : null;
                if (build != null)
                {
                    _harmony.Patch(build, prefix: Hook("BuiltPrefix"));
                    AuditWatch.FinishedName = FinishedName;
                    watching.Add("structures finished");
                }
                else missing.Add("structures finished (Craft_Structure.Build)");

                _wall = GameBridge.FindGameType(BuildingPieceReader.Namespace + "WallArchitect");
                int before = missing.Count;
                int logs = PatchPieces(BuildingPieceReader.WallPieces, _pieces, missing);
                _wallsSplit = _wall != null && missing.Count == before;
                logs += PatchPieces(BuildingPieceReader.Single, _single, missing);
                watching.Add("the logs of " + logs + " kinds");
            }
            catch (Exception e)
            {
                missing.Add("error: " + e.Message);
            }
            Status = (watching.Count > 0 ? "watching " + string.Join(", ", watching.ToArray()) : "watching nothing") +
                     (missing.Count > 0 ? "; not found: " + string.Join(", ", missing.ToArray()) : "");
            log.LogInfo("Replay buildings: " + Status + ".");
        }

        // CreateStructure(bool) on each class that declares its own.
        private static int PatchPieces(string[] names, List<Type> found, List<string> missing)
        {
            int n = 0;
            for (int i = 0; i < names.Length; i++)
            {
                Type t = GameBridge.FindGameType(BuildingPieceReader.Namespace + names[i]);
                if (t == null) { missing.Add(names[i]); continue; }
                found.Add(t);
                MethodInfo m = t.GetMethod("CreateStructure", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
                                           null, new[] { typeof(bool) }, null);
                if (m == null || m.IsAbstract) { missing.Add(names[i] + ".CreateStructure"); continue; }
                try { _harmony.Patch(m, postfix: Hook("PiecesPostfix")); n++; }
                catch (Exception ex) { missing.Add(names[i] + " (" + ex.Message + ")"); }
            }
            return n;
        }

        private static HarmonyMethod Hook(string name)
        {
            return new HarmonyMethod(typeof(BuildWatch).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));
        }

        public static void Uninstall()
        {
            Running = Taking = false;
            AuditWatch.FinishedName = null;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
        }

        /// A timed run began: nothing carries over, but a recording that is going keeps its own.
        public static void RunBegan()
        {
            ForRun.Clear();
            _worst = _spent = 0;
            if (!Taking) Reset();
        }

        /// A recording began: so too, beside a timed run.
        public static void TakeBegan()
        {
            ForTake.Clear();
            if (!Running) Reset();
        }

        private static void Reset()
        {
            Forget();
            Seen.Clear();
            PlacedKind.Clear();
            _drawn.Clear();
            _runPieces = 0;
        }

        // Nothing records any more: what was still waited for is dropped.
        private static void Forget()
        {
            ForRun.Clear();
            ForTake.Clear();
            _placed.Clear();
            _built.Clear();
            _reading.Clear();
            _wallFrame = -1000;
        }

        /// Every frame, from the run timer: the blueprints and buildings whose logs are under them by now.
        public static void Tick()
        {
            if (_placed.Count == 0 && _built.Count == 0 && _reading.Count == 0) return;
            if (!Recording) { Forget(); return; }
            Began();
            try { Flush(Time.frameCount - PlacedDelay); }
            catch (Exception) { _placed.Clear(); }
            try { ReadLogs(); }
            catch (Exception) { _reading.Clear(); }
            for (int i = _built.Count - 1; i >= 0; i--)
                if (Time.frameCount - _built[i].Frame > WaitFrames) _built.RemoveAt(i);
            Ended();
        }

        // --- what it costs ------------------------------------------------------

        private static readonly System.Diagnostics.Stopwatch Clock = new System.Diagnostics.Stopwatch();
        private static double _worst, _spent;     // ms: the dearest frame since the run began; this frame so far
        private static int _spentFrame;

        private static void Began()
        {
            Clock.Reset();
            Clock.Start();
        }

        // A wall is placed as many pieces, each a call of its own: what counts is the frame.
        private static void Ended()
        {
            if (_spentFrame != Time.frameCount) { _spentFrame = Time.frameCount; _spent = 0; }
            _spent += Clock.Elapsed.TotalMilliseconds;
            if (_spent > _worst) _worst = _spent;
        }

        /// The most it took in one frame since the timed run began, ms.
        public static double Worst { get { return _worst; } }

        // --- before a run ------------------------------------------------------------

        private static bool _warm;

        /// Each frame while no run goes: what the first building would have to do for the first time is done now, once
        /// (0.97 and 1.21 ms in one frame of a run otherwise, T-2327).
        public static void Prepare(PlayerRef player)
        {
            if (_warm || Recording || player == null || !player.Found || PlayerRef.AtTitleScreen) return;
            _warm = true;
            float began = Time.realtimeSinceStartup;
            ManualLogSource log = _log;
            string failed = null;
            try
            {
                _log = null;   // the made-up building says nothing
                Warm(player.Transform.position);
            }
            catch (Exception e) { failed = e.GetType().Name + ": " + e.Message; }
            finally
            {
                _log = log;
                Reset();
            }
            if (log == null) return;
            if (failed == null) log.LogInfo("Replay buildings: ready to read one in " + ((Time.realtimeSinceStartup - began) * 1000f).ToString("0.0") + " ms.");
            else log.LogWarning("Replay buildings: getting ready to read one failed, " + failed);
        }

        // Compiled, and gone through once with two logs that nobody sees.
        private static void Warm(Vector3 here)
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            Type[] types = { typeof(BuildWatch), typeof(Waiting), typeof(BuildingPieceReader), typeof(PieceReading), typeof(BuildingPieces), typeof(BuildingBox), typeof(HungReader) };
            for (int i = 0; i < types.Length; i++)
            {
                MethodInfo[] methods = types[i].GetMethods(all);
                for (int k = 0; k < methods.Length; k++)
                    if (!methods[k].IsAbstract && !methods[k].ContainsGenericParameters) methods[k].MethodHandle.GetFunctionPointer();
            }
            // The game's names for its kinds, looked up by the first ToString.
            if (_craftType != null) Enum.ToObject(_craftType.FieldType, 1).ToString();
            if (_blueprintType != null) Enum.ToObject(_blueprintType.FieldType, 1).ToString();
            for (int i = 0; i < _single.Count; i++) BuiltIn(_single[i]);
            for (int i = 0; i < _pieces.Count; i++) BuiltIn(_pieces[i]);

            GameObject root = new GameObject("Ghost_Warm(Clone)");
            Mesh mesh = new Mesh();
            try
            {
                root.transform.position = here;
                mesh.name = "log";   // one without a name is not kept
                mesh.vertices = new[] { Vector3.zero, Vector3.up, Vector3.right };
                for (int i = 0; i < 2; i++)
                {
                    GameObject log = new GameObject("log");
                    log.transform.parent = root.transform;
                    log.transform.localPosition = new Vector3(i, 0f, 0f);
                    log.AddComponent<MeshFilter>().sharedMesh = mesh;
                    log.AddComponent<MeshRenderer>();
                }
                Laid(root);
                Read(typeof(Transform).GetProperty("hasChanged"), root.transform);
                Began();
                ForRun.Add(default(RunBuilding));
                PlacedKind[0] = "Warm";
                Waiting last = null;
                Add(root, null, RunBuilding.Built, false);
                Add(root, null, RunBuilding.Placed, true);
                for (int round = 0; round < 2; round++)   // its blueprint, then the finished one, which takes the blueprint's place
                {
                    if (round > 0)
                    {
                        Waiting w = new Waiting();
                        w.P = here; w.Kind = "Warm"; w.Pieces = new BuildingPieces(); w.Finished = true;
                        Read(w, root.transform);
                        last = w;
                    }
                    for (int i = 0; i < _reading.Count; i++) { _reading[i].Frame = -1; Said(_reading[i], Vector3.one, 2); }
                    ReadLogs();
                }
                Ended();
                if (last.Pieces.Items.Count != 2 || _drawn.Count != 0) throw new InvalidOperationException("its logs were not taken");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        // --- the logs --------------------------------------------------------------

        // In the order they were made, some a frame.
        private static void ReadLogs()
        {
            int left = LogsAFrame;
            bool found = false;
            while (_reading.Count > 0 && left > 0)
            {
                Waiting w = _reading[0];
                if (Time.frameCount <= w.Frame) return;
                if (w.Root == null) { _reading.RemoveAt(0); continue; }
                if (w.Reading == null)
                {
                    if (found) return;   // finding them has a price too: one building's a frame
                    found = true;
                    w.Reading = new PieceReading(w.Root, w.P, Quaternion.Euler(w.Euler));
                }
                if (!w.Reading.Step(ref left)) return;
                _reading.RemoveAt(0);
                BuildingPieces read = w.Reading.Read;
                Measured(w, read.Box, w.Reading.Meshes);
                w.Reading = null;
                w.Root = null;
                Waiting blueprint = w.Finished ? BlueprintOf(w) : null;
                if (blueprint != null && w.Pieces.Box.Any) blueprint.Pieces.Box = w.Pieces.Box;   // they stand alike
                if (read.Items.Count == 0 || _runPieces + read.Items.Count > MaxRunPieces) continue;
                _runPieces += read.Items.Count;
                w.Pieces.Take(read);
                if (blueprint != null) DropBlueprint(blueprint);
            }
        }

        // The box round its logs, unless there is none or it is absurd: then the one it was recorded with stays.
        private static void Measured(Waiting w, BuildingBox box, int meshes)
        {
            if (!box.Any || TooLarge(box.Size)) return;
            w.Pieces.Box = box;
            if (_log != null) _log.LogInfo("Replay: " + Said(w, box.Size, meshes));
        }

        private static string Said(Waiting w, Vector3 size, int meshes)
        {
            return w.Kind + (w.Finished ? " " + RunBuilding.Built : " " + RunBuilding.Placed) + " at " + w.P.ToString("F1") + " is " + size.ToString("F1") + " by its " + meshes + " log(s).";
        }

        private static bool TooLarge(Vector3 size) { return size.x > MaxSize || size.y > MaxSize || size.z > MaxSize || size.sqrMagnitude < 0.0001f; }

        private static void Flush(int upToFrame)
        {
            while (_placed.Count > 0 && _placed[0].Frame <= upToFrame)
            {
                Waiting w = _placed[0];
                _placed.RemoveAt(0);
                if (w.Ghost != null) Add(w.Ghost, w.Kind, RunBuilding.Placed, true);
            }
        }

        // --- prefixes: read-only, never throw into the game ---------------------

        private static void PlacedPrefix(object __instance)
        {
            if (!Recording) return;
            Began();
            try
            {
                GameObject ghost = _currentGhost.GetValue(__instance) as GameObject;
                if (ghost == null) return;
                Transform trigger = ghost.transform.Find("Trigger");
                if (trigger == null || !trigger.gameObject.activeSelf) return;   // cancelled, never placed
                string kind = null;
                object bp = _currentBlueprint != null ? _currentBlueprint.GetValue(__instance) : null;
                if (bp != null && _blueprintType != null)
                {
                    object t = _blueprintType.GetValue(bp);
                    if (t != null && Convert.ToInt32(t) != 0) kind = t.ToString();
                }
                if (kind != null) PlacedKind[ghost.GetInstanceID()] = kind;
                if (_wallsSplit && ghost.GetComponent(_wall) != null) { _wallFrame = Time.frameCount; return; }
                if (Laid(ghost))
                {
                    Waiting w = new Waiting();
                    w.Ghost = ghost; w.Kind = kind; w.Frame = Time.frameCount;
                    _placed.Add(w);
                    return;
                }
                Add(ghost, kind, RunBuilding.Placed, false);
            }
            catch (Exception) { }
            finally { Ended(); }
        }

        private static void BuiltPrefix(object __instance)
        {
            if (!Recording) return;
            Began();
            try
            {
                Component c = __instance as Component;
                if (c == null) return;
                GameObject ghost = _craftGhost != null ? _craftGhost.GetValue(__instance) as GameObject : null;
                if (ghost == null && c.transform.parent != null) ghost = c.transform.parent.gameObject;
                if (ghost == null) ghost = c.gameObject;
                string kind = null;
                object t = _craftType != null ? _craftType.GetValue(__instance) : null;
                if (t != null && Convert.ToInt32(t) != 0) kind = t.ToString();
                string was;
                _finishingFrame = -1;
                if (kind != null && PlacedKind.TryGetValue(ghost.GetInstanceID(), out was) && was != kind)
                {
                    _finishing = kind; _finishingWas = was; _finishingFrame = Time.frameCount;
                }
                Flush(int.MaxValue);   // built at once: its blueprint comes before it
                Add(ghost, kind, RunBuilding.Built, false);
            }
            catch (Exception) { }
            finally { Ended(); }
        }

        /// Its logs are laid out from points (a floor, stairs, a piece of a wall).
        private static bool Laid(GameObject ghost)
        {
            return Has(ghost, _single) || Has(ghost, _pieces);
        }

        private static bool Has(GameObject ghost, List<Type> types)
        {
            for (int i = 0; i < types.Count; i++) if (ghost.GetComponentInChildren(types[i]) != null) return true;
            return false;
        }

        // After CreateStructure(bool isRepair): the logs are there.
        private static void PiecesPostfix(object __instance, bool __0)
        {
            if (!Recording || __0) return;
            Began();
            try
            {
                Component c = __instance as Component;
                if (c == null) return;
                Transform t = c.transform;
                Vector3 at = t.position;
                // The finished building Build recorded here a frame ago.
                for (int i = 0; i < _built.Count; i++)
                {
                    Waiting w = _built[i];
                    if (Time.frameCount == w.Frame || (at - w.P).sqrMagnitude > 0.0025f) continue;
                    if (!IsBuilt(c)) break;
                    _built.RemoveAt(i);
                    // The script may sit on a child of the building (a cabin's foundation).
                    while (t.parent != null && (t.parent.position - w.P).sqrMagnitude <= 0.0025f) t = t.parent;
                    Read(w, t);
                    if (BuildingPieceReader.Is(_pieces, c)) PartWatch.Built(w.P, t);   // gates and doors are walls
                    return;
                }
                // A piece of the wall placed just now.
                if (Time.frameCount - _wallFrame <= WaitFrames && BuildingPieceReader.Is(_pieces, c) && !IsBuilt(c)) Add(c.gameObject, null, RunBuilding.Placed, true);
            }
            catch (Exception) { }
            finally { Ended(); }
        }

        // Its own blueprint stood in the very same place; a neighbour's is not it.
        private static Waiting BlueprintOf(Waiting w)
        {
            Waiting own = null;
            float best = 0.01f;
            for (int k = 0; k < _drawn.Count; k++)
            {
                float d = (_drawn[k].P - w.P).sqrMagnitude;
                if (_drawn[k].Kind != w.Kind || d >= best) continue;
                best = d;
                own = _drawn[k];
            }
            return own;
        }

        // One model shows both, and the finished one is right for it.
        private static void DropBlueprint(Waiting own)
        {
            _runPieces -= own.Pieces.Items.Count;
            own.Pieces.Clear();
            _drawn.Remove(own);
        }

        private static void Read(Waiting w, Transform root)
        {
            w.Root = root;
            w.Frame = Time.frameCount;
            _reading.Add(w);
        }

        // WasBuilt (ICoopStructure's, or the class's own property), else the field.
        private static bool IsBuilt(Component c)
        {
            PropertyInfo p = BuiltIn(c.GetType());
            if (p != null) return Read(p, c);
            FieldInfo f = c.GetType().GetField("_wasBuilt", Inst);
            return f != null && (bool)f.GetValue(c);
        }

        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static PropertyInfo BuiltIn(Type type) { return type.GetProperty("WasBuilt", Inst); }

        // Its getter, not GetValue: that makes a caller of its own for each class it first meets.
        private static bool Read(PropertyInfo p, object of) { return (bool)p.GetGetMethod(true).Invoke(of, null); }

        // `logs`: a blueprint's are under it now. A finished one's come later (PiecesPostfix).
        private static void Add(GameObject ghost, string kind, string state, bool logs)
        {
            int key = ghost.GetInstanceID() * 2 + (state == RunBuilding.Built ? 1 : 0);
            if (!Seen.Add(key)) return;
            string placedAs;
            if (state == RunBuilding.Built && PlacedKind.TryGetValue(ghost.GetInstanceID(), out placedAs)) kind = placedAs;
            if (string.IsNullOrEmpty(kind)) kind = NameOf(ghost);

            Transform t = ghost.transform;
            RunBuilding b = default(RunBuilding);
            b.State = state;
            b.Kind = kind;
            b.P = t.position;
            b.Euler = t.rotation.eulerAngles;
            // The pieces of a wall come many at once, so each is measured with its logs alone, a few a frame.
            int meshes = 0;
            bool measured = !(logs && Has(ghost, _pieces)) && LocalBox(ghost, out b.Center, out b.Size, out meshes);
            if (!measured)
            {
                b.Size = BuildingBox.DefaultSize(kind);
                b.Center = new Vector3(0f, b.Size.y * 0.5f, 0f);
            }
            Waiting w = null;
            if (logs || (state == RunBuilding.Built && Laid(ghost)))
            {
                w = new Waiting();
                w.P = b.P; w.Euler = b.Euler; w.Kind = kind; w.Frame = Time.frameCount;
                b.Pieces = w.Pieces = new BuildingPieces();
                w.Finished = !logs;
                if (!logs) _built.Add(w); else { _drawn.Add(w); Read(w, t); }
            }
            if (Running && ForRun.Count < MaxPending) ForRun.Add(b);
            if (Taking && ForTake.Count < MaxPending) ForTake.Add(b);
            SceneWatch.MadeAt(b.P, state == RunBuilding.Placed ? t : null);
            if (state == RunBuilding.Built && w == null) PartWatch.Built(b.P, null);
            if (_log != null)
                _log.LogInfo("Replay: " + kind + " " + state + " at " + b.P.ToString("F1") + ", yaw " + b.Euler.y.ToString("F0") +
                             ", box " + b.Size.ToString("F1") + (measured ? " from " + meshes + " mesh(es)" : logs ? " (its logs are read next)" : " (default size)") + ".");
        }

        // "Ghost_LogCabin(Clone)" -> "LogCabin".
        private static string NameOf(GameObject go)
        {
            string n = go.name ?? "";
            if (n.EndsWith("(Clone)", StringComparison.Ordinal)) n = n.Substring(0, n.Length - 7);
            if (n.StartsWith("Ghost_", StringComparison.Ordinal)) n = n.Substring(6);
            return n.Trim();
        }

        // The box of every active mesh under `root`, in root's own frame
        // (unscaled: the rotation's inverse, not InverseTransformPoint).
        private static bool LocalBox(GameObject root, out Vector3 center, out Vector3 size, out int meshes)
        {
            center = Vector3.zero;
            size = Vector3.zero;
            meshes = 0;
            Transform rt = root.transform;
            Matrix4x4 toLocal = Matrix4x4.TRS(rt.position, rt.rotation, Vector3.one).inverse;
            BuildingBox box = default(BuildingBox);
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>();
            for (int i = 0; i < filters.Length && meshes < MaxMeshes; i++)
            {
                Mesh mesh = filters[i].sharedMesh;
                if (mesh == null) continue;
                meshes++;
                Bounds bb = mesh.bounds;
                Vector3 e = bb.extents;
                Matrix4x4 m = toLocal * filters[i].transform.localToWorldMatrix;
                box.Add(m.MultiplyPoint3x4(bb.center), (Vector3)m.GetColumn(0) * e.x, (Vector3)m.GetColumn(1) * e.y, (Vector3)m.GetColumn(2) * e.z);
            }
            if (meshes == 0) return false;
            size = box.Size;
            if (TooLarge(size)) return false;
            center = box.Center;
            return true;
        }
    }
}
