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
    // rotation and box - the replay draws the buildings from them
    // (Data/RunBuilding, docs/run-audit-and-replays.md part 2). Read-only
    // prefixes: they look at the blueprint before the game's method runs
    // and never change it.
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
    // bounds' corners turned into the blueprint's own frame (unscaled),
    // capped at 400 meshes; none (or something absurd) = a default box per
    // kind (Data/ReplayMarks.DefaultSize).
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
    //     live 2026-12-22, 11634c05), so those are read again a frame later.
    // Once per placement - not a
    // per-frame cost. One `Replay:` log line per structure.
    // ------------------------------------------------------------------
    public static class BuildWatch
    {
        /// Set by Modules/PracticeRunModule while a timed run records.
        /// Off, both prefixes return at once.
        public static bool Recording;

        /// Caught since the module last took them (main thread). T is set
        /// by the recorder.
        public static readonly List<RunBuilding> Pending = new List<RunBuilding>();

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

        private sealed class Waiting
        {
            public GameObject Ghost;       // placed: the blueprint
            public Vector3 P, Euler;       // built: where it was recorded
            public string Kind;
            public BuildingPieces Pieces;
            public Transform Root;         // built: read once more (Again)
            public int Frame;
        }
        private static readonly List<Waiting> _placed = new List<Waiting>(), _built = new List<Waiting>(), _drawn = new List<Waiting>(), _again = new List<Waiting>();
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
            Recording = false;
            AuditWatch.FinishedName = null;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
        }

        /// A new run: nothing carries over.
        public static void Reset()
        {
            Forget();
            Seen.Clear();
            PlacedKind.Clear();
            _drawn.Clear();
            _runPieces = 0;
        }

        /// Nothing records any more: what was still waited for is dropped.
        public static void Forget()
        {
            Pending.Clear();
            _placed.Clear();
            _built.Clear();
            _again.Clear();
            _wallFrame = -1000;
        }

        /// Every frame while something records: the blueprints whose logs are
        /// under them by now.
        public static void Tick()
        {
            if (_placed.Count == 0 && _built.Count == 0 && _again.Count == 0) return;
            try { Flush(Time.frameCount - PlacedDelay); }
            catch (Exception) { _placed.Clear(); }
            try { ReadAgain(); }
            catch (Exception) { _again.Clear(); }
            for (int i = _built.Count - 1; i >= 0; i--)
                if (Time.frameCount - _built[i].Frame > WaitFrames) _built.RemoveAt(i);
        }

        // A finished building's logs, the frame after its script returned.
        private static void ReadAgain()
        {
            for (int i = _again.Count - 1; i >= 0; i--)
            {
                Waiting w = _again[i];
                if (Time.frameCount <= w.Frame) continue;
                _again.RemoveAt(i);
                if (w.Root == null) continue;
                int before = w.Pieces.Items.Count;
                BuildingPieces now = new BuildingPieces();
                if (!BuildingPieceReader.Read(w.Root, w.P, Quaternion.Euler(w.Euler), now) || now.Items.Count <= before) continue;
                if (_runPieces - before + now.Items.Count > MaxRunPieces) continue;
                _runPieces += now.Items.Count - before;
                w.Pieces.Take(now);
                if (before == 0) DropBlueprint(w);
            }
        }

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
            if (!Recording || Pending.Count >= MaxPending) return;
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
        }

        private static void BuiltPrefix(object __instance)
        {
            if (!Recording || Pending.Count >= MaxPending) return;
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
                    if (_single.Contains(c.GetType()))
                    {
                        w.Root = t;
                        w.Frame = Time.frameCount;
                        _again.Add(w);
                    }
                    if (ReadPieces(t, w)) DropBlueprint(w);
                    if (_pieces.Contains(c.GetType())) PartWatch.Built(w.P, t);   // gates and doors are walls
                    return;
                }
                // A piece of the wall placed just now.
                if (Time.frameCount - _wallFrame <= WaitFrames && _pieces.Contains(c.GetType()) && !IsBuilt(c) && Pending.Count < MaxPending) Add(c.gameObject, null, RunBuilding.Placed, true);
            }
            catch (Exception) { }
        }

        // One model shows both, and the finished one is right for it. Its own
        // blueprint stood in the very same place; a neighbour's logs stay.
        private static void DropBlueprint(Waiting w)
        {
            int own = -1;
            float best = 0.01f;
            for (int k = 0; k < _drawn.Count; k++)
            {
                float d = (_drawn[k].P - w.P).sqrMagnitude;
                if (_drawn[k].Kind != w.Kind || d >= best) continue;
                best = d;
                own = k;
            }
            if (own < 0) return;
            _runPieces -= _drawn[own].Pieces.Items.Count;
            _drawn[own].Pieces.Clear();
            _drawn.RemoveAt(own);
        }

        private static bool ReadPieces(Transform root, Waiting w)
        {
            if (!BuildingPieceReader.Read(root, w.P, Quaternion.Euler(w.Euler), w.Pieces)) return false;
            if (_runPieces + w.Pieces.Items.Count > MaxRunPieces) { w.Pieces.Clear(); return false; }
            _runPieces += w.Pieces.Items.Count;
            return true;
        }

        // WasBuilt (ICoopStructure's, or the class's own property), else the field.
        private static bool IsBuilt(Component c)
        {
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo p = c.GetType().GetProperty("WasBuilt", inst);
            if (p != null) return (bool)p.GetValue(c, null);
            FieldInfo f = c.GetType().GetField("_wasBuilt", inst);
            return f != null && (bool)f.GetValue(c);
        }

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
            int meshes;
            bool measured = LocalBox(ghost, out b.Center, out b.Size, out meshes);
            if (!measured)
            {
                b.Size = ReplayMarks.DefaultSize(kind);
                b.Center = new Vector3(0f, b.Size.y * 0.5f, 0f);
            }
            Waiting w = null;
            if (logs || (state == RunBuilding.Built && Laid(ghost)))
            {
                w = new Waiting();
                w.P = b.P; w.Euler = b.Euler; w.Kind = kind; w.Frame = Time.frameCount;
                b.Pieces = w.Pieces = new BuildingPieces();
                if (!logs) _built.Add(w);
                else if (ReadPieces(ghost.transform, w)) _drawn.Add(w);
            }
            Pending.Add(b);
            SceneWatch.MadeAt(b.P, state == RunBuilding.Placed ? t : null);
            if (state == RunBuilding.Built && w == null) PartWatch.Built(b.P, null);
            if (_log != null)
                _log.LogInfo("Replay: " + kind + " " + state + " at " + b.P.ToString("F1") + ", yaw " + b.Euler.y.ToString("F0") +
                             ", box " + b.Size.ToString("F1") + (measured ? " from " + meshes + " mesh(es)" : " (default size)") + (logs ? ", " + b.Pieces.Items.Count + " logs" : "") + ".");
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
            Quaternion inv = Quaternion.Inverse(rt.rotation);
            Vector3 origin = rt.position;
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>();
            for (int i = 0; i < filters.Length && meshes < MaxMeshes; i++)
            {
                Mesh mesh = filters[i].sharedMesh;
                if (mesh == null) continue;
                meshes++;
                Bounds bb = mesh.bounds;
                Transform ft = filters[i].transform;
                Vector3 bmin = bb.min, bmax = bb.max;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 corner = new Vector3((k & 1) == 0 ? bmin.x : bmax.x, (k & 2) == 0 ? bmin.y : bmax.y, (k & 4) == 0 ? bmin.z : bmax.z);
                    Vector3 local = inv * (ft.TransformPoint(corner) - origin);
                    min = Vector3.Min(min, local);
                    max = Vector3.Max(max, local);
                }
            }
            if (meshes == 0) return false;
            size = max - min;
            if (size.x > MaxSize || size.y > MaxSize || size.z > MaxSize || size.sqrMagnitude < 0.0001f) return false;
            center = (min + max) * 0.5f;
            return true;
        }
    }
}
