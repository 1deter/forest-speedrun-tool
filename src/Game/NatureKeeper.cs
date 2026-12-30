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
    // Trees, bushes and saplings after a Quick load (fix list 1, author:
    // a tree chopped since the capture stayed a stump, a cut bush stayed
    // gone; a Full load put both back).
    //
    // WHY (IL + bridge, 2026-09-25; game-notes *Trees, bushes and
    // saplings*): the save holds trees only as
    // MassDestructionSaveManager.CutDownTreeIds (a tree counts as cut when
    // its LOD_Trees is disabled with no view), and a load only ever CUTS
    // the listed trees - on a fresh scene that is exact, in place it leaves
    // every tree cut since the capture down. A tree half-chopped (its
    // chopped model up) is not on the list either. Bushes (LOD_Bush,
    // LOD_SmallBush) and saplings (LOD_Sapling - the ones that drop two
    // sticks) are not in the save at all: cutting one DESTROYS its scene
    // object (DestroyInsteadOfDisable), and every load regrows them all.
    //
    // WHAT:
    // - Trees: after a Quick load, every disabled tree not on the restored
    //   cut list is regrown the game's own way (ShelterTrigger.
    //   CheckRegrowTrees: DontSpawn off, enabled, RefreshLODs, the LOD
    //   grid told, stumps under it despawned and destroyed), after its
    //   chopped model or falling trunk is removed.
    //   One that comes back with no model is asked for again (TreeViews).
    //   One that is on the restored list and is down already: the game fells
    //   it anew without looking (it destroys only `CurrentLodTransform` and
    //   hangs one more stump under it), so its half-cut model or falling
    //   trunk is removed here, and the stump that came on top after (T-2801).
    // - Bushes / saplings: while armed (savestates in use this session, as
    //   PickupKeeper), a prefix on the cut keeps a copy of the scene object
    //   under an inactive holder - inactive so it does not wake - and a
    //   Quick load moves back the ones cut after the capture (its `bushes`
    //   mark: this world, the last cut's number); one cut before it stays
    //   cut, its sticks where they lay. A file from another world (a load
    //   since, another launch, a slot) has no usable mark: every copy comes
    //   back, as after a load, which regrows them all.
    // - The logs and sticks those cuts dropped: SavestateModule removes
    //   the ones not at capture (PickupKeeper.RemoveExtra).
    // - A Full load regrows every bush (author, 2026-09-25: "if a bush is
    //   cut and it was saved that way, then the savestate should respect
    //   that"). Every cut this scene is recorded (armed or not) by its
    //   scene path and place; capture writes the ones still cut
    //   (`cutbushes`), and after a Full load - or a Quick load from another
    //   world - ApplyCuts cuts them again: the view despawned, the LOD
    //   object laid aside for the next restore (destroyed, as the game's cut
    //   does, when none is armed), a sapling's sticks dropped again.
    // ------------------------------------------------------------------
    public sealed class NatureKeeper
    {
        private sealed class Kept
        {
            public GameObject Original;
            public GameObject Spare;
            public Transform Parent;
            public Vector3 LocalPosition;
            public Quaternion LocalRotation;
            public Vector3 LocalScale;
            public int Seq;
            public string Key;          // KeyOf the original
            public TakenSpans Gone;     // its earlier cuts older restores undid; null = none
            public bool ForFile;        // cut by a restore, for the file's `cutbushes`
        }

        // A bush a restore put back that was cut at some capture: going back
        // to that capture cuts it again (instance id of the bush standing).
        private sealed class PutBackBush
        {
            public GameObject Bush;
            public TakenSpans Gone;
        }
        private static readonly Dictionary<int, PutBackBush> PutBacks = new Dictionary<int, PutBackBush>();

        // This launch; a mark from another one never matches.
        private static readonly string Launch = Guid.NewGuid().ToString("N").Substring(0, 8);
        private static int _seq;

        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly List<Kept> KeptList = new List<Kept>();
        private static readonly HashSet<int> KeptIds = new HashSet<int>();
        // LOD_Trees instance id -> the trunk its fall spawned.
        private static readonly Dictionary<int, GameObject> Trunks = new Dictionary<int, GameObject>();
        // "<MyCut name>(Clone)" of every cut kept: where a cut's sticks lie.
        private static readonly HashSet<string> CutNames = new HashSet<string>();
        private static readonly Dictionary<Type, FieldInfo> LodFields = new Dictionary<Type, FieldInfo>();
        private static readonly Dictionary<Type, FieldInfo> CutFields = new Dictionary<Type, FieldInfo>();

        // Bushes lit by a fire and not yet deleted by the game (T-0419): a
        // bush counts as gone at a capture only once it is (Data/KeptBush).
        private sealed class Lit
        {
            public GameObject Lod;
            public int Id;
            public string Key;
            public string World;
            public Kept Copy;     // null when not armed at the light
        }
        private static readonly List<Lit> LitList = new List<Lit>();
        private static readonly HashSet<int> LitIds = new HashSet<int>();

        /// Whether a bush LOD's fire is still on (set by Game/FireKeeper);
        /// null = assume so.
        public static Func<GameObject, bool> IsBurningLod;

        // Every cut this scene (world `_cutsWorld`): key "path@x,y,z", Seq.
        private static readonly List<KeyValuePair<string, int>> Cuts = new List<KeyValuePair<string, int>>();
        private static string _cutsWorld = "";

        private static ManualLogSource _log;
        private static GameObject _holder;

        private static PropertyInfo _destroyInstead;   // LOD_Base.DestroyInsteadOfDisable (virtual)
        private static FieldInfo _lodTree;             // TreeHealth.LodTree
        private static FieldInfo _isSpawned, _lodTransform, _lodDestroyed, _currentLod;   // LOD_Base

        // T-0067: half-chopped trees (TreeHealth / TreeCutChunk) and a sapling's cut.
        private static Type _treeHealthType, _chunkType, _cutBushType;
        private static FieldInfo _thHealth, _thSpawnedCut, _chunkDamage, _high, _myCut, _myBurst, _sapling;
        private static MethodInfo _thDoCut;
        private static readonly FieldInfo[] ChunkFakes = new FieldInfo[4];
        // Trees to chop again once their standing view is up (id -> LOD_Trees).
        private static readonly List<ChoppedTree> Pending = new List<ChoppedTree>();
        private static Dictionary<int, Behaviour> _pendingLods;
        private static string _pendingWorld = "";
        private static float _nextChop;
        // Saplings ApplyCuts dropped sticks for since the last TakeDropped.
        private static int _dropped;
        private static bool _fakeWarned;
        // Felled trees on the loaded list and the stumps each had before the game's own pass over the list (T-2801).
        private static readonly List<Transform> Felled = new List<Transform>();
        private static readonly List<int> FelledStumps = new List<int>();
        private static Behaviour _feller;

        private static Type _manager;
        private Type _lodBase, _lodTrees, _lodStump, _treeId, _grid;
        private FieldInfo _dontSpawn, _id, _cutIds;
        private PropertyInfo _currentView;
        private MethodInfo _refresh, _despawn, _regrowth;
        private Harmony _harmony;

        public string Status { get; private set; }
        public int KeptCount { get { return KeptList.Count; } }

        public NatureKeeper(ManualLogSource log)
        {
            _log = log;
            Status = "not installed";
        }

        public void Install(string harmonyId)
        {
            Type lodBase = GameBridge.FindGameType("LOD_Base");
            _lodBase = lodBase;
            Type treeHealth = GameBridge.FindGameType("TreeHealth");
            Type bush = GameBridge.FindGameType("BushDamage");
            Type cutBush = GameBridge.FindGameType("CutBush2");
            _lodTrees = GameBridge.FindGameType("LOD_Trees");
            _lodStump = GameBridge.FindGameType("LOD_Stump");
            _treeId = GameBridge.FindGameType("CoopTreeId");
            _manager = GameBridge.FindGameType("MassDestructionSaveManager");
            _grid = GameBridge.FindGameType("TheForest.Utils.TreeLodGrid");
            if (lodBase == null || _lodTrees == null || _treeId == null || _manager == null)
            {
                Status = "LOD / tree types not found";
                _log.LogWarning("NatureKeeper: " + Status);
                return;
            }

            _destroyInstead = lodBase.GetProperty("DestroyInsteadOfDisable", Inst);
            _dontSpawn = lodBase.GetField("DontSpawn", Inst);
            _isSpawned = lodBase.GetField("isSpawned", Inst);
            _lodTransform = lodBase.GetField("CurrentLodTransform", Inst);
            _lodDestroyed = lodBase.GetField("lodWasDestroyed", Inst);
            _currentLod = lodBase.GetField("currentLOD", Inst);
            TreeViews.Install(lodBase, _log);
            _refresh = lodBase.GetMethod("RefreshLODs", Inst, null, Type.EmptyTypes, null);
            _despawn = lodBase.GetMethod("DespawnCurrent", Inst, null, Type.EmptyTypes, null);
            _currentView = _lodTrees.GetProperty("CurrentView", Inst);
            _id = _treeId.GetField("Id", Inst);
            _cutIds = _manager.GetField("CutDownTreeIds", Inst);
            _regrowth = _grid != null ? _grid.GetMethod("RegisterTreeRegrowth", Inst, null, new[] { typeof(Vector3) }, null) : null;
            _lodTree = treeHealth != null ? treeHealth.GetField("LodTree", Inst) : null;
            _treeHealthType = treeHealth;
            _cutBushType = cutBush;
            _chunkType = GameBridge.FindGameType("TreeCutChunk");
            if (treeHealth != null)
            {
                _thHealth = treeHealth.GetField("Health", Inst);
                _thSpawnedCut = treeHealth.GetField("SpawnedCutTree", Inst);
                _thDoCut = treeHealth.GetMethod("DoSpawnCutTree", Inst, null, Type.EmptyTypes, null);
            }
            if (_chunkType != null)
            {
                _chunkDamage = _chunkType.GetField("damage", Inst);
                for (int i = 0; i < 4; i++) ChunkFakes[i] = _chunkType.GetField("Fake" + (i + 1), Inst);
            }
            _high = lodBase.GetField("High", Inst);
            if (cutBush != null)
            {
                _myCut = cutBush.GetField("MyCut", Inst);
                _myBurst = cutBush.GetField("MyBurstPos", Inst);
                _sapling = cutBush.GetField("sapling", Inst);
            }

            int hooks = 0;
            try
            {
                _harmony = new Harmony(harmonyId + ".nature");
                HarmonyMethod keep = new HarmonyMethod(typeof(NatureKeeper).GetMethod("CutPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                hooks += Patch(bush, "CutDownReal", keep, null);
                hooks += Patch(bush, "DespawnBush", keep, null);
                hooks += Patch(cutBush, "CutDown", keep, null);
                hooks += Patch(cutBush, "DespawnBush", keep, null);
                HarmonyMethod trunk = new HarmonyMethod(typeof(NatureKeeper).GetMethod("FallPostfix", BindingFlags.Static | BindingFlags.NonPublic));
                hooks += Patch(treeHealth, "DoFallTree", null, trunk);
                hooks += Patch(treeHealth, "DoFallTreeExplosion", null, trunk);
                Status = "hooked (" + hooks + "/6)";
            }
            catch (Exception ex)
            {
                Status = "Harmony: " + ex.Message;
            }
            _log.LogInfo("NatureKeeper: " + Status + (_regrowth == null ? ", no TreeLodGrid" : "") + ".");
        }

        private int Patch(Type t, string method, HarmonyMethod prefix, HarmonyMethod postfix)
        {
            MethodInfo m = t != null ? t.GetMethod(method, Inst, null, Type.EmptyTypes, null) : null;
            if (m == null) return 0;
            _harmony.Patch(m, prefix, postfix);
            return 1;
        }

        public void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            KeptList.Clear();
            KeptIds.Clear();
            Trunks.Clear();
            PutBacks.Clear();
            LitList.Clear();
            LitIds.Clear();
        }

        /// The sticks a kept cut dropped lie under an object of one of these
        /// names (`Sapling1_Cut(Clone)`).
        public static bool UnderACut(GameObject target)
        {
            Transform p = target != null ? target.transform.parent : null;
            return p != null && CutNames.Contains(p.name);
        }

        // Before the game cuts a bush or sapling. Never throws into the
        // game; never skips the original.
        private static void CutPrefix(object __instance)
        {
            try
            {
                Component view = __instance as Component;
                if (view == null) return;
                Type t = view.GetType();
                Component lod = Field(LodFields, t, "LodBase").GetValue(__instance) as Component;
                if (lod == null) return;
                KeepLod(lod, Field(CutFields, t, "MyCut").GetValue(__instance) as UnityEngine.Object, true);
            }
            catch (Exception ex)
            {
                _log.LogWarning("NatureKeeper: keeping a bush failed: " + ex.Message);
            }
        }

        /// The next number in the order of cuts and fires this launch (the
        /// `bushes` mark is the last one at a capture; Game/FireKeeper
        /// numbers each fire lit with it, T-0419).
        public static int NextSeq() { return ++_seq; }

        /// A bush / sapling LOD about to lose its scene object, and while
        /// armed a copy kept for a Quick load. `gone`: a cut, which deletes
        /// it now - numbered and recorded as cut at once. Otherwise a fire
        /// (Game/FireKeeper, T-0419): the bush stands, burning, until the
        /// game deletes it, so it is numbered and recorded only at the first
        /// capture after that (Resolve; Data/KeptBush). Trees (not
        /// destroyed), greeble bushes (the greeble system's) and LODs
        /// already kept are skipped. `myCut` is what the game leaves where
        /// it stood (MyCut / MyBurnt): sticks under it are the cut's. Never
        /// throws.
        public static void KeepLod(Component lod, UnityEngine.Object myCut, bool gone)
        {
            try
            {
                if (lod == null) return;
                GameObject go = lod.gameObject;
                int id = go.GetInstanceID();
                if (KeptIds.Contains(id)) return;
                if (!gone && LitIds.Contains(id)) return;
                // A greeble's bush is the greeble system's (a pooled clone).
                if (go.transform.root.name == "Pooling") return;
                if (_destroyInstead == null || !(bool)_destroyInstead.GetValue(lod, null)) return;

                int seq = KeptBush.Standing;
                Lit lit = null;
                if (gone)
                {
                    seq = ++_seq;
                    Record(go, seq);
                }
                else
                {
                    lit = new Lit();
                    lit.Lod = go;
                    lit.Id = id;
                    lit.Key = KeyOf(go);
                    lit.World = World();
                    LitList.Add(lit);
                    LitIds.Add(id);
                }
                if (!PickupKeeper.Armed) return;

                Transform tr = go.transform;
                Kept k = new Kept();
                k.Original = go;
                k.Spare = UnityEngine.Object.Instantiate(go, Holder().transform) as GameObject;
                if (k.Spare == null) return;
                // Off, so it wakes only once it is back in place (OnEnable
                // registers its position with the LOD scheduler).
                k.Spare.SetActive(false);
                k.Spare.name = go.name;
                // The copy took the cut view's state.
                Component copy = k.Spare.GetComponent(lod.GetType());
                if (copy != null) ResetLod(copy);
                k.Parent = tr.parent;
                k.LocalPosition = tr.localPosition;
                k.LocalRotation = tr.localRotation;
                k.LocalScale = tr.localScale;
                k.Seq = seq;
                k.Key = KeyOf(go);
                PutBackBush was;
                if (PutBacks.TryGetValue(id, out was)) { k.Gone = was.Gone; PutBacks.Remove(id); }
                KeptList.Add(k);
                KeptIds.Add(id);
                if (lit != null) lit.Copy = k;

                if (myCut != null) CutNames.Add(myCut.name + "(Clone)");
            }
            catch (Exception ex)
            {
                _log.LogWarning("NatureKeeper: keeping a bush failed: " + ex.Message);
            }
        }

        /// "scene path@x,y,z": a scene object by its path and place (names
        /// repeat), as the `cutbushes` and `fires` lines hold them.
        public static string KeyOf(GameObject go)
        {
            Vector3 p = go.transform.position;
            return TransformPath.Of(go.transform) + "@" + F(p.x) + "," + F(p.y) + "," + F(p.z);
        }

        private static string F(float f) { return f.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); }

        private static void Record(GameObject go, int seq) { Record(KeyOf(go), seq); }

        private static void Record(string key, int seq)
        {
            string w = World();
            if (w != _cutsWorld) { Cuts.Clear(); _cutsWorld = w; }
            for (int i = 0; i < Cuts.Count; i++) if (Cuts[i].Key == key) return;
            Cuts.Add(new KeyValuePair<string, int>(key, seq));
        }

        private static bool IsCut(string key)
        {
            for (int i = 0; i < Cuts.Count; i++) if (Cuts[i].Key == key) return true;
            return false;
        }

        private static void Unrecord(string key)
        {
            for (int i = 0; i < Cuts.Count; i++)
                if (Cuts[i].Key == key) { Cuts.RemoveAt(i); return; }
        }

        /// Before a capture reads the mark or the cuts: each fire-lit bush
        /// the game has deleted since is numbered now and recorded as cut;
        /// one standing and no longer burning is forgotten (Data/KeptBush).
        public static void Resolve()
        {
            string world = World();
            for (int i = LitList.Count - 1; i >= 0; i--)
            {
                Lit l = LitList[i];
                if (l.World != world) { RemoveLit(i); continue; }   // another world's
                bool gone = l.Lod == null;
                bool burning = !gone && Burning(l.Lod);
                KeptBush.Fate f = KeptBush.AtCapture(gone, burning);
                if (f == KeptBush.Fate.Wait) continue;
                if (f == KeptBush.Fate.Cut)
                {
                    int seq = ++_seq;
                    Record(l.Key, seq);
                    if (l.Copy != null) l.Copy.Seq = seq;
                }
                else DropCopy(l.Copy);
                RemoveLit(i);
            }
        }

        private static bool Burning(GameObject lod)
        {
            Func<GameObject, bool> f = IsBurningLod;
            if (f == null) return true;
            try { return f(lod); }
            catch (Exception) { return true; }
        }

        private static void RemoveLit(int i)
        {
            Lit l = LitList[i];
            LitList.RemoveAt(i);
            LitIds.Remove(l.Id);
        }

        // The copy goes, the bush stands (a fire put out): its past stays with it.
        private static void StillStands(Kept k)
        {
            if (k.Gone != null && k.Original != null)
                PutBacks[k.Original.GetInstanceID()] = new PutBackBush { Bush = k.Original, Gone = k.Gone };
        }

        private static void DropCopy(Kept k)
        {
            if (k == null) return;
            StillStands(k);
            KeptList.Remove(k);
            if (k.Original != null) KeptIds.Remove(k.Original.GetInstanceID());
            if (k.Spare != null) UnityEngine.Object.Destroy(k.Spare);
        }

        /// The bushes / saplings cut this scene and still cut, for the
        /// file's `cutbushes` line.
        public List<string> CaptureCuts()
        {
            Resolve();
            List<string> keys = new List<string>();
            if (World() != _cutsWorld) return keys;
            for (int i = 0; i < Cuts.Count; i++) keys.Add(Cuts[i].Key);
            return keys;
        }

        /// Cuts again the file's `cutbushes` still standing (after a Full
        /// load, which regrows every bush, or a Quick load from another
        /// world). Returns the log note ("" when nothing listed).
        public string ApplyCuts(List<string> keys)
        {
            if (keys == null || keys.Count == 0) return "";
            int cut = 0, absent = 0, sticks = 0;
            try
            {
                for (int i = 0; i < keys.Count; i++)
                {
                    GameObject go = FindCut(keys[i]);
                    if (go == null) { Record(keys[i], ++_seq); absent++; continue; }
                    if (CutAgain(go)) sticks++;
                    cut++;
                }
                _dropped += sticks;
            }
            catch (Exception ex)
            {
                while (ex is TargetInvocationException && ex.InnerException != null) ex = ex.InnerException;
                return "bushes: cutting again failed after " + cut + " (" + ex.Message + ")";
            }
            return "bushes: " + cut + " cut again (cut at capture)" + (absent > 0 ? ", " + absent + " already gone" : "") +
                   (sticks > 0 ? ", " + sticks + " sapling(s) dropped their sticks again" : "");
        }

        // Cuts one standing bush / sapling as the game's cut leaves it, itself
        // kept for a restore that has it standing. True when it was a sapling
        // that dropped its sticks.
        private bool CutAgain(GameObject go)
        {
            Component lod = _lodBase != null ? go.GetComponent(_lodBase) : null;
            // A sapling's cut model drops its two sticks (T-0067): its
            // pose is read before the view goes.
            GameObject myCut = null;
            Vector3 burstPos = Vector3.zero;
            Quaternion burstRot = Quaternion.identity;
            bool saplingCut = false;
            if (lod != null) saplingCut = BurstPose(lod, out myCut, out burstPos, out burstRot);
            if (lod != null && _lodTransform != null && _lodTransform.GetValue(lod) != null && _despawn != null)
                _despawn.Invoke(lod, null);
            // The object itself is laid aside, not a copy of it: a copy taken
            // here did not stand again after the next restore (T-1563).
            int seq = ++_seq;
            Record(go, seq);
            if (!LayAside(lod, seq)) UnityEngine.Object.Destroy(go);
            if (!saplingCut) return false;
            GameObject cut = (GameObject)UnityEngine.Object.Instantiate(myCut, burstPos, burstRot);
            CutNames.Add(myCut.name + "(Clone)");
            PickupKeeper.NewCut(cut);
            return true;
        }

        // A bush a restore cuts: the object, its view gone, under the inactive
        // holder as its own spare. False when it is not one a restore puts back
        // (KeepLod's rules); then it is destroyed as the game's cut does.
        private static bool LayAside(Component lod, int seq)
        {
            if (!PickupKeeper.Armed || lod == null) return false;
            GameObject go = lod.gameObject;
            int id = go.GetInstanceID();
            if (KeptIds.Contains(id) || go.transform.root.name == "Pooling") return false;
            if (_destroyInstead == null || !(bool)_destroyInstead.GetValue(lod, null)) return false;
            Transform tr = go.transform;
            Kept k = new Kept();   // Original stays null: gone, as after a cut
            k.Spare = go;
            k.Key = KeyOf(go);
            k.Seq = seq;
            k.ForFile = true;
            k.Parent = tr.parent;
            k.LocalPosition = tr.localPosition;
            k.LocalRotation = tr.localRotation;
            k.LocalScale = tr.localScale;
            PutBackBush was;
            if (PutBacks.TryGetValue(id, out was)) { k.Gone = was.Gone; PutBacks.Remove(id); }
            go.SetActive(false);   // leaves the LOD scheduler (OnDisable)
            tr.SetParent(Holder().transform, false);
            ResetLod(lod);
            KeptList.Add(k);
            return true;
        }

        private static GameObject Holder()
        {
            if (_holder == null)
            {
                _holder = new GameObject("ForestOverlay_NatureSpares");
                _holder.SetActive(false);
            }
            return _holder;
        }

        // As OnDisable leaves a LOD: a "spawned" one with no view destroys
        // itself on its first refresh (RefreshLODs, lodWasDestroyed).
        private static void ResetLod(Component lod)
        {
            if (_isSpawned != null) _isSpawned.SetValue(lod, false);
            if (_lodTransform != null) _lodTransform.SetValue(lod, null);
            if (_lodDestroyed != null) _lodDestroyed.SetValue(lod, false);
            if (_currentLod != null) _currentLod.SetValue(lod, -1);
        }

        // The bushes the last restore put back, looked at once a little later:
        // one gone by then is said in the log (T-1563).
        private static readonly List<KeyValuePair<string, GameObject>> JustBack = new List<KeyValuePair<string, GameObject>>();
        private static float _lookAt;
        private static string _lookWorld = "";

        private static void LookAtBacks()
        {
            if (JustBack.Count == 0 || Time.realtimeSinceStartup < _lookAt) return;
            int lost = 0, unseen = 0;
            string first = "";
            Camera cam = Camera.main;
            if (World() == _lookWorld)
                for (int i = 0; i < JustBack.Count; i++)
                {
                    GameObject bush = JustBack[i].Value;
                    if (bush == null)
                    {
                        if (IsCut(JustBack[i].Key)) continue;   // cut again by hand meanwhile
                        lost++;
                    }
                    else if (cam != null && NoViewNear(bush, cam.transform.position)) unseen++;
                    else continue;
                    if (first.Length == 0) first = JustBack[i].Key;
                }
            int all = JustBack.Count;
            JustBack.Clear();
            if (lost > 0 || unseen > 0)
                _log.LogWarning("NatureKeeper: of " + all + " bush(es) a restore put back " + lost + " are gone again, " + unseen + " near stand with no view (" + first + ").");
        }

        // Within 15 m a bush has a view (game-notes *LOD ranges*: bushes to 132 m, small ones to 60).
        private static bool NoViewNear(GameObject go, Vector3 eye)
        {
            if (_lodTransform == null || (go.transform.position - eye).sqrMagnitude > 225f) return false;
            Component lod = go.GetComponent(_lodTransform.DeclaringType);
            return lod != null && (_lodTransform.GetValue(lod) as Transform) == null;
        }

        // A file of this world: the bushes an older restore put back that
        // were cut at this capture are cut again. The log note ("" for none).
        private string CutPutBacks(int since)
        {
            List<GameObject> again = new List<GameObject>();
            List<int> dead = new List<int>();
            foreach (KeyValuePair<int, PutBackBush> kv in PutBacks)
            {
                if (kv.Value.Bush == null) dead.Add(kv.Key);
                else if (kv.Value.Gone.Covers(since)) again.Add(kv.Value.Bush);
            }
            for (int i = 0; i < dead.Count; i++) PutBacks.Remove(dead[i]);
            for (int i = 0; i < again.Count; i++) if (CutAgain(again[i])) _dropped++;
            return again.Count == 0 ? "" : "bushes: " + again.Count + " cut again (cut at capture)";
        }

        /// How many saplings ApplyCuts dropped sticks for since the last call:
        /// the caller then runs the stick pass once they have settled.
        public int TakeDropped()
        {
            int n = _dropped;
            _dropped = 0;
            return n;
        }

        // A sapling's cut model and where it bursts: the LOD's view prefab
        // (`High`) holds a CutBush2 with `sapling`; a view sits at its LOD's
        // position and rotation at scale 1, so the burst pose is the
        // prefab's local one through the LOD's (bridge, T-0067).
        private static bool BurstPose(Component lod, out GameObject myCut, out Vector3 pos, out Quaternion rot)
        {
            myCut = null;
            pos = Vector3.zero;
            rot = Quaternion.identity;
            if (_high == null || _cutBushType == null || _myCut == null || _myBurst == null || _sapling == null) return false;
            Transform high = _high.GetValue(lod) as Transform;
            Component cb = high != null ? high.GetComponent(_cutBushType) : null;
            if (cb == null || !(bool)_sapling.GetValue(cb)) return false;
            myCut = _myCut.GetValue(cb) as GameObject;
            Transform burst = _myBurst.GetValue(cb) as Transform;
            if (myCut == null || burst == null) return false;
            Transform lt = lod.transform;
            pos = lt.position + lt.rotation * burst.localPosition;
            rot = lt.rotation * burst.localRotation;
            return true;
        }

        // The object at `path` nearest the key's place, within half a metre
        // (names repeat: Nature_Spawned/GreenBush_40).
        private static GameObject FindCut(string key)
        {
            int at = key.LastIndexOf('@');
            if (at <= 0) return null;
            string path = key.Substring(0, at);
            string[] p = key.Substring(at + 1).Split(',');
            float x, y, z;
            System.Globalization.NumberStyles st = System.Globalization.NumberStyles.Float;
            System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
            if (p.Length != 3 || !float.TryParse(p[0], st, ci, out x) || !float.TryParse(p[1], st, ci, out y) ||
                !float.TryParse(p[2], st, ci, out z)) return null;
            Vector3 want = new Vector3(x, y, z);

            int slash = path.LastIndexOf('/');
            string name = slash >= 0 ? path.Substring(slash + 1) : path;
            List<Transform> candidates = new List<Transform>();
            if (slash >= 0)
            {
                GameObject parent = GameObject.Find(path.Substring(0, slash));
                if (parent == null) return null;
                Transform pt = parent.transform;
                for (int c = 0; c < pt.childCount; c++) candidates.Add(pt.GetChild(c));
            }
            else
            {
                for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
                {
                    UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
                    if (!scene.isLoaded) continue;
                    GameObject[] roots = scene.GetRootGameObjects();
                    for (int r = 0; r < roots.Length; r++) candidates.Add(roots[r].transform);
                }
            }
            Transform best = null;
            float bestD = 0.25f;   // (0.5 m)^2
            for (int c = 0; c < candidates.Count; c++)
            {
                Transform t = candidates[c];
                if (t.name != name) continue;
                float d = (t.position - want).sqrMagnitude;
                if (d <= bestD) { bestD = d; best = t; }
            }
            return best != null ? best.gameObject : null;
        }

        private static FieldInfo Field(Dictionary<Type, FieldInfo> cache, Type t, string name)
        {
            FieldInfo f;
            if (!cache.TryGetValue(t, out f)) cache[t] = f = t.GetField(name, Inst);
            if (f == null) throw new MissingFieldException(t.Name, name);
            return f;
        }

        private static void FallPostfix(object __instance, GameObject __result)
        {
            if (!PickupKeeper.Armed || __result == null || _lodTree == null) return;
            try
            {
                Component tree = _lodTree.GetValue(__instance) as Component;
                if (tree != null) Trunks[tree.GetInstanceID()] = __result;
            }
            catch (Exception) { }
        }

        /// This world (the tree save manager lives as long as the scene; a
        /// Quick load keeps it) and the last cut so far, for the file's
        /// `bushes` line. "" outside a game.
        public string CaptureMark()
        {
            Resolve();
            string w = World();
            return w.Length == 0 ? "" : w + ":" + _seq.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        public static string WorldKey() { return World(); }

        private static string World()
        {
            if (_manager == null) return "";
            UnityEngine.Object m = SceneCache.One(_manager);
            return m == null ? "" : Launch + "-" + m.GetInstanceID().ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        /// After a Quick load, once the serializer has put the save's cut
        /// list back; `mark` is the file's `bushes` line ("" for none).
        /// Returns the log note ("" when nothing changed).
        public string Restore(string mark, List<string> cutAtCapture, List<string> chopped)
        {
            string trees = "", bushes = "";
            try { trees = RegrowTrees(chopped); }
            catch (Exception ex)
            {
                while (ex is TargetInvocationException && ex.InnerException != null) ex = ex.InnerException;
                trees = "trees: regrowing failed (" + ex.Message + ")";
            }
            int since = -1;
            try { since = LitFires.SinceOf(mark, World()); }
            catch (Exception) { }
            try { bushes = PutBushesBack(since, cutAtCapture); }
            catch (Exception ex) { bushes = "bushes: putting back failed (" + ex.Message + ")"; }
            // A file from another world: its cuts (every copy came back).
            string again;
            try { again = since < 0 ? ApplyCuts(cutAtCapture) : CutPutBacks(since); }
            catch (Exception ex) { again = "bushes: cutting again failed (" + ex.Message + ")"; }
            try { _dropped = Math.Max(0, _dropped - PickupKeeper.SettleSticks()); }   // theirs lie already
            catch (Exception ex)
            {
                PickupKeeper.ForgetSticks();
                _log.LogWarning("NatureKeeper: matching cut saplings' sticks failed: " + ex.Message);
            }
            if (again.Length > 0) bushes += (bushes.Length > 0 ? ", " : "") + again;
            return trees + (trees.Length > 0 && bushes.Length > 0 ? ", " : "") + bushes;
        }

        private string RegrowTrees(List<string> chopped)
        {
            Pending.Clear();
            _pendingLods = null;
            if (_refresh == null || _currentView == null || _id == null || _cutIds == null || _dontSpawn == null) return "";
            Dictionary<int, ChoppedTree> recs = ParseChopped(chopped);
            HashSet<int> same = new HashSet<int>();
            // Scene searches kept between restores (SceneCache, T-0148):
            // four walks of the scene were ~90 ms of the restore's frame.
            UnityEngine.Object manager = SceneCache.One(_manager);
            if (manager == null) return "";
            HashSet<int> cut = new HashSet<int>();
            int[] ids = _cutIds.GetValue(manager) as int[];
            if (ids != null) for (int i = 0; i < ids.Length; i++) if (ids[i] >= 0) cut.Add(ids[i]);

            UnityEngine.Object grid = _regrowth != null && _grid != null ? SceneCache.One(_grid) : null;
            int regrown = 0, midChop = 0, bare = 0, unseen = 0;
            UnityEngine.Object[] all = SceneCache.Trees(_treeId);
            Behaviour[] lods = TreeLods(all);
            // The trees this load fells come down in a later frame, so the pool is looked at again then.
            TreeViews.LookLater(lods);
            int wrecks = TreeViews.DropDead();
            Felled.Clear();
            FelledStumps.Clear();
            _feller = manager as Behaviour;
            // The manager switches itself off as it goes over its list: on = the stumps are still to come.
            bool toCome = _feller != null && _feller.enabled;
            int cleared = 0;
            for (int i = 0; i < all.Length; i++)
            {
                Component idc = all[i] as Component;
                if (idc == null) continue;
                Behaviour lod = lods[i];
                if (lod == null || lod.enabled) continue;
                int treeId = (int)_id.GetValue(idc);
                if (cut.Contains(treeId))
                {
                    if (ClearFelled(lod)) cleared++;
                    int stumps = lod.transform.childCount;
                    if (stumps > 0) { Felled.Add(lod.transform); FelledStumps.Add(toCome ? stumps : 1); }
                    continue;
                }

                // Its chopped model (half-chopped) or falling trunk, then the
                // game's own regrowth.
                Component view = _currentView.GetValue(lod, null) as Component;
                // Half-chopped at capture and still so, as captured: stays.
                ChoppedTree rec;
                if (view != null && recs.TryGetValue(treeId, out rec))
                {
                    ChoppedTree live = ReadChop(treeId, view);
                    if (live != null && rec.Matches(live.Health, live.Slots, live.Damage)) { same.Add(treeId); continue; }
                }
                if (view != null) { UnityEngine.Object.Destroy(view.gameObject); midChop++; }
                GameObject trunk;
                if (Trunks.TryGetValue(lod.GetInstanceID(), out trunk))
                {
                    if (trunk != null) UnityEngine.Object.Destroy(trunk);
                    Trunks.Remove(lod.GetInstanceID());
                }
                _currentView.SetValue(lod, null, null);

                Transform t = lod.transform;
                List<Transform> children = new List<Transform>();
                for (int c = 0; c < t.childCount; c++) children.Add(t.GetChild(c));
                for (int c = 0; c < children.Count; c++) DropStump(children[c]);

                _dontSpawn.SetValue(lod, false);
                lod.enabled = true;
                _refresh.Invoke(lod, null);
                bool shown;
                bare += TreeViews.StoodUp(lod, out shown);
                if (!shown) unseen++;
                if (grid != null) _regrowth.Invoke(grid, new object[] { t.position });
                regrown++;
            }

            // Forget the dead trunks.
            List<int> dead = null;
            foreach (KeyValuePair<int, GameObject> kv in Trunks)
                if (kv.Value == null) (dead ?? (dead = new List<int>())).Add(kv.Key);
            if (dead != null) for (int i = 0; i < dead.Count; i++) Trunks.Remove(dead[i]);

            string note = regrown == 0 ? "" :
                "trees: " + regrown + " regrown (not cut at capture" + (midChop > 0 ? "; " + midChop + " half-chopped or falling" : "") + ")" +
                (bare > 0 ? ", " + bare + " had no model at first" + (unseen > 0 ? ", " + unseen + " still none" : "") : "");
            if (cleared > 0) note += (note.Length > 0 ? ", " : "trees: ") + cleared + " half-cut or falling one(s) taken away (felled at capture)";
            if (wrecks > 0) note += (note.Length > 0 ? ", " : "trees: ") + wrecks + " destroyed model(s) taken out of their pool";
            if (recs.Count > 0)
            {
                foreach (KeyValuePair<int, ChoppedTree> kv in recs)
                    if (!same.Contains(kv.Key)) Pending.Add(kv.Value);
                SetPending(all, lods);
                ProcessPending();
                note += (note.Length > 0 ? ", " : "trees: ") + recs.Count + " half-chopped as captured (" + Pending.Count + " waiting for their view)";
            }
            return note;
        }

        // A tree that is felled in the loaded state: what still stands or falls of it. The game's own pass leaves both.
        private bool ClearFelled(Behaviour lod)
        {
            Component view = _currentView.GetValue(lod, null) as Component;
            GameObject trunk;
            Trunks.TryGetValue(lod.GetInstanceID(), out trunk);
            Trunks.Remove(lod.GetInstanceID());
            if (view == null && trunk == null) return false;
            if (view != null) UnityEngine.Object.Destroy(view.gameObject);
            if (trunk != null) UnityEngine.Object.Destroy(trunk);
            _currentView.SetValue(lod, null, null);
            return true;
        }

        private void DropStump(Transform child)
        {
            Component stump = _lodStump != null ? child.GetComponent(_lodStump) : null;
            if (stump != null)
            {
                if (_despawn != null) _despawn.Invoke(stump, null);
                _currentView.SetValue(stump, null, null);
            }
            UnityEngine.Object.Destroy(child.gameObject);
        }

        // Once the game has gone over the loaded list: the stumps it hung under trees that had theirs go again. The old
        // ones stay, so nothing blinks. In one frame, as the game made them.
        private void DropSecondStumps()
        {
            if (Felled.Count == 0) return;
            if (_feller != null && _feller.enabled) return;
            int dropped = 0;
            try
            {
                for (int i = 0; _feller != null && i < Felled.Count; i++)
                {
                    Transform t = Felled[i];
                    if (t == null) continue;
                    for (int c = t.childCount - 1; c >= FelledStumps[i]; c--) { DropStump(t.GetChild(c)); dropped++; }
                }
            }
            catch (Exception ex)
            {
                while (ex is TargetInvocationException && ex.InnerException != null) ex = ex.InnerException;
                _log.LogWarning("NatureKeeper: taking second stumps away failed: " + ex.Message);
            }
            Felled.Clear();
            FelledStumps.Clear();
            if (dropped > 0) _log.LogInfo("NatureKeeper: " + dropped + " second stump(s) taken away from trees felled before.");
        }

        private static Dictionary<int, ChoppedTree> ParseChopped(List<string> records)
        {
            Dictionary<int, ChoppedTree> d = new Dictionary<int, ChoppedTree>();
            if (records == null) return d;
            for (int i = 0; i < records.Count; i++)
            {
                ChoppedTree t;
                if (ChoppedTree.TryParse(records[i], out t)) d[t.Id] = t;
            }
            return d;
        }

        private void SetPending(UnityEngine.Object[] all, Behaviour[] lods)
        {
            _pendingWorld = World();
            _nextChop = 0f;
            Dictionary<int, Behaviour> map = new Dictionary<int, Behaviour>();
            for (int i = 0; i < all.Length; i++)
            {
                Component idc = all[i] as Component;
                if (idc != null && lods[i] != null) map[(int)_id.GetValue(idc)] = lods[i];
            }
            _pendingLods = map;
        }

        // The cut model's chunks (its children 1..4, each with a
        // TreeCutChunk) and Health; null when the view is not a cut model.
        private static ChoppedTree ReadChop(int id, Component view)
        {
            if (_treeHealthType == null || _thHealth == null || _thSpawnedCut == null || _chunkType == null || _chunkDamage == null) return null;
            Component th = view.GetComponent(_treeHealthType);
            if (th == null || !(bool)_thSpawnedCut.GetValue(th)) return null;
            ChoppedTree t = new ChoppedTree();
            t.Id = id;
            t.Health = (int)_thHealth.GetValue(th);
            Transform root = view.transform;
            for (int c = 0; c < root.childCount; c++)
            {
                Transform child = root.GetChild(c);
                int slot;
                if (!int.TryParse(child.name, System.Globalization.NumberStyles.Integer,
                                  System.Globalization.CultureInfo.InvariantCulture, out slot) || slot < 1 || slot > 4) continue;
                Component chunk = child.GetComponentInChildren(_chunkType);
                if (chunk == null) continue;
                t.Add(slot, (float)_chunkDamage.GetValue(chunk));
            }
            return t.Slots.Count == 0 ? null : t;
        }

        /// The file's `chopped` line for a capture: each tree standing as a
        /// cut model (its LOD_Trees disabled, the view a TreeHealth with
        /// SpawnedCutTree). Null when none or the game's types are missing.
        public List<string> CaptureChopped()
        {
            if (_currentView == null || _id == null || _treeId == null) return null;
            List<string> list = null;
            UnityEngine.Object[] all = SceneCache.Trees(_treeId);
            Behaviour[] lods = TreeLods(all);
            for (int i = 0; i < all.Length; i++)
            {
                Behaviour lod = lods[i];
                if (lod == null || lod.enabled) continue;
                Component view = _currentView.GetValue(lod, null) as Component;
                if (view == null) continue;
                Component idc = all[i] as Component;
                if (idc == null) continue;
                ChoppedTree t = ReadChop((int)_id.GetValue(idc), view);
                if (t == null) continue;
                (list ?? (list = new List<string>())).Add(t.Format());
            }
            return list;
        }

        /// A Full load: every record's tree is chopped again once its
        /// standing view is up. Returns the log note ("" when none).
        public string ChopAgain(List<string> records)
        {
            Pending.Clear();
            _pendingLods = null;
            Dictionary<int, ChoppedTree> recs = ParseChopped(records);
            if (recs.Count == 0 || _currentView == null || _id == null || _treeId == null) return "";
            foreach (KeyValuePair<int, ChoppedTree> kv in recs) Pending.Add(kv.Value);
            UnityEngine.Object[] all = SceneCache.Trees(_treeId);
            SetPending(all, TreeLods(all));
            ProcessPending();
            return "trees: " + recs.Count + " half-chopped as captured (" + Pending.Count + " waiting for their view)";
        }

        /// After a Full load: the trees its list felled may have left others with no model (Game/TreeViews).
        public void LookAtTrees()
        {
            if (_treeId != null && _lodTrees != null) TreeViews.LookLater(TreeLods(SceneCache.Trees(_treeId)));
        }

        /// Each frame from the module: the trees still waiting for a view,
        /// looked at twice a second; dropped on a new world.
        public void Tick()
        {
            LookAtBacks();
            TreeViews.Tick();
            DropSecondStumps();
            if (Pending.Count == 0) return;
            float now = Time.realtimeSinceStartup;
            if (now < _nextChop) return;
            _nextChop = now + 0.5f;
            try
            {
                if (World() != _pendingWorld) { Pending.Clear(); _pendingLods = null; return; }
                int before = Pending.Count;
                ProcessPending();
                if (Pending.Count < before)
                    _log.LogInfo("NatureKeeper: " + (before - Pending.Count) + " tree(s) chopped again as captured (" + Pending.Count + " still waiting).");
            }
            catch (Exception ex)
            {
                Pending.Clear();
                _log.LogWarning("NatureKeeper: chopping trees again failed: " + ex.Message);
            }
        }

        // Chops again each pending tree whose standing view is up; the
        // others stay (a far tree has no view until the player nears it).
        private void ProcessPending()
        {
            if (_pendingLods == null || _thDoCut == null || _thHealth == null || _chunkType == null) { Pending.Clear(); return; }
            for (int i = Pending.Count - 1; i >= 0; i--)
            {
                ChoppedTree rec = Pending[i];
                Behaviour lod;
                if (!_pendingLods.TryGetValue(rec.Id, out lod) || lod == null) { Pending.RemoveAt(i); continue; }
                Component view = (_currentView.GetValue(lod, null) as Component);
                if (view == null) continue;
                Component th = view.GetComponent(_treeHealthType);
                if (th == null) continue;
                if ((bool)_thSpawnedCut.GetValue(th)) { Pending.RemoveAt(i); continue; }   // already a cut model
                WorldWatch.Muted = true;
                try { _thDoCut.Invoke(th, null); }
                finally { WorldWatch.Muted = false; }
                Component cutView = (_currentView.GetValue(lod, null) as Component);
                Component cth = cutView != null ? cutView.GetComponent(_treeHealthType) : null;
                if (cutView == null || cth == null || !(bool)_thSpawnedCut.GetValue(cth)) { Pending.RemoveAt(i); continue; }
                _thHealth.SetValue(cth, rec.Health);
                Transform root = cutView.transform;
                List<Transform> drop = new List<Transform>();
                for (int c = 0; c < root.childCount; c++)
                {
                    Transform child = root.GetChild(c);
                    int slot;
                    if (!int.TryParse(child.name, System.Globalization.NumberStyles.Integer,
                                      System.Globalization.CultureInfo.InvariantCulture, out slot) || slot < 1 || slot > 4) continue;
                    int at = rec.Slots.IndexOf(slot);
                    if (at < 0) { drop.Add(child); continue; }
                    Component chunk = child.GetComponentInChildren(_chunkType);
                    if (chunk == null) continue;
                    float damage = rec.Damage[at];
                    _chunkDamage.SetValue(chunk, damage);
                    int fake = ChoppedTree.ActiveFake(damage);
                    for (int k = 0; k < 4; k++)
                    {
                        GameObject f = ChunkFakes[k] != null ? ChunkFakes[k].GetValue(chunk) as GameObject : null;
                        if (f != null) f.SetActive(k + 1 == fake);
                        else if (!_fakeWarned) { _fakeWarned = true; _log.LogWarning("NatureKeeper: TreeCutChunk.Fake" + (k + 1) + " is not a GameObject; the chunk's look was not set."); }
                    }
                }
                for (int d = 0; d < drop.Count; d++) UnityEngine.Object.Destroy(drop[d].gameObject);
                Pending.RemoveAt(i);
            }
        }

        // Each tree's LOD_Trees, for the cached tree list it was read for
        // (8628 GetComponent calls once a scene, not every restore).
        private UnityEngine.Object[] _lodsFor;
        private Behaviour[] _lods;

        /// Drops the tree-LOD cache when a world goes (it would hold the old
        /// world's destroyed trees until the next restore; T-0034).
        public void ForgetWorld()
        {
            _lodsFor = null;
            _lods = null;
            TreeViews.Forget();
            Felled.Clear();
            FelledStumps.Clear();
            _feller = null;
            PutBacks.Clear();
            LitList.Clear();
            LitIds.Clear();
        }

        private Behaviour[] TreeLods(UnityEngine.Object[] all)
        {
            if (ReferenceEquals(all, _lodsFor) && _lods != null) return _lods;
            Behaviour[] lods = new Behaviour[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                Component idc = all[i] as Component;
                if (idc != null) lods[i] = idc.GetComponent(_lodTrees) as Behaviour;
            }
            _lodsFor = all;
            _lods = lods;
            return lods;
        }

        /// Puts back the copies of cuts after number `since` (-1: all), and
        /// of fire-lit bushes the game deleted after the capture (T-0419,
        /// Data/KeptBush).
        private static string PutBushesBack(int since, List<string> cutAtCapture)
        {
            int back = 0, gone = 0, stay = 0;
            JustBack.Clear();
            List<Kept> left = new List<Kept>();
            for (int i = 0; i < KeptList.Count; i++)
            {
                Kept k = KeptList[i];
                if (k.Spare == null) continue;                      // a load destroyed the holder
                if (k.Parent == null) { UnityEngine.Object.Destroy(k.Spare); gone++; continue; }
                bool isGone = k.Original == null;
                bool burning = !isGone && k.Seq == KeptBush.Standing && Burning(k.Original);
                KeptBush.Fate f = KeptBush.AtRestore(k.Seq, since, isGone, burning, k.Gone,
                    since < 0 && k.ForFile && cutAtCapture != null && cutAtCapture.Contains(k.Key));
                if (f == KeptBush.Fate.Wait) { left.Add(k); continue; }   // lit before the capture, still burning
                if (f == KeptBush.Fate.Drop)
                {
                    // Still standing (a bush put out mid-burn): not cut.
                    Unrecord(KeyOf(k.Original));
                    StillStands(k);
                    ForgetLit(k);
                    UnityEngine.Object.Destroy(k.Spare);
                    gone++;
                    continue;
                }
                if (f == KeptBush.Fate.Stay) { left.Add(k); stay++; continue; }   // gone before the capture
                ForgetLit(k);
                Transform t = k.Spare.transform;
                t.SetParent(k.Parent, false);
                t.localPosition = k.LocalPosition;
                t.localRotation = k.LocalRotation;
                t.localScale = k.LocalScale;
                k.Spare.SetActive(true);
                Unrecord(KeyOf(k.Spare));   // no longer cut
                if (k.Seq != KeptBush.Standing)
                {
                    if (k.Gone == null) k.Gone = new TakenSpans();
                    k.Gone.Add(k.Seq, ++_seq);
                }
                if (k.Gone != null)
                    PutBacks[k.Spare.GetInstanceID()] = new PutBackBush { Bush = k.Spare, Gone = k.Gone };
                JustBack.Add(new KeyValuePair<string, GameObject>(k.Key, k.Spare));
                back++;
            }
            _lookAt = Time.realtimeSinceStartup + 3f;
            _lookWorld = World();
            KeptList.Clear();
            KeptIds.Clear();
            KeptList.AddRange(left);
            // A standing one still guards its LOD; the others' originals are gone.
            for (int i = 0; i < left.Count; i++)
                if (left[i].Original != null) KeptIds.Add(left[i].Original.GetInstanceID());
            if (back == 0 && gone == 0 && stay == 0) return "";
            return "bushes: " + back + " back" + (since >= 0 ? " (cut since the capture)" : " (every cut this scene - no mark from this world)") +
                   (stay > 0 ? ", " + stay + " cut before the capture left cut" : "") +
                   (gone > 0 ? ", " + gone + " spare(s) dropped" : "");
        }

        // A copy back in place or dropped: its fire-lit entry goes too, so a
        // later capture does not record it as cut.
        private static void ForgetLit(Kept k)
        {
            for (int i = LitList.Count - 1; i >= 0; i--)
                if (LitList[i].Copy == k) { RemoveLit(i); return; }
        }
    }
}
